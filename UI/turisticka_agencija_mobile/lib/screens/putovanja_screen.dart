import 'package:flutter/material.dart';
import 'package:provider/provider.dart';

import '../models/preporuka.dart';
import '../models/putovanje.dart';
import '../models/sifarnici.dart';
import '../models/stranica.dart';
import '../providers/providers.dart';
import '../utils/formatters.dart';
import '../widgets/api_slika.dart';
import '../widgets/common.dart';
import '../widgets/stranicenje.dart';
import 'putovanje_detalji_screen.dart';

class PutovanjaScreen extends StatefulWidget {
  const PutovanjaScreen({super.key});

  @override
  State<PutovanjaScreen> createState() => _PutovanjaScreenState();
}

class _PutovanjaScreenState extends State<PutovanjaScreen> with StranicenjeMixin<PutovanjaScreen, Putovanje> {
  final _pretraga = TextEditingController();
  List<Preporuka> _preporuke = [];
  List<Grad> _gradovi = [];
  int? _gradId;

  @override
  void initState() {
    super.initState();
    _ucitajSve();
  }

  Future<void> _ucitajSve() async {
    try {
      final gradovi = await context.read<GradProvider>().getAll();
      if (mounted) setState(() => _gradovi = gradovi);
    } catch (_) {}
    if (!mounted) return;
    await Future.wait([_ucitajPreporuke(), ucitaj()]);
  }

  Future<void> _ucitajPreporuke() async {
    try {
      final preporuke = await context.read<PutovanjeProvider>().preporuke();
      if (mounted) setState(() => _preporuke = preporuke);
    } catch (_) {
      if (mounted) setState(() => _preporuke = []);
    }
  }

  @override
  Future<Stranica<Putovanje>> dohvati(int stranica) => context.read<PutovanjeProvider>().get(
    filter: {'nazivPutovanja': _pretraga.text, 'gradId': _gradId, 'samoBuduca': true},
    stranica: stranica,
  );

  Future<void> _otvori(Putovanje p) async {
    await Navigator.of(context).push(MaterialPageRoute(builder: (_) => PutovanjeDetaljiScreen(putovanjeId: p.id)));
    _ucitajPreporuke();
  }

  @override
  Widget build(BuildContext context) {
    return RefreshIndicator(
      onRefresh: _ucitajSve,
      child: ListView(
        padding: const EdgeInsets.all(12),
        children: [
          TextField(
            controller: _pretraga,
            textInputAction: TextInputAction.search,
            decoration: InputDecoration(
              hintText: 'Pretraži po nazivu (npr. Pariz)',
              prefixIcon: const Icon(Icons.search),
              border: const OutlineInputBorder(),
              suffixIcon: IconButton(icon: const Icon(Icons.arrow_forward), onPressed: ucitaj),
            ),
            onSubmitted: (_) => ucitaj(),
          ),
          const SizedBox(height: 10),
          DropdownButtonFormField<int?>(
            key: ValueKey('g-${_gradovi.length}'),
            initialValue: _gradId,
            isExpanded: true,
            decoration: const InputDecoration(
              labelText: 'Destinacija',
              prefixIcon: Icon(Icons.location_on_outlined),
              border: OutlineInputBorder(),
              isDense: true,
            ),
            items: [
              const DropdownMenuItem<int?>(value: null, child: Text('Sve destinacije')),
              for (final g in _gradovi)
                DropdownMenuItem<int?>(value: g.id, child: Text('${g.nazivGrada}, ${g.drzavaNaziv ?? ''}')),
            ],
            onChanged: (v) {
              setState(() => _gradId = v);
              ucitaj();
            },
          ),
          if (_preporuke.isNotEmpty) ...[
            const SizedBox(height: 16),
            Text('Preporučeno za vas', style: Theme.of(context).textTheme.titleMedium),
            const SizedBox(height: 8),
            SizedBox(
              height: 280,
              child: ListView.separated(
                scrollDirection: Axis.horizontal,
                itemCount: _preporuke.length,
                separatorBuilder: (_, _) => const SizedBox(width: 10),
                itemBuilder: (_, i) =>
                    PreporukaKartica(preporuka: _preporuke[i], onTap: () => _otvori(_preporuke[i].putovanje)),
              ),
            ),
          ],
          const SizedBox(height: 16),
          Text('Ponuda putovanja', style: Theme.of(context).textTheme.titleMedium),
          const SizedBox(height: 8),
          SizedBox(
            height: ucitavanje || greska != null || stavke.isEmpty ? 200 : null,
            child: StanjeListe(
              ucitavanje: ucitavanje,
              greska: greska,
              prazno: stavke.isEmpty,
              porukaPrazno: 'Nema putovanja za zadane kriterije.',
              onPonovo: ucitaj,
              child: Column(
                children: [
                  for (final p in stavke) PutovanjeKartica(putovanje: p, onTap: () => _otvori(p)),
                  if (imaJos) dugmeJos(),
                ],
              ),
            ),
          ),
        ],
      ),
    );
  }
}

