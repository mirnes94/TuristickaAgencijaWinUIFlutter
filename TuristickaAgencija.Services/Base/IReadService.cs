using TuristickaAgencija.Model;
using TuristickaAgencija.Model.Request;

namespace TuristickaAgencija.Services.Base
{
    public interface IReadService<TModel, TSearch> where TSearch : BaseSearchRequest
    {
        Task<PageResult<TModel>> GetAsync(TSearch search);
        Task<TModel> GetByIdAsync(int id);

        Task<byte[]> GetSlikaAsync(int id);
    }

    public interface ICRUDService<TModel, TSearch, TInsert, TUpdate> : IReadService<TModel, TSearch>
        where TSearch : BaseSearchRequest
    {
        Task<TModel> InsertAsync(TInsert request);
        Task<TModel> UpdateAsync(int id, TUpdate request);
        Task DeleteAsync(int id);
    }
}
