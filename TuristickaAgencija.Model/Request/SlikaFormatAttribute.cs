using System.ComponentModel.DataAnnotations;

namespace TuristickaAgencija.Model.Request
{
    public class SlikaFormatAttribute : ValidationAttribute
    {
        private const int NajvecaVelicina = 5 * 1024 * 1024;

        protected override ValidationResult IsValid(object value, ValidationContext validationContext)
        {
            var slika = value as byte[];
            if (slika == null || slika.Length == 0)
            {
                return ValidationResult.Success;
            }
            if (slika.Length > NajvecaVelicina)
            {
                return new ValidationResult("Slika može imati najviše 5 MB.");
            }
            return VrstaSlike(slika) == null
                ? new ValidationResult("Odabrani fajl nije slika (dozvoljeni su JPG, PNG, GIF i WebP).")
                : ValidationResult.Success;
        }

        public static string VrstaSlike(byte[] b)
        {
            if (b == null || b.Length < 12) return null;
            if (b[0] == 0xFF && b[1] == 0xD8 && b[2] == 0xFF) return "image/jpeg";
            if (b[0] == 0x89 && b[1] == 0x50 && b[2] == 0x4E && b[3] == 0x47) return "image/png";
            if (b[0] == 0x47 && b[1] == 0x49 && b[2] == 0x46) return "image/gif";
            if (b[0] == 0x52 && b[1] == 0x49 && b[2] == 0x46 && b[3] == 0x46
                && b[8] == 0x57 && b[9] == 0x45 && b[10] == 0x42 && b[11] == 0x50) return "image/webp";
            return null;
        }
    }
}
