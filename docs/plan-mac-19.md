# Tanda 19 (Sonnet) — Ventana principal, parte 1: armazón, barra, LIVE y PREVIEW, atajos y menú

Reglas: [plan-mac-reglas.md](plan-mac-reglas.md) (todas). Cómo se traduce
cada pantalla: [guia-wpf-a-avalonia.md](guia-wpf-a-avalonia.md) (**leela
entera antes de empezar**: se corrigió con lo que dejó la tanda 18). Contexto:
[plan-mac-fase-3.md](plan-mac-fase-3.md) (sobre todo «Para la tanda 19»).

**Rama:** la de esta sesión, cortada de `claude/tanda-18-mac-review-plan`
(la tanda 18 revisada, con este plan). **Tamaño:** grande. **Dos sesiones**,
como la 17: la **19a** (de «Antes de tocar nada» al punto 5) y la **19b**
(puntos 6 a 9). La 19b sale de la rama de la 19a ya revisada. No arranques la
tanda 20.

Lo que sigue se comprobó contra el código el 3/12/2026. Si algo no coincide,
gana el código y se anota en el informe.

## Para qué

Que la Mac tenga **la ventana del operador de verdad**, con el mismo aspecto
que la de Windows, en lugar de la provisoria (`Desktop/Views/TestOperatorWindow.cs`,
hecha con código). En esta parte: el armazón (menú, barra superior, zona
central con sus lugares, barra de estado), la barra superior entera, los
cuadros LIVE y PREVIEW con los controles del video y el volumen, las teclas
de la ventana, el menú conectado a todo lo que ya existe, y el arranque y el
cierre del programa como en Windows (`MenuDialogs` y `FeedbackDialogs`).

Lo que va adentro de la zona central (biblioteca, playlist, grilla de
diapositivas, barra de medios, Biblia, herramientas) es de las tandas 20 y 21.
Mientras tanto la Mac tiene que seguir sirviendo para probar: ver el punto 1.

## Antes de tocar nada

Lo que dejó la revisión de la tanda 18 (3/12/2026). Un commit cada uno.

1. **Dos signos más que en la Mac van a salir de colores.** En
   `BibleFormatHelpWindow.axaml` («📋 Copiar instrucciones para una IA») y en
   `MediaInspectorWindow.axaml` («📂 Abrir ubicación del archivo») el signo va
   dentro del texto del botón, sin la clase `sign` ni dibujo. En Windows sale
   de una tinta (lo dibuja «Segoe UI Symbol» sola), pero en la Mac cae en el
   emoji de Apple. Hacelos dibujo como los de la 18 (`ClipboardSign` y
   `FolderSign` en el tema, 16 × 16, del color del texto; signo y texto en un
   `StackPanel`, como «Usar como presentación»). Mirá de cerca las dos
   imágenes lado a lado. Windows no se toca.
2. **Las miniaturas de una búsqueda vieja siguen bajándose.** `PixabayThumbnails`
   se corta sólo al cerrar la ventana (`_closing`). Si se busca otra cosa, las
   tarjetas anteriores se van (`ResultsCleared`) pero sus miniaturas siguen
   ocupando los cuatro turnos y las nuevas esperan: con el internet lento de
   una iglesia se nota. Que cada búsqueda nueva corte las miniaturas de la
   anterior (en `PixabayViewModel`, común), con su prueba en
   `PixabayViewModelTests` (un lector falso que no termina: las de la búsqueda
   vieja se cancelan y las nuevas arrancan). «Ver más resultados» no corta
   nada: suma tarjetas.
3. **Los botones que quedaron con sólo un dibujo no tienen nombre.** Antes el
   texto «🗑» o «✏» era su nombre para el lector de pantalla (VoiceOver); con
   el `PathIcon` quedaron mudos. Poneles `AutomationProperties.Name` con el
   mismo texto de su ayuda: tacho de temas (`ThemeManagerWindow`), «Quita el
   cuadro elegido» (`SongDesignerWindow`), lápiz y los dos tachos del
   diseñador del escenario (`StageDesignerWindow`). `LogoManagerWindow` ya lo
   tiene: copiá esa forma. Sumá a `WindowTextTests` (o a una prueba nueva) que
   ningún botón de Avalonia quede sin texto ni nombre.
4. **Pruebas del teclado que faltan** (`DialogKeyTests.Transmission.cs`):
   - Estilos: Enter con el foco en una **plantilla lista** (los botones de
     «Plantillas listas» se arman en el código) guarda y cierra, y Esc con el
     foco en una pestaña de capa (`TabSongs`) cierra sin guardar.
   - Pixabay: Esc con el foco en una **tarjeta** y en «Fotos» cierra la
     ventana.
   Si alguna falla, se arregla como dice la guía (2.1, `WpfEnter`).

