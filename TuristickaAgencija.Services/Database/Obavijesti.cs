using System;
using System.Collections.Generic;


namespace TuristickaAgencija.Services.Database
{
    public partial class Obavijesti
    {
        public int Id { get; set; }
        public string Naziv { get; set; }
        public string Sadrzaj { get; set; }
        public int? KorisnikId { get; set; }
        public DateTime Datum { get; set; }

        public virtual Korisnici Korisnik { get; set; }
    }
}
