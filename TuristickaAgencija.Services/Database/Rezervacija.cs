namespace TuristickaAgencija.Services.Database
{
    public partial class Rezervacija
    {
        public Rezervacija()
        {
            Uplate = new HashSet<Uplate>();
        }

        public int Id { get; set; }
        public string Ime { get; set; }
        public int? KorisnikId { get; set; }
        public int? PutovanjeId { get; set; }
        public DateTime DatumRezervacije { get; set; }
        public int BrojOsoba { get; set; }
        public string Status { get; set; }
        public string Napomena { get; set; }

        public double CijenaPoOsobi { get; set; }
        public int? VodicId { get; set; }
        public string RazlogOtkazivanja { get; set; }
        public DateTime DatumIzmjene { get; set; }
        public byte[] Verzija { get; set; }

        public virtual Vodic Vodic { get; set; }
        public virtual ICollection<PovratNovca> Povrati { get; set; } = new HashSet<PovratNovca>();
        public virtual ICollection<RezervacijaHistorija> Historija { get; set; } = new HashSet<RezervacijaHistorija>();
        public virtual Korisnici Korisnik { get; set; }
        public virtual Putovanja Putovanje { get; set; }
        public virtual ICollection<Uplate> Uplate { get; set; }
    }
}
