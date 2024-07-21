
part of 'Gradovi.dart';


Gradovi _$GradoviFromJson(Map<String, dynamic> json) => Gradovi(
      drzavaId: json['drzavaId'] as int,
      id: json['id'] as int,
      nazivGrada: json['nazivGrada'] as String,
    );

Map<String, dynamic> _$GradoviToJson(Gradovi instance) => <String, dynamic>{
      'drzavaId': instance.drzavaId,
      'id': instance.id,
      'nazivGrada': instance.nazivGrada,
    };
