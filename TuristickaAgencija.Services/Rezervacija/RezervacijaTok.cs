using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using TuristickaAgencija.Model;
using TuristickaAgencija.Model.Messages;
using TuristickaAgencija.Services.Database;
using TuristickaAgencija.Services.Exceptions;
using TuristickaAgencija.Services.Messaging;
using TuristickaAgencija.Services.Placanje;

namespace TuristickaAgencija.Services.Rezervacija
{
    public interface IRezervacijaTok
    {
        Task OtkaziAsync(int id, int korisnikId, bool jeAdmin, string razlog);
        Task PotvrdiAsync(int id, int korisnikId);
        Task ZavrsiAsync(int id, int? korisnikId);
        Task IsplatiPovratAsync(int id);

        void EvidentirajNovu(Database.Rezervacija rezervacija, int korisnikId);
        void PotvrdiAkoJePlacena(Database.Rezervacija rezervacija);
        void VratiUObradu(Database.Rezervacija rezervacija, int korisnikId, string razlog);
        void Obavijesti(Database.Korisnici korisnik, string tip, string naslov, string sadrzaj);
        void OdbaciEmailove();
        void PosaljiEmailove();

        Task<int> OtkaziNeplaceneAsync(CancellationToken token);
        Task<int> ZavrsiIstekleAsync(CancellationToken token);
        Task<int> IzvrsiPovrateAsync(CancellationToken token);
    }

    public class RezervacijaTok : IRezervacijaTok
    {
        private readonly TuristickaAgencijaContext _context;
        private readonly IPlacanjeService _placanje;
        private readonly IMessageProducer _messageProducer;
        private readonly ILogger<RezervacijaTok> _logger;
        private readonly List<NotifikacijaPoruka> _emailovi = new();

        public RezervacijaTok(TuristickaAgencijaContext context, IPlacanjeService placanje, IMessageProducer messageProducer, ILogger<RezervacijaTok> logger)
        {
            _context = context;
            _placanje = placanje;
            _messageProducer = messageProducer;
            _logger = logger;
        }

        public async Task OtkaziAsync(int id, int korisnikId, bool jeAdmin, string razlog)
        {
            var r = await UcitajAsync(id);
            razlog = razlog?.Trim();

            int procenat;
            if (jeAdmin)
            {
                if (string.IsNullOrEmpty(razlog))
                {
                    throw new UserException("Unesite razlog otkazivanja - klijent ga dobija u obavijesti.");
                }
                if (r.Status == StatusRezervacije.Potvrdjeno && r.Putovanje.DatumPolaska <= DateTime.Now)
                {
                    throw new UserException("Putovanje je već počelo, pa rezervaciju nije moguće otkazati.");
                }
                procenat = PravilaRezervacije.PovratOtkazalaAgencijaPosto;
            }
            else
            {
                if (r.KorisnikId != korisnikId)
                {
                    throw new ForbiddenException("Nemate pravo pristupa ovom zapisu.");
                }
                var stanje = StanjeRezervacije.Za(r.Status);
                if (stanje.PovratKlijentuPosto > 0
                    && r.Putovanje.DatumPolaska <= DateTime.Now.AddHours(PravilaRezervacije.RokZaOtkazivanjeSati))
                {
                    throw new UserException($"Rezervaciju je moguće otkazati najkasnije {PravilaRezervacije.RokZaOtkazivanjeSati} sata prije polaska.");
                }
                procenat = stanje.PovratKlijentuPosto;
                razlog = string.IsNullOrEmpty(razlog) ? "Otkazao klijent" : razlog;
            }

            await OtkaziAsync(r, korisnikId, razlog, procenat);
        }

        public async Task PotvrdiAsync(int id, int korisnikId)
        {
            var r = await UcitajAsync(id);
            Promijeni(r, korisnikId, null, s => s.Potvrdi(r, r.Uplate.Sum(x => x.Iznos)));
            await _context.SaveChangesAsync();
            PosaljiEmailove();
        }

        public async Task ZavrsiAsync(int id, int? korisnikId)
        {
            var r = await UcitajAsync(id);
            Promijeni(r, korisnikId, null, s => s.Zavrsi(r, DateTime.Now));
            await _context.SaveChangesAsync();
            PosaljiEmailove();
        }

