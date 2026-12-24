using TuristickaAgencija.Model.Request;
using TuristickaAgencija.Services.Base;

namespace TuristickaAgencija.Services.Uplate
{
    public interface IUplateService : IReadService<Model.Uplate, UplateSearchRequest>
    {
        Task<Model.Uplate> EvidentirajOnlineAsync(UplateInsertUpdateRequest request, int korisnikId);
        Task<Model.Uplate> EvidentirajUPoslovniciAsync(UplateInsertUpdateRequest request);
        Task StornirajAsync(int id, int prijavljeniId);
    }
}
