namespace TuristickaAgencija.Services.RecommenderService
{
    public class PreporukeOptions
    {
        public const string Sekcija = "Preporuke";

        public int BrojSusjeda { get; set; } = 5;

        public int MinZajednickihOcjena { get; set; } = 2;

        public double MinSlicnost { get; set; } = 0.0;

        public int BrojPreporuka { get; set; } = 5;
    }
}
