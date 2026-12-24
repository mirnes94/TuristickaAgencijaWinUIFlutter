using Microsoft.AspNetCore.Mvc;
using TuristickaAgencija.Model.Request;

namespace TuristickaAgencija.WebAPI.Controllers
{
    public static class SlikaExtensions
    {
        public static IActionResult SlikaRezultat(this ControllerBase controller, byte[] slika)
        {
            controller.Response.Headers.CacheControl = "private, no-cache";
            return controller.File(slika, SlikaFormatAttribute.VrstaSlike(slika) ?? "application/octet-stream");
        }
    }
}
