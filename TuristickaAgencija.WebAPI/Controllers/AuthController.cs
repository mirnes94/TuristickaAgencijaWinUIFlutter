using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TuristickaAgencija.Model.Request;
using TuristickaAgencija.Services.Auth;
using TuristickaAgencija.WebAPI.Security;

namespace TuristickaAgencija.WebAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class AuthController : ControllerBase
    {
        private readonly IAuthService _service;

        public AuthController(IAuthService service)
        {
            _service = service;
        }

        [HttpPost("Prijava")]
        [AllowAnonymous]
        public Task<PrijavaOdgovor> Prijava([FromBody] PrijavaRequest request)
        {
            return _service.PrijavaAsync(request);
        }

        [HttpPost("Osvjezi")]
        [AllowAnonymous]
        public Task<PrijavaOdgovor> Osvjezi([FromBody] OsvjeziTokenRequest request)
        {
            return _service.OsvjeziAsync(request.RefreshToken);
        }

        [HttpPost("Odjava")]
        public async Task<IActionResult> Odjava()
        {
            await _service.OdjavaAsync(User.SesijaId());
            return NoContent();
        }

        [HttpPost("ZaboravljenaLozinka")]
        [AllowAnonymous]
        public async Task<IActionResult> ZaboravljenaLozinka([FromBody] ZaboravljenaLozinkaRequest request)
        {
            await _service.ZaboravljenaLozinkaAsync(request.Email);
            return NoContent();
        }

        [HttpPost("ResetLozinke")]
        [AllowAnonymous]
        public async Task<IActionResult> ResetLozinke([FromBody] ResetLozinkeRequest request)
        {
            await _service.ResetLozinkeAsync(request);
            return NoContent();
        }
    }
}
