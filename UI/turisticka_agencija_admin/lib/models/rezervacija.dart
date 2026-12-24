import 'json_utils.dart';
import '../utils/formatters.dart';

class StatusRezervacije {
  static const uObradi = 'U obradi';
  static const potvrdjeno = 'Potvrđeno';
  static const otkazano = 'Otkazano';
  static const zavrseno = 'Završeno';
  static const svi = [uObradi, potvrdjeno, zavrseno, otkazano];
}

class AkcijeRezervacije {
  static const izmijeni = 'Izmijeni';
  static const potvrdi = 'Potvrdi';
  static const otkazi = 'Otkazi';
  static const zavrsi = 'Zavrsi';
}

class StatusPovrata {
  static const zaIsplatu = 'Za isplatu u poslovnici';
}

class Rezervacija {
  final int id;
  final String ime;
  final int? korisnikId;
  final int? putovanjeId;
  final DateTime datumRezervacije;
  final int brojOsoba;
  final String status;
  final String? napomena;
  final String? korisnikImePrezime;
  final String? putovanjeNaziv;
  final DateTime? datumPolaska;
  final double ukupnaCijena;
  final double uplaceno;
  final DateTime? datumDolaska;
  final int? vodicId;
  final String? vodicImePrezime;
  final String? razlogOtkazivanja;
  final double povrat;
  final String? statusPovrata;
  final List<String> dozvoljeneAkcije;

  Rezervacija({
    required this.id,
    required this.ime,
    this.korisnikId,
    this.putovanjeId,
    required this.datumRezervacije,
    required this.brojOsoba,
    required this.status,
    this.napomena,
    this.korisnikImePrezime,
    this.putovanjeNaziv,
    this.datumPolaska,
    required this.ukupnaCijena,
    required this.uplaceno,
    this.datumDolaska,
    this.vodicId,
    this.vodicImePrezime,
    this.razlogOtkazivanja,
    this.povrat = 0,
    this.statusPovrata,
    this.dozvoljeneAkcije = const [],
  });

  bool moze(String akcija) => dozvoljeneAkcije.contains(akcija);

  double get preostalo {
    final p = double.parse((ukupnaCijena - uplaceno).toStringAsFixed(2));
    return p > 0 ? p : 0.0;
  }

  factory Rezervacija.fromJson(Map<String, dynamic> json) => Rezervacija(
    id: toInt(json['id']),
    ime: json['ime'] ?? '',
    korisnikId: toIntOrNull(json['korisnikId']),
    putovanjeId: toIntOrNull(json['putovanjeId']),
    datumRezervacije: parseDate(json['datumRezervacije']) ?? DateTime.now(),
    brojOsoba: toInt(json['brojOsoba']),
    status: json['status'] ?? '',
    napomena: json['napomena'],
    korisnikImePrezime: json['korisnikImePrezime'],
    putovanjeNaziv: json['putovanjeNaziv'],
    datumPolaska: parseDate(json['datumPolaska']),
    ukupnaCijena: toDouble(json['ukupnaCijena']),
    uplaceno: toDouble(json['uplaceno']),
    datumDolaska: parseDate(json['datumDolaska']),
    vodicId: toIntOrNull(json['vodicId']),
    vodicImePrezime: json['vodicImePrezime'],
    razlogOtkazivanja: json['razlogOtkazivanja'],
    povrat: toDouble(json['povrat']),
    statusPovrata: json['statusPovrata'],
    dozvoljeneAkcije: toStringList(json['dozvoljeneAkcije']),
  );
}

class RezervacijaHistorija {
  final String? stariStatus;
  final String noviStatus;
  final DateTime datum;
  final String izvrsio;
  final String? razlog;

  RezervacijaHistorija.fromJson(Map<String, dynamic> json)
    : stariStatus = json['stariStatus'],
      noviStatus = json['noviStatus'] ?? '',
      datum = parseDate(json['datum']) ?? DateTime.now(),
      izvrsio = json['izvrsio'] ?? '',
      razlog = json['razlog'];
}

class Uplata {
  final int id;
  final DateTime datum;
  final double iznos;
  final int rezervacijaId;
  final int korisnikId;
  final String? korisnikImePrezime;
  final String? rezervacijaNaziv;
  final String? putovanjeNaziv;
  final String? nacinPlacanja;
  final double? iznosUValuti;
  final String? valuta;

  Uplata({
    required this.id,
    required this.datum,
    required this.iznos,
    required this.rezervacijaId,
    required this.korisnikId,
    this.korisnikImePrezime,
    this.rezervacijaNaziv,
    this.putovanjeNaziv,
    this.nacinPlacanja,
    this.iznosUValuti,
    this.valuta,
  });

  factory Uplata.fromJson(Map<String, dynamic> json) => Uplata(
    id: toInt(json['id']),
    datum: parseDate(json['datum']) ?? DateTime.now(),
    iznos: toDouble(json['iznos']),
    rezervacijaId: toInt(json['rezervacijaId']),
    korisnikId: toInt(json['korisnikId']),
    korisnikImePrezime: json['korisnikImePrezime'],
    rezervacijaNaziv: json['rezervacijaNaziv'],
    putovanjeNaziv: json['putovanjeNaziv'],
    nacinPlacanja: json['nacinPlacanja'],
    iznosUValuti: json['iznosUValuti'] == null ? null : toDouble(json['iznosUValuti']),
    valuta: json['valuta'],
  );
}
