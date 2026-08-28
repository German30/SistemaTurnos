# SistemaTurnos — Front

Consola web (**Angular 20**, standalone) para [`SistemaTurnos-Back`](../SistemaTurnos-Back):
check-in de recepción, motor de colas inter-áreas con derivaciones, doble cola
de farmacia, pantallas de sala de espera en tiempo real y reportes operativos.

La interfaz está construida como **señalética clínica**: cada turno se lee como
un cartel direccional — banda de color del área, código y flecha hacia su
destino. Tipografías Overpass / Overpass Mono (linaje Highway Gothic / Transport).

## Stack

| Capa | Tecnología |
|---|---|
| Framework | Angular 20 (componentes standalone, sin NgModules) |
| Estado | Signals + servicios `providedIn: 'root'` |
| Tiempo real | `@microsoft/signalr` contra el hub `/hubs/tickets` (RF-04) |
| Anuncio de voz | `SpeechSynthesis` del navegador, con la voz/volumen del evento |
| Estilos | SCSS con tokens CSS; claro comprometido + oscuro (cartel retroiluminado) |
| Build | `@angular/build:application`, lazy loading por ruta |
| Contenedor | build multi-stage → nginx-unprivileged, proxy de `/api` y `/hubs` |

## Requisitos

- Node 20+ (probado con 22) y npm
- El backend `SistemaTurnos-Back` corriendo en `http://localhost:5080`
  (`dotnet run --project src/SistemaTurnos.Api` o su `docker compose`)

## Desarrollo

```bash
npm install
npm start            # ng serve -> http://localhost:4200
```

`ng serve` usa [`proxy.conf.json`](proxy.conf.json): reenvía `/api` y `/hubs`
(WebSocket) al backend en `localhost:5080`, así el navegador nunca hace una
petición cross-origin.

### Primer acceso (bootstrap)

Mientras la tabla `staff_users` del backend esté vacía, la pantalla de acceso
ofrece **«Crear el administrador inicial»**: da de alta el primer usuario (rol
`Admin`, sin token) y entra. Después, los usuarios se crean desde el backend.

## Rutas

| Ruta | Qué es | Acceso |
|---|---|---|
| `/acceso` | Inicio de sesión / bootstrap | público |
| `/consola/tablero` | Tablero de sede en tiempo real | cualquier staff |
| `/consola/cola` | Panel de cola: llamar siguiente, iniciar, finalizar, derivar (CU-02/03) | Recepción + clínico |
| `/consola/recepcion` | Check-in (documento / búsqueda / QR de cita) (CU-01) | Recepción / Admin |
| `/consola/farmacia` | Doble cola: preparación y entrega (RF-06) | Farmacia |
| `/consola/turnos` | Historial de turnos con recorrido completo | cualquier staff |
| `/consola/catalogo/{pacientes,citas,sedes,areas,puestos}` | ABM del catálogo | lectura staff · escritura Admin |
| `/consola/reportes` | TME, TMA y ausentismo (RF-07) | Admin |
| `/sala/:departmentId` | Pantalla pública de sala de espera + voz (RF-04) | anónimo |
| `/sede/:clinicId` | Tablero público de sede | anónimo |
| `/t/:code` | Seguimiento del turno desde el celular | anónimo |

El **contexto de trabajo** (sede + área) se elige en la barra superior y decide
qué cola, farmacia y pantallas se muestran; se persiste entre sesiones.

## Estructura

```
src/app/
├── core/
│   ├── models/          Contratos de la API (enums como texto, camelCase)
│   ├── services/         auth, access, context, api, realtime, announcer, theme, toast
│   ├── interceptors/     bearer + traducción de errores (ProblemDetails)
│   └── guards/           authGuard, guestGuard, capGuard(capacidad)
├── shared/
│   ├── ui/               icon (pictogramas trazo 2), toast-host, confirm-dialog
│   └── util/             format (fechas, espera, iniciales), labels (área → tinta, enums → texto)
└── modules/
    ├── auth/login/
    ├── console/          shell + tablero, cola, recepcion, farmacia, turnos, catalogo/*, reportes
    ├── display/          waiting-room, clinic-board
    └── track/
```

## Producción / Docker

```bash
npm run build                          # dist/sistema-turnos-front/browser
docker compose up -d --build           # -> http://localhost:4300
```

`docker-compose.yml` levanta solo el frontend y reenvía `/api` y `/hubs` a
`API_UPSTREAM` (por defecto `http://host.docker.internal:5080`). Ajustá el
puerto con `WEB_PORT` o copiá [`.env.example`](.env.example) a `.env`.

## Diseño

El sistema visual está documentado en [`DESIGN.md`](DESIGN.md); la verdad de
producto, en [`PRODUCT.md`](PRODUCT.md).
