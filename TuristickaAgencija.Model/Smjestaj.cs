namespace TuristickaAgencija.Model
{
    public class Smjestaj
    {
        public int Id { get; set; }
        public string NazivSmjestaja { get; set; }
        public string OpisSmjestaja { get; set; }
        public float CijenaNocenja { get; set; }
        public string TipSobe { get; set; }
        public bool ImaSliku { get; set; }
    }
}
