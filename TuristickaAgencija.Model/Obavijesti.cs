using System;

namespace TuristickaAgencija.Model
{
    public class Obavijesti
    {
        public int Id { get; set; }
        public string Naziv { get; set; }
        public string Sadrzaj { get; set; }
        public int? KorisnikId { get; set; }
        public DateTime Datum { get; set; }

        public bool ImaSliku { get; set; }
        public bool Sistemska { get; set; }
        public bool Procitana { get; set; }

        public string KorisnikImePrezime { get; set; }
    }
}
