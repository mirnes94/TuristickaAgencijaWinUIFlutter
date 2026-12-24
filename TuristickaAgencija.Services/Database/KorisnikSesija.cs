namespace TuristickaAgencija.Services.Database
{
    public class KorisnikSesija
    {
        public int Id { get; set; }
        public int KorisnikId { get; set; }
        public string RefreshTokenHash { get; set; }
        public DateTime Kreirana { get; set; }
        public DateTime Istice { get; set; }
        public DateTime? Opozvana { get; set; }

        public virtual Korisnici Korisnik { get; set; }
    }
}
