using AutoMapper;
using AutoMapper.QueryableExtensions;
using Microsoft.EntityFrameworkCore;
using TuristickaAgencija.Model;
using TuristickaAgencija.Model.Messages;
using TuristickaAgencija.Model.Request;
using TuristickaAgencija.Services.Base;
using TuristickaAgencija.Services.Database;
using TuristickaAgencija.Services.Exceptions;

namespace TuristickaAgencija.Services.Rezervacija
{
    public class RezervacijaService
        : BaseReadService<Model.Rezervacija, Database.Rezervacija, RezervacijaSearchRequest>, IRezervacijaService
    {
        private readonly IRezervacijaTok _tok;

        public RezervacijaService(TuristickaAgencijaContext context, IMapper mapper, IRezervacijaTok tok) : base(context, mapper)
        {
            _tok = tok;
        }

        protected override IQueryable<Database.Rezervacija> AddFilter(IQueryable<Database.Rezervacija> query, RezervacijaSearchRequest search)
        {
            if (search.KorisnikId.HasValue)
            {
                query = query.Where(x => x.KorisnikId == search.KorisnikId);
            }
            if (search.PutovanjeId.HasValue)
            {
                query = query.Where(x => x.PutovanjeId == search.PutovanjeId);
            }
            if (!string.IsNullOrWhiteSpace(search.Status))
            {
                query = query.Where(x => x.Status == search.Status);
            }
            if (!string.IsNullOrWhiteSpace(search.Ime))
            {
                query = query.Where(x => x.Ime.Contains(search.Ime)
                                         || x.Putovanje.NazivPutovanja.Contains(search.Ime)
                                         || (x.Korisnik.Ime + " " + x.Korisnik.Prezime).Contains(search.Ime));
            }

            return query;
        }

        protected override IQueryable<Database.Rezervacija> AddOrder(IQueryable<Database.Rezervacija> query)
        {
            return query.OrderByDescending(x => x.DatumRezervacije);
        }

        protected override Task DopuniAsync(List<Model.Rezervacija> stavke, RezervacijaSearchRequest search)
        {
            var sada = DateTime.Now;
            foreach (var r in stavke)
            {
                r.DozvoljeneAkcije = StanjeRezervacije.Za(r.Status).Akcije(r, sada).ToList();
            }
            return Task.CompletedTask;
        }

        public async Task<Model.Rezervacija> KreirajAsync(RezervacijaInsertUpdateRequest request, int prijavljeniId)
        {
            await using var transakcija = await Context.Database.BeginTransactionAsync();
            await ZakljucajPutovanjeAsync(request.PutovanjeId);

            var putovanje = await Context.Putovanja.FirstOrDefaultAsync(x => x.Id == request.PutovanjeId)
                ?? throw new UserException("Odabrano putovanje ne postoji.");
            var korisnik = await Context.Korisnici.FirstOrDefaultAsync(x => x.Id == request.KorisnikId)
                ?? throw new UserException("Odabrani korisnik ne postoji.");

            if (putovanje.DatumPolaska <= DateTime.Now.AddHours(PravilaRezervacije.RokZaUplatuSati))
            {
                throw new UserException($"Rezervacija je moguća najkasnije {PravilaRezervacije.RokZaUplatuSati} sati prije polaska.");
            }
            if (await Context.Rezervacija.AnyAsync(x => x.KorisnikId == korisnik.Id
                                                     && x.PutovanjeId == putovanje.Id
                                                     && x.Status != StatusRezervacije.Otkazano))
            {
                throw new UserException("Za ovo putovanje već postoji aktivna rezervacija.");
            }
            await ProvjeriVodicaAsync(request.VodicId, putovanje.Id);
            await ProvjeriSlobodnaMjestaAsync(putovanje, request.BrojOsoba, null);

            var entity = new Database.Rezervacija
            {
                Ime = request.Ime,
                Korisnik = korisnik,
                Putovanje = putovanje,
                VodicId = request.VodicId,
                BrojOsoba = request.BrojOsoba,
                CijenaPoOsobi = Math.Round((double)putovanje.CijenaPutovanja, 2, MidpointRounding.AwayFromZero),
                Napomena = request.Napomena,
                DatumRezervacije = DateTime.Now,
                Status = StatusRezervacije.UObradi
            };
            Context.Rezervacija.Add(entity);
            _tok.EvidentirajNovu(entity, prijavljeniId);
            _tok.Obavijesti(korisnik, TipNotifikacije.Rezervacija, "Rezervacija je zaprimljena",
                $"Vaša rezervacija \"{entity.Ime}\" je zaprimljena i ima status: {entity.Status}. " +
                $"Cijeli iznos ({entity.UkupnaCijena():0.00} KM) uplatite najkasnije " +
                $"{PravilaRezervacije.RokZaUplatuSati} sati prije polaska.");

            await Context.SaveChangesAsync();
            await transakcija.CommitAsync();
            _tok.PosaljiEmailove();

            return await GetByIdAsync(entity.Id);
        }

        public async Task<Model.Rezervacija> IzmijeniAsync(int id, RezervacijaInsertUpdateRequest request)
        {
            await using var transakcija = await Context.Database.BeginTransactionAsync();
            await ZakljucajPutovanjeAsync(request.PutovanjeId);

            var entity = await Context.Rezervacija
                .Include(x => x.Putovanje)
                .Include(x => x.Uplate)
                .AsSplitQuery()
                .FirstOrDefaultAsync(x => x.Id == id)
                ?? throw new NotFoundException("Rezervacija ne postoji.");

            StanjeRezervacije.Za(entity.Status).ProvjeriIzmjenu();
            if (request.PutovanjeId != entity.PutovanjeId || request.KorisnikId != entity.KorisnikId)
            {
                throw new UserException("Putovanje i klijenta nije moguće promijeniti. Otkažite rezervaciju i kreirajte novu.");
            }
            if (request.BrojOsoba != entity.BrojOsoba)
            {
                if (entity.Uplate.Count > 0)
                {
                    throw new UserException("Broj osoba nije moguće promijeniti nakon uplate.");
                }
                await ProvjeriSlobodnaMjestaAsync(entity.Putovanje, request.BrojOsoba, entity.Id);
            }
            if (request.VodicId != entity.VodicId)
            {
                await ProvjeriVodicaAsync(request.VodicId, request.PutovanjeId);
            }

            entity.Ime = request.Ime;
            entity.BrojOsoba = request.BrojOsoba;
            entity.VodicId = request.VodicId;
            entity.Napomena = request.Napomena;
            entity.DatumIzmjene = DateTime.Now;
            await Context.SaveChangesAsync();
            await transakcija.CommitAsync();

            return await GetByIdAsync(id);
        }

        public Task<List<Model.RezervacijaHistorija>> HistorijaAsync(int id)
        {
            return Context.RezervacijaHistorija.AsNoTracking()
                .Where(x => x.RezervacijaId == id)
                .OrderBy(x => x.Id)
                .ProjectTo<Model.RezervacijaHistorija>(Mapper.ConfigurationProvider)
                .ToListAsync();
        }

        private Task ZakljucajPutovanjeAsync(int putovanjeId)
        {
            var resurs = $"putovanje-{putovanjeId}";
            return Context.Database.ExecuteSqlAsync(
                $"EXEC sp_getapplock @Resource = {resurs}, @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 15000");
        }

        private async Task ProvjeriVodicaAsync(int? vodicId, int putovanjeId)
        {
            if (vodicId.HasValue
                && !await Context.VodiciPutovanja.AnyAsync(x => x.PutovanjeId == putovanjeId && x.VodicId == vodicId))
            {
                throw new UserException("Odabrani vodič nije dodijeljen ovom putovanju.");
            }
        }

        private async Task ProvjeriSlobodnaMjestaAsync(Database.Putovanja putovanje, int brojOsoba, int? rezervacijaId)
        {
            var zauzeto = await Context.Rezervacija
                .Where(x => x.PutovanjeId == putovanje.Id
                            && x.Status != StatusRezervacije.Otkazano
                            && x.Id != rezervacijaId)
                .SumAsync(x => (int?)x.BrojOsoba) ?? 0;

            var slobodno = putovanje.BrojMjesta - zauzeto;
            if (brojOsoba > slobodno)
            {
                throw new UserException($"Nema dovoljno slobodnih mjesta. Slobodno je još {Math.Max(slobodno, 0)} mjesta.");
            }
        }
    }
}
