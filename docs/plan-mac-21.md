# Tanda 21 (Sonnet) — Ventana principal, parte 3: Biblia, medios, herramientas y tutoriales

Reglas: [plan-mac-reglas.md](plan-mac-reglas.md) (todas). Cómo se traduce
cada pantalla: [guia-wpf-a-avalonia.md](guia-wpf-a-avalonia.md) (**leela
entera antes de empezar**: la sección 7 tiene lo que dejaron la 20a y la
20b). Contexto: [plan-mac-fase-3.md](plan-mac-fase-3.md) (tabla «Ventana
principal», las filas de la tanda 21, y «Cosas de Mac (tanda 22)»).

**Rama:** la de esta sesión, cortada de `claude/tanda-21-mac-encargo-8a3023`
(la 20b revisada, con este plan). **Tamaño:** muy grande: lo que falta de la
ventana de WPF son tres bloques enteros (la pestaña Biblia, unas 700 líneas de
`MainWindow.xaml`; la barra de medios y la pestaña Música, unas 700; las
otras seis herramientas de texto, unas 550) más los tutoriales (cerca de mil
líneas de código de WPF). Por eso va en **tres sesiones**, no en dos:

- **21a** — la pestaña Biblia y las herramientas de la Biblia sobre la grilla
  (puntos 1 a 4).
- **21b** — la barra de medios y la pestaña Música (puntos 5 a 9).
- **21c** — las otras seis herramientas de texto, los tutoriales y el cierre
  de la tanda (puntos 10 a 14).

Cada una sale de la rama de la anterior ya revisada. No arranques la tanda 22.

Lo que sigue se comprobó contra el código el 3/12/2026, sobre la 20b revisada
(`28b26e6`). Si algo no coincide, gana el código y se anota en el informe.

## Para qué

Que en la Mac la ventana del operador quede **entera**, con el mismo aspecto
que en Windows: la pestaña **Biblia** (versiones, buscar una cita, el
historial, libros en lista o en fichas, capítulos y versículos, buscar por
texto, ➕ Playlist), «Dividir versículos largos» y «🖼 Fondo de la Biblia»
sobre la grilla, la **barra de medios** (pestañas, tarjetas, elegir varias,
arrastrar, los menús, el fondo que está en pantalla), las **herramientas de
texto** debajo del LIVE (texto rápido, aviso al pie, placas, resaltar, notas,
música y tiempos) y los **tutoriales** con el recorrido de bienvenida. Al
terminar no queda nada provisorio: se borran `ProvisionalLibrary` y
`ProvisionalMedia`.

Todo lo que deciden estas partes ya está en `MainViewModel`
(`.Bible.cs`, `.BibleBackground.cs`, `.VerseSplit.cs`, `.Media.cs`,
`.Audio.cs`, `.YouTubeMusic.cs`, `.BackgroundSound.cs`, `.NamePlates.cs`,
`.Timing.cs`, `.Tutorials.cs`) y en `Core/Ui` (`WelcomeTour`, `Tutorial`,
`TourRun`, `TourActions`). Lo que todavía decide la ventana de WPF va primero
a lo común (cada punto dice qué) y WPF lo usa igual, sin que cambie lo que se
ve en Windows.

**Ctrl en la Mac es ⌘.** Donde WPF lee Ctrl de un clic (versiones de la
Biblia, tarjetas de medios), la Mac lee `CommandModifiers`, como las teclas de
la 19a. `MainViewModel` ya lo lee bien por `IKeyboardState`
(`AvaloniaKeyboardState` mira `Meta` en la Mac). Los **textos** que dicen
«Ctrl» quedan iguales (las pruebas de contenido lo piden): los cambia la 22.

**Lo que en la Mac no existe todavía** (`Feature.WebPanel`,
`Feature.WindowCapture`, `Feature.NowPlaying` dan falso en
`AvaloniaPlatformInfo`; el navegador de YouTube y el selector de ventanas son
`NotOnMacYet` en `Composition.cs`) **no se muestra**: el botón no aparece en la
Mac, como ya pasa con «⧉ En una ventana». Si para algún botón no hay un
`Feature` que lo diga, se suma uno (falso en la Mac, verdadero en Windows) y
el ViewModel lo expone (`_platformInfo` ya está en `MainViewModel`). En
Windows todo sigue igual.

## Antes de tocar nada (las tres sesiones)

