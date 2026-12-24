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
}