Además, para tener en cuenta (no es un commit):

- **La rama `mac` todavía no tiene las tandas 17a, 17b ni 18**: siguen en sus
  ramas (la 18 salió de `claude/mac-17b-designers-2`). Las fusiona Alexis;
  no las fusiones vos.
- **En la Mac no se compiló nada de la 17 ni de la 18.** En la próxima visita
  a la Mac, mirar además los signos que van con la clase `sign` (➕ ⧉ 🖼 📅 ↔
  ↕ ✕): si «Apple Symbols» no tiene alguno, sale el emoji de Apple y hay que
  dibujarlo como los de la 18.
- Diferencias que se aceptaron en la revisión de la 18 (no se persiguen): la
  paleta 🎨 sale rellena (en WPF es de contorno); el 🔇 tiene la cruz más
  chica; en los estilos las filas de casillas son uno o dos píxeles más altas
  y el título «Colores» queda justo abajo del borde; la imagen de Pixabay de
  WPF cambió sólo en «Agregar a» (ahora dice «Fondos», por la muestra).

También antes de empezar:

- **El banco de WPF nunca corre el dispatcher** (guía, sección 5). La ventana
  principal de WPF arranca relojes, el recorrido de bienvenida y el diseño
  guardado en `Loaded` y `ContentRendered`: en el banco no se dispara nada de
  eso. Antes de correr el banco, buscá esas palabras y las de la guía en
  `tests/EcclesiaCast.ScreenBench.Wpf`.
- **`MainViewModel` para los bancos y las pruebas:** se arma como
  `tests/EcclesiaCast.Presentation.Tests/ViewModelWorld.cs` (biblioteca en una
  carpeta temporal, servicios de mentira). Hacé uno igual en
  `tests/pantallas-de-muestra/` (`MainWindowSamples`) que usen los dos bancos.
  **Ojo con el celular:** `MainViewModel` prende el servidor si la biblioteca
  dice `remote.enabled`; en la muestra no se pone, y al terminar se llama
  `StopRemote()` (como `ProgramTests`). Nada de puertos ni de internet.
- **Sumá primero la ventana principal al banco de WPF «como está hoy»**, en un
  commit aparte y antes de tocar WPF: la ventana entera con la muestra, y
  además, por separado, la barra superior y el panel derecho (LIVE y PREVIEW
  juntos, y LIVE y PREVIEW separados). Si la ventana entera no se puede armar
  sin correr el dispatcher, quedan sólo las partes: decilo en el informe.

## 19a — La ventana

### 1. El armazón (`Desktop/Views/MainWindow.axaml`)

Una `MainWindow.axaml` igual a `App/MainWindow.xaml` en su forma de afuera:
las cuatro filas (menú, barra superior, zona central, barra de estado) y en la
zona central las cinco columnas con sus divisores (`LibraryColumn` 270 de
ancho, `PreviewColumn` 320) y la fila de la barra de medios. El menú es el
control que ya existe (`Desktop/Controls/MainMenu.axaml`).

- **Los lugares de las tandas 20 y 21** (biblioteca y playlist, grilla de
  diapositivas, barra de medios, herramientas debajo del LIVE) van como sus
  `Panel` con su título, vacíos.
- **Para que la Mac siga sirviendo para probar**, los controles de
  `TestOperatorWindow` (canciones, diapositivas, Biblia, videos, pestañas de
  medios) pasan a un control **provisorio** (`Desktop/Controls/ProvisionalLibrary.cs`,
  con ese nombre y la palabra «PROVISORIO» en su comentario) que va en el lugar
  de la biblioteca. No se le agrega nada: sólo se muda. Lo borra la tanda que
  ponga la biblioteca de verdad. `TestOperatorWindow` se borra.
- **Dónde va cada bloque** (menú Ver: biblioteca a la derecha, playlist
  arriba, barra de medios arriba, LIVE abajo, LIVE y PREVIEW separados, bloques
  achicados, la columna de íconos y «Volver al diseño original») lo decide hoy
  `App/MainWindow.Layout.cs` en el código de la ventana (`ApplyLayout`, 130
  renglones). **Mudalo primero a lo común** (un `MainLayout` en
  `Presentation`, con pruebas): dado lo elegido y lo achicado, en qué fila y
  columna va cada bloque y qué anchos y altos tiene. Las dos ventanas sólo lo
  aplican. Lo que se guarda ya es común (`MainWindowSettings`). En la Mac se
  conectan todas las filas de Ver; las que mueven bloques todavía vacíos
  igual los mueven.
