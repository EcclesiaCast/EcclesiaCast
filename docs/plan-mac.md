# Plan: EcclesiaCast para Mac

15/11/2026. Escrito por Fable (arquitecto) después de revisar el código, las
ramas abiertas y los datos de afuera (Apple, Avalonia, GitHub). Las decisiones
de Alexis del 15/11 están en la sección 19. Los encargos para cada modelo están
en `docs/plan-mac-1.md` en adelante, y las reglas comunes en
[plan-mac-reglas.md](plan-mac-reglas.md).

## 0. Resumen de una página

**Qué se hace.** Una sola base de código para Windows y Mac. La interfaz se
pasa de WPF (que sólo existe en Windows) a **Avalonia** (se escribe casi igual
y funciona en los dos sistemas). Mientras tanto la versión de Windows **sigue
exactamente como está**: la interfaz nueva se arma al lado, y Windows recién
cambia cuando la nueva la iguale en todas las comparaciones y en tu prueba en
la iglesia.

**Por qué se puede.** El programa ya está bien separado por dentro: la lógica
(canciones, Biblias, playlist, base de datos, control desde el celular) no
depende de Windows, y el video ya se dibuja de una forma que se puede llevar a
Mac sin que tape la letra. Lo que hay que rehacer son las 48 pantallas y unas
veinte piezas que le hablan directo a Windows.

**Orden.**

| Fase | Qué | Quién | Resultado |
|---|---|---|---|
| 0 | Prototipo chico en una Mac real. Pruebas automáticas en Mac. Pasar a .NET 10 | Opus + Sonnet | Sabemos si el camino sirve, sin tocar el programa |
| 1 | Separar del programa todo lo que no es pantalla | Opus + Sonnet | Windows igual que hoy, pero listo para tener dos interfaces |
| 2 | La salida al proyector en Avalonia (letra, video, escenario) | Opus | La letra se ve **igual** en la interfaz vieja y la nueva |
| 3 | La ventana del operador y los 40 y pico diálogos | Sonnet, en fila | El programa entero funciona en Mac |
| 4 | Empaquetar, página web, actualización, guía | Opus + Sonnet | **Beta para Mac publicada** |
| 5 | Igualar a Windows lo que falta y retirar la interfaz vieja | Opus + Sonnet | Una sola interfaz para los dos sistemas |
| 6 | Lo que quedó afuera en Mac (web, YouTube en vivo, capturar ventanas…) | según pedidos | Mac deja de ser beta |

**Qué no va a tener la primera versión de Mac** (lo aceptaste el 15/11):
capturar otra ventana, panel web y YouTube en vivo (queda YouTube descargado),
PowerPoint directo (se carga el PDF), seguir la canción y el control de
Spotify. Tampoco el corrector de ortografía (al final sí: tanda 28q).

**Cuánto lleva.** Entre 35 y 45 sesiones de modelos (unas 12 de Opus, 20 de
Sonnet, 6 de revisión mía). En tiempo de calendario, de 3 a 5 meses hasta la
beta de Mac, porque el ritmo lo marcan tus pruebas. Detalle en la sección 17.

**Cuánto cuesta en plata.** Nada obligatorio: no se paga la cuenta de Apple
(decisión tuya), las Mac de GitHub son gratis para proyectos públicos, y la
Mac de prueba es prestada. Como mucho, un adaptador de USB-C a HDMI.

**Qué te voy a pedir.** Cuatro visitas a la Mac prestada (una por fase, de una
hora cada una, con una lista de pasos), conseguir de 3 a 5 probadores entre
los que la piden en Instagram, y probar en la iglesia dos domingos la interfaz
nueva de Windows antes de retirar la vieja. Detalle en la sección 18.

**Cuándo se frena.** Si después de 3 sesiones de Opus el prototipo no cumple
los 6 puntos obligatorios en la Mac real, el proyecto de Mac se pausa. Hasta
ahí no se tocó nada del programa, así que no se pierde nada.

**Primer paso concreto:** publicar la 1.4.0 (con «Seguir la canción»
escondido), averiguar qué Mac te prestan (menú  → «Acerca de esta Mac»:
qué chip y qué versión de macOS) y lanzar la tanda 1, el prototipo
([plan-mac-1.md](plan-mac-1.md)), que no toca el programa y puede empezar ya.

---

## 1. Lo que encontré en el código

Hice el inventario sobre la rama `claude/determined-mahavira-fd2c61`, que es
la que junta todo lo que va a ser la 1.4.0 (52 cambios que todavía no están
en `main`). Es lo que va a existir cuando empiece el trabajo de Mac.

Cosas que **contradicen el encargo** (gana el código):

- **`MainViewModel.cs` no tiene 5.000 líneas: tiene 456.** Ya está partido en
  29 archivos (`MainViewModel.Bible.cs`, `.Media.cs`, `.Playlist.cs`…), que
  suman unas 10.200 líneas. Es buena noticia: se puede mover por partes.
- **El programa no incluye ninguna fuente.** Anton está sólo en la página web
  (`sitio/fuentes/`). Los temas usan las fuentes que tenga Windows, y la de
  fábrica es «Segoe UI», que **no existe en Mac**. Hay que resolverlo (sección
  11).
- **La rama de integración suma cosas que el encargo no nombra:** `NAudio`
  (entrada de sonido), `Whisper.net` (reconocer el canto), una ventana de
  Ajustes, una papelera, avisos propios (`NoticeWindow`) y el buscador de
  Pixabay. Con eso son **48 archivos XAML** (8.600 líneas) y 45.000 líneas en
  la App, no 43 y 42.000.
- **No encontré la rama donde «se está partiendo la ventana principal».**
  Ninguna rama ni copia de trabajo tiene cambios así (`MainWindow.xaml` sigue
  entero, 2.600 líneas). Si ese trabajo está en una sesión abierta y sin
  guardar, tiene que entrar a `main` **antes de la fase 1**, porque la fase 1
  mueve los mismos archivos.
- **El programa no tiene «una sola copia abierta» ni evita que la pantalla se
  duerma** con código propio. En Mac conviene agregar las dos cosas (sección
  13).
- **.NET 8 se quedó sin soporte de Microsoft el 10/11/2026** (hace cinco días).
  No es de Mac, pero hay que pasar a .NET 10 igual, y conviene hacerlo antes de
  empezar (tanda 3).

Buenas noticias que simplifican el plan:

- **El video ya se dibuja «a mano»** (`Controls/VlcVideoSurface`): LibVLC
  entrega cada cuadro y el programa lo pinta en una imagen común, con la letra
  encima. Ese método existe igual en Avalonia. El problema clásico de «el
  video tapa la letra» no aparece.
- **Ya hay 26 interfaces de servicios** (`IProjectionWindowService`,
  `IWindowCapture`, `IWebPageHost`, `ISongEditor`…) y todo se arma en un solo
  lugar (`App.xaml.cs`). La separación que hace falta ya está empezada.
- **El servidor para el celular y OBS** está escrito sobre conexiones comunes
  (`TcpListener`), sin nada de Windows. Funciona en Mac tal cual.
- **La carpeta de datos** sale de una sola línea (`App.DataDir`), y en Mac esa
  misma línea da `~/Library/Application Support/EcclesiaCast`.
- **No se usan los controles de WPF más difíciles de pasar** (DataGrid,
  ListView con columnas, animaciones declaradas en XAML): cero.

## 2. Inventario de lo que depende de Windows

Esfuerzo: **C** chico (una parte de una sesión), **M** mediano (una sesión),
**G** grande (varias sesiones o riesgo alto).

### 2.1 Se reutiliza (casi) como está

| Pieza | Qué hay que tocar | Esf. |
|---|---|---|
| `EcclesiaCast.Core` (10 mil líneas) y `EcclesiaCast.Data` (14 mil) | Nada de fondo. Revisar: `Updates/CodeSignature` (ya se salta sola si no es Windows), `Performance/LowPerformance` (lee el registro que deja el instalador), rutas de los importadores | C |
| `tests/EcclesiaCast.Core.Tests` (11 mil líneas) | Correrlas también en Mac; arreglar las que supongan rutas de Windows | C |
| ViewModels (34 archivos; `MainViewModel` son 29 partes, 10.200 líneas) | Sacarles lo poco de WPF que tienen: 6 relojes (`DispatcherTimer`), `Application.Current` (unas 12 veces), 13 archivos con diálogos de abrir/guardar de Windows, 6 ventanas que se abren directo, 2 imágenes (`ImageSource`) | M |
| Las 26 interfaces de servicios (`Services/I*.cs`) | Nada | — |
| Servidor del celular y salidas de OBS (`Remote/`) | Una línea que usa el hilo de WPF | C |
| `YtDlp`, `ToolInstaller`, `LightVideoCache`, `GifImporter`, `UsageReporter`, `UpdateChecker` | Nombres y direcciones por sistema (`yt-dlp.exe` → `yt-dlp_macos`; `deno` para Mac); buscar `ffmpeg` también en las carpetas de Homebrew | C–M |
| Importadores de ProPresenter y EasyWorship (leen archivos, están en Core) | Sumar las carpetas de Mac de ProPresenter (`~/Documents/ProPresenter`). EasyWorship es sólo de Windows, pero una carpeta copiada se puede elegir a mano | C |
| Paquetes de Biblias `.ecbiblias` y catálogo para bajar | Nada (probar en Mac) | C |

### 2.2 Se reemplaza (la misma función, hecha de nuevo para los dos sistemas)

| Pieza | Por qué | Con qué | Esf. |
|---|---|---|---|
| 48 pantallas XAML (8.600 líneas) y `App.xaml` (736 líneas de estilos) | WPF | AXAML de Avalonia. Lo trabajoso: 439 «Triggers» y 160 plantillas de controles, que en Avalonia se escriben distinto | **G** |
| Código de las pantallas (`MainWindow` 1.600 líneas + 4 partes, diseñadores de tema, canción y escenario) | WPF | Avalonia. 45 propiedades de control, 65 animaciones hechas en código, arrastrar tarjetas | **G** |
| `SlideView`, `ProjectedView`, `SlideTextFit`, `TextFit`, `StageBoxView` (cómo se dibuja y se ajusta la letra) | Usan el motor de texto de WPF | El de Avalonia. **Riesgo: que la letra corte distinto.** Sección 7.2 | **G** |
| `VlcVideoSurface` (1.033 líneas), `VideoThumbnail` | Imagen de WPF | Imagen de Avalonia; mismo método | M |
| `OutputWindow`, `StageWindow` (pantalla completa sin robar el foco: `SetWindowPos`, `GetWindowLong`) | Windows | Avalonia + un toque nativo por sistema | M |
| `ScreenDisplayProvider`, `OperatorScreen` (lista de pantallas con WinForms) | WinForms | Lista de pantallas de Avalonia | C |
| Diálogos de abrir y guardar archivo (13 archivos) | Windows | Los de Avalonia, detrás de una interfaz | C–M |
| Lista de fuentes del sistema (7 lugares) | WPF | Catálogo de fuentes común + tabla de reemplazos | C |
| Portapapeles, arrastrar y soltar archivos | WPF | Avalonia | C |
| `ProcessInstallerLauncher` (ejecuta el instalador como administrador) | Windows | Uno por sistema (sección 10) | M |
| `DocumentImporter` (dibuja PDF con Windows) | Windows | En Windows queda igual; en Mac, el lector que trae macOS (PDFKit, tanda 23b; PDFium quedó de reserva) | M |
| `UiWatchdog` (vigila que la ventana responda) | Mensajes de Windows | Hilo de Avalonia | C |
| Instalador Inno Setup | Windows | En Mac, un `.dmg` (sección 8) | M |
| `SpellChecking` (corrector en español de WPF) | WPF | Avalonia no trae corrector. Hunspell (libre) para los dos sistemas. **Tiene que estar antes de retirar WPF en Windows** | M |

### 2.3 En Mac queda degradado o no está (al principio)

| Pieza | Hoy en Windows | En la primera versión de Mac | Después | Esf. |
|---|---|---|---|---|
| `WebPanel`, `WebLiveFeed`, `WebViewProfile` (panel 🌐 Web) | WebView2 dibujando en una imagen | **No está** | WebKit de Mac; no puede dibujar en una imagen, hay que buscarle la vuelta | **G** |
| `YouTubeSurface`, `YouTubeBrowserWindow`, `YouTubeCookies` | WebView2 con la cuenta de la iglesia | **YouTube sólo descargado** (ya existe) | WebKit de Mac | **G** |
| `MusicaComBrowserSearch` (búsqueda completa de musica.com) | WebView2 invisible | Búsqueda simple + LRCLIB | Con WebKit | M |
| Vista previa de «Estilos de transmisión» | WebView2 | Sin vista previa dentro del programa (se ve en el navegador) | Con WebKit | C |
| `WindowCapture`, `WindowNative`, `WindowPickerWindow` | Captura de Windows | **No está** | ScreenCaptureKit de Apple; pide permiso de «Grabación de pantalla» | **G** |
| `PowerPointConverter` | Maneja PowerPoint por COM | **Se carga el PDF** (el programa lo explica) | Pedirle el PDF a Keynote o PowerPoint de Mac | M |
| `SystemMediaPlayer`, `MediaKeys` (Spotify y lo que suene en la PC) | Controles de Windows | **No está** | Spotify y Música de Apple por AppleScript | M |
| `Listening/SoundInput`, `SpeechEar` (seguir la canción) | NAudio + Whisper | **No está** (igual en Windows queda escondido) | Entrada de sonido de Mac + Whisper | **G** |
| `AudioEndpointWatcher` (cambio de parlantes) | NAudio | Probar si hace falta; LibVLC en Mac sigue solo a la salida elegida | — | C |
| `PowerThrottling` (que Windows no frene el programa) | Windows | Pedirle a macOS que no duerma ni frene (`caffeinate`) | — | C |
| `ShellThumbnail` (miniaturas del Explorador) | Windows | Miniatura sacada por LibVLC, que ya existe | — | C |
| `DarkTitleBar` | Windows | No hace falta: Mac sigue el modo del sistema | — | — |
| Opción «PC de bajo rendimiento» del instalador | Registro de Windows | Sólo desde Ajustes | — | — |
| Corrector de ortografía | WPF | **Hecho** (tanda 28q) | Hunspell | M |

## 3. Decisión de framework

**Recomendación: Avalonia 12, sobre .NET 10.** Verificado el 15/11/2026:
versión 12.1.6, licencia MIT (libre y gratis), Mac con chip Apple y con Intel,
macOS 14 a 26.

Por qué:

1. **Es lo más parecido a WPF que existe.** Mismo lenguaje de pantallas
   (XAML), mismos conceptos. Los ViewModels y `CommunityToolkit.Mvvm` no
   cambian. Un modelo que sabe WPF pasa una ventana en una sesión.
2. **Tiene las piezas justas que necesitamos:** imagen que se puede pintar
   cuadro a cuadro (para el video), sombras y desenfoque, lista de pantallas,
   ventanas sin borde, menú global de Mac, arrastrar archivos.
3. **Se puede probar sin abrir ninguna ventana** (`Avalonia.Headless` dibuja
   en memoria y guarda la imagen). Eso calza con la regla de no abrir el
   programa en tu PC, y sirve para comparar la letra en Windows y en Mac
   dentro de GitHub.
4. **Tiene control de página web propio, libre** (`Avalonia.Controls.WebView`,
   MIT): usa WebView2 en Windows y WebKit en Mac.
5. **Se compila para Mac desde Windows.** No hace falta una Mac para programar,
   sólo para probar.

Alternativas que miré y por qué no:

| Alternativa | Qué es | Por qué no |
|---|---|---|
| **Avalonia XPF** | Hace funcionar el WPF actual en Mac casi sin tocarlo | Es pago: **29.500 euros** por programa. Además es cerrado y no trae WebView2 ni lo de Windows |
| **.NET MAUI** | El de Microsoft para celular y escritorio | En Mac funciona como app de iPad adaptada; mal manejo de varias ventanas y pantallas. Hay que reescribir todo igual, en un XAML distinto |
| **Uno Platform** | Parecido a Avalonia, con el XAML de WinUI | Más lejos de WPF, menos usado en Mac de escritorio. No da ninguna ventaja |
| **Reescribir en web** (Electron, Tauri) | Interfaz en HTML | Tirar 45 mil líneas. Otro producto |
| **App nativa de Mac** (Swift) | Como ProPresenter | Dos programas distintos para siempre, en dos lenguajes |
| **Windows dentro de la Mac** (Parallels, CrossOver) | No hacer versión de Mac | Cuesta plata a cada iglesia y WebView2 y el video no funcionan bien. Sirve sólo como respuesta provisoria a quien pregunte hoy |

**¿Reemplazar WPF en Windows, o tener las dos interfaces un tiempo?** Las dos
un tiempo, con fecha de vencimiento (decidido el 15/11):

- Cambiar todo de golpe es el camino más corto, pero una migración de 48
  pantallas hecha por modelos que no pueden abrir el programa en tu PC va a
  tener fallas, y le llegarían a todas las iglesias que ya lo usan.
- Dos interfaces para siempre duplica cada pantalla nueva para siempre.
- **Convivir:** la interfaz nueva es un proyecto aparte (`EcclesiaCast.Desktop`)
  que comparte con la vieja toda la lógica. Primero sale para Mac como beta
  (ahí no hay usuarios que puedan «empeorar»). Cuando en Windows iguala a la
  vieja, la reemplaza. Mientras conviven, **en Windows sólo arreglos y cambios
  chicos** (decidido): la lógica se escribe una vez; lo que toque una pantalla
  se hace en las dos.

**Dónde puede fallar Avalonia** (y por eso hay prototipo): el texto no lo
dibuja el mismo motor que en WPF, así que hay que medir que la letra corte
igual; la pantalla completa en Mac necesita un toque nativo para tapar la
barra de menú; y el control de web no dibuja en una imagen como el de hoy.
Los tres tienen plan B (sección 16).

## 4. Prototipo de validación (tanda 1)

Un programa chico y aparte (`proto/EcclesiaCast.Proto`), hecho con Avalonia,
que usa `Core` y `Data` de verdad. **No toca `src/`.** GitHub lo compila para
Mac y deja un archivo para bajar. Encargo completo:
[plan-mac-1.md](plan-mac-1.md).

**Obligatorios** (los seis tienen que cumplirse en la Mac real):

| # | Qué | Cómo se mide |
|---|---|---|
| P1 | Abre en macOS 15 o más nuevo con chip Apple, después de «Abrir igualmente». Crea la base en `~/Library/Application Support/EcclesiaCast-proto/` y carga una Biblia de las que vienen | La carpeta existe; se ve un versículo; el registro no tiene errores |
| P2 | Proyecta a **pantalla completa en el segundo monitor**: sin barra de menú, sin Dock, sin borde, sin robarle el foco a la ventana del operador | Foto del proyector; se puede seguir escribiendo en la ventana del operador; sigue tapando todo al cambiar de programa |
| P3 | Una **canción y un versículo** con fuente, contorno y sombra del tema; igual en la vista previa y en la salida | Foto comparada con la misma diapositiva en Windows |
| P4 | **Video de fondo en bucle con la letra encima**, 1080p, 10 minutos | El registro anota cuadros por segundo: 28 o más para un video de 30; menos de 1 % de cuadros perdidos; la memoria no sube más de 50 MB; nunca un cuadro negro al volver a empezar |
| P5 | **Control desde el celular** en la misma red wifi | Siguiente y anterior cambian la diapositiva en menos de medio segundo; se anota qué pregunta macOS (firewall, red local) |
| P6 | **Desenchufar y enchufar el proyector** mientras proyecta | No se cierra ni se cuelga; avisa; se puede volver a proyectar sin reiniciar |

**Informativos** (se anotan, no frenan): proyector en espejo; pantalla Retina;
el sonido del video sale por HDMI; con una sola pantalla Esc vuelve; después de
10 minutos con otro programa adelante el video no se frena; tamaño de la
descarga; cuánto tarda en abrir; un video 4K.

**Sin Mac** se comprueba antes: compila en Windows sin advertencias, las
pruebas dibujan una diapositiva en memoria y la comparan, y GitHub arma el
archivo para Mac sin errores.

**Qué decide el prototipo:** si se sigue con Avalonia, y de dónde sale LibVLC
para chip Apple. No pude confirmar que el paquete oficial
`VideoLAN.LibVLC.Mac` (versión 3.1.3.2 del 13/10/2026) lo traiga: su
documentación dice sólo Intel. Es lo primero que verifica la tanda 1; el plan
B es tomar las librerías del VLC oficial para chip Apple al armar el paquete.

## 5. Estructura del código

Hoy:

```
Core  ←  Data  ←  App (WPF: pantallas + ViewModels + servicios, todo junto)
```

A dónde vamos:

```
Core, Data                     lógica y base de datos (ya son comunes)
Presentation      (nuevo)      ViewModels + servicios que no dibujan + interfaces de plataforma
Platform.Windows  (nuevo)      lo que le habla a Windows: captura, PDF, PowerPoint, teclas, sonido
Platform.Mac      (nuevo)      lo que le habla a macOS: no dormir, rutas, y después captura, etc.
Desktop           (nuevo)      las pantallas en Avalonia, para Windows y Mac
Desktop.Windows   (nuevo)      el programa de Avalonia en Windows: Desktop + lo que sólo da Windows (WebView2)
App               (el de hoy)  las pantallas en WPF; se borra al final de la fase 5
```

`Presentation` se compila como .NET común, sin WPF: si alguien le mete algo
de Windows, **no compila**. Esa es la garantía de que la lógica es una sola.

### 5.1 Cómo se evita duplicar la lógica de las 48 pantallas

1. **Todo lo que decide algo va al ViewModel.** Las dos interfaces usan los
   mismos ViewModels. Una pantalla sólo ubica controles y los conecta.
2. **Lo que hoy está en el código de una ventana y decide algo** (unas 20
   ventanas tienen más de 100 líneas así) se muda a su ViewModel o a un
   servicio **en la fase 1, en WPF, antes de migrar**. Así se prueba en
   Windows con la interfaz de siempre y la versión de Avalonia nace finita.
3. **Las cuentas de dibujo** (qué tamaño de letra entra, dónde va cada franja,
   el encuadre de una imagen) se mudan a `Presentation` detrás de una interfaz
   que mide texto. La fórmula es una sola; cada interfaz sólo mide.
4. **Las animaciones hechas en código** (65) pasan por un ayudante único
   («fundir este control en tanto tiempo»), con una versión para cada interfaz.

### 5.2 Interfaces de plataforma

Las nuevas van en `Presentation/Platform/`. Las que ya existen se mudan ahí.

| Interfaz | Para qué | Windows | Mac |
|---|---|---|---|
| `IUiDispatcher`, `IUiTimer` | Volver al hilo de la pantalla; relojes | WPF / Avalonia | Avalonia |
| `IDialogs` | Abrir y guardar archivo, elegir carpeta | Los de cada interfaz | Avalonia |
| `INotices` | Avisos y preguntas (hoy `Notice`) | Las dos interfaces | Avalonia |
| `IImageFactory`, `IImageHandle` | Imágenes que guardan los ViewModels | Imagen de cada interfaz | Avalonia |
| `IPlatformPaths` | Carpeta de datos, de videos, de herramientas, de lo que viene con el programa | `%APPDATA%`, carpeta del programa | `~/Library/Application Support`, `Contents/Resources` |
| `IDisplayProvider` (existe) | Lista de pantallas y aviso cuando cambian | WinForms / Avalonia | Avalonia |
| `IOutputWindowNative` | Pantalla completa sin foco, por encima de todo | `SetWindowPos` | Nivel de ventana de macOS |
| `IFontCatalog` | Fuentes instaladas, las que vienen con el programa y los reemplazos | Común | Común |
| `ITextMeasurer` | Medir texto para el ajuste de la letra | WPF / Avalonia | Avalonia |
| `IWindowCapture` (existe) | Capturar otra ventana | Captura de Windows | «No disponible» → después ScreenCaptureKit |
| `IDocumentRenderer` | PDF a imágenes | Windows | PDFKit (`MacPdfRenderer`, tanda 23b) |
| `IDeckConverter` | PowerPoint a PDF | COM | «Exportalo a PDF» → después Keynote |
| `IWebPageHost`, `IYouTubeBrowser` (existen) | Página web y YouTube | WebView2 | «No disponible» → después WebKit |
| `IWebBrowserFactory`, `IWebBrowser` (tanda 28r) | El navegador sin ventana del panel web de Avalonia: da la página en cuadros y recibe el mouse y el teclado | WebView2 (`Desktop.Windows`) | No hay → después WebKit |
| `IWebWindow` (tanda 28s, lo hace la misma `IWebBrowserFactory`) | El navegador con ventana propia: reproductor de YouTube, navegador de YouTube, y uno invisible para la sesión y las letras por frase | WebView2 (`Desktop.Windows`) | No hay → después WebKit |
| `ISystemMedia` | Lo que suena en la computadora y las teclas multimedia | Windows | «No disponible» → después AppleScript |
| `ISoundInput`, `ISpeechEar` | Seguir la canción | NAudio + Whisper | «No disponible» |
| `IPowerGuard` | Que el sistema no frene ni duerma | EcoQoS | `caffeinate` |
| `IThumbnailer` | Miniaturas | Explorador + LibVLC | LibVLC |
| `IUpdateInstaller` | Instalar la versión nueva | Instalador `.exe` | Cambiar el `.app` |
| `ISpellChecker` | Ortografía | WPF → Hunspell | Hunspell |
| `IPlatformInfo` | «¿Esta función existe acá?», para esconder o avisar | — | — |

**Una función que no existe en Mac nunca falla en silencio.** Su servicio
responde «no disponible» con un texto en español y la pantalla esconde el
botón o lo muestra con la explicación (sección 12).

## 6. Fases y tandas

Cada tanda es una sesión propia, lanzada con su encargo. Yo reviso el diff y
las pruebas de cada una antes de fusionar. Los encargos de las fases 0 y 1 ya
están escritos. Los de las fases 2 en adelante los escribo al pasar la puerta
anterior, porque dependen de lo que se aprenda.

**Rama de trabajo:** `mac`, cortada de `main` después de publicar la 1.4.0.
Cada tanda sale de `mac` y vuelve a `mac`. `mac` pasa a `main` en cada puerta,
con tu visto bueno. La tanda 1 es la excepción: sale ya de `main`, porque
sólo agrega una carpeta nueva.

### Convivir con lo que está abierto

| Qué | Dónde está | Qué se hace |
|---|---|---|
| La 1.4.0 (52 cambios) | `claude/determined-mahavira-fd2c61` | **Se publica primero.** Antes, esconder «Seguir la canción» (sección 19) |
| Seguir la canción (beta) | Dentro de la 1.4.0 | Escondido salvo que exista un archivo. En la fase 1 queda detrás de `ISoundInput` e `ISpeechEar`. Sólo Windows |
| YouVersion (en pausa) | `claude/youversion-integracion`, sin fusionar | Sigue en pausa. Si se retoma durante las fases 1 a 3, espera: su pantalla se hace una sola vez en la interfaz nueva |
| Partir la ventana principal | No encontré la rama | Si existe, entra a `main` antes de la tanda 4. Si no, se parte al migrar (tandas de la fase 3) |
| Página web, campaña, métricas | Ramas de `sitio/` | No chocan: son otros archivos |

### Fase 0 — Saber si el camino sirve (no toca el programa)

| Tanda | Objetivo | Modelo | Tam. | Depende de | Riesgo |
|---|---|---|---|---|---|
| **1** | Prototipo en Avalonia + compilación para Mac en GitHub | Opus | M–G | Nada | Alto (para eso está) |
| **2** | Pruebas de Core en Mac dentro de GitHub | Sonnet | C | Nada | Bajo |
| **3** | Pasar todo de .NET 8 a .NET 10 | Sonnet | M | 1.4.0 publicada | Medio: toca Windows |

- **Terminado 1:** los seis obligatorios de la sección 4, en la Mac real.
- **Terminado 2:** las pruebas pasan en Windows y en Mac en cada cambio.
- **Terminado 3:** compila sin advertencias, pruebas en verde, y vos probás un
  instalador de prueba en tu PC como cualquier versión.
- **Sin Mac:** compilar, pruebas, GitHub. **Con Mac:** tu primera visita.

**Puerta 1:** ¿el prototipo cumplió? Si no, se frena acá.

### Fase 1 — Separar lo común (Windows queda igual; es reordenar)

| Tanda | Objetivo | Modelo | Tam. | Depende de |
|---|---|---|---|---|
| **4** | Crear `Presentation` y `Platform.Windows`, las interfaces de plataforma, y mudar los servicios que no dibujan | Opus | G | Puerta 1, tanda 3 |
| **5** | Mudar los ViewModels a `Presentation`, de a una parte, sacándoles WPF | Sonnet | G (2 o 3 sesiones en fila) | 4 |
| **6** | Banco de render de WPF y juego de casos de referencia de la letra | Sonnet | M | 4 |
| **7** | Mudar al ViewModel la lógica que hoy está en el código de las ventanas | Sonnet | M–G (2 sesiones) | 5 |
| **8** | Revisión cruzada de la fase | Opus | C | 4 a 7 |

- **Terminado:** `Presentation` compila sin WPF; `App` lo usa y hace lo mismo
  que antes; las pruebas de Core siguen en verde y hay pruebas nuevas de
  ViewModels que corren en Windows y en Mac; el banco guarda las imágenes de
  referencia.
- **Sin Mac:** todo. **Con Mac:** nada.
- **Riesgo:** medio. No cambia nada a propósito, pero mueve mucho código. Por
  eso termina con **un instalador de prueba que probás en la iglesia**: tiene
  que ser igual a la 1.4.0.

**Puerta 2:** Windows probado en la iglesia sin diferencias. Se puede publicar
como versión normal.

### Fase 2 — El corazón: la salida

| Tanda | Objetivo | Modelo | Tam. |
|---|---|---|---|
| **9** | Proyecto `Desktop` (Avalonia): `SlideView`, `ProjectedView`, ajuste de la letra, fuentes y sus reemplazos | Opus | G |
| **10** | Video (`VlcVideoSurface`), fundidos, logo en video, relleno | Opus | M–G |
| **11** | Ventana de salida y de escenario: pantalla completa, cambio de pantallas, no dormir | Opus | M |
| **12** | Banco de render de Avalonia y comparador con el de WPF | Sonnet | M |
| **13** | Ajustar hasta cumplir la igualdad; revisión cruzada | Opus | M |

- **Terminado:** los criterios de igualdad de la sección 7.2, y los seis
  puntos del prototipo otra vez, ahora con el código de verdad.
- **Sin Mac:** bancos de render en Windows y en GitHub (Windows y Mac).
  **Con Mac:** tu segunda visita, con proyector.

**Puerta 3:** la letra se ve igual y la salida funciona en la Mac real.

### Fase 3 — La ventana del operador y los diálogos

| Tanda | Objetivo | Modelo | Tam. |
|---|---|---|---|
| **14** | Estilos generales (`App.xaml`), menú, y la guía de traducción WPF → Avalonia con ejemplos reales | Opus | M–G |
| **15** | Diálogos simples (12): elegir, texto, aviso, acerca de, carga, actualización, comentarios, texto rápido, cuenta regresiva, transiciones, copia liviana, bajar de YouTube | Sonnet | M |
| **16** | Biblia y canciones (9): importar Biblia, paquetes, ayuda de formato, editor, importar canciones, buscador, papelera, buscar letra, ajustes | Sonnet | M–G |
| **17** | Diseño (7): temas, diseñador de canción, colores, logos, propiedades de un medio, reglas de pestañas, diseñador de escenario | Sonnet | G (2 sesiones) |
| **18** | Remoto y transmisión (4): control remoto, transmisión, estilos, Pixabay | Sonnet | M |
| **19** | Ventana principal, parte 1: armazón, barra, PREVIEW y LIVE, atajos. Conecta `MenuDialogs` y `FeedbackDialogs` ([plan-mac-fase-3.md](plan-mac-fase-3.md)) | Sonnet | G |
| **20** | Ventana principal, parte 2: grilla de diapositivas, playlist, arrastrar | Sonnet | G |
| **21** | Ventana principal, parte 3: Biblia, medios, audio, recorrido de bienvenida | Sonnet | G |
| **22** | Cosas de Mac: menú global, Cmd, cerrar y salir, una sola copia, soltar desde Finder | Opus | M |
| **23** | Revisión cruzada de toda la fase (hecha el 12/12) | Opus | M |
| **23b** | PDF en la Mac (`IDocumentRenderer` de Mac; lo encontró la 23: ninguna tanda lo tenía). **Hecha el 12/12** con el lector que ya trae macOS (PDFKit, `Platform.Mac/MacPdfRenderer`), sin sumar nada al `.app`: no hizo falta PDFium. Falta verla dibujar en una Mac (sección 7.3) | Opus | M |

- **Orden:** 14 primero; 15 a 21 en fila, **un solo Sonnet por vez**; 22 y 23
  al final.
- **Terminado de cada tanda:** compila sin advertencias en Windows y en Mac;
  cada pantalla tiene una prueba que la dibuja en memoria y guarda la imagen;
  yo comparo cada imagen con la de WPF; ninguna pantalla nueva tiene lógica
  que no esté en su ViewModel.
- **Con Mac:** tu tercera visita (un culto entero de mentira) y los probadores.
- **Riesgo:** medio. Mucho volumen, poca dificultad. El peligro es el detalle
  que se pierde; por eso la comparación imagen por imagen.

**Puerta 4:** el programa entero funciona en Mac, con las faltas avisadas.

### Fase 4 — Empaquetar y publicar la beta de Mac

