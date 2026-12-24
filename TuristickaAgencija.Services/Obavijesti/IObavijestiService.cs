using TuristickaAgencija.Model.Request;
using TuristickaAgencija.Services.Base;

namespace TuristickaAgencija.Services.Obavijesti
{
    public interface IObavijestiService
        : ICRUDService<Model.Obavijesti, ObavijestiSearchRequest, ObavijestiInsertUpdateRequest, ObavijestiInsertUpdateRequest>
    {
        Task<int> BrojNeprocitanihAsync(int korisnikId);
        Task OznaciProcitanuAsync(int obavijestId, int korisnikId);
        Task OznaciSveProcitaneAsync(int korisnikId);
    }
}
