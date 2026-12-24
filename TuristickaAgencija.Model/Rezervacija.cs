using System;
using System.Collections.Generic;

namespace TuristickaAgencija.Model
{
    public partial class Rezervacija : IKorisnikovZapis
    {
        public int Id { get; set; }
        public string Ime { get; set; }
        public int? KorisnikId { get; set; }
        public int? PutovanjeId { get; set; }
        public DateTime DatumRezervacije { get; set; }
        public int BrojOsoba { get; set; }
        public string Status { get; set; }
        public string Napomena { get; set; }

        public int? VodicId { get; set; }
        public string VodicImePrezime { get; set; }
        public string RazlogOtkazivanja { get; set; }

        public string KorisnikImePrezime { get; set; }
        public string PutovanjeNaziv { get; set; }
        public DateTime? DatumPolaska { get; set; }
        public DateTime? DatumDolaska { get; set; }
        public double UkupnaCijena { get; set; }
        public double Uplaceno { get; set; }

        public double Povrat { get; set; }
        public string StatusPovrata { get; set; }
        public List<string> DozvoljeneAkcije { get; set; } = new List<string>();

        int? IKorisnikovZapis.VlasnikId => KorisnikId;
    }
}
