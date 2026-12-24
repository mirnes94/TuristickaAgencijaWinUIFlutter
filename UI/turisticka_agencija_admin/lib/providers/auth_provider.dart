import 'package:flutter/foundation.dart';

import '../models/korisnik.dart';
import '../utils/api_exception.dart';
import 'api_client.dart';

class AuthProvider with ChangeNotifier {
  static const _uloga = 'Admin';
  static const _porukaUloga = 'Pristup desktop aplikaciji imaju samo administratori.';

  static Korisnik? trenutniKorisnik;

  static int get korisnikId => trenutniKorisnik?.id ?? 0;

  Korisnik? get korisnik => trenutniKorisnik;

  Future<Korisnik> login(String korisnickoIme, String lozinka) async {
    ApiClient.obrisiTokene();
    final prijava =
        await ApiClient.post('api/Auth/Prijava', {'korisnickoIme': korisnickoIme, 'lozinka': lozinka})
            as Map<String, dynamic>;
    ApiClient.postaviTokene(prijava);

    final korisnik = Korisnik.fromJson(prijava['korisnik'] as Map<String, dynamic>);
    if (!korisnik.uloge.contains(_uloga)) {
      await logout();
      throw ApiException(_porukaUloga);
    }
    trenutniKorisnik = korisnik;
    notifyListeners();
    return korisnik;
  }

  static Future<void> posaljiKodZaReset(String email) =>
      ApiClient.post('api/Auth/ZaboravljenaLozinka', {'email': email});

  static Future<void> resetujLozinku(String email, String kod, String lozinka, String potvrda) => ApiClient.post(
    'api/Auth/ResetLozinke',
    {'email': email, 'kod': kod, 'novaLozinka': lozinka, 'potvrdaLozinke': potvrda},
  );

  void azurirajKorisnika(Korisnik korisnik) {
    trenutniKorisnik = korisnik;
    notifyListeners();
  }

  Future<void> logout() async {
    try {
      if (ApiClient.prijavljen) await ApiClient.post('api/Auth/Odjava');
    } catch (_) {}
    ocisti();
  }

  void ocisti() {
    ApiClient.obrisiTokene();
    trenutniKorisnik = null;
    notifyListeners();
  }
}