- **El banco de WPF nunca corre el dispatcher** (guía, sección 5). Antes de
  correrlo, buscá en `tests/EcclesiaCast.ScreenBench.Wpf` las palabras de la
  guía. En estas partes de WPF hay `Dispatcher.BeginInvoke` (el historial de
  la Biblia, `PlaceBibleGridTools`, el pulso de los tutoriales) y
  `Task.Delay` (`MediaCard_MouseEnter`): en el banco no se llama nada de eso.
- **La muestra (`tests/pantallas-de-muestra/MainWindowSamples.cs`)** ya
  tiene canciones, una playlist con cuatro clases de elementos y medios de
  `tests/medios/`. Cada sesión le suma lo que necesitan sus imágenes, sin
  internet: una **Biblia de juguete** con dos libros y algunos versículos
  (como `ViewModelWorld`) y un historial de dos citas (21a); **dos pestañas de
  medios**, una con un medio en pantalla y otra marcada «va encima de todo»,
  y **tres audios** de `tests/medios/` (21b); dos placas guardadas y tres
  secciones de la reunión (21c). Nada de puertos ni de internet; al terminar,
  `StopRemote()` como hoy.
- **Primero el banco de WPF «como están hoy»**, en un commit aparte y antes
  de tocar WPF, con las partes nuevas de cada sesión (`MainWindowScreens.cs`,
  con `CaptureOf`), con los mismos nombres en el banco de Avalonia:

  | Nombre | Sesión | Qué |
  |---|---|---|
  | `principal-biblia` | 21a | La pestaña Biblia con los libros en lista, un libro y un capítulo elegidos |
  | `principal-biblia-grilla` | 21a | Lo mismo con los libros en fichas de colores y los capítulos abiertos |
  | `principal-biblia-busqueda` | 21a | Una búsqueda por texto con resultados |
  | `principal-biblia-versiones` | 21a | Las versiones abiertas (una fila por versión) con dos activas |
  | `principal-diapositivas-biblia` | 21a | La grilla con versículos, «Dividir» y «🖼 Biblia: …» en la cabecera |
  | `principal-medios` | 21b | La barra de medios con sus pestañas, dos tarjetas elegidas y una en pantalla, y los controles del fondo |
  | `principal-medios-vacia` | 21b | Una pestaña sin medios |
  | `principal-herramientas-musica` | 21b | Las herramientas abiertas en Música, con la lista de audios y uno cargado |
  | `principal-herramientas-iconos` | 21b | Las herramientas achicadas a la tira de íconos |
  | `principal-herramientas-texto` | 21c | Texto rápido |
  | `principal-herramientas-aviso` | 21c | Aviso al pie |
  | `principal-herramientas-placas` | 21c | Placas, con las dos guardadas |
  | `principal-herramientas-resaltar` | 21c | Resaltar |
  | `principal-herramientas-notas` | 21c | Notas |
  | `principal-herramientas-tiempos` | 21c | Tiempos, con una sección en marcha |
  | `principal-recorrido` | 21c | La ventana entera con el primer paso del recorrido de bienvenida |

  Los globitos (`Popup`: el historial, la cajita de ➕ Playlist) y los menús
  no entran si alguno de los dos bancos no los dibuja dentro de la ventana:
  se prueban con pruebas, no con imagen, y se dice en el informe.

## 21a — La pestaña Biblia

### 1. La pestaña Biblia (`LibraryPanel`)

Hoy la pestaña Biblia tiene adentro el control **provisorio**
(`Desktop/Controls/ProvisionalLibrary.cs`). Va la de verdad, igual a la de WPF
(`MainWindow.xaml`, «Pestaña Biblia», desde «Versiones» hasta «Resultados de
búsqueda por texto»):

- **Las versiones:** la fila cerrada con las abreviaturas y la abierta con
  una fila por versión (`VersionsExpander`, `IsBibleVersionsExpanded`), los
  botones con su ayuda, el texto «Ctrl+clic: sumar una segunda versión» y el
  botón de agregar Biblias con su menú (`AddBiblesMenu_Click`: bajarlas, un
  paquete, un archivo suelto y la ayuda de formato). Clic usa sólo esa
  versión y ⌘+clic la suma (`ChooseVersionCommand`, que ya lee la tecla).
- **La fila de la cita:** la caja (`BibleQuery`) y «🕘 Historial», que pasa a
  «🕘 Hist.» con el panel angosto (hoy es `BibleQueryRow_SizeChanged` con
  `BibleHistoryWordWidth = 360` escrito en la ventana: va a lo común como
  constante, junto a `MainLayout.SongsAddWordWidth`, y las dos ventanas la
  usan), y el botón de lista o grilla (`ToggleBibleViewCommand`).
