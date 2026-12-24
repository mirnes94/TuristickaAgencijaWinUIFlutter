import 'package:flutter/material.dart';

void prikaziUspjeh(BuildContext context, String poruka) {
  ScaffoldMessenger.of(context).showSnackBar(
    SnackBar(
      content: Row(
        children: [
          const Icon(Icons.check_circle_outline, color: Colors.white),
          const SizedBox(width: 12),
          Expanded(child: Text(poruka)),
        ],
      ),
      backgroundColor: Colors.green.shade700,
      behavior: SnackBarBehavior.floating,
      width: 520,
    ),
  );
}

Future<void> prikaziGresku(BuildContext context, Object greska) {
  return showDialog<void>(
    context: context,
    builder: (ctx) => AlertDialog(
      icon: const Icon(Icons.error_outline, color: Colors.red),
      title: const Text('Greška'),
      content: Text(greska.toString().replaceFirst('Exception: ', '')),
      actions: [FilledButton(onPressed: () => Navigator.pop(ctx), child: const Text('U redu'))],
    ),
  );
}

Future<bool> potvrdi(
  BuildContext context, {
  required String naslov,
  required String poruka,
  String potvrdaTekst = 'Obriši',
  bool opasno = true,
}) async {
  final rezultat = await showDialog<bool>(
    context: context,
    builder: (ctx) => AlertDialog(
      icon: Icon(
        opasno ? Icons.warning_amber_rounded : Icons.help_outline,
        color: opasno ? Colors.orange.shade800 : null,
      ),
      title: Text(naslov),
      content: Text(poruka),
      actions: [
        TextButton(onPressed: () => Navigator.pop(ctx, false), child: const Text('Odustani')),
        FilledButton(
          style: opasno ? FilledButton.styleFrom(backgroundColor: Colors.red.shade700) : null,
          onPressed: () => Navigator.pop(ctx, true),
          child: Text(potvrdaTekst),
        ),
      ],
    ),
  );
  return rezultat ?? false;
}

Future<String?> unesiRazlog(
  BuildContext context, {
  required String naslov,
  required String poruka,
  required String potvrdaTekst,
  bool obavezan = false,
}) {
  final formKey = GlobalKey<FormState>();
  var tekst = '';
  return showDialog<String>(
    context: context,
    builder: (ctx) => AlertDialog(
      icon: Icon(Icons.warning_amber_rounded, color: Colors.orange.shade800),
      title: Text(naslov),
      content: Form(
        key: formKey,
        child: SingleChildScrollView(
          child: Column(
            mainAxisSize: MainAxisSize.min,
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Text(poruka),
              const SizedBox(height: 16),
              TextFormField(
                maxLines: 3,
                minLines: 1,
                maxLength: 500,
                decoration: InputDecoration(
                  labelText: obavezan ? 'Razlog *' : 'Razlog (opciono)',
                  border: const OutlineInputBorder(),
                ),
                onChanged: (v) => tekst = v,
                validator: (v) => obavezan && (v ?? '').trim().isEmpty ? 'Unesite razlog.' : null,
              ),
            ],
          ),
        ),
      ),
      actions: [
        TextButton(onPressed: () => Navigator.pop(ctx), child: const Text('Odustani')),
        FilledButton(
          style: FilledButton.styleFrom(backgroundColor: Colors.red.shade700),
          onPressed: () {
            if (formKey.currentState!.validate()) Navigator.pop(ctx, tekst.trim());
          },
          child: Text(potvrdaTekst),
        ),
      ],
    ),
  );
}
