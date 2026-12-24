using System;

namespace TuristickaAgencija.Model.Request
{
    public class UplateSearchRequest : BaseSearchRequest, IKorisnikovaPretraga
    {
        public int? KorisnikId { get; set; }
        public int? RezervacijaId { get; set; }
        public string Tekst { get; set; }
        public double? IznosOd { get; set; }
        public double? IznosDo { get; set; }
        public DateTime? DatumOd { get; set; }
        public DateTime? DatumDo { get; set; }
    }
}