- La barra de estado, con lo que dice `StatusText` y su destello rojo cuando
  hay un error (`FlashStatusBar` de WPF: si decide algo, a lo común).

Un commit para lo que se muda y otro para la ventana.

### 2. La barra superior

Igual a la de WPF (`MainWindow.xaml`, «Barra superior»): Black, Clear, Logo
(con F1, F2, F3 como `ShortcutHint`), el ▾ de logos, el logo de fondo, Sin
fondo (F4), Temas, Escenario con su ▾, Celular, Buscar en todo, y a la
derecha «Salida:», la lista de pantallas, ↻ y «Poner en vivo».

- Los botones que se prenden (`IsBlackActive`, `IsClearActive`,
  `IsLogoActive`, `IsStageVisible`, `IsRemoteRunning`) van con una clase y su
  estilo (guía 3.2). «Poner en vivo» cambia su texto con tres estados
  (`IsProjecting`, `IsBroadcastOnly` y los dos juntos): clases, como
  «Cuenta regresiva…» del menú.
- **Los dos ▾ arman su menú en el código de WPF** (`LogoPicker_Click` y
  `StageOptions_Click`): qué filas hay, cuál va tildada, los títulos de
  grupo. Eso va a lo común (las filas como datos, con prueba) y cada ventana
  arma su `ContextMenu` con esas filas.
- Los signos: 🎨 de Temas, 🎭 de Escenario, 📱, 🔍, 🖼▦, ↻ y 🔴 / 📡 de
  «Poner en vivo». Los que salgan de colores en la imagen se dibujan en el tema
  como los de la tanda 18 (guía, «Signos que ninguna de las dos letras
  tiene»). **El 🔴 de «Poner en vivo» en WPF es rojo**: se deja rojo (un
  círculo `LiveBrush`), no de un solo color.
- La lista de pantallas va con `ItemTemplate` (guía 2.1), no con
  `DisplayMemberPath`.

### 3. LIVE y PREVIEW

El panel derecho (`RightPanel`) con los dos cuadros: separados (título «LIVE ·
PROYECTADO» y «PREVIEW» con «Siguiente / Escenario») o juntos como pestañas
LIVE · PREVIEW · ESCENARIO (`OutputTabsTemplate`). Todo lo que decide ya está
en `MainViewModel` (`IsOutputMerged`, `MergedTab`, `ShowLivePanel`,
`ShowPreviewPanel`, `PreviewShowsStage`, `PreviewIsStage`,
`OutputAspectRatio`, `ShowTransportInPreview`, `HasVideoPlayback`).

- Los cuadros usan los controles que ya hay en `Desktop/Controls`:
  `ProjectedView` (con `LiveVideoFrame`, `LogoVideoFrame`, `Highlight`,
  `Overlay`, `Countdown`), `StageView` y `AspectFitBox`. El borde rojo del LIVE
  mientras se proyecta (`IsProjecting`) va con una clase.
- **Los controles del video** (`VideoTransportTemplate`): ⏮, ⏪ 10s, ▶/⏸,
  10s ⏩, el tiempo, la barra que se arrastra y **el volumen único**
  (`OutputVolume`, con su %) y «🔇 Sin sonido» / «🔊 Suena». Esto cierra
  «Un solo volumen debajo del EN VIVO» de
  [plan-mac-fase-3.md](plan-mac-fase-3.md): anotalo ahí. Que el volumen suene
  bien en la Mac no se puede comprobar acá (fase 3, «Volumen general»): decilo.
- **No entra:** resaltar palabras haciendo clic sobre el LIVE (en WPF,
  `LiveView_PreviewMouse…` con `SlideView.PhraseBetween`, que la Mac no tiene
  todavía): va con «Resaltar en vivo», en la tanda 21. Tampoco las placas de
  nombre en el LIVE de la Mac (`ProjectedView` de Avalonia no tiene
  `NamePlate`): fase 3, «Salida y escenario».

### 4. Las teclas de la ventana

Las de `Window.InputBindings` de WPF y las flechas de `OnPreviewKeyDown`:

| Tecla | Hace |
|---|---|
| F1, F2, F3, F4 | Black, Clear, Logo, Sin fondo |
| Esc | `EscapeOutputCommand` (dos veces apaga la salida) |
| Ctrl+K y Ctrl+F | Buscar en todo |
| Ctrl+Z y Ctrl+Y | Deshacer y rehacer el cambio de la canción (fuera de una caja de texto) |
| ← y → | `Navigate(±1, repetida)`, salvo con el foco en una caja de texto |

