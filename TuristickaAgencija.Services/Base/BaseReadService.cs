using AutoMapper;
using AutoMapper.QueryableExtensions;
using Microsoft.EntityFrameworkCore;
using TuristickaAgencija.Model;
using TuristickaAgencija.Model.Request;
using TuristickaAgencija.Services.Database;
using TuristickaAgencija.Services.Exceptions;

namespace TuristickaAgencija.Services.Base
{
    public abstract class BaseReadService<TModel, TDb, TSearch> : IReadService<TModel, TSearch>
        where TModel : class
        where TDb : class
        where TSearch : BaseSearchRequest
    {
        protected readonly TuristickaAgencijaContext Context;
        protected readonly IMapper Mapper;

        protected BaseReadService(TuristickaAgencijaContext context, IMapper mapper)
        {
            Context = context;
            Mapper = mapper;
        }

        public virtual async Task<PageResult<TModel>> GetAsync(TSearch search)
        {
            var stranica = Math.Max(search?.Page ?? 1, 1);
            var velicina = Math.Clamp(search?.PageSize ?? BaseSearchRequest.PodrazumijevanaVelicina, 1, BaseSearchRequest.NajvecaVelicina);

            IQueryable<TDb> query = Context.Set<TDb>().AsNoTracking();
            if (search != null)
            {
                query = AddFilter(query, search);
            }

            var ukupno = await query.CountAsync();

            var stavke = await ((IOrderedQueryable<TDb>)AddOrder(query))
                .ThenBy(e => EF.Property<int>(e, "Id"))
                .Skip((int)Math.Min((long)(stranica - 1) * velicina, int.MaxValue))
                .Take(velicina)
                .ProjectTo<TModel>(Mapper.ConfigurationProvider)
                .AsSplitQuery()
                .ToListAsync();

            await DopuniAsync(stavke, search);

            return new PageResult<TModel> { Items = stavke, TotalCount = ukupno, Page = stranica, PageSize = velicina };
        }

        public virtual async Task<TModel> GetByIdAsync(int id)
        {
            var stavke = await Context.Set<TDb>().AsNoTracking()
                .Where(e => EF.Property<int>(e, "Id") == id)
                .OrderBy(e => EF.Property<int>(e, "Id"))
                .ProjectTo<TModel>(Mapper.ConfigurationProvider)
                .AsSplitQuery()
                .ToListAsync();

            if (stavke.Count == 0)
            {
                throw new NotFoundException("Traženi zapis ne postoji.");
            }

            await DopuniAsync(stavke, null);
            return stavke[0];
        }

        public virtual async Task<byte[]> GetSlikaAsync(int id)
        {
            if (Context.Model.FindEntityType(typeof(TDb))?.FindProperty("Slika") == null)
            {
                throw new NotFoundException("Slika ne postoji.");
            }

            var slika = await Context.Set<TDb>().AsNoTracking()
                .Where(e => EF.Property<int>(e, "Id") == id)
                .Select(e => EF.Property<byte[]>(e, "Slika"))
                .FirstOrDefaultAsync();

            return slika == null || slika.Length == 0
                ? throw new NotFoundException("Slika ne postoji.")
                : slika;
        }

        protected virtual IQueryable<TDb> AddFilter(IQueryable<TDb> query, TSearch search) => query;

        protected virtual IQueryable<TDb> AddOrder(IQueryable<TDb> query) => query.OrderBy(e => EF.Property<int>(e, "Id"));

        protected virtual Task DopuniAsync(List<TModel> stavke, TSearch search) => Task.CompletedTask;
    }
}
