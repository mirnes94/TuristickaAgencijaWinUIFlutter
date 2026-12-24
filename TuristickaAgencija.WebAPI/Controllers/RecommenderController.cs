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
        public async Task<List<PreporucenoPutovanje>> Moje([FromQuery] int? broj)
        {
            return (await _service.PreporuciAsync(User.KorisnikId(), broj)).Preporuke;
        }

        [HttpGet("GetRecommendedPutovanja/{putovanjeId:int}")]
        public async Task<List<PreporucenoPutovanje>> GetRecommendedPutovanja(int putovanjeId)
        {
            return (await _service.PreporuciAsync(User.KorisnikId(), null, putovanjeId)).Preporuke;
        }

        [HttpGet("Korisnik/{korisnikId:int}")]
        [Authorize(Roles = UlogeNazivi.Admin)]
        public Task<PreporukaRezultat> ZaKorisnika(int korisnikId, [FromQuery] int? broj)
        {
            return _service.PreporuciAsync(korisnikId, broj);
        }
    }
}
