using System.ComponentModel.DataAnnotations;

namespace TuristickaAgencija.Model.Request
{
    public class PaymentIntentRequest
    {
        [Range(1, int.MaxValue, ErrorMessage = "Odaberite rezervaciju.")]
        public int RezervacijaId { get; set; }

        [Range(0.5, 1000000, ErrorMessage = "Iznos mora biti veći od 0,50 KM.")]
        public double Iznos { get; set; }
    }

    public class PaymentIntentOdgovor
    {
        public string PaymentIntentId { get; set; }
        public string ClientSecret { get; set; }
        public string PublishableKey { get; set; }

        public double Iznos { get; set; }

        public double IznosUValuti { get; set; }
        public string Valuta { get; set; }

        public double Kurs { get; set; }
    }
}
