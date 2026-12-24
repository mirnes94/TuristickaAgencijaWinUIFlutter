using System;

namespace TuristickaAgencija.Model.Messages
{
    public class NotifikacijaPoruka
    {
        public const string RedPoruka = "turisticka-agencija.notifikacije";

        public string Tip { get; set; }
        public string PrimalacEmail { get; set; }
        public string PrimalacIme { get; set; }
        public string Naslov { get; set; }
        public string Sadrzaj { get; set; }
        public string Link { get; set; }
        public string LinkTekst { get; set; }
    }

    public static class TipNotifikacije
    {
        public const string Registracija = "Registracija";
        public const string ResetLozinke = "ResetLozinke";
        public const string Obavijest = "Obavijest";
        public const string Rezervacija = "Rezervacija";
        public const string Uplata = "Uplata";
    }
}