- **Las teclas de la caja**, que hoy decide la ventana: Enter deja el cursor
  al final (`BibleQueryBox_KeyUp`); ↓ con la caja vacía y sin teclas
  apretadas abre el historial si hay algo (`BibleQueryBox_PreviewKeyDown`);
  apretar en la caja apaga `ArrowsDriveSlidesFromSearch`
  (`BibleQueryBox_PreviewMouseDown`). **Qué hace cada tecla va a lo común**
  (como `LyricsSearchKeys` de la 20b), con prueba. La ventana sólo lee la
  tecla, en el túnel.
- **El historial** (`BibleHistoryPopup`): lo más reciente arriba; abre con el
  último listo; flechas mueven, Enter proyecta
  (`ProjectHistoryEntryCommand`), Esc cierra; clic abre sin proyectar y doble
  clic proyecta (`OpenHistoryEntryCommand`, `HistoryListBox_…`); «Borrar»
  (`ClearBibleHistoryCommand`). El arreglo de los 250 ms de
  `BibleHistoryButton_Click` (el clic que cierra el globito no lo vuelve a
  abrir): mirá si en Avalonia hace falta; si hace falta, el número va a lo
  común.
- **➕ Playlist** (`AddPassagePopup`): la cajita con la cita, el texto del
  pasaje (`AddPassagePreview`), Agregar (`ConfirmAddPassageCommand`,
  `CanAddPassage`) y Cancelar; Esc cierra; abre con el foco en la caja.
- **Los libros:** en lista (`ShowBooksList`) con los capítulos como grilla
  numérica; en fichas de colores por grupo (`BibleBookTiles`,
  `BibleTileWidth`, `BibleTileHeight`, `BibleTileAbbrSize`, `FillColor`,
  `AccentColor`), con el botón que pasa a la forma siguiente
  (`CycleBibleGridFormatCommand`), los capítulos abiertos o cerrados
  (`ToggleBibleChaptersCommand`) y capítulos y versículos uno al lado del
  otro (`ShowChaptersView`, `BackToBooksCommand`).
- **Los resultados por texto** (`BibleSearchResults`, `ShowBibleResults`):
  doble clic proyecta (`ProjectBibleResultCommand`); el doble clic se lee en
  el túnel con `ClickCount == 2` (guía 7, 20a).
- **El texto de estado** (`BibleStatusText`) y los textos de la Biblia vacía.
- Los colores sueltos de las fichas, tal cual. Los signos 🕘 ☰ ▦ ➕: mirá en
  la imagen si salen de colores y, si salen, dibujalos (guía, «Íconos sin
  color»).

### 2. Las herramientas de la Biblia sobre la grilla (`SlidesBlock`)

Sólo con versículos en la grilla (`IsBibleOpen`), como en WPF
(`BibleGridTools`, en `GridHeader`):

- **«Dividir versículos largos»** (`BibleSplitOn`, `BibleSplitChars`,
  `CanSplitBibleVerses`, el botón «Dividir») del tema de la Biblia en uso.
- **«🖼 Biblia: …»** (`BibleBackgroundLabel`, `BibleBackgroundHint`) con su
  menú: ya es común (`LibraryMenus.BibleBackground`, de la 20b); la Mac lo
  arma igual que el del fondo de la canción.
- **Dónde van:** a la derecha de la cabecera, o en un renglón propio debajo
  del título cuando no entran (`PlaceBibleGridTools`, con
  `GridTitleRoom = 340` escrito en la ventana). La regla (ancho de la
  cabecera, lo que piden, el lugar del título → derecha o abajo) va a lo
  común con prueba, y las dos ventanas la usan. En la Mac se mide después del
  dibujo con `Dispatcher.UIThread.Post`.

### 3. Fuera lo provisorio de la Biblia

- Se borra `ProvisionalLibrary` (y lo que sólo usaba ella). Los videos de
  fondo siguen en `ProvisionalMedia` hasta la 21b.
- El comentario de arriba de `Desktop/Views/MainWindow.axaml` dice qué queda
  provisorio: corregilo.

### 4. Imágenes y pruebas de la 21a

- Las cinco imágenes de la 21a en los dos bancos, con los mismos nombres.
- Una prueba de contenido como las de la 20: cada botón, texto y ayuda de la
  pestaña Biblia y de `BibleGridTools` de WPF está en la de Avalonia.
