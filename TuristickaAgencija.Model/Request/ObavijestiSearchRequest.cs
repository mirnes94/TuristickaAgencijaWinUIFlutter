namespace TuristickaAgencija.Model.Request
{
    public class ObavijestiSearchRequest : BaseSearchRequest
    {
        public int? KorisnikId { get; set; }
        public bool? Sistemska { get; set; }
        public string Naziv { get; set; }
    }
}
