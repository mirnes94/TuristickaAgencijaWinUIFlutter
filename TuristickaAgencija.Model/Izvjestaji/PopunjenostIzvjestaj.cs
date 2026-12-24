using System;
using System.Collections.Generic;

namespace TuristickaAgencija.Model.Izvjestaji
{
    public class PopunjenostIzvjestaj
    {
        public DateTime DatumOd { get; set; }
        public DateTime DatumDo { get; set; }
        public int UkupnoMjesta { get; set; }
        public int RezervisanoMjesta { get; set; }
        public double Popunjenost { get; set; }
        public int OtkazanihRezervacija { get; set; }
        public double Prihod { get; set; }
        public List<PopunjenostStavka> Stavke { get; set; } = new List<PopunjenostStavka>();
    }

    public class PopunjenostStavka
    {
        public string Putovanje { get; set; }
        public string Destinacija { get; set; }
        public DateTime DatumPolaska { get; set; }
        public int BrojMjesta { get; set; }
        public int RezervisanoMjesta { get; set; }
        public double Popunjenost { get; set; }
        public int OtkazanihRezervacija { get; set; }
        public double Prihod { get; set; }
    }
}
