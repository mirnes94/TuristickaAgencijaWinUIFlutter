using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Stripe;
using TuristickaAgencija.Model.Request;
using TuristickaAgencija.Services.Database;
using TuristickaAgencija.Services.Exceptions;
using TuristickaAgencija.Services.Rezervacija;

namespace TuristickaAgencija.Services.Placanje
{
    public record PotvrdjenoPlacanje(string PaymentIntentId, double IznosKm, double IznosUValuti, string Valuta);

    public interface IPlacanjeService
    {
        Task<PaymentIntentOdgovor> KreirajPaymentIntentAsync(PaymentIntentRequest request, int korisnikId);

        Task<PotvrdjenoPlacanje> ProvjeriPlacanjeAsync(string paymentIntentId, int korisnikId, int rezervacijaId);

        Task<string> VratiAsync(string paymentIntentId, double iznosUValuti, string kljuc);
    }

    public class PlacanjeService : IPlacanjeService
    {
        private const string MetaKorisnik = "korisnikId";
        private const string MetaRezervacija = "rezervacijaId";
        private const string MetaIznosKm = "iznosKm";
        private const int NajmanjeCenti = 50;

        private readonly TuristickaAgencijaContext _context;
        private readonly StripeOptions _options;

        public PlacanjeService(TuristickaAgencijaContext context, IOptions<StripeOptions> options)
        {
            _context = context;
            _options = options.Value;
        }

        public async Task<PaymentIntentOdgovor> KreirajPaymentIntentAsync(PaymentIntentRequest request, int korisnikId)
        {
            var client = KreirajKlijenta();
            var rezervacija = await _context.Rezervacija.AsNoTracking()
                .Include(x => x.Putovanje)
                .Include(x => x.Uplate)
                .FirstOrDefaultAsync(x => x.Id == request.RezervacijaId && x.KorisnikId == korisnikId)
                ?? throw new NotFoundException("Rezervacija ne postoji.");

            var iznosKm = Math.Round(request.Iznos, 2, MidpointRounding.AwayFromZero);
            rezervacija.ProvjeriUplatu(iznosKm);
            rezervacija.ProvjeriNajmanjuUplatu(iznosKm);
            rezervacija.ProvjeriRokZaUplatu(DateTime.Now);

            var centi = UCente(iznosKm);
            if (centi < NajmanjeCenti)
            {
                throw new UserException($"Najmanji iznos za plaćanje karticom je {NajmanjeCenti / 100.0 * _options.KmZaJedinicuValute:0.00} KM.");
            }

            try
            {
                var intent = await new PaymentIntentService(client).CreateAsync(new PaymentIntentCreateOptions
                {
                    Amount = centi,
                    Currency = _options.Valuta,
                    PaymentMethodTypes = new List<string> { "card" },
                    Metadata = new Dictionary<string, string>
                    {
                        { MetaKorisnik, korisnikId.ToString() },
                        { MetaRezervacija, rezervacija.Id.ToString() },
                        { MetaIznosKm, iznosKm.ToString("0.00", CultureInfo.InvariantCulture) }
                    }
                });

                return new PaymentIntentOdgovor
                {
                    PaymentIntentId = intent.Id,
                    ClientSecret = intent.ClientSecret,
                    PublishableKey = _options.PublishableKey,
                    Iznos = iznosKm,
                    IznosUValuti = centi / 100.0,
                    Valuta = _options.Valuta.ToUpperInvariant(),
                    Kurs = _options.KmZaJedinicuValute
                };
            }
            catch (StripeException)
            {
                throw new UserException("Plaćanje karticom trenutno nije dostupno. Pokušajte ponovo kasnije.");
            }
        }

        public async Task<PotvrdjenoPlacanje> ProvjeriPlacanjeAsync(string paymentIntentId, int korisnikId, int rezervacijaId)
        {
            if (string.IsNullOrWhiteSpace(paymentIntentId))
            {
                throw new UserException("Online uplata mora biti izvršena preko Stripe-a.");
            }

            PaymentIntent intent;
            try
            {
                intent = await new PaymentIntentService(KreirajKlijenta()).GetAsync(paymentIntentId);
            }
            catch (StripeException)
            {
                throw new UserException("Plaćanje nije pronađeno kod Stripe-a.");
            }

            if (intent.Status != "succeeded")
            {
                throw new UserException("Plaćanje nije uspješno završeno.");
            }
            if (intent.Metadata == null
                || !intent.Metadata.TryGetValue(MetaKorisnik, out var vlasnik) || vlasnik != korisnikId.ToString()
                || !intent.Metadata.TryGetValue(MetaRezervacija, out var rezervacija) || rezervacija != rezervacijaId.ToString()
                || !intent.Metadata.TryGetValue(MetaIznosKm, out var tekstIznosa)
                || !double.TryParse(tekstIznosa, NumberStyles.Float, CultureInfo.InvariantCulture, out var iznosKm))
            {
                throw new UserException("Plaćanje ne pripada ovoj rezervaciji.");
            }

            return new PotvrdjenoPlacanje(intent.Id, iznosKm, intent.AmountReceived / 100.0, intent.Currency.ToUpperInvariant());
        }

        public async Task<string> VratiAsync(string paymentIntentId, double iznosUValuti, string kljuc)
        {
            var refund = await new RefundService(KreirajKlijenta()).CreateAsync(
                new RefundCreateOptions { PaymentIntent = paymentIntentId, Amount = (long)Math.Round(iznosUValuti * 100, MidpointRounding.AwayFromZero) },
                new RequestOptions { IdempotencyKey = kljuc });
            if (refund.Status is "failed" or "canceled")
            {
                throw new StripeException($"Povrat {refund.Id} nije uspio: {refund.FailureReason}");
            }
            return refund.Id;
        }

        private long UCente(double iznosKm) =>
            (long)Math.Round(iznosKm / _options.KmZaJedinicuValute * 100, MidpointRounding.AwayFromZero);

        private StripeClient KreirajKlijenta()
        {
            if (string.IsNullOrWhiteSpace(_options.SecretKey))
            {
                throw new UserException("Online plaćanje nije konfigurisano (Stripe ključ nedostaje u .env fajlu).");
            }
            if (_options.KmZaJedinicuValute <= 0)
            {
                throw new UserException("Kurs za online plaćanje nije ispravno podešen.");
            }
            return new StripeClient(_options.SecretKey);
        }
    }
}