| Tanda | Objetivo | Modelo | Tam. |
|---|---|---|---|
| **24** | El `.app`, el ícono, el `.dmg`, LibVLC adentro, `release.yml`. **Hecha el 13/12**: ícono `.icns` dibujado con el margen de Mac (`installer/make-icns.ps1`), licencias de VLC 3.0.24 dentro del `.app`, `.dmg` con el enlace a Aplicaciones y trabajos `build-mac` y `publish-mac` en `release.yml`. **Revisada el 13/12**: armó en GitHub (`prueba-mac/24`, corrida 49128521338, ya con el PDFKit de la 23b, que la I1 había dejado afuera): `.dmg` y `.zip` de 106 MB, `.app` de 231 MB, 318 piezas firmadas, 298 complementos de VLC, firma válida al sacarlo del `.dmg`, y abrió en la Mac de GitHub (LibVLC 3.0.24, las 4 Biblias, ventana del operador, sin errores). La revisión hizo que si falla lo de Mac la publicación quede en verde, para que la página igual tome el instalador nuevo de Windows. Falta abrir el `.dmg` en una Mac de verdad (sección 7.3) y mirar si macOS 26 o 27 le pone al ícono un marco gris | Opus | M–G |
| **24b** | yt-dlp para la Mac (nombres, direcciones, permiso de ejecutar; lo que dejaron anotado las tandas 21 y 22: vuelven 🔗, «Descargar para uso local», 💾 y el sonido de YouTube). La 24 no lo hizo: no estaba en su encargo y pide mirar direcciones en internet y probar en una Mac. **Hecha el 13/12** (rama `claude/tanda-24b-mac-yt-dlp-841ca0`, sobre la 24 revisada): `yt-dlp_macos` y deno del chip, confirmados en las páginas oficiales, en la carpeta de datos (no en el `.app`), con permiso de ejecutar y sin cuarentena; ffmpeg de Homebrew si está; vuelven 🔗 (en la Mac baja sin preguntar), «Descargar para uso local», 💾 y la búsqueda de YouTube de Música. Prueba nueva en `desktop-mac.yml` que baja los dos y los corre con `--version`: en verde en la Mac de GitHub (`prueba-mac/24b`, corrida 49134717641: 700 pruebas de Avalonia, yt-dlp y deno bajados y funcionando, y el programa abrió sin errores). Windows no cambia. **Revisada el 17/12** (rama `claude/review-tandas-24b-25-mac-c0d88f`, junto con la 25): sin errores; Windows sigue preguntando como siempre (su `IsAvailable` da todo), los textos nuevos están en `Textos.resx` y el permiso de ejecutar sólo se toca fuera de Windows. Queda por ver en una Mac real que yt-dlp baje un video entero | Opus | M |
| **25** | Actualización desde adentro del programa en Mac. **Hecha el 16/12** (rama `claude/tanda-25-mac-update-eaacde`, sobre la 24b): `UpdatePicker` elige el `-mac-chip-apple.zip` en la Mac y sigue eligiendo el `-setup.exe` por omisión (Windows no cambia). `MacUpdateInstaller` (Core) baja el `.zip` a `actualizacion/` de la carpeta de datos, exige la huella SHA-256 que publica GitHub (campo `digest`), lo abre con `ditto`, comprueba la firma (`codesign --verify --deep --strict`) y que el `.app` diga la versión anunciada; al cerrar, copia la biblioteca y arranca el ayudante `mac-cambiar-app.sh`, que espera que el programa termine, copia el `.app` nuevo entero al lado del viejo, comprueba la firma, cambia uno por otro con dos `mv` y lo abre (si algo falla, deja el viejo y lo abre). Ventana de actualización y botón «⬆ Versión nueva» en Avalonia; vuelven «Buscar actualizaciones…» y «… al abrir» en la Mac. Abierto desde el `.dmg` o Descargas (App Translocation) o sin permiso en Aplicaciones: lo explica y manda a `ecclesiacast.org/mac.html` (**la 26 tiene que crear esa página**) o a la página de descarga. Prueba nueva en `desktop-mac.yml` con dos `.app` de prueba: en verde en la Mac de GitHub (`prueba-mac/25`, corrida 49922579647): el ayudante cambió la 1.0.0 por la 2.0.0 y la nueva abrió; con la firma rota quedó la vieja y se abrió; el programa armado abrió sin errores. Falta probarlo con dos versiones publicadas de verdad en una Mac real. **Revisada el 17/12** (rama `claude/review-tandas-24b-25-mac-c0d88f`): tres arreglos. Un «Cancelar» que llegaba justo cuando terminaba `codesign` dejaba la versión lista y se ponía igual al cerrar; ahora se borra. El ayudante buscaba el programa reabierto con `pgrep -f`, que lee la ruta como patrón (una carpeta «EcclesiaCast (1).app» nunca coincidía); ahora la compara como texto. La prueba de GitHub usa rutas con espacios, como «Application Support» (sin correr todavía en la Mac de GitHub). Bien: la huella SHA-256 es obligatoria, el `.app` viejo no se toca hasta que el nuevo está copiado y firmado, todas las rutas van entre comillas, no aparece sola mientras se proyecta y pregunta antes de cerrar la proyección, los textos están en `Textos.resx`, Windows sigue eligiendo el `-setup.exe`. Para mirar en la Mac real: que macOS 13 o más nuevo no frene el cambio con «Gestión de apps» (Ajustes → Privacidad), y el log `logs/actualizacion-mac.log` | Opus | M |
| **26** | Página: botón según el sistema, guía «Cómo abrirlo en Mac», conteo por sistema. **Hecha el 17/12** (rama `claude/tanda-26-mac-version-678937`): `sitio/mac.html`; `descargar.js` elige `.dmg` o `setup.exe` con enlace al otro (`datos-del-sitio.py` le escribe el `.dmg` más nuevo, y sin ninguno publicado la web no menciona la Mac); eventos `descargar-windows`, `descargar-mac-chip-apple`, `descargar-en-celular-mac` y `guia-abrir-en-mac`. `sitio/` se puso al día con `main` antes de tocarla. Faltan las capturas de «Abrir igualmente», que salen de la Mac real | Sonnet | M |
| **27** | README, guía de uso, privacidad, pendientes, CHANGELOG, textos. **Hecha el 17/12**: README y CONTRIBUTING con las dos versiones, sección «16. EcclesiaCast en Mac» en la guía, «En Mac» en las dos políticas de privacidad (en la web, escondida hasta que haya un `.dmg`). No portó pantallas. Encontró que la Mac no restaura las copias de Windows 1.6 (sección 21) | Haiku | C |
| **28** | Licencias de terceros y «Qué falta en Mac». **Hecha el 17/12** (rama `claude/mac-licenses-missing-features-42140b`, sobre el arreglo de las copias): `THIRD-PARTY-NOTICES.md` (dentro del programa y en `Contents/Resources/licencias`, con `Apache-2.0.txt`), «Licencias de terceros» en «Acerca de», y Ayuda → «Qué falta en Mac», cuya lista vive sólo en `Desktop/MissingOnMac.cs`. Faltan el enlace en el pie de la página (sección 14); el instalador de Windows no se tocó. **Revisada el 17/12** (rama `claude/mac-batch-28-review-b1fd3c`): los avisos contra el publish de osx-arm64 (suma `SkiaSharp-HarfBuzz-avisos.txt` y `dotnet-avisos.txt`, System.Drawing.Common 6.0 y el código de DependencyInjection), la lista suma «En una ventana», ▶ YouTube y 🖼 Imágenes, y las pruebas para la Mac real quedan en [pruebas-mac-beta.md](pruebas-mac-beta.md). La «28» de la fase 5 (panel web) queda después, con el mismo número en su tabla | Sonnet | C |

**Puerta 5:** beta de Mac publicada, con el mismo número que Windows.

### Fase 5 — Igualar Windows y retirar WPF

**Decidido por Alexis el 23/12/2026:** la **1.7.0 de Windows sale con WPF**, la
interfaz de siempre, y **Windows pasa a Avalonia en la 1.8.0**. Por eso lo que
falta en Avalonia se hace pensando en los dos sistemas.

**Tanda 28p (23/12, rama `claude/mac-batch-28p-window-output-a1f5e2`, sobre la
revisión de la 28o):** la salida **«En una ventana»** en Avalonia, para Mac y
Windows (la misma lista, forma, tamaños, lugar recordado y ajuste que WPF; al
arrastrar un borde la forma la cuida Windows como en WPF y en Mac la cuida
macOS), y la **placa de nombre con video corto** en la salida y las vistas, con
su propio reproductor. Salen de `MissingOnMac.cs`. Falta verlo en una Mac real
(puntos 5 y 24 de [pruebas-mac-beta.md](pruebas-mac-beta.md)).

**Tanda 28q (23/12, rama `claude/mac-batch-28q-spelling-c06571`, sobre la
revisión de la 28p):** el **corrector de ortografía** en Avalonia, para Mac y
Windows, en las mismas doce cajas que WPF (es la tanda 31 de la tabla). Lo
decidido y los números están al final.

**Tanda 28r (23/12, rama `claude/mac-batch-28r-web-windows-cb26a4`, sobre la
revisión de la 28q):** el **panel 🌐 Web** y **🖼 Imágenes** en Avalonia cuando
corre en Windows (es la tanda 28 de la tabla), y el proyecto
`Desktop.Windows` para lo que es sólo de Windows. En Mac siguen sin estar. Lo
decidido y las medidas están al final. **Falta verlo en una ventana real.**

**Tanda 28s (23/12, rama `claude/mac-batch-28s-youtube-windows-5af951`, sobre la
revisión de la 28r):** **YouTube en directo**, el navegador de YouTube con su
sesión y las letras por una frase, en Avalonia cuando corre en Windows (es la
tanda 29 de la tabla). En Mac siguen sin estar. Lo decidido y las medidas están
al final. **Falta verlo en una ventana real y con internet.**

**Tanda 28t (24/12, rama `claude/mac-batch-28t-windows-parts-a61b28`, sobre la
revisión de la 28s):** en Avalonia cuando corre en Windows, **PowerPoint**, lo
que suena y las teclas, la **captura de ventanas**, **seguir la canción**,
miniaturas, volumen y parlante (es la tanda 30 de la tabla). Al final está lo
decidido y **la lista de lo que todavía falta en Windows**. **Falta verlo en una
ventana real.**

| Tanda | Objetivo | Modelo | Tam. |
|---|---|---|---|
| **28** | Panel web en la interfaz nueva de Windows (WebView2 dibujando en una imagen). **Hecha el 23/12 como tanda 28r** | Opus | **G** |
| **29** | YouTube, navegador de YouTube y búsqueda de musica.com en la interfaz nueva de Windows. **Hecha el 23/12 como tanda 28s** | Opus | M |
| **30** | Conectar lo de Windows: captura de ventanas, lo que suena, teclas, miniaturas, seguir la canción. **Hecha el 24/12 como tanda 28t** | Sonnet | M |
| **31** | Corrector de ortografía con Hunspell, para los dos sistemas. **Hecha el 23/12 como tanda 28q** | Opus | M |
| **32** | Medir el rendimiento de las dos interfaces en tu notebook | Sonnet | C |
| **33** | Instalador con las dos interfaces y un acceso «interfaz anterior» de respaldo. **Hecha el 25/12, sin instalarlo en ninguna PC**: [instalador-1.8.0.md](instalador-1.8.0.md) | Opus | C |
| **34** | Borrar el proyecto WPF, una versión después. El instalador que lo retira ya está preparado (`/DInterfaces=nueva`); no borrar `installer/archivos-interfaz-anterior.txt` | Haiku | C |

- **Terminado:** lista de igualdad completa (cada función de la 1.4.0 marcada
  «igual» o «mejor»); el video no rinde peor (ni 10 % más de procesador ni más
  cuadros perdidos); y **dos domingos tuyos en la iglesia** con la interfaz
  nueva sin volver a la vieja.
- **Riesgo:** alto en la 28: es la única pieza donde hoy WPF tiene algo que
  Avalonia no trae hecho. Plan B en la sección 16.

**Puerta 6:** Windows pasa a la interfaz nueva. La vieja queda una versión más
como respaldo y después se borra.

### Fase 6 — Lo que quedó afuera en Mac

Sin orden fijo: se ordena por lo que más pidan. Cada una es una o dos
sesiones de Opus y una visita tuya a la Mac.

| Función | Camino | Tam. |
|---|---|---|
| YouTube en vivo y panel web | WebKit de Mac en una ventana pegada a la salida | G |
| PowerPoint | Pedirle el PDF a Keynote o a PowerPoint de Mac | M |
| Capturar otra ventana | ScreenCaptureKit, con un ayudante nativo chico | G |
| Control de Spotify | AppleScript | M |
| Seguir la canción | Entrada de sonido de Mac + Whisper | G |
| Versión para Mac con Intel | Segunda descarga; necesita un probador con Intel | C |

## 7. Pruebas

### 7.1 Pruebas automáticas en Mac, dentro de GitHub

- **Qué Mac hay** (verificado el 15/11): con chip Apple, `macos-15` y
  `macos-26` (3 núcleos, 7 GB); con Intel, `macos-15-intel` y
  `macos-26-intel`. Para proyectos públicos son **gratis y sin límite**. (En
  un proyecto privado costarían 0,062 dólares por minuto.)
- **Qué se corre:** en cada cambio, compilar y las pruebas de `Core` y `Data`
  en Windows y en `macos-15` (chip Apple). Desde la fase 1, también las de
  ViewModels. Desde la fase 2, el banco de render de Avalonia en los dos.
- **Intel:** no se corre en cada cambio. Cuando exista la versión Intel, una
  corrida en `macos-15-intel` antes de cada publicación.
- **Qué versión de macOS:** `macos-15`, la más vieja que vamos a aceptar. Si
  funciona ahí, funciona en las más nuevas.

### 7.2 Que la letra proyectada se vea igual

El motor que mide y dibuja el texto es distinto en WPF y en Avalonia. Una
letra unos pixeles más ancha hace que un renglón corte en otra palabra.

**Cómo se compara.** Un juego fijo de unas 60 diapositivas de referencia
(`tests/casos-de-render/`): renglones cortos y largos, dos versiones de
Biblia, franjas, contorno, sombra, fondo desenfocado, mayúsculas, acentos y
eñes, cuenta regresiva, anuncio, logo, escenario. Cada una en 3 temas.

- **Banco de WPF** (proyecto `WinExe`, sin consola y sin mostrar ventana):
  dibuja cada caso a 1920×1080, guarda la imagen y un archivo con los datos
  (tamaño de letra elegido, dónde cortó cada renglón, rectángulo del texto).
- **Banco de Avalonia** (`Avalonia.Headless`, dentro de las pruebas, sin
  ventana): lo mismo. Corre en tu PC y en GitHub, en Windows y en Mac.
- **Comparador:** lee los dos juegos y arma un informe con las imágenes lado a
  lado para las que no pasan.

**Criterio de «igual»:**

| Qué | Tolerancia |
|---|---|
| Cantidad de renglones y palabra donde corta cada uno | **Idéntico** en todos los casos |
| Tamaño de letra elegido | Diferencia de 2 % como mucho |
| Posición y tamaño del bloque de texto | Hasta 1 % de la pantalla (unos 19 pixeles) |
| Contorno, sombra, franjas | A la vista (reviso yo las imágenes) y diferencia promedio de color menor a 3 % en la zona del texto |
| Fondo desenfocado y fundidos | A la vista; no se exige pixel por pixel |

Entre Windows y Mac **con la interfaz nueva**, usando una fuente que viene con
el programa: los mismos cortes y el mismo tamaño, exactos.

**Si no llega a «idéntico»:** el ajuste pasa a medir con el motor nuevo en las
dos interfaces (es la misma fórmula, sección 5.1), y a las canciones donde
cambie el corte se les avisa una vez al abrirlas.

### 7.3 Lo que sólo se prueba en una Mac real

Juntado en la tanda 23 (12/12/2026) de las notas «Sin comprobar en una Mac» de
[plan-mac-fase-3.md](plan-mac-fase-3.md), de la guía y de esta sección. Está
ordenado como **un culto entero de mentira** (la tercera visita): se sigue de
arriba abajo y se anota al lado de cada punto «bien», «mal» (con foto del
celular) o «no se pudo». Al 23/12/2026 no hubo ninguna visita: en una Mac real
no se probó ni se instaló nada, sólo hubo corridas en las Mac de GitHub. Lo de
la salida y el proyector está en [pruebas-mac-2.md](pruebas-mac-2.md) y también
hay que probarlo.

**1. Abrir el programa (sin proyector)**

1. El aviso de «Abrir igualmente» la primera vez.
2. La primera vez sale «Acerca de» sola, una vez; después el recorrido de
   bienvenida.
3. El recorrido: la luz se desliza de una parte a otra; **detrás de la tarjeta
   la ventana se ve borrosa y oscura** (en la foto en memoria sale sólo
   oscura: confirmar que en la Mac se desenfoca); los pasos de los menús de
   arriba (03, 04, 05 y 08) muestran la tarjeta sola; se saltean YouTube, web,
   imágenes de internet y otra ventana.
4. Ayuda → «Tutoriales»: las ventanas que abre un tutorial quedan a la derecha
   de la principal y el marco titila.
5. El menú arriba de la pantalla: todas las filas, con sus atajos y tildes;
   cómo se ve «⌘1»; que **no** estén «Buscar actualizaciones…», «Buscar
   actualizaciones al abrir» ni «Seguir la canción»; que diga «Modo de bajo
   rendimiento» (sin «PC»).
6. Con el programa abierto, abrir otra copia desde la terminal: trae al frente
   la primera (desde macOS 14 puede que la Mac no deje: entonces tiene que
   avisar que ya está abierto).

**2. Preparar el culto (sin proyector)**

1. Canciones: «➕ Agregar → Buscar en internet…» por nombre (no por frase);
   «Traer de otro programa…» con ProPresenter (la Mac pide permiso para
   Documentos: aceptar) y con archivos de Holyrics.
2. Biblia: buscar «juan 3 16», ⌘ + clic suma una segunda versión.
3. Playlist: arrastrar canciones, versículos y medios; cambiar el orden
   arrastrando; ⌘ + borrar saca la fila elegida.
4. Diapositivas: arrastrar para cambiar el orden; buscar en la letra con ⌘G
   (siguiente) y ⇧⌘G (anterior); ⇧⌘Z rehace; ⌘ + rueda cambia el tamaño.
5. Medios: soltar imágenes y videos **desde el Finder** sobre la barra (se
   marca el borde) y audios sobre la lista de Música; ⌘ + borrar quita una
   tarjeta y un audio; ⌘ + rueda cambia el tamaño de las tarjetas.
6. Sumar un **PDF** (tanda 23b) de anuncios de varias páginas, uno con una
   página acostada y uno con fotos: pregunta en qué pestaña van, entra cada
   página como imagen, se ven nítidas en el proyector, derechas (ni giradas
   ni espejadas) y con los colores de Vista Previa. Mirar cuánto tarda uno de
   20 páginas (en Windows, unos segundos) y que la ventana no se congele
   mientras tanto. Clic derecho en una página → «Volver a importar en alta
   calidad…». Un PDF con contraseña: avisa que hay que guardarlo sin ella.
   Una presentación `.pptx`: avisa enseguida que hay que pasarla a PDF.
   Un PDF con algo **escrito encima en Vista Previa** (un cuadro de texto):
   tiene que salir en la imagen, como sale en Windows. Con CoreGraphics no
   salía (probado el 13/12 en la Mac de GitHub); por eso dibuja PDFKit.
   Si algo de esto sale mal, la otra salida es PDFium en la tanda 24.
   (La prueba `MacPdfRendererTests` dibuja un PDF de cuatro páginas en la Mac
   de GitHub cuando se corre `desktop-mac.yml`: mirar que haya pasado.)
7. Temas y diseñador de canciones: mover la caja con las flechas; con ⌘ va de
   a poco. Diseñador del escenario: ⌘ + borrar quita un recuadro.
8. Mirar con los ojos: los signos de los botones (🗑 ✏ 🎵 📖 🎞 y los demás)
   salen de un solo color, no como emoji de Apple; la letra de la interfaz se
   lee bien; las ayudas (tooltips) aparecen y se quedan mientras el mouse está
   encima.

**3. Conectar el proyector**

1. Como pantalla separada (extendido): la salida tapa la barra de menú y el
   Dock de esa pantalla; no se va al cambiar de escritorio (Spaces).
2. En espejo: la salida tapa al operador y Esc vuelve.
3. Desenchufar y volver a enchufar con la salida prendida: se apaga prolijo y
   avisa; al volver, se puede proyectar de nuevo.
4. Pantalla Retina de la Mac junto a un proyector común: la letra del
   proyector se ve del tamaño correcto.

**4. El culto (unas dos horas, con la Mac enchufada)**

1. F1 a F4 con y sin Fn; ⌘1 a ⌘4 (Black, Clear, Logo, Sin fondo). Que ⌘1 o ⌘K
   no se hagan dos veces (por el menú de arriba y por la ventana).
2. Video de fondo de 1080p y de 4K: anda suave y el procesador no se dispara.
3. Sonido por HDMI. El volumen de debajo del LIVE con un video y la música de
   la pestaña Música sonando a la vez: los dos bajan parejo.
4. Con otro programa adelante (un navegador) la salida no se frena.
5. Dejar la Mac sin tocar más de lo que tarda en apagar la pantalla: no se
   duerme mientras la salida está prendida.
6. El celular: la primera vez la Mac pregunta si deja recibir conexiones
   («Permitir»); con el firewall prendido, el celular entra con el código o
   con «el nombre de la Mac». La salida para OBS en otra computadora.

**5. Cerrar**

1. Con la ventana minimizada, un clic en el ícono del Dock la vuelve a mostrar.
2. ⌘Q y «Salir» del Dock preguntan como la ✕ de la ventana.
3. Archivo → «Restaurar desde una copia…»: el programa se cierra y se vuelve a
   abrir solo (la copia nueva espera 1,5 segundos a que se suelte la traba).
4. Apagar la Mac con el programa abierto: no frena el apagado ni pregunta.

**6. Lo que no se prueba porque todavía no está en la Mac** (no se anota como
falla): YouTube directo y su navegador, bajar de YouTube y la música de
YouTube, el panel web, otra ventana, Spotify y las teclas multimedia, seguir la
canción, ponerse al día solo y las presentaciones de
PowerPoint sin pasar a PDF. Las cookies de YouTube
y el contador anónimo de uso se deciden en la fase 4.

### 7.4 Probadores

- **Quiénes:** de 3 a 5 personas de las que la piden en Instagram y TikTok,
  que proyecten en su iglesia con una Mac. Mejor con Mac distintas (una M1
  básica, una más nueva; después alguna Intel).
- **Cómo se consiguen:** una historia y un video corto: «¿Proyectás con Mac en
  tu iglesia? Buscamos 5 personas para probar EcclesiaCast antes que nadie».
  Se anotan en un formulario (qué Mac, qué macOS, qué programa usan hoy).
- **Qué reciben:** una página (`sitio/probar-en-mac.html`) con cuatro pasos y
  capturas: bajar, arrastrar a Aplicaciones, «Abrir igualmente», conectar el
  proyector como pantalla separada. Y una lista corta de qué probar.
- **Cómo cuentan las fallas:** la ventana **Comentarios** del programa (ya
  existe, manda a un formulario de Google), que en Mac agrega sola el modelo,
  el chip, la versión de macOS y la del programa. Y en **Ayuda → «Abrir la
  carpeta de registros»** para adjuntar el registro.
- **Regla:** una falla que no se puede repetir con el registro no se arregla a
  ciegas; se le pide a esa persona un video del celular.

## 8. Empaquetado y distribución

- **Formato: `.dmg`** (una ventana donde se arrastra EcclesiaCast a
  Aplicaciones). Es lo que espera cualquier persona con Mac. Un `.pkg` sin
  firma es más difícil de habilitar; un `.zip` suelto deja el programa en
  Descargas, donde macOS lo corre desde una carpeta escondida y no se puede
  actualizar.
- **Dos descargas, no una universal:** «Mac con chip Apple» (primero) y «Mac
  con Intel» (después, si aparece quien la pruebe). Una universal pesa el
  doble y .NET no la arma sola.
- **Todo adentro** (self-contained): .NET, Avalonia y LibVLC van dentro del
  `.app`. No se instala nada más. Tamaño estimado: 110 a 150 MB (el instalador
  de Windows pesa 142). Las 4 Biblias incluidas (5 MB) van adentro; los fondos
  (22 MB) también.
- **Ícono `.icns`:** se genera del mismo dibujo que el `.ico`, con un paso
  nuevo junto a `installer/make-icon.ps1`. Hay que mirar que el dibujo quede
  bien en el «cuadrado redondeado» de Mac.
- **Identificador del paquete:** `org.ecclesiacast.app`. No se cambia nunca
  más: macOS ata a él los permisos y las preferencias.
- **Versión mínima:** macOS 15 (Sequoia). La marca .NET 10 (verificado: macOS
  15, 26 y 27; el 14 quedó sin soporte en septiembre de 2026).
- **`release.yml`:** un trabajo nuevo en `macos-15`: pruebas, publicar para
  `osx-arm64`, armar el `.app`, firma local sin cuenta (sección 9), crear el
  `.dmg` y un `.zip` para la actualización, y subirlos a la misma publicación
  que el instalador de Windows. Nombres:
  `EcclesiaCast-X.Y.Z-mac-chip-apple.dmg` y `…-mac-chip-apple.zip`.
- **Página web:**
  - El botón Descargar cambia según el sistema del visitante: «Descargar para
    Windows» o «Descargar para Mac (beta)». Siempre con un enlace chico al
    otro sistema.
  - El navegador **no puede saber** si una Mac es chip Apple o Intel. Mientras
    exista una sola, el botón va directo; cuando haya dos, se muestran las dos
    con «¿Cuál es la mía? Menú  → Acerca de esta Mac».
  - Desde el celular (70 % de las visitas) no se sabe qué computadora tiene:
    se muestran los dos sistemas.
  - Guía nueva `sitio/abrir-en-mac.html`, con capturas del «Abrir igualmente».
  - Requisitos: «macOS 15 o más nuevo, Mac con chip Apple (2020 en adelante)».
  - Una tabla honesta de qué no tiene todavía la versión de Mac.
- **GoatCounter:** el clic de hoy se llama `descargar`. Pasa a
  `descargar-windows` y `descargar-mac-chip-apple` (después
  `descargar-mac-intel`), más `guia-abrir-en-mac`. Se anota en la memoria de
  métricas que desde ese día el total es la suma.

## 9. Firma y notarización de Apple

**Decisión de Alexis (15/11): no pagar.** El plan queda armado sin firma.
Esto es lo que significa, para que sea a conciencia:

- **Qué cuesta la cuenta** (verificado en la página de Apple el 15/11): 99
  dólares por año. Hay exención sólo para organizaciones sin fines de lucro,
  escuelas y gobiernos con personería; **no para personas**. No pude confirmar
  si alguien de Argentina puede anotarse como persona (Apple no publica la
  lista de países).
- **Qué pasa sin firma:** la primera vez que alguien abre el programa bajado
  de internet, macOS dice que no lo puede verificar y **no lo abre**. Hay que
  ir a **Configuración del Sistema → Privacidad y seguridad**, bajar, y tocar
  **«Abrir igualmente»** (así lo escribe Apple en español); después confirmar
  con **«Abrir»** y la clave de la Mac. Es una sola vez. El truco viejo de
  clic derecho → Abrir no figura más en la ayuda de Apple; la guía no lo usa.
- **Qué hacemos igual:** una **firma local** (*ad-hoc*: gratis, sin cuenta,
  la hace GitHub al armar el paquete). No evita el aviso, pero las Mac con
  chip Apple se niegan a ejecutar algo que no tenga al menos eso.
- **Tres consecuencias de no pagar:**
  1. **La actualización desde adentro importa mucho más** (sección 10): lo que
     baja el propio programa no pasa por el aviso; lo que se baja con el
     navegador sí, cada vez.
  2. **Los permisos se vuelven a pedir en cada versión.** macOS recuerda los
     permisos (micrófono, grabación de pantalla) atados a la firma; con firma
     local cada versión es «otro programa». No afecta a la primera versión
     (no usa ninguno), pero sí a capturar ventanas y seguir la canción.
  3. **El firewall de macOS**, si alguien lo tiene prendido (viene apagado),
     puede volver a preguntar después de cada actualización.
- **Riesgo que no manejamos:** Apple complica el «Abrir igualmente» un poco
  más cada año. Si un día lo saca, sin cuenta no hay versión de Mac. Señal
  para volver a pensarlo: que los probadores no logren abrirlo con la guía.
- **Si algún día se paga**, esto es lo que hay que hacer (queda escrito para
  no investigar de nuevo): certificado «Developer ID Application»; firmar con
  «hardened runtime» todas las librerías de adentro, **incluidas las de
  LibVLC**; permisos (*entitlements*) que necesita .NET:
  `com.apple.security.cs.allow-jit` y, si LibVLC queda sin firmar con el mismo
  certificado, `com.apple.security.cs.disable-library-validation`; más
  `com.apple.security.device.audio-input` para el micrófono; enviar a
  notarizar desde GitHub (`notarytool`) y «abrochar» el resultado al `.dmg`
  (`stapler`). Una sesión de Opus.

## 10. Actualización automática

Hoy: busca en GitHub, baja `EcclesiaCast-X.Y.Z-setup.exe` y lo ejecuta. La
búsqueda y la elección (`Core/Updates`) sirven igual. Cambia el final:

- **Qué archivo elige:** `UpdatePicker` aprende a elegir por sistema: el
  `-setup.exe` en Windows, el `-mac-chip-apple.zip` en Mac.
- **Beta de Mac, primera entrega:** avisa que hay versión nueva y el botón
  abre la página de descarga. Simple y seguro.
- **Beta de Mac, segunda entrega (tanda 25):** se actualiza solo. Baja el
  `.zip`, comprueba que esté entero (la huella SHA-256 que publica GitHub), lo
  descomprime al lado, y al cerrar un ayudante chico cambia el `.app` viejo
  por el nuevo y lo vuelve a abrir. No pide «Abrir igualmente» otra vez.
- **Casos que tiene que manejar:** el programa abierto desde Descargas o desde
  el `.dmg` sin copiarlo a Aplicaciones (macOS lo corre desde una carpeta de
  sólo lectura: ahí no se puede cambiar; se explica y se manda a la guía);
  falta de permiso para escribir en Aplicaciones; quedarse sin luz en el medio
  (el viejo no se borra hasta que el nuevo esté completo).
- **Como en Windows:** nunca actualiza mientras se proyecta, y se puede saltear
  una versión.
- **No se usa Sparkle** (el actualizador típico de Mac): pide firma propia y
  una pieza nativa más, y lo nuestro es poco código que ya está a medias.

## 11. Datos y rutas

- **Carpeta de datos:** `~/Library/Application Support/EcclesiaCast` (base,
  registros, Biblias, documentos, modelos, herramientas). Sale de la misma
  línea de hoy. `YtDlp.ToolsFolder` y `SpeechEar` arman su ruta aparte: pasan
  todos por `IPlatformPaths`.
- **Videos bajados:** `~/Movies/EcclesiaCast`.
- **Lo que viene con el programa** (Biblias, fondos): hoy se busca al lado del
  `.exe`; en Mac está en `EcclesiaCast.app/Contents/Resources`.
- **La variable `ECCLESIACAST_DATA_DIR`** (para pruebas) sigue funcionando.
- **Copias de seguridad:** es el archivo de la base (SQLite), que es igual en
  los dos sistemas. Una copia hecha en Windows **se restaura en Mac y al
  revés**: canciones, Biblias, temas, playlists y ajustes pasan enteros.
  (Desde la 1.6 el `.ecbackup` de Windows es un zip con la base y los
  archivos; la Mac lo restaura entero desde el 17/12 y, desde la tanda 28o,
  guarda, suma y restaura en parte como Windows, ver sección 21.)
