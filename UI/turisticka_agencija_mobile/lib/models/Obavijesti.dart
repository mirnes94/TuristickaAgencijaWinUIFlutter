import 'package:json_annotation/json_annotation.dart';

part 'Obavijesti.g.dart';

@JsonSerializable()
class Obavijesti {
    String datum;
    int id;
    int korisnikId;
    String naziv;
    String sadrzaj;

    Obavijesti({required this.datum,required this.id,required this.korisnikId,required this.naziv,required this.sadrzaj});

    factory Obavijesti.fromJson(Map<String, dynamic> json) => _$ObavijestiFromJson(json);

    Map<String, dynamic> toJson() => _$ObavijestiToJson(this);
}