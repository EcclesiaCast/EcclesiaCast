# Fase 3: lo que la 1.5.0 le dejó pendiente a la versión de Mac

> **Fase 3 revisada (tanda 23, 12/12/2026).** Lo que encontró la revisión
> cruzada, lo que se arregló y lo que falta para la puerta 4 está al final,
> en «Revisión de la tanda 23».

Se escribió el 26/11/2026, al traer la 1.5.0 a `mac`. Las tandas de la
fase 3 están en [plan-mac.md](plan-mac.md), sección 6. Acá va sólo **lo que
sumó la 1.5.0**, para que ninguna tanda se lo olvide.

Windows quedó con todo lo de la 1.5.0. La lógica de esas funciones ya está en
la parte común (`EcclesiaCast.Core` y `EcclesiaCast.Presentation`) y compila
sin WPF. Lo que falta en Mac es lo que **dibuja** o lo que **depende de
Windows**.

## Salida y escenario (no tiene tanda: agregarlo antes de la puerta 3 o a la fase 3)

| Falta | Hoy en Mac | De dónde copiarlo |
|---|---|---|
| **Placas de nombre en la salida de Avalonia** (la tarjeta, su imagen o video, cómo entra y sale, «sólo proyector» o «sólo transmisión») | Desde la 17b, `SlideView` de Avalonia dibuja la tarjeta con su imagen, la entrada, la salida y el lugar sobre el aviso al pie (`Desktop/Controls/SlideView.NamePlate.cs`; la usa la vista previa del diseñador). Desde la 23, la salida y el LIVE de la Mac reciben la placa (`ProjectedView.NamePlate`; la de «sólo transmisión» no llega al proyector, lo decide `ProjectionViewModel`). Falta el video de la placa y los casos del banco de render. La página de OBS sí las muestra (es común) | `App/Controls/SlideView.NamePlate.cs`, la capa en `SlideView.xaml` y `PlaceNamePlate` en `ProjectedView.xaml.cs` |
| **Salida en una ventana** («⧉ En una ventana»), con 16:9, 4:3 y 9:16 | No aparece en la lista de pantallas (`Feature.FloatingOutput` da falso en `AvaloniaPlatformInfo`). La cuenta del tamaño ya es común (`Core/Displays/FloatingOutput.cs`) | `App/Views/OutputWindow.Floating.cs` |
| **YouTube rechazado** (pantalla en negro y ofrecer la descarga) | La salida de Mac no tiene reproductor de YouTube: `YouTubeRefused` nunca avisa | `App/Controls/YouTubeSurface` (va con la fase 6, YouTube en Mac) |

Para las placas, antes conviene sumar al banco de render casos con placa, así
se comparan contra WPF como la letra.

## Ventanas y diálogos

| Falta | Interfaz común que ya existe | Tanda |
|---|---|---|
| Diseñador de placas («✏ Diseñar…») | Hecho en la 17b (`AvaloniaNamePlateDesigner`); se abre cuando esté la ventana principal | 17 |
| Importar canciones de **Holyrics** | `SongImportViewModel.ReadHolyricsFiles`. Falta pedir los archivos (varios a la vez) en la pantalla; en Mac la carpeta `C:\Holyrics` no existe: empezar en Documentos | 16 |
| **Diapositiva nueva vacía** en el diseñador de canciones | `SongDesignerViewModel.InsertSlideAfter` | 17 |
| **Cambiar el PIN** del celular y el **PIN de OBS** | Hecho en la 18: `RemoteControlViewModel.ChangePin` y `BroadcastPagesViewModel.ChangeObsPin`, comunes, en las dos ventanas de Mac; se abren cuando esté el menú (tanda 19) | 18 |
| Aviso de la dirección fija de OBS y vMix (`StableNote`) | Hecho en la 18: `BroadcastPagesViewModel.StableNote`, en la salida para OBS de Mac | 18 |
| Importar Biblias XML de OpenSong y la ayuda de formato nueva | El importador es común | 16 |
| El ícono de «va encima de todo» en los avisos (`Notice.OnTopIconMark`) y en las pestañas de medios | Hecho: la ventana de avisos de Mac cambia la marca por el ícono (`NoticeWindow`), y desde la 21b las pestañas de la barra de medios lo dibujan (`OnTopMark.Geometry`, el mismo dibujo de `OnTopIcon`) | 15 y 21 |
| Comentarios: ahora el texto es obligatorio | — | 15 |