- Pruebas con teclas de verdad (`KeyPressQwerty`): Enter en la caja proyecta
  la cita (`ProjectReferenceCommand`); ↓ con la caja vacía abre el historial
  y con texto no; Esc lo cierra; Enter en el historial proyecta; las flechas
  ← y → con el foco en la caja no pasan de diapositiva (`SlideArrows`).
- Una prueba del ⌘+clic en una versión: con `Meta` apretado se suma la
  segunda versión; con Ctrl, en la Mac, no.
- En `CHANGELOG.md`, «Sin publicar», una línea por lo que se nota en la Mac.

## 21b — La barra de medios y la pestaña Música

### 5. La barra de medios (`MediaPanel`)

Hoy la barra tiene el título y, adentro, el control **provisorio**
(`ProvisionalMedia`). Va la de verdad, igual a la de WPF («Barra de
medios»):

- **La cabecera:** el título que la achica (ya está), «＋» (nueva pestaña),
  «▶▶ continua» y «🎲 al azar por canción» con sus ayudas, y los botones
  📥 Agregar, ▶ YouTube, 🌐 Web, 🖼 Imágenes, 🎞 Fondos, 🖥 Ventana, 🔗 y 🎲.
  **En la Mac no van** ▶ YouTube, 🌐 Web, 🖼 Imágenes ni 🖥 Ventana (ver
  «Lo que en la Mac no existe todavía»). 🔗 (pegar un link de YouTube): mirá
  qué hace hoy en la Mac sin el reproductor de YouTube (fase 6) y, si no
  puede terminar bien, tampoco va; se dice en el informe.
- **Los controles del fondo que está en pantalla** (`HasBackground`): el
  desenfoque (`BackgroundBlur`, ✕ `ClearBlurCommand`) y el sonido del video
  (`IsBackgroundVideo`, `IsBackgroundMuted`, `ToggleBackgroundSoundCommand`,
  «🔇 Sin sonido» / «🔊 Con sonido»).
- **Las pestañas, apiladas a la izquierda** (`MediaTabs`,
  `SelectedMediaTab`, 118 de ancho), con el 🔇 de pestaña silenciada y el
  ícono de «va encima de todo» (`OnTopMark`, que la Mac ya tiene; la fila de
  la fase 3 «El ícono de “va encima de todo” … en las pestañas de medios» se
  cierra acá). Debajo, el tamaño de los medios (🔍 y el `Slider` de
  `MediaCardScale`, 0,7 a 2,5, de a 0,1), y **⌘ + rueda** sobre la barra
  (Ctrl en Windows) como el de las diapositivas de la 20b.
- **El menú de cada pestaña** (`MediaTab_Loaded`, hoy armado en el código:
  abrir como presentación, agregarla a la playlist como presentación,
  renombrar, configurar, silenciar o quitar el silencio, eliminar, con lo que
  cambia según el estado al abrirse). **Va a lo común como filas**
  (`MenuRow`, como `LibraryMenus`), con prueba de cada estado, y las dos
  ventanas lo arman con esas filas.
- **Las tarjetas** (`MediaCards`, `WrapPanel`): la miniatura con el encuadre
  real (`FramedMediaPreview`, que la Mac ya tiene; el relleno de
  `MediaCard_Loaded`), el nombre, los bordes de elegida y de en pantalla, el
  🌐 de lo que se reproduce por internet. Los estados que hoy pinta la
  ventana con `MediaCardState` (WPF) van en la Mac con
  `Classes.x="{Binding …}"` en el orden de WPF (guía 7, 20b). La ventana sólo
  vuelve a mirar los estados cuando cambian `MediaSelection` o
  `LiveMediaId`.
- **Clic** proyecta y deja elegida sólo esa (`ClickMedia`, ya común);
  **⌘+clic** y **Mayús+clic** sólo eligen; el **botón derecho** sobre una no
  elegida elige sólo esa (`SelectMediaForMenu`). Leer el mouse quieto 150 ms
  para adelantar la imagen (`MediaCard_MouseEnter`, `ImageLoadCache`, que es
  de WPF): mirá si la Mac lo necesita; si no, se dice.
- **El menú de cada tarjeta** (`MediaMenu_Opened` y
  `MoveToTab_SubmenuOpened`): qué filas se ven y qué dicen según el medio y
  cuántos hay elegidos («(3)»), el submenú «Mover a la pestaña…» sin la propia
  y «(no hay otras pestañas)». **Va a lo común como filas**, con prueba de
  cada caso (imagen, video, página web guardada, página de un PDF, con la
  pestaña Biblia abierta, con varios elegidos); WPF lo arma con las mismas
  filas sin cambiar lo que se ve (ojo con el `_` de los nombres, guía 7,
  20b). En la Mac no hay «Descargar para uso local» si no hay yt-dlp (ver
  punto 8).
