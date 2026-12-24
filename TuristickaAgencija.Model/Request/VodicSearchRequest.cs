namespace TuristickaAgencija.Model.Request
{
    public class VodicSearchRequest : BaseSearchRequest
    {
        public string Ime { get; set; }
        public string Prezime { get; set; }
    }
}
