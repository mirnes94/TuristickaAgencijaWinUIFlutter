import 'package:flutter/material.dart';

import '../providers/auth_provider.dart';
import '../utils/dialogs.dart';
import '../utils/validators.dart';

class ResetLozinkeScreen extends StatefulWidget {
  const ResetLozinkeScreen({super.key});

  @override
  State<ResetLozinkeScreen> createState() => _ResetLozinkeScreenState();
}

class _ResetLozinkeScreenState extends State<ResetLozinkeScreen> {
  final _formKey = GlobalKey<FormState>();
  final _email = TextEditingController();
  final _kod = TextEditingController();
  final _lozinka = TextEditingController();
  final _potvrda = TextEditingController();
  bool _kodPoslan = false;
  bool _radi = false;

  @override
  void dispose() {
    for (final c in [_email, _kod, _lozinka, _potvrda]) {
      c.dispose();
    }
    super.dispose();
  }

  Future<void> _izvrsi(Future<void> Function() akcija) async {
    setState(() => _radi = true);
    try {
      await akcija();
    } catch (e) {
      if (mounted) await prikaziGresku(context, e);
    } finally {
      if (mounted) setState(() => _radi = false);
    }
  }

  Future<void> _posaljiKod() async {
    if (!_formKey.currentState!.validate()) return;
    await _izvrsi(() async {
      await AuthProvider.posaljiKodZaReset(_email.text.trim());
      if (mounted) setState(() => _kodPoslan = true);
    });
  }

  Future<void> _resetuj() async {
    if (!_formKey.currentState!.validate()) return;
    await _izvrsi(() async {
      await AuthProvider.resetujLozinku(_email.text.trim(), _kod.text.trim(), _lozinka.text, _potvrda.text);
      if (!mounted) return;
      prikaziUspjeh(context, 'Lozinka je promijenjena. Prijavite se novom lozinkom.');
      Navigator.of(context).pop();
    });
  }

  InputDecoration _polje(String label, IconData ikona) =>
      InputDecoration(labelText: label, prefixIcon: Icon(ikona), border: const OutlineInputBorder());

  @override
  Widget build(BuildContext context) {
    const razmak = SizedBox(height: 14);
    return Scaffold(
      appBar: AppBar(title: const Text('Zaboravljena lozinka')),
      body: Center(
        child: ConstrainedBox(
          constraints: const BoxConstraints(maxWidth: 440),
          child: Form(
            key: _formKey,
            child: ListView(
              padding: const EdgeInsets.all(20),
              shrinkWrap: true,
              children: [
                Text(
                  _kodPoslan
                      ? 'Ako nalog sa adresom ${_email.text.trim()} postoji, poslali smo kod koji vrijedi 15 minuta.'
                      : 'Unesite email sa kojim ste registrovani i poslat ćemo vam kod za novu lozinku.',
                ),
                const SizedBox(height: 20),
                TextFormField(
                  controller: _email,
                  enabled: !_kodPoslan,
                  keyboardType: TextInputType.emailAddress,
                  decoration: _polje('Email *', Icons.email_outlined),
                  validator: Validators.email,
                ),
                if (_kodPoslan) ...[
                  razmak,
                  TextFormField(
                    controller: _kod,
                    keyboardType: TextInputType.number,
                    decoration: _polje('Kod iz emaila *', Icons.pin_outlined),
                    validator: (v) => RegExp(r'^\d{6}$').hasMatch(v?.trim() ?? '') ? null : 'Kod ima tačno 6 cifara.',
                  ),
                  razmak,
                  TextFormField(
                    controller: _lozinka,
                    obscureText: true,
                    decoration: _polje('Nova lozinka *', Icons.lock_outline),
                    validator: (v) => Validators.lozinka(v),
                  ),
                  razmak,
                  TextFormField(
                    controller: _potvrda,
                    obscureText: true,
                    decoration: _polje('Potvrda lozinke *', Icons.lock_outline),
                    validator: (v) => v != _lozinka.text ? 'Lozinka i potvrda se ne podudaraju.' : null,
                  ),
                ],
                const SizedBox(height: 24),
                FilledButton(
                  style: FilledButton.styleFrom(minimumSize: const Size.fromHeight(48)),
                  onPressed: _radi ? null : (_kodPoslan ? _resetuj : _posaljiKod),
                  child: Text(_kodPoslan ? 'Postavi novu lozinku' : 'Pošalji kod'),
                ),
                if (_kodPoslan)
                  TextButton(
                    onPressed: _radi ? null : () => setState(() => _kodPoslan = false),
                    child: const Text('Kod nije stigao? Pokušajte ponovo'),
                  ),
              ],
            ),
          ),
        ),
      ),
    );
  }
}