## Ventana principal

| Falta | Qué ya está en la parte común | Tanda |
|---|---|---|
| Barra de las diapositivas: candado 🔒, buscar en la letra, deshacer y rehacer, fondo de la canción | Hecho en la 20b (`Controls/SlidesBlock`); ⌘G y ⇧⌘G en la 22a. Probar en una Mac: el arrastre de diapositivas | 20 |
| Playlist y buscadores sin fijarse en tildes | Hecho en la 20a: la playlist y la pestaña Canciones con su buscador, en la ventana de Mac. ⌘ + borrar, en la 22a | 20 |
| «Dividir versículos largos» y «🖼 Fondo de la Biblia» | Hecho en la 21a (`BibleGridTools` en `Controls/SlidesBlock`) | 21 |
| Pestaña **Placas** | Hecho en la 21c (`Controls/PlatesTab`). Falta que la salida de la Mac muestre el video de una placa con video | 21 |
| **Música de YouTube**, repetir y el menú de la lista de audios | Repetir y el menú de la lista (`MediaMenus.Audio`), hechos en la 21b (`Controls/MusicTab`). La música de YouTube espera yt-dlp y su programa de apoyo **para Mac**: hasta entonces `HelperTools.Current` es nulo fuera de Windows y esa parte no se muestra (`Feature.YouTubeTools`) | 24 |
| Un solo volumen debajo del EN VIVO | Hecho en la 19a: un solo control (`MainViewModel.OutputVolume`, con Sin sonido y Suena) debajo del LIVE de Mac. Que suene bien en una Mac no se pudo comprobar acá (ver «Volumen general») | 19 |
| **Tutoriales** (menú, tarjetas, marco que titila, dibujos del celular y abrir ventanas reales al lado) | Hecho en la 21c, con el recorrido de bienvenida. Lo que decide cada paso es común (`TourDirector`, `TourParts`, `TourCard`) y cada interfaz arma sus ventanas (`Services/TutorialWindows.cs`). En Mac se saltean los pasos de lo que no está | 21 |

~~Falta para la **tanda 22**: los textos de los tutoriales y del recorrido~~ —
**hecho en la 22a**: en la Mac dicen ⌘, Finder y lo que hay (`texto-mac:`,
`titulo-mac:`), sin cambiar los de Windows. En la 22b, los pasos que abren un
menú de arriba (03, 04, 05 y 08) muestran en la Mac la tarjeta sola, sin abrir
ni iluminar el menú (`TourParts.ForSystem`).

Sin comprobar en una Mac: que las ventanas que abre un tutorial queden a la
derecha de la principal, y el marco que titila.

## Para la tanda 19: conectar `MenuDialogs` y `FeedbackDialogs` — hecho

**Hecho en la 19b (3/12/2026).** El menú abre todo por `IMainWindowDialogs`
(`Desktop/Services/MainWindowDialogs.cs`); el arranque y el fin de la sesión
van por `ProgramRun` (cuenta la apertura, `CrashMarker`, `RecordEnd` una sola
vez) y `StartupNotices` (Acerca de, paquete de Biblias, pregunta tras un
cierre malo), y la pregunta del cierre por `ClosingQuestion` (común): la
ventana frena el cierre, pregunta desde la cola y después se cierra. La clave
`app.about.seen` es `AppInfo.AboutSeenKey`. Lo de abajo queda como registro.
Sin comprobar en una Mac: que `Exit` del programa llegue cuando la Mac se
apaga. **⌘Q, hecho en la 22b:** «Salir de EcclesiaCast» (⌘Q) del menú del
programa cierra la ventana y pregunta como su ✕, y «Salir» del Dock también
(`MainWindow.HoldQuit`, `ClosingQuestion.QuitRequested`). El apagado de la Mac
no pregunta ni frena; Avalonia lo dice en una propiedad que no es pública
(`IsOSShutdown`) y se lee por nombre (`SystemEnding`).

