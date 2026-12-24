using Microsoft.EntityFrameworkCore;
using TuristickaAgencija.Model;
using TuristickaAgencija.Model.Izvjestaji;
using TuristickaAgencija.Services.Database;
using TuristickaAgencija.Services.Exceptions;

namespace TuristickaAgencija.Services.Izvjestaji
{
    public class IzvjestajService : IIzvjestajService
    {
        private readonly TuristickaAgencijaContext _context;

        public IzvjestajService(TuristickaAgencijaContext context)
        {
            _context = context;
        }

        public async Task<UplateIzvjestaj> UplateZaMjesecAsync(int godina, int mjesec)
        {
            if (mjesec < 1 || mjesec > 12)
            {
                throw new UserException("Mjesec mora biti između 1 i 12.");
            }
            if (godina < 2000 || godina > 2100)
            {
                throw new UserException("Unesite validnu godinu.");
            }

            var od = new DateTime(godina, mjesec, 1);
            var doDatuma = od.AddMonths(1);

            var uplate = await _context.Uplate
                .AsNoTracking()
                .Include(x => x.Korisnik)
                .Include(x => x.Rezervacija).ThenInclude(x => x.Putovanje)
                .Where(x => x.Datum >= od && x.Datum < doDatuma)
                .OrderBy(x => x.Datum)
                .ToListAsync();

            var stavke = uplate.Select(x => new UplataStavka
            {
                Datum = x.Datum,
                Iznos = x.Iznos,
                Korisnik = x.Korisnik != null ? x.Korisnik.Ime + " " + x.Korisnik.Prezime : "-",
                Rezervacija = x.Rezervacija?.Ime ?? "-",
                Putovanje = x.Rezervacija?.Putovanje?.NazivPutovanja ?? "-"
            }).ToList();

            var povrati = await _context.PovratNovca.AsNoTracking()
                .Where(x => x.Datum >= od && x.Datum < doDatuma)
                .SumAsync(x => x.Iznos);
            var ukupno = stavke.Sum(x => x.Iznos);

            return new UplateIzvjestaj
            {
                Godina = godina,
                Mjesec = mjesec,
                BrojUplata = stavke.Count,
                UkupanIznos = Math.Round(ukupno, 2),
                UkupnoPovrata = Math.Round(povrati, 2),
                Neto = Math.Round(ukupno - povrati, 2),
                ProsjecnaUplata = stavke.Count > 0 ? Math.Round(stavke.Average(x => x.Iznos), 2) : 0,
                Stavke = stavke,
                PoPutovanjima = stavke
                    .GroupBy(x => x.Putovanje)
                    .Select(g => new PutovanjePrihod { Putovanje = g.Key, BrojUplata = g.Count(), Iznos = Math.Round(g.Sum(x => x.Iznos), 2) })
                    .OrderByDescending(x => x.Iznos)
                    .ToList()
            };
        }

        public async Task<PopunjenostIzvjestaj> PopunjenostAsync(DateTime od, DateTime doDatuma)
        {
            od = od.Date;
            var kraj = doDatuma.Date.AddDays(1);

            var putovanja = await _context.Putovanja.AsNoTracking()
                .Where(x => x.DatumPolaska >= od && x.DatumPolaska < kraj)
                .OrderBy(x => x.DatumPolaska).ThenBy(x => x.NazivPutovanja)
                .Select(x => new { x.Id, x.NazivPutovanja, Destinacija = x.Grad.NazivGrada, x.DatumPolaska, x.BrojMjesta })
                .ToListAsync();
            var rezervacije = (await _context.Rezervacija.AsNoTracking()
                .Where(x => x.Putovanje.DatumPolaska >= od && x.Putovanje.DatumPolaska < kraj)
                .Select(x => new { x.PutovanjeId, x.BrojOsoba, Otkazana = x.Status == StatusRezervacije.Otkazano })
                .ToListAsync()).ToLookup(x => x.PutovanjeId);
            var uplate = (await _context.Uplate.AsNoTracking()
                .Where(x => x.Rezervacija.Putovanje.DatumPolaska >= od && x.Rezervacija.Putovanje.DatumPolaska < kraj)
                .Select(x => new { x.Rezervacija.PutovanjeId, x.Iznos })
                .ToListAsync()).ToLookup(x => x.PutovanjeId, x => x.Iznos);
            var povrati = (await _context.PovratNovca.AsNoTracking()
                .Where(x => x.Rezervacija.Putovanje.DatumPolaska >= od && x.Rezervacija.Putovanje.DatumPolaska < kraj)
                .Select(x => new { x.Rezervacija.PutovanjeId, x.Iznos })
                .ToListAsync()).ToLookup(x => x.PutovanjeId, x => x.Iznos);

            static double Procenat(int dio, int cjelina) => cjelina > 0 ? Math.Round(100.0 * dio / cjelina, 1) : 0;

            var stavke = putovanja.Select(p =>
            {
                var rezervisano = rezervacije[p.Id].Where(x => !x.Otkazana).Sum(x => x.BrojOsoba);
                return new PopunjenostStavka
                {
                    Putovanje = p.NazivPutovanja,
                    Destinacija = p.Destinacija,
                    DatumPolaska = p.DatumPolaska,
                    BrojMjesta = p.BrojMjesta,
                    RezervisanoMjesta = rezervisano,
                    Popunjenost = Procenat(rezervisano, p.BrojMjesta),
                    OtkazanihRezervacija = rezervacije[p.Id].Count(x => x.Otkazana),
                    Prihod = Math.Round(uplate[p.Id].Sum() - povrati[p.Id].Sum(), 2)
                };
            }).ToList();

            var mjesta = stavke.Sum(x => x.BrojMjesta);
            var ukupnoRezervisano = stavke.Sum(x => x.RezervisanoMjesta);
            return new PopunjenostIzvjestaj
            {
                DatumOd = od,
                DatumDo = doDatuma.Date,
                UkupnoMjesta = mjesta,
                RezervisanoMjesta = ukupnoRezervisano,
                Popunjenost = Procenat(ukupnoRezervisano, mjesta),
                OtkazanihRezervacija = stavke.Sum(x => x.OtkazanihRezervacija),
                Prihod = Math.Round(stavke.Sum(x => x.Prihod), 2),
                Stavke = stavke
            };
        }

