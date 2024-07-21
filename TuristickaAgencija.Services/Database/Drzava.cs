using System;
using System.Collections.Generic;


namespace TuristickaAgencija.Services.Database
{
    public partial class Drzava
    {
        public Drzava()
        {
            Gradovi = new HashSet<Gradovi>();
        }

        public int Id { get; set; }
        public string Naziv { get; set; }

        public virtual ICollection<Gradovi> Gradovi { get; set; }
    }
}
