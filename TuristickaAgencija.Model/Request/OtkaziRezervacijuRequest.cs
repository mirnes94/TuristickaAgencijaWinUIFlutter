using System.ComponentModel.DataAnnotations;

namespace TuristickaAgencija.Model.Request
{
    public class OtkaziRezervacijuRequest
    {
        [StringLength(500, ErrorMessage = "Razlog može imati najviše 500 znakova.")]
        public string Razlog { get; set; }
    }
}
