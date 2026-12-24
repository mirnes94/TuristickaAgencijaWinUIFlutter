namespace TuristickaAgencija.Model.Request
{
    public class BaseSearchRequest
    {
        public const int PodrazumijevanaVelicina = 20;
        public const int NajvecaVelicina = 100;

        public int? Page { get; set; }
        public int? PageSize { get; set; }
    }
}
