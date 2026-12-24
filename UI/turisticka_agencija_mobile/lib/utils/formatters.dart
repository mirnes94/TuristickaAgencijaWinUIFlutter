import 'package:intl/intl.dart';

final _datum = DateFormat('dd.MM.yyyy');
final _datumVrijeme = DateFormat('dd.MM.yyyy HH:mm');
final _novac = NumberFormat('#,##0.00', 'bs');

String formatDatum(DateTime? d) => d == null ? '-' : _datum.format(d);
String formatDatumVrijeme(DateTime? d) => d == null ? '-' : _datumVrijeme.format(d);
String formatKM(num? iznos) => iznos == null ? '-' : '${_novac.format(iznos)} KM';

DateTime? parseDate(dynamic value) => value == null ? null : DateTime.tryParse(value.toString())?.toLocal();