- **Teclas de la barra** (`MediaPanel_PreviewKeyDown`): ⌘+A elige todo, Supr
  quita los elegidos, Esc con varios elegidos los suelta (con uno, sigue de
  largo y apaga la salida). Qué hace cada una va a lo común, con prueba. Supr
  en la Mac es fn + borrar: anotalo para la 22.

### 6. Elegir con un rectángulo y arrastrar medios

- **El rectángulo de selección** en el espacio vacío (`MediaScroll_…`, unas
  cien líneas en la ventana): dadas las tarjetas (su lugar), el punto de
  partida y el actual, qué tarjetas toca y si suma a lo elegido (con ⌘ o
  Mayús). **Va a lo común** con prueba (como `SlideGestures`); la ventana
  dibuja el rectángulo y llama a `SelectMediaIn` / `ClearMediaSelection`. Un
  clic en el vacío suelta lo elegido.
- **Arrastrar tarjetas** (una, o todas las elegidas si la arrastrada lo está;
  `MediaTargets`) a la playlist (ya la acepta desde la 20a:
  `InsertMediaInPlaylist`) o a otra pestaña (`MoveMediaToTab`, que se resalta
  mientras pasa). Con `RowDrag` o la forma de la 20b (soltar la captura al
  pasar la distancia, así no cuenta como clic). La distancia es la común de
  la 20a (`PlaylistGestures`).
- **Prueba:** como en la 20, si `Avalonia.Headless` deja simular el
  arrastre, los tres casos (a la playlist, a otra pestaña, soltar fuera no
  cambia nada); si no, la parte común y que la ventana llame bien a cada
  método, y se dice que el arrastre de verdad queda para la visita a la Mac.
- **No entra:** soltar archivos desde el Finder en la barra o en la lista de
  audios (tanda 22).

### 7. El marco de las herramientas de texto (`ToolsPanel`)

Hoy el panel tiene el ▾ y un título «HERRAMIENTAS DE TEXTO» de relleno, y
`ToolsBody` vacío. Va el de WPF:

- **Las siete pestañas** (`ToolsTabs`: Texto rápido, Aviso al pie, Placas,
  Resaltar, Notas, Música, Tiempos) con sus nombres (`Name` igual que en WPF:
  `TabQuick`, `TabOverlay`, `TabPlates`, `TabHighlight`, `TabNotes`,
  `TabMusic`, `TabTimes`; los tutoriales los nombran) y sus ayudas, como
  `RadioButton` sueltos sin `GroupName` (guía 7, 20a). El título de relleno
  se va.
- **Achicadas, cada pestaña queda en su ícono** (✍ 📢 👤 🖍 📝 🎵 ⏱, letra
  15) y un clic en cualquiera las vuelve a abrir en esa pestaña
  (`ToolsTab_Click`). La lista de pestañas con su ícono está escrita en la
  ventana de WPF (`ToolTabIcons`): **va a lo común** (junto a `MainLayout`) y
  las dos ventanas la usan.
- En la 21b sólo se llena **Música**; las otras seis pestañas se ven y
  eligen, con el cuerpo vacío, hasta la 21c.

### 8. La pestaña Música

Igual a la de WPF («Música: la lista de audios propia…»), salvo lo de
Windows:

- **La lista de audios:** el título que la achica (`AudioTitle`,
  `AudioListCollapsedKey`), ➕ ↑ ↓ A–Z con sus ayudas, la lista con el que está
  cargado y el 🌐 de lo que suena por internet, el texto de la lista vacía.
  **Doble clic o Enter reproduce, Supr quita** (`AudioList_PreviewKeyDown`,
  `AudioList_PreviewMouseLeftButtonDown`); el menú de cada audio. Lo que hoy
  decide la ventana va a lo común, con prueba.
- **El reproductor:** repetir (`AudioRepeatGlyph`,
  `CycleAudioRepeatCommand`: sin repetir → la lista → ésta), 🔈 y el
  volumen, ⏮ ⏪ ⏯ ⏩ ⏭, la barra de avance. Se esconde junto con la lista al
  achicarla.
