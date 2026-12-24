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

class PopunjenostScreen extends StatefulWidget {
  const PopunjenostScreen({super.key});

  @override
  State<PopunjenostScreen> createState() => _PopunjenostScreenState();
}

class _PopunjenostScreenState extends State<PopunjenostScreen> {
  DateTimeRange _period = DateTimeRange(
    start: DateTime(DateTime.now().year, 1, 1),
    end: DateTime(DateTime.now().year, 12, 31),
  );
  PopunjenostIzvjestaj? _izvjestaj;
  Uint8List? _pdf;
  bool _ucitavanje = false;

  String get _nazivFajla {
    String dan(DateTime d) => d.toIso8601String().substring(0, 10);
    final r = _izvjestaj;
    return 'izvjestaj-popunjenost-${dan(r?.datumOd ?? _period.start)}-${dan(r?.datumDo ?? _period.end)}.pdf';
  }

  Future<void> _odaberiPeriod() async {
    final p = await showDateRangePicker(
      context: context,
      initialDateRange: _period,
      firstDate: DateTime(2000),
      lastDate: DateTime(2100),
      builder: (_, child) => Center(
        child: ConstrainedBox(constraints: const BoxConstraints(maxWidth: 460, maxHeight: 640), child: child),
      ),
    );
    if (p != null) setState(() => _period = p);
  }

  Future<void> _generisi() async {
    setState(() => _ucitavanje = true);
    try {
      final izvjestaj = await context.read<IzvjestajProvider>().popunjenost(_period.start, _period.end);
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

  String _procenat(double p) => '${p.toStringAsFixed(1).replaceAll('.', ',')} %';

  Future<Uint8List> _kreirajPdf(PopunjenostIzvjestaj r) => kreirajPdf(
    naslov: 'Izvještaj o popunjenosti putovanja',
    period: '${formatDatum(r.datumOd)} - ${formatDatum(r.datumDo)}',
    sadrzaj: [
      pdfKartice({
        'Broj putovanja': '${r.stavke.length}',
        'Rezervisano mjesta': '${r.rezervisanoMjesta} / ${r.ukupnoMjesta}',
        'Popunjenost': _procenat(r.popunjenost),
      }),
      pw.SizedBox(height: 12),
      pdfKartice({
        'Otkazane rezervacije': '${r.otkazanihRezervacija}',
        'Prihod (uplate - povrati)': formatKM(r.prihod),
      }),
      pw.SizedBox(height: 20),
      pdfPodnaslov('Putovanja po datumu polaska'),
      if (r.stavke.isEmpty)
        pw.Text('Nema putovanja sa polaskom u odabranom periodu.')
      else
        pdfTabela(
          ['Putovanje', 'Destinacija', 'Polazak', 'Mjesta', 'Rezerv.', 'Popunj.', 'Otkaz.', 'Prihod'],
          [
            for (final s in r.stavke)
              [
                s.putovanje,
                s.destinacija,
                formatDatum(s.datumPolaska),
                '${s.brojMjesta}',
                '${s.rezervisanoMjesta}',
                _procenat(s.popunjenost),
                '${s.otkazanihRezervacija}',
                formatKM(s.prihod),
              ],
          ],
          desno: {3, 4, 5, 6, 7},
          font: 8,
        ),
    ],
  );

  @override
  Widget build(BuildContext context) {
    final r = _izvjestaj;
    return MasterScreen(
      title: 'Izvještaj popunjenosti',
      child: Column(
        children: [
          Padding(
            padding: const EdgeInsets.all(16),
            child: Wrap(
              spacing: 12,
              runSpacing: 12,
              crossAxisAlignment: WrapCrossAlignment.center,
              children: [
                OutlinedButton.icon(
                  onPressed: _odaberiPeriod,
                  icon: const Icon(Icons.date_range_outlined),
                  label: Text('Polazak: ${formatDatum(_period.start)} - ${formatDatum(_period.end)}'),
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
          if (r != null)
            Padding(
              padding: const EdgeInsets.symmetric(horizontal: 16),
              child: Text(
                '${r.stavke.length} putovanja, popunjenost ${_procenat(r.popunjenost)}, prihod ${formatKM(r.prihod)}',
                style: Theme.of(context).textTheme.titleSmall,
              ),
            ),
          Expanded(
            child: PdfPregled(
              pdf: _pdf,
              ucitavanje: _ucitavanje,
              nazivFajla: _nazivFajla,
              uputa: 'Odaberite period polaska, pa kliknite "Generiši izvještaj".',
            ),
          ),
        ],
      ),
    );
  }
}
