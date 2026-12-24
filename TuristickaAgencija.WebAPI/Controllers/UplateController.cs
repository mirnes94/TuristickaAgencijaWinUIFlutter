using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TuristickaAgencija.Model;
using TuristickaAgencija.Model.Request;
using TuristickaAgencija.Services.Exceptions;
using TuristickaAgencija.Services.Placanje;
using TuristickaAgencija.Services.Uplate;
using TuristickaAgencija.WebAPI.Security;

namespace TuristickaAgencija.WebAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class UplateController : ControllerBase
    {
        private readonly IUplateService _service;
        private readonly IPlacanjeService _placanje;

        public UplateController(IUplateService service, IPlacanjeService placanje)
        {
            _service = service;
            _placanje = placanje;
        }

        [HttpGet]
        public Task<PageResult<Model.Uplate>> Get([FromQuery] UplateSearchRequest search)
        {
            if (!User.JeAdmin())
            {
                search.KorisnikId = User.KorisnikId();
            }
            return _service.GetAsync(search);
        }

        [HttpGet("{id:int}")]
        public async Task<Model.Uplate> GetById(int id)
        {
            var uplata = await _service.GetByIdAsync(id);
            if (!User.JeAdmin() && uplata.KorisnikId != User.KorisnikId())
            {
                throw new ForbiddenException("Nemate pravo pristupa ovom zapisu.");
            }
            return uplata;
        }

        [HttpPost]
        public Task<Model.Uplate> Insert([FromBody] UplateInsertUpdateRequest request)
        {
            return User.JeAdmin()
                ? _service.EvidentirajUPoslovniciAsync(request)
                : _service.EvidentirajOnlineAsync(request, User.KorisnikId());
        }

        [HttpPost("PaymentIntent")]
        public Task<PaymentIntentOdgovor> PaymentIntent([FromBody] PaymentIntentRequest request)
        {
            return _placanje.KreirajPaymentIntentAsync(request, User.KorisnikId());
        }

        [HttpDelete("{id:int}")]
        [Authorize(Roles = UlogeNazivi.Admin)]
        public async Task<IActionResult> Storniraj(int id)
        {
            await _service.StornirajAsync(id, User.KorisnikId());
            return NoContent();
        }
    }
}
