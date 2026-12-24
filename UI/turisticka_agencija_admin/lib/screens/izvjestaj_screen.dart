import 'dart:typed_data';

import 'package:flutter/material.dart';
import 'package:pdf/widgets.dart' as pw;
import 'package:provider/provider.dart';

import '../layouts/master_screen.dart';
import '../models/izvjestaji.dart';
import '../providers/providers.dart';
import '../utils/dialogs.dart';
import '../utils/formatters.dart';
import '../utils/pdf_izvjestaj.dart';

class IzvjestajScreen extends StatefulWidget {
  const IzvjestajScreen({super.key});

  @override
  State<IzvjestajScreen> createState() => _IzvjestajScreenState();
}

class _IzvjestajScreenState extends State<IzvjestajScreen> {
  int _godina = DateTime.now().year;
  int _mjesec = DateTime.now().month;
  UplateIzvjestaj? _izvjestaj;
  Uint8List? _pdf;
  bool _ucitavanje = false;

  Future<void> _generisi() async {
    setState(() => _ucitavanje = true);
    try {
      final izvjestaj = await context.read<IzvjestajProvider>().uplate(_godina, _mjesec);
      final pdf = await _kreirajPdf(izvjestaj);
      if (!mounted) return;
      setState(() {
        _izvjestaj = izvjestaj;
        _pdf = pdf;
      });
    } catch (e) {
      if (mounted) await prikaziGresku(context, e);
    } finally {
      if (mounted) setState(() => _ucitavanje = false);
    }
  }

  String get _nazivFajla =>
      'izvjestaj-uplate-${_izvjestaj?.godina ?? _godina}-${(_izvjestaj?.mjesec ?? _mjesec).toString().padLeft(2, '0')}.pdf';

  Future<Uint8List> _kreirajPdf(UplateIzvjestaj r) => kreirajPdf(
    naslov: 'Izvještaj o uplatama',
    period: '${mjeseci[r.mjesec - 1]} ${r.godina}.',
    sadrzaj: [
      pdfKartice({
        'Broj uplata': '${r.brojUplata}',
        'Ukupan iznos': formatKM(r.ukupanIznos),
        'Prosječna uplata': formatKM(r.prosjecnaUplata),
      }),
      pw.SizedBox(height: 12),
      pdfKartice({'Povrati klijentima': formatKM(r.ukupnoPovrata), 'Neto (uplate - povrati)': formatKM(r.neto)}),
      pw.SizedBox(height: 20),
      pdfPodnaslov('Prihod po putovanjima'),
      if (r.poPutovanjima.isEmpty)
        pw.Text('Nema uplata u odabranom periodu.')
      else
        pdfTabela(
          ['Putovanje', 'Broj uplata', 'Iznos'],
          [
            for (final p in r.poPutovanjima) [p.putovanje, '${p.brojUplata}', formatKM(p.iznos)],
          ],
          desno: {1, 2},
        ),
      if (r.stavke.isNotEmpty) ...[
        pw.SizedBox(height: 20),
        pdfPodnaslov('Pojedinačne uplate'),
        pdfTabela(
          ['Datum', 'Klijent', 'Putovanje', 'Iznos'],
          [
            for (final s in r.stavke) [formatDatumVrijeme(s.datum), s.korisnik, s.putovanje, formatKM(s.iznos)],
          ],
          desno: {3},
          font: 9,
        ),
      ],
    ],
  );

  @override
  Widget build(BuildContext context) {
    final godine = [for (var g = DateTime.now().year; g >= DateTime.now().year - 4; g--) g];

    return MasterScreen(
      title: 'Izvještaj uplata',
      child: Column(
        children: [
          Padding(
            padding: const EdgeInsets.all(16),
            child: Wrap(
              spacing: 12,
              runSpacing: 12,
              crossAxisAlignment: WrapCrossAlignment.center,
              children: [
                SizedBox(
                  width: 180,
                  child: DropdownButtonFormField<int>(
                    initialValue: _mjesec,
                    isExpanded: true,
                    decoration: const InputDecoration(labelText: 'Mjesec', border: OutlineInputBorder(), isDense: true),
                    items: [for (var m = 1; m <= 12; m++) DropdownMenuItem(value: m, child: Text(mjeseci[m - 1]))],
                    onChanged: (v) => setState(() => _mjesec = v ?? _mjesec),
                  ),
                ),
                SizedBox(
                  width: 140,
                  child: DropdownButtonFormField<int>(
                    initialValue: _godina,
                    isExpanded: true,
                    decoration: const InputDecoration(labelText: 'Godina', border: OutlineInputBorder(), isDense: true),
                    items: [for (final g in godine) DropdownMenuItem(value: g, child: Text('$g'))],
                    onChanged: (v) => setState(() => _godina = v ?? _godina),
                  ),
                ),
                FilledButton.icon(
                  onPressed: _ucitavanje ? null : _generisi,
                  icon: const Icon(Icons.assessment_outlined),
                  label: const Text('Generiši izvještaj'),
                ),
                if (_pdf != null) PdfAkcije(pdf: _pdf!, nazivFajla: _nazivFajla),
              ],
            ),
          ),
          if (_izvjestaj != null)
            Padding(
              padding: const EdgeInsets.symmetric(horizontal: 16),
              child: Text(
                '${mjeseci[_izvjestaj!.mjesec - 1]} ${_izvjestaj!.godina}: ${_izvjestaj!.brojUplata} uplata, '
                'ukupno ${formatKM(_izvjestaj!.ukupanIznos)}, povrati ${formatKM(_izvjestaj!.ukupnoPovrata)}, neto ${formatKM(_izvjestaj!.neto)}',
                style: Theme.of(context).textTheme.titleSmall,
              ),
            ),
          Expanded(
            child: PdfPregled(
              pdf: _pdf,
              ucitavanje: _ucitavanje,
              nazivFajla: _nazivFajla,
              uputa: 'Odaberite mjesec i godinu, pa kliknite "Generiši izvještaj".',
            ),
          ),
        ],
      ),
    );
  }
}
