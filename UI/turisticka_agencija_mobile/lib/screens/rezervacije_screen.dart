import 'package:flutter/material.dart';
import 'package:provider/provider.dart';

import '../models/rezervacija.dart';
import '../models/stranica.dart';
import '../providers/providers.dart';
import '../utils/dialogs.dart';
import '../utils/formatters.dart';
import '../utils/online_placanje.dart';
import '../widgets/common.dart';
import '../widgets/stranicenje.dart';
import 'putovanje_detalji_screen.dart';

class RezervacijeScreen extends StatefulWidget {
  const RezervacijeScreen({super.key});

  @override
  State<RezervacijeScreen> createState() => _RezervacijeScreenState();
}

class _RezervacijeScreenState extends State<RezervacijeScreen> with StranicenjeMixin<RezervacijeScreen, Rezervacija> {
  String? _status;

  @override
  void initState() {
    super.initState();
    ucitaj();
  }

  @override
  Future<Stranica<Rezervacija>> dohvati(int stranica) =>
      context.read<RezervacijaProvider>().get(filter: {'status': _status}, stranica: stranica);

  @override
  Widget build(BuildContext context) {
    return Column(
      children: [
        SingleChildScrollView(
          scrollDirection: Axis.horizontal,
          padding: const EdgeInsets.fromLTRB(12, 12, 12, 4),
          child: Row(
            children: [
              for (final s in <String?>[null, ...StatusRezervacije.svi])
                Padding(
                  padding: const EdgeInsets.only(right: 8),
                  child: ChoiceChip(
                    label: Text(s ?? 'Sve'),
                    selected: _status == s,
                    onSelected: (_) {
                      setState(() => _status = s);
                      ucitaj();
                    },
                  ),
                ),
            ],
          ),
        ),
        Expanded(
          child: StanjeListe(
            ucitavanje: ucitavanje,
            greska: greska,
            prazno: stavke.isEmpty,
            porukaPrazno: 'Nemate rezervacija.',
            onPonovo: ucitaj,
            child: RefreshIndicator(
              onRefresh: ucitaj,
              child: ListView.builder(
                padding: const EdgeInsets.all(12),
                itemCount: stavke.length + (imaJos ? 1 : 0),
                itemBuilder: (_, i) {
                  if (i == stavke.length) return dugmeJos();
                  final r = stavke[i];
                  return Card(
                    child: ListTile(
                      title: Text(r.putovanjeNaziv ?? r.ime),
                      subtitle: Text(
                        'Polazak: ${formatDatum(r.datumPolaska)} · ${r.brojOsoba} os.\n'
                        'Uplaćeno ${formatKM(r.uplaceno)} od ${formatKM(r.ukupnaCijena)}',
                      ),
                      isThreeLine: true,
                      trailing: StatusChip(r.status),
                      onTap: () async {
                        await Navigator.of(
                          context,
                        ).push(MaterialPageRoute(builder: (_) => RezervacijaDetaljiScreen(rezervacijaId: r.id)));
                        ucitaj();
                      },
                    ),
                  );
                },
              ),
            ),
          ),
        ),
      ],
    );
  }
}

class RezervacijaDetaljiScreen extends StatefulWidget {
  final int rezervacijaId;

  const RezervacijaDetaljiScreen({super.key, required this.rezervacijaId});

  @override
  State<RezervacijaDetaljiScreen> createState() => _RezervacijaDetaljiScreenState();
}

class _RezervacijaDetaljiScreenState extends State<RezervacijaDetaljiScreen> {
  Rezervacija? _r;
  List<Uplata> _uplate = [];
  List<RezervacijaHistorija> _historija = [];
  bool _radi = false;
  String? _greska;

  @override
  void initState() {
    super.initState();
    _ucitaj();
  }

  Future<void> _ucitaj() async {
    try {
      final rezervacije = context.read<RezervacijaProvider>();
      final uplateProvider = context.read<UplataProvider>();
      final r = await rezervacije.getById(widget.rezervacijaId);
      final historija = await rezervacije.historija(widget.rezervacijaId);
      final uplate = await uplateProvider.getAll(filter: {'rezervacijaId': widget.rezervacijaId});
      if (mounted) {
        setState(() {
          _r = r;
          _uplate = uplate;
          _historija = historija;
        });
      }
    } catch (e) {
      if (mounted) setState(() => _greska = e.toString());
    }
  }

  Future<void> _plati(double iznos) async {
    setState(() => _radi = true);
    try {
      final placeno = await OnlinePlacanje.platiRezervaciju(context, rezervacijaId: widget.rezervacijaId, iznos: iznos);
      if (!mounted) return;
      if (placeno) prikaziUspjeh(context, 'Uplata od ${formatKM(iznos)} je uspješno izvršena.');
      await _ucitaj();
    } catch (e) {
      if (mounted) await prikaziGresku(context, e);
    } finally {
      if (mounted) setState(() => _radi = false);
    }
  }

  Future<void> _otkazi() async {
    final r = _r!;
    final posto = r.status == StatusRezervacije.potvrdjeno ? 70 : 80;
    final razlog = await unesiRazlog(
      context,
      naslov: 'Otkazivanje rezervacije',
      poruka:
          'Da li sigurno želite otkazati rezervaciju "${r.putovanjeNaziv ?? r.ime}"?'
          '${r.uplaceno > 0 ? '\n\nVraća vam se $posto% uplaćenog iznosa: ${formatKM(r.uplaceno * posto / 100)}.' : ''}',
      potvrdaTekst: 'Otkaži rezervaciju',
    );
    if (razlog == null || !mounted) return;
    setState(() => _radi = true);
    try {
      await context.read<RezervacijaProvider>().otkazi(r.id, razlog);
      if (!mounted) return;
      prikaziUspjeh(context, 'Rezervacija je otkazana.');
      await _ucitaj();
    } catch (e) {
      if (mounted) await prikaziGresku(context, e);
    } finally {
      if (mounted) setState(() => _radi = false);
    }
  }

