# Plan: EcclesiaCast en varios idiomas

Escrito el 10/12/2026. **Aprobado por Alexis el 11/12/2026.** Va metido entre las tandas de Mac
([plan-mac.md](plan-mac.md), en la rama `mac` y las de cada tanda).

## 0. Resumen

- **Se hace sólo en la interfaz nueva (Avalonia), nunca en la de WPF.** La de
  WPF se borra en la tanda 34; traducirla sería trabajo tirado.
- **Es mitad «de atrás» y mitad pantallas.** Medido en la rama de la 21c:

  | Dónde | Textos | Qué son |
  |---|---|---|
  | `Presentation` (ViewModels y servicios) | ~1.200 | Avisos, preguntas, errores, estados. **Común a Windows y Mac** |
  | `Core`, `Data`, `Platform.*` | ~340 | Nombres por defecto, libros de la Biblia, mensajes |
  | `Desktop` (pantallas Avalonia) | ~1.300 | Botones, títulos, ayudas |
  | `App` (WPF) | ~1.450 | **No se toca** |

- **Idiomas de salida:** español (el de hoy), portugués de Brasil, inglés e
  italiano. Otros se suman después con sólo un archivo nuevo.
- **8 tandas** (I1 a I8), con letra «I» para no renumerar las de Mac.
- **Se publica junto con el paso de Windows a la interfaz nueva** (puerta 6).
  La beta de Mac sale antes, en español.

## 1. Por qué así y no antes ni después

- **Antes de la 24 va sólo la base (I1).** Desde ahí, todo texto nuevo que se
  escriba para Mac (empaquetado, actualización, panel web de la 28, etc.) nace
  en el archivo de textos y no hay que volver a sacarlo.
- **El resto va durante la fase 5.** La fase 5 tiene esperas largas (dos
  domingos en la iglesia, una versión con la interfaz anterior de respaldo), y
  las tandas de idiomas tocan otros archivos que las 28 a 33.
- **No antes de la beta de Mac:** sacar 2.800 textos ahora atrasaría la beta
  unas dos semanas y cada tanda de idiomas chocaría con las de la fase 3.
- **No después de borrar WPF:** sería esperar hasta marzo sin motivo.
- **La interfaz anterior de respaldo (tanda 33) queda en español.** Es sólo
  para emergencias y dura una versión.

## 2. Tandas

| Tanda | Cuándo | Objetivo | Modelo | Tam. |
|---|---|---|---|---|
| **I1** | Después de la 23, antes de la 24 | La base (§3) y la regla nueva en `plan-mac-reglas.md`: ningún texto escrito a mano en `Desktop` ni en `Presentation` | Opus | M |
| **I2** | Fase 5, entre la 28 y la 29 | Sacar los textos de `Presentation`: ViewModels | Sonnet | G |
| **I3** | Fase 5 | Sacar los textos de `Presentation` (servicios, `Remote/`), `Core`, `Data` y `Platform.*` | Sonnet | M |
| **I4** | Fase 5 | Pantallas: diálogos simples, Biblia y canciones (los grupos de las tandas 15 y 16) | Sonnet | M |
| **I5** | Fase 5 | Pantallas: diseño, remoto y transmisión (17 y 18) | Sonnet | M |
| **I6** | Fase 5 | Pantallas: ventana principal y recorrido de bienvenida (19 a 21) | Sonnet | G |
| **I7** | Fase 5 | Lo que no es traducir un texto (§4) | Opus | M–G |
| **I8** | Antes de la puerta 6 | Traducciones a pt-BR, inglés e italiano; vuelta con el pseudo-idioma; capturas de cada pantalla en cada idioma | Sonnet + revisión Opus | M |

- **Un solo Sonnet por vez**, como en Mac: las I van en la misma fila que las
  28 a 33, no al mismo tiempo.
- **Terminado de cada tanda de extracción (I2 a I6):** el programa en español
  queda idéntico (las pruebas que dibujan cada pantalla dan la misma imagen),
  y la prueba de «textos sueltos» no encuentra ninguno en lo que tocó.

## 3. La base (I1)

- **Archivos de textos** en `Presentation/Strings/`: `Textos.resx` (español,
  el de base) y uno por idioma (`Textos.pt-BR.resx`, `Textos.en.resx`,
  `Textos.it.resx`). Funcionan igual en Windows y Mac, sin WPF.
