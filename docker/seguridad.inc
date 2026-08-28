# Cabeceras de seguridad. Se incluye desde cada `location` que sirve HTML: nginx
# no acumula add_header entre niveles, así que declararlas solo en `server` las
# perdería en cuanto un location tuviera un add_header propio.

# Las pantallas de sala pueden embeberse en el tablero interno de la clínica.
add_header X-Frame-Options "SAMEORIGIN" always;
add_header X-Content-Type-Options "nosniff" always;
add_header Referrer-Policy "strict-origin-when-cross-origin" always;

# Política de contenido ajustada a lo que la aplicación carga de verdad:
#
#   script-src 'self' 'unsafe-inline'  Angular AOT; el único script en línea es el
#                                      que fija el tema antes del primer pintado.
#   style-src  'unsafe-inline'         Angular inyecta los estilos de componente
#                                      como <style> en tiempo de ejecución.
#   fonts.googleapis / gstatic         Overpass y Overpass Mono.
#   connect-src 'self'                 /api y el hub /hubs (WebSocket mismo origen).
#   frame-ancestors 'self'             El tablero de la clínica puede embeber /sala.
add_header Content-Security-Policy "default-src 'self'; script-src 'self' 'unsafe-inline'; style-src 'self' 'unsafe-inline' https://fonts.googleapis.com; font-src 'self' https://fonts.gstatic.com; img-src 'self' data:; connect-src 'self'; frame-ancestors 'self'; base-uri 'self'; form-action 'self'" always;
