import 'dart:math' as math;

import 'formatters.dart';

class Validators {
  static String? required(String? value, [String poruka = 'Polje je obavezno.']) {
    if (value == null || value.trim().isEmpty) return poruka;
    return null;
  }

  static String? Function(String?) duzina({required int min, required int max, bool obavezno = true}) {
    return (String? value) {
      final v = value?.trim() ?? '';
      if (v.isEmpty) return obavezno ? 'Polje je obavezno.' : null;
      if (v.length < min || v.length > max) {
        return 'Unesite između $min i $max znakova (trenutno ${v.length}).';
      }
      return null;
    };
  }

  static String? email(String? value) {
    final v = value?.trim() ?? '';
    if (v.isEmpty) return 'Email je obavezan.';
    final regex = RegExp(r'^[\w.+-]+@[\w-]+(\.[\w-]+)+$');
    if (!regex.hasMatch(v)) return 'Unesite validan email, npr. ime@domena.com';
    return null;
  }

  static String? telefon(String? value) {
    final v = value?.trim() ?? '';
    if (v.isEmpty) return 'Telefon je obavezan.';
    if (!RegExp(r'^\+?\d{6,15}$').hasMatch(v)) {
      return 'Unesite samo cifre (6-15), npr. 061123456 ili +38761123456';
    }
    return null;
  }

  static String? jmbg(String? value, {DateTime? datumRodjenja}) {
    final v = value?.trim() ?? '';
    if (v.isEmpty) return 'JMBG je obavezan.';
    if (!RegExp(r'^\d{13}$').hasMatch(v)) return 'JMBG mora imati tačno 13 cifara.';
    if (datumRodjenja != null) {
      String dvije(int n) => n.toString().padLeft(2, '0');
      final ocekivano =
          '${dvije(datumRodjenja.day)}${dvije(datumRodjenja.month)}${(datumRodjenja.year % 1000).toString().padLeft(3, '0')}';
      if (!v.startsWith(ocekivano)) return 'JMBG se ne podudara sa datumom rođenja.';
    }
    return null;
  }

  static String? ziroRacun(String? value) {
    final v = value?.trim() ?? '';
    if (v.isEmpty) return 'Broj žiro računa je obavezan.';
    if (!RegExp(r'^\d{13,16}$').hasMatch(v)) {
      return 'Unesite validan broj transakcijskog računa (13-16 cifara, bez razmaka).';
    }
    return null;
  }

  static String? Function(String?) cijeliBroj({required int min, required int max}) {
    return (String? value) {
      final v = value?.trim() ?? '';
      if (v.isEmpty) return 'Polje je obavezno.';
      final broj = int.tryParse(v);
      if (broj == null) return 'Unesite cijeli broj (npr. 25).';
      if (broj < min || broj > max) return 'Unesite broj između $min i $max.';
      return null;
    };
  }

  static String? Function(String?) uplata({required double ukupno, required double uplaceno}) {
    return (String? value) {
      final v = value?.trim().replaceAll(',', '.') ?? '';
      if (v.isEmpty) return 'Unesite iznos.';
      if (!RegExp(r'^\d+(\.\d{1,2})?$').hasMatch(v)) return 'Unesite iznos, npr. 150 ili 149,90';
      final iznos = double.parse(v);
      final preostalo = double.parse((ukupno - uplaceno).toStringAsFixed(2));
      final najmanje = najmanjaUplata(ukupno: ukupno, uplaceno: uplaceno);
      if (iznos < najmanje - 0.001) {
        return uplaceno <= 0
            ? 'Prva uplata je najmanje 50% (${formatKM(najmanje)}).'
            : 'Najmanji iznos je ${formatKM(najmanje)}.';
      }
      if (iznos > preostalo + 0.001) return 'Iznos ne može biti veći od ${formatKM(preostalo)}.';
      final ostatak = preostalo - iznos;
      if (ostatak > 0.001 && ostatak < 0.999) return 'Ostalo bi manje od 1 KM. Uplatite ${formatKM(preostalo)}.';
      return null;
    };
  }

  static double najmanjaUplata({required double ukupno, required double uplaceno}) {
    final preostalo = double.parse((ukupno - uplaceno).toStringAsFixed(2));
    final najmanje = uplaceno <= 0 ? math.max(1.0, double.parse((ukupno * 0.5).toStringAsFixed(2))) : 1.0;
    return math.min(najmanje, preostalo);
  }

  static String? Function(String?) decimalniBroj({double min = 0.01, double max = 1000000}) {
    return (String? value) {
      final v = value?.trim().replaceAll(',', '.') ?? '';
      if (v.isEmpty) return 'Polje je obavezno.';
      final broj = double.tryParse(v);
      if (broj == null) return 'Unesite broj, npr. 150 ili 149.90';
      if (broj < min || broj > max) {
        return 'Unesite iznos između ${min.toStringAsFixed(2)} i ${max.toStringAsFixed(0)}.';
      }
      return null;
    };
  }

  static String? lozinka(String? value, {bool obavezna = true}) {
    final v = value ?? '';
    if (v.isEmpty) return obavezna ? 'Lozinka je obavezna.' : null;
    if (v.length < 4) return 'Lozinka mora imati najmanje 4 znaka.';
    return null;
  }

  static String? dropdown(Object? value, String naziv) {
    if (value == null) return 'Odaberite $naziv.';
    return null;
  }

  static double parseDouble(String text) => double.parse(text.trim().replaceAll(',', '.'));
}
