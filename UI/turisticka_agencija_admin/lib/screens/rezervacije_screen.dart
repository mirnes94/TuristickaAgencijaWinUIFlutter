import 'package:flutter/material.dart';
import 'package:provider/provider.dart';

import '../layouts/master_screen.dart';
import '../models/korisnik.dart';
import '../models/putovanje.dart';
import '../models/rezervacija.dart';
import '../models/stranica.dart';
import '../providers/providers.dart';
import '../utils/dialogs.dart';
import '../utils/formatters.dart';
import '../utils/validators.dart';
import '../widgets/common.dart';
import '../widgets/mixins.dart';

Color bojaStatusa(String status) {
  switch (status) {
    case StatusRezervacije.potvrdjeno:
      return Colors.green.shade700;
    case StatusRezervacije.otkazano:
      return Colors.red.shade700;
    case StatusRezervacije.zavrseno:
      return Colors.blue.shade700;
    default:
      return Colors.orange.shade800;
  }
}

class StatusChip extends StatelessWidget {
  final String status;

  const StatusChip(this.status, {super.key});

  @override
  Widget build(BuildContext context) {
    final boja = bojaStatusa(status);
    return Container(
      padding: const EdgeInsets.symmetric(horizontal: 10, vertical: 4),
      decoration: BoxDecoration(
        color: boja.withValues(alpha: 0.12),
        borderRadius: BorderRadius.circular(12),
        border: Border.all(color: boja.withValues(alpha: 0.5)),
      ),
      child: Text(
        status,
        style: TextStyle(color: boja, fontWeight: FontWeight.w600),
      ),
    );
  }
}

class RezervacijeScreen extends StatefulWidget {
  const RezervacijeScreen({super.key});

  @override
  State<RezervacijeScreen> createState() => _RezervacijeScreenState();
}

class _RezervacijeScreenState extends State<RezervacijeScreen> with ListaMixin<RezervacijeScreen, Rezervacija> {
  final _tekst = TextEditingController();
  String? _status;

  Future<void> _detalji(Rezervacija r) async {
    await Navigator.of(context).push(MaterialPageRoute(builder: (_) => RezervacijaDetalji(rezervacijaId: r.id)));
    if (mounted) await osvjezi();
  }

  @override
  Future<Stranica<Rezervacija>> dohvati(int stranica) =>
      context.read<RezervacijaProvider>().get(filter: {'ime': _tekst.text, 'status': _status}, stranica: stranica);

  @override
  Widget build(BuildContext context) {
    return MasterScreen(
      title: 'Rezervacije',
      child: Column(
        children: [
          PretragaTraka(
            filteri: [
              PretragaPolje(controller: _tekst, label: 'Rezervacija ili klijent', onSubmit: ucitaj, width: 260),
              FilterDropdown<String>(
                label: 'Status',
                value: _status,
                width: 180,
                items: [for (final s in StatusRezervacije.svi) DropdownMenuItem(value: s, child: Text(s))],
                onChanged: (v) {
                  setState(() => _status = v);
                  ucitaj();
                },
              ),
            ],
            onPretrazi: ucitaj,
            onDodaj: () => otvoriFormu(const RezervacijaForma()),
            dodajTekst: 'Nova rezervacija',
          ),
          Expanded(
            child: TabelaPodataka(
              ucitavanje: ucitavanje,
              greska: greska,
              podnozje: stranicenje(),
              kolone: const [
                DataColumn(label: Text('Klijent')),
                DataColumn(label: Text('Putovanje')),
                DataColumn(label: Text('Polazak')),
                DataColumn(label: Text('Rezervisano')),
                DataColumn(label: Text('Osoba'), numeric: true),
                DataColumn(label: Text('Ukupno'), numeric: true),
                DataColumn(label: Text('Uplaćeno'), numeric: true),
                DataColumn(label: Text('Status')),
                DataColumn(label: Text('Akcije')),
              ],
              redovi: [
                for (final r in lista)
                  DataRow(
                    cells: [
                      DataCell(Text(r.korisnikImePrezime ?? '-')),
                      DataCell(Text(r.putovanjeNaziv ?? '-')),
                      DataCell(Text(formatDatum(r.datumPolaska))),
                      DataCell(Text(formatDatum(r.datumRezervacije))),
                      DataCell(Text('${r.brojOsoba}')),
                      DataCell(Text(formatKM(r.ukupnaCijena))),
                      DataCell(Text(formatKM(r.uplaceno))),
                      DataCell(StatusChip(r.status)),
                      DataCell(
                        RedAkcije(
                          onDetalji: () => _detalji(r),
                          onUredi: r.moze(AkcijeRezervacije.izmijeni)
                              ? () => otvoriFormu(RezervacijaForma(rezervacija: r))
                              : null,
                        ),
                      ),
                    ],
                  ),
              ],
            ),
          ),
        ],
      ),
    );
  }
}