La tanda 15 dejó hechos y registrados en `Composition.cs` los dos servicios, y
**todavía no los llamaba nadie**. El modelo es `App/App.xaml.cs` (arranque y
`OnExit`) y `App/MainWindow*.cs`.

1. **Del menú:** `MenuRequest.About` → `MenuDialogs.ShowAbout()`,
   `.Transitions` → `ShowTransitions()` y `.Feedback` →
   `FeedbackDialogs.ShowFromMenu()`.
2. **La primera vez que se abre el programa:** «Acerca de» sola, una única vez
   (`OneTimeNotice.ShouldShow`, clave `app.about.seen`, que hoy es una constante
   de WPF; con `firstRun: true`). En ese orden con lo demás, como en Windows.
3. **Pedir `FeedbackDialogs` al arrancar**, aunque no se muestre nada. Al crearse
   `FeedbackSession` **se cuenta cada apertura** y empieza a correr el reloj de
   la sesión. Si se pide recién al abrir el menú o al cerrar, las aperturas y los
   minutos salen mal y el aviso del cierre no aparece nunca. (Pedirlo después de
   saber que no es una segunda copia del programa.)
4. **El cierre anterior:** el programa de Avalonia todavía no usa `CrashMarker`
   (de `Core`). Va `Begin()` al arrancar, `End()` al salir (también cuando el
   sistema se apaga) y, con la ventana ya en pantalla,
   `FeedbackDialogs.AskAfterCrash(lastRunCrashed)`.
5. **Antes de cerrar la ventana principal:** `AskOnClosing()`. Abre un diálogo
   desde adentro de `Closing`, que en Avalonia no está probado: comprobar con una
   prueba que la ventana espera la respuesta, que un segundo pedido de cierre
   mientras tanto no abre dos y que después se cierra. Cuando el que cierra es el
   sistema que se apaga (`CloseReason`), no se pregunta.
6. **Registrar el fin de la sesión:** al salir, `FeedbackSession.RecordEnd()`
   **una sola vez**, que suma los minutos de uso. `FeedbackDialogs` no lo expone:
   pedir `FeedbackSession` o sumarle el método.
7. **No preguntar cuando el programa se cierra solo:** poner
   `FeedbackSession.Quiet = true` **antes** de cerrarlo para restaurar una copia
   (la tanda 16 muda esa lógica) o para actualizarse (fase 4), y en cualquier
   otro cierre que no pida el operador.
8. El portapapeles (`AvaloniaClipboardText.Window`) hoy lo apunta `App.axaml.cs`
   a la ventana de prueba: la ventana del operador tiene que seguir haciéndolo.

## Cosas de Mac (tanda 22) — hecho

**Hecho en la 22a y la 22b (11 y 12/12/2026).**

- **Una sola copia del programa:** hecho en la 22b. Una traba en la carpeta de
  datos (`DataFolderLock`, común) que toma `Program.cs` antes del registro y de
  la biblioteca; la segunda copia trae al frente a la primera
  (`MacOtherCopy`, con `NSRunningApplication`) o avisa y se va. Windows sigue
  con su `SingleInstance`.
- **Submenús para zurdos** (`SubmenuPlacement`): es un arreglo propio de WPF;
  no hace falta.
- **Las ayudas que nombran teclas de Windows:** hecho en la 22a (`KeyNames`).
- **El menú arriba de la pantalla, soltar desde el Finder y el Dock:** hecho en
  la 22b (`MacMenuBar`, `FileDrops`, `MainWindow.ComeBackFromDock`).

Sin comprobar en una Mac (va a la lista de la visita, plan, sección 7.3): que
el menú se vea arriba con sus atajos y tildes, que ⌘Q y «Salir» del Dock
pregunten y que el apagado no frene, que una segunda copia abierta desde la
terminal traiga al frente la primera, soltar desde el Finder y el clic en el
Dock con la ventana minimizada.

## Cosas que dependen de la máquina y nadie probó en una Mac

