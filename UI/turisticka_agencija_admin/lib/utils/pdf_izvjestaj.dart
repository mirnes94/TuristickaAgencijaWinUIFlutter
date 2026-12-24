import 'dart:io';
import 'dart:typed_data';

import 'package:file_picker/file_picker.dart';
import 'package:flutter/material.dart';
import 'package:flutter/services.dart' show rootBundle;
import 'package:pdf/pdf.dart';
import 'package:pdf/widgets.dart' as pw;
import 'package:printing/printing.dart';

import 'dialogs.dart';
import 'formatters.dart';

Future<Uint8List> kreirajPdf({required String naslov, required String period, required List<pw.Widget> sadrzaj}) async {
  final font = pw.Font.ttf(await rootBundle.load('assets/fonts/DejaVuSans.ttf'));
  final bold = pw.Font.ttf(await rootBundle.load('assets/fonts/DejaVuSans-Bold.ttf'));
  final doc = pw.Document(
    theme: pw.ThemeData.withFont(base: font, bold: bold),
  );

  doc.addPage(
    pw.MultiPage(
      pageFormat: PdfPageFormat.a4,
      margin: const pw.EdgeInsets.all(32),
      header: (ctx) => pw.Container(
        padding: const pw.EdgeInsets.only(bottom: 8),
        decoration: const pw.BoxDecoration(border: pw.Border(bottom: pw.BorderSide(width: 0.5))),
        child: pw.Row(
          mainAxisAlignment: pw.MainAxisAlignment.spaceBetween,
          children: [
            pw.Text('Turistička agencija', style: const pw.TextStyle(fontWeight: pw.FontWeight.bold)),
            pw.Text('Generisano: ${formatDatumVrijeme(DateTime.now())}', style: const pw.TextStyle(fontSize: 9)),
          ],
        ),
      ),
      footer: (ctx) => pw.Align(
        alignment: pw.Alignment.centerRight,
        child: pw.Text('Stranica ${ctx.pageNumber} / ${ctx.pagesCount}', style: const pw.TextStyle(fontSize: 9)),
      ),
      build: (ctx) => [
        pw.SizedBox(height: 12),
        pw.Text(naslov, style: const pw.TextStyle(fontSize: 20, fontWeight: pw.FontWeight.bold)),
        pw.Text('Period: $period'),
        pw.SizedBox(height: 16),
        ...sadrzaj,
      ],
    ),
  );
  return doc.save();
}

pw.Widget pdfPodnaslov(String tekst) => pw.Padding(
  padding: const pw.EdgeInsets.only(bottom: 6),
  child: pw.Text(tekst, style: const pw.TextStyle(fontSize: 14, fontWeight: pw.FontWeight.bold)),
);

pw.Widget pdfKartice(Map<String, String> vrijednosti) => pw.Row(
  children: [
    for (final (i, e) in vrijednosti.entries.indexed) ...[
      if (i > 0) pw.SizedBox(width: 12),
      pw.Expanded(
        child: pw.Container(
          padding: const pw.EdgeInsets.all(10),
          decoration: pw.BoxDecoration(
            border: pw.Border.all(color: PdfColors.grey500, width: 0.5),
            borderRadius: const pw.BorderRadius.all(pw.Radius.circular(4)),
          ),
          child: pw.Column(
            crossAxisAlignment: pw.CrossAxisAlignment.start,
            children: [
              pw.Text(e.key, style: const pw.TextStyle(fontSize: 9, color: PdfColors.grey700)),
              pw.Text(e.value, style: const pw.TextStyle(fontSize: 14, fontWeight: pw.FontWeight.bold)),
            ],
          ),
        ),
      ),
    ],
  ],
);

pw.Widget pdfTabela(List<String> zaglavlje, List<List<String>> redovi, {Set<int> desno = const {}, double? font}) =>
    pw.TableHelper.fromTextArray(
      headers: zaglavlje,
      data: redovi,
      headerStyle: pw.TextStyle(fontSize: font, fontWeight: pw.FontWeight.bold),
      headerDecoration: const pw.BoxDecoration(color: PdfColors.grey300),
      cellStyle: pw.TextStyle(fontSize: font),
      cellAlignments: {for (final i in desno) i: pw.Alignment.centerRight},
    );

class PdfAkcije extends StatelessWidget {
  final Uint8List pdf;
  final String nazivFajla;

  const PdfAkcije({super.key, required this.pdf, required this.nazivFajla});

  Future<void> _sacuvaj(BuildContext context) async {
    try {
      final putanja = await FilePicker.saveFile(
        dialogTitle: 'Sačuvaj izvještaj',
        fileName: nazivFajla,
        type: FileType.custom,
        allowedExtensions: ['pdf'],
        bytes: pdf,
      );
      if (putanja == null) return;
      await File(putanja).writeAsBytes(pdf, flush: true);
      if (context.mounted) prikaziUspjeh(context, 'Izvještaj je sačuvan: $putanja');
    } catch (e) {
      if (context.mounted) await prikaziGresku(context, e);
    }
  }

  @override
  Widget build(BuildContext context) => Wrap(
    spacing: 12,
    runSpacing: 12,
    children: [
      OutlinedButton.icon(
        onPressed: () => _sacuvaj(context),
        icon: const Icon(Icons.download),
        label: const Text('Preuzmi PDF'),
      ),
      OutlinedButton.icon(
        onPressed: () => Printing.layoutPdf(name: nazivFajla, onLayout: (_) async => pdf),
        icon: const Icon(Icons.print_outlined),
        label: const Text('Štampaj'),
      ),
    ],
  );
}

class PdfPregled extends StatelessWidget {
  final Uint8List? pdf;
  final bool ucitavanje;
  final String nazivFajla;
  final String uputa;

  const PdfPregled({
    super.key,
    required this.pdf,
    required this.ucitavanje,
    required this.nazivFajla,
    required this.uputa,
  });

  @override
  Widget build(BuildContext context) {
    final p = pdf;
    if (ucitavanje) return const Center(child: CircularProgressIndicator());
    if (p == null) return Center(child: Text(uputa));
    return PdfPreview(
      build: (_) async => p,
      allowSharing: false,
      allowPrinting: false,
      canChangePageFormat: false,
      canChangeOrientation: false,
      canDebug: false,
      pdfFileName: nazivFajla,
    );
  }
}
