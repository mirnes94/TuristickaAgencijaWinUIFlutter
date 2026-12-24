import 'package:flutter/material.dart';

import '../models/stranica.dart';
import '../providers/base_provider.dart';
import '../utils/dialogs.dart';

mixin ListaMixin<W extends StatefulWidget, T> on State<W> {
  List<T> lista = [];
  bool ucitavanje = true;
  String? greska;
  int ukupno = 0;
  int _stranica = 1;
  int _zahtjev = 0;

  Future<Stranica<T>> dohvati(int stranica);

  @override
  void initState() {
    super.initState();
    WidgetsBinding.instance.addPostFrameCallback((_) => ucitaj());
  }

  Future<void> ucitaj({int stranica = 1}) async {
    if (!mounted) return;
    final zahtjev = ++_zahtjev;
    setState(() {
      ucitavanje = true;
      greska = null;
    });
    try {
      var podaci = await dohvati(stranica);
      if (podaci.stavke.isEmpty && podaci.ukupno > 0) {
        stranica = _brojStranica(podaci.ukupno);
        podaci = await dohvati(stranica);
      }
      if (!mounted || zahtjev != _zahtjev) return;
      setState(() {
        lista = podaci.stavke;
        ukupno = podaci.ukupno;
        _stranica = stranica;
      });
    } catch (e) {
      if (!mounted || zahtjev != _zahtjev) return;
      setState(() => greska = e.toString());
    } finally {
      if (mounted && zahtjev == _zahtjev) setState(() => ucitavanje = false);
    }
  }

  Future<void> osvjezi() => ucitaj(stranica: _stranica);

  int _brojStranica(int ukupno) => ukupno == 0 ? 1 : (ukupno / BaseProvider.velicinaStranice).ceil();

  Widget stranicenje() {
    final stranica = _stranica;
    final zadnja = _brojStranica(ukupno);
    return Padding(
      padding: const EdgeInsets.fromLTRB(16, 0, 16, 8),
      child: Row(
        mainAxisAlignment: MainAxisAlignment.end,
        children: [
          Text('Ukupno: $ukupno   ·   Stranica $stranica od $zadnja'),
          const SizedBox(width: 8),
          IconButton(
            tooltip: 'Prethodna stranica',
            icon: const Icon(Icons.chevron_left),
            onPressed: ucitavanje || stranica <= 1 ? null : () => ucitaj(stranica: stranica - 1),
          ),
          IconButton(
            tooltip: 'Sljedeća stranica',
            icon: const Icon(Icons.chevron_right),
            onPressed: ucitavanje || stranica >= zadnja ? null : () => ucitaj(stranica: stranica + 1),
          ),
        ],
      ),
    );
  }

  Future<void> otvoriFormu(Widget forma) async {
    final spaseno = await Navigator.of(context).push<bool>(MaterialPageRoute(builder: (_) => forma));
    if (spaseno == true) {
      await osvjezi();
    }
  }

  Future<void> obrisi({
    required String naslov,
    required String opis,
    required Future<void> Function() akcija,
    required String porukaUspjeha,
  }) async {
    final ok = await potvrdi(context, naslov: naslov, poruka: opis);
    if (!ok || !mounted) return;
    try {
      await akcija();
      if (!mounted) return;
      prikaziUspjeh(context, porukaUspjeha);
      await osvjezi();
    } catch (e) {
      if (mounted) await prikaziGresku(context, e);
    }
  }
}

mixin FormaMixin<W extends StatefulWidget> on State<W> {
  final formKey = GlobalKey<FormState>();
  bool spasavanje = false;

  Future<void> sacuvaj(Future<void> Function() akcija, String porukaUspjeha) async {
    if (!(formKey.currentState?.validate() ?? false)) return;
    setState(() => spasavanje = true);
    try {
      await akcija();
      if (!mounted) return;
      prikaziUspjeh(context, porukaUspjeha);
      Navigator.of(context).pop(true);
    } catch (e) {
      if (mounted) await prikaziGresku(context, e);
    } finally {
      if (mounted) setState(() => spasavanje = false);
    }
  }
}
