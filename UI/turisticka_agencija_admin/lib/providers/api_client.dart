import 'dart:convert';
import 'dart:typed_data';

import 'package:http/http.dart' as http;

import '../utils/api_exception.dart';
import '../utils/config.dart';

class ApiClient {
  static String? _accessToken;
  static String? _refreshToken;
  static Future<bool>? _osvjezavanje;

  static void Function()? onSesijaIstekla;

  static bool get prijavljen => _accessToken != null;

  static void postaviTokene(Map<String, dynamic> prijava) {
    _accessToken = prijava['accessToken'] as String?;
    _refreshToken = prijava['refreshToken'] as String?;
  }

  static void obrisiTokene() {
    _accessToken = null;
    _refreshToken = null;
    _slike.clear();
  }

  static Map<String, String> headers() => {
    'Content-Type': 'application/json; charset=utf-8',
    'Accept': 'application/json',
    if (_accessToken != null) 'Authorization': 'Bearer $_accessToken',
  };

  static Uri uri(String path, [Map<String, dynamic>? query]) {
    final params = <String, String>{};
    query?.forEach((key, value) {
      if (value == null) return;
      if (value is String && value.trim().isEmpty) return;
      params[key] = value is DateTime ? value.toIso8601String() : value.toString();
    });
    final base = Uri.parse('${AppConfig.baseUrl}$path');
    return params.isEmpty ? base : base.replace(queryParameters: params);
  }

  static Future<dynamic> get(String path, [Map<String, dynamic>? query]) async {
    final response = await _send(() => http.get(uri(path, query), headers: headers()));
    return _decode(response);
  }

  static Future<dynamic> post(String path, [Object? body]) async {
    final response = await _send(() => http.post(uri(path), headers: headers(), body: jsonEncode(body ?? {})));
    return _decode(response);
  }

  static Future<dynamic> put(String path, Object body) async {
    final response = await _send(() => http.put(uri(path), headers: headers(), body: jsonEncode(body)));
    return _decode(response);
  }

  static Future<void> delete(String path) async {
    await _send(() => http.delete(uri(path), headers: headers()));
  }

  static const _najviseSlika = 80;
  static final _slike = <String, Future<Uint8List?>>{};

  static Future<Uint8List?> slika(String path) {
    return _slike.putIfAbsent(path, () async {
      if (_slike.length >= _najviseSlika) _slike.remove(_slike.keys.first);
      try {
        return (await _send(() => http.get(uri(path), headers: headers()))).bodyBytes;
      } catch (_) {
        _slike.remove(path);
        return null;
      }
    });
  }

  static void zaboraviSliku(String path) => _slike.remove(path);

  static Future<http.Response> _send(Future<http.Response> Function() request, {bool smijeOsvjeziti = true}) async {
    final token = _accessToken;
    http.Response response;
    try {
      response = await request().timeout(const Duration(seconds: 30));
    } catch (_) {
      throw ApiException('Server nije dostupan. Provjerite internet konekciju i da li je API pokrenut.');
    }

    if (response.statusCode >= 200 && response.statusCode < 300) {
      return response;
    }

    if (response.statusCode == 401 && token != null && smijeOsvjeziti) {
      if (_accessToken != token && _accessToken != null || await _osvjeziTokene()) {
        return _send(request, smijeOsvjeziti: false);
      }
      if (prijavljen) {
        obrisiTokene();
        onSesijaIstekla?.call();
      }
      throw ApiException('Prijava je istekla. Prijavite se ponovo.', statusCode: 401);
    }

    final poruka = ApiException.parseMessage(utf8.decode(response.bodyBytes));
    throw ApiException(
      poruka ??
          switch (response.statusCode) {
            401 => 'Pogrešno korisničko ime ili lozinka.',
            403 => 'Nemate pravo na ovu akciju.',
            404 => 'Traženi podatak ne postoji.',
            >= 500 => 'Greška na serveru. Pokušajte ponovo.',
            _ => 'Zahtjev nije ispravan.',
          },
      statusCode: response.statusCode,
    );
  }

  static Future<bool> _osvjeziTokene() {
    return _osvjezavanje ??= () async {
      final refreshToken = _refreshToken;
      if (refreshToken == null) return false;
      try {
        final response = await http
            .post(
              uri('api/Auth/Osvjezi'),
              headers: {'Content-Type': 'application/json; charset=utf-8'},
              body: jsonEncode({'refreshToken': refreshToken}),
            )
            .timeout(const Duration(seconds: 30));
        if (response.statusCode != 200 || _refreshToken != refreshToken) return false;
        postaviTokene(_decode(response) as Map<String, dynamic>);
        return true;
      } catch (_) {
        return false;
      }
    }().whenComplete(() => _osvjezavanje = null);
  }

  static dynamic _decode(http.Response response) {
    if (response.bodyBytes.isEmpty) return null;
    return jsonDecode(utf8.decode(response.bodyBytes));
  }
}
