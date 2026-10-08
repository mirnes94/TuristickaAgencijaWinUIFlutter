using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TuristickaAgencija.Model;
using TuristickaAgencija.Model.Preporuke;
using TuristickaAgencija.Services.RecommenderService;
using TuristickaAgencija.WebAPI.Security;

namespace TuristickaAgencija.WebAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class RecommenderController : ControllerBase
    {
        private readonly IRecommenderService _service;

        public RecommenderController(IRecommenderService service)
        {
            _service = service;
        }

        [HttpGet("Moje")]
        public Task<List<Model.Putovanja>> Moje([FromQuery] int? broj)
        {
            return _service.PreporucenaPutovanjaAsync(User.KorisnikId(), broj);
        }

        [HttpGet("GetRecommendedPutovanja/{putovanjeId:int}")]
        public Task<List<Model.Putovanja>> GetRecommendedPutovanja(int putovanjeId)
        {
            return _service.PreporucenaPutovanjaAsync(User.KorisnikId(), null, putovanjeId);
        }

        [HttpGet("Korisnik/{korisnikId:int}")]
        [Authorize(Roles = UlogeNazivi.Admin)]
        public Task<PreporukaRezultat> ZaKorisnika(int korisnikId, [FromQuery] int? broj)
        {
            return _service.PreporuciAsync(korisnikId, broj);
        }
    }
}
