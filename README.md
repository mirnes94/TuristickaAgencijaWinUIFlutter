# Turistička agencija – seminarski rad (Razvoj softvera II)

## Pokretanje

### 1. Backend (Docker)

Konfiguracija je u fajlu `.env`, koji je u repozitoriju zipovan kao `.env.zip` (šifra: `fit`). Prije pokretanja raspakovati `.env.zip` u korijen projekta.

```bash
docker compose up --build
```

| Servis | Adresa |
|---|---|
| API (Swagger) | http://localhost:5000/swagger |
| RabbitMQ management | http://localhost:15672 (admin / admin) |
| Mailpit – pregled poslanih emailova | http://localhost:8025 |
| SQL Server | `localhost,1401` (sa / lozinka iz `.env`), baza `210290` |

Baza i testni podaci se kreiraju automatski pri prvom pokretanju API-ja.
Ako je baza ranije kreirana starijom verzijom, obrisati je sa `docker compose down -v` pa ponovo pokrenuti. (Komanda briše sve podatke u bazi.)
Kada se promijeni `.env.zip`, ponovo ga raspakovati: bez ključa `Jwt__Kljuc` API se u produkcijskom okruženju ne pokreće.

### 2. Desktop aplikacija (Windows)

```bash
cd UI/turisticka_agencija_admin
flutter pub get
flutter run -d windows --dart-define=baseUrl=http://localhost:5000/
```

### 3. Mobilna aplikacija (Android emulator)

```bash
cd UI/turisticka_agencija_mobile
flutter pub get
flutter run --dart-define=baseUrl=http://10.0.2.2:5000/
```

Nakon registracije novog korisnika u mobilnoj aplikaciji, link za aktivaciju naloga stiže na email (vidljiv u Mailpit-u: http://localhost:8025).

## Korisnički podaci

Desktop verzija:
- Korisničko ime: `desktop`
- Lozinka: `test`

Mobilna verzija:
- Korisničko ime: `mobile`
- Lozinka: `test`

Ostali testni klijenti (lozinka `test`): `mmeho`, `ssuljo`, `mmujo`, `kmujic`, `lejlah`, `eminak`, `harisb`, `adnano`, `selmad`, `tarikm`, `aidas`.

Stripe testna kartica: `4242 4242 4242 4242`, CVC bilo koja 3 broja, datum bilo koji budući.

Cijene su u KM, a kartica se naplaćuje u USD jer Stripe testni nalog ne radi sa KM.

Opis sistema preporuke: [recommender-dokumentacija.md](docs/recommender-dokumentacija.md)
