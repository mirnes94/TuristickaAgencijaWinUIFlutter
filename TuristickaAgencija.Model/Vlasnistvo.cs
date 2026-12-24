namespace TuristickaAgencija.Model
{
    public interface IKorisnikovZapis
    {
        int? VlasnikId { get; }
    }

    public interface IKorisnikovaPretraga
    {
        int? KorisnikId { get; set; }
    }

    public interface IKorisnikovZahtjev
    {
        int KorisnikId { get; set; }
    }
}
