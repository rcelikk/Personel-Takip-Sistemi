# Personel Takip Sistemi (MVP)

Personel listesi, ekleme ve silme işlemleri yapılan; ileride giriş-çıkış saatleri, izinler ve maaş hesaplaması eklenecek bir web uygulaması.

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
