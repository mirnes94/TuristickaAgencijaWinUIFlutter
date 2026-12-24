using TuristickaAgencija.Model.Izvjestaji;

namespace TuristickaAgencija.Services.Izvjestaji
{
    public interface IIzvjestajService
    {
        Task<UplateIzvjestaj> UplateZaMjesecAsync(int godina, int mjesec);
        Task<PopunjenostIzvjestaj> PopunjenostAsync(DateTime od, DateTime doDatuma);
        Task<DashboardStatistika> DashboardAsync();
    }
}
