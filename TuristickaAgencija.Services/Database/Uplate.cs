namespace TuristickaAgencija.Services.Database
{
    public partial class Uplate
    {
        public int Id { get; set; }
        public DateTime Datum { get; set; }
        public double Iznos { get; set; }
        public int RezervacijaId { get; set; }
        public int KorisnikId { get; set; }

        public string StripePaymentIntentId { get; set; }

        public double? IznosUValuti { get; set; }
        public string Valuta { get; set; }

        public virtual Rezervacija Rezervacija { get; set; }
        public virtual Korisnici Korisnik { get; set; }
    }
}
