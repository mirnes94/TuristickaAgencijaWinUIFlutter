using System;
using System.ComponentModel.DataAnnotations;

namespace TuristickaAgencija.Model.Request
{
    public class PrijavaRequest
    {
        [Required(ErrorMessage = "Unesite korisničko ime.")]
        public string KorisnickoIme { get; set; }

        [Required(ErrorMessage = "Unesite lozinku.")]
        public string Lozinka { get; set; }
    }

    public class OsvjeziTokenRequest
    {
        [Required(ErrorMessage = "Refresh token je obavezan.")]
        public string RefreshToken { get; set; }
    }

    public class PrijavaOdgovor
    {
        public string AccessToken { get; set; }
        public DateTime Istice { get; set; }
        public string RefreshToken { get; set; }
        public Korisnici Korisnik { get; set; }
    }

    public class ZaboravljenaLozinkaRequest
    {
        [Required(ErrorMessage = "Unesite email.")]
        [EmailAddress(ErrorMessage = "Unesite validan email (npr. ime@domena.com).")]
        public string Email { get; set; }
    }

    public class ResetLozinkeRequest
    {
        [Required(ErrorMessage = "Unesite email.")]
        [EmailAddress(ErrorMessage = "Unesite validan email (npr. ime@domena.com).")]
        public string Email { get; set; }

        [Required(ErrorMessage = "Unesite kod iz emaila.")]
        [RegularExpression(@"^\d{6}$", ErrorMessage = "Kod ima tačno 6 cifara.")]
        public string Kod { get; set; }

        [Required(ErrorMessage = "Unesite novu lozinku.")]
        [StringLength(100, MinimumLength = 4, ErrorMessage = "Lozinka mora imati najmanje 4 znaka.")]
        public string NovaLozinka { get; set; }

        [Compare(nameof(NovaLozinka), ErrorMessage = "Lozinka i potvrda lozinke se ne podudaraju.")]
        public string PotvrdaLozinke { get; set; }
    }
}