- **Volumen general.** Windows lo pone en la sesión de sonido del programa
  (`IProgramVolume`, `WindowsProgramVolume`). En Mac no hay nada así
  (`ProgramVolume` queda vacío): cada reproductor baja su propio volumen. Hay
  que oírlo en la Mac con un video y con la música a la vez; la curva puede no
  ser igual para los dos.
- **Cookies de YouTube.** Windows le pasa a yt-dlp la sesión de su navegador
  para los videos que piden cuenta (`IYouTubeSession`). En Mac no hay
  navegador propio todavía (`NoYouTubeSession`): esos videos van a fallar.
- **Contador anónimo de uso.** En Windows cuenta sólo la copia instalada
  (mira si está el desinstalador). Fuera de Windows ese control no se hace:
  decidir en la fase 4 cómo se reconoce la copia instalada del `.dmg`.
- **Carpetas de la música.** `~/Music/EcclesiaCast` y
  `~/Library/Caches/EcclesiaCast/audio-youtube` (`MacPlatformPaths`).
- **Audio de YouTube mientras se baja** (`PlayStream`): probar que LibVLC.Mac
  lo reproduzca.

## Revisión de la tanda 23 (12/12/2026)

Revisión cruzada de las tandas 14 a 22b. Al empezar: 1785, 715 y 656 pruebas
en verde; banco de render de WPF idéntico a la referencia; Avalonia 195 de 195;
banco de pantallas de los dos lados (100 pares). Detalle de lo aprendido y de
las diferencias de imagen que se esperan: guía, sección 7, «Ya está (tanda 23)».

**Qué está bien.** Las 100 pantallas se parecen a las de WPF; las diferencias
que quedan están explicadas en la guía. El código de las pantallas de la Mac
sólo guarda estado de la pantalla (si se edita, qué se arrastra) y le pregunta
lo demás al ViewModel. Windows no cambió en toda la fase: los 46 commits que
tocaron `App` son mudanzas a lo común, y los bancos de WPF dan idéntico antes y
después de esta revisión. Lo que la Mac no tiene (YouTube, web, otra ventana,
Spotify, seguir la canción, actualizaciones) no aparece.

**Qué se arregló** (un commit cada uno, con pruebas):

1. Ayuda ya no muestra «Buscar actualizaciones…» ni «… al abrir» en la Mac.
2. «Seguir la canción» del menú mira también si el sistema puede escuchar.
3. PDF y PowerPoint en la Mac: avisa enseguida, sin preguntar dónde poner las
   páginas ni dejar una copia en la carpeta del programa.
4. Los textos de la Mac no dicen «PC» (bajo rendimiento, celular, OBS).
5. «Buscar en internet…» no promete buscar por una frase de la letra en la Mac.
6. El paso fino de las flechas del editor de temas y del diseñador de
   canciones usa la tecla de comando común (se puede probar la Mac en Windows).
7. La salida y el LIVE de la Mac muestran las placas de nombre (antes
   «Mostrar» no ponía nada en el proyector).

**Falta para la puerta 4** («el programa entero funciona en Mac, con las faltas
avisadas»):

- ~~**PDF en la Mac** (tanda 23b)~~: hecho el 12/12 con el lector que trae
  la Mac (`MacPdfRenderer`, CoreGraphics), sin PDFium. Lo que hace la cuenta
  del tamaño y el giro de cada página (`PdfPageLayout`) se prueba en Windows;
  el dibujo, sólo en una Mac (plan, sección 7.3, punto 2.6).
- **La visita con un culto entero de mentira** (plan, sección 7.3): todo lo
  que dice «sin comprobar en una Mac» de esta hoja está ahí, en orden.
- **El video de las placas de nombre** en la salida de la Mac: se puede dejar
  avisado para la beta (la placa sale con su texto, sin el video).
- ~~Decidir con Alexis los signos de colores del buscador~~: decidido y hecho
  el 12/12, dibujos de un solo color (guía, sección 7).

Lo demás que falta en la Mac ya está escondido o avisado y tiene su tanda:
yt-dlp y la música de YouTube (24), actualizarse sola (25), panel web, YouTube
directo, otra ventana y teclas multimedia (fase 5 y 6), corrector (fase 5),
«⧉ En una ventana» (`Feature.FloatingOutput`, sin tanda: anotarla en la fase 6).
