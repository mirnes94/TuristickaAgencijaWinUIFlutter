import 'dart:typed_data';

import 'package:flutter/material.dart';

import '../providers/api_client.dart';

class ApiSlika extends StatelessWidget {
  final String? putanja;
  final double? width;
  final double? height;
  final IconData? ikona;
  final double zaobljenje;

  const ApiSlika(this.putanja, {super.key, this.width, this.height, this.ikona, this.zaobljenje = 0});

  const ApiSlika.mala(this.putanja, {super.key, double size = 48, this.ikona})
    : width = size,
      height = size,
      zaobljenje = 6;

  Widget _zamjena({bool ucitavanje = false}) {
    if (ikona == null && !ucitavanje) {
      return Image.asset('assets/bez_slike.jpg', width: width, height: height, fit: BoxFit.cover);
    }
    return Container(
      width: width,
      height: height,
      color: Colors.blueGrey.shade50,
      alignment: Alignment.center,
      child: ucitavanje ? null : Icon(ikona, color: Colors.blueGrey),
    );
  }

  @override
  Widget build(BuildContext context) {
    final p = putanja;
    return ClipRRect(
      borderRadius: BorderRadius.circular(zaobljenje),
      child: p == null
          ? _zamjena()
          : FutureBuilder<Uint8List?>(
              future: ApiClient.slika(p),
              builder: (_, s) {
                final bytes = s.data;
                if (bytes == null) return _zamjena(ucitavanje: s.connectionState != ConnectionState.done);
                return Image.memory(
                  bytes,
                  width: width,
                  height: height,
                  fit: BoxFit.cover,
                  gaplessPlayback: true,
                  errorBuilder: (_, _, _) => _zamjena(),
                );
              },
            ),
    );
  }
}
