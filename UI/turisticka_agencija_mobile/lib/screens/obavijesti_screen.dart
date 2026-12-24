import 'package:flutter/material.dart';
import 'package:provider/provider.dart';

import '../models/interakcije.dart';
import '../models/stranica.dart';
import '../providers/providers.dart';
import '../utils/dialogs.dart';
import '../utils/formatters.dart';
import '../widgets/api_slika.dart';
import '../widgets/common.dart';
import '../widgets/stranicenje.dart';

class ObavijestiScreen extends StatefulWidget {
  const ObavijestiScreen({super.key});

  @override
  State<ObavijestiScreen> createState() => _ObavijestiScreenState();
}

class _ObavijestiScreenState extends State<ObavijestiScreen> with StranicenjeMixin<ObavijestiScreen, Obavijest> {
  late final ObavijestProvider _provider = context.read<ObavijestProvider>();
  late int _neprocitanih = _provider.neprocitanih;

  @override
  void initState() {
    super.initState();
    _provider.addListener(_promjena);
    ucitaj();
  }

  @override
  void dispose() {
    _provider.removeListener(_promjena);
    super.dispose();
  }

  void _promjena() {
    final stigloNovo = _provider.neprocitanih > _neprocitanih;
    _neprocitanih = _provider.neprocitanih;
    if (stigloNovo) ucitaj(tiho: true);
  }

  @override
  Future<Stranica<Obavijest>> dohvati(int stranica) => _provider.get(stranica: stranica);

  Future<void> _otvori(Obavijest o) async {
    if (!o.procitana) {
      _provider.oznaciProcitanu(o.id).then((_) {
        if (mounted) ucitaj(tiho: true);
      }, onError: (_) {});
    }
    await showModalBottomSheet<void>(
      context: context,
      isScrollControlled: true,
      showDragHandle: true,
      builder: (ctx) => SafeArea(
        child: SingleChildScrollView(
          padding: const EdgeInsets.fromLTRB(20, 0, 20, 24),
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            mainAxisSize: MainAxisSize.min,
            children: [
              if (o.slika != null) ...[
                ApiSlika(o.slika, height: 180, width: double.infinity, zaobljenje: 8),
                const SizedBox(height: 12),
              ],
              Text(o.naziv, style: Theme.of(ctx).textTheme.titleLarge),
              Text(formatDatumVrijeme(o.datum), style: Theme.of(ctx).textTheme.bodySmall),
              const SizedBox(height: 12),
              Text(o.sadrzaj),
            ],
          ),
        ),
      ),
    );
  }

  Future<void> _sveProcitane() async {
    try {
      await _provider.oznaciSve();
      if (mounted) await ucitaj(tiho: true);
    } catch (e) {
      if (mounted) await prikaziGresku(context, e);
    }
  }

  @override
  Widget build(BuildContext context) {
    final imaNeprocitanih = context.watch<ObavijestProvider>().neprocitanih > 0;
    return Column(
      children: [
        if (imaNeprocitanih)
          Align(
            alignment: Alignment.centerRight,
            child: TextButton.icon(
              onPressed: _sveProcitane,
              icon: const Icon(Icons.done_all),
              label: const Text('Označi sve kao pročitano'),
            ),
          ),
        Expanded(
          child: StanjeListe(
            ucitavanje: ucitavanje,
            greska: greska,
            prazno: stavke.isEmpty,
            porukaPrazno: 'Nema obavijesti.',
            onPonovo: ucitaj,
            child: RefreshIndicator(
              onRefresh: ucitaj,
              child: ListView.builder(
                padding: const EdgeInsets.all(12),
                itemCount: stavke.length + (imaJos ? 1 : 0),
                itemBuilder: (_, i) {
                  if (i == stavke.length) return dugmeJos();
                  final o = stavke[i];
                  return Card(
                    color: o.procitana ? null : Theme.of(context).colorScheme.primaryContainer,
                    child: ListTile(
                      leading: o.slika != null
                          ? ApiSlika.mala(o.slika)
                          : Icon(o.korisnikId == null ? Icons.campaign_outlined : Icons.person_pin_outlined),
                      title: Text(
                        o.naziv,
                        style: TextStyle(fontWeight: o.procitana ? FontWeight.normal : FontWeight.bold),
                      ),
                      subtitle: Text(
                        '${formatDatumVrijeme(o.datum)}\n${o.sadrzaj}',
                        maxLines: 2,
                        overflow: TextOverflow.ellipsis,
                      ),
                      trailing: o.procitana ? null : const Icon(Icons.circle, size: 12, color: Colors.red),
                      onTap: () => _otvori(o),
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
