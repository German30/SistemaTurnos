# SistemaTurnos - Back

API Web (**ASP.NET Core 9**) para la gestión de turnos inter-áreas en clínicas:
check-in en kiosco/recepción, motor de colas ponderado, panel profesional,
derivaciones directas entre áreas, doble cola de farmacia, pantallas de sala de
espera en tiempo real y analítica operativa.

Implementa los casos de uso **CU-01/02/03** y los requerimientos **RF-01 … RF-07**
del documento de especificación.

## Stack

| Capa | Tecnología |
|---|---|
| Runtime | .NET 9 / ASP.NET Core (controllers) |
| Persistencia | EF Core 9 + **Pomelo MySQL** (`Pomelo.EntityFrameworkCore.MySql`) |
| Tiempo real | **SignalR** hub `/hubs/tickets` (grupos por sede y por área) |
| Auth | JWT Bearer + RBAC por rol (`Admin`, `Reception`, `Doctor`, `Laboratory`, `Pharmacy`) |
| Hashing | BCrypt |
| Docs | Swagger / OpenAPI (`/swagger`) |

> El documento pedía PostgreSQL + Redis. Se mantiene **MySQL** (ya configurado en
> tu entorno). El modelo es EF Core puro: cambiar de proveedor es 1 paquete + la
> línea `options.UseMySql(...)` en `Program.cs`. SignalR corre in-process; para
> escalar a varias instancias se agrega el backplane de Redis.

## Requisitos