- **Lo que decide `OnPreviewKeyDown`** (cuándo las flechas pasan de
  diapositiva y cuándo son de la caja: `ArrowsDriveSlidesFromSearch`, la
  página web) va a lo común con su prueba; la ventana sólo lee la tecla.
- En la Mac, Ctrl pasa a ⌘ con `KeyGesture` según el sistema (el tema ya tiene
  `PlatformKeyGestureConverter`). El menú global de la Mac es de la tanda 22.
- **Ojo en la Mac:** F1 a F4 son de brillo y sonido salvo con la tecla fn.
  No se cambia nada ahora: anotalo en el informe para la tanda 22.
- Prueba con teclas de verdad (`KeyPressQwerty`), como `DialogKeyTests`: cada
  tecla con el foco en la ventana, y las flechas también con el foco en una
  caja de texto (no pasan) y en la lista de pantallas.

### 5. Imágenes y pruebas de la 19a

- La ventana entera, la barra superior y el panel derecho (juntos y separados,
  con un video en pantalla para que se vean los controles) en los dos bancos,
  con los mismos nombres.
- `The_menu_has_every_row_of_the_WPF_one` ya existe; sumá una igual para la
  barra superior (cada botón y cada ayuda de la de WPF está en la de Avalonia).

## 19b — Conectar

### 6. El menú

La ventana se suscribe a `MainMenu.Requested` y hace lo mismo que
`MainWindow.xaml.cs` de WPF con cada `MenuRequest`:

| Pedido | En la Mac |
|---|---|
| `Settings` | `SettingsDialog.Show()` (ya existe, no modal y una sola) |
| `Exit` | Cerrar la ventana (pasa por el punto 8) |
| `Pixabay` | `IPixabayWindow.Show()` (tanda 18) |
| Las filas de Ver y `ViewMenuOpening` | El `MainLayout` del punto 1, y `SetChecked` al abrir el menú |
| `LearningMode`, `AdvancedMode` | `UiModeChoice` (tanda 16) |
| `RestartSound` | `MainViewModel.RestartSound()` |
| `Transitions` | `MenuDialogs.ShowTransitions()` |
| `About` | `MenuDialogs.ShowAbout()` |
| `Feedback` | `FeedbackDialogs.ShowFromMenu()` |
| `Guide` | `IShell.OpenUrl` con la dirección de la guía (hoy es una constante de WPF, `GuideUrl`: a lo común) |
| `Donate` | La fila sigue escondida, como en WPF; si se ve, `IShell.OpenUrl(AppInfo.DonateUrl)` |
| `Listening` | Sólo si `IsListeningAvailable` (en la Mac no lo está): no se hace nada más |
| `WelcomeTour`, `HelpMenuOpening` y los tutoriales | No entran: tanda 21 |

Celular («Controlar desde el celular…»), «Salida para OBS o vMix…» y
«Estilos de la transmisión…» ya van por comandos de `MainViewModel`: al tener
la ventana de verdad abren las ventanas de la tanda 18. Comprobalo con una
prueba por cada una (con los servicios de mentira: **sin prender el
servidor**). Lo mismo para «Buscar fondos en Pixabay…».

### 7. El arranque, como `App/App.xaml.cs`

En `Desktop/App.axaml.cs`, en este orden (fase 3, puntos 2 a 4 y 8):

1. La ventana de carga, la biblioteca y los servicios (ya está).
2. **Pedir `FeedbackDialogs`** (crea `FeedbackSession`: cuenta la apertura y
   arranca el reloj de la sesión).
3. **`CrashMarker`**: `Begin()` y guardar si la vez anterior terminó mal.
4. La ventana principal, y apuntarle el portapapeles
   (`AvaloniaClipboardText.Window`) y el teclado, como hoy con la provisoria.
5. Con la ventana ya en pantalla: «Acerca de» la primera vez
   (`OneTimeNotice.ShouldShow` con la clave `app.about.seen`, que hoy es una
   constante de `App.xaml.cs` de WPF: a lo común), después
   `OfferInstalledBiblePackageAsync()`, y por último
   `FeedbackDialogs.AskAfterCrash(lastRunCrashed)`. El recorrido de bienvenida
   no (tanda 21).

No entran: buscar versión nueva (`UpdateChecker`, fase 4), el vigilante de la
interfaz (`UiWatchdog`) y una sola copia del programa (tanda 22).

### 8. El cierre

