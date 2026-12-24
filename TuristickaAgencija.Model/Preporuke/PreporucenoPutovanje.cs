using System.Collections.Generic;

namespace TuristickaAgencija.Model.Preporuke
{
    public class PreporucenoPutovanje
    {
        public Putovanja Putovanje { get; set; }

        public double PredvidjenaOcjena { get; set; }

        public int BrojSusjeda { get; set; }

        public string Objasnjenje { get; set; }

        public string Izvor { get; set; }
    }

    public class SlicanKorisnik
    {
        public int KorisnikId { get; set; }
        public string ImePrezime { get; set; }
        public double Slicnost { get; set; }
        public int ZajednickihOcjena { get; set; }
    }

    public class PreporukaRezultat
    {
        public int KorisnikId { get; set; }
        public string KorisnikImePrezime { get; set; }
        public double ProsjecnaOcjenaKorisnika { get; set; }
        public int BrojOcjenaKorisnika { get; set; }
        public List<SlicanKorisnik> Susjedi { get; set; } = new List<SlicanKorisnik>();
        public List<PreporucenoPutovanje> Preporuke { get; set; } = new List<PreporucenoPutovanje>();
    }
}
