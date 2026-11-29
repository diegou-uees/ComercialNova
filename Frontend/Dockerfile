# ---------- Etapa 1: compilar Angular ----------
FROM node:22-alpine AS compilacion
WORKDIR /app

COPY package.json package-lock.json ./
RUN npm ci --no-audit --no-fund

COPY . .
# En la imagen, apiUrl debe ser vacio (misma origen): nginx reenvia /api al contenedor de la API.
# Se reemplaza environment.ts solo dentro de la imagen; el codigo fuente no cambia.
RUN cp src/environments/environment.docker.ts src/environments/environment.ts \
 && npx ng build --configuration production

# ---------- Etapa 2: servir con nginx ----------
FROM nginx:1.27-alpine
COPY nginx.conf /etc/nginx/conf.d/default.conf
COPY --from=compilacion /app/dist/comercial-nova-web/browser /usr/share/nginx/html
EXPOSE 80
