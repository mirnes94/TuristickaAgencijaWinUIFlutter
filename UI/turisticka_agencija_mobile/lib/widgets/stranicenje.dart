import 'package:flutter/material.dart';

import '../models/stranica.dart';

mixin StranicenjeMixin<W extends StatefulWidget, T> on State<W> {
  List<T> stavke = [];
  int ukupno = 0;
  bool ucitavanje = true;
  bool _ucitavaJos = false;
  String? greska;
  int _stranica = 1;
  int _zahtjev = 0;

  Future<Stranica<T>> dohvati(int stranica);

  Future<void> ucitaj({bool tiho = false}) async {
    if (!mounted) return;
    final zahtjev = ++_zahtjev;
    setState(() {
      ucitavanje = !tiho;
      _ucitavaJos = false;
      greska = null;
    });
    try {
      final s = await dohvati(1);
      if (!mounted || zahtjev != _zahtjev) return;
      setState(() {
        stavke = s.stavke;
        ukupno = s.ukupno;
        _stranica = 1;
      });
    } catch (e) {
      if (mounted && zahtjev == _zahtjev && !tiho) setState(() => greska = e.toString());
    } finally {
      if (mounted && zahtjev == _zahtjev) setState(() => ucitavanje = false);
    }
  }

  Future<void> _ucitajJos() async {
    final zahtjev = _zahtjev;
    setState(() => _ucitavaJos = true);
    try {
      final s = await dohvati(_stranica + 1);
      if (!mounted || zahtjev != _zahtjev) return;
      setState(() {
        stavke = [...stavke, ...s.stavke];
        ukupno = s.ukupno;
        _stranica++;
      });
    } catch (e) {
      if (mounted) ScaffoldMessenger.of(context).showSnackBar(SnackBar(content: Text(e.toString())));
    } finally {
      if (mounted && zahtjev == _zahtjev) setState(() => _ucitavaJos = false);
    }
  }

  bool get imaJos => stavke.length < ukupno;

  Widget dugmeJos() => Padding(
    padding: const EdgeInsets.symmetric(vertical: 8),
    child: Center(
      child: OutlinedButton(
        onPressed: _ucitavaJos ? null : _ucitajJos,
        child: Text(_ucitavaJos ? 'Učitavanje...' : 'Učitaj još (${stavke.length} od $ukupno)'),
      ),
    ),
  );
}
