import 'dart:convert';
import 'dart:typed_data';

import 'package:flutter/material.dart';
import 'package:image_picker/image_picker.dart';

import '../models/korisnik.dart';
import '../utils/dialogs.dart';
import '../utils/formatters.dart';
import '../utils/validators.dart';
import 'api_slika.dart';
import 'common.dart';

class LicniPodaci {
  final TextEditingController jmbg;
  final TextEditingController mjestoRodjenja;
  final TextEditingController adresa;
  DateTime? datumRodjenja;
  Uint8List? novaSlika;
  final String? postojecaSlika;

  LicniPodaci([Korisnik? k])
    : jmbg = TextEditingController(text: k?.jmbg),
      mjestoRodjenja = TextEditingController(text: k?.mjestoRodjenja),
      adresa = TextEditingController(text: k?.adresa),
      datumRodjenja = k?.datumRodjenja,
      postojecaSlika = k?.slika;

  Map<String, dynamic> toJson() => {
    'jmbg': jmbg.text.trim(),
    'datumRodjenja': datumRodjenja?.toIso8601String().substring(0, 10),
    'mjestoRodjenja': mjestoRodjenja.text.trim(),
    'adresa': adresa.text.trim(),
    'slika': novaSlika == null ? null : base64Encode(novaSlika!),
  };

  void dispose() {
    jmbg.dispose();
    mjestoRodjenja.dispose();
    adresa.dispose();
  }
}

class SlikaProfilaPolje extends StatefulWidget {
  final LicniPodaci podaci;

  const SlikaProfilaPolje(this.podaci, {super.key});

  @override
  State<SlikaProfilaPolje> createState() => _SlikaProfilaPoljeState();
}

class _SlikaProfilaPoljeState extends State<SlikaProfilaPolje> {
  Future<void> _odaberi() async {
    try {
      final fajl = await ImagePicker().pickImage(
        source: ImageSource.gallery,
        maxWidth: 800,
        maxHeight: 800,
        imageQuality: 85,
      );
      if (fajl == null) return;
      final bytes = await fajl.readAsBytes();
      if (mounted) setState(() => widget.podaci.novaSlika = bytes);
    } catch (_) {
      if (mounted) await prikaziGresku(context, 'Sliku nije moguće učitati.');
    }
  }

  @override
  Widget build(BuildContext context) {
    final nova = widget.podaci.novaSlika;
    return Column(
      children: [
        ClipOval(
          child: nova != null
              ? Image.memory(nova, width: 96, height: 96, fit: BoxFit.cover)
              : ApiSlika(widget.podaci.postojecaSlika, width: 96, height: 96, ikona: Icons.person_outline),
        ),
        TextButton.icon(
          onPressed: _odaberi,
          icon: const Icon(Icons.photo_library_outlined),
          label: const Text('Odaberi sliku (opciono)'),
        ),
      ],
    );
  }
}

class LicniPodaciPolja extends StatelessWidget {
  final LicniPodaci podaci;

  const LicniPodaciPolja(this.podaci, {super.key});

  @override
  Widget build(BuildContext context) {
    const razmak = SizedBox(height: 14);
    return Column(
      children: [
        FormField<DateTime>(
          initialValue: podaci.datumRodjenja,
          validator: (v) => v == null ? 'Odaberite datum rođenja.' : null,
          builder: (polje) => InkWell(
            onTap: () async {
              final danas = DateTime.now();
              final d = await showDatePicker(
                context: context,
                initialDate: podaci.datumRodjenja ?? DateTime(danas.year - 30),
                firstDate: DateTime(danas.year - 110),
                lastDate: danas.subtract(const Duration(days: 1)),
                initialDatePickerMode: DatePickerMode.year,
              );
              if (d == null) return;
              podaci.datumRodjenja = d;
              polje.didChange(d);
            },
            child: InputDecorator(
              isEmpty: polje.value == null,
              decoration: poljeDekoracija(
                'Datum rođenja *',
                ikona: Icons.cake_outlined,
              ).copyWith(errorText: polje.errorText),
              child: polje.value == null ? null : Text(formatDatum(polje.value)),
            ),
          ),
        ),
        razmak,
        TextFormField(
          controller: podaci.jmbg,
          keyboardType: TextInputType.number,
          decoration: poljeDekoracija('JMBG *', ikona: Icons.badge_outlined, helper: '13 cifara.'),
          validator: (v) => Validators.jmbg(v, datumRodjenja: podaci.datumRodjenja),
        ),
        razmak,
        TextFormField(
          controller: podaci.mjestoRodjenja,
          decoration: poljeDekoracija('Mjesto rođenja *', ikona: Icons.location_city_outlined),
          validator: Validators.duzina(min: 2, max: 100),
        ),
        razmak,
        TextFormField(
          controller: podaci.adresa,
          decoration: poljeDekoracija('Adresa *', ikona: Icons.home_outlined, hint: 'Ulica i broj, mjesto'),
          validator: Validators.duzina(min: 3, max: 200),
        ),
      ],
    );
  }
}