        public async Task<DashboardStatistika> DashboardAsync()
        {
            var danas = DateTime.Today;
            var pocetakMjeseca = new DateTime(danas.Year, danas.Month, 1);
            var prije6Mjeseci = pocetakMjeseca.AddMonths(-5);

            var uplateUkupno = await _context.Uplate.SumAsync(x => x.Iznos);
            var povratiUkupno = await _context.PovratNovca.SumAsync(x => x.Iznos);
            var uplateMjesecno = await _context.Uplate.Where(x => x.Datum >= prije6Mjeseci)
                .GroupBy(x => new { x.Datum.Year, x.Datum.Month })
                .Select(g => new { g.Key.Year, g.Key.Month, Iznos = g.Sum(x => x.Iznos) }).ToListAsync();
            var povratiMjesecno = await _context.PovratNovca.Where(x => x.Datum >= prije6Mjeseci)
                .GroupBy(x => new { x.Datum.Year, x.Datum.Month })
                .Select(g => new { g.Key.Year, g.Key.Month, Iznos = g.Sum(x => x.Iznos) }).ToListAsync();
            double Prihod(DateTime m) => Math.Round(
                uplateMjesecno.Where(x => x.Year == m.Year && x.Month == m.Month).Sum(x => x.Iznos)
                - povratiMjesecno.Where(x => x.Year == m.Year && x.Month == m.Month).Sum(x => x.Iznos), 2);

            var najpopularnija = await _context.Rezervacija
                .AsNoTracking()
                .Where(x => x.Status != StatusRezervacije.Otkazano && x.Putovanje != null)
                .GroupBy(x => x.Putovanje.NazivPutovanja)
                .Select(g => new PopularnoPutovanje { Putovanje = g.Key, BrojRezervacija = g.Count(), BrojOsoba = g.Sum(x => x.BrojOsoba) })
                .OrderByDescending(x => x.BrojOsoba)
                .Take(5)
                .ToListAsync();

            var poMjesecima = Enumerable.Range(0, 6)
                .Select(i => prije6Mjeseci.AddMonths(i))
                .Select(m => new MjesecniPrihod
                {
                    Godina = m.Year,
                    Mjesec = m.Month,
                    Iznos = Prihod(m)
                })
                .ToList();

            return new DashboardStatistika
            {
                BrojKorisnika = await _context.Korisnici.CountAsync(),
                BrojPutovanja = await _context.Putovanja.CountAsync(),
                BrojAktivnihPutovanja = await _context.Putovanja.CountAsync(x => x.DatumPolaska >= danas),
                BrojRezervacija = await _context.Rezervacija.CountAsync(),
                RezervacijeUObradi = await _context.Rezervacija.CountAsync(x => x.Status == StatusRezervacije.UObradi),
                PrihodOvajMjesec = Prihod(pocetakMjeseca),
                PrihodUkupno = Math.Round(uplateUkupno - povratiUkupno, 2),
                NajpopularnijaPutovanja = najpopularnija,
                PrihodPoMjesecima = poMjesecima
            };
        }
    }
}
