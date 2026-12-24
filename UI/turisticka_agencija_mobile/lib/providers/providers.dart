import '../models/interakcije.dart';
import '../models/korisnik.dart';
import '../models/preporuka.dart';
import '../models/putovanje.dart';
import '../models/rezervacija.dart';
import '../models/sifarnici.dart';
import 'api_client.dart';
import 'base_provider.dart';

class GradProvider extends BaseProvider<Grad> {
  GradProvider() : super('api/Gradovi');
  @override
  Grad fromJson(Map<String, dynamic> json) => Grad.fromJson(json);
}

class KorisnikProvider extends BaseProvider<Korisnik> {
  KorisnikProvider() : super('api/Korisnici');
  @override
  Korisnik fromJson(Map<String, dynamic> json) => Korisnik.fromJson(json);
}

class PutovanjeProvider extends BaseProvider<Putovanje> {
  PutovanjeProvider() : super('api/Putovanja');
  @override
  Putovanje fromJson(Map<String, dynamic> json) => Putovanje.fromJson(json);

  Future<List<Preporuka>> preporuke({int? bezPutovanja}) async {
    final data = bezPutovanja == null
        ? await ApiClient.get('api/Recommender/Moje')
        : await ApiClient.get('api/Recommender/GetRecommendedPutovanja/$bezPutovanja');
    return (data as List).map((e) => Preporuka.fromJson(e as Map<String, dynamic>)).toList();
  }
}

class RezervacijaProvider extends BaseProvider<Rezervacija> {
  RezervacijaProvider() : super('api/Rezervacija');
  @override
  Rezervacija fromJson(Map<String, dynamic> json) => Rezervacija.fromJson(json);

  Future<Rezervacija> otkazi(int id, String? razlog) => akcija(id, 'Otkazi', {'razlog': razlog});

  Future<List<RezervacijaHistorija>> historija(int id) async {
    final data = await ApiClient.get('$endpoint/$id/Historija') as List;
    return data.map((e) => RezervacijaHistorija.fromJson(e as Map<String, dynamic>)).toList();
  }
}

class UplataProvider extends BaseProvider<Uplata> {
  UplataProvider() : super('api/Uplate');
  @override
  Uplata fromJson(Map<String, dynamic> json) => Uplata.fromJson(json);
}

class KomentarProvider extends BaseProvider<Komentar> {
  KomentarProvider() : super('api/Komentar');
  @override
  Komentar fromJson(Map<String, dynamic> json) => Komentar.fromJson(json);
}

class OcjenaProvider extends BaseProvider<Ocjena> {
  OcjenaProvider() : super('api/Ocjene');
  @override
  Ocjena fromJson(Map<String, dynamic> json) => Ocjena.fromJson(json);
}

class ListaZeljaProvider extends BaseProvider<ListaZelja> {
  ListaZeljaProvider() : super('api/ListaZelja');
  @override
  ListaZelja fromJson(Map<String, dynamic> json) => ListaZelja.fromJson(json);
}

class ObavijestProvider extends BaseProvider<Obavijest> {
  ObavijestProvider() : super('api/Obavijesti');
  @override
  Obavijest fromJson(Map<String, dynamic> json) => Obavijest.fromJson(json);

  int neprocitanih = 0;

  Future<void> osvjeziBroj() async {
    if (!ApiClient.prijavljen) return;
    try {
      final broj = await ApiClient.get('$endpoint/BrojNeprocitanih') as int;
      if (broj == neprocitanih) return;
      neprocitanih = broj;
      notifyListeners();
    } catch (_) {}
  }

  Future<void> oznaciProcitanu(int id) async {
    await ApiClient.post('$endpoint/$id/Procitana');
    await osvjeziBroj();
  }

  Future<void> oznaciSve() async {
    await ApiClient.post('$endpoint/ProcitaneSve');
    await osvjeziBroj();
  }
}