- **Lo que no pasa solo: los medios.** La base guarda la ruta completa de cada
  video, imagen y audio (`C:\Users\…`), y esos archivos no están dentro de la
  copia. Para eso:
  1. Un ayudante de rutas en Core que entienda `\` y `/` y compare sin
     distinguir mayúsculas.
  2. Lo que vive dentro de la carpeta de datos (páginas de PDF, fondos
     incluidos) se guarda con ruta relativa, así viaja.
  3. Pantalla **«Medios que no se encuentran»**: al abrir una biblioteca
     traída de otra computadora, ofrece elegir la carpeta donde están ahora y
     los vuelve a enlazar por nombre.
  4. Más adelante, si lo piden: «Exportar la biblioteca completa», con los
     medios adentro.
- **Paquetes `.ecbiblias`:** son un archivo común; pasan de un sistema al otro
  sin cambios. Se agrega una prueba en Mac.
- **Mayúsculas:** el disco de Mac, como el de Windows, no distingue mayúsculas
  salvo que alguien lo haya formateado distinto. El código nuevo no depende de
  eso.
- **Fuentes.** Hay que resolver tres cosas:
  1. **Los temas de fábrica usan «Segoe UI», que no existe en Mac.** Se
     incluye en el programa **Selawik**, la fuente libre que Microsoft hizo con
     las mismas medidas que Segoe UI (licencia OFL). Donde un tema dice
     «Segoe UI» y no está, se usa Selawik: mismos cortes de renglón.
  2. **Fuentes de EcclesiaCast:** incluir un juego chico de fuentes libres
     (Selawik, Anton, y dos o tres más para títulos) que estén **en los dos
     sistemas**, y marcarlas en la lista. Un tema hecho con ésas se ve igual
     en cualquier computadora.
  3. **Tabla de reemplazos** para las de Windows que Mac no trae (Calibri →
     Carlito, que tiene sus medidas; Consolas y Cascadia → Menlo). Arial,
     Impact, Verdana, Tahoma, Georgia y Times New Roman sí vienen en Mac. Si un
     tema usa una fuente que no está, el editor lo dice.

## 12. Funciones que cambian o faltan en Mac, y cómo se avisa

**Regla de honestidad:** nada falla callado, nada se promete. Tres lugares:

1. **En la página:** una tabla «Qué tiene la versión de Mac» al lado del botón
   de descarga, con ✔, «todavía no» y «distinto».
2. **En el programa:** lo que no existe en Mac **no aparece en los menús**. Lo
   que está a medias aparece con una explicación corta y qué hacer en cambio.
3. **En Ayuda → «Qué falta en Mac»:** la misma tabla, con la versión.

| Función | En Mac | Qué ve la persona |
|---|---|---|
| PowerPoint | No se puede manejar PowerPoint como en Windows | Al elegir un `.pptx`: «En Mac hay que pasarlo a PDF: en PowerPoint o Keynote, Archivo → Exportar → PDF, y cargá ese archivo» |
| PDF | Funciona (tanda 23b): las páginas las dibuja el lector de PDF que trae la Mac (PDFKit, el de Vista Previa) | Nada distinto. Un PDF con contraseña para abrirlo pide guardarlo sin ella desde Vista Previa |
| Capturar otra ventana | Todavía no | No aparece. Cuando esté: pide el permiso de «Grabación de pantalla» y se explica con capturas |
| Panel web 🌐 y 🖼 Imágenes | Todavía no | No aparecen |
| Salida «En una ventana» (Discord, una sola pantalla) | Hecha en la tanda 28p, sin probar en una Mac real | Nada distinto |
| YouTube | Sólo descargado | Pegar el link y «Descargar para uso local» funcionan igual; «Reproducir directo» y el botón ▶ YouTube (buscar e iniciar sesión) no aparecen |
| yt-dlp y deno | Se bajan solos, en su versión de Mac | Nada distinto |
| ffmpeg (GIF animados, copias livianas, YouTube a 1080p) | Se usa si la Mac lo tiene (Homebrew); el programa no lo instala. En Windows, desde la 1.7.0, lo baja «Activar 1080p» | Si no está: el GIF queda fijo y se explica; YouTube no baja a 1080p |
| Buscador de letras | Búsqueda simple y LRCLIB | La búsqueda «por una frase» no aparece |
| Teclas multimedia y Spotify | Todavía no | La pestaña no aparece |
| Seguir la canción | Todavía no | No aparece |
| Corrector de ortografía | Hecho en la tanda 28q, con el diccionario dentro del programa; sin probar en una Mac real | Acepta «tenés» y «podés», que el de Windows marca |
| Importar de ProPresenter | Funciona; busca en las carpetas de Mac | Nada distinto (importante: ProPresenter se usa mucho en Mac) |
| Importar de EasyWorship | EasyWorship no existe en Mac | «Copiá la carpeta desde la PC con Windows y elegila acá» |
| Barra de título oscura | La maneja macOS | Nada |
| Modo PC de bajo rendimiento | Sólo desde Ajustes | Nada |
| Sonido y micrófono | El sonido del video sale por la salida elegida en macOS. El micrófono no se usa todavía | Nada |
| Atajos | Cmd en vez de Ctrl; F1–F4 y además ⌘1–⌘4; ⌘ + borrar quita (Supr con fn); ⌘G y ⇧⌘G buscan en la letra; ⇧⌘Z rehace; ⌘, Ajustes y ⌘Q salir, en el menú de arriba (hecho en la 22) | Los textos, las ayudas y los tutoriales dicen el atajo de cada sistema |

## 13. Cosas propias de macOS que se escapan fácil

| Tema | Qué pasa | Qué hacemos |
|---|---|---|
| **Pantalla completa** | La pantalla completa «de Mac» crea un escritorio aparte, con animación, y se sale sola al cambiar de programa | **No se usa.** Ventana sin borde del tamaño exacto de la pantalla, puesta por encima de la barra de menú y el Dock (nivel de ventana, llamada nativa) |
| **Spaces** (varios escritorios) | Al cambiar de escritorio, una ventana común desaparece | La salida se marca para estar en todos los escritorios y quedarse quieta |
| **Barra de menú en el segundo monitor** | Con «Las pantallas tienen Spaces separados» (viene prendido) cada pantalla tiene barra | El nivel de la ventana la tapa. Punto P2 del prototipo |
| **Proyector en espejo** | macOS informa una sola pantalla | Igual que con un solo monitor: la salida tapa al operador y Esc vuelve. La guía recomienda «pantalla separada» y muestra dónde se cambia |
| **Enchufar y desenchufar** | La lista de pantallas cambia en caliente | Se escucha el aviso del sistema: si se va la pantalla de salida, se cierra prolijo y se avisa; al volver, se ofrece proyectar de nuevo |
| **Retina** | Una Mac trabaja en «puntos», no en pixeles, y cada pantalla tiene su escala | `DisplayInfo` hoy guarda pixeles: se le agrega la escala. La diapositiva se dibuja siempre a 1920×1080 virtual y se escala |
| **F1 a F4** | En las notebooks Mac son brillo y Mission Control; piden Fn | Se suman **⌘1 a ⌘4**. F1–F4 siguen funcionando para quien los tenga libres |
| **Ctrl o Cmd** | En Mac todo es con ⌘ | Los atajos se definen una vez como «tecla de comando»: Ctrl en Windows, ⌘ en Mac. Ctrl+, pasa a ⌘, (que en Mac es justo el de Ajustes) |
| **Menú global** | El menú va arriba de la pantalla, no en la ventana | El mismo menú se muestra arriba en Mac y en la ventana en Windows. «Acerca de», «Ajustes…» y «Salir» van donde Mac los espera |
| **Cerrar no es salir** | En Mac muchos programas siguen abiertos sin ventana | Para un programa de proyección es peligroso: **cerrar la ventana principal sale** (con la pregunta de siempre si está proyectando). ⌘Q, igual |
| **Una sola copia abierta** | Hoy Windows no lo impide | Un archivo de traba en la carpeta de datos, para los dos sistemas: si ya hay una abierta, la trae al frente |
| **Firewall** | Viene apagado. Prendido, pregunta si se permiten conexiones entrantes | La guía muestra el cartel y qué tocar. Sin firma puede volver a preguntar en cada versión |
| **Permiso de «Red local»** | Verificado en la nota técnica de Apple (TN3179): **recibir** conexiones **no lo pide**; lo pide iniciar conexiones hacia la red. El programa sólo recibe (celular, OBS) | No debería aparecer. Se confirma en el prototipo (P5) |
| **App Nap** | macOS frena los programas que no están adelante | Se le avisa que hay una actividad en curso mientras se proyecta |
| **Que no se duerma** | Un culto de dos horas sin tocar la Mac apaga la pantalla | Mientras la salida está prendida se le pide al sistema que no duerma (`caffeinate`, viene con macOS) |
| **Versión mínima** | .NET 10: macOS 15. Avalonia 12: prueba a fondo en macOS 26, «mejor esfuerzo» en 14 y 15 | Mínimo macOS 15. Se prueba en 15 (GitHub) y en lo que tenga la Mac prestada |
| **Rosetta** | Apple la está retirando | No se depende de ella: la versión de chip Apple es nativa |
| **Tamaño** | Ver sección 8 | 110–150 MB |
| **Arrastrar desde Finder** | Funciona distinto por dentro | Avalonia lo trae; se prueba en la Mac real |
| **Fuentes de la interfaz** | Segoe UI y Cascadia no existen | La interfaz usa la fuente del sistema de cada uno (Segoe UI en Windows, San Francisco en Mac). Lo proyectado, sección 11 |
| **Emojis de los botones** | Los de Windows y los de Apple son dibujos distintos, con otro tamaño | En la fase 3 se revisan uno por uno. Si descuadran, se cambian por íconos dibujados, iguales en los dos |
| **Sombras y desenfoque** | Avalonia tiene los dos (como WPF, uno por elemento) | El contorno de la letra hoy es una sombra «halo»: lo cubre el banco. Plan B: dibujar el contorno como trazo |
| **Animaciones** | Las 65 están en código, con la forma de WPF | Ayudante único (sección 5.1) |
| **Triggers** (439) | Avalonia no tiene; usa estilos con selectores | Guía de traducción con ejemplos (tanda 14) |
| **Plantillas** (160) | Se escriben distinto | Se parte del tema Fluent de Avalonia y se reescriben las propias |
| **DataGrid** | No se usa | Nada |
| **«Oculto pero ocupando lugar»** | Avalonia sólo tiene visible o no visible | Donde importa, se usa transparente y sin clics |
| **Tooltips de 30 segundos** | En WPF hubo que alargarlos | En Avalonia quedan mientras el mouse esté encima |
| **Carpetas protegidas** | macOS pregunta antes de dejar leer Documentos, Escritorio y Descargas | Aparece al importar de ProPresenter. La guía lo muestra |

## 14. Licencias

EcclesiaCast es GPL-3.0. Lo que se suma:

| Pieza | Licencia | ¿Compatible? |
|---|---|---|
| Avalonia, Avalonia.Controls.WebView, Avalonia.Headless | MIT | Sí |
| SkiaSharp, HarfBuzz (vienen con Avalonia) | MIT | Sí |
| LibVLC y LibVLCSharp | LGPL-2.1 o posterior; algunos complementos de VLC, GPL-2 o posterior | Sí |
| PDFium | BSD y Apache 2.0 | Sí |
| Hunspell (WeCantSpell.Hunspell, para .NET) y diccionario de español de LibreOffice | MPL 1.1, GPL 2 o posterior o LGPL 2.1 o posterior; el diccionario, GPL 3, LGPL 3 o MPL 1.1, o posteriores | Sí, los dos por la GPL |
| Selawik, Anton, Carlito | OFL (fuentes libres) | Sí; hay que incluir su licencia |
| WebKit de macOS, WebView2 de Windows | Son del sistema | No se distribuyen |
| yt-dlp, deno | Los baja el programa; no se distribuyen | — |

Qué hay que hacer:

- **Hoy no existe un archivo de avisos de terceros.** Crear
  `THIRD-PARTY-NOTICES.md` con cada pieza, su licencia y dónde está su código.
  Va en el repositorio, dentro del instalador y dentro del `.app`.
- **En el programa:** «Acerca de» → «Licencias de terceros» lo muestra.
- **En la página:** en el pie, «Software libre (GPL-3.0). Usa Avalonia, LibVLC
  y otras piezas libres», con enlace al archivo y al código.
- **LibVLC en Mac:** dentro del `.app` va el texto de la LGPL y de dónde
  salieron las librerías (qué versión de VLC).
- **Apple:** la GPL no se lleva con la tienda de Apple (Mac App Store). No nos
  afecta: se distribuye desde la página.

## 15. Documentación

| Archivo | Qué cambia | Cuándo |
|---|---|---|
| `README.md` | Windows y Mac; cómo compilar para cada uno; estado «beta» de Mac | Fase 4 |
| `docs/guia-de-uso.md` | Atajos de los dos sistemas; sección «En Mac» (instalar, abrir, conectar el proyector, qué falta) | Fase 4 |
| `docs/privacidad.md` y `sitio/privacidad.html` | La carpeta de datos en Mac; que en Mac no se usa micrófono ni grabación de pantalla (hasta que existan) | Fase 4 |
| `docs/pendientes.md` | §4: enlace a este plan y estado. Cada puerta, una línea | Desde ya |
| `CHANGELOG.md` | Cada tanda anota su línea en «Sin publicar». Lo que no cambia nada para quien usa el programa (fase 1) va como una sola línea al final | Siempre |
| `CONTRIBUTING.md` | La estructura nueva; la regla de que `Presentation` no conoce pantallas | Fase 1 |
| `docs/plan-mac-traduccion.md` | Guía WPF → Avalonia para Sonnet, con ejemplos del propio código | Tanda 14 |
| `docs/pruebas-mac-N.md` | La lista de cada visita tuya a la Mac | Antes de cada visita |
| `sitio/abrir-en-mac.html`, `sitio/probar-en-mac.html` | Guías con capturas | Fases 3 y 4 |
| `THIRD-PARTY-NOTICES.md` | Nuevo | Fase 4 |

## 16. Riesgos y plan B

| Pieza | Riesgo | Plan B | Plan C |
|---|---|---|---|
| **Video** | El paquete oficial de LibVLC para Mac no trae chip Apple (no pude confirmarlo) | Tomar las librerías del VLC oficial para chip Apple al armar el paquete | Otro reproductor para Mac (el del sistema, con un ayudante nativo) |
| **Video** | Copiar cada cuadro a una imagen rinde mal en Mac | Bajar a 720p como hoy en «bajo rendimiento»; pintar directo en la tarjeta de video | — |
| **Ventana de salida** | No tapa la barra de menú o el Dock, o roba el foco | Subir el nivel de la ventana con llamada nativa | Pantalla completa propia de macOS, aceptando la animación |
| **Letra** | Los renglones cortan distinto que en WPF | Medir con el motor nuevo en las dos interfaces | Aceptar diferencias y avisar por canción |
| **Web en Windows** (tanda 28) | El control de web de Avalonia no dibuja en una imagen, y hoy el panel web depende de eso | Armarlo con las piezas de WebView2 y la captura que ya tenemos en `WindowCapture` | Dejar el panel web como ventana nativa (se pierde escalarlo y cubrirlo); o **no retirar WPF** hasta resolverlo. **Resuelto con el plan B en la tanda 28r** (medidas al final); falta verlo en una ventana real |
| **Rendimiento en Windows** | La interfaz nueva rinde peor en tu notebook | Medir temprano (tanda 32 se puede adelantar a la fase 2) | No retirar WPF |
| **Sin firma** | Apple cierra el «Abrir igualmente» | Pagar los 99 dólares | Pausar la versión de Mac |
| **Volumen** (fase 3) | Detalles perdidos al pasar 48 pantallas | Comparación imagen por imagen | — |
| **Probar poco** | La Mac es prestada | Probadores con sus propias Mac | — |

**Cuándo parar:**

- **Puerta 1:** si en 3 sesiones de Opus el prototipo no cumple los 6
  obligatorios en la Mac real, se pausa. No se tocó el programa.
- **Puerta 3:** si la letra no llega a «idéntico en los cortes» ni con el plan
  B, se decide con vos si se aceptan diferencias avisadas o se frena.
- **Puerta 6:** si el panel web o el rendimiento no igualan a WPF, **Windows
  se queda en WPF** el tiempo que haga falta y Mac sigue con Avalonia. Es el
  peor caso: dos interfaces más tiempo. No rompe nada.

Lo que **nunca** pasa en este plan: que una iglesia que hoy usa Windows reciba
una versión peor. Cada cambio que le llega a Windows pasa antes por tu prueba.

## 17. Costos y tiempos

**Sesiones** (S chica, M mediana, L grande):

| Fase | Opus | Sonnet | Haiku | Fable (revisión) | Total |
|---|---|---|---|---|---|
| 0 Prototipo y preparación | 2 (M–L) | 2 (S, M) | — | 1 | 5 |
| 1 Separar lo común | 2 (L, S) | 5 (L, M, M) | — | 1 | 8 |
| 2 La salida | 4 (L, M, M, M) | 1 (M) | — | 1 | 6 |
| 3 Operador y diálogos | 3 (M, M, M) | 9 (M a L) | — | 2 | 14 |
| 4 Empaquetar y beta | 2 (M) | 1 (M) | 1 | 1 | 5 |
| 5 Igualar Windows | 3 (L, M, M) | 3 (M, S, S) | 1 | 1 | 8 |
| **Hasta acá** | **16** | **21** | **2** | **7** | **46** |
| 6 Lo que quedó afuera | 1 o 2 por función | — | — | — | 6 a 10 |

Con suerte son 35; lo honesto es contar 45, y que alguna tanda grande pida
una sesión más. No puedo darte una cifra en tokens: depende de cuánto haya que
releer. Lo que sí la baja: sesión nueva por tanda, encargos que dicen qué
archivos tocar, y un solo Sonnet por vez.

**Calendario.** El ritmo lo ponen tus pruebas, no los modelos:

- Fase 0: dos semanas (una visita a la Mac).
- Fase 1: dos o tres semanas (una prueba en la iglesia).
- Fases 2 y 3: seis a diez semanas (dos visitas a la Mac, probadores).
- Fase 4: dos semanas. **Beta de Mac: entre 3 y 5 meses desde hoy.**
- Fase 5: uno a tres meses más (dos domingos en la iglesia).

**Plata:**

| Qué | Cuánto | ¿Hace falta? |
|---|---|---|
| Cuenta de Apple | 99 dólares por año | No (decidido) |
| Mac de prueba | Prestada | — |
| Adaptador USB-C a HDMI | 10 a 20 dólares | Sólo si la Mac prestada no tiene HDMI |
| Mac de GitHub | Gratis (proyecto público) | — |
| Avalonia, LibVLC, PDFium | Gratis | — |
| Descargas | Gratis (GitHub) | — |

## 18. Qué te voy a pedir y cuándo

**Ahora:**

1. Decime qué Mac te prestan: en esa Mac, menú  → **Acerca de esta Mac**.
   Necesito el **chip** (dice «Apple M1/M2/M3/M4» o «Intel») y la versión de
   **macOS**. Si es Intel o tiene macOS 14 o más viejo, avisame antes de
   seguir: cambia el prototipo.
2. Publicá la 1.4.0 cuando esté lista (con «Seguir la canción» escondido).
3. Decime «lanzá la tanda 1» y arranca el prototipo.

**Visita 1 a la Mac — prototipo (una hora).** Llevás: un cable o adaptador
HDMI, una TV o proyector, tu celular. Te doy `docs/pruebas-mac-1.md` con los
pasos. En resumen: bajar el archivo, abrirlo con «Abrir igualmente» (y sacarle
captura a cada cartel: sirven para la guía), conectar la TV como pantalla
separada, proyectar la canción y el versículo, dejar el video 10 minutos,
manejarlo con el celular, desenchufar y enchufar. Me mandás las fotos y el
archivo de registro.

**Prueba en la iglesia — fin de la fase 1.** Un instalador de prueba de
Windows, como siempre. Tiene que ser igual a la 1.4.0.

**Visita 2 a la Mac — la salida (una hora).** Lo mismo que la visita 1, con el
código de verdad, y fotos de 10 diapositivas para comparar con Windows.

**Conseguir probadores — durante la fase 3.** Una historia en Instagram y
TikTok. Te dejo el texto y el formulario.

**Visita 3 a la Mac — el programa entero (dos horas).** Un culto de mentira:
armar una playlist, canciones, Biblia, video, anuncio, cuenta regresiva,
celular. Y las capturas para la guía «Cómo abrirlo en Mac».

**Publicar la beta — fin de la fase 4.** Vos decidís el número y el día.

**Dos domingos en la iglesia — fase 5.** La interfaz nueva en Windows, con la
vieja a un clic por si algo falla.

**Visita 4 a la Mac — por cada función de la fase 6** que se haga.

## 19. Decisiones de Alexis (15/11/2026)

| Tema | Decisión |
|---|---|
| Mac de prueba | Prestada. Falta saber chip y versión de macOS |
| Cuenta de Apple (99 dólares por año) | **No pagar nunca.** Con guía de «Abrir igualmente» |
| Mac con Intel | Chip Apple primero. Intel después, si aparece quien la pruebe |
| Windows | **Convivir un tiempo.** WPF sigue hasta que la interfaz nueva lo iguale |
| Qué puede faltar en la primera versión de Mac | Capturar otra ventana; panel web y YouTube en vivo; PowerPoint directo; seguir la canción y Spotify |
| Funciones nuevas durante la migración | Sólo arreglos y cosas chicas |
| Orden | Publicar la 1.4.0 primero, con «Seguir la canción» visible sólo para Alexis |
| Numeración | Mismo número en Windows y Mac. Mac lleva «beta» |

**«Seguir la canción» sólo para Alexis.** Su idea: que aparezca sólo si
existe un archivo. Sirve y es simple: si en la carpeta de datos
(`%APPDATA%\EcclesiaCast`) hay un archivo `seguir-la-cancion.txt` (puede
estar vacío), la opción aparece en el menú Proyección, en Ajustes y en la
barra de abajo; si no, no existe para nadie. Es un cambio chico en la rama de
la 1.4.0, aparte de este plan. De paso deja un mecanismo para futuras
funciones en prueba.

## 20. Datos verificados (15/11/2026) y los que no

Verificados en la fuente:

- Avalonia 12.1.6 (9/11/2026), MIT, .NET 8 y .NET 10; macOS 26 «nivel 1», 15 y
  14 «nivel 2», chip Apple e Intel. `Avalonia.Controls.WebView` 12.1.2, MIT:
  WebView2 en Windows, WebKit en Mac, sólo como control nativo.
  `Avalonia.Headless` 12.1.6. Avalonia XPF: 29.500 euros por programa.
  ([docs.avaloniaui.net](https://docs.avaloniaui.net/docs/supported-platforms),
  [avaloniaui.net/xpf](https://avaloniaui.net/xpf))
- .NET 10: macOS 15, 26 y 27; chip Apple e Intel. macOS 14 sin soporte desde
  el 14/9/2026. .NET 8 sin soporte desde el 10/11/2026.
  ([github.com/dotnet/core](https://github.com/dotnet/core/blob/main/release-notes/10.0/supported-os.md))
- GitHub: `macos-15`, `macos-26` (chip Apple), `macos-15-intel`,
  `macos-26-intel`; gratis y sin límite en proyectos públicos.
  ([docs.github.com](https://docs.github.com/en/actions/reference/runners/github-hosted-runners))
- Apple: 99 dólares por año; exención sólo para organizaciones. Pasos de
  «Abrir igualmente» en español.
  ([developer.apple.com](https://developer.apple.com/support/fee-waiver/),
  [support.apple.com](https://support.apple.com/es-lamr/102445))
- Red local: recibir conexiones no pide permiso (nota técnica TN3179).
  ([developer.apple.com](https://developer.apple.com/documentation/technotes/tn3179-understanding-local-network-privacy))
- LibVLCSharp 3.10.2 y LibVLCSharp.Avalonia 3.10.2 (13/10/2026), LGPL.
  ([nuget.org](https://www.nuget.org/packages/LibVLCSharp))

**No pude verificar** (lo resuelve la tanda que corresponde):

- Si `VideoLAN.LibVLC.Mac` 3.1.3.2 trae librerías para chip Apple (tanda 1).
- Si una persona de Argentina puede anotarse en el programa de Apple (no hace
  falta, por la decisión de no pagar).
- Cómo se ve el «Abrir igualmente» en macOS 26 y 27: la ayuda de Apple muestra
  macOS 15 (visita 1).
- Qué entrada de sonido y qué versión de Whisper convienen en Mac (fase 6).
- Fecha en que GitHub retira las Mac con Intel.

## 21. Lo que la Mac no tiene de la 1.6.x (merge de main del 17/12/2026)

La rama `claude/mac-version-merge-main-cd2088` trajo main (1.6.0, 1.6.1, 1.6.2 y lo sin
publicar) a la línea de Mac. Lo común ya está en `Presentation`; lo de abajo son pantallas
(o dibujos) que en Mac todavía no existen. Las pruebas que comparan cada pantalla de
Avalonia con la de WPF los saltean con `tests/EcclesiaCast.Desktop.Tests/MacPending.cs`:
al portar cada cosa se borran sus textos de esa lista. Tamaño: C chico (una sesión corta),
M mediano (una sesión), G grande (dos o más).

Lo que lee la persona (Ayuda → «Qué falta en Mac») sale de una sola lista,
`src/EcclesiaCast.Desktop/MissingOnMac.cs`: al portar algo se saca también su línea y sus
textos `Falta.…`. `MissingOnMacTests` falla si algo sigue en la lista y ya salió de
`MacPending.cs`.

**Volvieron a WPF puro** (la ventana de Windows es otra vez la de main, con su lógica;
el view model común quedó como en la 1.5 y hay que ponerlo al día antes de la pantalla):

- Diseñador de canciones y sermones: formatos de sermón, versículos, diseño del sermón,
  lista de diapositivas, galería de looks (`SongDesignerWindow.*`, `SermonDesignWindow`,
  `LookGalleryWindow`). **G** (el más grande: unas 1.500 líneas).
  **Tanda 28n (abajo):** formatos, «Diseño del sermón», galería y las entradas, hechos. **Queda
  para una 28n-bis:** los versículos de la Biblia en el diseñador (`SongDesignerWindow.Verses.cs`,
  600 líneas: pedir el pasaje con `AskVerses`, que en Mac todavía dice «todavía no está»; la
  pestaña «Versículos» con agregar, sacar, editar pasaje, ＋1 antes/después y «El del sermón» /
  «El de la Biblia») y la lista de diapositivas del diseñador (`SongDesignerWindow.SlideList.cs`:
  Supr, Duplicar, Eliminar, arrastrar con la línea de inserción; y «Copiar/Pegar formato» de
  `Verses.cs` con `SlideFormatClipboard`).
- ~~Cuenta regresiva: estilos, qué pasa en cero, fondo propio, «Cambiar sin reiniciar»
  (`CountdownWindow`, `CountdownViewModel`)~~ (tanda 28l, abajo).
- ~~Estilos de la transmisión: transiciones por capa, presets, «Ver cómo queda», capa de
  sermones (`BroadcastStyleWindow`, `BroadcastStyleViewModel`)~~ (tanda 28g, abajo; queda sólo
  «Ver cómo queda», que necesita la vista previa que la Mac no tiene).
- ~~Copias de seguridad: guardar con archivos, restaurar en parte, sumar, conflictos con vista
  previa (`BackupDialogService`, `BackupExport/Restore/ConflictsWindow`; `BackupDialog` común
  tiene lo de antes y ya trae «Buscar archivos que faltan»). **G**~~ (tanda 28o, abajo).
  **Arreglado el 17/12 (rama `claude/mac-backup-restore-windows-6f06ba`):** la Mac restaura
  entera una copia `.ecbackup` de Windows 1.6 (el zip de `LibraryPackage`): saca la base a un
  temporal para revisarla, dice cuántos archivos trae y usa `LibraryPackage.StageRestore`, que
  deja los archivos en `medios` y reapunta las rutas. `LibraryPackage.RememberedName` lee el
  nombre de una ruta `C:\…` también en Mac (antes daba la ruta entera como nombre) y las rutas
  de Windows cuentan como «archivos que faltan». Prueba: `BackupDialogTests`, con un paquete
  armado a mano con rutas de Windows. Falta, de este punto: guardar con archivos (en Mac sólo
  guarda la base), elegir qué traer, sumar, conflictos y una barra de progreso (hoy la Mac
  restaura sin ventana de espera).

**Pantallas nuevas sin versión Avalonia:**

- ~~Sermones en la pestaña Canciones (lista, ➕ Nuevo, menú, buscar)~~ (tanda 28f).
  **Tanda 28f:** tercera pestaña «Sermones» en `MainWindow.axaml` (`SermonsTabButton`, con su
  punto rojo `IsSermonsOnAir`; las tres van en un `WrapPanel` con `Padding="6,5"` como WPF: con
  el relleno de antes las tres no entraban en 270 y la segunda fila le sacaba alto a las listas).
  Las dos pestañas de canciones usan los comandos nuevos `ChooseSongsTab` / `ChooseSermonsTab`
  (`MainViewModel.Sermons.cs`), que llaman a `ChooseLibraryTab`, igual que los setters de WPF.
  `SongsTab`: el título sigue a `LibraryTitle`, «➕ Nuevo» (`SermonsNewButton`) ocupa el lugar de
  «➕ Agregar» en la pestaña Sermones, la lista vacía de sermones (`EmptySermons`) y el menú de
  clic derecho del sermón: cada fila arma dos recuadros iguales, uno por cada menú, y se ve el que
  toca (`IsSermon`). Edición → «Nueva presentación o sermón…». De paso, los textos de editar,
  eliminar, buscar y «Nada con eso.» pasaron a ser los de WPF (y a `Textos.resx`). Se sacaron
  de `MacPending` los textos de sermones y de `MissingOnMac` el renglón «Sermones» (con
  `Falta.Sermones.*`). **Queda:** el diseñador de sermones (renglón G del diseñador) y los
  formatos nuevos de diapositiva; «Diseño del sermón…» y «Editar diapositivas» abren lo que
  ya hay de `AvaloniaSongDesigner`. Muestras: `principal-sermones` y `principal-sermones-vacia`.
- ~~La Biblia en su propia sección y la lectura (tarjetas ⇄ lectura, ↑↓)~~ (tanda 28e, abajo).
  **Tanda 28e, punto 1 hecho:** Ver → «La Biblia en su propia sección» (`IsBibleSection`, prendida
  por defecto), la columna ancha de la Biblia (`LibraryWantsGrid` también con la sección) y el
  centro en lectura (`SlidesBlock`: una fila `Border.verse` por versículo con la clase `reading`
  en la grilla; las tarjetas se esconden, no se quitan, así el menú, el arrastre y
  `ContainerFromIndex` siguen igual).
  **Punto 3 hecho:** Ver → «Libros de la Biblia con colores» (`IsBibleListColored`; el
  `BibleBookBrushConverter` de Mac lee el grupo con `BibleBookGroups`, como WPF). Quedó faltando
  sólo el punto 2.
  **Punto 2 hecho:** el botón «📖 Lectura ⇄» / «▦ Tarjetas ⇄» (`BibleSectionButton`, dos caras
  como el candado), ↑↓ en `MainWindow.OnWindowKey` (la regla es `BibleCenterRules.ArrowStep`; se
  deja a las cajas, listas, menús, desplegables y deslizadores) y «Ocultar la grilla de
  Versículos» (`BibleTab.ShowChaptersRow`: sin la grilla, los capítulos a todo el ancho y la
  fila a 0,6*). Se sacó el renglón «Biblia» de `MissingOnMac` y sus dos textos `Falta.Biblia.*`.
  Nada de esto necesita que la salida dibuje algo nuevo: la lectura es sólo de la ventana del
  operador, y lo que se proyecta es lo mismo de siempre.
  Como en WPF, con la Biblia en su sección (o en grilla) la columna ancha pliega la playlist
  (`MainLayout.FoldPlaylistForGrid`): por eso las pruebas que abren la Biblia desde la playlist
  apagan la sección.
- ~~Multivista~~ (tanda 28h; sin la celda «Transmisión · OBS», que espera la vista de la
  transmisión adentro del programa).
- ~~Pestaña Cuenta regresiva de las herramientas~~ (tanda 28b; sin la lista «Estilo»). De paso,
  `SlideView` de Mac respeta «Sólo en la transmisión» (antes la mostraba en el proyector).
- ~~Ver antes de proyectar (casilla, PREVIEW con medios en espera)~~ (tanda 28d).
- ~~Casillas 📡 (texto rápido, aviso, pestaña de medios, también en «Configurar…») y «Qué sale
  en esta dirección»~~ (tanda 28b).
- ~~Ajustes → Atajos y el nombre de la iglesia~~ (tanda 28b; en Mac ⌘ hace de Ctrl y las teclas
  reservadas son otras: `MacShortcuts`; F10, F11, ⌘F5 y ⇧⌘6 tampoco se dan).
- ~~Fondo con color o degradé (`BackgroundFillWindow`)~~ (tanda 28c). De paso, `SlideView` de
  Mac dibuja el degradé de los temas (pintaba sólo el primer color).
- ~~Importar PowerPoint en «Traer canciones» (opción y 👁; `SongPreviewWindow`)~~ (tanda 28d;
  lee `.pptx`; los `.ppt` piden guardarse como `.pptx`, y proyectar una presentación sigue
  pidiendo PDF).
- ~~Pestaña de medios: transición, duración y brillo en su ventana~~ (tanda 28j, abajo). ~~Ancho
  de las pestañas~~ (tanda 28d).
- ~~Placas: los 8 diseños nuevos (dibujo de `NamePlateArt`, 565 líneas, y su diseñador),
  etiqueta, enlace QR, «sólo en la transmisión» por placa, editar y ordenar~~ (tanda 28m, abajo).
- ~~Ventana principal: barra de arriba compacta, alto propio de LIVE y PREVIEW, menú con
  las entradas nuevas~~ (tanda 28i). **Tanda 28i:** `MenuRequest.TopBarCompact` (Ver → «Achicar
  la barra de arriba», entre «medios» y «herramientas de texto», como WPF) y el botón ▴/▾ de la
  barra (`TopBarCompactButton`); las dos tiras de botones van dentro de un `LayoutTransformControl`
  (`ScreenButtonsFrame`, `OutputControlsFrame`) que se achica a 0,74 con margen 4/24 y relleno de
  barra 2/9, los números de WPF (`MainWindowCompactParityTests` los lee de `MainWindow.Layout.cs`
  de WPF). La lógica ya era común (`MainLayout`/`MainWindowSettings`: `layout.topbar.compact`,
  `layout.live.height`, `layout.preview.height`, `layout.output.height`); lo nuevo es la ventana:
  LIVE y PREVIEW pasan de `StackPanel` a una grilla (Auto, Auto, \*, Auto) con el cuadro
  `AspectFitBox FitsHeight` en la fila \*, dos `GridSplitter` (`OutputBoxesSplitter`,
  `OutputToolsSplitter`) y la misma lógica de filas de WPF (juntos, ambos en la fila 2; separados,
  uno en la 0 y otro en la 2; la fila 3 siempre 10). `DragCompleted` captura y guarda; también se
  guarda al cerrar y «Volver al diseño original» los borra. Del menú: la única fila que faltaba era
  «Achicar la barra de arriba»; «Multivista (público, escenario y OBS)…» sigue en `MacPending`
  (ver 28h). `MissingOnMac` ya no tiene el renglón «Ventana». **Anotado:** `plan.LiveRow`,
  `PreviewRow` y `OutputGap` de `MainLayout` ya no los usa ninguna de las dos ventanas (WPF los
  pisaba y ahora Avalonia también); la revisión los sacó (ver abajo). Con las vistas juntas, la
  fila de abajo ahora mide 10 también en Mac (como WPF). Muestras nuevas en los dos bancos:
  `principal-barra-achicada`, `principal-salida-separados-altos`, `principal-salida-juntos-alto`.

**Lo que dibuja la salida:**

- ~~Brillo de los medios, carrusel con transiciones entre medios, transiciones de entrada y
  salida de la letra~~ (tanda 28j, abajo). ~~Miniaturas de las diapositivas como en pantalla
  (`SlideThumbnail`, con el brillo de su fondo) y marco y relleno de las cajas del escenario~~
  (tanda 28k, abajo).
- ~~Vista previa de video en Pixabay al pasar el mouse~~ (tanda 28c).
- ~~Cartel grande «ya está en tu biblioteca» al buscar canciones en internet~~ (tanda 28c).
- ~~Comentarios: pregunta «¿Nos dejás tu correo?» y datos de la compu (procesador, placa,
  pantallas) en el resumen~~ (tanda 28c; en Mac la placa sale de `system_profiler`:
  `MacComputerInfo`, que se lee aparte para no frenar la ventana. Falta mirarlo en una Mac real).

**Revisión de la 28c (19/12/2026), lo decidido:**

- El degradé en diagonal se ve igual que en Windows: WPF lo estira con la caja y Avalonia no, así
  que `BackgroundBrush` corrige los dos puntos (prueba: los colores dibujados, lugar por lugar).
- La búsqueda de canciones de Mac sí consulta el himnario, también por número: la ayuda lo dice.
  Lo único que no promete es buscar por una frase (falta el navegador de adentro).
- `WebVideoPreview` de Windows tiene el mismo tope de tamaño que el de Mac (4096 por lado).

**Revisión de la 28d (19/12/2026), lo decidido:**

- Avalonia no avisa que una tecla se repite: la ventana recuerda que Enter está apretado
  (`IsEnterHeld`, antes que nada en `OnWindowKey`). Una pulsación proyecta una sola vez, y la
  repetición nunca proyecta lo que esa misma pulsación marcó.
- El PREVIEW en «Transmisión» no existe en Mac: `MainWindow.Attach` lo apaga si vino de una
  biblioteca de Windows. Al portar esa vista, se saca ese renglón.
- El borde de las pestañas suma el arrastre al ancho dibujado (`Bounds`), no al pedido.
- Brillo y transiciones de una pestaña siguen sin ofrecerse; «Configurar…» los guarda como vinieron.

**Revisión de la 28e (21/12/2026), lo decidido:**

- Tarjetas y lectura comparten el mismo botón por diapositiva (`Button.slide`): el menú de clic
  derecho y el doble clic lo buscan a él, así que andan igual en los dos modos. El arrastre sólo
  arranca en diapositivas de canción (`IsSongSlide`), que nunca están en lectura, y la tarjeta
  escondida no ocupa lugar, así que `ContainerFromIndex`, la barra de soltar y la foto del
  arrastre siguen midiendo la tarjeta. El costo es que cada diapositiva arma también su fila de
  lectura escondida; con capítulos y canciones normales no se nota.
- ↑↓: `OwnsVerticalArrows` dejaba pasar el menú de clic derecho (`ContextMenu` es un `MenuBase`,
  no un `Menu`) y las pestañas. Ahora se fija en `MenuBase` y en cualquier
  `SelectingItemsControl` (listas, desplegables, pestañas), como el `Selector` de WPF. Los
  `NumericField` y la barra de medios ya quedaban cubiertos (una caja y una lista). Los popups
  pasan por la ventana igual (su raíz tiene a la ventana de padre para los eventos). Prueba:
  `Up_and_down_stay_with_menus_and_selectors`.
- La columna ancha pliega la playlist, como en WPF: es la misma `MainLayout` y se acepta en Mac.
  Abrirla a mano con la Biblia arriba la deja abierta para siempre (`PlaylistKeepOpen`). No hace
  falta aviso en el programa; se anotó en el CHANGELOG y en `pruebas-mac-beta.md` para que no se
  tome por falla.
- El banco de WPF compila y dibuja las 102 pantallas; `principal-biblia-seccion` y
  `principal-diapositivas-lectura` salen iguales en WPF y en Avalonia (columna de 420 con los
  capítulos; lectura con «ANTERIOR ◀ Juan 1» y 3:16–3:18).
- Textos: los 11 nuevos están en `Textos.resx` (y el pseudo-idioma); pt-BR, en e it todavía no
  los tienen (se ve el español). `MacPending`, `MissingOnMac` y `Falta.Biblia.*` quedaron sin
  nada de la Biblia.

**Tanda 28g (21/12/2026): Estilos de la transmisión.**

- `BroadcastStyleViewModel` (común) quedó al día con 1.6: guarda las cuatro capas
  (`BroadcastStyles.Layers`, antes sólo tres: la de sermones no se guardaba), tiene el ejemplo
  de sermones (`Sample`/`NextSample`), las transiciones del borrador (`CurrentMoves`,
  `TransitionsReadout`, `EditTransitions`, `ApplyTransitionPreset`, `WearsTransitions`,
  `ResetTransitions`; `Save` las guarda si cambiaron) y los pasos de «Ver cómo queda»
  (`DemoSteps`). Pruebas en `BroadcastStyleViewModelTests`.
- **La ventana de WPF no se tocó** (regla 11): sigue con su propia lógica, igual que en main. El
  view model nuevo lo usa sólo Avalonia; si algún día Windows lo adopta, hay que cuidar que
  `Fill`/`Read` hagan lo mismo. Queda esa lógica duplicada a propósito.
- `BroadcastStyleWindow.axaml` suma la pestaña «Sermones», las partes «Formato» / «Transiciones»
  (`PartFormat`, `PartTransitions`), las plantillas (`TransitionPresetPanel`, armadas en código
  desde `BroadcastTransitionPresets`), las listas de efecto (`EnterEffect`, `ChangeEffect`,
  `ExitEffect`) con sus `NumericField`, los dos tiempos de Anuncios (`MediaSeconds`,
  `OverlaySeconds`) y «Volver a los de fábrica» según la parte abierta. Textos nuevos en
  `Textos.resx` (`Transmision.Estilos.*`).
- **No se ofrece «Ver cómo queda»**: la Mac no tiene la vista previa (WebView2). Por lo mismo, el
  texto de las plantillas de transición no dice «y las muestra en la vista previa»
  (`PlantillasTransAyuda`) y el título de la vista previa es «Vista previa». Las transiciones sí
  salen en OBS y vMix: la página es la misma (`OutputPage`). `DemoSteps` queda listo y sin usar en
  Mac. «Qué falta en Mac» (`Falta.Transmision.*`) sigue, ahora sólo con eso.
- El menú dice la ayuda de WPF (se sacó `MacPending.HelpDiffers`).
- Los números de los campos (0,1 s de paso, un decimal) redondean como en WPF: una plantilla con
  0,45 s (Elegante, cambio) se ve 0,4 en los dos y no se reescribe hasta que se toca otro tiempo.
- Muestras nuevas en los dos bancos: `transmision-estilos-transiciones` (Anuncios, «Elegante»,
  0,8 y 0,5 s) y `transmision-estilos-sermones`. Salen iguales salvo la vista previa, la
  ayuda de las plantillas de transición y que los botones de las plantillas llenan la celda.

**Revisión de la 28f (21/12/2026), lo decidido:**

- La pestaña Sermones hace lo mismo que la de WPF: lista sólo de sermones, título SERMONES,
  «➕ Nuevo» en lugar de «➕ Agregar», lista vacía con su botón, búsqueda entre sermones, el
  mismo menú de clic derecho (mismos comandos y en el mismo orden) y Edición → «Nueva
  presentación o sermón…». La lógica es la del view model común: `ChooseSongsTab` /
  `ChooseSermonsTab` sólo llaman a `ChooseLibraryTab`, como los setters que usa WPF; la ventana
  de Windows no cambió. La fila de un sermón no muestra el artista (WPF sí, pero un sermón no
  lo tiene).
- `Padding="6,5"` y `Margin="2,0,0,0"` en las tres pestañas y el `WrapPanel` son los mismos de
  WPF. Se ponen en cada pestaña; el tema `TabButton` sigue con `10,5`, así que las otras
  pestañas que lo usan no cambian.
- «Qué falta en Mac» vuelve a nombrar el diseñador: renglón propio «Diseñador de sermones»
  (`Disenador`, `Falta.Disenador.*`, primero de lo que llegó en la 1.6). En Mac,
  «Diseño del sermón…» y la galería de looks muestran «todavía no está»
  (`AvaloniaSongDesigner.ChooseLook` / `EditSermonDesign`), y «Editar diapositivas» y «Retocar
  el diseño…» abren el diseñador de canciones sin los formatos de sermón (la nota de la tanda
  decía que «Diseño del sermón…» abría el diseñador: no es así). No lleva señal en
  `MissingOnMacTests`: sus textos no están en la ventana principal; se saca a mano al portar el
  diseñador.
- El banco de WPF dibuja las 104 pantallas; `principal-sermones` y `principal-sermones-vacia`
  salen iguales en WPF y en Avalonia, y `principal-canciones` y `principal-biblia` siguen
  iguales con el relleno nuevo.
- `MainWindow.axaml`, editado con Python en la tanda: UTF-8 sin BOM, todo CRLF como antes, sin
  letras rotas.
- `The_fade_between_two_slides_ends_showing_only_the_new_one` esperaba 700 ms fijos con el reloj
  real; con los otros proyectos de prueba corriendo a la vez, un tic puede llegar tarde. Ahora
  espera a que se vaya la copia (mínimo 700 ms, máximo 10 s). Lo dibujado no cambió.
- En la corrida completa falló una vez `PowerPointSongReaderTests` (de la 28d): pide
  `PlatformServices.Decks` vacío y `DocumentImporterTests`, que corría a la vez, le ponía un
  convertidor. Ahora las dos van en la misma colección y no corren juntas.

**Revisión de la 28g (21/12/2026), lo decidido:**

- La ventana de Avalonia hace lo mismo que la de WPF: cuatro capas (Sermones con su propio
  formato y con las transiciones de Canciones, que comparten el ajuste), «Formato» /
  «Transiciones», las siete plantillas, efecto y segundos por fila (un corte apaga sus
  segundos), los dos tiempos sólo en Anuncios, «Volver a los de fábrica» según la parte abierta
  (en Anuncios también pone en 0 los dos tiempos) y «Guardar» que escribe sólo lo que cambió.
  Lo guardado es lo mismo de los dos lados: las claves `broadcast.style.<capa>` y
  `broadcast.transitions` las escribe y las lee `Core` (`BroadcastStyles`,
  `BroadcastTransitions.ToSetting`/`Parse`), siempre con punto decimal (cultura invariante),
  así que una biblioteca pasa de Windows a Mac y al revés sin cambios.
- (a) La lógica duplicada (código de la ventana de WPF y `BroadcastStyleViewModel`) se dejó
  así: no se puede mover sin tocar Windows (regla 11). Se achicó el riesgo con pruebas que leen
  el código de WPF: `BroadcastStyleParityTests` compara los nombres y el orden de los efectos y
  la pista de cada capa con lo que da el view model, y `WindowTextTests` suma
  `BroadcastStyleWindow` (todo texto de la ventana de WPF tiene que estar en la de Avalonia,
  salvo la vista previa y «Ver cómo queda»). Lo que no cubren: qué hace cada botón; eso lo fijan
  `BroadcastStyleViewModelTests` y `DialogKeyTests.Transmission`, comparando a mano con WPF
  (`Transition_Changed`, `Defaults_Click`, `Save_Click`, iguales línea por línea hoy).
- (b) Windows nunca usó `BroadcastStyleViewModel`: `BroadcastDialogService` abre
  `BroadcastStyleWindow(settings)` con su propia lógica, que ya guardaba las cuatro capas. Que
  el view model guardara tres era sólo de la Mac, y no llegó a una versión. Se corrigió el
  comentario de `BroadcastDialogService`, que decía que el view model no tenía esto.
- (c) No queda nada que prometa la vista previa: no hay botón «Ver cómo queda», la ayuda de las
  plantillas no la nombra, el título es «Vista previa» y al lado está «Ver en el navegador».
  «Qué falta en Mac» (`Falta.Transmision.Detalle`) lo dice bien. En `pruebas-mac-beta.md` la
  lista de «no es falla» decía «lo nuevo de Estilos de la transmisión»: ahora dice sólo «Ver cómo
  queda».
- (d) El redondeo es el mismo control (`NumberFieldText.Clamp`, un decimal) en los dos: «Elegante»
  pone 0,45 en el cambio, se ve 0,4, y guardar sin tocar no lo reescribe (se compara el borrador
  con lo guardado, no los campos). Pero tocar **cualquier** otro tiempo de esa capa (o, en
  Anuncios, el de imágenes y videos) lee los tres campos y deja el cambio en 0,4, y la plantilla
  se desmarca. Pasa igual en Windows (la muestra `transmision-estilos-transiciones` lo muestra en
  los dos: ninguna plantilla marcada). No se corrige sólo en Mac para no separarlas; queda como
  arreglo para los dos (leer de los campos sólo lo que cambió, o plantillas con un decimal).
- (e) No había diferencia: los botones de las plantillas llenan la celda también en WPF (mismo
  estilo `Choice`, mismo `UniformGrid` de 3 columnas). Lo distinto en la muestra es que la ayuda
  de WPF ocupa dos renglones (nombra la vista previa) y que la columna de controles de Avalonia
  es unos 16 px más ancha porque su barra de desplazamiento va encima del contenido; eso ya
  pasaba en «Formato» antes de la tanda.
- (f) El banco de WPF dibuja las 106 pantallas. `transmision-estilos-transiciones` y
  `transmision-estilos-sermones` salen iguales salvo la vista previa y lo de (e);
  `transmision-estilos` suma la pestaña Sermones y «Formato» / «Transiciones», igual en los dos;
  el resto no cambió (la tanda no tocó otras ventanas).
- Comentarios al día («cuatro capas» en la ventana de Avalonia).

**Tanda 28h (21/12/2026): Multivista.**

- Ver → «Multivista (público y escenario)…» (primera fila, como en WPF) y el botón ⧉ junto a las
  pestañas del recuadro (juntos y separados) abren `MultiviewWindow`, no modal y una sola
  (`MultiviewDialog`, como `SettingsDialog`). El comando es el de siempre
  (`MainViewModel.OpenMultiviewCommand` → `MultiviewRequested`); `MainWindow` lo escucha y le pide
  la ventana a `IMainWindowDialogs.ShowMultiview`.
- **La celda «TRANSMISIÓN · OBS» no está**: necesita la página de «/salida» adentro del programa
  (WebView2 en Windows) y la Mac no la tiene, igual que la pestaña TRANSMISIÓN. Queda vacía y sin
  título. Por lo mismo la ventana **no** pone `IsMultiviewOpen`: en WPF eso prende el servidor de
  OBS para que la vista tenga página, y acá nadie la mira (no se enciende nada sin que lo pida el
  operador). «Qué falta en Mac» sacó su renglón «Multivista» y el de «Transmisión» ahora dice
  que tampoco se ve en la Multivista.
- Los textos de la Mac no nombran OBS: la fila dice «Multivista (público y escenario)…» y su
  ayuda «Una ventana con lo que se proyecta y la pantalla de escenario, a la vez». Por eso el
  texto de WPF **sigue en `MacPending`** (con un comentario): se saca cuando la transmisión se
  vea. Textos nuevos en `Textos.resx` (`Menu.Ver.Multivista*`, `Multivista.*`).
- Las dos vistas son las de la ventana principal (`ProjectedView` y `StageView`), atadas a la
  misma `Projection`: nada de reproductores propios. El video se ve con el cuadro que ya sale
  del reproductor de la salida (`LiveFrame`), igual que el LIVE. La prueba
  `The_window_has_two_views_and_no_video_player_of_its_own` lo cuida.
- Lógica común: `MultiviewPlace` (Presentation) lee y escribe el lugar de la ventana
  («izq;arriba;ancho;alto» y «;max», la misma clave `multiview.bounds`) y dice si todavía cae en
  un monitor. Pruebas en `MultiviewPlaceTests`. **El código de la ventana de WPF no se tocó**
  (regla 11): hace lo mismo con su propio código, y queda duplicado a propósito. En Avalonia no
  hay tamaño al que volver desde maximizada: se guarda el último lugar en estado normal.
- `AspectFitBox` de Avalonia suma `FitsHeight` (igual que el de WPF; por defecto apagado, así que
  el resto de las pantallas no cambió).
- Muestras nuevas en los dos bancos: `multivista` (1100 × 560) y `multivista-chica` (640 × 360).
  El banco de WPF saca la celda de OBS de la muestra y le pone a mano el diseño del escenario
  (sin la ventana arriba, su atadura no lo encuentra). Salen iguales salvo **las cajas del
  escenario**: WPF les dibuja el marco y el relleno y la Mac todavía no (ya está en «Lo que
  dibuja la salida»).

**Revisión de la 28h (21/12/2026), lo decidido:**

- La tanda no había terminado la corrida completa: se corrió entera sobre 3d2bd9a y dio verde
  (Core 2430, Presentation 780, Desktop 812 y 3 salteadas, Ui 3), sin advertencias. No había
  nada roto.
- La ventana de Avalonia hace lo mismo que la de WPF: misma grilla (2\*, 10, \*), mismos
  tamaños (1100 × 560, mínimo 520 × 300), mismos títulos y ayudas, una sola (la segunda vez trae
  la abierta, y la saca de minimizada), mismas vistas que la ventana principal (`ProjectedView`
  y `StageView` atadas a `Projection`, que sólo cambia con `PresentationService.Changed`), sin
  reproductor propio. No ata `BackgroundBrightness` porque el `ProjectedView` de Mac todavía no
  lo tiene (el LIVE tampoco: «Brillo» está en «Qué falta en Mac»).
- **Dueña de la ventana (corregido).** `MultiviewDialog` usaba `Modal.Owner`, que es la ventana
  que está adelante. En Mac la barra de menú está también con Ajustes o Pixabay adelante: la
  Multivista quedaba dueña de esa y se cerraba con ella. Ahora la dueña es la ventana del
  operador (`MainWindow` del programa), como `Owner = this` en WPF, y se cierra con ella
  (`It_closes_with_the_operators_window`).
- **Maximizada (corregido).** Abierta maximizada y cerrada sin sacarla de ahí, se guardaba el
  lugar de la ventana maximizada en vez del lugar al que vuelve (`RestoreBounds` en WPF). Ahora
  el lugar leído queda como el normal hasta que la ventana se mueva en estado normal
  (`A_maximized_window_keeps_the_place_it_goes_back_to`).
- Biblioteca de Windows abierta en Mac: `multiview.bounds` guarda puntos de WPF y Avalonia los
  lee como píxeles; con otra escala la ventana puede abrir corrida, pero `FallsOn` la deja
  centrada si la tira del título (200 × 40) no cae en el escritorio, así que no queda fuera de
  pantalla. `FallsOn` es apenas más estricto que WPF: un lugar que sólo toca el borde (0 píxeles
  adentro) no vale; en WPF sí (`IntersectsWith` cuenta el borde). Se dejó así.
- (a) `MultiviewPlace` y el código de la ventana de WPF siguen duplicados (regla 11). Se sumó
  `MultiviewParityTests`, que lee el código y el XAML de WPF: la clave, cómo se escribe el
  lugar (enteros, «;», «;max»), qué se descarta, la tira de 200 × 40 (si WPF cambia esos números,
  falla), y que tamaños, grilla y margen de las dos ventanas sean los mismos. `WindowTextTests`
  suma `MultiviewWindow`: todo texto de la de WPF tiene que estar en la de Avalonia salvo el
  título, «TRANSMISIÓN · OBS» y su ayuda.
- (b) `FitsHeight` apagado no cambia nada: con él en falso el límite es `MaxBoxHeight` y el
  borde de arriba es 0, el mismo cálculo de antes. Comparado con las muestras de la revisión de
  la 28g, en Avalonia sólo cambian las esperadas (`menu-06-ver`, las `principal*` y
  `recorrido-biblia-mac` por el botón ⧉, `que-falta-en-mac`) y `ayuda-formato-biblia`, que sale
  distinta en cada corrida desde antes (lo mismo le pasa a `recorrido-biblia-mac`, que alterna
  entre dos formas según el orden de las pruebas: queda anotado, no es de esta tanda).
- (c) **La celda vacía.** Con dos vistas, a los tamaños normales lo que limita al escenario es el
  ancho de su columna, así que agrandar su celda no lo agranda; cambiar las proporciones (más
  escenario, menos público) se descartó porque achica lo principal y mueve todo de lugar cuando
  llegue la celda de OBS. Lo que sí se hizo: **el escenario ocupa toda la columna derecha**
  (`Grid.RowSpan="3"`). Se ve igual que antes salvo con la ventana baja y ancha, donde quedaba a
  la mitad del alto al lado de un hueco. Muestra nueva `multivista-baja` (900 × 339) en los dos
  bancos; el de WPF le pone el mismo alto al escenario para que el par se pueda comparar. Cuando
  la transmisión se vea adentro del programa, el escenario vuelve a la fila de arriba.
- (d) Coherente: la fila de Mac se llama «Multivista (público y escenario)…», el texto de WPF
  sigue en `MacPending` (lo necesita la comparación de menús del banco) y `MissingOnMac` ya no
  lista «Multivista». Para que no quede suelto, `MissingOnMacTests` ata ese texto pendiente al
  renglón «Transmisión»: mientras la fila no nombre OBS, «Qué falta en Mac» tiene que decirlo.
- (e) `MainWindowScreens.cs` y `docs/plan-mac.md` están bien: UTF-8 sin marca como antes, sin
  letras rotas, y finales de línea parejos (`git ls-files --eol`: LF en el repositorio y CRLF en
  la copia de trabajo, igual que el resto; git los empareja al guardar). No hubo que tocarlos.
- (f) El banco de WPF dibuja las 109 pantallas; todas las anteriores salen **idénticas byte a
  byte** a las de la revisión de la 28g. `multivista`, `multivista-chica` y `multivista-baja`
  salen iguales en los dos salvo las cajas del escenario (marco y relleno, ya anotado).
- Corrida final: build sin advertencias; Core 2430, Presentation 780, Desktop 819 (3 salteadas),
  Ui 3, todo en verde.

**Revisión de la 28i (21/12/2026), lo decidido:**

- **Barra achicada:** hace lo de WPF, renglón por renglón (escala 0,74 de las dos tiras, margen
  4/24, relleno 2/9, título escondido, ▴/▾, `layout.topbar.compact`). El botoncito ▴ y
  «⬆ Versión nueva» quedan fuera de las tiras, así que no se achican; con la barra finita, una
  versión avisada y la ventana en su ancho mínimo (1000) ninguna parte de la barra queda cortada
  (`Nothing_of_the_thin_top_bar_is_cut`). En el menú de arriba de la Mac la fila está en «Ver»
  con su tilde y hace lo mismo (`The_bar_of_the_Mac_has_the_row_of_the_thin_top_bar_with_its_tick`;
  `MacMenuBar` copia cada fila de la ventana, no hubo que tocarlo).
- **Altos de LIVE y PREVIEW:** filas, divisores, mínimos (90 por recuadro elegido, 130 de las
  pestañas) y las tres claves son los de WPF; se guardan al soltar un divisor y al cerrar, y
  «Volver al diseño original» los borra. El tope de arriba lo pone el divisor (no deja a la fila
  vecina por debajo de su mínimo), igual que en WPF.
- **Biblioteca de una pantalla más alta (corregido, sólo en Mac).** WPF dibuja los altos como se
  guardaron; con una ventana más baja, las filas fijas empujaban las pestañas y su divisor fuera
  de la vista. Ahora la ventana de Avalonia dibuja los recuadros elegidos tan altos como entran
  (`MainLayout.FitOutputBoxes`: cada uno cede su parte de lo que tiene por encima de 90, nunca
  menos de 90) y lo vuelve a calcular después de cada acomodo si cambió el lugar (tamaño de la
  ventana, pestañas plegadas, un recuadro que sigue a su imagen). **Lo guardado no se toca**
  mientras nadie arrastre: en una ventana más grande, o de vuelta en Windows, miden lo elegido.
  Si se arrastra un divisor con los recuadros achicados, lo que se ve pasa a ser lo elegido
  (los dos, para que el otro no salte). WPF no se tocó (regla 11); le pasa lo mismo en una
  pantalla chica y queda así.
- **Con lo de antes:** los divisores nuevos mueven filas del panel derecho; el borde de las
  pestañas de medios (28d) y la columna de la Biblia (28e) son anchos de otras grillas y no se
  cruzan. El ⧉ (28h) está en la fila de pestañas del recuadro, que es `Auto`: no se corta con el
  alto mínimo.
- (a) `LiveRow`, `PreviewRow` y `OutputGap` **se sacaron** de `MainLayoutPlan` con sus
  comprobaciones: ninguna ventana los leía y decían algo que ya no es cierto (juntos, los
  recuadros van en la fila 2, no en la 0). WPF compila igual y su banco no cambió.
- (b) La fila de abajo de 10 con las vistas juntas es la de WPF (`rightRows[3].Height = 10`
  siempre). Contra las muestras de la revisión de la 28h, en Avalonia sólo cambiaron las
  esperadas: `menu-06-ver` (la fila nueva), `principal`, `principal-mac`, `principal-barra` y
  los recorridos (el ▴ y esos 10 píxeles), `que-falta-en-mac`; ninguna cambió de tamaño.
- (c) El commit 63da312 trae sólo lo de la barra y los altos (ventana, menú, textos y pruebas).
- **Banco de WPF:** 113 pantallas; las 110 anteriores idénticas byte a byte a las de la revisión
  de la 28h. `principal-barra-achicada` sale pareja en los dos. En
  `principal-salida-separados-altos` y `principal-salida-juntos-alto` **la imagen del LIVE queda
  mucho más chica en Mac** (unos 20 píxeles de alto contra 60 con el recuadro en 150): los
  controles del video de Mac ocupan tres renglones y los de WPF dos. Sólo pasa con un video
  sonando y un recuadro acortado. **Pendiente de decidir** (no es de esta tanda): controles de
  video más bajos en Mac, o un mínimo mayor mientras hay video. Anotado en `pruebas-mac-beta.md`.
- **Muestras que cambiaban de una corrida a otra (resuelto, sin tocar el programa):**
  - `ayuda-formato-biblia`: el cuadradito donde se cruzan las dos barras de cada ejemplo aparece
    con un fundido de tiempo real (es del `ScrollViewer` del tema); la foto lo agarraba a medio
    camino. La prueba ahora espera a que termine (`WaitForScrollCorners`).
  - `recorrido-biblia-mac` (y `principal*`, `principal-salida-*`): dos pruebas prendían el «modo
    de bajo rendimiento», que es uno para todo el proceso, y no lo apagaban; lo que corría después
    salía sin el borroso del recorrido y con las vistas en su forma liviana. `OpenWindow` y
    `TestProgram` lo apagan al terminar. Las muestras salen ahora siempre como en una compu normal.
  - En `recorrido-biblia-mac` lo borroso de atrás muestra la ventana de antes de ensancharse la
    columna de la Biblia. Puede ser sólo del dibujo en memoria; mirarlo en una Mac real.
- `ProjectedViewTests.The_fade_between_two_slides_ends_showing_only_the_new_one` falló una vez
  en la primera corrida completa (sobre 5eadb92, con el banco de WPF corriendo a la vez) y pasó
  sola y en las corridas siguientes: depende del reloj. No es de esta tanda. Lo mismo dos pruebas
  de doble clic de `MainWindowTests` (`A_saved_plate_goes_on_screen_with_a_double_click…` y
  `With_preview_first_a_verse_button_waits_for_the_double_click`): fallaron en una corrida
  completa y pasaron solas tres veces y en la corrida completa siguiente. Los dos clics tienen que
  caer dentro del tiempo de doble clic del sistema; con la compu cargada no llegan. Queda
  pendiente darles un reloj propio.
- Corrida final: build sin advertencias; Core 2430, Presentation 786, Desktop 834 (3 salteadas),
  Ui 3, todo en verde. Las 127 muestras de Avalonia salieron idénticas byte a byte en dos
  corridas completas seguidas.

**Tanda 28j (21/12/2026): lo que dibuja la salida, primera parte.**

La parte G «Lo que dibuja la salida» se partió: la 28j hizo brillo, carrusel, la ventana de la
pestaña y la entrada y salida de la letra; la 28k hace las miniaturas (`SlideThumbnail`, también
el brillo de su fondo, `SlideCardBrightness`) y el marco y relleno de las cajas del escenario.

- **Brillo.** `ProjectedView` de Avalonia suma `BackgroundBrightness` y el velo `MediaVeil`
  (`Services/BrightnessVeil.cs`, la misma cuenta de WPF: `MediaTabRule.VeilOpacity`, negro abajo
  de 0, blanco arriba, 0,9 de opacidad en ±100), entre el medio y la letra; en la salida los
  reproductores van debajo de todo, así que tapa el video sin tocarlo. Lo atan la salida
  (`OutputWindow.Copy`), LIVE, PREVIEW, la Multivista y la caja «Lo que se proyecta» del
  escenario (`StageBoxView`), igual que en WPF. Abajo de Medios, «Brillo» con su ✕
  (`BrightnessPanel`, visible con `CanSetBrightness`); la lógica ya era común
  (`MainViewModel.Brightness.cs`).
- **Carrusel.** `OutputWindow.Carousel.cs` es el de WPF: escucha
  `ProjectionViewModel.MediaTransitionStarting`, copia la pantalla en un `RenderTargetBitmap` a los
  píxeles de la pantalla, pone el medio nuevo abajo **sin fundido propio**
  (`ProjectedView.CarouselCuts`: ni el fundido de la imagen ni el último cuadro retenido del video)
  y, cuando el nuevo ya se dibujó (el primer cuadro de un video, dos segundos como mucho), la copia
  se funde, se desliza a la izquierda con todo lo de abajo entrando por la derecha, o crece a 112 %
  mientras se funde. Curva cúbica de entrada y salida y 30 cuadros por segundo, como WPF. Elegir
  otro medio en medio del paso saca la copia enseguida. No hay reproductores nuevos: la copia es
  una imagen quieta y se libera al terminar (en 4K son 33 MB). Las cuatro animaciones de WPF
  (ninguna, fundido, deslizar, acercar suave) se pudieron hacer iguales; ninguna tuvo que
  reemplazarse por otra. La pestaña que pasa sola sus medios lleva ▶ (`SlideshowMark`).
- **Ventana de la pestaña de medios.** `MediaTabRuleWindow` de Avalonia es ahora la de WPF 1.6.1
  (dos columnas, 880 de ancho, con desplazamiento en pantallas bajas): suma el brillo
  (`BrightnessField`), «Animación entre uno y otro» (`TransitionCombo`) y «La animación dura»
  (`TransitionLengthCombo`, apagada con un corte); el panel que se apaga sin carrusel se llama
  `SlideshowOptions`, como en WPF. Toda la lógica es la común (`MediaTabRuleForm`); «Configurar…»
  es esta misma ventana, así que ya no guarda nada «como vino». Textos en `Textos.resx`
  (`Medios.Regla.*`).
- **Letra.** `SlideView` de Avalonia usa `TextTransitions.Between` como WPF: la entrada del tema
  cuando no había palabras (y al volver de Clear, Black o Logo), el cambio entre dos diapositivas, y
  la salida con Clear o Logo y al pasar entre la Biblia y las canciones, cada una con su tiempo.
  Antes la Mac usaba siempre la de cambio. Temas → Transición ofrece ahora las tres por separado
  (`EnterTransitionIndex`, `TransitionIndex`, `ExitTransitionIndex` y sus segundos, que el view
  model común ya tenía; textos `Temas.Transicion.*`). El fundido de siempre y la letra quieta no
  cambian: al terminar, cada capa queda sin transformación y con opacidad 1 (se comprueba
  píxel a píxel contra la diapositiva dibujada sin animación).
- **Reloj propio.** Los movimientos nuevos no usan las animaciones de Avalonia (su reloj es interno
  en Avalonia 12 y no se puede reemplazar): `Controls/Tweens.cs` los mueve en cada cuadro que
  dibuja la ventana (`TopLevel.RequestAnimationFrame`) leyendo `Tweens.Now`. Las pruebas ponen un
  reloj que sólo avanza cuando la prueba dice (`ManualTweenClock`). Los números de cada momento
  (`LayerPose`, `TextTransitionSteps`, `CarouselSteps`, las curvas de WPF en `Easings`) están en
  `Presentation/Rendering/TransitionSteps.cs`, con `TransitionStepsTests`. El logo, el negro, los
  avisos y la cuenta regresiva siguen con `Fades`, como antes.
- **Bajo rendimiento, como WPF.** La salida apaga sus transiciones (letra, logo, negro) con el modo
  prendido y las vuelve a prender al apagarlo (antes la salida de Mac siempre animaba la letra); los
  pasos del carrusel son cortes. El LIVE se mueve como la salida (`MirrorsOutputTransitions`, como
  en WPF): con el modo prendido corta. PREVIEW y Multivista no animan, igual que en WPF.
- **Pruebas.** `MediaBrightnessTests` (el color del velo a −100, −50, 0, +40 y +100; el orden de
  las capas; la salida sigue el brillo), `CarouselStepTests` (principio, medio y final de fundido,
  deslizar y acercar; corte y bajo rendimiento sin copia; otro medio en medio del paso),
  `TextTransitionDrawingTests` (entrada, cambio y salida de las cuatro transiciones: el principio
  es la pantalla de antes, el medio tiene las capas donde dicen los números comunes, el final es la
  diapositiva quieta; las tres con transiciones y tiempos distintos; sin animaciones nada se
  mueve), `DialogKeyTests.Media` (la ventana muestra y guarda brillo, animación y duración).
  `ProjectedViewTests.The_fade_between_two_slides_ends_showing_only_the_new_one` ya no depende
  del reloj real. Las fotos de cada momento quedan en `artifacts/render/avalonia-tanda-28j`.
- **Muestras.** Nuevas en los dos bancos: `principal-medios-brillo` (Fondos a −40) y
  `pestana-regla-carrusel` (deslizar 1,5 s, −30). `pestana-regla` y `pestana-regla-pasar` se dibujan
  ahora a 880 en los dos. El banco de WPF pone el ▶ y el 📡 de cada pestaña como el programa (antes
  salían en todas porque el banco no tiene la ventana arriba), así que `principal-medios` y
  `principal-medios-vacia` de WPF cambiaron. El banco de WPF no dibuja transiciones: el final de
  cada una es la diapositiva o el medio quietos, que ya se comparan.
- `MacPending` sin los textos de la barra de medios (brillo y ▶); `MissingOnMac` sin «Medios»
  (`Falta.Medios.*`). Queda «Detalles» (miniaturas y cajas del escenario) para la 28k.
- **La ventana de WPF no se tocó** (regla 11): ni la salida, ni las vistas, ni sus ventanas. Lo
  único de Windows que cambió es el banco de pantallas de WPF (las muestras de arriba).
- **Distinto de lo encargado:** el encargo hablaba de «transiciones entre medios» aparte del
  carrusel; en el código las únicas son las del carrusel (el fundido común entre un medio y otro,
  «Transiciones…» del menú, ya estaba en Mac). Y la ventana de Temas de Mac ofrecía una sola transición:
  se portó la sección de WPF con las tres, porque sin ella en Mac no se podían elegir.
- **Banco de WPF:** 115 pantallas; las 109 que no tocó la tanda, idénticas byte a byte a las de la
  revisión de la 28i. **Avalonia:** 129 muestras; contra la revisión de la 28i cambian sólo las
  esperadas (las de la ventana de la pestaña, las de la barra de medios, `principal`,
  `principal-mac` y los dos recorridos por el ▶ de «Carrusel», `que-falta-en-mac` y
  `temas-transicion`). En dos corridas completas seguidas salieron iguales salvo
  `recorrido-biblia-mac`, que en la primera (con la compu muy cargada: `Desktop.Tests` tardó
  20 minutos en vez de 8) agarró la tarjeta del recorrido a medio fundido. Ese fundido es del
  recorrido (`WelcomeTourOverlay`, reloj real) y no se tocó en esta tanda: queda anotado.
- Corrida final: build sin advertencias; Core 2430, Presentation 822, Desktop 864 (3 salteadas),
  Ui 3, todo en verde.

**Revisión de la 28j (21/12/2026), lo decidido:**

- **Igual que WPF:** el velo del brillo (misma cuenta, negro abajo de 0 y blanco arriba, sobre la
  imagen y la copia del video y debajo de la letra; en la salida los reproductores van debajo de
  todo, así que también tapa el video), las cuatro animaciones del carrusel (cúbica de entrada y
  salida, 30 cuadros, deslizar una pantalla entera, acercar a 112 %, dos segundos como mucho
  esperando el primer cuadro del video) y las tres de la letra (6 % del lienzo, 106 % y 94 %,
  cuadrática de salida al entrar y de entrada al salir, la salida desde la opacidad que tenía).
  Ahora lo comprueba `TransitionParityTests`, que lee el código de WPF como `MultiviewParityTests`:
  un cambio de un solo lado falla. Diferencia chica que se dejó: en WPF la salida vuelve a prender
  sus fundidos si se cambia «bajo rendimiento» en medio de un paso del carrusel; en Mac espera al
  final del paso (da lo mismo a la vista).
- **Movimientos que quedaban vivos (corregido).** Un movimiento de `Tweens` pide el cuadro
  siguiente a su ventana; si la ventana se cerraba en el medio (apagar la salida en pleno fundido),
  ese cuadro no llegaba nunca y el movimiento quedaba en la lista para siempre, con la ventana, la
  letra y la copia en memoria. Además hacía fallar según el orden a las pruebas que empiezan
  pidiendo «nada en movimiento» (se comprobó sacando el arreglo: fallan tres). Ahora cada
  movimiento escucha cuando su capa sale de la pantalla y termina donde iba, pero **después** de
  que Avalonia desarmó la ventana (`Dispatcher.Post`): sacar la copia de la letra en el medio del
  desarmado es lo que rompía Avalonia en la duda 1 de la tanda. Pruebas:
  `Closing_the_window_in_the_middle_leaves_nothing_moving` y
  `A_movement_cut_short_by_another_ends_clean` (tres cambios seguidos antes de la mitad, Black y
  vuelta, Clear a mitad de la entrada: al final no queda copia, ni movimiento, ni capa corrida).
- **Duda 1 (otros lugares):** se miraron todos los `await Fades…` y `RunAsync` de la Mac. Ninguno
  saca hijos de un panel al terminar: esconden capas o sueltan imágenes (`IsVisible`, `Source`),
  que no rompe el desarmado. `TourPulse.Remove` y `FramedMediaPreview` sacan hijos, pero por un
  clic o un cambio de ajuste, nunca al final de un fundido. La única era la copia de la letra, que
  ya va con `Tweens`.
- **Duda 2 (`recorrido-biblia-mac`, corregido):** la revisión de la 28i esperaba a que la luz
  llegara a la Biblia (320 ms, reloj propio), pero la tarjeta aparece con un fundido de Avalonia de
  220 ms que corre con otro reloj; con la compu cargada podía seguir a medias. La prueba ahora
  espera también a que la tarjeta esté entera (opacidad 1, cinco segundos como mucho). Sale igual
  en la corrida completa y en tres corridas sueltas; contra la de la tanda cambian 24 píxeles de
  la esquina del marco, donde cae la sombra de la tarjeta.
- **Duda 3:** ninguna prueba nueva espera para siempre: las que esperan una imagen o una
  condición cortan a los 10 segundos, y el reloj de prueba (`ManualTweenClock`) sólo avanza
  cuando la prueba lo dice y nunca se espera a sí mismo. No se encontró la causa de la corrida
  trabada; si vuelve a pasar, anotar qué proyecto quedó corriendo.
- **Temas:** la sección de la Mac usa las mismas propiedades del view model común que WPF
  (`EnterTransitionIndex`, `TransitionIndex`, `ExitTransitionIndex` y sus segundos), así que
  guarda y lee igual; las opciones dicen lo mismo y en el mismo orden, y todos los textos están en
  `Textos.resx` (`Temas.Transicion.*`).
- **Windows:** `src/EcclesiaCast.App` no se tocó en la tanda. El ▶ y el 📡 de las pestañas son del
  banco (el programa los ata a la ventana, que el banco no tiene). Banco de WPF: 114 pantallas,
  todas idénticas a las de la tanda; contra la revisión de la 28i cambian sólo `principal-medios`,
  `principal-medios-vacia`, `pestana-regla`, `pestana-regla-pasar` y las dos nuevas
  (`principal-medios-brillo`, `pestana-regla-carrusel`). La nota de la tanda decía 115: son 114.
- **Textos y archivos:** `MissingOnMac` y `MacPending` dicen la verdad (brillo, ▶ y la ventana de
  la pestaña ya están; queda «Detalles»). Los archivos de la tanda conservan su codificación y sus
  saltos de línea. `pruebas-mac-beta.md` punto 21 suma cortes a mitad de camino y apagar la
  salida en medio de un movimiento.
- **Para la 28k:** miniaturas (`SlideThumbnail`) con el brillo de su fondo, marco y relleno de las
  cajas del escenario, y decidir el tamaño de la imagen del LIVE con video en Mac (anotado en la
  revisión de la 28i).
- Corrida final: build sin advertencias; Core 2430, Presentation 822, Desktop 874 (871 pasan y 3 salteadas),
  Ui 3, todo en verde. Las 129 muestras de Avalonia salieron idénticas byte a byte en dos corridas
  completas seguidas.

**Tanda 28k (21/12/2026): miniaturas, marco y relleno del escenario, controles del video del LIVE.**

- **Miniaturas.** Las tarjetas de la Mac eran sólo texto (`FittedText`): no había nada parecido a
  `SlideThumbnail`. Se escribió `Controls/SlideThumbnail.cs` (más `ThumbnailDecor.cs`, el port de
  `SlideDecor`) con las capas de WPF en su orden: fondo del tema o tablero si es transparente,
  imagen, velo del brillo de la pestaña (`SlideCardBrightness`), atenuado, letra con el mismo
  ajuste de tamaño, tarjeta y barra de sermón, cajas extra y pie. `IsHitTestVisible = false` para
  que siga andando el arrastre. En WPF sólo se sumó `DrawNow()` (para el banco, sin cambio de
  comportamiento): como el banco nunca corre el dispatcher, las miniaturas de WPF salían vacías en
  `principal-diapositivas*`; ahora salen dibujadas, y por eso esas muestras **cambian a propósito**.
  No se portó: el fondo propio de color o degradado de la canción (`PosterBackdropPictures` da
  nulo en Mac, la tarjeta muestra el fondo del tema). `SlideView` (la salida) sigue sin dibujar la
  tarjeta de sermón; la miniatura sí, como la de WPF.
- **LIVE con video.** La causa de los 6 píxeles de más no eran sólo los renglones: el margen de los
  controles era `12,-4,12,12` y el de WPF es `12,-6,12,8`. Con eso y dos filas (botones y volumen
  arriba; progreso, tiempo y el pliegue ▾/▸ abajo) la imagen mide lo mismo que en WPF. No hizo falta
  subir el mínimo del recuadro. No se portó que el «%» del volumen se oculte cuando no entra.
  Los textos de los controles pasaron a `Textos.resx`.
- **Escenario.** `StageBoxView` dibuja borde y relleno (liso con transparencia, degradado
  vertical); la caja del Overlay conserva lo del operador y la desnuda usa la franja de siempre; el
  espejo lleva borde sin relleno. El diseñador de la Mac suma «Borde» y «Relleno» y el aviso de
  contraste con su botón, con la lógica en `StageDesignerViewModel` (compartido; el diseñador de WPF
  no se tocó). «Detalles» sale de «Qué falta en Mac».
- **Redondeo.** El `NumericField` de los segundos de entrada, cambio y salida tenía un decimal y
  `Math.Round(0,45; 1)` da 0,4 (redondeo del banquero). Ahora tienen dos, en WPF y en Avalonia.
- **Banco.** Muestras nuevas en los dos: `diapositivas-miniaturas` y `escenario-marcos`.
- ~~**Para la 28l:** el fondo propio de color o degradado de la canción en las miniaturas.~~ Ya
  andaba (ver la revisión, abajo).

**Revisión de la 28k (22/12/2026), lo decidido:**

- **La prueba que falló (del reloj, corregido).** `With_preview_first_a_picture_waits_on_the_PREVIEW_until_a_double_click`
  hace clic en una tarjeta de medios, no de diapositivas: las tarjetas nuevas no tenían nada que
  ver. Avalonia cuenta un doble clic si el segundo llega antes de 500 ms, medidos con el reloj real
  de la ventana en memoria; con la compu cargada, entre los dos clics de la prueba pasaba más. Nuevo
  `TestMouse` en las pruebas: el clic simple es el de siempre y el segundo toque de un doble lleva la
  hora del primero (se comprobó metiendo a propósito 0,8 s entre los dos: pasa). Lo usan todas las de
  doble clic de `MainWindowTests` (vista previa, Biblia, historial, canciones, playlist, placas,
  música, ancho de las pestañas de medios). Además, el `Click` de esas pruebas espera a que la
  ventana se acomode antes de leer dónde cliquear; eso destapó que en «Tiempos» el botón del
  cronómetro quedaba tapado por la barra de estado (la prueba pasaba o no según cuándo se acomodaba):
  ahora usa una ventana más alta, como la de las placas.
- **Miniaturas.** Capa por capa son las de WPF (fondo del tema o tablero, imagen, velo del brillo,
  atenuado, letra, tarjeta y barra o raya de sermón, cajas extra, pie). **El fondo propio de color o
  degradado de una canción ya se veía**: va dentro del tema de las diapositivas (`ShownSongTheme`),
  igual que en WPF; la tanda lo dio por faltante. Prueba nueva. **Costo (corregido):** la Mac
  dibujaba cada tarjeta en el momento de aparecer, así que un capítulo de 150 versículos se dibujaba
  entero mientras se armaba la grilla. Ahora hace lo de WPF: una tarjeta igual a otra ya dibujada sale
  enseguida (48 por vez, para que no parpadee al mover o duplicar), las nuevas cuando la compu está
  libre, y las escondidas (páginas de presentación, capítulo anterior y siguiente) no se dibujan. La
  imagen del tema se lee una vez a 480 de ancho para todas, y el fondo propio de la canción es uno
  solo (640 de ancho) para toda la grilla, como en WPF.
- **Windows.** `DrawNow()` sólo lo llama el banco: el programa no cambia. Los segundos de la
  transmisión con dos decimales sólo mejoran Windows (antes «Elegante» guardaba 0,45 como 0,4): se
  escriben con la coma o el punto de la compu como cualquier otro campo (el banco muestra «0,45») y
  un valor guardado con un decimal se lee igual. Se comprobó que la prueba falla sin el arreglo
  (vuelve 0,4) y se sumó una de la coma y el punto; «Elegante» ya estaba cubierto.
- **Controles del video bajo LIVE (corregido).** El ▾/▸ **no es nuevo**: Windows lo tiene igual
  (esconde el volumen y baja los botones a la fila del avance), así que se queda y no es diferencia.
  Lo que difería: en Windows los controles están siempre bajo LIVE, apagados sin video (tanda Q: el
  recuadro no cambia de alto al pasar a la Biblia) y el volumen, que también es el de la música, se
  usa sin video; la Mac los escondía. Ahora es igual, y el «%» se esconde cuando no entra (mismo
  cálculo que `VolumeRow_SizeChanged`: le tienen que quedar 80 a la barra). Plegado no esconde nada
  imprescindible: quedan los botones, el avance y la hora; el volumen vuelve con ▸.
- **Escenario.** Borde y relleno se dibujan con los mismos números que WPF y el diseñador ofrece lo
  mismo, con el aviso y su botón (lo comprueban `StageFrameTests`, que leen el código de WPF). Lo
  guardado lo lee el mismo `StageLayoutStore` de Core en los dos programas, con sus pruebas de ida y
  vuelta y de valores viejos o dañados (`StageFillTests`).
- **La tarjeta de sermón en la salida (corregido).** WPF la dibuja en el proyector, LIVE y PREVIEW
  (`SlideView.DressMainCard`); la Mac sólo en las tarjetas. Ahora la salida de la Mac tiene su
  `MainCard` con la alineación y la `MainRule`, con el mismo `ThumbnailDecor` que las tarjetas.
  Sin diseño propio no cambia nada (sin fondo y sin relleno): las demás muestras salen iguales.
- **Archivos.** `plan-mac.md` sigue en UTF-8 sin BOM, con los mismos saltos de línea que antes de la
  tanda y sin letras rotas en el bloque agregado. `MissingOnMac` y `MacPending` dicen la verdad
  («Detalles» salió y sus textos también). `pruebas-mac-beta.md` punto 22 suma el degradado propio,
  un capítulo largo, el sermón en pantalla y los controles sin video.
- **Banco.** `papelera` dependía del día (fechas y «quedan N días»): la papelera tiene ahora un reloj
  que los bancos fijan (`LibrarySamples.TrashNow`). Banco de WPF: 116 pantallas, iguales en dos
  corridas; contra las de la tanda cambian `papelera` (fecha fija), `transmision-estilos-transiciones`
  (la tanda la sacó antes de su commit de los decimales) y `escenario-marcos` (unos bytes: la tanda
  la sacó antes de su último commit; la revisión no tocó WPF). Avalonia: 131 muestras, iguales en
  dos corridas completas; contra las de la tanda cambian `principal`, `principal-mac`,
  `principal-recorrido`, `recorrido-biblia-mac`, `medio-imagen` y `medio-video` (los controles del
  video quedan bajo LIVE sin video, como en WPF), `papelera` (fecha fija) y
  `diapositivas-miniaturas` (a la vista igual).
- Corrida final: build sin advertencias; Core 2430, Presentation 824, Desktop 925 (922 pasan y 3
  salteadas), Ui 3, todo en verde.
- **Para lo que sigue:** cuenta regresiva (estilos), placas nuevas, diseñador de canciones y
  sermones, copias de seguridad, y la transmisión (lo que queda en «Qué falta en Mac»).

**Tanda 28l (22/12/2026), la cuenta regresiva igual que en Windows:**

- **Inventario.** La lógica ya era común: `Countdown`, `CountdownStyle`, `CountdownEnd`, y en
  `MainViewModel` guardar y leer lo elegido, el fondo, la acción en cero, «Cambiar sin reiniciar»
  (`KeepTime`) y la barra de pausa; la página de la transmisión (`OutputPage`) ya dibujaba el estilo y
  el fondo. Lo que faltaba era sólo de la Mac: (1) `SlideView` no aplicaba el estilo, (2) la ventana
  no ofrecía qué pasa en cero ni dónde sale, (3) tampoco el fondo propio, (4) ni «Cambiar sin
  reiniciar», (5) la pestaña de las herramientas no tenía la lista «Estilo» (su lista ya estaba en
  `MainViewModel.PanelCountdownStyles`). Nada más: lo demás de la cuenta (pausa, sumar tiempo,
  casilla 📡, escenario) ya era igual.
- **Estilos.** Las medidas (72 y 260 de alto, 150 para las palabras de cierre, el resplandor, la caja
  oscura `#B80C1018` con su relleno, el tamaño del número por el `ClockScale`, las mayúsculas) están
  ahora en `Core/Presentation/CountdownLook.cs`; `SlideView` de la Mac las usa (también el
  `Border` `CountdownPanel` nuevo del AXAML). Como salida, LIVE, PREVIEW, multivista y escenario son
  el mismo `ProjectedView`/`SlideView`, salen todos con el estilo; con la cuenta corriendo, cambiar
  el estilo la redibuja en el lugar, sin aparecer de nuevo (como WPF). WPF no se tocó: una prueba
  (`CountdownParityTests`) lee `SlideView.xaml(.cs)` y `CountdownWindow.xaml(.cs)` de WPF y compara
  medidas, colores, pesos, mayúsculas, la caja, los estilos listos y sus miniaturas, las opciones de
  cero, los textos y las reglas del fondo.
