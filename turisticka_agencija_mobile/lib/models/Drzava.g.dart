
part of 'Drzava.dart';


Drzava _$DrzavaFromJson(Map<String, dynamic> json) => Drzava(
      id: json['id'] as int,
      naziv: json['naziv'] as String,
    );

Map<String, dynamic> _$DrzavaToJson(Drzava instance) => <String, dynamic>{
      'id': instance.id,
      'naziv': instance.naziv,
    };
