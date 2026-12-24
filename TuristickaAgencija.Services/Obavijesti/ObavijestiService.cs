using AutoMapper;
using Microsoft.EntityFrameworkCore;
using TuristickaAgencija.Model;
using TuristickaAgencija.Model.Messages;
using TuristickaAgencija.Model.Request;
using TuristickaAgencija.Services.Base;
using TuristickaAgencija.Services.Database;
using TuristickaAgencija.Services.Messaging;

namespace TuristickaAgencija.Services.Obavijesti
{
    public class ObavijestiService
        : BaseCRUDService<Model.Obavijesti, Database.Obavijesti, ObavijestiSearchRequest, ObavijestiInsertUpdateRequest, ObavijestiInsertUpdateRequest>,
          IObavijestiService
    {
        private readonly IMessageProducer _messageProducer;

        public ObavijestiService(TuristickaAgencijaContext context, IMapper mapper, IMessageProducer messageProducer)
            : base(context, mapper)
        {
            _messageProducer = messageProducer;
        }

        protected override IQueryable<Database.Obavijesti> AddFilter(IQueryable<Database.Obavijesti> query, ObavijestiSearchRequest search)
        {
            if (search.KorisnikId.HasValue)
            {
                query = query.Where(x => x.KorisnikId == search.KorisnikId || x.KorisnikId == null);
            }
            if (!string.IsNullOrWhiteSpace(search.Naziv))
            {
                query = query.Where(x => x.Naziv.Contains(search.Naziv));
            }
            if (search.Sistemska.HasValue)
            {
                query = query.Where(x => x.Sistemska == search.Sistemska);
            }

            return query;
        }

        protected override IQueryable<Database.Obavijesti> AddOrder(IQueryable<Database.Obavijesti> query)
        {
            return query.OrderByDescending(x => x.Datum);
        }

        protected override async Task DopuniAsync(List<Model.Obavijesti> stavke, ObavijestiSearchRequest search)
        {
            if (search?.KorisnikId == null)
            {
                return;
            }
            var ids = stavke.Select(x => x.Id).ToList();
            var procitane = await Context.ObavijestiProcitane.AsNoTracking()
                .Where(x => x.KorisnikId == search.KorisnikId && ids.Contains(x.ObavijestId))
                .Select(x => x.ObavijestId)
                .ToListAsync();
            stavke.ForEach(x => x.Procitana = procitane.Contains(x.Id));
        }

        public Task<int> BrojNeprocitanihAsync(int korisnikId) => Neprocitane(korisnikId).CountAsync();

        public async Task OznaciProcitanuAsync(int obavijestId, int korisnikId)
        {
            await OznaciAsync(await Neprocitane(korisnikId).Where(x => x.Id == obavijestId).Select(x => x.Id).ToListAsync(), korisnikId);
        }

        public async Task OznaciSveProcitaneAsync(int korisnikId)
        {
            await OznaciAsync(await Neprocitane(korisnikId).Select(x => x.Id).ToListAsync(), korisnikId);
        }

        private IQueryable<Database.Obavijesti> Neprocitane(int korisnikId)
        {
            return Context.Obavijesti.AsNoTracking()
                .Where(x => (x.KorisnikId == korisnikId || x.KorisnikId == null)
                            && !Context.ObavijestiProcitane.Any(p => p.ObavijestId == x.Id && p.KorisnikId == korisnikId));
        }

        private async Task OznaciAsync(List<int> ids, int korisnikId)
        {
            if (ids.Count == 0)
            {
                return;
            }
            Context.ObavijestiProcitane.AddRange(ids.Select(id => new Database.ObavijestiProcitane
            {
                ObavijestId = id,
                KorisnikId = korisnikId,
                Datum = DateTime.Now
            }));
            try
            {
                await Context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                Context.ChangeTracker.Clear();
            }
        }

        protected override async Task BeforeDeleteAsync(Database.Obavijesti entity)
        {
            Context.ObavijestiProcitane.RemoveRange(await Context.ObavijestiProcitane.Where(x => x.ObavijestId == entity.Id).ToListAsync());
        }

        protected override Task OnInsertingAsync(Database.Obavijesti entity, ObavijestiInsertUpdateRequest request)
        {
            entity.Datum = DateTime.Now;
            return Task.CompletedTask;
        }

        protected override Task OnUpdatingAsync(Database.Obavijesti entity, ObavijestiInsertUpdateRequest request)
        {
            if (request.Datum == default)
            {
                entity.Datum = Context.Entry(entity).Property(x => x.Datum).OriginalValue;
            }
            return Task.CompletedTask;
        }

        protected override async Task AfterInsertAsync(Database.Obavijesti entity, ObavijestiInsertUpdateRequest request)
        {
            if (!request.PosaljiEmail)
            {
                return;
            }

            var upit = Context.Korisnici.AsNoTracking().Where(x => x.Status == true);
            upit = entity.KorisnikId.HasValue
                ? upit.Where(x => x.Id == entity.KorisnikId.Value)
                : upit.Where(x => x.KorisniciUloge.Any(u => u.Uloga.Naziv == UlogeNazivi.Klijent));

            var primaoci = await upit.Select(x => new { x.Email, x.Ime }).ToListAsync();

            foreach (var primalac in primaoci.Where(x => !string.IsNullOrWhiteSpace(x.Email)))
            {
                _messageProducer.Posalji(new NotifikacijaPoruka
                {
                    Tip = TipNotifikacije.Obavijest,
                    PrimalacEmail = primalac.Email,
                    PrimalacIme = primalac.Ime,
                    Naslov = entity.Naziv,
                    Sadrzaj = entity.Sadrzaj
                });
            }
        }
    }
}