- **La ventana.** `CountdownWindow` de la Mac es la de WPF (900 de ancho, dos columnas, mismos textos
  en `Textos.resx` como `Cuenta.Ventana.*`). La vista previa **no es una réplica**: es el mismo
  `SlideView` de la salida con cinco minutos congelados (`PausedLeft`), así que no puede
  diferir del proyector. Toda la decisión salió de la ventana a `CountdownViewModel` (compartido):
  estilo, tipografías y colores, lugar, acción en cero y su medio, fondo y su medio, la casilla de la
  transmisión y `Keep()`. La biblioteca para elegir sale como `MenuRow` (`MainWindow.MenuOf`).
- **Distinto de WPF, a propósito.** (a) Las filas de la lista de «Elegir…» no llevan la miniatura de
  cada imagen (WPF las pone en el menú); la Mac usa el mismo menú de filas que el resto de sus menús.
  La vista previa sí muestra la imagen o el video elegido. (b) El campo de la tipografía es una lista
  editable de las fuentes de la Mac: las de Windows que no existen (Bahnschrift, Georgia, Consolas) se
  ven con la que las reemplaza. (c) La vista previa de la ventana de Windows pinta sobre negro; la de
  la Mac también (una diapositiva sin letra y transparente).
- **Pruebas.** `CountdownViewModelTests` (+28) y `CountdownKeepTimeTests` en Presentation
  (incluida la que prueba con el `MainViewModel` entero que «Cambiar sin reiniciar» deja el mismo
  `EndsAt`, o la pausa, con las palabras y el estilo nuevos), `CountdownLook` en Core,
  `CountdownStyleScreenTests`, `CountdownWindowTests` y `CountdownParityTests` en Desktop. Ninguna
  depende del reloj de la compu: la cuenta se fija con `PausedLeft`, un reloj inyectado al modelo o
  el momento exacto de la prueba.
