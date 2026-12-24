import 'package:flutter/widgets.dart';
import 'package:flutter_stripe/flutter_stripe.dart';

import '../providers/api_client.dart';
import '../providers/auth_provider.dart';
import 'api_exception.dart';
import 'dialogs.dart';
import 'formatters.dart';

class OnlinePlacanje {
  static final ekranOtvoren = ValueNotifier(false);

  static Future<bool> platiRezervaciju(
    BuildContext context, {
    required int rezervacijaId,
    required double iznos,
  }) async {
    final iznosZaokruzen = double.parse(iznos.toStringAsFixed(2));

    final intent =
        await ApiClient.post('api/Uplate/PaymentIntent', {'rezervacijaId': rezervacijaId, 'iznos': iznosZaokruzen})
            as Map<String, dynamic>;

    final publishableKey = (intent['publishableKey'] as String?) ?? '';
    if (publishableKey.isEmpty) {
      throw ApiException('Online plaćanje nije konfigurisano na serveru.');
    }

    if (!context.mounted) return false;
    final valuta = intent['valuta'] as String;
    final uValuti = (intent['iznosUValuti'] as num).toStringAsFixed(2);
    final kurs = (intent['kurs'] as num).toStringAsFixed(4);
    final ok = await potvrdi(
      context,
      naslov: 'Online plaćanje',
      poruka:
          'Iznos: ${formatKM(iznosZaokruzen)}\n'
          'Sa kartice se naplaćuje: $uValuti $valuta\n\n'
          'Kurs: 1 $valuta = $kurs KM',
      potvrdaTekst: 'Plati',
      opasno: false,
    );
    if (!ok) return false;

    Stripe.publishableKey = publishableKey;
    await Stripe.instance.applySettings();
    await Stripe.instance.initPaymentSheet(
      paymentSheetParameters: SetupPaymentSheetParameters(
        paymentIntentClientSecret: intent['clientSecret'] as String,
        merchantDisplayName: 'Turistička agencija',
      ),
    );

    FocusManager.instance.primaryFocus?.unfocus();
    ekranOtvoren.value = true;
    try {
      await Stripe.instance.presentPaymentSheet();
    } on StripeException catch (e) {
      if (e.error.code == FailureCode.Canceled) return false;
      throw ApiException(e.error.localizedMessage ?? 'Plaćanje nije uspjelo.');
    } finally {
      ekranOtvoren.value = false;
    }

    await _evidentiraj({
      'rezervacijaId': rezervacijaId,
      'iznos': iznosZaokruzen,
      'korisnikId': AuthProvider.korisnikId,
      'stripePaymentIntentId': intent['paymentIntentId'],
    });
    return true;
  }

  static Future<void> _evidentiraj(Map<String, dynamic> uplata) async {
    for (var pokusaj = 1; ; pokusaj++) {
      try {
        await ApiClient.post('api/Uplate', uplata);
        return;
      } on ApiException catch (e) {
        if (pokusaj > 1 && e.message.contains('već evidentirano')) return;
        final serverNedostupan = e.statusCode == null || e.statusCode! >= 500;
        if (!serverNedostupan) rethrow;
        if (pokusaj == 4) {
          throw ApiException(
            'Kartica je naplaćena, ali uplata još nije evidentirana jer server nije dostupan.\n'
            'Ne plaćajte ponovo. Agenciji javite oznaku plaćanja: ${uplata['stripePaymentIntentId']}',
          );
        }
        await Future<void>.delayed(Duration(seconds: 2 * pokusaj));
      }
    }
  }
}
