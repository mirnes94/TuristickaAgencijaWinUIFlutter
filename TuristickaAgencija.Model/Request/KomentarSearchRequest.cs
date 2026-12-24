namespace TuristickaAgencija.Model.Request
{
    public class KomentarSearchRequest : BaseSearchRequest, IKorisnikovaPretraga
    {
        public int? PutovanjeId { get; set; }
        public int? KorisnikId { get; set; }
        public string Sadrzaj { get; set; }
    }
}
