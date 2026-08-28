# Product

<!-- impeccable:product-schema 1 -->

## Platform

web

## Stack

Angular 20 con Angular CLI (la instalada en la máquina, 20.1.6), componentes
standalone. Decisión previa del usuario (mismo criterio que los otros fronts del
portfolio). Cliente de tiempo real: `@microsoft/signalr`.

## Users

Todo el personal de una clínica trabaja sobre la misma consola, con la vista
recortada a su rol, más dos audiencias que nunca inician sesión:

- **Recepción / Administración.** De pie o en mostrador, con un paciente
  enfrente. Hace el check-in (documento, búsqueda o QR de cita), agenda citas,
  mantiene el padrón de pacientes y, en el caso de Administración, el catálogo
  de sedes/áreas/puestos y los reportes. Cada segundo de latencia percibida es
  una fila que crece.
- **Personal clínico (Médico, Laboratorio, Farmacia).** En su consultorio o
  ventanilla durante todo el turno. Abre su puesto, llama al siguiente, inicia y
  finaliza la atención, re-llama, marca ausente y deriva a otra área. Farmacia
  además opera la doble cola de preparación y entrega.
- **Pantalla de sala de espera (anónima).** Un monitor fijo en la sala de cada
  área. Se lee a dos metros; anuncia por voz el turno llamado. Nadie la opera.
- **Paciente (anónimo, en su celular).** Escanea el QR del comprobante y sigue
  su turno: área actual, código, personas antes y espera estimada. Sin datos
  personales.

## Product Purpose

Poner interfaz al backend `SistemaTurnos-Back` (carpeta hermana
`../SistemaTurnos-Back`), una API de ASP.NET Core que hoy solo se opera desde
Swagger. El éxito es que el personal ejecute todo el recorrido del paciente
—check-in, cola, derivación entre áreas, farmacia, cierre— sin conocer HTTP, y
que la sala y el paciente vean el estado en tiempo real.

## Positioning

El backend ya resuelve el motor de colas ponderado (prioridad · peso +
minutos de espera · peso + bono por cita), las derivaciones que crean sub-turnos
vinculados y el enmascarado de nombres para las vistas anónimas. El front no
reimplementa ninguna de esas reglas: las muestra. Su valor está en el momento
del llamado y en volver legible a distancia lo que la API expone como JSON.

## Operating Context

- API en `http://localhost:5080`. Documentación navegable en `/swagger`.
- CORS abierto en desarrollo, pero el front usa igual el proxy de `ng serve`
  (rutas relativas `/api` y `/hubs`) y, en contenedor, el proxy de nginx.
- Tiempo real: hub SignalR en `/hubs/tickets`. El cliente invoca
  `SubscribeDepartment(id)` / `SubscribeClinic(id)` y recibe `ticketEvent`
  (con `ttsText`, `voice`, `volume` para el anuncio) y `queueChanged`.
- Enums viajan como texto; JSON en camelCase; errores como `application/problem+json`.
  Un 409 nunca se arregla reintentando: significa un conflicto de estado.
- Idioma: español rioplatense (es-AR), en línea con el backend. Zona y cultura
  del backend: `es-AR`.
- Sin credenciales por defecto: el administrador inicial se crea con
  `POST /api/auth/register` sin token mientras `staff_users` esté vacía.

## Capabilities and Constraints

Roles y alcance (espejo de `Common/Roles.cs`), que el front respeta pero no
impone —la API responde 403—:

| Capacidad | Roles |
|---|---|
| Check-in, citas, anular turno | Admin, Reception |
| Panel de cola (llamar, iniciar, finalizar, derivar, puesto) | Doctor, Laboratory, Pharmacy, Reception |
| Doble cola de farmacia | Pharmacy |
| Reportes (TME / TMA / ausentismo) | Admin |
| Padrón de pacientes | Admin, Reception, Doctor |
| Catálogo: lectura | cualquier staff · **escritura**: Admin |

- La cola se ordena en el backend (RF-03); el front la pinta tal cual.
- La derivación es por `ticketId` y crea sub-turnos en las áreas destino (CU-03).
- Las vistas anónimas (sala, tablero de sede, seguimiento, cola pública de
  farmacia) nunca muestran nombres completos: la API ya los enmascara.
- El anuncio por voz usa `SpeechSynthesis`; es silenciable y puede no estar
  disponible en todos los navegadores/quioscos.
- **No existe todavía**: gestión de usuarios desde el front, cambio de
  contraseña, impresión térmica real del ticket (se usa `window.print`),
  edición del catálogo de citas más allá de crear/cancelar.

## Brand Commitments

Todo el portfolio nombra su código y su documentación en español; la interfaz
va en español rioplatense. No hay logotipo, nombre comercial ni paleta
heredada. Cada front del portfolio tiene su propio mundo visual; el del usuario
para este es **señalética clínica** (elección entre tres direcciones
presentadas).

## Evidence on Hand

- Contratos exactos en `../SistemaTurnos-Back/src/SistemaTurnos.Api/Contracts/`
  y el mapa de endpoints en el README del backend: fuente de verdad de la forma
  del JSON y de los permisos por rol.
- `DbSeeder` con `Seed:DemoData` puebla una clínica con áreas REC/MED/LAB/FAR,
  puestos y 2 pacientes de ejemplo — **sin usuarios**.
- **No hay** clínicas reales, pacientes reales, métricas de uso ni marca. Nada
  de eso debe inventarse en la interfaz.

## Product Principles

1. **El código de turno es el dato que no puede encogerse.** Todo lo demás en
   pantalla está subordinado a que se lea sin dudar, de cerca y de lejos.
2. **No recalcular lo que la API ya decidió.** Orden de cola, prioridad,
   espera estimada, enmascarado: se muestran tal como llegan.
3. **Cada área tiene su tinta y su sigla.** El color no decora: identifica el
   área en el cartel, el riel, el bloque y la pantalla.
4. **El estado nunca es solo color.** Lleva forma, sigla o texto: la sala
   tiene reflejos y el paciente puede tener daltonismo.
5. **Un 409 es una respuesta, no una falla.** Los conflictos de estado se
   explican en el lenguaje de la clínica, sin botón de reintentar.

## Accessibility & Inclusion

- Contraste alto en las pantallas públicas: la sala está iluminada de forma
  irregular y el monitor tiene reflejos.
- El anuncio por voz complementa —no reemplaza— el destello visual del turno
  llamado, y es silenciable.
- Foco de teclado visible (anillo en la tinta del área), `prefers-reduced-motion`
  desactiva el único momento de animación, objetivos táctiles amplios en la
  consola de mostrador.