- **Muestras.** Nuevas en los dos bancos: `cuenta-regresiva-moderno`, `-elegante` y
  `-logo-y-negro` (la ventana) y `salida-cuenta-regresiva-estilos` (la salida con los seis estilos y
  las palabras de cierre, hora congelada: `tests/pantallas-de-muestra/CountdownSamples.cs`, la
  compilan los dos). En WPF, `cuenta-regresiva` y `-en-marcha` pasaron de dibujarse a 520 de ancho a
  900, que es el real de su ventana (antes salían apretadas); ninguna otra muestra de WPF cambia.
  `escenario-marcos` de WPF cambia entre dos corridas sin tocar nada (lleva el reloj real en una
  caja): ya era así antes de esta tanda.
- **Archivos.** `MissingOnMac` ya no tiene «Cuenta» (ni sus dos textos), `MacPending` ya no tiene
  «Estilo», «Estilo de la cuenta regresiva» ni «La ventana completa…»; la ayuda del botón «⚙ Abrir la
  ventana…» de la pestaña dice lo mismo que en WPF. `pruebas-mac-beta.md` punto 23 y su sección 9.

**Revisión de la 28l (22/12/2026), lo decidido:**

- **Igualdad con WPF.** Revisado punto por punto contra `CountdownWindow.xaml(.cs)` y
  `SlideView.xaml.cs` de WPF: medidas, colores, resplandor, caja, escala, mayúsculas, estilos listos
  y sus miniaturas, las seis acciones en cero con sus frases, el filtro de la lista (sólo videos
  para «Poner un video»; la imagen elegida antes se suelta), los lugares, el fondo propio (uno de la
  biblioteca que ya no está vuelve a «el que esté puesto»; cerrar la lista sin elegir, también) y
  «Cambiar sin reiniciar» (`MainViewModel` toma la que corre con `running with {…}`: ni el final ni
  la pausa se mueven). Leer y guardar lo elegido es de `MainViewModel` (compartido), así que lo
  guardado en Windows se lee igual en la Mac; lo elegido que ya no está en la biblioteca lo resuelve
  `CountdownEnd.Effective`, también compartido. Salida, LIVE, PREVIEW, multivista y escenario son el
  mismo `SlideView`; la transmisión es la página compartida (`OutputPage`).
- **Corregido: la letra escrita a mano se perdía con Enter.** Las listas de letra son editables; la
  Mac tomaba lo escrito al salir del cuadro, y Enter aprieta «Proyectar» sin salir. WPF lee los
  cuadros en ese momento: la Mac ahora también (`TakeTypedFonts`). Prueba nueva, que falla sin el
  arreglo.
- **Corregido: «Grande» en la Mac.** Bahnschrift no existe en la Mac y no tenía reemplazo: quedaba
  la letra del sistema, cuyas cifras miden distinto (el número se corre cada segundo). Ahora es
  Helvetica Neue (viene en toda Mac, tiene la cara fina y cifras de un ancho), en
  `FontSubstitutes` y sólo en Mac. Consolas ya pasaba a Menlo (de ancho fijo); Georgia la Mac la
  tiene; Segoe UI pasa a Selawik, y una prueba nueva comprueba que sus diez cifras miden lo mismo en
  fina y en seminegrita. Queda en `pruebas-mac-beta.md` punto 23 para mirar en la Mac real.
- **Lógica duplicada (anotado, no movido).** La Mac decide todo en `CountdownViewModel`
  (Presentation); WPF sigue con la misma lógica en el código de su ventana
  (`CountdownWindow.xaml.cs`): qué fondo vale, la frase de cada acción, el filtro de la lista y qué
  se guarda. Es una copia paralela; la vigila `CountdownParityTests`, que lee el código de WPF. Pasar
  WPF al modelo compartido es una tanda propia (toca la ventana entera de Windows). Lo que hace la
  cuenta después (guardar, empezar, cambiar sin reiniciar, la acción en cero) ya era una sola
  lógica en `MainViewModel`.
- **Diferencias que quedan, a propósito.** (a) El menú «Elegir…» no tiene miniaturas: el menú de
  filas de la Mac (`MainWindow.MenuOf`) no lleva imágenes en ningún lado (tampoco el «Fondo» de las
  canciones); sumarlas es cambiar `MenuRow` y cargar las imágenes al abrir cada carpeta, para todos
  los menús. Queda para una tanda de menús. (b) Esas filas muestran la marca de «arriba de todo»
  como el resto de los menús de fondos de la Mac; la lista de la cuenta de WPF no la muestra.
  (c) En el banco de Avalonia en Windows, «Grande» y «Neón» se ven algo más gruesos que en WPF
  (Bahnschrift y Consolas en seminegrita); en la Mac no aplica, porque ahí son Helvetica Neue y Menlo.
- **Muestras de WPF.** La ventana de WPF mide 900 de ancho (`Width="900"`): dibujar
  `cuenta-regresiva` y `-en-marcha` a 900 es lo correcto, y el programa de Windows no cambió (ningún
  commit de la tanda toca `src/EcclesiaCast.App`). **`escenario-marcos` no lleva el reloj real:**
  sin proyección la caja de la hora dibuja la muestra fija «10:30» (`StageBoxText.Sample`), y en
  esta revisión salió igual byte a byte en tres corridas del banco. No hubo nada que fijar; lo de la
  tanda (y de la 28k) fue otra cosa, probablemente el banco sacado antes del último commit.
- **Corrida colgada.** No hay esperas sin tope: los bucles de las pruebas tienen límite de tiempo o
  de vueltas, y todo `ManualTweenClock` (el reloj de `Tweens`) va con `using`, así que el reloj
  vuelve siempre. (La causa se encontró en la revisión de la 28v: era la memoria.) Lo único que puede
  quedar esperando para siempre es `Modal.Run`, si una prueba abre una ventana de diálogo que nadie
  cierra. Ahora `Desktop.Tests` corre con
  `desktop.runsettings`: una prueba que pasa de 10 minutos corta la corrida y el colector «blame»
  escribe cuál era (en la salida y en `artifacts/TestResults/desktop/…/Sequence_*.xml`). Probado con
  una prueba trampa (un diálogo sin cerrar, límite de 30 s): cortó y la nombró. **Ojo:** el corte
  cierra el proceso de VSTest pero no el `EcclesiaCast.Desktop.Tests.exe` que lanza xUnit v3; ese
  queda vivo y con las DLL tomadas, y hay que cerrarlo a mano. Es muy probable que el «proceso
  girando» de las tandas anteriores fuera eso: uno que quedó huérfano al cortarse una corrida.
- **Tiempo de la corrida.** Sola en la compu, la corrida completa tardó 11 minutos (Desktop 10 m 54
  s); los 32 minutos fueron con otras cosas corriendo a la vez. Las pruebas de Avalonia comparten un
  único hilo, así que corren una detrás de otra: la que figura con 154 s
  (`ProgramRunTests.Starting_counts…`) tarda 6 s sola y el resto es espera de su turno. No hay nada
  barato para acortarla sin repartir `MainWindowTests` (337 s), que no se tocó.
- **Pruebas sin reloj real.** `CountdownStyleScreenTests` usaba la hora de la compu para la cuenta;
  ahora es una cuenta en pausa en un momento fijo. `CountdownKeepTimeTests` compara finales y
  pausas con el `MainViewModel` entero, que lee la hora real, pero no depende de cuánto pase.
- **Archivos.** La tanda no usó scripts: los archivos tocados conservan BOM y saltos de línea, sin
  letras rotas (las «Ã» de `Textos.qps-ploc.resx` son el pseudo-idioma). `MissingOnMac` y
  `MacPending` dicen la verdad: de la cuenta no falta nada (la transmisión, que la muestra en OBS,
  sigue en «Qué falta» por lo suyo).
- **Banco.** WPF: 120 pantallas, iguales byte a byte en tres corridas y a las de la tanda. Avalonia:
  135 muestras; entre dos corridas completas y contra las de la tanda sólo cambia
  `diapositivas-miniaturas`, a la vista igual (ya pasaba en la 28k: las tarjetas se completan
  cuando la compu está libre). Ninguna muestra cambió por los arreglos de esta revisión.
- **Corrida final:** build sin advertencias; Core 2432, Presentation 859, Desktop 961 (958 pasan y 3
  salteadas), Ui 3, todo en verde en las dos corridas completas (11 y 10 minutos).
- **Para lo que sigue:** placas nuevas, diseñador de canciones y sermones, copias de seguridad, la
  transmisión; y, cuando toque, miniaturas en los menús de la Mac y pasar la ventana de la cuenta de
  WPF a `CountdownViewModel`.

**Tanda 28m (22/12/2026), las placas de nombre:**

- **Qué había.** La lógica ya era común (`NamePlate`, `NamePlateStyle`, `NamePlateList` en Core;
  `MainViewModel.NamePlates` y `NamePlateDesignerViewModel` en Presentation, con editar, ordenar,
  «sólo en la transmisión», etiqueta y enlace), y `ProjectionViewModel` ya dejaba fuera del
  proyector la placa «sólo en la transmisión». Faltaba todo lo que se ve: el dibujo de los ocho
  diseños, las casillas y los campos de la pestaña, el ✏, «Limpiar», el menú y el arrastre de la
  lista, y las opciones de los diseños en «Diseñar…».
- **Los 8 diseños (commit 1).** `Desktop/Controls/NamePlateArt.cs` es el `NamePlateArt` de WPF
  portado pieza por pieza (mismos nombres de método, mismas medidas y colores). Lo que se puede
  compartir está en `Presentation/Services/NamePlateGlyphs.cs`: las formas de los íconos y de las
  esquinas de la tarjeta (el mismo texto de WPF) y los módulos del código QR (QRCoder). Se dibujan en
  el mismo `SlideView` (salida, LIVE, PREVIEW y multivista) con el `NamePlateArtHost` de WPF.
  Además `SlideView` de la Mac aprendió dos cosas de WPF que no tenía: la letra de la diapositiva se
  esconde mientras hay una placa (`WordsLayer`, como `CoverWords`) y el «Tamaño» del estilo agranda toda
  la placa (en WPF es `LayoutTransform`; aquí es una escala dibujada desde la esquina donde está la
  placa, con el mismo resultado). `NamePlateArtParityTests` lee `NamePlateArt.cs` de WPF y compara, por
  cada diseño y cada pieza, los márgenes, esquinas, colores, pesos de letra, opciones del estilo y
  números; y las formas de los íconos, una por una.
- **«Sólo en la transmisión» (commit 2), editar y ordenar (commit 3), etiqueta (4), QR (5).**
  Las casillas «Esta placa…» y «Todas…», la nota «sólo OBS» en la lista, el ✏ por fila con
  «Limpiar» y el aviso «Editando…», el menú del clic derecho (`NamePlateMenus.Saved`: Mostrar,
  Editar, Subir, Bajar) y el arrastre (`RowDrag`, como la lista de reproducción), y las filas
  «Etiqueta» y «Enlace QR» que sólo aparecen con los diseños que las dibujan. Los textos son de
  `Textos.resx` (`Placas.*`); los de ayuda de «Diseñar…» y del estilo pasaron a decir lo mismo que WPF.
- **Más de lo encargado.** (a) «Diseñar…» tenía sólo las opciones de la placa clásica: ahora lleva
  Diseño, Tamaño, 2.º y 3.er color, Ícono, Etiqueta, círculo, adornos y 2.ª letra, y muestra u
  oculta lo que cada diseño usa, como WPF (commit 6); recorrer los catorce estilos listos y guardar
  no cambia ninguno. (b) La página de la transmisión no dibuja los diseños: recibe una imagen
  (`PlatformServices.PlateArt`); en la Mac estaba vacío y ahora es `NamePlateArt.SavePng`, así que la
  transmisión recibe la misma placa (commit 7). «Placas» salió de `MissingOnMac` y de `MacPending`.
- **Lo que queda distinto.** (a) Una placa con video (la imagen de al lado) sigue mostrando la
  tarjeta sola en la salida, como antes: falta el reproductor chico de la fase 3 (los diseños listos
  nunca llevaron video, tampoco en WPF). (b) Las letras: Segoe UI, Georgia y Consolas no existen en la
  Mac; se ve la que las reemplaza (`FontSubstitutes`), así que el ancho de cada línea cambia un poco.
  (c) La transmisión no se ve adentro de la Mac (sigue en «Qué falta»): «sólo en la transmisión»
  hoy sólo saca la placa del proyector, y llega a OBS por la página.
- **Banco.** Muestra nueva en los dos: `salida-placas-disenos` (los ocho diseños, la etiqueta y el
  QR, sobre una letra, a 400×225). Las 120 de WPF que ya había salen iguales byte a byte que las
  de la revisión 28l.

**Revisión de la 28m (22/12/2026), lo decidido:**

- **Igualdad con WPF.** `SlideView.NamePlate.cs` de la Mac sigue a WPF paso a paso: la misma capa
  `WordsLayer` (texto, cajas extra y leyenda; la tarjeta de sermón de la 28k va adentro, como en
  WPF), el mismo `CoverWords` (en 200 ms al entrar, en el tiempo del aviso al salir, y sigue desde
  donde esté si se corta a mitad), y la letra vuelve sólo cuando la placa terminó de irse y no vino
  otra (`_plateVersion`). «Negro» es otra capa y no la toca; al cambiar de diapositiva las
  transiciones mueven `TextLayer`, no `WordsLayer`; una salida que se cierra y se abre nace sin placa.
  Los ocho diseños se leyeron uno por uno contra `NamePlateArt.cs` de WPF (que no cambió): mismas
  medidas, colores, pesos, foto o ícono, etiqueta, adornos y 2.ª letra; el QR sale de QRCoder con
  el mismo nivel (M), los mismos módulos, el margen claro que trae QRCoder (4 módulos) y oscuro sobre
  blanco siempre. LIVE, multivista y salida usan `Projection.NamePlate`, que ya deja afuera la placa
  «sólo en la transmisión» (`ProjectionViewModel`, compartido); PREVIEW no muestra placas en ninguno
  de los dos. «Diseñar…» muestra y esconde las mismas filas que WPF (`ShowOptionsFor`) y lee y
  guarda los mismos campos del estilo, que es compartido: lo guardado en Windows se lee igual.
  Ordenar, editar y guardar el orden son de `MainViewModel` (compartido); el arrastre usa `RowDrag`
  (un clic y el doble clic siguen siendo lo que eran) y suelta igual que `SavedPlatesList_Drop`.
- **Corregido: el «Tamaño» grande se salía de la pantalla.** WPF agranda la placa con
  `LayoutTransform`: a 200 % la placa se arma en la mitad del lugar y un nombre largo pasa a otra
  línea. La Mac la agrandaba dibujando, con todo el ancho: con un nombre largo la placa se salía por
  el costado. Ahora el ancho máximo es el lugar que queda al lado del margen dividido por el tamaño,
  que es lo que hace WPF. Prueba nueva con los nueve diseños en los tres lugares, que falla sin el
  arreglo (8 de 9).
- **Prueba nueva: la placa llega a la página de la transmisión.** Con un diseño listo y «sólo en la
  transmisión», el proyector y LIVE no la tienen; el estado de la página de las placas dice «arte»;
  `/api/placa` entrega un PNG del ancho que da WPF (780 la tarjeta con foto) con la esquina
  transparente; pedirlo de nuevo no lo vuelve a dibujar; otra placa borra el archivo anterior; al
  quitarla no hay imagen. No abre el puerto de verdad (pediría permiso al firewall de esta compu): se
  prueba lo que el servidor le pregunta al programa.
- **La imagen para la transmisión** se arma en el hilo de la interfaz, como en WPF (el servidor la
  pide con `OnUiThread`), sólo cuando cambia la placa o su estilo, y el archivo viejo se borra. Es
  una sola imagen por placa: barato. No se cambió.
- **Agregado a «Qué falta en Mac»: la placa con video.** Con un video al lado, el proyector de la Mac
  muestra sólo la tarjeta (falta el reproductor chico); la página de la transmisión sí lo pasa.
  Antes no lo decía en ningún lado.
- **Letras.** La nota de la tanda decía que Georgia no está en la Mac: sí viene con macOS. Segoe UI
  pasa a Selawik y Consolas a Menlo (`FontSubstitutes`, lo de la 28l); el resto, igual. Las cajas
  envuelven la letra (`MaxWidth` 1300 y `Wrap`, como WPF), así que un nombre largo no se corta.
- **Control+clic.** En la Mac el menú de una fila se abre con `ContextRequested`, como en las otras
  listas (Medios, Música, diapositivas). Si Avalonia no toma Control+clic como clic derecho, falta en
  todas las listas a la vez: se prueba en la Mac real (pruebas-mac-beta, punto 24) y, si falta, va
  una tanda chica para todas.
- **Sin cambios:** la codificación y los saltos de línea de lo que tocó la tanda están bien (todos
  LF en el repositorio, sin BOM nuevo ni letras rotas); `MacPending` y `MissingOnMac` dicen la
  verdad (sólo se sumó la placa con video). `diapositivas-miniaturas` de Avalonia salió igual en las
  corridas de esta revisión y sola sale siempre igual: lo que la cambiaba antes depende del orden de
  las pruebas (las tarjetas recuerdan lo que ya dibujaron, `SlideThumbnail.Drawn`); no se tocó.
