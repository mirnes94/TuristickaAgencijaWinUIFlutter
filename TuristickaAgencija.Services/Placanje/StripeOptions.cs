namespace TuristickaAgencija.Services.Placanje
{
    public class StripeOptions
    {
        public const string Sekcija = "Stripe";

        public string SecretKey { get; set; }
        public string PublishableKey { get; set; }
        public string Valuta { get; set; } = "usd";
    }
}
