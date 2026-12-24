import 'package:flutter/material.dart';
import 'package:provider/provider.dart';

import '../models/interakcije.dart';
import '../models/stranica.dart';
import '../providers/providers.dart';
import '../utils/dialogs.dart';
import '../widgets/common.dart';
import '../widgets/stranicenje.dart';
import 'putovanje_detalji_screen.dart';

class FavoritiScreen extends StatefulWidget {
  const FavoritiScreen({super.key});

  @override
  State<FavoritiScreen> createState() => _FavoritiScreenState();
}

class _FavoritiScreenState extends State<FavoritiScreen> with StranicenjeMixin<FavoritiScreen, ListaZelja> {
  @override
  void initState() {
    super.initState();
    ucitaj();
  }

  @override
  Future<Stranica<ListaZelja>> dohvati(int stranica) => context.read<ListaZeljaProvider>().get(stranica: stranica);

  Future<void> _ukloni(ListaZelja z) async {
    final ok = await potvrdi(
      context,
      naslov: 'Lista želja',
      poruka: 'Ukloniti "${z.putovanjeNaziv ?? ''}" sa liste želja?',
      potvrdaTekst: 'Ukloni',
    );
    if (!ok || !mounted) return;
    try {
      await context.read<ListaZeljaProvider>().delete(z.id);
      if (!mounted) return;
      prikaziUspjeh(context, 'Putovanje je uklonjeno sa liste želja.');
      await ucitaj();
    } catch (e) {
      if (mounted) await prikaziGresku(context, e);
    }
  }

  @override
  Widget build(BuildContext context) {
    return StanjeListe(
      ucitavanje: ucitavanje,
      greska: greska,
      prazno: stavke.isEmpty,
      porukaPrazno: 'Lista želja je prazna.\nDodajte putovanje klikom na ♡ na detaljima putovanja.',
      onPonovo: ucitaj,
      child: RefreshIndicator(
        onRefresh: ucitaj,
        child: ListView.builder(
          padding: const EdgeInsets.all(12),
          itemCount: stavke.length + (imaJos ? 1 : 0),
          itemBuilder: (_, i) {
            if (i == stavke.length) return dugmeJos();
            final z = stavke[i];
            return Card(
              child: ListTile(
                leading: const Icon(Icons.favorite, color: Colors.red),
                title: Text(z.putovanjeNaziv ?? 'Putovanje'),
                subtitle: (z.opis ?? '').isEmpty ? null : Text(z.opis!),
                trailing: IconButton(
                  tooltip: 'Ukloni',
                  icon: const Icon(Icons.delete_outline),
                  onPressed: () => _ukloni(z),
                ),
                onTap: () async {
                  await Navigator.of(
                    context,
                  ).push(MaterialPageRoute(builder: (_) => PutovanjeDetaljiScreen(putovanjeId: z.putovanjeId)));
                  ucitaj();
                },
              ),
            );
          },
        ),
      ),
    );
  }
}
