namespace TuristickaAgencija.Model.Request
{
    public class ListaZeljaSearchRequest : BaseSearchRequest, IKorisnikovaPretraga
    {
        public int? PutovanjeId { get; set; }
        public int? KorisnikId { get; set; }
    }
}
