# Diseño — Señalética clínica

Sistema visual de `SistemaTurnos-Front`, documentado desde el código construido.
Cada front del portfolio tiene su propio mundo; este se eligió entre tres
direcciones presentadas al usuario.

## Tesis

Un sistema de turnos leído como la **señalización de un hospital**. Cada turno es
un cartel direccional: banda de color del área, código monumental y flecha hacia
su destino. El personal opera su cola de un gesto; la sala lee el turno llamado a
dos metros; el paciente sigue su recorrido desde el celular.

Lo que rechaza a propósito: la rejilla de tarjetas con sombra del panel SaaS y la
«sala de control» oscura por defecto. Aquí hay superficie clara, filete de 1px y
una tinta por área.

## Color

Estrategia **plena con eje por área**: superficie clínica clara en todo (papel
técnico bajo luz de día), tinta casi negra para el texto, y **una tinta saturada
por área** que entra como banda al borde de cada fila, bloque y pantalla.

| Área | Token | Claro | Oscuro | Origen |
|---|---|---|---|---|
| Recepción | `--area-reception` | `#1d6fb8` | `#4b9fe0` | Azul información de señalización |
| Atención médica | `--area-medical` | `#0f8a5f` | `#2fb488` | Verde primeros auxilios |
| Laboratorio | `--area-lab` | `#6a4bbc` | `#a288e0` | Violeta |
| Farmacia | `--area-pharmacy` | `#c8322d` | `#ec6a63` | Rojo cruz farmacéutica |
| Otras | `--area-other` | `#b26a00` | `#d99a3a` | Ámbar |

`--area` la fija cada contenedor con `[data-area="…"]` y la heredan sus hijos:
el botón primario, el foco, la banda y los pictogramas de ese contexto la toman.
`--accent` (azul señal) es la tinta neutra para lo que no pertenece a un área.

**Oscuro** no es una inversión: es el *cartel retroiluminado de noche* — fondo
carbón, tintas de área más luminosas. Se activa por `prefers-color-scheme` o por
el interruptor (barra de consola y cada pantalla pública).

El estado nunca se codifica solo con color: `.marca` lleva filete + cuadrado de
6px, `.prioridad` lleva triángulo de precaución, la marca de puesto lleva texto.

## Tipografía

Dos voces, sin mezclarlas.

- **Overpass** para lo que se lee. Linaje Highway Gothic / Transport: es la
  familia de señalización vial y de aeropuerto, no un grotesque de UI genérico.
  Títulos en 700–800, `letter-spacing` negativo leve.
- **Overpass Mono** (`.dato`, `.mono`) para todo lo que se mide: códigos de
  turno, tiempos, posiciones, documentos, cifras. `tabular-nums`, `-0.02em`.

`.rotulo`: versalitas de 0.14em para los rótulos de señalización.

Ambas por Google Fonts con `display=swap` y stack de respaldo real.

## Forma

Radios chicos —`--r-sm` 4px, `--r-md` 8px, `--r-lg` 12px— porque la
señalización es plana y recta. **Elevación casi cero**: la jerarquía viene del
filete de 1px (`--line`) y del papel. Solo lo que flota (modales, avisos, menús,
drawer) lleva sombra.

## La banda de área (desviación deliberada del detector)

`border-left` de 3–10px en la tinta del área sobre `.cartel`, `.bloque.con-banda`,
`.ahora-cartel` y el ticket de recepción. El detector mecánico lo marca como
«side-tab / AI tell»: **es la firma de este mundo visual**, pinneado por el
usuario, no un descuido. Mitigación aplicada: el lado con banda se cuadra
(`border-radius: 0 … 0`) para que lea como pestaña adosada al cartel y no como
borde grueso sobre esquina redondeada. En las tarjetas de radio grande
(`track`, `clinic-board`) la banda es `box-shadow: inset` para seguir el radio.

## Componentes

| Componente | Regla |
|---|---|
| `.cartel` | El turno como cartel: rejilla código · centro · destino/acciones. Banda de área a la izquierda, esquina izquierda cuadrada. |
| `.bloque` | Hoja + filete, elevación 0. `.con-banda` añade la tinta del área. |
| `.tira` | Barra de conteos: banda continua separada por filetes de 1px (los gaps *son* los filetes). |
| `.btn-primary` | El sello: bloque sólido de la tinta del área. `.btn-secondary` es su contorno. |
| `.campo-marco` | El icono comparte el marco del campo (`<app-icon>` posicionado absoluto), no flota sobre otro rectángulo. |
| `.marca` | Estado: filete + fondo + cuadrado. Nunca solo matiz. |
| `.prioridad` | Triángulo de precaución + texto; `p-preferential` ámbar, `p-urgency` rojo. |
| `.aviso` | Toast con filete lateral de la tinta del tipo + icono. |

## Pictogramas

`app-icon`: un solo juego, rejilla 24×24, **trazo 2**, cabos redondos, sin
relleno. Dibujo técnico de señalización. La flecha (`arrowRight`) es la pieza
recurrente: aparece en el cartel de cola apuntando al área destino y en la
pantalla de sala a escala grande junto al código llamado.

## Movimiento

**Un solo momento autorizado**: `@keyframes cambio-cartel` (460ms,
`cubic-bezier(0.16, 1, 0.3, 1)`) — cuando un turno es llamado, su código «voltea»
como un panel split-flap y la flecha del destino entra desde la izquierda. En la
pantalla de sala, `@keyframes destello` mantiene el resalte 6s porque nadie mira
el monitor fijo. Todo lo demás son transiciones de color de 160ms en los
controles. `prefers-reduced-motion` desactiva ambos.

## Tiempo real

`RealtimeService` (SignalR) reconecta solo y re-suscribe los grupos. El estado
de conexión se muestra en las pantallas públicas (`En vivo` / `Reconectando`).
El anuncio por voz (`AnnouncerService`) usa `SpeechSynthesis` con la voz y el
volumen del evento; es silenciable desde la propia pantalla.

## Composición

- **Consola**: riel de 236px con pictogramas + barra fija (menú móvil, selector
  sede/área, reloj, tema, cuenta). El cuerpo es la pantalla activa; la cola son
  filas-cartel a lo ancho con «Llamar siguiente» fijo arriba a la derecha del
  bloque. El riel y la barra toman la tinta del área en contexto.
- **Pantalla de sala** (`/sala/:id`): membrete con banda de área; a la izquierda
  «Atendiendo ahora» en carteles enormes (código `clamp(3rem … 7rem)` + flecha +
  destino), a la derecha «En espera» y «Últimos llamados».
- **Tablero de sede** (`/sede/:id`): rejilla de áreas, cada una con su tinta,
  sigla y último código llamado a gran escala.
- **Seguimiento** (`/t/:code`): una sola tarjeta, mobile-first, con el código de
  turno monumental en la tinta del área actual.

Bajo 960px el riel de la consola pasa a cajón; bajo 700px los carteles apilan
sus tres zonas.

## Superficies del navegador

Selección, `caret-color`, `accent-color` de los checkboxes, barra de scroll y
anillo de foco están tematizados desde los tokens; el foco usa la tinta del área
en contexto (`outline: 2px solid var(--area)`).

## Estados que el sistema cubre

Vacío (cada lista tiene su copy propio que nombra el problema y la salida),
cargando (esqueletos), sin sede/área seleccionada, puesto cerrado, canal SSE
caído (`Reconectando`), 409 explicado en lenguaje de la clínica sin botón de
reintentar, sesión expirada (logout limpio), turno no encontrado en seguimiento.
