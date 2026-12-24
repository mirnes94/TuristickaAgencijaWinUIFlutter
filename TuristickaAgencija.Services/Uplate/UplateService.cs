using AutoMapper;
using Microsoft.EntityFrameworkCore;
using TuristickaAgencija.Model;
using TuristickaAgencija.Model.Messages;
using TuristickaAgencija.Model.Request;
using TuristickaAgencija.Services.Base;
using TuristickaAgencija.Services.Database;
using TuristickaAgencija.Services.Exceptions;
using TuristickaAgencija.Services.Placanje;
using TuristickaAgencija.Services.Rezervacija;

namespace TuristickaAgencija.Services.Uplate
{
    public class UplateService : BaseReadService<Model.Uplate, Database.Uplate, UplateSearchRequest>, IUplateService
    {
        private readonly IPlacanjeService _placanje;
        private readonly IRezervacijaTok _tok;

        public UplateService(TuristickaAgencijaContext context, IMapper mapper, IPlacanjeService placanje, IRezervacijaTok tok)
            : base(context, mapper)
        {
            _placanje = placanje;
            _tok = tok;
        }

        protected override IQueryable<Database.Uplate> AddFilter(IQueryable<Database.Uplate> query, UplateSearchRequest search)
        {
            if (search.KorisnikId.HasValue)
            {
                query = query.Where(x => x.KorisnikId == search.KorisnikId);
            }
            if (search.RezervacijaId.HasValue)
            {
                query = query.Where(x => x.RezervacijaId == search.RezervacijaId);
            }
            if (!string.IsNullOrWhiteSpace(search.Tekst))
            {
                query = query.Where(x => x.Rezervacija.Ime.Contains(search.Tekst)
                                         || x.Rezervacija.Putovanje.NazivPutovanja.Contains(search.Tekst)
                                         || (x.Korisnik.Ime + " " + x.Korisnik.Prezime).Contains(search.Tekst));
            }
            if (search.IznosOd.HasValue)
            {
                query = query.Where(x => x.Iznos >= search.IznosOd);
            }
            if (search.IznosDo.HasValue)
            {
                query = query.Where(x => x.Iznos <= search.IznosDo);
            }
            if (search.DatumOd.HasValue)
            {
                var od = search.DatumOd.Value.Date;
                query = query.Where(x => x.Datum >= od);
            }
            if (search.DatumDo.HasValue)
            {
                var doDatuma = search.DatumDo.Value.Date.AddDays(1);
                query = query.Where(x => x.Datum < doDatuma);
            }

            return query;
        }

        protected override IQueryable<Database.Uplate> AddOrder(IQueryable<Database.Uplate> query)
        {
            return query.OrderByDescending(x => x.Datum);
        }

        public async Task<Model.Uplate> EvidentirajOnlineAsync(UplateInsertUpdateRequest request, int korisnikId)
        {
            for (var pokusaj = 1; ; pokusaj++)
            {
                try
                {
                    return await PokusajEvidentiratiOnlineAsync(request, korisnikId);
                }
                catch (DbUpdateConcurrencyException) when (pokusaj < 3)
                {
                    Context.ChangeTracker.Clear();
                    _tok.OdbaciEmailove();
                }
            }
        }

        private async Task<Model.Uplate> PokusajEvidentiratiOnlineAsync(UplateInsertUpdateRequest request, int korisnikId)
        {
            var rezervacija = await UcitajRezervacijuAsync(request.RezervacijaId);
            if (rezervacija.KorisnikId != korisnikId)
            {
                throw new NotFoundException("Rezervacija ne postoji.");
            }

            var placanje = await _placanje.ProvjeriPlacanjeAsync(request.StripePaymentIntentId, korisnikId, rezervacija.Id);
            await ProvjeriDaNijeEvidentiranoAsync(placanje.PaymentIntentId);

            try
            {
                rezervacija.ProvjeriUplatu(placanje.IznosKm);
            }
            catch (UserException ex)
            {
                await ProvjeriDaNijeEvidentiranoAsync(placanje.PaymentIntentId);
                await _placanje.VratiAsync(placanje.PaymentIntentId, placanje.IznosUValuti, $"povrat-uplate-{placanje.PaymentIntentId}");
                throw new UserException($"{ex.Message} Naplaćeni iznos je vraćen na karticu.");
            }

            return await SpasiAsync(rezervacija, new Database.Uplate
            {
                Iznos = placanje.IznosKm,
                IznosUValuti = placanje.IznosUValuti,
                Valuta = placanje.Valuta,
                StripePaymentIntentId = placanje.PaymentIntentId,
                Datum = DateTime.Now
            });
        }