class RezervacijaForma extends StatefulWidget {
  final Rezervacija? rezervacija;

  const RezervacijaForma({super.key, this.rezervacija});

  @override
  State<RezervacijaForma> createState() => _RezervacijaFormaState();
}

class _RezervacijaFormaState extends State<RezervacijaForma> with FormaMixin<RezervacijaForma> {
  late final _naziv = TextEditingController(text: widget.rezervacija?.ime);
  late final _brojOsoba = TextEditingController(text: widget.rezervacija?.brojOsoba.toString() ?? '1');
  late final _napomena = TextEditingController(text: widget.rezervacija?.napomena);
  late int? _korisnikId = widget.rezervacija?.korisnikId;
  late int? _putovanjeId = widget.rezervacija?.putovanjeId;
  late int? _vodicId = widget.rezervacija?.vodicId;

  List<Korisnik> _korisnici = [];
  List<Putovanje> _putovanja = [];

  @override
  void initState() {
    super.initState();
    _ucitaj();
  }

  Future<void> _ucitaj() async {
    try {
      final korisnici = await context.read<KorisnikProvider>().getAll();
      if (!mounted) return;
      final putovanja = await context.read<PutovanjeProvider>().getAll(
        filter: {'samoBuduca': widget.rezervacija == null ? true : null},
      );
      if (!mounted) return;
      setState(() {
        _korisnici = korisnici.where((k) => k.uloge.contains('Klijent') || k.id == _korisnikId).toList();
        _putovanja = putovanja;
      });
    } catch (_) {}
  }

  @override
  Widget build(BuildContext context) {
    final nova = widget.rezervacija == null;
    final ucitano = _korisnici.length + _putovanja.length;
    final odabrano = _putovanja.where((p) => p.id == _putovanjeId).firstOrNull;
    final brojOsoba = int.tryParse(_brojOsoba.text) ?? 0;

    return FormaEkran(
      naslov: nova ? 'Nova rezervacija' : 'Uredi rezervaciju',
      formKey: formKey,
      spasavanje: spasavanje,
      polja: [
        DropdownButtonFormField<int>(
          key: ValueKey('k-$ucitano'),
          initialValue: _korisnici.any((k) => k.id == _korisnikId) ? _korisnikId : null,
          isExpanded: true,
          decoration: poljeDekoracija('Klijent *', ikona: Icons.person_outline),
          items: [
            for (final k in _korisnici)
              DropdownMenuItem(value: k.id, child: Text('${k.imePrezime} (${k.korisnickoIme})')),
          ],
          onChanged: (v) => setState(() => _korisnikId = v),
          validator: (v) => Validators.dropdown(v, 'klijenta'),
        ),
        DropdownButtonFormField<int>(
          key: ValueKey('p-$ucitano'),
          initialValue: _putovanja.any((p) => p.id == _putovanjeId) ? _putovanjeId : null,
          isExpanded: true,
          decoration: poljeDekoracija('Putovanje *', ikona: Icons.luggage_outlined),
          items: [
            for (final p in _putovanja)
              DropdownMenuItem(value: p.id, child: Text('${p.nazivPutovanja} (${formatDatum(p.datumPolaska)})')),
          ],
          onChanged: (v) => setState(() {
            _putovanjeId = v;
            _vodicId = null;
            if (_naziv.text.trim().isEmpty) {
              final p = _putovanja.where((x) => x.id == v).firstOrNull;
              if (p != null) _naziv.text = p.nazivPutovanja;
            }
          }),
          validator: (v) => Validators.dropdown(v, 'putovanje'),
        ),
        TextFormField(
          controller: _naziv,
          decoration: poljeDekoracija('Naziv rezervacije *', ikona: Icons.confirmation_number_outlined),
          validator: Validators.duzina(min: 2, max: 100),
        ),
        TextFormField(
          controller: _brojOsoba,
          decoration: poljeDekoracija(
            'Broj osoba *',
            ikona: Icons.group_outlined,
            helper: odabrano == null ? null : 'Ukupna cijena: ${formatKM(odabrano.cijenaPutovanja * brojOsoba)}',
          ),
          validator: Validators.cijeliBroj(min: 1, max: 50),
          onChanged: (_) => setState(() {}),
        ),
        if (odabrano != null && odabrano.vodici.length == odabrano.vodiciImena.length && odabrano.vodici.isNotEmpty)
          DropdownButtonFormField<int?>(
            key: ValueKey('v-${odabrano.id}'),
            initialValue: odabrano.vodici.contains(_vodicId) ? _vodicId : null,
            isExpanded: true,
            decoration: poljeDekoracija('Turistički vodič', ikona: Icons.badge_outlined),
            items: [
              const DropdownMenuItem<int?>(value: null, child: Text('Nije odabran')),
              for (var i = 0; i < odabrano.vodici.length; i++)
                DropdownMenuItem<int?>(value: odabrano.vodici[i], child: Text(odabrano.vodiciImena[i])),
            ],
            onChanged: (v) => setState(() => _vodicId = v),
          ),
        TextFormField(
          controller: _napomena,
          maxLines: 3,
          decoration: poljeDekoracija('Napomena', ikona: Icons.notes_outlined),
          validator: Validators.duzina(min: 0, max: 500, obavezno: false),
        ),
      ],
      onSacuvaj: () async {
        await sacuvaj(
          () async {
            final provider = context.read<RezervacijaProvider>();
            final request = {
              'ime': _naziv.text.trim(),
              'korisnikId': _korisnikId,
              'putovanjeId': _putovanjeId,
              'brojOsoba': int.parse(_brojOsoba.text.trim()),
              'vodicId': _vodicId,
              'napomena': _napomena.text.trim(),
            };
            if (nova) {
              await provider.insert(request);
            } else {
              await provider.update(widget.rezervacija!.id, request);
            }
          },
          nova
              ? 'Rezervacija je uspješno kreirana. Klijent će dobiti email potvrdu.'
              : 'Rezervacija je uspješno izmijenjena.',
        );
      },
    );
  }
}