- **Claves por pantalla** (`Biblia.Buscar`, `Aviso.NoSePudoBorrar`), para que
  quien traduzca sepa dónde aparece cada texto.
- **En las pantallas:** una extensión de marcado (`{t:T Biblia.Buscar}`).
  **En los ViewModels:** `Textos.Biblia_Buscar` o un `ILocalizer`.
- **Elegir el idioma** en Configuración → General. La primera vez toma el de
  Windows o macOS; si no está, español. **Cambiarlo pide reiniciar el
  programa**: mucho más simple y seguro que cambiar todo en vivo, y no se hace
  en medio de un culto.
- **El idioma del programa y el de la proyección son cosas distintas.** Una
  iglesia en Brasil puede usar el programa en portugués y proyectar en
  español. Lo proyectado (letras, Biblias) no cambia con el idioma del
  programa.
- **Pruebas nuevas:**
  1. Cada clave existe en todos los idiomas (si falta, usa la de español y la
     prueba avisa).
  2. «Textos sueltos»: busca texto escrito a mano en `.axaml` y en mensajes
     de `Presentation`. Arranca con una lista de excepciones que se achica en
     cada tanda.
  3. **Pseudo-idioma** (`[Ẽñţřãŕ ţëẋţõ ~~~]`, 30 % más largo): dibuja cada
     pantalla con él para ver textos cortados o que quedaron sin sacar.

## 4. Lo que no es traducir un texto (I7)

| Qué | Problema | Camino |
|---|---|---|
| Libros de la Biblia y citas | «Juan 3:16», «John 3:16», «João 3:16», «Giovanni 3,16» (Italia usa coma) | Nombres y abreviaturas por idioma en `BibleBookCatalog`; el buscador acepta las del idioma del programa **y** las de español |
| Nombres que el programa crea | «Predicación», «Bienvenida», nombres de plantillas y temas | Se traducen sólo al crear algo nuevo; lo que el usuario ya tiene no se toca |
| Plurales | «{n} página(s)» queda mal en todos los idiomas | Una ayuda de plurales (singular, plural) en vez de «(s)» |
| Voseo | Hoy dice «Escribí», «Elegí» | Es un idioma más: si después hace falta un español neutro o de España, es otro archivo |
| Panel del control remoto | Páginas web servidas desde `Remote/` | Toman el idioma del programa |
| Cuenta regresiva, reloj, fechas | Ya siguen la configuración regional | Revisar que usen el idioma elegido y no el de Windows |
| Búsqueda de letras | musica.com es casi todo en español | En otros idiomas se busca primero en LRCLIB; avisar si no hay resultados |
| Seguir la canción | Pensado para español | Queda sólo en español en esta etapa, con aviso |
| Catálogo de Biblias | Sin Biblias del idioma, el programa traducido sirve poco | Fuera de estas tandas: buscar Biblias en portugués, inglés e italiano con permiso (ver la regla de Biblias con derechos) |

## 5. Lo que se le va a pedir a Alexis

- **I1:** aprobar cómo se elige el idioma (una captura de Configuración).
- **I8:** conseguir **una persona por idioma** que use el programa un rato y
  marque lo que suena raro, sobre todo el vocabulario de iglesia. La campaña
  ya llega a Brasil y Centroamérica: se puede pedir en las redes.
- **Página web en otros idiomas:** no entra en estas tandas. Si se quiere, es
  una tanda aparte sobre `sitio/`, después de la I8.

## 6. Fechas estimadas

Con el ritmo medido (3 o 4 tandas por semana) y la fase 3 todavía abierta
(falta revisar la 21c, y hacer la 22 y la 23):

- **I1:** fines de diciembre, junto al cierre de la fase 3.
- **Beta de Mac:** sin cambios por esto (principios de enero), en español.
- **I2 a I8:** suman unas **2 semanas** a la fase 5. La puerta 6 pasa de
  fines de enero o febrero a **febrero**, y los idiomas salen ahí, para
  Windows y Mac a la vez.
- **Riesgos:** las fiestas; una versión de Windows en el medio (como la 1.5.0
  y la 1.6.0); y la I7 si las citas en otros idiomas traen casos raros.
