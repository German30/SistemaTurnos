#!/bin/sh
# Normaliza API_UPSTREAM antes de que se genere la configuración de nginx.
#
# Se ejecuta desde /docker-entrypoint.d/ y el nombre importa: los scripts corren
# en orden alfabético y el que aplica envsubst sobre las plantillas es
# 20-envsubst-on-templates.sh. Este tiene que ir ANTES.
#
# En la plantilla, `proxy_pass ${API_UPSTREAM};` va sin ruta a propósito, para que
# nginx conserve el URI original (/api/... y /hubs/... llegan tal cual). Si el
# valor trae una barra final, nginx la interpreta como ruta y sustituye el
# prefijo de la petición por ella: todo respondería 404.

set -eu

if [ -z "${API_UPSTREAM:-}" ]; then
    echo "15-normaliza-api-upstream.sh: API_UPSTREAM está vacía." >&2
    echo "  Define a dónde reenviar /api y /hubs, por ejemplo http://api:8080" >&2
    exit 1
fi

normalizada=$(printf '%s' "$API_UPSTREAM" | sed 's:/*$::')

case "$normalizada" in
    http://*|https://*) ;;
    *)
        echo "15-normaliza-api-upstream.sh: API_UPSTREAM debe empezar por http:// o https://" >&2
        echo "  Valor recibido: $API_UPSTREAM" >&2
        exit 1
        ;;
esac

sin_esquema=${normalizada#*://}
case "$sin_esquema" in
    */*)
        echo "15-normaliza-api-upstream.sh: API_UPSTREAM no debe incluir una ruta." >&2
        echo "  Usá solo esquema, host y puerto. Valor recibido: $API_UPSTREAM" >&2
        exit 1
        ;;
esac

export API_UPSTREAM="$normalizada"
echo "15-normaliza-api-upstream.sh: /api y /hubs se reenviarán a $API_UPSTREAM"
