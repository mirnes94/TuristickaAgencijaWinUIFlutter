using AutoMapper;
using TuristickaAgencija.Model.Request;
using Db = TuristickaAgencija.Services.Database;

namespace TuristickaAgencija.Services.Mapping
{
    public class MappingProfile : Profile
    {
        public MappingProfile()
        {
            CreateMap<Db.Drzava, Model.Drzava>();
            CreateMap<DrzavaInsertUpdateRequest, Db.Drzava>();

            CreateMap<Db.Gradovi, Model.Gradovi>()
                .ForMember(d => d.DrzavaNaziv, o => o.MapFrom(s => s.Drzava != null ? s.Drzava.Naziv : null));
            CreateMap<GradoviInsertUpdateRequest, Db.Gradovi>();

            CreateMap<Db.Firma, Model.Firma>()
                .ForMember(d => d.GradNaziv, o => o.MapFrom(s => s.Grad != null ? s.Grad.NazivGrada : null));
            CreateMap<FirmaInsertUpdateRequest, Db.Firma>();

            CreateMap<Db.Prevoz, Model.Prevoz>()
                .ForMember(d => d.FirmaNaziv, o => o.MapFrom(s => s.Firma != null ? s.Firma.Naziv : null));
            CreateMap<PrevozInsertUpdateRequest, Db.Prevoz>();

            CreateMap<Db.Smjestaj, Model.Smjestaj>()
                .ForMember(d => d.ImaSliku, o => o.MapFrom(s => s.Slika != null && s.Slika.Length > 0));
            CreateMap<SmjestajInsertUpdateRequest, Db.Smjestaj>()
                .ForMember(d => d.Slika, o => o.Condition(s => s.Slika != null && s.Slika.Length > 0));

            CreateMap<Db.Uloge, Model.Uloge>();
            CreateMap<UlogeInsertUpdateRequest, Db.Uloge>();

            CreateMap<Db.Vodic, Model.Vodic>()
                .ForMember(d => d.ImaSliku, o => o.MapFrom(s => s.Slika != null && s.Slika.Length > 0));
            CreateMap<VodicInsertUpdateRequest, Db.Vodic>()
                .ForMember(d => d.Slika, o => o.Condition(s => s.Slika != null && s.Slika.Length > 0));

            CreateMap<Db.KorisniciUloge, Model.KorisniciUloge>();
            CreateMap<Db.Korisnici, Model.Korisnici>()
                .ForMember(d => d.ImaSliku, o => o.MapFrom(s => s.Slika != null && s.Slika.Length > 0))
                .ForMember(d => d.Status, o => o.MapFrom(s => s.Status == true))
                .ForMember(d => d.Uloge, o => o.MapFrom(s => s.KorisniciUloge
                    .Where(x => x.Uloga != null)
                    .Select(x => x.Uloga.Naziv)
                    .ToList()));
            CreateMap<KorisniciInsertUpdateRequest, Db.Korisnici>()
                .ForMember(d => d.Slika, o => o.Condition(s => s.Slika != null && s.Slika.Length > 0))
                .ForMember(d => d.KorisniciUloge, o => o.Ignore())
                .ForMember(d => d.LozinkaHash, o => o.Ignore())
                .ForMember(d => d.LozinkaSalt, o => o.Ignore());

            CreateMap<Db.Putovanja, Model.Putovanja>()
                .ForMember(d => d.ImaSliku, o => o.MapFrom(s => s.Slika != null && s.Slika.Length > 0))
                .ForMember(d => d.GradNaziv, o => o.MapFrom(s => s.Grad != null ? s.Grad.NazivGrada : null))
                .ForMember(d => d.SmjestajNaziv, o => o.MapFrom(s => s.Smjestaj != null ? s.Smjestaj.NazivSmjestaja : null))
                .ForMember(d => d.PrevozNaziv, o => o.MapFrom(s => s.Prevoz == null
                    ? null
                    : (s.Prevoz.Firma != null ? s.Prevoz.TipPrevoza + " - " + s.Prevoz.Firma.Naziv : s.Prevoz.TipPrevoza)))
                .ForMember(d => d.BrojOcjena, o => o.MapFrom(s => s.Grad.Putovanja.SelectMany(p => p.Ocjene).Count()))
                .ForMember(d => d.ProsjecnaOcjena, o => o.MapFrom(s =>
                    Math.Round(s.Grad.Putovanja.SelectMany(p => p.Ocjene).Average(x => (double?)x.Ocjena) ?? 0, 2)))
                .ForMember(d => d.Vodici, o => o.MapFrom(s => s.VodiciPutovanja.OrderBy(x => x.VodicId).Select(x => x.VodicId).ToList()))
                .ForMember(d => d.VodiciImena, o => o.MapFrom(s => s.VodiciPutovanja
                    .Where(x => x.Vodic != null)
                    .OrderBy(x => x.VodicId)
                    .Select(x => x.Vodic.Ime + " " + x.Vodic.Prezime)
                    .ToList()));
            CreateMap<PutovanjaInsertUpdateRequest, Db.Putovanja>()
                .ForMember(d => d.Slika, o => o.Condition(s => s.Slika != null && s.Slika.Length > 0));
            CreateMap<Db.VodiciPutovanja, Model.VodiciPutovanja>();

            CreateMap<Db.Rezervacija, Model.Rezervacija>()
                .ForMember(d => d.KorisnikImePrezime, o => o.MapFrom(s => s.Korisnik != null ? s.Korisnik.Ime + " " + s.Korisnik.Prezime : null))
                .ForMember(d => d.PutovanjeNaziv, o => o.MapFrom(s => s.Putovanje != null ? s.Putovanje.NazivPutovanja : null))
                .ForMember(d => d.DatumPolaska, o => o.MapFrom(s => s.Putovanje != null ? s.Putovanje.DatumPolaska : (DateTime?)null))
                .ForMember(d => d.DatumDolaska, o => o.MapFrom(s => s.Putovanje != null ? s.Putovanje.DatumDolaska : (DateTime?)null))
                .ForMember(d => d.VodicImePrezime, o => o.MapFrom(s => s.Vodic != null ? s.Vodic.Ime + " " + s.Vodic.Prezime : null))
                .ForMember(d => d.UkupnaCijena, o => o.MapFrom(s => Math.Round(s.CijenaPoOsobi * s.BrojOsoba, 2)))
                .ForMember(d => d.Uplaceno, o => o.MapFrom(s => s.Uplate.Sum(u => u.Iznos)))
                .ForMember(d => d.Povrat, o => o.MapFrom(s => s.Povrati.Sum(p => p.Iznos)))
                .ForMember(d => d.StatusPovrata, o => o.MapFrom(s =>
                    !s.Povrati.Any() ? null
                    : s.Povrati.Any(p => p.Status == Model.StatusPovrata.NaCekanju) ? Model.StatusPovrata.NaCekanju
                    : s.Povrati.Any(p => p.Status == Model.StatusPovrata.ZaIsplatu) ? Model.StatusPovrata.ZaIsplatu
                    : Model.StatusPovrata.Izvrsen))
                .ForMember(d => d.DozvoljeneAkcije, o => o.Ignore());
            CreateMap<Db.RezervacijaHistorija, Model.RezervacijaHistorija>()
                .ForMember(d => d.Izvrsio, o => o.MapFrom(s => s.Korisnik != null ? s.Korisnik.Ime + " " + s.Korisnik.Prezime : "Sistem"));

            CreateMap<Db.Uplate, Model.Uplate>()
                .ForMember(d => d.KorisnikImePrezime, o => o.MapFrom(s => s.Korisnik != null ? s.Korisnik.Ime + " " + s.Korisnik.Prezime : null))
                .ForMember(d => d.RezervacijaNaziv, o => o.MapFrom(s => s.Rezervacija != null ? s.Rezervacija.Ime : null))
                .ForMember(d => d.PutovanjeNaziv, o => o.MapFrom(s => s.Rezervacija != null && s.Rezervacija.Putovanje != null
                    ? s.Rezervacija.Putovanje.NazivPutovanja
                    : null))
                .ForMember(d => d.NacinPlacanja, o => o.MapFrom(s => s.StripePaymentIntentId != null ? "Online (Stripe)" : "Poslovnica"));

            CreateMap<Db.Komentar, Model.Komentar>()
                .ForMember(d => d.KorisnikImePrezime, o => o.MapFrom(s => s.Korisnik != null ? s.Korisnik.Ime + " " + s.Korisnik.Prezime : null))
                .ForMember(d => d.PutovanjeNaziv, o => o.MapFrom(s => s.Putovanje != null ? s.Putovanje.NazivPutovanja : null));
            CreateMap<KomentarInsertUpdateRequest, Db.Komentar>();

            CreateMap<Db.Ocjene, Model.Ocjene>()
                .ForMember(d => d.KorisnikImePrezime, o => o.MapFrom(s => s.Korisnik != null ? s.Korisnik.Ime + " " + s.Korisnik.Prezime : null))
                .ForMember(d => d.PutovanjeNaziv, o => o.MapFrom(s => s.Putovanje != null ? s.Putovanje.NazivPutovanja : null));
            CreateMap<OcjeneInsertUpdateRequest, Db.Ocjene>();

            CreateMap<Db.ListaZelja, Model.ListaZelja>()
                .ForMember(d => d.KorisnikImePrezime, o => o.MapFrom(s => s.Korisnik != null ? s.Korisnik.Ime + " " + s.Korisnik.Prezime : null))
                .ForMember(d => d.PutovanjeNaziv, o => o.MapFrom(s => s.Putovanje != null ? s.Putovanje.NazivPutovanja : null));
            CreateMap<ListaZeljaInsertUpdateRequest, Db.ListaZelja>();

            CreateMap<Db.Obavijesti, Model.Obavijesti>()
                .ForMember(d => d.Procitana, o => o.Ignore())
                .ForMember(d => d.ImaSliku, o => o.MapFrom(s => s.Slika != null && s.Slika.Length > 0))
                .ForMember(d => d.KorisnikImePrezime, o => o.MapFrom(s => s.Korisnik != null ? s.Korisnik.Ime + " " + s.Korisnik.Prezime : "Svi korisnici"));
            CreateMap<ObavijestiInsertUpdateRequest, Db.Obavijesti>()
                .ForMember(d => d.Slika, o => o.Condition(s => s.Slika != null && s.Slika.Length > 0));
        }
    }
}