- **YouTube, sólo el sonido** (buscar, los pads por tono, los resultados con
  ▶ ➕ 💾, «➕ Sumar todos», ✕): necesita yt-dlp, y **hoy la Mac no lo tiene**:
  `HelperTools.Current` es siempre el de Windows (`yt-dlp.exe`,
  `deno.exe`). **Que en la Mac nunca se baje ni se corra un `.exe`**: con una
  prueba, fuera de Windows no hay herramientas (o un `Feature` que lo diga) y
  esta parte no se muestra, con «Descargar para uso local» del punto 5. Los
  nombres y las direcciones de yt-dlp para Mac no se agregan ahora: piden
  mirarlos en internet y probarlos en una Mac (van a la tanda 24, con lo que
  va adentro del `.app`).
- **«Spotify u otro reproductor»** (las teclas multimedia de Windows,
  `MediaKeys`): `Feature.NowPlaying` da falso en la Mac, así que no va.
- **No entra:** soltar audios desde el Finder (22).

### 9. Fuera lo provisorio de los medios; imágenes y pruebas de la 21b

- Se borra `ProvisionalMedia`. Ya no queda nada provisorio: el comentario de
  `MainWindow.axaml` lo dice.
- Las cuatro imágenes de la 21b en los dos bancos.
- La prueba de contenido de la barra de medios, del marco de las
  herramientas y de Música (cada texto y ayuda de WPF está en Avalonia, salvo
  los botones que en la Mac no van, que se nombran en la prueba).
- Pruebas con teclas de verdad: ⌘+A, Supr y Esc en la barra; Enter y Supr
  en la lista de audios; ⌘+clic y Mayús+clic en las tarjetas.
- `CHANGELOG.md`, «Sin publicar».

## 21c — Las otras herramientas de texto y los tutoriales

### 10. Texto rápido, aviso al pie, resaltar y notas

Iguales a los de WPF, cada uno en su pestaña, con los `Name` de WPF que
nombran los tutoriales:

- **Texto rápido** (`QuickText`, `QuickTextFont` con `SystemFonts`, el botón
  que lo pone en pantalla).
- **Aviso al pie** (`OverlayText`, `OverlayFont`, `OverlayFontSize`,
  `ShowOverlayCommand`, `HideOverlayCommand`, `IsOverlayActive`).
- **Resaltar** (`HighlightText`, `ClearHighlightCommand`) y **marcar
  señalando el LIVE**: clic en una palabra o arrastre sobre una frase del
  LIVE la resalta en pantalla; con Mayús se suma a las anteriores
  (`LiveView_PreviewMouse…` → `MarkOnLive`). Para eso el `SlideView` de
  Avalonia necesita `ShowSelection`, `ClearSelection` y `PhraseBetween`, que
  hoy **no tiene** (su comentario dice que se dejaron para la fase 3): se
  copian de `App/Controls/SlideView.xaml.cs`. **Qué palabras caen entre dos
  puntos** tiene que salir igual que en WPF: si la cuenta de dónde cae cada
  letra se puede hacer común (con `SlideTextFit` / `AvaloniaTextMetrics`), va
  a lo común; si no, se dice. El banco de render tiene que seguir en 195 de
  195.
- **Notas** (`StageNotesText`, `ShowStageNotesCommand`,
  `HideStageNotesCommand`, `IsStageNotesActive`).

### 11. Placas y tiempos

- **Placas** (la fila «Pestaña Placas» de la fase 3): nombre, cargo, la
  imagen o video al costado y de qué lado, el estilo y «✏ Diseñar…» (el
  diseñador de la 17b), «se va sola», Mostrar, Guardar y Quitar, y la lista
  de guardadas (doble clic la muestra: `SavedPlatesList_MouseDoubleClick`;
  quitar una). El menú de «Elegir…» lo arma hoy el código de WPF
  (`ChooseNamePlateImage_Click`: «Tus logos» con 🎞 o 🖼, y «Otra imagen o
  video de la computadora…»): **va a lo común como filas**, con prueba. Las
  placas **con video** en la salida de la Mac todavía no tienen el video
  (guía 7, «Falta»): no se arregla acá; se dice.
- **Tiempos:** la sección en marcha (`CurrentSectionName`,
  `SectionClockText`, `IsSectionOvertime`, iniciar, siguiente, reiniciar,
  ±1 minuto), la lista de secciones editable (subir, bajar, quitar, agregar)
  y el cronómetro (`StopwatchText`, `ToggleStopwatchCommand`,
  `ResetStopwatchCommand`).

### 12. Los tutoriales y el recorrido de bienvenida

