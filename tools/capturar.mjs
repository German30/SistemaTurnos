/**
 * Captura las superficies que no necesitan backend para revisar el diseño.
 *
 *   node tools/capturar.mjs
 *
 * Requiere playwright (se resuelve desde otro front del portfolio si aquí no está).
 */
import { chromium } from 'playwright';
import { mkdir } from 'node:fs/promises';

const FRONT = process.env.FRONT ?? 'http://localhost:4200';
const SALIDA = 'capturas/review';
await mkdir(SALIDA, { recursive: true });

const RUTAS = [
  { nombre: 'acceso', url: '/acceso' },
  { nombre: 'track', url: '/t/DEMO-042' },
  { nombre: 'sala', url: '/sala/1' },
  { nombre: 'consola', url: '/consola/tablero' }, // redirige a /acceso sin sesión
];

const VISTAS = [
  { sufijo: 'desktop', width: 1560, height: 980 },
  { sufijo: 'mobile', width: 390, height: 844 },
];

const navegador = await chromium.launch();

for (const tema of ['light', 'dark']) {
  for (const vista of VISTAS) {
    const contexto = await navegador.newContext({
      viewport: { width: vista.width, height: vista.height },
      deviceScaleFactor: 2,
      locale: 'es-AR',
      colorScheme: tema,
      reducedMotion: 'reduce',
    });
    const pagina = await contexto.newPage();
    const fallos = [];
    pagina.on('console', (m) => m.type() === 'error' && fallos.push(m.text()));
    pagina.on('pageerror', (e) => fallos.push(String(e)));

    for (const ruta of RUTAS) {
      if (vista.sufijo === 'mobile' && ruta.nombre === 'sala') continue;
      await pagina.goto(`${FRONT}${ruta.url}`, { waitUntil: 'networkidle' }).catch(() => {});
      await pagina.waitForTimeout(500);
      const nombre = `${ruta.nombre}-${vista.sufijo}-${tema}`;
      await pagina.screenshot({ path: `${SALIDA}/${nombre}.png`, fullPage: true });
      console.log(`${nombre}${fallos.length ? ` — ${fallos.length} error(es): ${fallos[0]}` : ''}`);
    }
    await contexto.close();
  }
}

await navegador.close();
