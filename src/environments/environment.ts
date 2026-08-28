export const environment = {
  production: false,
  /**
   * Mismo origen también en desarrollo: `ng serve` reenvía /api y /hubs al host
   * .NET (ver proxy.conf.json), así que el navegador nunca hace una petición
   * cross-origin y la API no necesita CORS.
   */
  apiUrl: '/api',
  hubUrl: '/hubs/tickets',
};
