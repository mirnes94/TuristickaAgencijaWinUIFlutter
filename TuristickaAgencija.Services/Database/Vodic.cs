using System;
using System.Collections.Generic;


namespace TuristickaAgencija.Services.Database
{
    public partial class Vodic
    {
        public Vodic()
        {
            VodiciPutovanja = new HashSet<VodiciPutovanja>();
        }

        public int Id { get; set; }
        public string Ime { get; set; }
        public string Prezime { get; set; }
        public string Kontakt { get; set; }
        public string Jmbg { get; set; }
        public byte[] Slika { get; set; }

        public virtual ICollection<VodiciPutovanja> VodiciPutovanja { get; set; }
    }
}
