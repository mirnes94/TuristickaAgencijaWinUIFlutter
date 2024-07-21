using System;
using System.Collections.Generic;


namespace TuristickaAgencija.Services.Database
{
    public partial class Gradovi
    {
        public Gradovi()
        {
            Firma = new HashSet<Firma>();
            Putovanja = new HashSet<Putovanja>();
        }

        public int Id { get; set; }
        public string NazivGrada { get; set; }
        public int DrzavaId { get; set; }

        public virtual Drzava Drzava { get; set; }
        public virtual ICollection<Firma> Firma { get; set; }
        public virtual ICollection<Putovanja> Putovanja { get; set; }
    }
}
