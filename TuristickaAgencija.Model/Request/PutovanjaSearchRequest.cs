namespace TuristickaAgencija.Model.Request
{
    public class PutovanjaSearchRequest : BaseSearchRequest
    {
        public string NazivPutovanja { get; set; }
        public int? SmjestajId { get; set; }
        public int? GradId { get; set; }
        public bool? SamoBuduca { get; set; }
    }
}
