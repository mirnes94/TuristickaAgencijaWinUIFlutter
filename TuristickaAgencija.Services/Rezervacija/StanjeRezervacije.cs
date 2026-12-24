using TuristickaAgencija.Model;
using TuristickaAgencija.Services.Exceptions;

namespace TuristickaAgencija.Services.Rezervacija
{
    public abstract class StanjeRezervacije
    {
        private static readonly Dictionary<string, StanjeRezervacije> Stanja = new StanjeRezervacije[]
        {
            new UObradiStanje(), new PotvrdjenoStanje(), new OtkazanoStanje(), new ZavrsenoStanje()
        }.ToDictionary(x => x.Naziv);

        public abstract string Naziv { get; }

        public static StanjeRezervacije Za(string status) =>
            Stanja.TryGetValue(status ?? string.Empty, out var stanje)
                ? stanje
                : throw new UserException($"Nepoznat status rezervacije: {status}.");

        public virtual void Potvrdi(Database.Rezervacija r, double uplaceno) => throw Nedozvoljeno("potvrditi");
        public virtual void Otkazi(Database.Rezervacija r) => throw Nedozvoljeno("otkazati");
        public virtual void Zavrsi(Database.Rezervacija r, DateTime sada) => throw Nedozvoljeno("završiti");
        public virtual void VratiUObradu(Database.Rezervacija r) => throw Nedozvoljeno("vratiti u obradu");
        public virtual void ProvjeriIzmjenu() => throw Nedozvoljeno("mijenjati");
        public virtual void ProvjeriUplatu() => throw Nedozvoljeno("uplatiti");

        public virtual int PovratKlijentuPosto => 0;

        public virtual IEnumerable<string> Akcije(Model.Rezervacija r, DateTime sada) => Array.Empty<string>();

        private UserException Nedozvoljeno(string radnja) =>
            new UserException($"Rezervaciju sa statusom \"{Naziv}\" nije moguće {radnja}.");

        private sealed class UObradiStanje : StanjeRezervacije
        {
            public override string Naziv => StatusRezervacije.UObradi;
            public override int PovratKlijentuPosto => PravilaRezervacije.PovratNepotpunoPlacenaPosto;

            public override void Potvrdi(Database.Rezervacija r, double uplaceno)
            {
                if (r.Preostalo(uplaceno) > 0)
                {
                    throw new UserException($"Rezervacija se potvrđuje tek kada je uplaćen cijeli iznos (preostalo {r.Preostalo(uplaceno):0.00} KM).");
                }
                r.Status = StatusRezervacije.Potvrdjeno;
            }

            public override void Otkazi(Database.Rezervacija r) => r.Status = StatusRezervacije.Otkazano;
            public override void ProvjeriIzmjenu() { }
            public override void ProvjeriUplatu() { }

            public override IEnumerable<string> Akcije(Model.Rezervacija r, DateTime sada)
            {
                yield return AkcijeRezervacije.Izmijeni;
                yield return AkcijeRezervacije.Otkazi;
                if (r.UkupnaCijena - r.Uplaceno > 0.005)
                {
                    if (r.DatumPolaska > sada.AddHours(PravilaRezervacije.RokZaUplatuSati)) yield return AkcijeRezervacije.Uplati;
                }
                else
                {
                    yield return AkcijeRezervacije.Potvrdi;
                }
            }
        }

        private sealed class PotvrdjenoStanje : StanjeRezervacije
        {
            public override string Naziv => StatusRezervacije.Potvrdjeno;
            public override int PovratKlijentuPosto => PravilaRezervacije.PovratPotvrdjenaPosto;

            public override void Otkazi(Database.Rezervacija r) => r.Status = StatusRezervacije.Otkazano;
            public override void VratiUObradu(Database.Rezervacija r) => r.Status = StatusRezervacije.UObradi;
            public override void ProvjeriIzmjenu() { }

            public override void Zavrsi(Database.Rezervacija r, DateTime sada)
            {
                if (r.Putovanje.DatumDolaska > sada)
                {
                    throw new UserException("Rezervacija se može završiti tek nakon povratka sa putovanja.");
                }
                r.Status = StatusRezervacije.Zavrseno;
            }

            public override IEnumerable<string> Akcije(Model.Rezervacija r, DateTime sada)
            {
                yield return AkcijeRezervacije.Izmijeni;
                if (r.DatumPolaska > sada) yield return AkcijeRezervacije.Otkazi;
                if (r.DatumDolaska <= sada) yield return AkcijeRezervacije.Zavrsi;
            }
        }

        private sealed class OtkazanoStanje : StanjeRezervacije
        {
            public override string Naziv => StatusRezervacije.Otkazano;
        }

        private sealed class ZavrsenoStanje : StanjeRezervacije
        {
            public override string Naziv => StatusRezervacije.Zavrseno;
        }
    }

    public static class RezervacijaPravila
    {
        public static double UkupnaCijena(this Database.Rezervacija r) =>
            Math.Round(r.CijenaPoOsobi * r.BrojOsoba, 2, MidpointRounding.AwayFromZero);

        public static double Preostalo(this Database.Rezervacija r, double uplaceno) =>
            Math.Max(0, Math.Round(r.UkupnaCijena() - uplaceno, 2, MidpointRounding.AwayFromZero));

        public static void ProvjeriUplatu(this Database.Rezervacija r, double iznosKm)
        {
            StanjeRezervacije.Za(r.Status).ProvjeriUplatu();
            var preostalo = r.Preostalo(r.Uplate.Sum(x => x.Iznos));
            if (iznosKm > preostalo + 0.001)
            {
                throw new UserException($"Iznos ne može biti veći od preostalog duga ({preostalo:0.00} KM).");
            }
        }

        public static void ProvjeriNajmanjuUplatu(this Database.Rezervacija r, double iznosKm)
        {
            var uplaceno = r.Uplate.Sum(x => x.Iznos);
            var preostalo = r.Preostalo(uplaceno);
            var najmanje = PravilaRezervacije.NajmanjaUplataKm;
            if (uplaceno <= 0)
            {
                najmanje = Math.Max(najmanje, Math.Round(
                    r.UkupnaCijena() * PravilaRezervacije.NajmanjaPrvaUplataPosto / 100, 2, MidpointRounding.AwayFromZero));
            }
            najmanje = Math.Min(najmanje, preostalo);

            if (iznosKm < najmanje - 0.011)
            {
                throw new UserException(uplaceno <= 0
                    ? $"Prva uplata mora biti najmanje {PravilaRezervacije.NajmanjaPrvaUplataPosto}% cijene ({najmanje:0.00} KM)."
                    : $"Najmanji iznos uplate je {najmanje:0.00} KM.");
            }

            var ostatak = Math.Round(preostalo - iznosKm, 2, MidpointRounding.AwayFromZero);
            if (ostatak > 0 && ostatak < PravilaRezervacije.NajmanjaUplataKm)
            {
                throw new UserException($"Ostalo bi još samo {ostatak:0.00} KM duga. Uplatite cijeli preostali iznos ({preostalo:0.00} KM).");
            }
        }

        public static void ProvjeriRokZaUplatu(this Database.Rezervacija r, DateTime sada)
        {
            if (r.Putovanje.DatumPolaska <= sada.AddHours(PravilaRezervacije.RokZaUplatuSati))
            {
                throw new UserException($"Rok za uplatu je istekao ({PravilaRezervacije.RokZaUplatuSati} sati prije polaska).");
            }
        }
    }
}
