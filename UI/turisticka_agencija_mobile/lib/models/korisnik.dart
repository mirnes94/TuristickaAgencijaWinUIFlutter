import '../utils/formatters.dart';
import 'json_utils.dart';

class Korisnik {
  final int id;
  final String ime;
  final String prezime;
  final String email;
  final String telefon;
  final String korisnickoIme;
  final bool status;
  final List<String> uloge;
  final List<int> ulogeIds;
  final String? jmbg;
  final DateTime? datumRodjenja;
  final String? mjestoRodjenja;
  final String? adresa;
  final bool imaSliku;

  Korisnik({
    required this.id,
    required this.ime,
    required this.prezime,
    required this.email,
    required this.telefon,
    required this.korisnickoIme,
    required this.status,
    required this.uloge,
    required this.ulogeIds,
    this.jmbg,
    this.datumRodjenja,
    this.mjestoRodjenja,
    this.adresa,
    this.imaSliku = false,
  });

  String get imePrezime => '$ime $prezime';
  String? get slika => imaSliku ? 'api/Korisnici/$id/Slika' : null;

  factory Korisnik.fromJson(Map<String, dynamic> json) => Korisnik(
    id: toInt(json['id']),
    ime: json['ime'] ?? '',
    prezime: json['prezime'] ?? '',
    email: json['email'] ?? '',
    telefon: json['telefon'] ?? '',
    korisnickoIme: json['korisnickoIme'] ?? '',
    status: json['status'] == true,
    uloge: toStringList(json['uloge']),
    ulogeIds: ((json['korisniciUloge'] as List?) ?? const [])
        .map((e) => toInt((e as Map<String, dynamic>)['ulogaId']))
        .toList(),
    jmbg: json['jmbg'],
    datumRodjenja: parseDate(json['datumRodjenja']),
    mjestoRodjenja: json['mjestoRodjenja'],
    adresa: json['adresa'],
    imaSliku: json['imaSliku'] == true,
  );
}
