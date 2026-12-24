namespace TuristickaAgencija.Model
{
    public static class UlogeNazivi
    {
        public const string Admin = "Admin";
        public const string Klijent = "Klijent";
    }

    public static class StatusRezervacije
    {
        public const string UObradi = "U obradi";
        public const string Potvrdjeno = "Potvrđeno";
        public const string Otkazano = "Otkazano";
        public const string Zavrseno = "Završeno";
    }

    public static class AkcijeRezervacije
    {
        public const string Izmijeni = "Izmijeni";
        public const string Uplati = "Uplati";
        public const string Potvrdi = "Potvrdi";
        public const string Otkazi = "Otkazi";
        public const string Zavrsi = "Zavrsi";
    }

    public static class StatusPovrata
    {
        public const string NaCekanju = "Na čekanju";
        public const string ZaIsplatu = "Za isplatu u poslovnici";
        public const string Izvrsen = "Izvršen";
    }

    public static class PravilaRezervacije
    {
        public const int RokZaUplatuSati = 48;
        public const int NajmanjaPrvaUplataPosto = 50;
        public const double NajmanjaUplataKm = 1;
        public const int RokZaOtkazivanjeSati = 24;
        public const int PovratNepotpunoPlacenaPosto = 80;
        public const int PovratPotvrdjenaPosto = 70;
        public const int PovratOtkazalaAgencijaPosto = 100;
    }
}
