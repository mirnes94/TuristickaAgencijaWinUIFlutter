import 'package:flutter/foundation.dart';

import '../models/stranica.dart';
import 'api_client.dart';

abstract class BaseProvider<T> with ChangeNotifier {
  static const velicinaStranice = 20;
  static const _najvecaStranica = 100;

  final String endpoint;

  BaseProvider(this.endpoint);

  T fromJson(Map<String, dynamic> json);

  Future<Stranica<T>> get({Map<String, dynamic>? filter, int stranica = 1, int velicina = velicinaStranice}) async {
    final data =
        await ApiClient.get(endpoint, {...?filter, 'page': stranica, 'pageSize': velicina}) as Map<String, dynamic>;
    return Stranica(
      (data['items'] as List).map((e) => fromJson(e as Map<String, dynamic>)).toList(),
      data['totalCount'] as int,
    );
  }

  Future<List<T>> getAll({Map<String, dynamic>? filter}) async {
    final sve = <T>[];
    for (var stranica = 1; ; stranica++) {
      final s = await get(filter: filter, stranica: stranica, velicina: _najvecaStranica);
      sve.addAll(s.stavke);
      if (s.stavke.isEmpty || sve.length >= s.ukupno) return sve;
    }
  }

  Future<T> getById(int id) async {
    final data = await ApiClient.get('$endpoint/$id');
    return fromJson(data as Map<String, dynamic>);
  }

  Future<T> akcija(int id, String naziv, [Map<String, dynamic>? body]) async {
    final data = await ApiClient.post('$endpoint/$id/$naziv', body);
    notifyListeners();
    return fromJson(data as Map<String, dynamic>);
  }

  Future<T> insert(Map<String, dynamic> request) async {
    final data = await ApiClient.post(endpoint, request);
    notifyListeners();
    return fromJson(data as Map<String, dynamic>);
  }

  Future<T> update(int id, Map<String, dynamic> request) async {
    final data = await ApiClient.put('$endpoint/$id', request);
    ApiClient.zaboraviSliku('$endpoint/$id/Slika');
    notifyListeners();
    return fromJson(data as Map<String, dynamic>);
  }

  Future<void> delete(int id) async {
    await ApiClient.delete('$endpoint/$id');
    notifyListeners();
  }
}
