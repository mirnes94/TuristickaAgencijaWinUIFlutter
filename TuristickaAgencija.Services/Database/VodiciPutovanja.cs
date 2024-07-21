using System;
using System.Collections.Generic;


namespace TuristickaAgencija.Services.Database
{
    public partial class VodiciPutovanja
    {
        public int Id { get; set; }
        public int VodicId { get; set; }
        public int PutovanjeId { get; set; }

        public virtual Putovanja Putovanje { get; set; }
        public virtual Vodic Vodic { get; set; }
    }
}
