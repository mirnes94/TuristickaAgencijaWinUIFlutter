using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TuristickaAgencija.Model;
using TuristickaAgencija.Model.Request;
using TuristickaAgencija.Services.Exceptions;
using TuristickaAgencija.Services.Rezervacija;
using TuristickaAgencija.WebAPI.Security;

namespace TuristickaAgencija.WebAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class RezervacijaController : ControllerBase
    {
        private readonly IRezervacijaService _service;
        private readonly IRezervacijaTok _tok;

        public RezervacijaController(IRezervacijaService service, IRezervacijaTok tok)
        {
            _service = service;
            _tok = tok;
        }

        [HttpGet]
        public Task<PageResult<Model.Rezervacija>> Get([FromQuery] RezervacijaSearchRequest search)
        {
            if (!User.JeAdmin())
            {
                search.KorisnikId = User.KorisnikId();
            }
            return _service.GetAsync(search);
        }

        [HttpGet("{id:int}")]
        public async Task<Model.Rezervacija> GetById(int id)
        {
            var rezervacija = await _service.GetByIdAsync(id);
            if (!User.JeAdmin() && rezervacija.KorisnikId != User.KorisnikId())
            {
                throw new ForbiddenException("Nemate pravo pristupa ovom zapisu.");
            }
            return rezervacija;
        }

        [HttpGet("{id:int}/Historija")]
        public async Task<List<Model.RezervacijaHistorija>> Historija(int id)
        {
            await GetById(id);
            return await _service.HistorijaAsync(id);
        }

        [HttpPost]
        public Task<Model.Rezervacija> Insert([FromBody] RezervacijaInsertUpdateRequest request)
        {
            if (!User.JeAdmin())
            {
                request.KorisnikId = User.KorisnikId();
            }
            return _service.KreirajAsync(request, User.KorisnikId());
        }

        [HttpPut("{id:int}")]
        public async Task<Model.Rezervacija> Update(int id, [FromBody] RezervacijaInsertUpdateRequest request)
        {
            await GetById(id);
            if (!User.JeAdmin())
            {
                request.KorisnikId = User.KorisnikId();
            }
            return await _service.IzmijeniAsync(id, request);
        }

        [HttpPost("{id:int}/Otkazi")]
        public async Task<Model.Rezervacija> Otkazi(int id, [FromBody] OtkaziRezervacijuRequest request)
        {
            await _tok.OtkaziAsync(id, User.KorisnikId(), User.JeAdmin(), request.Razlog);
            return await _service.GetByIdAsync(id);
        }

        [HttpPost("{id:int}/Potvrdi")]
        [Authorize(Roles = UlogeNazivi.Admin)]
        public async Task<Model.Rezervacija> Potvrdi(int id)
        {
            await _tok.PotvrdiAsync(id, User.KorisnikId());
            return await _service.GetByIdAsync(id);
        }

        [HttpPost("{id:int}/Zavrsi")]
        [Authorize(Roles = UlogeNazivi.Admin)]
        public async Task<Model.Rezervacija> Zavrsi(int id)
        {
            await _tok.ZavrsiAsync(id, User.KorisnikId());
            return await _service.GetByIdAsync(id);
        }

        [HttpPost("{id:int}/PovratIsplacen")]
        [Authorize(Roles = UlogeNazivi.Admin)]
        public async Task<Model.Rezervacija> PovratIsplacen(int id)
        {
            await _tok.IsplatiPovratAsync(id);
            return await _service.GetByIdAsync(id);
        }
    }
}