        public async Task IsplatiPovratAsync(int id)
        {
            var povrati = await _context.PovratNovca
                .Where(x => x.RezervacijaId == id && x.Status == StatusPovrata.ZaIsplatu)
                .ToListAsync();
            if (povrati.Count == 0)
            {
                throw new UserException("Za ovu rezervaciju nema povrata koji čeka isplatu u poslovnici.");
            }
            foreach (var povrat in povrati)
            {
                povrat.Status = StatusPovrata.Izvrsen;
                povrat.Datum = DateTime.Now;
            }
            await _context.SaveChangesAsync();
        }

        public void EvidentirajNovu(Database.Rezervacija rezervacija, int korisnikId)
        {
            DodajHistoriju(rezervacija, null, korisnikId, null);
        }

        public void PotvrdiAkoJePlacena(Database.Rezervacija r)
        {
            r.DatumIzmjene = DateTime.Now;
            var uplaceno = r.Uplate.Sum(x => x.Iznos);
            if (r.Status == StatusRezervacije.UObradi && r.UkupnaCijena() > 0 && r.Preostalo(uplaceno) == 0)
            {
                Promijeni(r, null, "Uplaćen cijeli iznos", s => s.Potvrdi(r, uplaceno));
            }
        }

        public void VratiUObradu(Database.Rezervacija r, int korisnikId, string razlog)
        {
            Promijeni(r, korisnikId, razlog, s => s.VratiUObradu(r));
        }

        public async Task<int> OtkaziNeplaceneAsync(CancellationToken token)
        {
            var granica = DateTime.Now.AddHours(PravilaRezervacije.RokZaUplatuSati);
            var ids = await _context.Rezervacija.AsNoTracking()
                .Where(x => x.Status == StatusRezervacije.UObradi && x.Putovanje.DatumPolaska <= granica)
                .Select(x => x.Id)
                .ToListAsync(token);

            return await ZaSvakuAsync(ids, async id =>
            {
                var r = await UcitajAsync(id);
                if (r.Status != StatusRezervacije.UObradi)
                {
                    return;
                }
                await OtkaziAsync(r, null,
                    $"Cijeli iznos nije uplaćen {PravilaRezervacije.RokZaUplatuSati} sati prije polaska",
                    PravilaRezervacije.PovratNepotpunoPlacenaPosto);
            }, token);
        }

        public async Task<int> ZavrsiIstekleAsync(CancellationToken token)
        {
            var sada = DateTime.Now;
            var ids = await _context.Rezervacija.AsNoTracking()
                .Where(x => x.Status == StatusRezervacije.Potvrdjeno && x.Putovanje.DatumDolaska <= sada)
                .Select(x => x.Id)
                .ToListAsync(token);
            return await ZaSvakuAsync(ids, id => ZavrsiAsync(id, null), token);
        }

        public async Task<int> IzvrsiPovrateAsync(CancellationToken token)
        {
            var ids = await _context.PovratNovca.AsNoTracking()
                .Where(x => x.Status == StatusPovrata.NaCekanju)
                .Select(x => x.Id)
                .ToListAsync(token);
            return await ZaSvakuAsync(ids, async id =>
                await IzvrsiPovratAsync(await _context.PovratNovca.Include(x => x.Uplata).FirstAsync(x => x.Id == id)), token);
        }

        public void Obavijesti(Database.Korisnici korisnik, string tip, string naslov, string sadrzaj)
        {
            if (korisnik == null)
            {
                return;
            }

            _context.Obavijesti.Add(new Database.Obavijesti
            {
                KorisnikId = korisnik.Id,
                Naziv = naslov,
                Sadrzaj = sadrzaj,
                Datum = DateTime.Now,
                Sistemska = true
            });

            if (!string.IsNullOrWhiteSpace(korisnik.Email))
            {
                _emailovi.Add(new NotifikacijaPoruka
                {
                    Tip = tip,
                    PrimalacEmail = korisnik.Email,
                    PrimalacIme = korisnik.Ime,
                    Naslov = $"{naslov} - Turistička agencija",
                    Sadrzaj = sadrzaj
                });
            }
        }

        public void PosaljiEmailove()
        {
            foreach (var email in _emailovi)
            {
                _messageProducer.Posalji(email);
            }
            _emailovi.Clear();
        }

        public void OdbaciEmailove() => _emailovi.Clear();

        private async Task<Database.Rezervacija> UcitajAsync(int id)
        {
            return await _context.Rezervacija
                .Include(x => x.Putovanje)
                .Include(x => x.Korisnik)
                .Include(x => x.Uplate)
                .AsSplitQuery()
                .FirstOrDefaultAsync(x => x.Id == id)
                ?? throw new NotFoundException("Rezervacija ne postoji.");
        }

