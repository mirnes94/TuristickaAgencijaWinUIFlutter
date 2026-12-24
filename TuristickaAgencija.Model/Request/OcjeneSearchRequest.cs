namespace TuristickaAgencija.Model.Request
{
    public class OcjeneSearchRequest : BaseSearchRequest, IKorisnikovaPretraga
    {
        public int? PutovanjeId { get; set; }
        public int? KorisnikId { get; set; }
        public int? Ocjena { get; set; }
    }
}