- **Antes de cerrar la ventana:** `FeedbackDialogs.AskOnClosing()`. Abre un
  diálogo desde adentro de `Closing`, que en Avalonia no está probado. La
  prueba comprueba que la ventana espera la respuesta, que un segundo pedido de
  cierre mientras tanto no abre otro y que después se cierra. Si cierra el
  sistema que se apaga (`CloseReason`), no se pregunta.
- **Al salir** (también cuando el sistema se apaga): `FeedbackSession.RecordEnd()`
  **una sola vez** (`FeedbackDialogs` no lo tiene: sumáselo o pedí la sesión)
  y `CrashMarker.End()`, antes de lo que ya hace `ShutDown()`.
- **Cierres que no pide el operador:** `FeedbackSession.Quiet = true` antes de
  cerrar para restaurar una copia (`Relaunch`) y en cualquier otro cierre así.
- Cerrar la ventana principal cierra el programa (ya es así: `ShutdownMode`).

### 9. Cierre de la tanda

- `plan-mac-fase-3.md`: marcar como hechos «Un solo volumen debajo del EN
  VIVO» y la sección «Para la tanda 19».
- La guía: lo que se aprendió (sección 7, «Ya está (tanda 19)»).
- `CHANGELOG.md`, «Sin publicar»: una línea por lo que se nota.

## No entra

- La biblioteca, la playlist, la grilla de diapositivas y arrastrar: tanda 20.
- La Biblia, los medios, el audio, las herramientas (texto rápido, aviso al
  pie, placas, resaltar, tiempos, notas) y el recorrido de bienvenida y los
  tutoriales: tanda 21.
- El menú global de la Mac, ⌘ en todo el programa, «Salir» en el menú del
  programa, una sola copia, soltar archivos desde el Finder: tanda 22.
- La salida en una ventana, YouTube en la Mac y las placas en la salida:
  fase 3 («Salida y escenario») y fase 6.

## Terminado

- Compila sin advertencias. Pasan todas las pruebas: núcleo, parte común y
  Mac, más las nuevas. (Al empezar la 19: 1.762, 485 y 456.)
- El banco de render de WPF da idéntico a la referencia y el de Avalonia sigue
  en 195 de 195.
- Las imágenes de WPF del banco de pantallas son iguales byte a byte antes y
  después (armá el banco en el commit «como está hoy» y en el último, y
  comparalas). Si alguna cambia por la muestra y no por Windows, se explica.
- Cada imagen lado a lado mirada entera (bordes incluidos) y de cerca los
  signos. Lo que queda distinto va en el informe, con el porqué.
- Ni las pruebas ni los bancos salen a internet ni abren un puerto.
- Ninguna pantalla nueva decide nada que no esté en su ViewModel o en lo común.
- La compilación en una Mac queda sin comprobar hasta que se suba: decilo.

**Informe final**, como piden las reglas, más: qué de la guía no sirvió o
faltaba (para corregirla antes de la tanda 20).

## Instrucción para pegar en la sesión nueva

Para la 19a:

```text
Hacé la tanda 19a de la versión de Mac. Hablame siempre en español, simple.
Tu rama sale de claude/tanda-18-mac-review-plan. Si tu rama salió de main y no tiene commits propios, adelantala hasta claude/tanda-18-mac-review-plan.
Leé enteros antes de empezar: docs/plan-mac-reglas.md (cumplí todas las reglas), docs/plan-mac-19.md, docs/guia-wpf-a-avalonia.md y docs/plan-mac-fase-3.md.
Empezá por lo que dejó la revisión de la 18 («Antes de tocar nada») y hacé hasta el punto 5. No hagas la 19b.
No abras el programa ni ninguna ventana. Antes de correr el banco de WPF, revisá que no corra el dispatcher. Nada de internet ni de puertos abiertos en las pruebas. No toques mi biblioteca.
No hagas push ni fusiones: lo reviso yo.
Al final, el informe que pide el encargo y un resumen corto.
```

Para la 19b (después de revisar la 19a):

```text
Hacé la tanda 19b de la versión de Mac. Hablame siempre en español, simple.
Tu rama sale de la rama de la 19a revisada (te la digo yo).
Leé enteros antes de empezar: docs/plan-mac-reglas.md (cumplí todas las reglas), docs/plan-mac-19.md, docs/guia-wpf-a-avalonia.md y docs/plan-mac-fase-3.md.
Hacé los puntos 6 a 9 de la 19b. No arranques la tanda 20.
No abras el programa ni ninguna ventana. Nada de internet ni de puertos abiertos en las pruebas. No toques mi biblioteca.
No hagas push ni fusiones: lo reviso yo.
Al final, el informe que pide el encargo y un resumen corto.
```
