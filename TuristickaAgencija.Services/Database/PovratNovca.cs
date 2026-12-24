namespace TuristickaAgencija.Services.Database
{
    public class PovratNovca
    {
        public int Id { get; set; }
        public int RezervacijaId { get; set; }
        public int UplataId { get; set; }
        public double Iznos { get; set; }
        public int Procenat { get; set; }
        public DateTime Datum { get; set; }
        public string Status { get; set; }
        public string StripeRefundId { get; set; }

        public virtual Rezervacija Rezervacija { get; set; }
        public virtual Uplate Uplata { get; set; }
    }
}
