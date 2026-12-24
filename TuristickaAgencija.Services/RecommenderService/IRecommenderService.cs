using TuristickaAgencija.Model.Preporuke;

namespace TuristickaAgencija.Services.RecommenderService
{
    public interface IRecommenderService
    {
        Task<PreporukaRezultat> PreporuciAsync(int korisnikId, int? brojPreporuka = null, int? iskljuciPutovanjeId = null);
    }
}
