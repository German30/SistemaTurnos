# =============================================================================
# SistemaTurnos — Señalética clínica (frontend)
#
# Build en dos etapas: se compila con Node y solo el resultado estático pasa a la
# imagen final, que lleva únicamente nginx. La imagen resultante no contiene ni
# Node, ni node_modules, ni el código fuente.
#
# nginx hace TRES cosas:
#   1. Sirve la SPA (con el fallback a index.html que necesita el enrutador).
#   2. Reenvía /api al backend.
#   3. Reenvía /hubs al backend con upgrade a WebSocket (SignalR, RF-04).
#
# Los puntos 2 y 3 son los que importan: así el navegador solo habla con UN
# origen. src/environments/environment.prod.ts ya apunta a "/api" y "/hubs/tickets".
# =============================================================================

FROM node:22-alpine AS build
WORKDIR /app

COPY package.json package-lock.json ./
RUN npm ci

COPY . .
RUN npm run build


# -----------------------------------------------------------------------------

FROM nginxinc/nginx-unprivileged:1.27-alpine AS final

COPY docker/nginx.conf.template /etc/nginx/templates/default.conf.template
COPY docker/seguridad.inc /etc/nginx/conf.d/seguridad.inc

# Solo se sustituyen las variables que empiezan por API_.
ENV NGINX_ENVSUBST_FILTER=^API_
ENV API_UPSTREAM=http://api:8080

COPY docker/15-normaliza-api-upstream.sh /docker-entrypoint.d/15-normaliza-api-upstream.sh

COPY --from=build /app/dist/sistema-turnos-front/browser /usr/share/nginx/html

USER root
COPY docker/healthcheck.sh /usr/local/bin/healthcheck
RUN chmod +x /usr/local/bin/healthcheck /docker-entrypoint.d/15-normaliza-api-upstream.sh
USER nginx

EXPOSE 8080
