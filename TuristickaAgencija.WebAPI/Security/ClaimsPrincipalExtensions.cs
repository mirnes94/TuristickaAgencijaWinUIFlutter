using System.Security.Claims;
using TuristickaAgencija.Services.Security;

namespace TuristickaAgencija.WebAPI.Security
{
    public static class ClaimsPrincipalExtensions
    {
        public static int KorisnikId(this ClaimsPrincipal user) => Broj(user, ClaimTypes.NameIdentifier);

        public static int SesijaId(this ClaimsPrincipal user) => Broj(user, JwtOptions.ClaimSesija);

        public static bool JeAdmin(this ClaimsPrincipal user) => user.IsInRole(Model.UlogeNazivi.Admin);

        private static int Broj(ClaimsPrincipal user, string claim) =>
            int.TryParse(user.FindFirstValue(claim), out var id) ? id : 0;
    }
}
