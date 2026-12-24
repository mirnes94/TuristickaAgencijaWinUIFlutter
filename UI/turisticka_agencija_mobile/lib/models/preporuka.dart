import 'putovanje.dart';

class Preporuka {
  final Putovanje putovanje;
  final String objasnjenje;

  Preporuka.fromJson(Map<String, dynamic> json)
    : putovanje = Putovanje.fromJson(json['putovanje'] as Map<String, dynamic>),
      objasnjenje = json['objasnjenje'] ?? '';
}