        private async Task OtkaziAsync(Database.Rezervacija r, int? korisnikId, string razlog, int procenat)
        {
            var stari = r.Status;
            StanjeRezervacije.Za(stari).Otkazi(r);
            r.RazlogOtkazivanja = razlog;
            DodajHistoriju(r, stari, korisnikId, razlog);

            var povrati = r.Uplate.Select(u => new PovratNovca
            {
                Rezervacija = r,
                Uplata = u,
                Procenat = procenat,
                Iznos = Math.Round(u.Iznos * procenat / 100.0, 2, MidpointRounding.AwayFromZero),
                Datum = DateTime.Now,
                Status = u.StripePaymentIntentId != null ? StatusPovrata.NaCekanju : StatusPovrata.ZaIsplatu
            }).ToList();
            _context.PovratNovca.AddRange(povrati);

            var sadrzaj = $"Vaša rezervacija \"{r.Ime}\" je otkazana. Razlog: {razlog}.";
            if (povrati.Count > 0)
            {
                sadrzaj += $" Vraćamo vam {procenat}% uplaćenog iznosa: {povrati.Sum(x => x.Iznos):0.00} KM.";
                if (povrati.Any(x => x.Status == StatusPovrata.ZaIsplatu))
                {
                    sadrzaj += " Iznos uplaćen u poslovnici možete preuzeti u poslovnici.";
                }
            }
            Obavijesti(r.Korisnik, TipNotifikacije.Rezervacija, "Rezervacija je otkazana", sadrzaj);

            await _context.SaveChangesAsync();
            PosaljiEmailove();

            foreach (var povrat in povrati.Where(x => x.Status == StatusPovrata.NaCekanju))
            {
                await IzvrsiPovratAsync(povrat);
            }
        }

        private async Task IzvrsiPovratAsync(PovratNovca povrat)
        {
            try
            {
                var uValuti = (povrat.Uplata.IznosUValuti ?? 0) * povrat.Procenat / 100.0;
                povrat.StripeRefundId = await _placanje.VratiAsync(povrat.Uplata.StripePaymentIntentId, uValuti, $"povrat-uplate-{povrat.Uplata.StripePaymentIntentId}");
                povrat.Status = StatusPovrata.Izvrsen;
                povrat.Datum = DateTime.Now;
                await _context.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Povrat {Povrat} za rezervaciju {Rezervacija} nije uspio, pokusava se ponovo.", povrat.Id, povrat.RezervacijaId);
            }
        }

        private void Promijeni(Database.Rezervacija r, int? korisnikId, string razlog, Action<StanjeRezervacije> prelaz)
        {
            var stari = r.Status;
            prelaz(StanjeRezervacije.Za(stari));
            DodajHistoriju(r, stari, korisnikId, razlog);

            var sadrzaj = r.Status switch
            {
                StatusRezervacije.Potvrdjeno => $"Vaša rezervacija \"{r.Ime}\" je potvrđena. Želimo vam sretan put!",
                StatusRezervacije.Zavrseno => $"Hvala što ste putovali sa nama! Rezervacija \"{r.Ime}\" je završena, a putovanje sada možete ocijeniti.",
                _ => $"Status vaše rezervacije \"{r.Ime}\" je promijenjen u: {r.Status}." + (razlog == null ? "" : $" Razlog: {razlog}.")
            };
            Obavijesti(r.Korisnik, TipNotifikacije.Rezervacija, $"Rezervacija: {r.Status}", sadrzaj);
        }

        private void DodajHistoriju(Database.Rezervacija r, string stari, int? korisnikId, string razlog)
        {
            r.DatumIzmjene = DateTime.Now;
            _context.RezervacijaHistorija.Add(new Database.RezervacijaHistorija
            {
                Rezervacija = r,
                StariStatus = stari,
                NoviStatus = r.Status,
                Datum = r.DatumIzmjene,
                KorisnikId = korisnikId,
                Razlog = razlog
            });
        }

        private async Task<int> ZaSvakuAsync(List<int> ids, Func<int, Task> akcija, CancellationToken token)
        {
            var uspjelo = 0;
            foreach (var id in ids)
            {
                token.ThrowIfCancellationRequested();
                try
                {
                    await akcija(id);
                    uspjelo++;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Automatska obrada zapisa {Id} nije uspjela.", id);
                    _emailovi.Clear();
                }
                _context.ChangeTracker.Clear();
            }
            return uspjelo;
        }
    }
}