class RezervacijaDetalji extends StatefulWidget {
  final int rezervacijaId;

  const RezervacijaDetalji({super.key, required this.rezervacijaId});

  @override
  State<RezervacijaDetalji> createState() => _RezervacijaDetaljiState();
}

class _RezervacijaDetaljiState extends State<RezervacijaDetalji> {
  Rezervacija? _r;
  List<Uplata> _uplate = [];
  List<RezervacijaHistorija> _historija = [];
  String? _greska;
  bool _radi = false;

  @override
  void initState() {
    super.initState();
    _ucitaj();
  }

  Future<void> _ucitaj() async {
    final rezervacije = context.read<RezervacijaProvider>();
    final uplateProvider = context.read<UplataProvider>();
    try {
      final r = await rezervacije.getById(widget.rezervacijaId);
      final historija = await rezervacije.historija(widget.rezervacijaId);
      final uplate = await uplateProvider.getAll(filter: {'rezervacijaId': widget.rezervacijaId});
      if (!mounted) return;
      setState(() {
        _r = r;
        _historija = historija;
        _uplate = uplate;
        _greska = null;
      });
    } catch (e) {
      if (mounted) setState(() => _greska = e.toString());
    }
  }

  Future<void> _izvrsi(String akcija, String poruka, [Map<String, dynamic>? body]) async {
    setState(() => _radi = true);
    try {
      await context.read<RezervacijaProvider>().akcija(widget.rezervacijaId, akcija, body);
      if (mounted) prikaziUspjeh(context, poruka);
    } catch (e) {
      if (mounted) await prikaziGresku(context, e);
    }
    if (mounted) await _ucitaj();
    if (mounted) setState(() => _radi = false);
  }

  Future<void> _otkazi() async {
    final r = _r!;
    final razlog = await unesiRazlog(
      context,
      naslov: 'Otkazivanje rezervacije',
      poruka:
          'Klijent dobija obavijest sa razlogom.'
          '${r.uplaceno > 0 ? ' Pošto otkazuje agencija, vraća mu se cijeli uplaćeni iznos: ${formatKM(r.uplaceno)}.' : ''}',
      potvrdaTekst: 'Otkaži rezervaciju',
      obavezan: true,
    );
    if (razlog == null || !mounted) return;
    await _izvrsi('Otkazi', 'Rezervacija je otkazana.', {'razlog': razlog});
  }

  Future<void> _uzPotvrdu(String akcija, String naslov, String pitanje, String uspjeh) async {
    final ok = await potvrdi(context, naslov: naslov, poruka: pitanje, potvrdaTekst: 'Da', opasno: false);
    if (ok && mounted) await _izvrsi(akcija, uspjeh);
  }

  Widget _podatak(String naziv, String vrijednost) => Padding(
    padding: const EdgeInsets.symmetric(vertical: 4),
    child: Row(
      crossAxisAlignment: CrossAxisAlignment.start,
      children: [
        SizedBox(
          width: 180,
          child: Text(naziv, style: const TextStyle(color: Colors.grey)),
        ),
        Expanded(child: Text(vrijednost)),
      ],
    ),
  );

