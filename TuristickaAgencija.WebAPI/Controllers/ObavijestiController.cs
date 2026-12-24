using Microsoft.AspNetCore.Mvc;
using TuristickaAgencija.Model;
using TuristickaAgencija.Model.Request;
using TuristickaAgencija.Services.Exceptions;
using TuristickaAgencija.Services.Obavijesti;
using TuristickaAgencija.WebAPI.Security;

namespace TuristickaAgencija.WebAPI.Controllers
{
    public class ObavijestiController : AdminCRUDController<Model.Obavijesti, ObavijestiSearchRequest, ObavijestiInsertUpdateRequest, ObavijestiInsertUpdateRequest>
    {
        private readonly IObavijestiService _service;

        public ObavijestiController(IObavijestiService service) : base(service)
        {
            _service = service;
        }

        public override Task<PageResult<Model.Obavijesti>> Get([FromQuery] ObavijestiSearchRequest search)
        {
            if (!User.JeAdmin())
            {
                search.KorisnikId = User.KorisnikId();
            }
            return base.Get(search);
        }

        public override async Task<Model.Obavijesti> GetById(int id)
        {
            var obavijest = await base.GetById(id);
            if (!User.JeAdmin() && obavijest.KorisnikId != null && obavijest.KorisnikId != User.KorisnikId())
            {
                throw new ForbiddenException("Nemate pravo pristupa ovom zapisu.");
            }
            return obavijest;
        }

        public override async Task<IActionResult> Slika(int id)
        {
            await GetById(id);
            return await base.Slika(id);
        }

        [HttpGet("BrojNeprocitanih")]
        public Task<int> BrojNeprocitanih()
        {
            return _service.BrojNeprocitanihAsync(User.KorisnikId());
        }

        [HttpPost("{id:int}/Procitana")]
        public async Task<IActionResult> Procitana(int id)
        {
            await _service.OznaciProcitanuAsync(id, User.KorisnikId());
            return NoContent();
        }

        [HttpPost("ProcitaneSve")]
        public async Task<IActionResult> ProcitaneSve()
        {
            await _service.OznaciSveProcitaneAsync(User.KorisnikId());
            return NoContent();
        }
    }
}
