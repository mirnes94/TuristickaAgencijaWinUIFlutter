using TuristickaAgencija.Model.Request;
using TuristickaAgencija.Services.Base;

namespace TuristickaAgencija.Services.Korisnici
{
    public interface IKorisniciService
        : ICRUDService<Model.Korisnici, KorisniciSearchRequest, KorisniciInsertUpdateRequest, KorisniciInsertUpdateRequest>
    {
        Task<Model.Korisnici> AuthenticateAsync(string username, string password);

        Task<Model.Korisnici> RegistrujAsync(KorisniciInsertUpdateRequest request);

        Task<bool> PotvrdiAsync(string username, string token);

        Task<Model.Korisnici> UpdateProfilAsync(int id, KorisniciInsertUpdateRequest request);
    }
}
