import 'package:flutter/material.dart';
import 'package:flutter_localizations/flutter_localizations.dart';
import 'package:intl/date_symbol_data_local.dart';
import 'package:intl/intl.dart';
import 'package:provider/provider.dart';

import 'providers/api_client.dart';
import 'providers/auth_provider.dart';
import 'providers/providers.dart';
import 'screens/login_screen.dart';
import 'utils/online_placanje.dart';

final navigatorKey = GlobalKey<NavigatorState>();

Future<void> main() async {
  WidgetsFlutterBinding.ensureInitialized();
  Intl.defaultLocale = 'bs';
  await initializeDateFormatting('bs');

  final auth = AuthProvider();
  ApiClient.onSesijaIstekla = () {
    auth.ocisti();
    navigatorKey.currentState?.pushAndRemoveUntil(
      MaterialPageRoute(builder: (_) => const LoginScreen(poruka: 'Prijava je istekla. Prijavite se ponovo.')),
      (_) => false,
    );
  };

  runApp(
    MultiProvider(
      providers: [
        ChangeNotifierProvider.value(value: auth),
        ChangeNotifierProvider(create: (_) => GradProvider()),
        ChangeNotifierProvider(create: (_) => KorisnikProvider()),
        ChangeNotifierProvider(create: (_) => PutovanjeProvider()),
        ChangeNotifierProvider(create: (_) => RezervacijaProvider()),
        ChangeNotifierProvider(create: (_) => UplataProvider()),
        ChangeNotifierProvider(create: (_) => KomentarProvider()),
        ChangeNotifierProvider(create: (_) => OcjenaProvider()),
        ChangeNotifierProvider(create: (_) => ListaZeljaProvider()),
        ChangeNotifierProvider(create: (_) => ObavijestProvider()),
      ],
      child: const TuristickaAgencijaApp(),
    ),
  );
}

class TuristickaAgencijaApp extends StatelessWidget {
  const TuristickaAgencijaApp({super.key});

  @override
  Widget build(BuildContext context) {
    return MaterialApp(
      navigatorKey: navigatorKey,
      title: 'Turistička agencija',
      debugShowCheckedModeBanner: false,
      theme: ThemeData(colorScheme: ColorScheme.fromSeed(seedColor: const Color(0xFF1565C0)), useMaterial3: true),
      locale: const Locale('bs'),
      supportedLocales: const [Locale('bs'), Locale('en')],
      localizationsDelegates: const [
        GlobalMaterialLocalizations.delegate,
        GlobalWidgetsLocalizations.delegate,
        GlobalCupertinoLocalizations.delegate,
      ],
      builder: (_, child) => ValueListenableBuilder(
        valueListenable: OnlinePlacanje.ekranOtvoren,
        builder: (_, otvoren, _) => TickerMode(enabled: !otvoren, child: child!),
      ),
      home: const LoginScreen(),
    );
  }
}
