namespace TuristickaAgencija.Services.Database
{
    public class ResetLozinke
    {
        public int Id { get; set; }
        public int KorisnikId { get; set; }
        public string KodHash { get; set; }
        public string KodSalt { get; set; }
        public DateTime Kreiran { get; set; }
        public DateTime Istice { get; set; }
        public int BrojPokusaja { get; set; }
        public bool Iskoristen { get; set; }

        public virtual Korisnici Korisnik { get; set; }
    }
}
