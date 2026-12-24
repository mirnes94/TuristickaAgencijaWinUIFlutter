using Microsoft.AspNetCore.Mvc;
using TuristickaAgencija.Model;
using TuristickaAgencija.Model.Request;
using TuristickaAgencija.Services.Vodic;
using TuristickaAgencija.WebAPI.Security;

namespace TuristickaAgencija.WebAPI.Controllers
{
    public class VodicController : AdminCRUDController<Model.Vodic, VodicSearchRequest, VodicInsertUpdateRequest, VodicInsertUpdateRequest>
    {
        public VodicController(IVodicService service) : base(service)
        {
        }

        public override async Task<PageResult<Model.Vodic>> Get([FromQuery] VodicSearchRequest search)
        {
            var rezultat = await base.Get(search);
            rezultat.Items.ForEach(SakrijLicnePodatke);
            return rezultat;
        }

        public override async Task<Model.Vodic> GetById(int id)
        {
            var vodic = await base.GetById(id);
            SakrijLicnePodatke(vodic);
            return vodic;
        }

        private void SakrijLicnePodatke(Model.Vodic vodic)
        {
            if (!User.JeAdmin())
            {
                vodic.Jmbg = null;
            }
        }
    }
}
