using System;

namespace TuristickaAgencija.Model
{
    public class RezervacijaHistorija
    {
        public int Id { get; set; }
        public string StariStatus { get; set; }
        public string NoviStatus { get; set; }
        public DateTime Datum { get; set; }
        public string Izvrsio { get; set; }
        public string Razlog { get; set; }
    }
}
