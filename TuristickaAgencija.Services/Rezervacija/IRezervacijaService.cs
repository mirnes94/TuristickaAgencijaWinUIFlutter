using TuristickaAgencija.Model.Request;
using TuristickaAgencija.Services.Base;

namespace TuristickaAgencija.Services.Rezervacija
{
    public interface IRezervacijaService : IReadService<Model.Rezervacija, RezervacijaSearchRequest>
    {
        Task<Model.Rezervacija> KreirajAsync(RezervacijaInsertUpdateRequest request, int prijavljeniId);
        Task<Model.Rezervacija> IzmijeniAsync(int id, RezervacijaInsertUpdateRequest request);
        Task<List<Model.RezervacijaHistorija>> HistorijaAsync(int id);
    }
}
