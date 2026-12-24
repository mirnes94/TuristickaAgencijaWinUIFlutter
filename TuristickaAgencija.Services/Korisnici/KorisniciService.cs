using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using TuristickaAgencija.Model;
using TuristickaAgencija.Model.Messages;
using TuristickaAgencija.Model.Request;
using TuristickaAgencija.Services.Auth;
using TuristickaAgencija.Services.Base;
using TuristickaAgencija.Services.Database;
using TuristickaAgencija.Services.Exceptions;
using TuristickaAgencija.Services.Messaging;
using TuristickaAgencija.Services.Security;

namespace TuristickaAgencija.Services.Korisnici
{
    public class KorisniciService
        : BaseCRUDService<Model.Korisnici, Database.Korisnici, KorisniciSearchRequest, KorisniciInsertUpdateRequest, KorisniciInsertUpdateRequest>,
          IKorisniciService
    {
        private readonly IMessageProducer _messageProducer;
        private readonly VerifikacijaOptions _verifikacija;

        public KorisniciService(
            TuristickaAgencijaContext context,
            IMapper mapper,
            IMessageProducer messageProducer,
            IOptions<VerifikacijaOptions> verifikacija) : base(context, mapper)
        {
            _messageProducer = messageProducer;
            _verifikacija = verifikacija.Value;
        }

        protected override IQueryable<Database.Korisnici> AddFilter(IQueryable<Database.Korisnici> query, KorisniciSearchRequest search)
        {
            if (!string.IsNullOrWhiteSpace(search.Ime))
            {
                query = query.Where(x => x.Ime.StartsWith(search.Ime));
            }
            if (!string.IsNullOrWhiteSpace(search.Prezime))
            {
                query = query.Where(x => x.Prezime.StartsWith(search.Prezime));
            }
            if (!string.IsNullOrWhiteSpace(search.KorisnickoIme))
            {
                query = query.Where(x => x.KorisnickoIme.Contains(search.KorisnickoIme));
            }
            if (search.UlogaId.HasValue)
            {
                query = query.Where(x => x.KorisniciUloge.Any(u => u.UlogaId == search.UlogaId));
            }
            return query;
        }

        protected override IQueryable<Database.Korisnici> AddOrder(IQueryable<Database.Korisnici> query)
        {
            return query.OrderBy(x => x.Prezime).ThenBy(x => x.Ime);
        }

        protected override async Task BeforeInsertAsync(KorisniciInsertUpdateRequest request)
        {
            ProvjeriLicnePodatke(request, obavezni: false);
            ValidirajNovuLozinku(request, obavezna: true);
            await ProvjeriJedinstvenostAsync(request, null);

            if (request.Uloge == null || request.Uloge.Count == 0)
            {
                throw new UserException("Korisniku morate dodijeliti barem jednu ulogu.");
            }
        }

        protected override Task OnInsertingAsync(Database.Korisnici entity, KorisniciInsertUpdateRequest request)
        {
            entity.LozinkaSalt = PasswordHasher.GenerateSalt();
            entity.LozinkaHash = PasswordHasher.GenerateHash(entity.LozinkaSalt, request.Password);
            entity.EmailPotvrdjen = true;
            entity.Status = request.Status;

            foreach (var ulogaId in request.Uloge.Distinct())
            {
                entity.KorisniciUloge.Add(new Database.KorisniciUloge
                {
                    UlogaId = ulogaId,
                    DatumIzmjene = DateTime.Now
                });
            }

            return Task.CompletedTask;
        }

        protected override async Task BeforeUpdateAsync(Database.Korisnici entity, KorisniciInsertUpdateRequest request)
        {
            ProvjeriLicnePodatke(request, obavezni: false);
            ValidirajNovuLozinku(request, obavezna: false);
            await ProvjeriJedinstvenostAsync(request, entity.Id);

            if (request.Uloge == null || request.Uloge.Count == 0)
            {
                throw new UserException("Korisniku morate dodijeliti barem jednu ulogu.");
            }
        }

        protected override async Task OnUpdatingAsync(Database.Korisnici entity, KorisniciInsertUpdateRequest request)
        {
            await Context.OpozoviSesijeAsync(entity.Id);

            if (request.Status)
            {
                entity.EmailPotvrdjen = true;
            }
            entity.Status = request.Status;
            PostaviLozinkuAkoJeUnesena(entity, request);

            var postojece = await Context.KorisniciUloge.Where(x => x.KorisnikId == entity.Id).ToListAsync();
            var trazene = request.Uloge.Distinct().ToList();

            Context.KorisniciUloge.RemoveRange(postojece.Where(x => !trazene.Contains(x.UlogaId)));

            foreach (var ulogaId in trazene.Where(id => postojece.All(p => p.UlogaId != id)))
            {
                Context.KorisniciUloge.Add(new Database.KorisniciUloge
                {
                    KorisnikId = entity.Id,
                    UlogaId = ulogaId,
                    DatumIzmjene = DateTime.Now
                });
            }
        }

        protected override async Task BeforeDeleteAsync(Database.Korisnici entity)
        {
            if (await Context.Rezervacija.AnyAsync(x => x.KorisnikId == entity.Id)
                || await Context.Uplate.AnyAsync(x => x.KorisnikId == entity.Id))
            {
                throw new UserException("Nalog nije moguće obrisati jer postoje rezervacije ili uplate vezane za njega. Kontaktirajte agenciju.");
            }

            Context.Komentar.RemoveRange(await Context.Komentar.Where(x => x.KorisnikId == entity.Id).ToListAsync());
            Context.Ocjene.RemoveRange(await Context.Ocjene.Where(x => x.KorisnikId == entity.Id).ToListAsync());
            Context.Obavijesti.RemoveRange(await Context.Obavijesti.Where(x => x.KorisnikId == entity.Id).ToListAsync());

            Context.ObavijestiProcitane.RemoveRange(await Context.ObavijestiProcitane
                .Where(x => x.KorisnikId == entity.Id || x.Obavijest.KorisnikId == entity.Id).ToListAsync());
            Context.KorisnikSesija.RemoveRange(await Context.KorisnikSesija.Where(x => x.KorisnikId == entity.Id).ToListAsync());
            Context.ResetLozinke.RemoveRange(await Context.ResetLozinke.Where(x => x.KorisnikId == entity.Id).ToListAsync());
            var uloge = await Context.KorisniciUloge.Where(x => x.KorisnikId == entity.Id).ToListAsync();
            Context.KorisniciUloge.RemoveRange(uloge);

            var listaZelja = await Context.ListaZelja.Where(x => x.KorisnikId == entity.Id).ToListAsync();
            Context.ListaZelja.RemoveRange(listaZelja);
        }

        public async Task<Model.Korisnici> UpdateProfilAsync(int id, KorisniciInsertUpdateRequest request, int sesijaId)
        {
            var entity = await Context.Korisnici.FindAsync(id);
            if (entity == null)
            {
                throw new NotFoundException("Korisnik ne postoji.");
            }

            ProvjeriLicnePodatke(request, obavezni: await Context.KorisniciUloge.AnyAsync(x => x.KorisnikId == id && x.Uloga.Naziv == UlogeNazivi.Klijent));
            ValidirajNovuLozinku(request, obavezna: false);
            await ProvjeriJedinstvenostAsync(request, id);

            if (!string.IsNullOrWhiteSpace(request.Password)
                && !PasswordHasher.Verify(request.StaraLozinka, entity.LozinkaSalt, entity.LozinkaHash))
            {
                throw new UserException("Stara lozinka nije ispravna.");
            }

            entity.Ime = request.Ime;
            entity.Prezime = request.Prezime;
            entity.Email = request.Email;
            entity.Telefon = request.Telefon;
            entity.KorisnickoIme = request.KorisnickoIme;
            entity.Jmbg = request.Jmbg;
            entity.DatumRodjenja = request.DatumRodjenja;
            entity.MjestoRodjenja = request.MjestoRodjenja;
            entity.Adresa = request.Adresa;
            if (request.Slika != null && request.Slika.Length > 0)
            {
                entity.Slika = request.Slika;
            }
            PostaviLozinkuAkoJeUnesena(entity, request);
            if (!string.IsNullOrWhiteSpace(request.Password))
            {
                await Context.OpozoviSesijeAsync(id, osimSesije: sesijaId);
            }

            await Context.SaveChangesAsync();
            return await GetByIdAsync(id);
        }

        public async Task<Model.Korisnici> RegistrujAsync(KorisniciInsertUpdateRequest request)
        {
            ProvjeriLicnePodatke(request, obavezni: true);
            ValidirajNovuLozinku(request, obavezna: true);
            await ProvjeriJedinstvenostAsync(request, null);

            var klijent = await Context.Uloge.FirstOrDefaultAsync(x => x.Naziv == UlogeNazivi.Klijent);
            if (klijent == null)
            {
                throw new UserException("Uloga Klijent ne postoji u sistemu.");
            }

            var entity = Mapper.Map<Database.Korisnici>(request);
            entity.LozinkaSalt = PasswordHasher.GenerateSalt();
            entity.LozinkaHash = PasswordHasher.GenerateHash(entity.LozinkaSalt, request.Password);
            entity.Status = false;
            entity.KorisniciUloge.Add(new Database.KorisniciUloge { UlogaId = klijent.Id, DatumIzmjene = DateTime.Now });

            Context.Korisnici.Add(entity);
            await Context.SaveChangesAsync();

            var token = _verifikacija.KreirajToken(entity.KorisnickoIme);
            var link = $"{_verifikacija.ApiJavniUrl.TrimEnd('/')}/api/Korisnici/Potvrdi/{Uri.EscapeDataString(entity.KorisnickoIme)}?token={token}";

            _messageProducer.Posalji(new NotifikacijaPoruka
            {
                Tip = TipNotifikacije.Registracija,
                PrimalacEmail = entity.Email,
                PrimalacIme = entity.Ime,
                Naslov = "Potvrda registracije - Turistička agencija",
                Sadrzaj = "Hvala na registraciji. Kliknite na link ispod kako biste aktivirali svoj nalog.",
                Link = link,
                LinkTekst = "Aktiviraj nalog"
            });

            return await GetByIdAsync(entity.Id);
        }

        public async Task<bool> PotvrdiAsync(string username, string token)
        {
            if (!_verifikacija.ProvjeriToken(username, token))
            {
                return false;
            }

            var user = await Context.Korisnici.FirstOrDefaultAsync(x => x.KorisnickoIme == username);
            if (user == null)
            {
                return false;
            }

            if (user.EmailPotvrdjen)
            {
                return user.Status == true;
            }

            user.EmailPotvrdjen = true;
            user.Status = true;
            await Context.SaveChangesAsync();
            return true;
        }

        private static void ProvjeriLicnePodatke(KorisniciInsertUpdateRequest request, bool obavezni)
        {
            request.Jmbg = string.IsNullOrWhiteSpace(request.Jmbg) ? null : request.Jmbg.Trim();

            if (obavezni && (request.Jmbg == null || request.DatumRodjenja == null
                             || string.IsNullOrWhiteSpace(request.MjestoRodjenja) || string.IsNullOrWhiteSpace(request.Adresa)))
            {
                throw new UserException("JMBG, datum rođenja, mjesto rođenja i adresa su obavezni.");
            }
            if (request.DatumRodjenja >= DateTime.Today || request.DatumRodjenja < DateTime.Today.AddYears(-120))
            {
                throw new UserException("Datum rođenja nije ispravan.");
            }
            if (request.Jmbg != null && request.DatumRodjenja.HasValue)
            {
                var d = request.DatumRodjenja.Value;
                if (!request.Jmbg.StartsWith($"{d:ddMM}{d.Year % 1000:000}"))
                {
                    throw new UserException("JMBG se ne podudara sa datumom rođenja.");
                }
            }
        }

        private static void ValidirajNovuLozinku(KorisniciInsertUpdateRequest request, bool obavezna)
        {
            if (string.IsNullOrWhiteSpace(request.Password))
            {
                if (obavezna)
                {
                    throw new UserException("Lozinka je obavezna.");
                }
                return;
            }

            if (request.Password.Length < 4)
            {
                throw new UserException("Lozinka mora imati najmanje 4 znaka.");
            }

            if (request.Password != request.PasswordConfirmation)
            {
                throw new UserException("Lozinka i potvrda lozinke se ne podudaraju.");
            }
        }

        private static void PostaviLozinkuAkoJeUnesena(Database.Korisnici entity, KorisniciInsertUpdateRequest request)
        {
            if (!string.IsNullOrWhiteSpace(request.Password))
            {
                entity.LozinkaSalt = PasswordHasher.GenerateSalt();
                entity.LozinkaHash = PasswordHasher.GenerateHash(entity.LozinkaSalt, request.Password);
            }
        }

        private async Task ProvjeriJedinstvenostAsync(KorisniciInsertUpdateRequest request, int? id)
        {
            if (await Context.Korisnici.AnyAsync(x => x.KorisnickoIme == request.KorisnickoIme && x.Id != id))
            {
                throw new UserException("Korisničko ime je zauzeto.");
            }

            if (await Context.Korisnici.AnyAsync(x => x.Email == request.Email && x.Id != id))
            {
                throw new UserException("Email adresa je već registrovana.");
            }
            if (!string.IsNullOrEmpty(request.Jmbg) && await Context.Korisnici.AnyAsync(x => x.Jmbg == request.Jmbg && x.Id != id))
            {
                throw new UserException("Korisnik sa tim JMBG-om već postoji.");
            }
        }
    }
}
