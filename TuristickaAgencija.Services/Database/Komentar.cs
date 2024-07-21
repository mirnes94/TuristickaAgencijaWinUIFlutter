using System;
using System.Collections.Generic;


namespace TuristickaAgencija.Services.Database
{
    public partial class Komentar
    {
        public int Id { get; set; }
        public int PutovanjeId { get; set; }
        public int KorisnikId { get; set; }
        public DateTime Datum { get; set; }
        public string Sadrzaj { get; set; }

        public virtual Korisnici Korisnik { get; set; }
        public virtual Putovanja Putovanje { get; set; }
    }
}