- [.NET SDK 9.0](https://dotnet.microsoft.com/download)
- **MySQL 8.x** en `localhost:3306` (usuario `root` / `root123` por defecto)
- EF Core CLI (solo para generar migraciones):
  ```bash
  dotnet tool install --global dotnet-ef
  ```

## Ejecutar

```bash
dotnet restore
dotnet build
dotnet run --project src/SistemaTurnos.Api
```

Al arrancar, `DbSeeder`:
1. aplica las migraciones (`InitialCreate` crea la base y las tablas),
2. si `Seed:DemoData` es `true`, carga una clínica con áreas (REC/MED/LAB/FAR),
   puestos de atención y 2 pacientes de ejemplo — **sin usuarios**.

Las credenciales de acceso viven **solo en la base** (tabla `staff_users`); no hay
usuario ni contraseña por defecto en el código ni en la configuración.

### Crear el administrador inicial (bootstrap)

Mientras `staff_users` esté vacía, `POST /api/auth/register` se acepta **sin token** y
crea el primer usuario como `Admin`. Después queda restringido a administradores.

```bash
curl -X POST http://localhost:5080/api/auth/register \
  -H 'Content-Type: application/json' \
  -d '{"fullName":"Tu Nombre","email":"admin@tuclinica.com","password":"ElegiUnaBuena123$"}'
```

(Alternativa: insertar la fila directamente en `staff_users` con un hash BCrypt.)

### Cerrar sesión (revocación de tokens)

El JWT es stateless pero el logout **es efectivo de inmediato**:

- `POST /api/auth/logout` — revoca el token actual (guarda su `jti` en `revoked_tokens` hasta que expira).
- `POST /api/auth/logout-all` — invalida **todos** los tokens del usuario (marca `staff_users.TokensValidFrom`).
- `POST /api/auth/change-password` y las acciones de `/api/staff` (baja, cambio de rol, reset de contraseña) también cierran todas las sesiones del usuario afectado.

En cada request autenticado se verifica que el token no esté revocado, que el usuario siga activo
y que se haya emitido después del último corte. La comprobación del usuario se cachea 30 s en memoria.

- API: <http://localhost:5080>
- Swagger: <http://localhost:5080/swagger>
- Health: <http://localhost:5080/api/health>
- Requests de ejemplo: [`src/SistemaTurnos.Api/SistemaTurnos.Api.http`](src/SistemaTurnos.Api/SistemaTurnos.Api.http)

## Con Docker

Requiere Docker Desktop. Levanta la API + MySQL con un comando:

```bash
cp .env.example .env      # opcional: ajustá credenciales / puertos / JWT
docker compose up --build
```

- API: <http://localhost:5080> · Swagger: <http://localhost:5080/swagger>
- MySQL expuesto en el host en **`localhost:3307`** (para no chocar con un MySQL local en 3306)
- La API espera a que el contenedor de MySQL esté *healthy*, aplica migraciones y carga el catálogo demo (sin usuarios).
- Creá el admin inicial con el bootstrap descripto arriba (`POST /api/auth/register` sin token).
- `docker compose down` detiene todo; `docker compose down -v` además borra la base (volumen `mysql-data`).

| Archivo | Rol |
|---|---|
| [`Dockerfile`](Dockerfile) | Build multi-stage (SDK → publish → runtime ASP.NET), usuario no-root, `HEALTHCHECK` a `/api/health` |
| [`docker-compose.yml`](docker-compose.yml) | Servicios `api` + `db`, red, volumen, healthchecks, `depends_on: service_healthy` |
| [`.dockerignore`](.dockerignore) | Excluye `bin/`, `obj/`, `.git/`, etc. del contexto de build |
| [`.env.example`](.env.example) | Variables que lee `docker compose` (credenciales de MySQL, puertos, `JWT_SIGNING_KEY`) |

La configuración se pasa por variables de entorno (formato `Seccion__Clave`), p. ej.
`ConnectionStrings__DefaultConnection`, `Jwt__SigningKey`, `Seed__DemoData`. En el
contenedor `HttpsRedirection=false` (la terminación TLS la hace el proxy/ingress).

## Configuración (`appsettings.json`)

| Sección | Para qué |
|---|---|
| `ConnectionStrings:DefaultConnection` | Cadena MySQL |
| `Jwt` | Emisor, audiencia, **clave de firma** (cambiar en prod, ≥ 32 bytes) y expiración |
| `Queue` | Pesos del motor de colas: `PriorityWeight`, `WaitMinuteWeight`, `ScheduledBonus`, `DerivationPriorityBump` |
| `Display` | Voz, volumen y locale para el anuncio TTS de las pantallas + cantidad de "últimos llamados" |
| `Seed:DemoData` | Carga el catálogo de ejemplo (sedes/áreas/puestos/pacientes). No crea usuarios |
| `Cors:Origins` | Orígenes permitidos (vacío = cualquiera, para desarrollo) |

En desarrollo, mové los secretos a user-secrets:
```bash
cd src/SistemaTurnos.Api
dotnet user-secrets init
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "server=localhost;port=3306;database=sistematurnos;user=root;password=root123"
dotnet user-secrets set "Jwt:SigningKey" "una-clave-larga-y-aleatoria-de-al-menos-32-bytes"
```

## Mapa de endpoints

| Área | Endpoints | Rol |
|---|---|---|
| Auth | `POST /api/auth/login`, `POST /api/auth/register`, `GET /api/auth/me` | público / Admin (bootstrap) / auth |
| Sesión | `POST /api/auth/logout`, `/logout-all`, `/change-password` | auth |
| Personal | `GET /api/staff` · `GET /api/staff/{id}` · `POST /{id}/deactivate` · `/activate` · `PUT /{id}/role` · `POST /{id}/reset-password` | Admin |
| Catálogo | `/api/clinics`, `/api/departments`, `/api/service-points` (CRUD) | Admin (lectura: cualquier staff) |
| Puestos | `POST /api/service-points/{id}/open` · `/pause` · `/close` (RF-05) | staff clínico / recepción |
| Pacientes | `/api/patients` (búsqueda, alta, edición) | recepción / médico |
| Citas | `/api/appointments`, `GET /api/appointments/by-code/{code}` (QR) | recepción |
| Check-in | `POST /api/check-in` (CU-01, RF-01/02) | recepción |
| Turnos | `GET /api/tickets`, `GET /api/tickets/{id}`, `POST /api/tickets/{id}/cancel` | staff |
| Seguimiento | `GET /api/tickets/track/{code}` | **anónimo**, sin datos personales |
| Cola / Panel | `GET /api/queue/departments/{id}` · `/next` · `POST /call-next` (CU-02) | staff clínico / recepción |
| Etapa | `POST /api/queue/journeys/{id}/recall` · `/start` · `/complete` · `/absent` | staff clínico / recepción |
| Derivación | `POST /api/queue/tickets/{id}/derive` (CU-03) | staff clínico / recepción |
| Farmacia | `POST /api/pharmacy/journeys/{id}/preparing` · `/ready` · `/deliver` (RF-06) | farmacia |
| Farmacia colas | `GET /api/pharmacy/departments/{id}/internal` (interna) · `/public` (**anónima**) | farmacia / anónimo |
| Pantallas | `GET /api/displays/departments/{id}/waiting-room`, `GET /api/displays/clinics/{id}/summary` (RF-04) | **anónimo** |
| Reportes | `GET /api/reports/waiting-times` · `service-times` · `no-show` (RF-07) | Admin |

### Tiempo real (RF-04)

Hub SignalR en `/hubs/tickets`. El cliente invoca `SubscribeDepartment(id)` /
`SubscribeClinic(id)` y recibe:
- `ticketEvent` → `{ type, displayCode, maskedPatient, servicePointName, ttsText, voice, volume, ... }`
  (`type`: `TicketCalled`, `TicketRecalled`, `TicketStarted`, `TicketCompleted`,
  `TicketDerived`, `TicketAbsent`, `PharmacyPreparing`, `PharmacyReady`, `PharmacyDelivered`)
- `queueChanged` → señal para refrescar la cola.

Para pantallas autenticadas, el token puede ir por query string: `/hubs/tickets?access_token=...`.

## Modelo de datos

`clinics` → `departments` → `service_points`, `patients`, `staff_users`,
`appointments`, `tickets` → `ticket_journey` (una fila por etapa del recorrido;
cada derivación agrega una), `department_daily_counters` (numeración correlativa
por área y día). Enums persistidos como texto.

## Migraciones

```bash
dotnet ef migrations add <Nombre> --project src/SistemaTurnos.Api --output-dir Data/Migrations
dotnet ef database update  --project src/SistemaTurnos.Api
```
`DbSeeder` ya llama a `Database.Migrate()` en cada arranque.

## Estructura

```
src/SistemaTurnos.Api/
├── Domain/            Entidades + enums
├── Data/              DbContext, Migrations, DbSeeder
├── Contracts/         DTOs de request/response
├── Services/          Auth, TicketService (check-in/cola/derivación),
│                      PharmacyService, DisplayService, ReportService,
│                      QueuePrioritizer, TicketCodeGenerator, RealtimeNotifier
├── Hubs/              TicketsHub (SignalR)
├── Controllers/       Un controller por área funcional
├── Common/            Options, Mappings, Roles, PagedResult, DomainException
└── Program.cs
```
