using System;
using System.Collections.Generic;


namespace TuristickaAgencija.Services.Database
{
    public partial class Firma
    {
        public Firma()
        {
            Prevoz = new HashSet<Prevoz>();
        }

        public int Id { get; set; }
        public string Naziv { get; set; }
        public int? GradId { get; set; }
        public string Adresa { get; set; }
        public string BrojZiroracuna { get; set; }

        public virtual Gradovi Grad { get; set; }
        public virtual ICollection<Prevoz> Prevoz { get; set; }
    }
}
