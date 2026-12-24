using System.Globalization;
using AutoMapper;
using AutoMapper.QueryableExtensions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using TuristickaAgencija.Model;
using TuristickaAgencija.Model.Preporuke;
using TuristickaAgencija.Services.Database;
using TuristickaAgencija.Services.Exceptions;

namespace TuristickaAgencija.Services.RecommenderService
{
    public class RecommenderService : IRecommenderService
    {
        public const string IzvorKolaborativno = "Kolaborativno";
        public const string IzvorPopularno = "Popularno";

        private readonly TuristickaAgencijaContext _context;
        private readonly IMapper _mapper;
        private readonly PreporukeOptions _options;

        public RecommenderService(TuristickaAgencijaContext context, IMapper mapper, IOptions<PreporukeOptions> options)
        {
            _context = context;
            _mapper = mapper;
            _options = options.Value;
        }

        public async Task<PreporukaRezultat> PreporuciAsync(int korisnikId, int? brojPreporuka = null, int? iskljuciPutovanjeId = null)
        {
            var korisnik = await _context.Korisnici.AsNoTracking().FirstOrDefaultAsync(x => x.Id == korisnikId);
            if (korisnik == null)
            {
                throw new NotFoundException("Korisnik ne postoji.");
            }

            var broj = brojPreporuka.GetValueOrDefault(_options.BrojPreporuka);
            if (broj <= 0)
            {
                broj = _options.BrojPreporuka;
            }

            var ocjene = await _context.Ocjene
                .AsNoTracking()
                .Where(x => x.Putovanje.GradId != null)
                .Select(x => new { x.KorisnikId, DestinacijaId = x.Putovanje.GradId.Value, x.Ocjena })
                .ToListAsync();

            var matrica = UserBasedCollaborativeFiltering.KreirajMatricu(
                ocjene.Select(x => (x.KorisnikId, x.DestinacijaId, (double)x.Ocjena)));
            matrica.TryGetValue(korisnikId, out var mojeOcjene);

            var najranijiPolazak = DateTime.Now.AddHours(PravilaRezervacije.RokZaUplatuSati);
            var rezervisane = await _context.Rezervacija
                .AsNoTracking()
                .Where(x => x.KorisnikId == korisnikId && x.Status != StatusRezervacije.Otkazano && x.Putovanje.GradId != null)
                .Select(x => x.Putovanje.GradId.Value)
                .ToListAsync();

            var termini = (await _context.Putovanja
                .AsNoTracking()
                .Where(x => x.DatumPolaska > najranijiPolazak && x.GradId != null && x.Id != iskljuciPutovanjeId)
                .OrderBy(x => x.DatumPolaska).ThenBy(x => x.Id)
                .Select(x => new { x.Id, DestinacijaId = x.GradId.Value })
                .ToListAsync())
                .GroupBy(x => x.DestinacijaId)
                .ToDictionary(g => g.Key, g => g.First().Id);

            var kandidati = termini.Keys
                .Where(id => mojeOcjene?.ContainsKey(id) != true && !rezervisane.Contains(id))
                .ToList();

            var susjedi = UserBasedCollaborativeFiltering.NadjiSusjede(
                korisnikId, matrica, _options.BrojSusjeda, _options.MinZajednickihOcjena, _options.MinSlicnost);

            var predikcije = UserBasedCollaborativeFiltering.Predvidi(korisnikId, matrica, susjedi, kandidati)
                .Where(x => x.PredvidjenaOcjena >= 3)
                .Take(broj)
                .ToList();

            var popularne = kandidati
                .Where(id => predikcije.All(p => p.DestinacijaId != id))
                .Select(id => (DestinacijaId: id, Prosjek: ProsjekDestinacije(matrica, id)))
                .OrderByDescending(x => x.Prosjek)
                .Take(broj - predikcije.Count)
                .ToList();

            var ids = predikcije.Select(x => termini[x.DestinacijaId])
                .Concat(popularne.Select(x => termini[x.DestinacijaId]))
                .ToList();
            var putovanja = await _context.Putovanja
                .AsNoTracking()
                .Where(x => ids.Contains(x.Id))
                .OrderBy(x => x.Id)
                .ProjectTo<Model.Putovanja>(_mapper.ConfigurationProvider)
                .AsSplitQuery()
                .ToDictionaryAsync(x => x.Id);

            var susjediIds = susjedi.Select(s => s.KorisnikId).ToList();
            var korisniciImena = await _context.Korisnici
                .AsNoTracking()
                .Where(x => susjediIds.Contains(x.Id))
                .ToDictionaryAsync(x => x.Id, x => x.Ime + " " + x.Prezime);

            var rezultat = new PreporukaRezultat
            {
                KorisnikId = korisnik.Id,
                KorisnikImePrezime = korisnik.Ime + " " + korisnik.Prezime,
                BrojOcjenaKorisnika = mojeOcjene?.Count ?? 0,
                ProsjecnaOcjenaKorisnika = mojeOcjene != null && mojeOcjene.Count > 0 ? Math.Round(mojeOcjene.Values.Average(), 2) : 0,
                Susjedi = susjedi.Select(s => new SlicanKorisnik
                {
                    KorisnikId = s.KorisnikId,
                    ImePrezime = korisniciImena.TryGetValue(s.KorisnikId, out var ime) ? ime : $"Korisnik {s.KorisnikId}",
                    Slicnost = Math.Round(s.Slicnost, 3),
                    ZajednickihOcjena = s.ZajednickihOcjena
                }).ToList()
            };

            foreach (var p in predikcije)
            {
                var putovanje = putovanja[termini[p.DestinacijaId]];
                rezultat.Preporuke.Add(new PreporucenoPutovanje
                {
                    Putovanje = putovanje,
                    PredvidjenaOcjena = p.PredvidjenaOcjena,
                    BrojSusjeda = p.BrojSusjeda,
                    Izvor = IzvorKolaborativno,
                    Objasnjenje = $"Klijenti koji ocjenjuju slično kao vi ocijenili su destinaciju {putovanje.GradNaziv} " +
                                  $"(njih {p.BrojSusjeda}). Procjenjujemo da biste joj dali ocjenu {p.PredvidjenaOcjena.ToString("0.0", Format)}."
                });
            }

            foreach (var p in popularne)
            {
                var putovanje = putovanja[termini[p.DestinacijaId]];
                rezultat.Preporuke.Add(new PreporucenoPutovanje
                {
                    Putovanje = putovanje,
                    PredvidjenaOcjena = Math.Round(p.Prosjek, 2),
                    BrojSusjeda = 0,
                    Izvor = IzvorPopularno,
                    Objasnjenje = p.Prosjek > 0
                        ? $"Popularno kod ostalih klijenata: destinacija {putovanje.GradNaziv} ima prosječnu ocjenu {p.Prosjek.ToString("0.0", Format)}."
                        : $"{putovanje.GradNaziv} je destinacija koju još niko nije ocijenio - budite prvi."
                });
            }

            return rezultat;
        }

        private static readonly CultureInfo Format = CultureInfo.GetCultureInfo("de-DE");

        private static double ProsjekDestinacije(Dictionary<int, Dictionary<int, double>> matrica, int destinacijaId)
        {
            return matrica.Values
                .Where(x => x.ContainsKey(destinacijaId))
                .Select(x => x[destinacijaId])
                .DefaultIfEmpty(0)
                .Average();
        }
    }
}
