namespace TuristickaAgencija.Model.Request
{
    public class KorisniciSearchRequest : BaseSearchRequest
    {
        public string Ime { get; set; }
        public string Prezime { get; set; }
        public string KorisnickoIme { get; set; }
        public int? UlogaId { get; set; }
    }
}
