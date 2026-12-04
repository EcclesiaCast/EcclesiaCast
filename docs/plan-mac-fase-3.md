# Fase 3: lo que la 1.5.0 le dejó pendiente a la versión de Mac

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
| **Placas de nombre en la salida de Avalonia** (la tarjeta, su imagen o video, cómo entra y sale, «sólo proyector» o «sólo transmisión») | Desde la 17b, `SlideView` de Avalonia dibuja la tarjeta con su imagen, la entrada, la salida y el lugar sobre el aviso al pie (`Desktop/Controls/SlideView.NamePlate.cs`; la usa la vista previa del diseñador). Falta el video de la placa, conectar la salida de Mac a `NamePlate` («sólo proyector» o «sólo transmisión») y los casos del banco de render. La página de OBS sí las muestra (es común) | `App/Controls/SlideView.NamePlate.cs`, la capa en `SlideView.xaml` y `PlaceNamePlate` en `ProjectedView.xaml.cs` |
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
| Barra de las diapositivas: candado 🔒, buscar en la letra, deshacer y rehacer, fondo de la canción | Hecho en la 20b (`Controls/SlidesBlock`). Probar en una Mac: el arrastre de diapositivas y F3 (en su teclado, sin fn abre Mission Control; tanda 22) | 20 |
| Playlist y buscadores sin fijarse en tildes | Hecho en la 20a: la playlist y la pestaña Canciones con su buscador, en la ventana de Mac. Supr (en la Mac, fn + borrar) y F3 quedan para la 22 | 20 |
| «Dividir versículos largos» y «🖼 Fondo de la Biblia» | Hecho en la 21a (`BibleGridTools` en `Controls/SlidesBlock`) | 21 |
| Pestaña **Placas** | Hecho en la 21c (`Controls/PlatesTab`). Falta que la salida de la Mac muestre el video de una placa con video | 21 |
| **Música de YouTube**, repetir y el menú de la lista de audios | Repetir y el menú de la lista (`MediaMenus.Audio`), hechos en la 21b (`Controls/MusicTab`). La música de YouTube espera yt-dlp y su programa de apoyo **para Mac**: hasta entonces `HelperTools.Current` es nulo fuera de Windows y esa parte no se muestra (`Feature.YouTubeTools`) | 24 |
| Un solo volumen debajo del EN VIVO | Hecho en la 19a: un solo control (`MainViewModel.OutputVolume`, con Sin sonido y Suena) debajo del LIVE de Mac. Que suene bien en una Mac no se pudo comprobar acá (ver «Volumen general») | 19 |
| **Tutoriales** (menú, tarjetas, marco que titila, dibujos del celular y abrir ventanas reales al lado) | Hecho en la 21c, con el recorrido de bienvenida. Lo que decide cada paso es común (`TourDirector`, `TourParts`, `TourCard`) y cada interfaz arma sus ventanas (`Services/TutorialWindows.cs`). En Mac se saltean los pasos de lo que no está | 21 |

Falta para la **tanda 22**: los textos de los tutoriales y del recorrido nombran
cosas de Windows. Los archivos 03, 04, 06, 10 y 11 dicen «Ctrl», «Explorador» o
«Windows»; el paso de entrada del 09 nombra YouTube, la web y las ventanas, que en
la Mac no están; y el paso de Medios del recorrido nombra PowerPoint. En Mac
tienen que decir lo que hay (⌘), sin cambiar los de Windows.

Sin comprobar en una Mac: que las teclas del recorrido lleguen con un menú
abierto como ventana propia del sistema, que las ventanas que abre un tutorial
queden a la derecha de la principal, y el marco que titila.

## Para la tanda 19: conectar `MenuDialogs` y `FeedbackDialogs` — hecho

**Hecho en la 19b (3/12/2026).** El menú abre todo por `IMainWindowDialogs`
(`Desktop/Services/MainWindowDialogs.cs`); el arranque y el fin de la sesión
van por `ProgramRun` (cuenta la apertura, `CrashMarker`, `RecordEnd` una sola
vez) y `StartupNotices` (Acerca de, paquete de Biblias, pregunta tras un
cierre malo), y la pregunta del cierre por `ClosingQuestion` (común): la
ventana frena el cierre, pregunta desde la cola y después se cierra. La clave
`app.about.seen` es `AppInfo.AboutSeenKey`. Lo de abajo queda como registro.
Sin comprobar en una Mac: que `Exit` del programa llegue cuando la Mac se
apaga, y «Salir» del menú del programa (⌘Q, tanda 22), que cierra sin
preguntar.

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

## Cosas de Mac (tanda 22)

- **Una sola copia del programa.** En Windows es `App/Services/SingleInstance.cs`
  (usa piezas de Windows). Un `.app` abierto desde el Finder ya se comporta
  así, pero hay que probarlo, también abriéndolo desde la terminal.
- **Submenús para zurdos** (`SubmenuPlacement`): es un arreglo propio de WPF;
  no hace falta.
- **Las ayudas que nombran teclas de Windows** (visto en la revisión de la
  20b): «Ctrl + rueda del mouse» del tamaño de las diapositivas, «(Ctrl+K)» del
  buscador de arriba y «F3» de buscar en la letra salen iguales en la Mac. Hoy
  son el mismo texto que WPF a propósito (las pruebas de contenido lo piden);
  en la 22, que digan ⌘ (y fn + F3) en la Mac, sin cambiar las de Windows.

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
