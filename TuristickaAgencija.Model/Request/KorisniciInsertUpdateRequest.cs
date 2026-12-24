using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace TuristickaAgencija.Model.Request
{
    public class KorisniciInsertUpdateRequest
    {
        [Required(ErrorMessage = "Polje je obavezno.")]
        [StringLength(50, MinimumLength = 2, ErrorMessage = "Ime mora imati izmedju 2 i 50 znakova.")]
        public string Ime { get; set; }

        [Required(ErrorMessage = "Polje je obavezno.")]
        [StringLength(50, MinimumLength = 2, ErrorMessage = "Prezime mora imati izmedju 2 i 50 znakova.")]
        public string Prezime { get; set; }

        [Required(ErrorMessage = "Polje je obavezno.")]
        [EmailAddress(ErrorMessage = "Unesite validan email (npr. ime@domena.com).")]
        public string Email { get; set; }

        [Required(ErrorMessage = "Polje je obavezno.")]
        [RegularExpression(@"^\+?\d{6,15}$", ErrorMessage = "Telefon mora imati 6-15 cifara (npr. 061123456).")]
        public string Telefon { get; set; }

        [Required(ErrorMessage = "Polje je obavezno.")]
        [StringLength(50, MinimumLength = 4, ErrorMessage = "Korisnicko ime mora imati izmedju 4 i 50 znakova.")]
        public string KorisnickoIme { get; set; }

        [RegularExpression(@"^\d{13}$", ErrorMessage = "JMBG mora imati tačno 13 cifara.")]
        public string Jmbg { get; set; }

        public DateTime? DatumRodjenja { get; set; }

        [StringLength(100, MinimumLength = 2, ErrorMessage = "Mjesto rođenja mora imati između 2 i 100 znakova.")]
        public string MjestoRodjenja { get; set; }

        [StringLength(200, MinimumLength = 3, ErrorMessage = "Adresa mora imati između 3 i 200 znakova.")]
        public string Adresa { get; set; }

        [SlikaFormat]
        public byte[] Slika { get; set; }

        public string Password { get; set; }
        public string PasswordConfirmation { get; set; }

        public string StaraLozinka { get; set; }

        public bool Status { get; set; }
        public List<int> Uloge { get; set; } = new List<int>();
    }
}