  Widget _kartica(String naslov, List<Widget> sadrzaj) => Card(
    child: Padding(
      padding: const EdgeInsets.all(16),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Text(naslov, style: Theme.of(context).textTheme.titleMedium),
          const SizedBox(height: 8),
          ...sadrzaj,
        ],
      ),
    ),
  );

  @override
  Widget build(BuildContext context) {
    final r = _r;
    return Scaffold(
      appBar: AppBar(title: Text(r == null ? 'Rezervacija' : 'Rezervacija: ${r.ime}')),
      body: _greska != null
          ? Center(child: Text(_greska!))
          : r == null
          ? const Center(child: CircularProgressIndicator())
          : Center(
              child: ConstrainedBox(
                constraints: const BoxConstraints(maxWidth: 900),
                child: ListView(padding: const EdgeInsets.all(24), children: _sadrzaj(r)),
              ),
            ),
    );
  }

  List<Widget> _sadrzaj(Rezervacija r) => [
    Wrap(
      spacing: 12,
      runSpacing: 12,
      crossAxisAlignment: WrapCrossAlignment.center,
      children: [
        StatusChip(r.status),
        if (r.moze(AkcijeRezervacije.potvrdi))
          FilledButton.icon(
            onPressed: _radi
                ? null
                : () => _uzPotvrdu(
                    'Potvrdi',
                    'Potvrda rezervacije',
                    'Potvrditi rezervaciju "${r.ime}"?',
                    'Rezervacija je potvrđena.',
                  ),
            icon: const Icon(Icons.check),
            label: const Text('Potvrdi'),
          ),
        if (r.moze(AkcijeRezervacije.zavrsi))
          FilledButton.icon(
            onPressed: _radi
                ? null
                : () => _uzPotvrdu(
                    'Zavrsi',
                    'Završetak putovanja',
                    'Označiti rezervaciju kao završenu? Klijent tada može ocijeniti putovanje.',
                    'Rezervacija je završena.',
                  ),
            icon: const Icon(Icons.flag_outlined),
            label: const Text('Završi'),
          ),
        if (r.statusPovrata == StatusPovrata.zaIsplatu)
          FilledButton.icon(
            onPressed: _radi
                ? null
                : () => _uzPotvrdu(
                    'PovratIsplacen',
                    'Isplata povrata',
                    'Da li je klijentu u poslovnici isplaćeno ${formatKM(r.povrat)}?',
                    'Povrat je označen kao isplaćen.',
                  ),
            icon: const Icon(Icons.currency_exchange),
            label: const Text('Povrat isplaćen'),
          ),
        if (r.moze(AkcijeRezervacije.otkazi))
          OutlinedButton.icon(
            style: OutlinedButton.styleFrom(foregroundColor: Colors.red.shade700),
            onPressed: _radi ? null : _otkazi,
            icon: const Icon(Icons.cancel_outlined),
            label: const Text('Otkaži'),
          ),
      ],
    ),
    const SizedBox(height: 16),
    _kartica('Podaci', [
      _podatak('Klijent', r.korisnikImePrezime ?? '-'),
      _podatak('Putovanje', r.putovanjeNaziv ?? '-'),
      _podatak('Polazak - povratak', '${formatDatum(r.datumPolaska)} - ${formatDatum(r.datumDolaska)}'),
      _podatak('Vodič', r.vodicImePrezime ?? 'Nije odabran'),
      _podatak('Rezervisano', formatDatumVrijeme(r.datumRezervacije)),
      _podatak('Broj osoba', '${r.brojOsoba}'),
      _podatak('Ukupno / uplaćeno', '${formatKM(r.ukupnaCijena)} / ${formatKM(r.uplaceno)}'),
      if (r.napomena?.isNotEmpty ?? false) _podatak('Napomena', r.napomena!),
      if (r.razlogOtkazivanja != null) _podatak('Razlog otkazivanja', r.razlogOtkazivanja!),
      if (r.statusPovrata != null) _podatak('Povrat', '${formatKM(r.povrat)} (${r.statusPovrata})'),
    ]),
    const SizedBox(height: 12),
    _kartica('Uplate', [
      if (_uplate.isEmpty) const Text('Nema uplata.'),
      for (final u in _uplate)
        _podatak(formatDatumVrijeme(u.datum), '${formatKM(u.iznos)} · ${u.nacinPlacanja ?? '-'}'),
    ]),
    const SizedBox(height: 12),
    _kartica('Historija statusa', [
      for (final h in _historija)
        _podatak(
          formatDatumVrijeme(h.datum),
          '${h.stariStatus == null ? 'Kreirana' : '${h.stariStatus} → ${h.noviStatus}'} · ${h.izvrsio}'
          '${h.razlog == null ? '' : '\n${h.razlog}'}',
        ),
    ]),
  ];
}
