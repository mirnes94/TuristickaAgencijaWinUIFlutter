using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace TuristickaAgencija.Services.Security
{
    public class JwtOptions
    {
        public const string Sekcija = "Jwt";
        public const string ClaimSesija = "sesija";

        public string Kljuc { get; set; }
        public string Izdavac { get; set; } = "turisticka-agencija-api";
        public string Publika { get; set; } = "turisticka-agencija-aplikacije";
        public int TrajanjeMinuta { get; set; } = 30;
        public int TrajanjeSesijeDana { get; set; } = 7;

        public SymmetricSecurityKey KljucZaPotpis() => new SymmetricSecurityKey(Encoding.UTF8.GetBytes(Kljuc));
    }
}
