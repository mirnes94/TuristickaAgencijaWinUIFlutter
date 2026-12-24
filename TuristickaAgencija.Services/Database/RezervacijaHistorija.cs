namespace TuristickaAgencija.Services.Database
{
    public class RezervacijaHistorija
    {
        public int Id { get; set; }
        public int RezervacijaId { get; set; }
        public string StariStatus { get; set; }
        public string NoviStatus { get; set; }
        public DateTime Datum { get; set; }
        public int? KorisnikId { get; set; }
        public string Razlog { get; set; }

        public virtual Rezervacija Rezervacija { get; set; }
        public virtual Korisnici Korisnik { get; set; }
    }
}
