namespace TuristickaAgencija.Services.Database
{
    public class ObavijestiProcitane
    {
        public int Id { get; set; }
        public int ObavijestId { get; set; }
        public int KorisnikId { get; set; }
        public DateTime Datum { get; set; }

        public virtual Obavijesti Obavijest { get; set; }
        public virtual Korisnici Korisnik { get; set; }
    }
}
