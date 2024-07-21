using System;
using System.Collections.Generic;


namespace TuristickaAgencija.Services.Database
{
    public partial class Smjestaj
    {
        public Smjestaj()
        {
            Putovanja = new HashSet<Putovanja>();
        }

        public int Id { get; set; }
        public string NazivSmjestaja { get; set; }
        public string OpisSmjestaja { get; set; }
        public float CijenaNocenja { get; set; }
        public string TipSobe { get; set; }
        public byte[] Slika { get; set; }

        public virtual ICollection<Putovanja> Putovanja { get; set; }
    }
}