  @override
  Widget build(BuildContext context) {
    final r = _r;
    return Scaffold(
      appBar: AppBar(title: const Text('Detalji rezervacije')),
      body: _greska != null
          ? Center(child: Text(_greska!))
          : r == null
          ? const Center(child: CircularProgressIndicator())
          : _sadrzaj(r),
    );
  }

  Widget _sadrzaj(Rezervacija r) {
    final preostalo = r.preostalo;
    final sada = DateTime.now();
    final prekasno = r.datumPolaska != null && !r.datumPolaska!.isAfter(sada.add(const Duration(hours: 24)));

    return ListView(
      padding: const EdgeInsets.all(16),
      children: [
        Row(
          children: [
            Expanded(child: Text(r.putovanjeNaziv ?? r.ime, style: Theme.of(context).textTheme.titleLarge)),
            StatusChip(r.status),
          ],
        ),
        const SizedBox(height: 12),
        InfoRed(Icons.flight_takeoff, 'Polazak', formatDatum(r.datumPolaska)),
        InfoRed(Icons.event_note_outlined, 'Rezervisano', formatDatum(r.datumRezervacije)),
        InfoRed(Icons.group_outlined, 'Broj osoba', '${r.brojOsoba}'),
        if (r.vodicImePrezime != null) InfoRed(Icons.badge_outlined, 'Vodič', r.vodicImePrezime!),
        InfoRed(Icons.receipt_long_outlined, 'Ukupno', formatKM(r.ukupnaCijena)),
        InfoRed(Icons.payments_outlined, 'Uplaćeno', formatKM(r.uplaceno)),
        if (r.status == StatusRezervacije.uObradi)
          InfoRed(Icons.account_balance_wallet_outlined, 'Preostalo', formatKM(preostalo)),
        if (r.razlogOtkazivanja != null) InfoRed(Icons.info_outline, 'Razlog', r.razlogOtkazivanja!),
        if (r.statusPovrata != null)
          InfoRed(Icons.currency_exchange, 'Povrat', '${formatKM(r.povrat)}\n${r.statusPovrata}'),
        if ((r.napomena ?? '').isNotEmpty) InfoRed(Icons.notes_outlined, 'Napomena', r.napomena!),
        const SizedBox(height: 16),
        if (r.moze(AkcijeRezervacije.uplati)) ...[
          FilledButton.icon(
            style: FilledButton.styleFrom(minimumSize: const Size.fromHeight(46)),
            onPressed: _radi ? null : () => _plati(preostalo),
            icon: const Icon(Icons.credit_card),
            label: Text('${r.uplaceno == 0 ? 'Plati cijeli iznos' : 'Plati ostatak'} (${formatKM(preostalo)})'),
          ),
          if (r.uplaceno == 0) ...[
            const SizedBox(height: 8),
            OutlinedButton.icon(
              style: OutlinedButton.styleFrom(minimumSize: const Size.fromHeight(46)),
              onPressed: _radi ? null : () => _plati(double.parse((preostalo / 2).toStringAsFixed(2))),
              icon: const Icon(Icons.credit_card),
              label: Text('Plati polovinu (${formatKM(preostalo / 2)})'),
            ),
          ],
        ],
        if (r.moze(AkcijeRezervacije.otkazi) && prekasno)
          const Text('Otkazivanje je moguće najkasnije 24 sata prije polaska.'),
        if (r.moze(AkcijeRezervacije.otkazi) && !prekasno) ...[
          const SizedBox(height: 8),
          TextButton.icon(
            onPressed: _radi ? null : _otkazi,
            icon: Icon(Icons.cancel_outlined, color: Colors.red.shade700),
            label: Text('Otkaži rezervaciju', style: TextStyle(color: Colors.red.shade700)),
          ),
        ],
        if (r.status == StatusRezervacije.zavrseno && r.putovanjeId != null)
          FilledButton.icon(
            style: FilledButton.styleFrom(minimumSize: const Size.fromHeight(46)),
            onPressed: () => Navigator.of(
              context,
            ).push(MaterialPageRoute(builder: (_) => PutovanjeDetaljiScreen(putovanjeId: r.putovanjeId!))),
            icon: const Icon(Icons.star_outline),
            label: const Text('Ocijeni putovanje'),
          ),
        const Divider(height: 32),
        Text('Uplate', style: Theme.of(context).textTheme.titleMedium),
        if (_uplate.isEmpty) const Padding(padding: EdgeInsets.only(top: 8), child: Text('Još nema uplata.')),
        for (final u in _uplate)
          ListTile(
            contentPadding: EdgeInsets.zero,
            leading: const Icon(Icons.receipt_outlined),
            title: Text(formatKM(u.iznos)),
            subtitle: Text(opisUplate(u)),
          ),
        const Divider(height: 32),
        Text('Historija', style: Theme.of(context).textTheme.titleMedium),
        for (final h in _historija)
          ListTile(
            contentPadding: EdgeInsets.zero,
            leading: const Icon(Icons.history),
            title: Text(h.stariStatus == null ? 'Rezervacija kreirana' : '${h.stariStatus} → ${h.noviStatus}'),
            subtitle: Text('${formatDatumVrijeme(h.datum)} · ${h.izvrsio}${h.razlog == null ? '' : '\n${h.razlog}'}'),
          ),
      ],
    );
  }
}
