using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using AutoMapper;
using AutoMapper.QueryableExtensions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using TuristickaAgencija.Model.Messages;
using TuristickaAgencija.Model.Request;
using TuristickaAgencija.Services.Database;
using TuristickaAgencija.Services.Exceptions;
using TuristickaAgencija.Services.Messaging;
using TuristickaAgencija.Services.Security;

namespace TuristickaAgencija.Services.Auth
{
    public interface IAuthService
    {
        Task<PrijavaOdgovor> PrijavaAsync(PrijavaRequest request);
        Task<PrijavaOdgovor> OsvjeziAsync(string refreshToken);
        Task OdjavaAsync(int sesijaId);
        Task<bool> SesijaVaziAsync(int sesijaId);
        Task ZaboravljenaLozinkaAsync(string email);
        Task ResetLozinkeAsync(ResetLozinkeRequest request);
    }

    public class AuthService : IAuthService
    {
        private const int KodVaziMinuta = 15;
        private const int NajviseKodovaPoSatu = 3;
        private const int NajvisePokusaja = 5;

        private readonly TuristickaAgencijaContext _context;
        private readonly IMapper _mapper;
        private readonly IMessageProducer _messageProducer;
        private readonly JwtOptions _jwt;

        public AuthService(TuristickaAgencijaContext context, IMapper mapper, IMessageProducer messageProducer, IOptions<JwtOptions> jwt)
        {
            _context = context;
            _mapper = mapper;
            _messageProducer = messageProducer;
            _jwt = jwt.Value;
        }

        public async Task<PrijavaOdgovor> PrijavaAsync(PrijavaRequest request)
        {
            var korisnik = await _context.Korisnici.AsNoTracking()
                .Where(x => x.KorisnickoIme == request.KorisnickoIme)
                .Select(x => new { x.Id, x.LozinkaHash, x.LozinkaSalt, x.Status })
                .FirstOrDefaultAsync();

            if (korisnik == null || !PasswordHasher.Verify(request.Lozinka, korisnik.LozinkaSalt, korisnik.LozinkaHash))
            {
                throw new UnauthorizedException("Pogrešno korisničko ime ili lozinka.");
            }
            if (korisnik.Status != true)
            {
                throw new UnauthorizedException("Nalog nije aktivan. Potvrdite email ili kontaktirajte agenciju.");
            }

            var sada = DateTime.UtcNow;
            _context.KorisnikSesija.RemoveRange(await _context.KorisnikSesija
                .Where(x => x.KorisnikId == korisnik.Id && (x.Istice < sada || x.Opozvana != null))
                .ToListAsync());

            var sesija = new KorisnikSesija { KorisnikId = korisnik.Id, Kreirana = sada };
            _context.KorisnikSesija.Add(sesija);
            return await IzdajTokeneAsync(sesija);
        }

        public async Task<PrijavaOdgovor> OsvjeziAsync(string refreshToken)
        {
            var hash = Hash(refreshToken);
            var sesija = await _context.KorisnikSesija.FirstOrDefaultAsync(x => x.RefreshTokenHash == hash);
            if (sesija == null || !await SesijaVaziAsync(sesija.Id))
            {
                throw new UnauthorizedException("Prijava je istekla. Prijavite se ponovo.");
            }
            return await IzdajTokeneAsync(sesija);
        }

        public async Task OdjavaAsync(int sesijaId)
        {
            var sesija = await _context.KorisnikSesija.FirstOrDefaultAsync(x => x.Id == sesijaId);
            if (sesija != null && sesija.Opozvana == null)
            {
                sesija.Opozvana = DateTime.UtcNow;
                await _context.SaveChangesAsync();
            }
        }

        public Task<bool> SesijaVaziAsync(int sesijaId)
        {
            var sada = DateTime.UtcNow;
            return _context.KorisnikSesija.AsNoTracking()
                .AnyAsync(x => x.Id == sesijaId && x.Opozvana == null && x.Istice > sada && x.Korisnik.Status == true);
        }