Hoy el menú de la Mac no hace nada con «Recorrido del programa» ni con
`HelpMenuOpening`, y «Tutoriales» está vacío (`MainWindow.Menu.cs`: «The tour
and the tutorials come in batch 21»). En WPF son `MainWindow.Tour.cs`,
`MainWindow.Hints.cs`, `Controls/WelcomeTourOverlay`, `TourPulse`,
`TutorialPicture` y `Services/TutorialWindows.cs`.

- **Lo que decide la ventana de WPF va a lo común**, con pruebas, antes de
  copiar nada: qué parte se ilumina en cada paso (`FindTourPart`), qué
  pestaña de la biblioteca pide (`WantsBibleTab`, `SongsTabParts`,
  `BibleTabParts`), qué hay que desplegar para que se vea (`RevealTourPart`:
  herramientas, biblioteca, playlist, riel, medios, la pestaña LIVE) y cómo
  se vuelve todo como estaba al terminar (`TourViewBefore`). La ventana sólo
  busca cada parte por su `Name` y aplica lo que dice lo común.
- **Los mismos nombres que WPF.** Los pasos nombran partes de la ventana por
  su `x:Name` (`SongsAddButton`, `BibleQueryBox`, `TabMusic`…). Una prueba lee
  **todos** los tutoriales (`Core/Tutorials/*.txt`) y el recorrido, y
  comprueba que cada parte que nombran existe en la ventana de la Mac, salvo
  las que en la Mac no van.
- **Un paso que habla de algo que la Mac no tiene** (🌐 Web, 🖥 Ventana,
  ▶ YouTube, Spotify, «Seguir la canción») **se salta** en la Mac: la regla va
  a lo común (en `TourRun` o `Tutorial`), con prueba, y en Windows no se
  salta nada.
- **El recorrido** (`WelcomeTourOverlay`): la tarjeta, el marco que titila
  (`TourPulse`), los dibujos (`TutorialPicture`), las teclas (`TourKeys`), y
  que abra solo la primera vez como en WPF (mirá dónde lo pide `App` de WPF y
  `StartupNotices` de la 19b).
- **Lo que abre un paso** (`TourActions`): un menú de la barra (`menu:`), una
  pestaña de las herramientas (`herramienta:`), «➕ Agregar», el historial de
  la Biblia, la vista de libros, y **una ventana real al lado de la tarjeta**
  (`ventana:`, `TutorialWindows`, con `RemoteForTutorial`, `KeepRemotePin` y
  `KeepObsPin`): en la Mac, con las ventanas de `Composition.cs`. Las que
  necesitan el servidor local (celular, OBS) no se abren en las pruebas: se
  prueba que se pidan, sin abrir el puerto (como en la 19b).
- **El menú Ayuda → Tutoriales** se llena con los tutoriales
  (`OperatorMenu.Tutorials`), como `HelpMenu_SubmenuOpened` de WPF.
- **Los textos** que nombran Ctrl, el Explorador o Windows (hay en 03, 04,
  06, 10 y 11) **no se cambian ahora**: tanda 22, con ⌘ en todo el programa.
  Anotalo en la fase 3.
- **Prueba:** un recorrido entero en memoria (`Avalonia.Headless`), paso por
  paso con las teclas, que al final deja la ventana como estaba.

### 13. Imágenes y pruebas de la 21c

- Las siete imágenes de la 21c en los dos bancos, y otra vez `principal` (la
  ventana entera) en los dos, ahora con todo.
- La prueba de contenido de las seis pestañas (cada texto y ayuda de WPF está
  en Avalonia).
- Pruebas con teclas de verdad de lo que tenga teclas (Enter en las cajas
  que lo usan, Esc en la tarjeta del recorrido, flechas del recorrido).

### 14. Cierre de la tanda

- `plan-mac-fase-3.md`: marcar como hechas «Dividir versículos largos» y
  «🖼 Fondo de la Biblia», «Pestaña Placas», «Música de YouTube…» (con lo de
  yt-dlp para la Mac pasado a la tanda 24), «Tutoriales» (con los textos
  pasados a la 22) y el ícono de «va encima de todo» en las pestañas de
  medios.
- La guía: lo aprendido (sección 7, «Ya está (tanda 21a)», «(21b)» y
  «(21c)», cada sesión la suya) y sacar de «Falta» lo que se haya hecho.
- `CHANGELOG.md`, «Sin publicar»: una línea por lo que se nota en la Mac.

## No entra