        public async Task<Model.Uplate> EvidentirajUPoslovniciAsync(UplateInsertUpdateRequest request)
        {
            var rezervacija = await UcitajRezervacijuAsync(request.RezervacijaId);
            var iznos = Math.Round(request.Iznos, 2, MidpointRounding.AwayFromZero);
            var datum = request.Datum == default ? DateTime.Now : request.Datum;
            if (datum.Date > DateTime.Today)
            {
                throw new UserException("Datum uplate ne može biti u budućnosti.");
            }
            rezervacija.ProvjeriUplatu(iznos);
            rezervacija.ProvjeriNajmanjuUplatu(iznos);
            rezervacija.ProvjeriRokZaUplatu(DateTime.Now);

            return await SpasiAsync(rezervacija, new Database.Uplate { Iznos = iznos, Datum = datum });
        }

        public async Task StornirajAsync(int id, int prijavljeniId)
        {
            var uplata = await Context.Uplate
                .Include(x => x.Rezervacija).ThenInclude(x => x.Korisnik)
                .FirstOrDefaultAsync(x => x.Id == id)
                ?? throw new NotFoundException("Uplata ne postoji.");

            if (uplata.StripePaymentIntentId != null)
            {
                throw new UserException("Plaćanje karticom nije moguće stornirati. Otkažite rezervaciju i iznos će biti vraćen na karticu.");
            }

            var rezervacija = uplata.Rezervacija;
            StanjeRezervacije.Za(rezervacija.Status).ProvjeriIzmjenu();
            rezervacija.DatumIzmjene = DateTime.Now;
            if (rezervacija.Status == StatusRezervacije.Potvrdjeno)
            {
                _tok.VratiUObradu(rezervacija, prijavljeniId, $"Stornirana uplata od {uplata.Iznos:0.00} KM");
            }

            Context.Uplate.Remove(uplata);
            await Context.SaveChangesAsync();
            _tok.PosaljiEmailove();
        }

        private async Task<Model.Uplate> SpasiAsync(Database.Rezervacija rezervacija, Database.Uplate uplata)
        {
            uplata.KorisnikId = rezervacija.KorisnikId.Value;
            rezervacija.Uplate.Add(uplata);

            var uplaceno = rezervacija.Uplate.Sum(x => x.Iznos);
            _tok.Obavijesti(rezervacija.Korisnik, TipNotifikacije.Uplata, "Uplata je evidentirana",
                $"Evidentirana je uplata od {uplata.Iznos:0.00} KM za rezervaciju \"{rezervacija.Ime}\"." +
                (uplata.IznosUValuti.HasValue ? $" Sa kartice je naplaćeno {uplata.IznosUValuti:0.00} {uplata.Valuta}." : "") +
                $" Ukupno uplaćeno: {uplaceno:0.00} / {rezervacija.UkupnaCijena():0.00} KM.");
            _tok.PotvrdiAkoJePlacena(rezervacija);

            await Context.SaveChangesAsync();
            _tok.PosaljiEmailove();
            return await GetByIdAsync(uplata.Id);
        }

        private async Task<Database.Rezervacija> UcitajRezervacijuAsync(int id)
        {
            return await Context.Rezervacija
                .Include(x => x.Putovanje)
                .Include(x => x.Korisnik)
                .Include(x => x.Uplate)
                .AsSplitQuery()
                .FirstOrDefaultAsync(x => x.Id == id)
                ?? throw new NotFoundException("Rezervacija ne postoji.");
        }

        private async Task ProvjeriDaNijeEvidentiranoAsync(string paymentIntentId)
        {
            if (await Context.Uplate.AnyAsync(x => x.StripePaymentIntentId == paymentIntentId))
            {
                throw new UserException("Ovo plaćanje je već evidentirano.");
            }
        }
    }
}
