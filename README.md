# Personel Takip Sistemi (MVP)

Personel yönetimi, günlük giriş-çıkış kaydı, izin talebi/onayı ve bunlara göre maaş hesaplaması yapan web uygulaması. JWT ile giriş ve rol bazlı yetkilendirme (Yönetici / Personel) vardır.

## Roller

| Rol | Yapabildikleri |
|---|---|
| **Yönetici** | Personel ekler/siler, herkesin giriş-çıkışını izler, geçmiş güne düzeltme kaydı girer, izin ekler, izin taleplerini onaylar/reddeder, maaş raporunu görür. Kimse adına "işe başladım/bitirdim" yapamaz. |
| **Personel** | Sadece kendi "işe başladım / işi bitirdim" kaydını yapar, kendi kayıtlarını ve maaşını görür, izin talep eder. |

## Demo hesaplar (sadece geliştirme ortamı)

| Rol | E-posta | Şifre |
|---|---|---|
| Yönetici | admin@firma.com | Admin123! |
| Personel | ayse@firma.com, mehmet@firma.com, zeynep@firma.com | Personel123! |

## Mimari

```
[Tarayıcı] → web (React + nginx, :3000) → api (.NET 10 Web API, :5080) → db (PostgreSQL 17, :5433)
```

- **web**: React arayüzü. nginx, `/api` ile başlayan istekleri `api` container'ına iletir (reverse proxy).
- **api**: Katmanlı yapı → Controllers → Services (iş kuralları, loglama) → Data (EF Core) → PostgreSQL.
- **db**: Veriler `pgdata` volume'unda kalıcı olarak tutulur.

## Çalıştırma

```bash
docker compose up -d --build
```

| Adres | Ne |
|---|---|
| http://localhost:3000 | Uygulama arayüzü |
| http://localhost:5080/swagger | API test ekranı (Swagger) |

## Loglar

```bash
docker compose logs -f api
```
veya Docker Desktop → Containers → personel-api → Logs.

## Durdurma

```bash
docker compose down      # container'ları durdurur, veri kalır
docker compose down -v   # veritabanı verisini de siler
```