- **Estado.** Build sin advertencias; Core 2432, Presentation 860, Desktop 1027 (+3 salteadas = 1030),
  Ui 3, en verde en dos corridas completas (Desktop 6 min 40 s; ninguna prueba pasó de 10 min ni
  quedó el proceso abierto). Banco de WPF: 121, iguales a las de la tanda y en las dos corridas.
  Avalonia: 136, iguales en las dos corridas; contra la tanda sólo cambió `que-falta-en-mac` (la
  línea nueva).
- **Para las tandas que siguen:** diseñador de canciones y sermones, copias de seguridad, la
  transmisión adentro del programa, la placa con video y, si la Mac real lo pide, Control+clic.

**Tanda 28n (22/12/2026), el diseñador de sermones** (rama `claude/mac-batch-28n-designer-149c21`,
sin push, sobre 1afaa9b):

- **Formatos de sermón** en el diseñador de la Mac (`SongDesignerViewModel`, compartido): «➕ Nueva
  diapositiva» en un sermón abre el menú de `SermonSlides.Formats` (mismos nombres y orden que
  WPF) y crea la diapositiva con `SermonSlides.Create` y el diseño del sermón; sólo «En blanco»
  abre para escribir. «• Viñetas» / «1. Números» (`Bullets.Toggle`, Enter con `Bullets.Enter`, que
  WPF hace también en canciones), «Aplicar formato a las de este tipo» (`SlideFormats.SameKind` /
  `CopyFormat`), «Restablecer diapositiva» con `SermonSlides.Restore`, título «Sermón: …», cuadros
  «Texto principal» / «Texto», el texto de un versículo con pasaje no se escribe, un sermón puede
  quedar sin texto propio y una diapositiva nueva con cuadros escritos se guarda. El diseñador
  dibuja los versículos como WPF (`SermonVerses.Shown`, la cita del formato Biblia y el tema de la
  Biblia) aunque todavía no los arme.
- **Corregido de paso:** `SlideView` de la Mac dibujaba los cuadros extra sin su cuadro de color ni
  su raya (sólo las miniaturas, desde la 28k, usaban `ThumbnailDecor.Box`): el título de una
  diapositiva de puntos salía sin su raya en el proyector. Ahora usa `ThumbnailDecor.Box`, como
  WPF usa `SlideDecor.Box`. `RenderBenchTests` leía esos cuadros como `Grid`: ahora busca el texto
  adentro; las medidas guardadas siguen iguales.
