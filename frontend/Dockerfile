# ---------- 1. AŞAMA: DERLEME (build) ----------
# Node.js ile React kodunu derleyip düz HTML/CSS/JS dosyalarına çeviriyoruz
FROM node:22-alpine AS build
WORKDIR /app

# Önce sadece paket listesini kopyala ve paketleri indir (cache için, API'deki csproj mantığı)
COPY package.json ./
RUN npm install

# Sonra kodu kopyala ve derle -> çıktı /app/dist klasörüne düşer
COPY . .
RUN npm run build

# ---------- 2. AŞAMA: SUNUCU (runtime) ----------
# Derlenmiş dosyaları küçük bir web sunucusu olan nginx ile yayınlıyoruz (Node.js yok)
FROM nginx:alpine
COPY nginx.conf /etc/nginx/conf.d/default.conf
COPY --from=build /app/dist /usr/share/nginx/html
EXPOSE 80