class PutovanjeKartica extends StatelessWidget {
  final Putovanje putovanje;
  final VoidCallback onTap;

  const PutovanjeKartica({super.key, required this.putovanje, required this.onTap});

  @override
  Widget build(BuildContext context) {
    final p = putovanje;
    return Card(
      clipBehavior: Clip.antiAlias,
      margin: const EdgeInsets.only(bottom: 12),
      child: InkWell(
        onTap: onTap,
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            ApiSlika(p.slika, height: 150, width: double.infinity),
            Padding(
              padding: const EdgeInsets.all(12),
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  Text(p.nazivPutovanja, style: Theme.of(context).textTheme.titleMedium),
                  const SizedBox(height: 6),
                  Row(
                    children: [
                      const Icon(Icons.location_on_outlined, size: 16),
                      const SizedBox(width: 4),
                      Expanded(child: Text(p.gradNaziv ?? '-')),
                      const Icon(Icons.calendar_month_outlined, size: 16),
                      const SizedBox(width: 4),
                      Text(formatDatum(p.datumPolaska)),
                    ],
                  ),
                  const SizedBox(height: 6),
                  Row(
                    children: [
                      const Icon(Icons.star, size: 16, color: Colors.amber),
                      const SizedBox(width: 4),
                      Text(
                        p.brojOcjena == 0 ? 'Nema ocjena' : '${p.prosjecnaOcjena.toStringAsFixed(1)} (${p.brojOcjena})',
                      ),
                      const Spacer(),
                      Text(
                        formatKM(p.cijenaPutovanja),
                        style: TextStyle(fontWeight: FontWeight.bold, color: Theme.of(context).colorScheme.primary),
                      ),
                    ],
                  ),
                ],
              ),
            ),
          ],
        ),
      ),
    );
  }
}

class PreporukaKartica extends StatelessWidget {
  final Preporuka preporuka;
  final VoidCallback onTap;

  const PreporukaKartica({super.key, required this.preporuka, required this.onTap});

  @override
  Widget build(BuildContext context) {
    final putovanje = preporuka.putovanje;
    return SizedBox(
      width: 240,
      child: Card(
        clipBehavior: Clip.antiAlias,
        margin: EdgeInsets.zero,
        child: InkWell(
          onTap: onTap,
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              ApiSlika(putovanje.slika, height: 100, width: double.infinity),
              Padding(
                padding: const EdgeInsets.all(8),
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Text(
                      putovanje.nazivPutovanja,
                      maxLines: 1,
                      overflow: TextOverflow.ellipsis,
                      style: const TextStyle(fontWeight: FontWeight.w600),
                    ),
                    const SizedBox(height: 4),
                    Text(formatDatum(putovanje.datumPolaska), style: Theme.of(context).textTheme.bodySmall),
                    Text(
                      formatKM(putovanje.cijenaPutovanja),
                      style: TextStyle(color: Theme.of(context).colorScheme.primary, fontWeight: FontWeight.bold),
                    ),
                    const SizedBox(height: 4),
                    Tooltip(
                      message: preporuka.objasnjenje,
                      child: Text(
                        preporuka.objasnjenje,
                        maxLines: 5,
                        overflow: TextOverflow.ellipsis,
                        style: Theme.of(context).textTheme.labelSmall,
                      ),
                    ),
                  ],
                ),
              ),
            ],
          ),
        ),
      ),
    );
  }
}