- **«Diseño del sermón»** (`SermonDesignWindow` de Avalonia sobre `SermonDesignEditor`, en
  `Presentation`). La de WPF no se tocó: `SermonDesignParityTests` lee su `.xaml.cs` y su `.xaml`
  y compara los tipos y bloques, los límites (16–260, ancho mínimo 200, margen 140, alto hasta
  1060), los colores con que empiezan el cuadro (#26/#40), la barra y el degradé (×0,55), los
  ángulos (0/45/90 y los cortes 22,5/67,5/112,5/157,5), «(retocado)», «Mi diseño», y los campos de
  las dos ventanas en el mismo orden con los mismos mínimos, máximos y pasos, y los textos.
- **Galería de looks** (`LookGalleryWindow` de Avalonia sobre `LookGalleryModel`). WPF agrupa con
  `GroupStyle`; en Avalonia los títulos de grupo son renglones apagados de la misma lista (sin
  elegir ni pasar el mouse). `LookGalleryParityTests` compara textos y reglas con el `.xaml.cs` de
  WPF. Renombrar y borrar un diseño propio usa `OwnSermonDesignSettings.Current`, igual que WPF.
- **Entradas:** `AvaloniaSongDesigner` abre las dos ventanas (antes «todavía no está») y le pasa el
  `SermonLook` al diseñador, que ahora tiene «🎨 Diseño…/Tema…» y «✏ Retocar…» abajo (lógica de
  `SongDesignerWindow.Look.cs` llevada a `SongDesignerViewModel.ChooseLook/EditTheme`; al guardar,
  las diapositivas no tocadas toman el diseño elegido) y abre el retoque solo cuando viene del clic
  derecho («Retocar el diseño del sermón…»). «➕ Diapositiva» de la ventana principal abre en un
  sermón los formatos (`SlideMenus.SermonFormats`), con la ayuda de WPF: sale de `MacPending`.
- **Queda (28n-bis):** los versículos de la Biblia dentro del diseñador y la lista de diapositivas del
  diseñador (ver el renglón del diseñador más arriba). «Qué falta en Mac» sigue con «Diseñador de
  sermones», ahora diciendo sólo eso. En Mac, «Versículos de la Biblia…» del diseñador hace la
  diapositiva para escribir el versículo a mano (lo que WPF hace sin Biblia instalada).
- **Muestras nuevas** en los dos bancos: `disenador-sermon`, `salida-sermon-formatos` (una por
  formato), `diseno-sermon` y `galeria-disenos` (datos de `DesignerSamples` y `SermonSamples`).
- **Estado.** Build sin advertencias; Core 2432, Presentation 923, Desktop 1083 (+3 salteadas = 1086),
  Ui 3, en verde (Desktop 10 min 30 s en total; ningún proceso quedó abierto). Banco de WPF: 125; las
  121 de la revisión 28m salen idénticas byte a byte (comparadas con una copia de 1afaa9b), más las 4
  nuevas. Una vez `escenario-marcos` salió distinta y en las dos corridas siguientes, igual: no se tocó
  nada de WPF ni de Core.

**Revisión de la 28n, lo decidido** (22/12/2026, rama `claude/mac-batch-28n-review-7c8735`, sin
push, sobre 0756dd2):

- **Misma biblioteca en los dos sistemas.** Prueba nueva `SermonLibraryRoundTripTests` sobre una
  base SQLite temporal: un sermón con los seis formatos (el versículo con su pasaje y una segunda
  versión) y un diseño con todos sus campos fuera del valor que tomaría solo (degradé, ángulo, sin
  fondo, letra de títulos y los cinco bloques con letra, tamaño, color, lados, negrita, cursiva,
  mayúsculas, cuadro y raya). Vuelve igual de la biblioteca; abierto en el diseñador de la Mac,
  mirando cada diapositiva y guardando, los textos y los `StyleJson` quedan letra por letra; aplicar
  formato y restablecer no borran lo escrito; el editor del diseño sin cambios devuelve el mismo
  diseño. **Arreglado** (8a8d58c): Avalonia lee colores escritos como `rgb(…)`, `hsl(…)` o `hsv(…)`
  y WPF no; «Diseño del sermón» de la Mac los tomaba y Windows habría perdido ese color. Ahora sólo
  toma `#…` o un nombre (`SermonDesignEditor.ReadOnBoth`), y la muestrita queda vacía como en WPF.
  Las otras ventanas de la Mac con colores escritos a mano (canciones, temas, escenario) aceptan
  todavía `rgb(…)`: viene de antes, queda anotado para una tanda de colores.
- **Paridad real.** Cada prueba que lee WPF se probó con trampas: cambiar a mano el mínimo del
  tamaño, el alfa del cuadro, un paso del campo, el grupo de un botón, un texto de la galería, la
  ayuda de «Volver a» o, del lado de Windows, el ancho mínimo de 200 hace fallar su prueba; todo
  devuelto. `SermonDesignParityTests` suma (a5c5113) los valores de arranque de los campos (Value,
  IsChecked, GroupName, pasos) y lo que la ventana dice desde el código (ayuda de «Volver a», el
  pedido de nombre y la pregunta Sí / No / Cancelar). La de la galería compara los textos y las
  reglas del `.xaml.cs` de WPF; su comportamiento lo cuidan `LookGalleryModelTests`.
- **Cuadros extra en el proyector.** `ThumbnailDecor.Box` es `SlideDecor.Box` de WPF punto por
  punto (mismo `box.Case ?? tema`, ajuste de la segunda versión, letra del tema). De las 136
  muestras de Avalonia de la 28m, 135 salen idénticas byte a byte en la tanda (canciones, Biblia,
  placas, tarjeta del sermón, transiciones, `cuadros-de-texto-extra`); sólo cambia
  `que-falta-en-mac`, a propósito.
- **Formatos.** Mismos nombres y orden que WPF; «Aplicar formato a las de este tipo» y
  «Restablecer diapositiva» cierran la escritura antes, como WPF, y no pierden lo escrito; viñetas
  y números con Enter igual. WPF no tiene deshacer en estas ventanas (sólo «↺ Volver a…»).
- **Vista previa y galería.** La vista grande es el `SlideView` de la salida sin animación; las
  tarjetas, `SlideThumbnail`, que se dibuja una vez por cambio cuando la compu está libre. Se
  redibuja en cada tecla, como WPF. Al cerrar no queda nada andando. **Arreglado** (41bb1ce): en la
  galería ↓ no pasaba del primer grupo al segundo e Inicio no hacía nada (los títulos de grupo son
  renglones apagados de la lista); ahora Inicio, Fin, ↑ y ↓ van de tarjeta en tarjeta por encima de
  los títulos, como en WPF.
- **Entradas.** Botones y menús abren lo mismo que en WPF con los mismos textos según canción o
  sermón. Control+clic: los menús de la Mac salen de `ContextRequested`; no se pudo confirmar si
  Avalonia lo levanta en la Mac con Control+clic. No se agregó nada a ciegas (podría abrir dos
  menús): queda para la Mac real (punto 25 de `pruebas-mac-beta.md`).
- **«Versículos de la Biblia…» en el diseñador** (b4a139c): el renglón dice «Versículo (para
  escribirlo a mano)», con una ayuda que dice que traerlos de la Biblia todavía no está.
  Desde «➕ Diapositiva» de la ventana principal, con una Biblia instalada, avisa «todavía no está»
  (`AvaloniaTextPrompt.AskVerses`); «Qué falta en Mac» decía que se escribía a mano: corregido
  (48b2708).
- **`escenario-marcos` de WPF.** Lo que cambia son 10 píxeles del borde de la «A» de «Aviso al
  pie» (diferencia máxima 13 de 255, invisible). La muestra no lleva hora real ni imágenes y el
  orden de las muestras es fijo. Salió distinta sólo en las dos corridas lanzadas por un script
  justo después de compilar la solución en una copia nueva; en 20 corridas más (sola, cuatro a la
  vez, con la compu cargada, recién compilada, desde otra carpeta, en segundo plano, con pausa
  antes) salió siempre igual. Es el dibujo de letras de WPF; no se encontró qué lo dispara. Fijar
  `TextHintingMode` daba una tercera imagen, así que no se tocó.
- **Archivos.** La tanda no dejó codificación rota ni saltos de línea mezclados (todo LF en el
  repositorio; las «Ã» son del pseudo-idioma). `MacPending` dice la verdad; «Qué falta en Mac»
  sigue con «Diseñador de sermones» diciendo sólo lo que falta.
- **Estado.** Build sin advertencias (también con `--no-incremental`); Core 2432, Presentation 939,
  Desktop 1085 (+3 salteadas = 1088), Ui 3, en verde (Desktop 12 min 59 s; ninguna prueba pasó de
  10 minutos y no quedó ningún proceso abierto). Bancos en tres corridas: WPF 126 y Avalonia 140.
  Contra la tanda cambia sólo `que-falta-en-mac` (el texto corregido). Inestables, todas a un nivel
  que no se ve: `escenario-marcos` (lo de arriba; igual en las corridas 2 y 3); `galeria-disenos`
  de WPF (2 o 3 píxeles de una esquina redondeada en la primera corrida; igual en la 2 y la 3);
  `galeria-disenos` de Avalonia (20 a 40 píxeles sueltos por corrida, en las esquinas de la
  tarjeta elegida y el borde de algunas letras; no se encontró la causa); `principal-recorrido` y
  `recorrido-biblia-mac` (diferencias de 1 sobre 255, ya variaban antes de la tanda). Corrida
  dentro de la tanda completa, además, `galeria-disenos` y `diseno-sermon` de Avalonia cambian
  unos píxeles (dependen del orden de las pruebas, como `diapositivas-miniaturas`).
- **Para la 28n-bis:** `AskVerses` en Mac (arregla también la ventana principal); al tenerlo,
  sacar `SongDesignerViewModel.SermonFormatRow` y sus dos textos; la sección «Versículos» del
  diseñador; la lista de diapositivas del diseñador (Supr, Duplicar, Eliminar, arrastrar,
  copiar y pegar formato); después sacar «Diseñador de sermones» de `MissingOnMac`.

**Tanda 28n-bis, lo hecho** (22/12/2026, rama `claude/mac-batch-28n-bis-designer-b6fd88`, sin push,
sobre dab2785): el diseñador de canciones y sermones queda completo.

- **Versículos de la Biblia en el diseñador.** `AvaloniaTextPrompt.AskVerses` abre la ventana
  `VersesPromptWindow` (el pasaje, versículos por diapositiva, formato del sermón o de la Biblia,
  versión y segunda versión; un pasaje que no existe se dice debajo y la ventana sigue abierta,
  como la de WPF). Eso arregla también «➕ Diapositiva» de la ventana principal. La lógica de
  `SongDesignerWindow.Verses.cs` de WPF (agregar, sacar, editar, extender, formato del pasaje,
  adoptar los versículos viejos al abrir) vive ahora en `SongDesignerViewModel.Verses.cs`
  (Presentation, sin Avalonia); la ventana sólo pide y dibuja. El renglón del menú de formatos
  vuelve a llamarse «Versículos de la Biblia…» (`SermonFormatRow` y sus dos textos, fuera); sin
  ninguna Biblia instalada hace lo que Windows: una diapositiva de versículo para escribir a mano
  y el botón «➕ Agregar pasaje…» apagado, con «No hay una Biblia instalada». Pestaña
  «Versículos» sólo en una diapositiva de versículo, como en WPF.
- **Lista de diapositivas.** `SongDesignerWindow.SlideList.cs`: Supr (⌘ + borrar en Mac, como el
  resto de las listas; el borrar solo no hace nada), clic derecho o Control + clic con «Duplicar»,
  «Eliminar» (con «Supr» al lado, escrito como cada teclado lo dice; para eso `MenuRow` tiene
  `Gesture`) y, en un sermón, «Copiar formato de «…»», «Pegar formato…» y «Pegar formato en todas
  las de «…»»; arrastrar con una raya de 3 puntos donde va a caer (`PlaylistGestures.DropPoint`,
  la misma cuenta que WPF) y la lista que se desplaza en los bordes. Nada se guarda hasta
  «Guardar». Control + clic: en la Mac, además de `ContextRequested` (que Avalonia puede o no
  levantar con Control + clic), la lista lo lee ella misma y abre el menú una sola vez; sigue sin
  probarse en una Mac real (punto 25).
- **Paridad con WPF.** `SongDesignerListParityTests` lee `SlideList.cs` y `Verses.cs` de WPF:
  filas y orden del menú, el atajo, las condiciones de Supr, la distancia del arrastre (8), el
  cálculo de la raya y de dónde cae, los textos de las preguntas y avisos, qué botón se apaga con
  qué; compara los controles de la pestaña «Versículos» y de la ventana de la pregunta con los de
  los `.xaml` (mismo orden, mismos textos, mismos límites).
- **Pruebas sin reloj.** `SongDesignerVersesTests` (Presentation, 27) y `SongDesignerVersesWindowTests`
  y `SongDesignerListWindowTests` (Desktop): agregar, sacar, editar, extender, formato, duplicar,
  eliminar, mover, marcas de «editado» que acompañan a su diapositiva, menú, Supr, clic derecho,
  Control + clic en Mac y la ida y vuelta por SQLite (lo que guarda el diseñador lo lee igual
  `SermonVerses.Passages`, y abrirlo y guardarlo sin tocar no cambia una letra).
- **Muestras.** Nuevas en los dos bancos: `disenador-sermon-versiculos` (el diseñador sobre un
  sermón con Juan 3:16-18, en la pestaña «Versículos») y `pregunta-versiculos`. Las 125 muestras
  de WPF de dab2785 salen idénticas byte a byte (también `escenario-marcos`, esta vez).
- **«Qué falta en Mac».** Sale el renglón «Diseñador de sermones» (y sus dos textos): no falta
  nada del diseñador de WPF que se pueda probar sin una Mac real. `MacPending` no tenía ningún
  texto de esto, así que no cambia.

**Revisión de la 28n-bis, lo decidido** (22/12/2026, rama `claude/mac-batch-28n-bis-review-1361ba`,
sin push, sobre 221f094):

- **Versículos: sin cambios de lógica.** `SongDesignerViewModel.Verses.cs` sigue línea por línea a
  `SongDesignerWindow.Verses.cs` de WPF (agregar, llenar una «Versículo» sin pasaje, sacar, editar,
  otro capítulo, otra cantidad por diapositiva o versión, ＋1 antes y después, formato del pasaje,
  copiar y pegar formato) y usa sólo `Core` (`SermonVerses`, `SermonSlides`, `SlideFormats`), sin
  copias. La pregunta del pasaje (`PassageProblem`, versiones, la última elección) es la de
  `MainViewModel.Sermons.cs`, que Windows y Mac comparten: referencias mal escritas, pasajes que
  cruzan capítulos, un pasaje que falta en la segunda versión (queda sin segunda, como en WPF) y
  sin Biblia (botón apagado, «Versículos de la Biblia…» hace la diapositiva a mano) se comportan
  igual. `VersesPromptWindow` es la de WPF campo por campo.
- **«Efesios 2:8» del sermón de ejemplo.** WPF también lo lee como pasaje al abrir
  (`SermonVerses.Adopt`, la misma función, en su `SetUpVerses`). La única prueba vieja que tocó la
  tanda es `SermonDesignerTests.New_slide_offers…`, la que la revisión de la 28n pidió ajustar al
  sacar `SermonFormatRow`; no se aflojó: ahora compara los nombres de WPF. Adoptar sólo agrega la
  referencia guardada; no cambia el dibujo (las 140 muestras viejas de Avalonia salen iguales).
- **Arreglado** (28484bb): una copia (Duplicar) de una diapositiva vacía que quedaba vacía se
  guardaba en la Mac; WPF no guarda una sección nueva vacía (`Id == 0`). Las diapositivas que pone
  la lista (versículos, copias) cuentan como nuevas (`_added`). Prueba
  `A_copy_of_an_empty_slide_is_not_kept_on_Guardar_as_in_WPF`.
- **Arreglado** (6c27f33), la lista de diapositivas:
  - Supr: la bandera que evita borrar de más con la tecla apretada se soltaba sólo si la tecla se
    soltaba en la lista; si el teclado había salido de ella, el siguiente Supr no hacía nada. Ahora
    se suelta en toda la ventana y al dejar la ventana. Prueba `Supr_let_go_outside_the_list…`.
    Borrar la última diapositiva y la falta de confirmación son como en WPF (que tampoco pregunta).
  - Control + clic: sale el manejador propio; el menú viene sólo de `ContextRequested`, como en
    Medios, Música y las diapositivas. Así nunca se abre dos veces; si en la Mac real Control + clic
    no abre el menú, falta en todas las listas a la vez (punto 25 de las pruebas).
  - Arrastre: la lista se desplaza a 30 del borde y de a 10, como la lista del diseñador de WPF
    (`SlideGestures.DesignerListScrollEdge/Step`); los 36/12 de la tanda son los de la grilla de
    diapositivas, no los de esta lista. La paridad lo lee del código de WPF. Arrastrar suelta el
    mouse antes de soltar, así que no hay clic ni doble clic (la lista no hace nada con doble
    clic), y el orden nuevo se guarda (prueba de ida y vuelta por SQLite).
- **Arreglado** (3592df8): la pestaña «Versículos» tenía renglones muy altos (el relleno de
  Avalonia) y el lápiz de «✏ Editar pasaje…» salía como una raya (sin letra para ✏). Ahora los
  renglones van tan juntos como en WPF (`Padding 5,1`, como la búsqueda) y el lápiz es
  `PencilSign`, como el tacho de «🗑 Sacar».
- **Revisado sin cambios:** copiar y pegar formato (mismos textos y condiciones que WPF; pegar en
  todas termina lo que se escribía antes y no toca las palabras); ida y vuelta (lo que guarda la
  Mac lo lee `SermonVerses.Passages` igual que Windows, con referencia y versión, y al revés porque
  la lectura es la misma); diseñador de canciones y sermones contra WPF (botones, pestañas y
  manejadores del `.xaml`: no falta nada, así que «Diseñador de sermones» queda fuera de
  `MissingOnMac`); codificación y saltos de línea (todo LF en el repositorio, sin letras rotas).
  Los dos primeros commits de la tanda no quedaron cortados limpio; no se reescribieron.
- **`galeria-disenos` de Avalonia.** En corridas sueltas del banco sale siempre igual; cambia
  (junto con `diseno-sermon`) sólo entre la corrida completa de pruebas y la suelta: depende del
  orden de las pruebas, como `diapositivas-miniaturas`. No se buscó más.
- **Estado.** Build sin advertencias; Core 2432, Presentation 968, Desktop 1108 (+3 salteadas),
  Ui 3, en verde. Bancos: WPF 127 (las 125 de antes iguales y las 2 nuevas), iguales en las
  corridas 2 y 3 (la 1.ª después de compilar cambia unos píxeles de `escenario-marcos` y
  `galeria-disenos`, lo ya conocido); Avalonia 142, iguales en dos corridas; contra la tanda sólo
  cambia `disenador-sermon-versiculos` (los renglones y el lápiz).
- **Para la tanda siguiente** (copias de seguridad): nada pendiente de esta; en la Mac real,
  Control + clic y lo fluido del arrastre (punto 25).

**Tanda 28o, las copias de seguridad como en Windows** (22/12/2026, rama
`claude/mac-batch-28o-backups-eae78b`, sobre 06a75d4, sin push):

- **Inventario.** WPF tiene cuatro ventanas (`BackupExportWindow`: qué archivos van, por pestaña,
  con su peso; `BackupRestoreWindow`: qué trae la copia, qué traer, sumar o reemplazar;
  `BackupConflictsWindow`: lo que ya está con el mismo nombre, con filtros, miniaturas y «Con…»;
  `BackupProgressWindow`: barra y «Cancelar») y `BackupDialogService` que las encadena; la lógica
  ya era común (`LibraryPackage`, `LibraryMerge`, `ConflictFilter`, `RestoreModels`,
  `DatabaseBackup`). Además, al arrancar después de restaurar, WPF pregunta por los archivos que
  faltan (`FindMissingFiles(afterRestore: true)`); la Mac no lo hacía. La copia antes de
  actualizar ya estaba en los dos (`CreateBeforeUpdate`); copia automática y aviso de copia vieja
  no existen en Windows: no se agregaron.
- **Lo hecho** (ce26853). `BackupDialog` (Presentation, el de la Mac) sigue paso a paso a
  `BackupDialogService`: guardar con archivos (elegir grupos → diálogo de la Mac → barra →
  aviso con lugar, tamaño y lo que no se pudo leer); restaurar (revisar en un temporal, «más
  nueva», qué trae, qué traer, sumar o reemplazar todo o en parte con su pregunta, conflictos con
  miniaturas sacadas del paquete, barra) y «Buscar archivos que faltan» también con barra. Lo que
  WPF tiene en el code-behind de sus ventanas pasó a modelos compartidos para la Mac
  (`BackupExportViewModel`, `BackupRestoreViewModel`, `BackupConflictsViewModel`); WPF quedó como
  estaba y `BackupWindowsParityTests` lee su código (textos, orden de las clases, de los botones y
  de las opciones de cada renglón, tamaños, fechas). Las ventanas Avalonia
  (`Backup{Export,Restore,Conflicts,Progress}Window`) salen por `IBackupWindows`
  (`AvaloniaBackupWindows`, con `Modal.Run`); la de progreso corre el trabajo aparte, la ✕
  cancela y espera a que pare. Al arrancar después de restaurar, la Mac pregunta por lo que falta
  cuando ya está la ventana (el selector de carpetas necesita una) y recarga medios, logos y
  música (`MainViewModel.ReloadAfterRelink`, que también usa «Buscar archivos que faltan»;
  Windows igual). Todos los textos en `Textos.resx` (`Copias.*`); `textos-sueltos.txt` bajó 22.
- **Entre Windows y Mac** (6c84491). `PortablePath` (Core) suma `IsFullPath` (una ruta de
  Windows o de Mac es un archivo en los dos sistemas), `Composed`/`Names`/`SameName` (nombres
  sin distinguir mayúsculas ni cómo se escribió el acento, NFC/NFD). `LibraryPackage`: una ruta
  `/Users/…` cuenta como archivo en Windows (antes no aparecía en «faltan»), «Buscar archivos que
  faltan» encuentra «Canción» aunque el disco lo dé con el acento aparte, y nunca se busca acá un
  archivo de la ruta del otro sistema (en Windows «/Users/x» se leería como `C:\Users\x`; desde
  el commit de arreglo de abajo, tampoco al guardar ni al contar los que faltan).
  `LibraryMerge`: los nombres se comparan con una intercalación propia (`ECNAME`: NOCASE después
  de componer los acentos; con nombres escritos igual es NOCASE), así un medio o canción de la
  Mac es «el mismo nombre» que el de Windows al sumar y al reemplazar; el fondo de un tema se
  compara por nombre de archivo con las dos barras. Con texto ya compuesto (lo de Windows) nada
  cambia.
- **Nada a medias.** Se garantiza como en Windows: todo se arma aparte (`.pending.part`, archivos
  `.part` en `medios`) y se mueve al final; si se cancela o falla, se borra lo que esa corrida
  escribió y la biblioteca abierta no se toca. El cambio de la base abierta es el de siempre: al
  arrancar, antes de abrirla (`Composition.PrepareLibrary`). Pruebas: cancelar con la barra a
  mitad de los archivos (sumando y reemplazando todo), una falla al crear `medios`, cancelar al
  guardar.
- **Pruebas.** `BackupDialogTests` (Presentation, 27, siempre en carpetas temporales de cada
  prueba): guardar con y sin grupos, cancelar, qué dice la ventana de restaurar, reemplazar todo o
  en parte, sumar sin y con conflictos, ida y vuelta guardando acá y restaurando en otra carpeta
  de datos, copia de Windows (rutas `C:\`, `\\SERVIDOR`) y de Mac (rutas `/Users`, nombres NFD),
  faltantes después de restaurar. `LibraryMergeTests` (+3), `LibraryPackageTests` (+1) y
  `PortablePathTests` (+14) en Core.
  `BackupWindowTests` (Desktop, 8) y `BackupWindowsParityTests` (8). Muestras nuevas en los dos
  bancos con `pantallas-de-muestra/BackupSamples.cs`: `copia-guardar`, `copia-restaurar`,
  `copia-conflictos`, `copia-progreso`.
- **Distinto de lo encargado.** Los puntos 1 a 5 van en un solo commit: comparten
  `BackupDialog`, que es una sola cadena como el servicio de WPF. «El aviso final de qué se
  trajo» no existe en Windows (registra los números en el log y, al reabrir, dice «Se restauró la
  copia de seguridad» con dónde quedó la biblioteca de antes): la Mac hace lo mismo.
- **Qué falta en Mac:** sale «Copias de seguridad» (y sus dos textos, y la clave vieja
  `Copias.Restaurar.Archivos`). `MacPending` no tenía nada de las copias.
- **Para mirar en la revisión.** Los renglones con casilla de la ventana de restaurar son 2
  píxeles más altos que en WPF (la casilla de Avalonia); el filtro por tipo usa `ToString()` del
  renglón. La intercalación `ECNAME` reemplazó a `NOCASE` en todas las consultas de
  `LibraryMerge` (también las de categoría de medios).
- **Estado.** Build sin advertencias. `dotnet test` completo: Core 2450, Presentation 986, Desktop
  1128 (+3 salteadas), Ui 3, en verde. Bancos: WPF 131 (las 127 de antes idénticas a 06a75d4 en
  las dos corridas, también `escenario-marcos` y `galeria-disenos`, y las 4 nuevas); Avalonia, las 4
  nuevas comparadas lado a lado con WPF.
- **Para la demo de Mac:** era la última tanda de «Qué falta en Mac» de pantallas nuevas; queda la
  transmisión adentro del programa. En la Mac real, la sección 3 de
  [pruebas-mac-beta.md](pruebas-mac-beta.md) (ida y vuelta con Windows incluida).

**Revisión de la 28o, lo decidido** (22/12/2026, rama `claude/mac-batch-28o-review-8ef596`, sin
push, sobre b776d4f):

- **Windows no cambia con sus datos (demostrado).** `NamesAsBeforeTests` (Core) escribe las reglas
  de antes de la 28o (NOCASE de SQLite y `Trim().ToUpperInvariant()`) y corre contra ellas: 18
  pares de nombres de Windows (mayúsculas, acentos, «ñ», «ü», espacios de más, tabulador, «ß»,
  ligaduras), 20 000 nombres al azar compuestos (NFC) comparando igual/distinto y el orden, y
  cada par por una suma entera (qué se pregunta, cómo se llama cada uno, la letra de cada uno) y
  por una playlist que busca por nombre. Todo da lo mismo que antes. La única unión nueva es la
  buscada: el mismo nombre con el acento escrito aparte; se pregunta («ya está», como «Canción» y
  «CANCIÓN» siempre), la sugerencia trae las dos, y «Reemplazar» en dos de la copia contra una de
  acá pisa una sola (la otra viene como copia). Ninguna se pierde. Queda una diferencia
  invisible con datos de Windows: dos nombres escritos los dos con el acento aparte que sólo
  difieren en la mayúscula de la letra acentuada ya no son iguales en SQL (con eso se suman en
  vez de juntarse; no pierde nada).
- **Arreglado (88f7d12): nombres de archivo que trae una copia.** El archivo se guardaba en
  `medios` con el nombre tal cual: un archivo de la Mac llamado «¿Quién es?.jpg» hacía fallar
  **toda** la restauración en Windows (probado sin el arreglo), y una copia armada a mano con
  «C:fuera.jpg» escribía fuera de la carpeta (en Windows «C:x» es una ruta), «..» apuntaba a la
  carpeta de arriba. `LibraryPackage.SafeFileName` cambia por «_» lo que este sistema no acepta,
  saca el punto o espacio final y antepone «_» a «CON», «NUL»… en Windows; un nombre que Windows
  acepta queda igual (probado). Vale al poner los archivos y al sacarlos para las miniaturas.
- **Arreglado (37fb1d3): sumar dos veces una copia de la Mac sin sus archivos.** La 28o hizo
  que una ruta `/Users/…` contara como archivo también al comparar conflictos, y sin el archivo
  para pesar salía «distinto»: la segunda vez se traían de nuevo medios, logos y música como
  «(copia)». Vuelve a compararse por el texto, como antes, cuando la copia no lleva el archivo y
  la ruta es del otro sistema; con el archivo adentro se pesa (lo nuevo de la 28o). Con rutas de
  este sistema, igual que antes.
- **Arreglado (8666773): la pregunta de «faltan archivos» en la Mac.** Iba en un `Post` aparte y
  los avisos del arranque en otro: como la pregunta espera en un bucle anidado, los avisos podían
  salir encima. Ahora van en el mismo, la pregunta primero; sale una sola vez (sólo si
  `PrepareLibrary` cambió la base).
- **Renglones de «Restaurar desde una copia».** Margen 3 en vez de 4 en la casilla de Avalonia:
  los renglones caen a la misma altura que en WPF (comparación lado a lado). Cambia la muestra
  `copia-restaurar` de Avalonia.
- **Nada a medias, revisado.** Cancelar, error al crear `medios`, «más nueva», versión vieja
  (migra un temporal; la base vieja se migra al arrancar), y ahora una copia rota por dentro
  (prueba nueva, sumando y reemplazando todo): la biblioteca queda igual byte a byte, sin
  `.pending` ni archivos en `medios`. El cambio de la base abierta es el de siempre
  (`ApplyPendingRestore` antes de abrirla, en Windows y Mac).
- **Ida y vuelta (`CopyRoundTripTests`).** Biblioteca completa (canciones, sermón con diseño,
  versículos y tema propio con fondo, Biblia, temas, medios de todo tipo con miniatura, logos,
  música, playlists, placas, cuenta regresiva y ajustes) de Windows a «la Mac» (rutas `/Users/…`,
  nombres NFD) y de vuelta: cada renglón de cada tabla y cada archivo byte a byte iguales; la
  copia de la Mac sumada a la biblioteca de la que salió no trae nada; lo que la Mac no llevó
  falta en Windows y «Buscar archivos que faltan» lo encuentra aunque el nombre esté en otras
  mayúsculas.
- **Paridad probada.** Cambiar un texto de WPF (`BackupDialogService`) y uno de la Mac
  (`Textos.resx`) hizo fallar 2 pruebas de `BackupWindowsParityTests`; devueltos, verde.
  `MissingOnMac` y `MacPending` dicen la verdad. `pruebas-mac-beta.md`: sección 3 con «una sola
  vez», sumar dos veces y el nombre con «?» de la Mac a Windows; sección 9 reescrita con la lista
  exacta de «Qué falta en Mac». Las tandas 28f a 28o ya tenían su punto en la sección 4.
- **Codificación:** sin sed ni texto roto; todo UTF-8 con LF en el repositorio.
- **Visto y no tocado (de antes, compartido con Windows):** en los conflictos de logos,
  `image: Kind == 1` toma por imagen a los logos de video (`LogoKind.Video` = 1) y no a los de
  imagen: la miniatura del logo de la copia no se ve. Las playlists no tienen «ya está»: sumar dos
  veces la misma copia las trae de nuevo con «(copia)».
- **Estado.** Build sin advertencias. `dotnet test` completo: Core 2527, Presentation 988, Ui 3 en
  verde; Desktop 1127 + 1 falla (`DialogKeyTests.The_search_loads_with_a_double_click`, la
  inestable anotada en la revisión de la 28k: pasó sola tres veces) y en la segunda corrida
  entera 1128 (+3 salteadas), en verde. Bancos: WPF 131 en tres corridas, iguales salvo
  `escenario-marcos` y `galeria-disenos` (las inestables conocidas); Avalonia 146 en dos
  corridas, igual salvo `recorrido-biblia-mac` (los recorridos, ±1, de antes). Cambió a
  propósito sólo `copia-restaurar` de Avalonia.

**Revisión de la 28p, lo decidido (23/12/2026, rama `claude/mac-batch-28p-review-380957`).**

- **Arreglado (a8f5d74): en una Mac Retina la ventana salía el doble de grande cada vez.** Avalonia
  informa todas las pantallas de una Mac en puntos y con escala 1 (`Screens.mm`), pero la ventana
  tiene escala 2. El tamaño se guardaba en pixeles y se leía como puntos. Ahora se ajusta con la
  escala de la propia ventana, ya abierta. `DisplayInfo.Scale` en una Mac es siempre 1: no sirve
  para saber si una pantalla es Retina.
- **Arreglado (2658f47): tamaño mínimo.** Los 260×180 de WPF cuentan el marco; en Avalonia son sólo
  el interior. Con 225 % o más, «Tamaño: 640×360» perdía la forma. Ahora 244×141.
- **Cambiado (d5a64e7): un solo reproductor por video de placa.** Cada vista decodificaba el suyo.
  Medido con un video de 1080p a 30 cuadros, sin dibujar en pantalla: una vista 37 % de un núcleo y
  243 MB; tres, 84 % y 602 MB. Compartido (`PlateVideo`), tres vistas dan 35 % y 251 MB. El
  `MediaElement` de WPF no se midió: hay uno por vista, pero sus cuadros no pasan por la memoria.
  Se pausa cuando ninguna vista lo mira y se cierra con la última. En el registro es «Video de la
  placa».
- **Revisado sin cambios.** De ventana a pantalla y al revés (también en medio del fundido), cerrar
  con la ✕, Escape y doble clic, cierre del programa (`ShutdownMode.OnMainWindowClose` cierra la
  ventana sin dejarla cancelar), pantalla desconectada. `KeepShapeWhileSizing` es sólo código
  agregado, que WPF no llama. `setContentAspectRatio:` recibe un `NSSize` (dos `double`) y no
  devuelve nada: la firma es correcta.
- **Documentos.** La guía decía que en la Mac no se puede elegir qué restaurar: ya se puede desde la
  28o.

**Tanda 28q, lo decidido (23/12/2026, rama `claude/mac-batch-28q-spelling-c06571`).**

- **Biblioteca:** `WeCantSpell.Hunspell` 7.0.1, toda en .NET: nada nativo que firmar en la Mac. Sólo
  la usa `Desktop` (`Platform/HunspellWords.cs`), así el instalador de Windows con WPF no crece.
- **Diccionario:** `es_AR` de LibreOffice, sin cambios. Es el que acepta el voseo y también el tuteo;
  `es_ES`, `es_MX` y `es_CO` marcan «tenés». `es_GQ`, el más completo, da por buenas «Corazon»,
  «Jose» y «Paraiso» sin tilde. Lo que a `es_AR` le falta («podés», «vuestro», «ríndete», «Emanuel»,
  nombres de la Biblia) está en una lista propia, `Assets/Spelling/palabras-iglesia.txt`.
- **Dónde está cada cosa:** partir en palabras y las marcas, en `Core/Spelling`; el corrector
  (`ISpellChecker`), en `Presentation`; el subrayado y el menú, en `Desktop/Controls`. Las palabras
  de la iglesia van en el mismo `diccionario.lex` que usa WPF, junto a la biblioteca.
- **No se marcan:** los renglones de etiqueta (`[Coro]`) y de acordes, los links, los correos, lo que
  tiene números y lo escrito todo en mayúsculas (Windows tampoco lo marca).
- **Distinto de WPF:** no marca el voseo, que el corrector de Windows marca casi siempre; la ventana
  de comentarios se revisa en español (en WPF no fija idioma); y el diccionario no depende de
  Windows. El menú de copiar y pegar de todas las cajas, que Avalonia trae en inglés, está en el
  idioma del programa.
- **Medido en la notebook, sin abrir ventanas** (`artifacts/ortografia.txt`, lo escribe
  `SpellCheckingTests`). Abrir el diccionario: 70 ms, con la primera palabra y en otro hilo. Una
  canción de 1.657 letras se revisa entera en 3 a 35 ms y un sermón de 47.740 letras en 19 a 82 ms,
  siempre en otro hilo; al escribir, sólo el renglón que cambió. Escribir una letra, con el cuadro
  dibujado: canción, 9 a 12 ms sin corrector y 8 a 12 con él; sermón, 35 sin corrector y 33 a 38 con
  él. Las sugerencias tardan 11 a 132 ms, también en otro hilo.
- **Peso:** 1,1 MB en el disco (diccionario 880 KB, biblioteca 218 KB); comprimido, unos 330 KB.

**Revisión de la 28q, lo decidido (23/12/2026, rama `claude/mac-batch-28q-review-3dd996`).**

- **`diccionario.lex` guardado como «Unicode» (UTF-16):** la palabra nueva se agregaba en UTF-8 y se
  perdía. Ahora se agrega en la codificación que tiene el archivo, y un archivo vacío recibe su marca.
  WPF lee los dos formatos, pero al agregar tiene la misma falla, y además pega la palabra nueva a la
  última si el archivo no termina en un renglón nuevo. En WPF no se tocó.
- **El archivo tomado por otro programa** (un antivirus, una copia): se lee aunque esté abierto para
  escribir y, si no se pudo, se prueba de nuevo en cada revisión. Antes, las palabras de la iglesia
  quedaban marcadas hasta cerrar el programa.
- **Dos clics derechos seguidos** abrían dos menús, porque las sugerencias tardan. Vale el último
  clic. Si las sugerencias fallan, el menú se abre igual, con Cortar, Copiar y Pegar.
- **Mirado y bien:** cerrar la ventana en medio de una revisión no deja cajas en memoria; una palabra
  de 100.000 letras se revisa en 6 ms y no se le buscan sugerencias; un solo renglón de 700.000
  letras, en 0,8 s, en otro hilo; reemplazar junto a emojis y con acentos descompuestos deja el
  cursor al final de la palabra y se deshace y rehace de a un paso.
- **La página web:** la lista de `sitio/mac.html` es la de `MissingOnMac.cs`, título por título, y una
  prueba las compara. Quien saque algo de una lo tiene que sacar de la otra.

**Tanda 28r, lo decidido (23/12/2026, rama `claude/mac-batch-28r-web-windows-cb26a4`).**

- **El camino:** WebView2 sin ventana propia («visual hosting», `CoreWebView2CompositionController`):
  dibuja en un visual de Windows que no está en ninguna ventana, la captura de Windows
  (`GraphicsCaptureItem.CreateFromVisual`) toma sus cuadros y se copian a un `WriteableBitmap` de
  1920×1080 y a otro de 960×540. `WebLiveFeed` los reparte: la salida usa el entero y las vistas de
  hasta 960 píxeles, el chico. La página se dibuja siempre a 1920×1080.
- **Medido en la notebook** (Ryzen AI 7 350, pantalla al 125 %, sin ninguna ventana visible, muestras
  de 5 s, % de un núcleo; salida, LIVE y PREVIEW dibujando a la vez):

  | | Cuadros por segundo | Programa | Navegador |
  |---|---|---|---|
  | WPF, página quieta | 0 | 3,7 % | 0,3 % |
  | Avalonia, página quieta | 0 | 0,3 % | 0,9 % |
  | WPF, página en movimiento | 28,8 | 21,3 % | 22,8 % |
  | Avalonia, página en movimiento | 49,2 | 25,0 % | 17,5 % |

  Por cuadro cuesta menos que en WPF (0,51 % contra 0,74 %). Ojo: WPF se midió con su control forzado
  a dibujar sin ventana; en una ventana real puede dar más cuadros. La memoria no se comparó en
  condiciones iguales (Avalonia, 294 MB en el proceso de las pruebas; WPF, 214 MB en uno de prueba).
  Se repite con `EcclesiaCast.Desktop.Windows.Tests -explicit only` (`WebCostTests`). También se
  probó compartir la textura de la placa de video sin pasar por la memoria: dio menos cuadros (42) y
  más memoria (504 MB), y se descartó.
- **Cómo se separa lo de cada sistema** (sirve para YouTube y para Linux): `Desktop` no conoce ningún
  sistema en particular para esto. Recibe al arrancar un `SystemParts` con las piezas que ese sistema
  tiene (hoy sólo `Web`, de tipo `IWebBrowserFactory?`); la que falta queda en `null` y su función no
  aparece (`AvaloniaPlatformInfo`). Lo de Windows vive en `src/EcclesiaCast.Desktop.Windows`, un
  ejecutable que llama a `EcclesiaCast.Desktop.Program.Run(args, partes)`. **En Windows se abre y se
  publica ése**; en Mac, `EcclesiaCast.Desktop`, como siempre. Para sumar otra pieza: la interfaz en
  `Presentation/Platform`, una propiedad en `SystemParts` y la clase en el proyecto del sistema. No fue
  a `Platform.Windows` porque ése lo usa el programa WPF, que no tiene que cambiar.
  Comprobado con `dotnet publish -r osx-arm64`: no lleva WebView2 ni nada de Windows.
- **El panel** (`Controls/WebPanel`, `WebPageSurface`, `Views/MainWindow.Web.cs`): todo lo del de WPF,
  con sus textos (una prueba los compara), y 🖼 Imágenes con ➕ Agregar la abierta. La lógica es la
  común de `MainViewModel.Web.cs` y `WebImages.cs`, sin cambios. Mismo perfil (`browser`, en la
  carpeta de datos) y mismas opciones del navegador que WPF, y las ventanas nuevas se abren en el
  mismo panel. Permisos y descargas quedan como los trae WebView2, igual que en WPF.
- **Fallas:** sin WebView2, el aviso de siempre. Página caída: cartel y se vuelve a cargar con ⟳.
  Página que no responde: aviso abajo. Navegador que se cierra solo: se abre otro con la misma página;
  si vuelve a caer enseguida no se insiste, y ⟳ lo abre (los tiempos, en la revisión, abajo). Al cerrar
  el programa no queda ningún proceso (hay prueba con el navegador real).
- **Distinto de WPF:** la página se dibuja a escala 1 (WPF usa la de la pantalla del operador; medido
  en la revisión, abajo); el dedo en una pantalla táctil hace de mouse; no se pueden
  arrastrar archivos adentro de la página; las listas desplegables de una página las abre el navegador
  en tamaño real, sobre el panel achicado; y WPF no se recupera solo si el navegador se cierra. Una
  página de internet no puede hacer que el panel abra un archivo de la computadora ni una página
  interna del navegador (`WebLinks.MayOpen`: ventanas nuevas y «Abrir vínculo»); WPF abre cualquier
  dirección que le pidan y no se tocó.
- **Sólo se confirma en una ventana real:** escribir adentro de la página (acentos, y Tab al entrar y
  salir), F1 a F4 y Alt+F4 desde la página, dónde caen las listas desplegables, el puntero del mouse, el
  sonido de un video, y cómo se ve el movimiento en el proyector.
- **Sin comprobar:** que las pruebas con el navegador real corran en el Windows de GitHub. Si ahí no
  hay WebView2 o captura, se saltean solas.

**Revisión de la 28r, lo decidido (23/12/2026, rama `claude/mac-batch-28r-review-ebb656`).**

- **La imagen de la página:** si el primer cuadro llegaba antes de que el panel escuchara, no llegaba
  ninguno más y la página no se veía nunca. Ahora ese cuadro espera. Si la placa de video se reinicia,
  se prueba cada 2 segundos hasta que vuelve (antes, una sola vez), y se le pregunta si sigue viva,
  porque una placa que se fue puede callarse sin dar error. Un intento fallido no deja nada en memoria.
- **El navegador que se cierra solo:** el que se abrió solo tiene que durar 10 minutos para que se abra
  otro (con 30 segundos, una página que lo tirara cada minuto iba y venía para siempre). Con el panel
  cerrado y sin estar en vivo no se abre: podría empezar a sonar; vuelve al abrir el panel. Si estaba
  en vivo, en la pantalla queda la última imagen, quieta, hasta que la página vuelve o el operador la
  saca; antes quedaba en negro. El teclado vuelve a la ventana, y ⟳ trae la página aunque se haya
  cerrado y abierto el panel.
- **Direcciones:** se aceptan otra vez las `blob:` de una página de internet (el PDF o la vista previa
  que arma ella misma y abre en otra pestaña), que en WPF funcionan y la regla nueva cortaba. `file:`,
  `javascript:`, `data:`, `edge:` y las de otros programas siguen sin abrirse por ese camino.
- **También:** F1 a F4 apretadas no le llegan repetidas a la página (F3 abría el buscador del
  navegador); dos clics derechos seguidos dejan un solo menú; la foto de «bajo rendimiento» se libera
  al sacar la siguiente (2 MB cada 2 segundos por vista).
- **La escala, medida:** el mismo texto a 16 píxeles, nitidez (promedio del laplaciano, más es más
  nítido) según a qué escala se dibuja la página. A 100 % es lo de Avalonia; a 125 y 150 %, lo que hace
  WPF con la pantalla del operador así.

  | Pantalla | 100 % | 125 % | 150 % |
  |---|---|---|---|
  | 1920×1080 | 81 | 55 | 64 |
  | 1280×720 | 79 | 87 | 96 |
  | 3840×2160 | 18 | 20 | 24 |

  En 1080p, lo común, la de Avalonia es **más nítida** que la de WPF: un píxel de la página es uno del
  proyector. En una pantalla 4K gana WPF por poco. Queda a escala 1. Si algún día importa el 4K,
  habría que dibujar a la escala de la salida, no a la del operador.
- **Mirado y bien:** 45 segundos en movimiento, 99 a 103 MB y los mismos recursos abiertos; ocho
  navegadores abiertos y cerrados, sin crecer. Todas las pruebas pasan también con la placa hecha por
  software (WARP). La captura existe desde Windows 10 1809 (17763), el mínimo del programa, y es la
  misma que usa por dentro el control de WPF, que tampoco pide permiso ni toca el borde. Los
  flujos de GitHub nombran los proyectos uno por uno en la Mac, así que los dos nuevos no los tocan.
- **Las pruebas con el navegador real** se saltean en GitHub salvo con `ECCLESIACAST_PROBAR_NAVEGADOR=1`:
  `release.yml` corre todas las pruebas antes de armar el instalador, y una falla ahí lo frenaría.
- **Sólo se confirma en la realidad**, además de lo de la 28r: que la imagen vuelva después de
  suspender la computadora o actualizar el controlador de video; que no aparezca el borde amarillo en
  Windows 10; y que, al caerse el navegador mientras se escribe en la página, F1 a F4 sigan funcionando.

**Tanda 28s, lo decidido (23/12/2026, rama `claude/mac-batch-28s-youtube-windows-5af951`).**

- **El camino:** el reproductor de YouTube va en una **ventana propia del navegador** adentro de la
  salida, como en WPF, y no copiando cuadros como el panel web de la 28r. Copiar no pierde cuadros,
  pero lo paga el programa. Medido en la notebook (video local de 1080p dentro de una página, pantalla
  al 125 %, ninguna ventana visible, tres muestras de 5 s, % de un núcleo; en todos los casos, 0
  cuadros perdidos):

  | | Cuadros por segundo | Programa | Navegador |
  |---|---|---|---|
  | Copiando cuadros, video de 30 | 30 | 13,4–16,8 % | 4,1–8,1 % |
  | **Ventana propia, video de 30** | 30 | 0–0,6 % | 7,5–15,9 % |
  | WPF, video de 30 | 30 | 0–0,9 % | 7,2–17,8 % |
  | Copiando cuadros, video de 60 | 58,8–59,4 | 28,7–38,9 % | 7,8–22,5 % |
  | **Ventana propia, video de 60** | 57,6–58,6 | 0,3–0,6 % | 21,6–30,0 % |
  | WPF, video de 60 | 57–59 | 0–0,3 % | 10,0–19,4 % |

  A 60 el navegador gastó más que en WPF; las muestras varían mucho y la causa no se encontró. Se
  repite con `ECCLESIACAST_VIDEO_DE_MEDIDA=<video>` y `EcclesiaCast.Desktop.Windows.Tests -explicit
  only` (`WebCostTests.Video_cost`). **La revisión lo repitió y no hay diferencia: ver más abajo.**
- **Lo que eso obliga**, igual que en WPF: nada de Avalonia se dibuja encima del video. El logo y la
  pantalla en negro lo ocultan y lo pausan; el aviso para volver, el brillo y el desenfoque van adentro
  de la página; al apagar la salida se va enseguida, sin fundido; y LIVE, PREVIEW y multivista
  muestran la miniatura.
- **Las piezas:** `IWebWindow` (lo hace la misma `IWebBrowserFactory` de la 28r, un solo motor y un solo
  perfil), en tres clases: `Player`, `Browser` y `Reader` (sin ventana, sin sonido y sin bajar
  imágenes). `WebWindowHost` es el lugar en la ventana; `YouTubeSurface`, el reproductor. Son comunes con
  WPF, en `Presentation`: la página del reproductor (`YouTubePlayerPage`), el archivo de la sesión para
  yt-dlp (`YouTubeSessionFile`) y la lectura de musica.com (`MusicaComPhraseSearch`).
- **La sesión:** como en WPF. Se le piden las cookies al navegador, van a un archivo temporal que
  yt-dlp borra al terminar, y en el registro queda sólo cuántas eran. Si el archivo no se puede escribir
  entero, se borra. La música de YouTube no necesitó nada más.
- **Fallas:** sin WebView2, o si el reproductor no dice nada en 15 segundos (sin internet), lo dice la
  barra de abajo. Si se cae, se abre otro donde iba el video y respeta la pausa; con la misma regla del
  panel web (30 segundos la primera vez, 10 minutos el que se abrió solo). Al cerrar la salida no queda
  ningún proceso, tampoco si se cierra mientras se estaba abriendo (hay pruebas con el navegador real).
- **Distinto de WPF:** lo de recién (WPF no avisa ni se recupera solo; su ventana de YouTube queda vacía
  si el navegador se cae); el navegador se crea con el primer video; lo último que diga el video anterior
  no saca al nuevo; los botones de la ventana de YouTube llevan los íconos de esta interfaz; y la
  miniatura se baja sólo de YouTube, porque su dirección viene en la biblioteca y una copia ajena
  podría traer cualquiera (WPF pide la que haya).
- **El manifiesto:** Windows sólo le da a Avalonia esa ventana hija si el ejecutable declara Windows 10
  (`app.manifest`). `Desktop.Windows` ya usa el de `Desktop`; se sumó al proyecto de pruebas.
- **Sólo se confirma en una ventana real y con internet:** que YouTube reproduzca, entrar con la cuenta y
  que quede para la salida y para las descargas, los anuncios, el sonido, el doble clic, el clic derecho
  y Esc sobre el video, Alt+F4 y Tab en la ventana de YouTube, y que musica.com conteste. Nada de eso se
  probó: las pruebas usan páginas locales y un perfil temporal.

**Revisión de la 28s, lo decidido (24/12/2026, rama `claude/mac-batch-28s-review-a934c5`).**

- **WPF:** la página del reproductor y la lectura de musica.com quedaron iguales al mudarlas. Lo único
  que había cambiado era la sesión: se convertían las cookies de todos los sitios antes de elegir las de
  YouTube y Google. Ahora se eligen primero, como antes. Si el archivo no se puede escribir entero, se
  borra (antes quedaba por la mitad); eso se deja, porque es mejor.
- **El video que todavía está cargando** (Avalonia): si se apaga la salida, queda callado; si se lo
  silencia o se le cambia el volumen, el cambio llega a la página; y si el navegador se cae en ese
  momento, el video nuevo empieza desde su principio y no desde donde iba el anterior. Al volver la
  salida, lo que pausó el operador sigue en pausa, y nada suena debajo del logo o del negro.
- **Mensajes:** el reproductor sólo le hace caso a su propia página, con la dirección entera; antes
  alcanzaba con que la dirección tuviera el número del video.
- **También:** Tab en la salida no lleva el teclado adentro del video (como en WPF), y el menú de
  «En una ventana» se pide en el lugar del mouse también sobre el video.
- **El consumo a 60 cuadros: no gasta el doble que WPF.** Repetido con el mismo video de 1080p a 60,
  cinco vueltas alternadas, sin ventanas a la vista: WPF 21,2–36,3 %, Avalonia 21,2–36,5 %, el programa
  0–3,1 % y ningún cuadro perdido. La diferencia de la 28s era la variación entre muestras. Se descartó
  además el tipo de ventana, la forma de alojar el navegador y la ventana intermedia de Avalonia.
  `WebCostTests.Video_cost` mide ahora en el lugar real de la salida (`WebWindowHost`).
- **La prueba del mouse que fallaba a veces:** con la computadora muy cargada, el navegador pierde el
  primer giro de la rueda. La prueba lo repite hasta 10 segundos. Con la carga que la hacía fallar 2 de
  8 veces, pasó 14 de 14.
- **Visto y sin tocar, porque WPF ya era así:** en WPF, un video que está cargando suena si se apaga la
  salida, pierde el silencio o el volumen que se le cambie, y al volver la salida suena un instante
  debajo del logo. En los dos: un sitio como `notyoutube.com` pasa por YouTube al elegir las cookies
  (se compara sólo el final del nombre); si el programa se corta en plena descarga, el archivo de la
  sesión queda en la carpeta temporal; y las ventanas nuevas que abre la de YouTube son las del
  navegador, sin controles del programa.

**Tanda 28t, lo decidido (24/12/2026, rama `claude/mac-batch-28t-windows-parts-a61b28`).**

Se conectó en la interfaz nueva, cuando corre en Windows, lo que sólo tiene Windows (es la tanda 30
de la tabla). Cada parte entra por `SystemParts`; en Mac siguen sin estar y `MissingOnMac.cs` no
cambió.

- **PowerPoint directo:** `PowerPointConverter` detrás de `QueuedDecks` (de a una, se puede cancelar,
  al cerrar se espera a la que esté en curso) y las macros apagadas mientras convierte. El candado y
  las macros valen también para WPF.
- **Lo que suena y las teclas:** `WindowsNowPlaying` repite en `Platform.Windows` lo que WPF tiene en
  `App/Controls/SystemMediaPlayer`, que no se tocó: hasta que WPF se borre hay dos copias.
- **Captura de otra ventana:** mismos cuadros por segundo y avisos que WPF, con el camino de la 28r
  (`PageCapture`). La enumeración de ventanas y el pedido de captura se mudaron a `Platform.Windows`
  (`OpenWindows`, `CaptureItems`) y los usan las dos.
- **Seguir la canción:** `SongListener` y el oído con Whisper se mudaron de `App` a
  `Platform.Windows/Listening`, sin cambios; `Desktop.Windows` trae los paquetes de Whisper.
- **Lo menor:** miniaturas (`WindowsThumbnailer`: Explorador y, si no, VLC con `VideoFrameGrabber`,
  que usan las dos), volumen del programa y cambio de parlante. Que la PC no frene al programa ya
  funcionaba.
- **Sólo se confirma a mano:** convertir con el PowerPoint real y cancelarlo, Spotify y las teclas,
  capturar ventanas reales (cerrarlas, minimizarlas, cambiarlas de tamaño, el selector de Windows),
  el micrófono y la bajada del modelo, desenchufar un parlante y las miniaturas de videos propios.

**Tanda 28u (24/12/2026): lo que faltaba del arranque en Windows y la edición de prueba.** Quedó
hecho: buscar, bajar e instalar la versión nueva (`InstallerUpdates`), el paquete de Biblia del
instalador, el logo de fábrica, el aviso de poco espacio, el registro de VLC, cortar la copia liviana
al cerrar, el vigía de cuelgues, traer al frente la primera copia y el ícono y la versión del
ejecutable. La edición de prueba se arma con `installer/armar-prueba-windows.ps1` (`TestEdition`):
usa su carpeta de datos (qué comparte: ver la revisión, al final).

- El instalador de hoy instala WPF y vuelve a abrir `EcclesiaCast.App.exe`: actualizar desde la
  interfaz nueva recién tiene sentido con el instalador de las dos (otra tanda).
- Con la interfaz nueva abierta, una segunda copia de WPF sólo avisa que ya está abierto.

**Comparación pantalla por pantalla, WPF contra Avalonia en Windows (24/12/2026, leyendo código; no
se abrió ningún programa).** Arreglado en la misma tanda: «Qué falta en Mac» en la Ayuda de Windows,
Esc en «Actualizar», «Líneas por diapositiva» con un sermón abierto, el tamaño de ventana guardado por
WPF, el cartel «Esc ×2» y Ctrl+, para Ajustes.

**Tanda 28v (24/12/2026): se cerró el resto de la lista.** Quedaron igual que en WPF la pantalla
elegida para la salida y el escenario (las dos guardan lo mismo, y ante la duda no se tapa la del
operador), las teclas (←/→ apretadas, Ctrl+Z en una caja, Supr), la grilla que sigue a la diapositiva,
la vista «Transmisión», los botones de la cuenta regresiva, reordenar medios arrastrando, el degradé,
las miniaturas de fondo, el sonido de los avisos, la precarga, cómo abre la ventana, el carrusel vacío,
Esc y doble clic sobre la salida, «Versión nueva» y «Actualizar».

*Falta*
1. El gotero del selector de color (quitado a propósito).
2. Soltar un archivo del Explorador sobre la página del panel web (deducido, sin probar).
3. En Mac, la vista «Transmisión»: necesita un navegador que Mac no tiene. Sigue en «Qué falta en
   Mac» y en `sitio/mac.html`.

*Es distinto*
1. El corrector usa siempre el diccionario `es_AR`; WPF, el de Windows.
2. Ajustes tiene una sección «General» (idioma), y desenchufar una pantalla avisa (agregados).
3. En Mac, «Versión nueva» sigue en la barra de arriba, porque el menú va en la barra del sistema.

Sólo se confirma a mano: las pantallas con tres monitores y lo guardado por WPF, las flechas apretadas
en un teclado real, la transmisión con WebView2 (recuadro, Multivista y «Estilos»), arrastrar medios,
los sonidos y cómo abre la ventana en una pantalla de 1366×768.

Sin revisar a fondo: el dibujo fino de la salida y el escenario (textos, sombras, curvas), los
diseñadores control por control, los textos de las ayudas y el recorrido de bienvenida. Para eso hace
falta mirar las ventanas.

Sin comprobar en una ventana real: el cierre de sesión de Windows con el programa abierto, la barra
de título oscura, cuánto se quedan los cartelitos de ayuda, la instalación real de una versión nueva
(con el pedido de permiso), traer al frente la otra copia y abrir la edición de prueba con doble clic.

**Revisión de la 28t, lo decidido (24/12/2026, rama `claude/mac-batch-28t-review-a30de1`).**

- **PowerPoint, en las dos interfaces:** `DeckTurns` reemplaza al candado. Una conversión no se puede
  cortar, así que si PowerPoint se queda en una pregunta suya, las que esperan detrás avisan a los
  5 minutos en vez de quedar para siempre. El PowerPoint del operador no se cierra si no contesta
  cuántas presentaciones tiene.
- **PowerPoint, sólo en la nueva:** una presentación con contraseña se reconoce antes (`DeckPassword`)
  y no llega a PowerPoint; una dañada ya no dice que falta PowerPoint.
- **Importar documentos, en las dos:** si falla a la mitad no queda la carpeta a medio hacer.
- **Captura de ventanas:** si se reinicia la placa de video se sigue probando (`SteadyPictures`) con la
  última imagen en pantalla. Sólo cerrar la ventana corta la captura.
- **Lo que suena sigue duplicado, a propósito:** en WPF leer y dibujar están mezclados en un mismo
  control, y separarlos arriesga lo que las iglesias usan hoy. Se va cuando se borre WPF.
- **Una biblioteca, un solo programa:** la nueva toma además el mutex de WPF (`LibraryMutex`, por
  `SystemParts.LibraryLock`). El nombre no se puede cambiar: lo buscan las versiones ya instaladas.
- **`Desktop.Windows` se arma como `App`:** sin CET y sin los 58 MB de Whisper para Linux.
- **Ya estaba en WPF y no se tocó:** al desenchufar el micrófono sigue diciendo que escucha; el modelo
  bajado sólo se controla por tamaño y al cancelar queda el `.part`; el selector de Windows deja
  elegir la pantalla entera, y entonces la salida se captura a sí misma; con la placa reiniciada WPF
  deja la última imagen fija sin avisar; y una presentación con contraseña o dañada dice que falta
  PowerPoint.

**Revisión de la 28u, lo decidido (24/12/2026, rama `claude/mac-batch-28u-review-a22b3d`).**

- **La edición de prueba no escribe nada en las carpetas de la real.** Todo sale de su carpeta de
  datos, también `tools` (antes compartía los programas auxiliares y los podía actualizar). De la real
  sólo lee el modelo de voz, y sólo si está entero; si falta, baja uno propio. Afuera de su carpeta
  quedan los temporales de Windows, la lectura de lo que eligió el instalador (registro) y las
  carpetas que el operador elige al importar o exportar.
- **No abre** si su carpeta, o alguna de las de adentro, es un enlace a otro lugar.
- **Control del celular:** prueba desde el puerto 8180 y lo guarda con otra clave
  (`remote.port.prueba`). Antes, abierta primero o con una copia de la biblioteca real, tomaba el 8080
  y dejaba al programa de siempre en otra dirección.
- **Una copia de la biblioteca real restaurada en la prueba** trae rutas a los archivos reales: borrar
  ahí un medio o una miniatura no borra el archivo (`TestEditionLibraryTests`).
- **Actualizar, sólo en la nueva:** el instalador queda abierto sin permitir escritura desde el segundo
  control hasta que corre, y se ejecuta desde su ruta real, no a través de un enlace.
- **El `.zip`:** el nombre no puede sacar el armado de su carpeta temporal, sale sin símbolos y se
  mueve a destino recién cuando está entero. `prueba-windows-LEEME.txt` se escribió de nuevo.
- **La prueba que se trababa:** la 28u no tocó la causa posible (`Modal.Run`, ver la revisión de la 28l, y
  `desktop.runsettings`, que corta a los 10 minutos y dice cuál fue).
- **Ya estaba en WPF y no se tocó:** entre el control y la ejecución, otro programa del mismo usuario
  puede cambiar el instalador bajado; si GitHub no da la huella (SHA-256) y el programa instalado no
  tiene firma, sólo se compara el tamaño (también en la nueva: la regla es de `Core`); y si la imagen
  del logo de fábrica queda a medio escribir, no se vuelve a hacer.

**Revisión de la 28v, lo decidido (24/12/2026, rama `claude/mac-batch-28v-review-e575ad`).**

- **La suite que se colgaba no estaba trabada: se quedaba sin memoria.** Tres avisos estáticos
  (`LightVideoCache.StatusChanged`, `NamePlateStyleSettings.Changed` y
  `FloatingOutputSettings.ShapeChanged`) retenían cada `MainViewModel`, y con él su ventana. En una
  corrida quedaban vivas 310 ventanas y 12,7 GB, en una PC de 16. `MainViewModel.LetGo()` los suelta y
  las pruebas la llaman al cerrar (`MainWindowMemoryTests`). La sospecha vieja (`Modal.Run`, revisión
  de la 28l) no era. En el programa hay un solo view model para toda la corrida: ahí no molestaba.
- **Pantallas, sólo en la nueva** (WPF y sus claves guardadas quedan igual): junto al nombre se guarda
  qué monitor era (`output.monitor`, `stage.monitor`). Si Windows cambió los números, se busca el
  monitor; si hay dos iguales y no se sabe cuál es, no se elige ninguno. Lo que se eligió por descarte
  se suelta si el programa se abrió justo en esa pantalla (`MainViewModel.DisplayGuard.cs`).
- **Desenchufar en vivo:** vuelve la pantalla que eligió el operador, salvo que mientras tanto haya
  elegido otra. Lo que elige a mano se respeta aunque sea su propia pantalla, como en WPF.
- **«Transmisión»:** el último cuadro de un navegador caído tapaba el aviso; y «Ver cómo queda» dejaba
  de esperar en una computadora lenta.
- **⌘ + borrar en Mac:** macOS puede no avisar que se soltó ⌫ con ⌘ apretada, y la segunda vez se
  tomaba como tecla sostenida.
- **Ventana:** cerrada maximizada la primera vez, guardaba como tamaño normal el de toda la pantalla.
- **Revisado sin cambios:** Ctrl+Z y Supr, arrastre de medios, precarga (8 imágenes, como WPF),
  miniaturas y degradé (las dos escriben y leen lo mismo).
- **Ya estaba en WPF y no se tocó:** con tres pantallas, si se pierde la de la salida, la sustituta
  puede ser la del escenario.
- **Distinto de WPF, sin tocar:** el menú de la cuenta regresiva de WPF pone ▶ sobre los videos.
- La lista para probar a mano está en `docs/pruebas-windows-avalonia.md`.

## 22. Lo que Windows tiene de la 1.7.0 y la interfaz nueva no (tanda 28w, 24/12/2026)

La rama `claude/mac-batch-28w-merge-1-7-0-2e7a87` unió la 1.7.0-prueba.7 y YouTube a 1080p. La lógica
está toda en `Core` y `Presentation`, así que lo que sigue son **pantallas y controles**: casi siempre
alcanza con enlazar propiedades y comandos que ya existen. Está ordenado por lo que importa en un
culto. Al portar cada punto se sacan sus textos de `MacPending.cs`. Tamaño: C chico, M mediano, G grande.

**Ya se dibuja en la interfaz nueva (28w)**, aunque se haya armado en Windows: fondo propio por
diapositiva (también se elige, con el botón derecho en la tarjeta), imágenes y figuras con sombra y
borde, cuadros con QR, «Destacar», brillo y tinte del medio, la forma de cada salida (pantalla, LIVE,
PREVIEW, tarjetas, escenario y multivista), el área de la pantalla LED y el patrón de prueba, el texto
rápido junto a la placa y la transmisión vertical. Al guardar, los editores no borran nada de eso.

**Hechos en la 28x (24/12/2026):** 1, 2, 3 y 11.
**Hechos en la 28y (24/12/2026):** 4 y 5.
**Hechos en la 28z (24/12/2026):** 6 y 7.
**Hechos en la 28aa (25/12/2026):** 8.
**Hechos en la 28ab (25/12/2026):** 9.
**Hecho en la 28ac (25/12/2026):** 10. **No queda ninguno de los 11.**

1. ~~**Ajustes → Pantallas → «Pantalla LED»** (M).~~ Sin esto, una LED sólo se configura abriendo la de
   siempre. Falta la sección entera: a qué salida se aplica, la casilla, ancho, alto, desde dónde,
   «Dónde va», el resumen y el botón del patrón (que se apaga al cerrar Ajustes); en los números, ↑ y ↓
   de a 1 y con Shift de a 10, y Enter toma el valor.
   WPF: `Views/SettingsWindow.xaml(.cs)`. Común: `MainViewModel.OutputArea.cs`.
2. ~~**A− / A+ del versículo en vivo** (C).~~ Tres botones en la barra de la Biblia, con el tamaño en
   amarillo cuando cambió. WPF: `MainWindow.xaml` («SmallerVerseCommand»). Común:
   `MainViewModel.VerseSize.cs`.
3. ~~**Ajustes → «Canciones»** (C).~~ Las dos casillas: diapositiva del título y el autor al empezar, y
   diapositiva vacía al terminar. Si están prendidas desde la de siempre, ya funcionan.
   WPF: `Views/SettingsWindow.xaml` (`SongsPill`). Común: `SongTitleSlide`, `SongEndSlide`.
4. ~~**Anuncio con QR** (M).~~ Falta la ventana (título, texto, QR guardados, vista del código) y sus
   puertas: el menú, «➕ QR» y el botón de la lista vacía de Sermones, el formato «Anuncio con QR» del
   diseñador (hoy avisa que todavía no está) y cambiar el enlace de un QR puesto. Los que ya existen se proyectan bien.
   WPF: `Views/QrAnnouncementWindow.xaml(.cs)`, `Services/QrAnnouncementDialogService.cs`,
   `MainWindow.xaml`, `Views/SongDesignerWindow.xaml.cs` (`ChangeQr`). Común: `IQrAnnouncementDialog`.
5. ~~**Pestaña Placas** (M).~~ Vista previa con la forma de la salida, «Tamaño» de esa placa sola, imagen y
   QR que se excluyen (se apaga el campo que no va, con la explicación), un solo scroll para todo y ✏ que
   lleva arriba. El tamaño guardado ya se respeta al proyectar.
   WPF: `MainWindow.xaml` (`PlatesScroll`). Común: `MainViewModel.NamePlates.cs`. Avalonia:
   `Controls/PlatesTab.axaml`.
6. ~~**Salida para OBS o vMix** (M).~~ Direcciones para OBS en otra PC, «La pantalla completa», «¿Dónde
   está el OBS?» y «Forma de la transmisión».
   WPF: `Views/BroadcastWindow.xaml(.cs)`. Avalonia: `Views/BroadcastWindow`.
7. ~~**«Destacar» para escribir y elegir la letra** (M).~~ Editor de la canción, Temas y diseñador.
   WPF: `Views/{SongEditor,ThemeManager,SongDesigner}Window`. Común: `EmphasisText.Toggle`.
8. ~~**Propiedades del medio** (M).~~ «Color» (brillo, tinte, «Sin color» y cuánto suma la pestaña), «Al
   borde», el imán al arrastrar con sus guías, la vista con la forma de la salida y sus dos veladuras,
   «▶ Reproducir» sin sonido, y decimales en la posición. En las tarjetas de Medios falta además la
   veladura del color propio. Al guardar se conserva el color que tenía.
   WPF: `Views/MediaInspectorWindow.xaml(.cs)`, `Controls/FramedMediaPreview.cs`. Común: `FramingSnap`,
   `BrightnessVeil`.
9. ~~**Imágenes, figuras y diseños guardados en el diseñador** (G).~~ «🖼 Imagen…», «◼ Figura ▾», la sección
   «Elemento» (color, opacidad, esquinas, grosor, detrás de la letra, repetir en todas, tarjeta, sombra,
   borde), mover y agrandar en el lienzo, «💾 Guardar como diseño…» y «Mis diseños ▾».
   WPF: `Views/SongDesignerWindow.Elements.cs`, `.xaml(.cs)`. Común: `SlideImages`,
   `OwnSlideLayoutSettings` (ya se carga al abrir), `OwnSlideLayouts`. Ojo al portarlo: aplicar un diseño
   guardado cambia las imágenes de la diapositiva por las del diseño, aunque el diseño no tenga ninguna.
   Resuelto en la 28ab: el diseñador no tiene Ctrl+Z, así que pregunta antes.
10. ~~**Diseñar en la forma de la pantalla** (G).~~ Con una pantalla que no es 16:9: la pregunta «Forma del
    diseño», la barra para cambiarla, y el lienzo, las miniaturas y las cajas en esa forma, en el
    diseñador, «Diseño del sermón», Temas, el editor de placas y la galería de diseños. Hoy esos editores
    muestran 16:9 y la salida acomoda las cajas. Común: `Services/DesignShapes.cs` (en `Presentation`). WPF:
    `Services/SongDesignerService.cs`, `Services/ThemeManagerDialogService.cs`,
    `Controls/DesignShapeBar.cs`, `Services/DesignShapeQuestion.cs`, `Views/{SongDesigner,SermonDesign,ThemeManager,NamePlateDesigner,LookGallery}Window`.
    Avalonia: `SlideView.CanvasSource` ya existe; a `SlideThumbnail` le falta `CanvasShape`.
11. ~~**Cuenta regresiva «detenida»** (C, un renglón).~~ La palabra al lado del reloj de la barra de abajo
    cuando la cuenta no corre porque no está en vivo. La explicación ya sale al dejar el mouse sobre el
    reloj y en la pestaña. WPF: `MainWindow.xaml`. Común: `IsCountdownHeld`. Avalonia:
    `Views/MainWindow.axaml`, al lado de «en pausa».

**Distinto a propósito (28x):** la ayuda de la LED vertical nombra la Mac cuando corre en una
(«poné en la Mac una resolución…»); en Windows dice lo mismo que la de siempre. Un número que no sirve
(vacío o con letras) vuelve al último bueno al apretar Enter o salir de la casilla; según el código, en la de siempre queda
escrito y marcado en rojo. Y si se proyecta algo con el patrón puesto, al sacarlo la salida no se apaga
(la de siempre la apaga: ver `docs/pendientes.md`).

**Distinto a propósito (28y):** la pregunta para borrar un QR guardado tiene los botones «Borrar» y
«Cancelar» (en la de siempre, «Sí» y «No»).

**Para tener en cuenta (28y, Avalonia).** Una fila que cambia de contenido sin cambiar de tamaño puede no
volver a acomodarse: al pasar a Sermones, los botones quedaban donde los de Canciones y 🗑 salía del panel
(`SongsTab.axaml.cs` la invalida). Y el `Click` de una opción de menú con comando llega ya atendido: hay
que sumarse con `handledEventsToo`.

**Distinto a propósito (28z):** en una Mac, la dirección por nombre lleva «.local»
(`StreamAddress.NetworkName`) y el aviso del firewall habla de macOS. Sin red, si estaba elegido «con el
número IP» pasa a «En esta PC». La fila de botones del editor de la canción baja de renglón si no entra.
«Destacar» usa `EmphasisText.ToggleGroups` y no `Toggle`, que queda para WPF: ver la revisión.
Temas y el diseñador se achican hasta 600 de alto (en WPF, 680 y 640).

**Distinto a propósito:** Avalonia separa las letras de todo un párrafo por igual. Si en una Mac la
letra de «Destacar» no tiene negrita propia y se simula, usa la separación de la letra principal; se
mide y se dibuja igual, así que nada se corta.

**Quedó igual que en la prueba.7, por corregir en las dos líneas:** en el diseñador de WPF, «Aplicar a
todas» copia también el fondo propio de esa diapositiva a las demás, o se los saca
(`Views/SongDesignerWindow.xaml.cs`, `ApplyToAll`). En la interfaz nueva cada una conserva el suyo.

### Revisión de la 28w (24/12/2026)

Los 11 puntos se compararon con el código: faltan los 11 y no apareció ninguno más. Al unir no se perdió
ningún cambio, y las pruebas adaptadas piden lo mismo que antes. Se encontró y se arregló:

- **Datos.** En el diseñador común, «Restablecer» y rehacer un pasaje perdían las imágenes, las figuras y
  el fondo propio; además un diseño ya guardado volvía al guardar. En sermones pasaba en las dos
  interfaces (`SermonSlides.Restore`, `SermonVerses.Relook`).
- **Sombras.** `DropShadowDirectionEffect` de Avalonia no entiende los 315° como WPF: la sombra salía
  arriba y a la izquierda, también la de la letra, desde las primeras tandas. Ahora todo pasa por
  `Controls/Shadows.cs`, con el desplazamiento escrito. **No usar `DropShadowDirectionEffect`.**
- **Negrita de los cuadros.** Salía seminegra; en WPF es negrita. El banco de WPF había dejado de medir
  los cuadros sueltos y por eso no se veía.
- **Casos de render nuevos** (7): figuras con sombra y borde, «Destacar» con y sin segunda letra, todo
  junto en 16:9, 3:2 y 9:16, y una pantalla de 2,5:1. Al regenerar los casos con `generar.cs`, los viejos
  cambian de formato (el tema tiene campos nuevos): guardar sólo los que se agregan.
- **Biblioteca de la 1.6.2** (34 migraciones) con un dato en cada columna: se abre entera, también desde una
  copia (`Library162UpgradeTests`). Lo único que cambia es el color de los medios, a propósito.

Diferencias chicas con WPF que quedan: si una diapositiva tiene un renglón entero en la segunda letra y
esa letra es más baja que la principal, el bloque queda hasta 12 píxeles más arriba.

**Reparto propuesto.** Cada tanda porta lo suyo, saca sus textos de `MacPending.cs` y sus filas de «Qué
falta en Mac».

| Tanda | Puntos | Archivos de Avalonia |
| --- | --- | --- |
| 28x | 1, 2, 3, 11 y nombrar el resto en «Qué falta en Mac» | `Views/SettingsWindow`, `Views/MainWindow`, `MissingOnMac.cs`, `sitio/mac.html` |
| 28y | 4 y 5 | `Views/QrAnnouncementWindow` y su servicio (nuevos), `Composition.cs`, `Views/MainWindow`, `Views/SongDesignerWindow`, `Controls/PlatesTab` |
| 28z | 6 y 7 | `Views/BroadcastWindow`, `Views/SongEditorWindow`, `Views/ThemeManagerWindow`, `Views/SongDesignerWindow` |
| 28aa | 8 | `Views/MediaInspectorWindow` y su vista, `Controls/SlideThumbnail`, `Services/BrightnessVeil.cs` |
| 28ab | 9 | `Views/SongDesignerWindow` y un `SongDesignerWindow.Elements.cs` nuevo |
| 28ac | 10 | `Controls/DesignShapeBar` (nuevo), `Controls/SlideThumbnail`, `Views/{SongDesigner,SermonDesign,ThemeManager,NamePlateDesigner,LookGallery}Window` |

Van en ese orden: la 28y, la 28z, la 28ab y la 28ac tocan el diseñador, así que no conviene hacerlas a la
vez. La 28x y la 28aa sí pueden ir en paralelo con otra. Para la primera prueba en una iglesia con LED
alcanza con la 28x.

### Revisión de la 28x (24/12/2026)

Los puntos 1, 2, 3 y 11 se compararon con el código de WPF. A−/A+, las casillas de «Canciones» y la palabra
«detenida» estaban bien. Se encontró y se arregló:

- **Número a medio escribir en la LED.** Al cambiar de salida, o al desenchufarla, se escribía en la que
  quedaba y le prendía el área. Avalonia avisa que la casilla perdió el foco también cuando se apaga o se
  cierra su ventana; WPF no toma el número en esos casos. Por lo mismo, Esc y ✕ lo tomaban. Ahora las cuatro
  casillas sólo escriben con Enter, con las flechas o al pasar a otra (`UpdateSourceTrigger=Explicit`).
  **Tenerlo en cuenta en toda casilla que se tome al salir.**
- **El patrón apagaba la salida en uso.** Si el patrón la había prendido y después se proyectaba algo, al
  sacarlo o cerrar Ajustes se apagaba. El arreglo está en el modelo común, pero sólo vale para la interfaz
  nueva (`GuardsTheChoice`); una prueba fija las dos conductas.
- **«Otro lugar»** se podía elegir a mano y quedaba escrito aunque el área estuviera en otro lado.
- **«Qué falta en Mac».** Lo de la 1.7 estaba bajo «1.6»: tiene grupo propio. Se corrigieron textos en
  español, inglés, portugués e italiano.
- **La barra de la Biblia no estaba mal en Avalonia: estaba mal la imagen de WPF.** El banco no muestra la
  ventana, y con la ventana oculta WPF no acomoda los botones. Con la regla del programa
  (`MainLayout.BibleToolsGoBelowTitle`) las dos los bajan a un segundo renglón en los mismos anchos: abajo a
  1280, 1366 y 1500, al lado del título a 1920. Se corrigió el banco, y una prueba mira que entren en los
  cuatro idiomas.

Sin comprobar: el programa abierto, una LED y una Mac reales.

### Revisión de la 28z (25/12/2026)

Los puntos 6 y 7 se compararon con el código de WPF. En Windows no cambió nada de lo común: direcciones,
nombre del equipo, puerto, PIN y quién puede entrar son los mismos, y el programa escucha donde escuchaba
(sólo las pruebas se limitan a esta PC). Se encontró y se arregló:

- **«Destacar» rompía la letra** (igual que en WPF). Con toda la canción elegida marcaba también `[Coro]`,
  que dejaba de ser una sección y se proyectaba; sobre una parte de `*uno dos*` dejaba asteriscos sueltos, y
  varios renglones destacados no se podían volver atrás. La interfaz nueva usa `EmphasisText.ToggleGroups`;
  WPF no se tocó y quedó en `docs/pendientes.md`.
- **Ventanas más altas que la pantalla.** A 1920×1080 con 150 % no entraban Temas ni el diseñador, y la de OBS
  se achicaba recién después de ubicarse, así que la barra del título podía quedar afuera. `ScreenFit` les
  da la medida antes de abrir, también al editor de la canción.
- En una Mac, «En otra PC» seguía diciendo PC. Dos textos en italiano y uno en inglés.

**La prueba de las 25 placas** era un problema de la prueba. En la serie, `InputHitTest` contesta con el
dibujo anterior al desplazamiento hasta el segundo redibujado, pero un clic de verdad enseguida de
desplazar dio siempre en el botón correcto. La espera que puso la tanda está bien.

Pruebas nuevas: las tres ventanas y el editor en los cuatro idiomas y el de prueba en su medida más
chica, «Aplicar a todas», «Restablecer», el cuadro QR y salir de Temas sin guardar. Se rompieron ocho
cosas a propósito y cada una hizo fallar alguna prueba.

Con el servidor apagado, abrir la ventana lo prende; si no hay puerto libre, avisa y no se abre. Con varias
placas de red se ofrece la primera Ethernet o Wi-Fi con puerta de enlace, como antes.

**No entra:** en 1366×768 con 150 % quedan unos 910×460; Temas (1100×600), el diseñador (1120×600) y el
editor de canciones (520×480) piden más. En WPF pasa lo mismo. La de OBS sí entra, con desplazamiento.

Sin comprobar: el programa abierto, un OBS y una Mac reales, dos placas de red a la vez y la escala de
150 % en una pantalla de verdad.

### Revisión de la 28y (24/12/2026)

Los puntos 4 y 5 se compararon con el código de WPF: la ventana del anuncio, sus puertas, los QR guardados,
los enlaces, cancelar, deshacer y la pestaña «Placas» hacen lo mismo. Se encontró y se arregló:

- **El cuadro del QR en el diseñador** se llamaba «Cuadro 2» y dejaba cambiar letra, tamaño, negrita,
  cursiva y color. Ahora dice «Código QR» y los apaga, como en la de siempre.
- **Una prueba no miraba nada.** «Nada de las placas se corta a 1366×768» achicaba la ventana y hacía clic
  antes de que las pestañas quedaran en su lugar: el clic caía al lado y revisaba una pestaña sin abrir. Al
  arreglarla pasa en los cinco idiomas: no había nada cortado. `ChooseTool` ahora falla si el clic no llega.
- **Textos en italiano** de «Tamaño» y de la imagen de la placa.
- Una prueba de «Tiempos» se había agrandado de 1100 a 1500 sin necesidad: volvió a 1100. Las de placas sí
  necesitan la ventana alta porque el formulario creció; se sumó una con 25 placas a 1366×768, que llega a
  los botones de la última con el desplazamiento.

**Los QR se leen de verdad.** `QrReader` (sólo en las pruebas, sin dependencias nuevas) decodifica el código
desde la imagen dibujada: todos los diseños de anuncio en 16:9, 3:2 y 9:16, con acentos y con 600 letras, y
la placa al 50, 100 y 160 %, con el lado corto en 768. Todos conservan los cuatro módulos de margen, con uno o dos píxeles de error de medición. Los
más justos son la placa al 50 % (menos de 2 píxeles por módulo) y el enlace de 600 letras (entre 2 y 3):
se leen en la imagen, pero a un celular desde lejos le puede costar.

«Borrar / Cancelar» se deja: es como preguntan las demás ventanas de la interfaz nueva. Queda anotado en
`docs/pendientes.md` que una placa con QR y nombre muy largo se sale de una salida vertical, en las dos.

Sin comprobar: el programa abierto, un celular leyendo la pantalla y una Mac reales.

**Distinto de WPF, a propósito (28aa).** En la vista previa el desenfoque del video y del póster se
achica a la escala del recuadro (WPF se lo aplica entero al video, que se ve mucho más borroso que
proyectado). La ventana se desplaza en pantallas chicas y los botones quedan fijos abajo. La veladura de
las tarjetas de Medios la pone `FramedMediaPreview`; `SlideThumbnail` ya la tenía.

**Distinto de WPF, a propósito (28ab).** Lo común está en `SongDesignerViewModel.Elements.cs`.

- **Poner un diseño guardado pregunta antes** si la diapositiva perdería imágenes o figuras que el diseño no
  trae. En WPF las cambia sin avisar, y en ninguno de los dos diseñadores hay deshacer: sólo queda «Cancelar»,
  que pierde todo lo demás. Si no se pierde nada, no pregunta.
- Con un nombre de diseño ya usado se suma «Cancelar»; cerrar la pregunta no guarda nada (en WPF, Esc guarda
  los dos).
- Los números exactos de una imagen o figura bajan hasta 1 (en WPF, 100 de ancho y 60 de alto: escribir la X
  de una línea la engorda), y ancho y alto mantienen la proporción, como con el ratón.
- Una imagen que no se puede leer no deja su copia en la carpeta. La figura repetida no sale de la
  diapositiva. Un color a medio escribir vuelve al que hay al salir del campo.
- «Viñetas» y «Números» se apagan sobre una imagen, una figura o un QR. «Caja» se desplaza en pantallas bajas.

Igual que en WPF: no hay «dejar de repetir» (se borra en cada diapositiva), ni duplicar, ni tecla para borrar
en el lienzo. Quitar una imagen de una diapositiva no borra el archivo, que otra puede estar usando.

**Tanda 28ac (25/12/2026): diseñar en la forma de la pantalla.** `Controls/DesignShapeBar.cs` y
`Services/DesignShapeQuestion.cs` son los de WPF; los textos están en `FormaDiseno.*`, en los cuatro idiomas.

- Todo se sigue guardando sobre 1920×1080: `ThemePreviewBox.Canvas` y `SongDesignerViewModel.Canvas` sólo dicen
  cómo se dibuja. Cambiar la forma no escribe nada en la canción, salvo la forma elegida.
- Igual que en WPF: cerrar la pregunta sin contestar diseña en la forma de la pantalla y vuelve a preguntar la
  próxima vez; la forma se guarda al apretar la barra, aunque después se cancele el diseñador; y si la pantalla
  se desenchufa con un editor abierto, ese editor sigue en la forma con la que se abrió.
- Distinto de WPF, a propósito: en inglés la forma se escribe «2.5:1»; y «Tamaño de la caja (%)» no deforma
  imágenes ni círculos en una pantalla que no es 16:9 (en WPF sí: ver `docs/pendientes.md`).
- El banco de WPF nunca «carga» los controles y dibujaba las diapositivas en 16:9: `ShapeScreens` les avisa a
  mano. Con eso las cinco ventanas coinciden en 3:2, 9:16 y 2,5:1. Queda la letra Sitka en negrita, que
  Avalonia dibuja más ancha (ya se sabía): en 3:2 el título de muestra pasa a dos renglones.

**Repaso de los 11 puntos contra el código (28ac).** Se compararon los controles con nombre, los textos y las
órdenes de las once ventanas de WPF que nombra esta sección: no falta ninguno. «Qué falta en Mac» ya no nombra
nada de la 1.7.

Sin comprobar: el programa abierto, una LED y una Mac reales.

### Revisión de la 28aa (25/12/2026)

El punto 8 se comparó con el código de WPF, que se comporta igual que antes: en `MediaInspectorViewModel`
sólo hay agregados, y en `VlcVideoSurface` (que usan las salidas) sólo lecturas para las pruebas. Se
encontró y se arregló, todo en la interfaz nueva:

- **Un video sin miniatura no se podía encuadrar.** «Al borde», el imán y el relleno necesitan la forma de
  la imagen, y sin miniatura no había. Ahora, mientras se reproduce, la toman del video.
- «El mismo video, desenfocado» quedaba quieto en los bordes de la vista previa; en la salida se mueve.
- Deslizar de costado en un trackpad achicaba el zoom (de antes de la tanda).
- «NaN» escrito en un campo de números se guardaba como posición.
- «Brillo» salía en español en los otros tres idiomas, al lado de «Tinte» ya traducido.

**`Closed += Preview.Release()` sobraba**, no faltaba una prueba: cerrar de cualquier forma saca el
recuadro de la ventana, y ahí se sueltan el reproductor y el archivo. Se sacó, y las pruebas fallan si se
quita lo que queda.

Pruebas nuevas: ni un bloque de sonido decodificado con un archivo que sí trae audio (en silencio, por la
salida «dummy» de VLC); cerrar mientras carga; archivo que falta, roto, cortado o con el recorte pasado
del final; cambiar de medio; cerrar la ventana de la que salió; números con coma, con punto y a medio
escribir; «Al borde» medido en la salida con fotos chica, panorámica y vertical; la vista previa contra la
salida, píxel por píxel, en 16:9, 3:2 y 9:16 con las dos veladuras y el desenfoque; que lo guardado llegue
a la pantalla y a la tarjeta; y que ninguna letra quede cortada en los cinco idiomas. Se rompieron doce
cosas a propósito y cada una hizo fallar alguna prueba.

Quedan anotadas en `docs/pendientes.md` dos cosas que no son de la tanda.

Sin comprobar: el programa abierto, un trackpad, una LED y una Mac reales.

### Revisión de la 28ab (25/12/2026)

El punto 9 se comparó con el código de WPF, que no usa `SongDesignerViewModel` (sólo lo nombra un comentario)
y se comporta igual que antes: lo que cambió en clases comunes es optativo. Se encontró y se arregló, todo en
la interfaz nueva:

- **Editar la letra perdía las diapositivas que sólo tienen una imagen** y le pasaba su diseño a la siguiente.
  Ahora se quedan en su lugar, y cada diseño sigue a su letra al agregar, partir o sacar un párrafo
  (`SongEditorViewModel.FollowsTheWords`).
- **Cuadros y QR perdidos** al poner un diseño guardado, aplicar o pegar un formato, y pasar un pasaje de un
  formato al otro. **Rehacer un pasaje** dejaba sólo las imágenes y el fondo de la primera diapositiva: ahora
  cada una lleva lo suyo a la que tiene sus versículos.
- **Cancelar dejaba las imágenes copiadas**, que viajaban en cada copia. Al cerrar se borran sólo las que copió
  esa ventana y que no usan ni la diapositiva guardada ni un diseño. Las que ya estaban no se tocan nunca.
- Una imagen se mira antes de copiarla: la de más de 150 millones de píxeles se rechaza leyendo sólo el
  encabezado, y la cortada por la mitad también (antes se aceptaba).
- Cambiar de diapositiva o apretar Tab a medio arrastrar movía lo que quedaba elegido después.
- Un logo chico saltaba a 120×80 al tocarle una esquina. El nombre de un diseño se corta en 60 letras.

**La prueba de las actualizaciones** (`Once_checked…`) mostró una falla del programa, no de la prueba. Al
terminar de bajar, el archivo cambia de nombre; si en ese instante lo tiene abierto el antivirus, Windows no
deja, y se avisaba «No se pudo descargar». Esa prueba baja un `.exe` de verdad, que es lo que el antivirus
mira. En la 28u la misma clase ya había fallado con ese mensaje; el de la 28ab no quedó anotado, así que se
supone que es el mismo. Ahora espera hasta 15 segundos (`UpdateDownloader.BusyFilePatience`), y dos pruebas lo
repiten con un archivo tomado a propósito.

Pruebas nuevas: copia y restauración de la biblioteca con imágenes puestas desde el diseñador, en una
diapositiva y en un diseño; dos imágenes con el mismo nombre; el lienzo contra la pantalla, punto por punto,
con transparencia, sombra, borde, opacidad y tarjeta; un diseño guardado en 16:9, 3:2 y 9:16; y el espacio
también en el idioma de prueba. Se rompieron catorce cosas a propósito y cada una hizo fallar alguna.

Doce fotos de 6000×4000 en una diapositiva suman unos 480 MB, unos 40 cada una (se guardan achicadas a 3840,
como en WPF); mover un elemento encima llevó 180 ms por paso dibujando sin placa de video.

Sin comprobar: el programa abierto, la fluidez con placa de video, un antivirus real reteniendo el archivo y
una Mac. En 1366×768 con 150 % el diseñador sigue sin entrar (ver la revisión de la 28z).

### Revisión de la 28ac y cierre de la etapa (25/12/2026)

El punto 10 se comparó con el código de WPF, que no cambió: de lo común sólo usa `ThemePreviewBox`, que da los
mismos números. La forma elegida en la barra se guarda en el momento aunque se cancele, igual que en WPF
(`DesignShapes.Keep`). En la geometría, la pregunta y lo que se guarda no apareció ninguna falla. Se encontró y
se arregló:

- **«Restablecer diapositiva» de una canción borraba los cuadros con su texto y los QR**, sin poder deshacerlo; las
  imágenes y el fondo ya se conservaban. Ahora sólo saca el formato, como en los sermones. **Distinto de WPF, a
  propósito.** Al pasar Windows a la 1.8.0 hay que corregir la guía de uso, que dice que las imágenes se quitan.
- **El banco de WPF dibujaba mal las tarjetas de Temas:** `ShapeScreens` avisaba «cargado» antes de que
  existieran y salían en 16:9 adentro de una forma vertical. El programa está bien. Corregido, coinciden.
- **Una prueba de las actualizaciones falló una vez** al borrar su carpeta temporal, con Windows todavía ocupando
  el programa que acababa de correr. Era la limpieza de la prueba, no el programa.

**Con 16:9 no cambia nada.** Se dibujaron las mismas 98 pruebas de pantallas con el código de antes de la tanda y con
el de ahora, y se compararon punto por punto: sólo cambian fracciones de píxel en la lista del diseñador y en la
vista grande de «Diseño del sermón», que ahora usan la medida exacta, como WPF.

Pruebas nuevas (`DesignJourneyTests`), con el programa armado, una LED de 3:2 y la biblioteca de verdad: una canción
con fondo propio, imagen, QR y «Destacar» que se guarda, se le edita la letra, se aplica a todas, se restablece, se
reabre y se proyecta; desenchufar la LED con el diseñador abierto; y la barra tocada cuando la pantalla ya no está.
Además, el diseño del sermón, Temas, las placas, la galería y sus tarjetas contra lo proyectado, en 16:9, 3:2, 9:16 y
2,5:1. Se rompieron tres cosas a propósito y las pruebas fallaron.

**Los 11 puntos y lo que la lista no nombra.** Se sacaron de WPF todos los textos visibles, órdenes, enlaces a
datos, ajustes, teclas, ventanas y controles con nombre, y se buscó cada uno en la interfaz nueva; y se leyó lo que
cambió en las ventanas de WPF entre la 1.6.2 y la prueba.7. **No falta nada de la 1.7.0.** Lo único que está sólo en
WPF es el gotero del selector de color, que ya se había dejado afuera.

Las fallas de WPF para arreglar antes de publicar la 1.7.0 quedaron juntas y por gravedad en `docs/pendientes.md`.

Sin comprobar: el programa abierto, una LED, una Mac y un OBS reales, un celular leyendo el QR desde lejos y la
escala de 150 % en una pantalla de verdad.

### Tanda 33: el instalador con las dos interfaces (25/12/2026, rama `claude/mac-batch-33-installer-both-34c031`)

Cómo se arma, qué pasa al actualizar o volver atrás y las pruebas a mano: [instalador-1.8.0.md](instalador-1.8.0.md).

- **La nueva se instala como `EcclesiaCast.App.exe`** y WPF pasa a `EcclesiaCast.Anterior.exe`. Las versiones ya
  instaladas, los accesos, la barra de tareas y el firewall apuntan a ese nombre. El programa no se registra para
  arrancar con Windows ni asocia archivos.
- **Una sola carpeta.** Las dos traen las mismas bibliotecas, salvo cinco de .NET, donde queda la de WPF.
- **No se abren las dos:** el mutex de la 28t sirve. Se agregó que cada una traiga al frente a la otra con los
  nombres nuevos (`OtherCopy.BringInstalledToFront`). De los ajustes, los que sólo escribe la nueva
  (`output.monitor`, `stage.monitor`) se ignoran solos si WPF cambió la pantalla.
- **La 1.7.0 no cambia:** sin `/DInterfaces`, el guion que compila Inno Setup es igual, renglón por renglón, al de antes.
- **Comprobado sin instalar:** el contenido del instalador contra lo armado; los dos ejecutables, con un programa de
  prueba en lugar del nuestro, cargando todas las bibliotecas, VLC, Skia, Whisper y WebView2; lo mismo sobre carpetas
  con la 1.6.2 y la 1.7.0 debajo, y con la 1.7.0 encima; el retiro de la tanda 34; y el código de la 1.6.2 leyendo y
  escribiendo una biblioteca ya migrada.
- **Sin comprobar:** el instalador corriendo, el cierre del programa abierto, los accesos y el firewall de verdad.

**Revisión de la 33 (25/12/2026).** Detalle y pruebas a mano: [instalador-1.8.0.md](instalador-1.8.0.md).

- **Grave:** la interfaz nueva le contestaba «no» al instalador que pide cerrarla, y a Windows al cerrar la sesión. Avalonia 12.1.6
  sólo marca como «del sistema» el apagado; ahora en Windows todo pedido de cierre lo es (`SystemEnding`). Se midió con la
  Avalonia de verdad y sus ventanas ocultas, mandándole los mismos avisos que Windows.
- **Medianas:** `System.Drawing.Common` no cargaba en la interfaz nueva dentro de la carpeta compartida; la interfaz anterior
  se caía si la otra estaba abierta como administrador, y al pedirle el instalador que se cerrara podía quedarse preguntando.
- **Del armado:** una carpeta equivocada o una versión escrita «1.8» pasaban en silencio, y `-ActualizarLista` olvidaba lo que
  instaló una versión anterior.
- **Sin fallas:** ningún archivo de la 1.6.2 ni de la 1.7.0 queda mezclado, tampoco saltando directo a la nueva sola.

### Las correcciones de la 1.7.0 en las dos interfaces (25/12/2026)

Se unió `claude/fixes-1-7-0-review-02e722` (`28d5f406`): las quince fallas de WPF y las quince que sumó su revisión.

- **Una sola versión, en `Core`:** `SongDesigns.Keep`, `SlideFormats` (`CopyFormat`, `KeepOwn`, `Reset`),
  `SermonVerses` (`Relook`, `CarryOver`, `InPlaceOf`), `OwnSlideLayouts`, `PatternScreen`, `PreviewBlur` y `NumberText`.
  De `Presentation` se sacaron las copias, `CopyFormatKeeping` y `FollowsTheWords`.
- **Pegar formato** desde la grilla y desde el editor pasa por `SlideFormats.CopyFormat`.
- **Patrón de prueba:** la regla vale para las dos interfaces, ya no depende de `GuardsTheChoice`.
- **Imagen que parece cortada:** la interfaz nueva la rechazaba; ahora pregunta, como WPF.
- **`SingleInstance`** sigue usando `LibraryMutex` (tanda 33), que ya cubría la copia abierta como administrador.

Sin comprobar: el programa abierto, una LED y un disco lleno de verdad.

**Revisión de esa unión (25/12/2026).** Comparada contra los dos padres: no se perdió código ni pruebas.

- **Medianas:** al unir dos párrafos se perdía el diseño si el más largo no tenía (`SongDesigns.Keep`); lo que cambia solo (una
  imagen o un video que terminan, la cuenta en cero, una ventana que se cierra) dejaba prendida la salida del patrón
  (`PatternScreen.ByItself`); seguir una cuenta en pausa, ▶ en una imagen con tiempo y las notas del escenario no la conservaban;
  «Restablecer» en un sermón escribía el enlace de un QR como título; poner otro pasaje perdía los cuadros puestos a mano.
- **Menores:** la cita tomaba el lugar de un QR puesto antes que ella; `PictureInUse` sin dar borraba (ahora conserva); «Nueva».
- **Medido:** 24.000 ediciones al azar de la letra, con uno a tres cambios: diseños mal puestos en 4.016 con la regla anterior y en
  1.376 con ésta (hay 185 en las que la anterior acertaba más). La consulta de imágenes en uso no se nota: con 30.000 diapositivas con diseño tarda unos 30 ms (medido con SQLite en memoria).
- **Imagen incompleta:** el diseñador sólo agrega imágenes con el botón; no tiene arrastrar ni pegar. Es el mismo código en Mac.

### Segunda unión de los arreglos de la 1.7.0 (25/12/2026)

Se unió `claude/fixes-1-7-0-second-review-bbe817` (`aa12488a`). Las dos interfaces usan el mismo `MainViewModel` de
`Presentation`, así que los avisos al patrón valen para las dos.

- **La regla, una sola vez en `Core`:** `ScreenEvent`, `PatternScreen.Happens` y `CountdownTouched`. Lo que hace el operador
  deja la salida prendida; lo que cambia solo, no.
- **En el editor de Avalonia** faltaba lo del pasaje cambiado por otros versículos del capítulo (`PassageEdit.Replaces`).
- **Tres casos que la 1.7.0 no tiene:** pausar la cuenta y tildar «📡 Sale en la transmisión» con una cuenta puesta cuentan como
  uso; apagar «🔴 En vivo» de una página web con la salida apagada ya no la prende.
- **Pruebas:** `PatternPathsTests` recorre los caminos con el programa entero sin pantalla, y `SettingsLedTests` el proyector que
  se desenchufa y la barra de avance. Sin los arreglos fallan 17.
- **Revisión:** al poner un pasaje sin ningún versículo del anterior, sólo quedaba lo de su primera diapositiva. Ahora lo de
  cada una pasa a la que ocupa su lugar y lo que sobra, a la última (`SermonVerses.CarryOver`, para las dos interfaces;
  la 1.7.0 no lo tiene).

Sin comprobar: el programa abierto, una LED, OBS y una ventana capturada de verdad.