        public async Task ZaboravljenaLozinkaAsync(string email)
        {
            var korisnik = await _context.Korisnici.AsNoTracking()
                .Where(x => x.Email == email && x.Status == true)
                .Select(x => new { x.Id, x.Ime, x.Email })
                .FirstOrDefaultAsync();
            if (korisnik == null)
            {
                return;
            }

            var sada = DateTime.UtcNow;
            var prijeSat = sada.AddHours(-1);
            if (await _context.ResetLozinke.CountAsync(x => x.KorisnikId == korisnik.Id && x.Kreiran > prijeSat) >= NajviseKodovaPoSatu)
            {
                return;
            }

            foreach (var stari in await _context.ResetLozinke.Where(x => x.KorisnikId == korisnik.Id && !x.Iskoristen).ToListAsync())
            {
                stari.Iskoristen = true;
            }

            var kod = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");
            var salt = PasswordHasher.GenerateSalt();
            _context.ResetLozinke.Add(new Database.ResetLozinke
            {
                KorisnikId = korisnik.Id,
                KodSalt = salt,
                KodHash = PasswordHasher.GenerateHash(salt, kod),
                Kreiran = sada,
                Istice = sada.AddMinutes(KodVaziMinuta)
            });
            await _context.SaveChangesAsync();

            _messageProducer.Posalji(new NotifikacijaPoruka
            {
                Tip = TipNotifikacije.ResetLozinke,
                PrimalacEmail = korisnik.Email,
                PrimalacIme = korisnik.Ime,
                Naslov = "Reset lozinke - Turistička agencija",
                Sadrzaj = $"Vaš kod za postavljanje nove lozinke je: {kod}\n\nKod vrijedi {KodVaziMinuta} minuta. " +
                          "Ako niste tražili reset lozinke, zanemarite ovu poruku."
            });
        }

        public async Task ResetLozinkeAsync(ResetLozinkeRequest request)
        {
            var sada = DateTime.UtcNow;
            var zahtjev = await _context.ResetLozinke
                .Include(x => x.Korisnik)
                .Where(x => x.Korisnik.Email == request.Email && x.Korisnik.Status == true
                            && !x.Iskoristen && x.Istice > sada && x.BrojPokusaja < NajvisePokusaja)
                .OrderByDescending(x => x.Id)
                .FirstOrDefaultAsync();
            if (zahtjev == null)
            {
                throw new UserException("Kod nije ispravan ili je istekao. Zatražite novi.");
            }

            var dozvoljen = await _context.ResetLozinke
                .Where(x => x.Id == zahtjev.Id && !x.Iskoristen && x.BrojPokusaja < NajvisePokusaja)
                .ExecuteUpdateAsync(x => x.SetProperty(p => p.BrojPokusaja, p => p.BrojPokusaja + 1));
            if (dozvoljen == 0 || !PasswordHasher.Verify(request.Kod, zahtjev.KodSalt, zahtjev.KodHash))
            {
                throw new UserException("Kod nije ispravan ili je istekao. Zatražite novi.");
            }

            zahtjev.Iskoristen = true;
            zahtjev.Korisnik.LozinkaSalt = PasswordHasher.GenerateSalt();
            zahtjev.Korisnik.LozinkaHash = PasswordHasher.GenerateHash(zahtjev.Korisnik.LozinkaSalt, request.NovaLozinka);
            await _context.OpozoviSesijeAsync(zahtjev.KorisnikId);
            await _context.SaveChangesAsync();
        }

        private async Task<PrijavaOdgovor> IzdajTokeneAsync(KorisnikSesija sesija)
        {
            var refreshToken = Convert.ToBase64String(RandomNumberGenerator.GetBytes(48));
            sesija.RefreshTokenHash = Hash(refreshToken);
            sesija.Istice = DateTime.UtcNow.AddDays(_jwt.TrajanjeSesijeDana);
            await _context.SaveChangesAsync();

            var korisnik = await _context.Korisnici.AsNoTracking()
                .Where(x => x.Id == sesija.KorisnikId)
                .ProjectTo<Model.Korisnici>(_mapper.ConfigurationProvider)
                .FirstAsync();

            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, korisnik.Id.ToString()),
                new Claim(ClaimTypes.Name, korisnik.KorisnickoIme),
                new Claim(JwtOptions.ClaimSesija, sesija.Id.ToString())
            };
            claims.AddRange(korisnik.Uloge.Select(uloga => new Claim(ClaimTypes.Role, uloga)));

            var istice = DateTime.UtcNow.AddMinutes(_jwt.TrajanjeMinuta);
            var token = new JwtSecurityToken(
                issuer: _jwt.Izdavac,
                audience: _jwt.Publika,
                claims: claims,
                expires: istice,
                signingCredentials: new SigningCredentials(_jwt.KljucZaPotpis(), SecurityAlgorithms.HmacSha256));

            return new PrijavaOdgovor
            {
                AccessToken = new JwtSecurityTokenHandler().WriteToken(token),
                Istice = istice,
                RefreshToken = refreshToken,
                Korisnik = korisnik
            };
        }

        private static string Hash(string token) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
    }

    public static class SesijeExtensions
    {
        public static async Task OpozoviSesijeAsync(this TuristickaAgencijaContext context, int korisnikId, int? osimSesije = null)
        {
            var sesije = await context.KorisnikSesija
                .Where(x => x.KorisnikId == korisnikId && x.Opozvana == null && x.Id != osimSesije)
                .ToListAsync();
            foreach (var sesija in sesije)
            {
                sesija.Opozvana = DateTime.UtcNow;
            }
        }
    }
}
