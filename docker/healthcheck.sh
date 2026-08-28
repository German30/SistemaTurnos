#!/bin/sh
# Sondeo de salud del contenedor del frontend.
#
# Comprueba /healthz, que sirve el propio nginx. A propósito NO comprueba la API:
# el frontend está sano si sirve la SPA, aunque el backend esté caído.
#
# sh y no bash: la imagen de nginx es Alpine. wget viene dentro de busybox.

set -eu

PUERTO="${NGINX_PORT:-8080}"

wget --quiet --tries=1 --timeout=3 --spider "http://127.0.0.1:${PUERTO}/healthz"
