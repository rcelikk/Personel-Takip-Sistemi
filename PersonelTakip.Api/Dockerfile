# ---------- 1. AŞAMA: DERLEME (build) ----------
# İçinde .NET SDK (derleyici) olan büyük image
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Önce sadece proje dosyasını kopyalayıp paketleri indiriyoruz.
# Kod değişse bile paketler değişmediyse Docker bu adımı önbellekten (cache) kullanır -> hızlı build.
COPY PersonelTakip.Api.csproj .
RUN dotnet restore

# Sonra kodun geri kalanını kopyalayıp yayın (publish) çıktısını üretiyoruz
COPY . .
RUN dotnet publish -c Release -o /app/publish --no-restore

# ---------- 2. AŞAMA: ÇALIŞTIRMA (runtime) ----------
# Sadece çalıştırmaya yetecek küçük image (derleyici yok)
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .

# API container içinde 8080 portunu dinler
EXPOSE 8080
ENTRYPOINT ["dotnet", "PersonelTakip.Api.dll"]