- Cmd en los textos de los atajos y de los tutoriales, el menú global, Supr y
  F3 en el teclado de la Mac, soltar archivos desde el Finder (en la barra de
  medios, la lista de audios y la playlist): tanda 22.
- yt-dlp y su programa de apoyo para la Mac: tanda 24.
- YouTube en la salida, la página web, proyectar otra ventana, Google
  Imágenes y «Seguir la canción» en la Mac: fases 5 y 6 (o sólo Windows).
- El video en las placas de nombre de la salida de Mac.

## Terminado (cada sesión)

- Compila sin advertencias. Pasan todas las pruebas: núcleo, parte común y
  Mac, más las nuevas (anotá cuántas eran al empezar y cuántas al terminar).
- El banco de render de WPF da idéntico a la referencia y el de Avalonia sigue
  en 195 de 195.
- Las imágenes de WPF del banco de pantallas son iguales byte a byte antes y
  después de tocar WPF (armá el banco en el commit «como está hoy» y en el
  último, y comparalas). Si alguna cambia por la muestra y no por Windows, se
  explica con la zona que cambió.
- Cada imagen lado a lado mirada entera (bordes incluidos), de cerca los
  signos y la altura de las filas. Lo que queda distinto va en el informe, con
  el porqué.
- Ni las pruebas ni los bancos salen a internet ni abren un puerto.
- Ninguna pantalla nueva decide nada que no esté en su ViewModel o en lo común.
- La compilación, el arrastre y ⌘+clic en una Mac quedan sin comprobar hasta
  que se suba: decilo.

**Informe final**, como piden las reglas, más: qué de la guía no sirvió o
faltaba (para corregirla antes de la sesión siguiente).

## Instrucción para pegar en la sesión nueva

Para la 21a:

```text
Hacé la tanda 21a de la versión de Mac. Hablame siempre en español, simple.
Tu rama sale de claude/tanda-21-mac-encargo-8a3023. Si tu rama salió de main y no tiene commits propios, adelantala hasta claude/tanda-21-mac-encargo-8a3023.
Leé enteros antes de empezar: docs/plan-mac-reglas.md (cumplí todas las reglas), docs/plan-mac-21.md, docs/guia-wpf-a-avalonia.md y docs/plan-mac-fase-3.md.
Empezá por «Antes de tocar nada» y hacé los puntos 1 a 4 (la pestaña Biblia), con sus imágenes y pruebas. No hagas la 21b.
No abras el programa ni ninguna ventana. Antes de correr el banco de WPF, revisá que no corra el dispatcher. Nada de internet ni de puertos abiertos en las pruebas. No toques mi biblioteca.
No hagas push ni fusiones: lo reviso yo.
Al final, el informe que pide el encargo y un resumen corto.
```

Para la 21b (después de revisar la 21a):

```text
Hacé la tanda 21b de la versión de Mac. Hablame siempre en español, simple.
Tu rama sale de la rama de la 21a revisada (te la digo yo).
Leé enteros antes de empezar: docs/plan-mac-reglas.md (cumplí todas las reglas), docs/plan-mac-21.md, docs/guia-wpf-a-avalonia.md y docs/plan-mac-fase-3.md.
Hacé «Antes de tocar nada» (la parte de la 21b) y los puntos 5 a 9 (la barra de medios y la pestaña Música). No hagas la 21c.
No abras el programa ni ninguna ventana. Antes de correr el banco de WPF, revisá que no corra el dispatcher. Nada de internet ni de puertos abiertos en las pruebas. No toques mi biblioteca.
No hagas push ni fusiones: lo reviso yo.
Al final, el informe que pide el encargo y un resumen corto.
```

Para la 21c (después de revisar la 21b):

```text
Hacé la tanda 21c de la versión de Mac. Hablame siempre en español, simple.
Tu rama sale de la rama de la 21b revisada (te la digo yo).
Leé enteros antes de empezar: docs/plan-mac-reglas.md (cumplí todas las reglas), docs/plan-mac-21.md, docs/guia-wpf-a-avalonia.md y docs/plan-mac-fase-3.md.
Hacé «Antes de tocar nada» (la parte de la 21c) y los puntos 10 a 14 (las otras herramientas de texto, los tutoriales y el cierre de la tanda). No arranques la tanda 22.
No abras el programa ni ninguna ventana. Antes de correr el banco de WPF, revisá que no corra el dispatcher. Nada de internet ni de puertos abiertos en las pruebas. No toques mi biblioteca.
No hagas push ni fusiones: lo reviso yo.
Al final, el informe que pide el encargo y un resumen corto.
```
