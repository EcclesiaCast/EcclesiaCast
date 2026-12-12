# Tanda 22 — Cosas de Mac: teclas, textos, menú de arriba, salir, una sola copia y soltar desde el Finder

Reglas: [plan-mac-reglas.md](plan-mac-reglas.md) (todas). Cómo se traduce
cada pantalla: [guia-wpf-a-avalonia.md](guia-wpf-a-avalonia.md) (**leela
entera antes de empezar**: la sección 7 tiene lo que dejaron la 19 a la 21c).
Contexto: [plan-mac-fase-3.md](plan-mac-fase-3.md) («Cosas de Mac (tanda
22)», el párrafo «Falta para la tanda 22» y lo que dice de ⌘Q) y
[plan-mac.md](plan-mac.md), secciones 12 y 13 (sólo esas dos tablas).

**Rama:** la de esta sesión, cortada de `claude/encargo-tanda-22-mac` (la
21c revisada, `claude/tanda-21c-mac-c838f3`, con este plan). **Tamaño:** mediano, pero con
dos partes muy distintas. Va en **dos sesiones**:

- **22a** — las teclas y los textos (puntos 1 a 6): todo lo que dice «Ctrl»,
  «Supr», «F3», «Windows», «el Explorador» o «PowerPoint» y en la Mac tiene que
  decir otra cosa, y las teclas que faltan en la Mac (⌘1 a ⌘4, ⌘ + borrar).
  Es trabajo de lo común, de textos y de pruebas: **Sonnet** alcanza.
- **22b** — lo que le habla al sistema de la Mac (puntos 7 a 12): el menú de
  arriba de la pantalla, ⌘Q y salir, una sola copia abierta y soltar archivos
  desde el Finder. Es lo nuevo y lo que no se puede ver acá: **Opus**.

La 22b sale de la rama de la 22a ya revisada. No arranques la tanda 23.

Lo que sigue se comprobó contra el código el 11/12/2026, sobre la 21c
revisada (`83abb6e`). Si algo no coincide, gana el código y se anota en el
informe.

## Para qué

Que en una Mac el programa se maneje como un programa de Mac: los textos
dicen las teclas que hay en ese teclado (⌘, fn), el menú está arriba de la
pantalla con «Acerca de», «Ajustes…» y «Salir» donde la Mac los pone, ⌘Q
pregunta lo mismo que cerrar la ventana, no se abren dos copias y se pueden
soltar archivos desde el Finder. **En Windows no cambia nada**: ni lo que se
ve, ni las teclas, ni los textos (regla 11).

## Lo que ya está (no se hace de nuevo)

- **Las teclas con ⌘ ya andan** en la ventana de la Mac:
  `MainWindow.AddCommandKeys` (⌘K, ⌘F, ⌘Z, ⌘Y) usa
  `PlatformSettings.HotkeyConfiguration.CommandModifiers`; ⌘+Enter de Texto
  rápido, Aviso al pie y Notas (`{OnPlatform Ctrl+Enter, macOS=Meta+Enter}`);
  ⌘ + rueda en la grilla y en la barra de medios; ⌘+A de la barra de medios;
  ⌘+clic en las versiones de la Biblia y en las tarjetas
  (`AvaloniaKeyboardState`). El menú ya muestra «⌘,» y «⌘K» en la Mac
  (`MainMenu.axaml`, `InputGesture` con `OnPlatform`). Lo que falta son los
  **textos** que lo cuentan.
- **Cerrar la ventana principal ya sale** (`ShutdownMode.OnMainWindowClose`
  en `App.axaml.cs`), con la pregunta de los comentarios
  (`MainWindow.Closing.cs`, `ClosingQuestion`). WPF no pregunta nada más al
  cerrar (ni si está proyectando): la Mac tampoco.
- **Los textos que nombran el sistema ya tienen un modelo**: el ViewModel
  elige según `IPlatformInfo.System` (`SongImportViewModel.OpenFolderText`
  dice «el Finder», `SettingsViewModel.SoundText`,
  `RemoteControlViewModel.NetworkNote`, `BibleFormatHelpViewModel` dice
  «⌘V»), y la prueba de textos (`WindowTextTests`) los deja afuera con un
  motivo. Se sigue igual.
- **Los pasos de un tutorial que hablan de algo que la Mac no tiene ya se
  saltean** (`TourParts.StepsHere`, con `NeededFeatures`). En la Mac, del 09
  quedan tres pasos: la entrada (`MediaButtons`), 🎞 Pixabay y 🎲.

## Antes de tocar nada (las dos sesiones)

- Anotá cuántas pruebas pasan al empezar (núcleo, parte común y Mac).
- **El banco de WPF no se toca en esta tanda**: nada de lo que se hace cambia
  WPF. Si igual hace falta correrlo, buscá antes en
  `tests/EcclesiaCast.ScreenBench.Wpf` lo que dice la guía (sección 5: nunca
  correr el dispatcher).
- **Banco de pantallas de Avalonia, «como está hoy»:** corrélo al empezar y
  guardá las imágenes aparte. Corre en Windows, así que al terminar tienen que
  dar **iguales byte a byte**: todo lo de esta tanda es sólo de la Mac. Si
  alguna cambia, es un error (salvo las imágenes nuevas «-mac» del punto 6).

---

## 22a — Las teclas y los textos

### 1. Un solo lugar que dice cómo se llama cada tecla

Hoy cada texto escribe «Ctrl», «Supr» o «F3» a mano, igual que WPF (las
pruebas de contenido lo piden). Hace falta **una pieza común** (en
`EcclesiaCast.Presentation`, por ejemplo `KeyNames`) que, dado el sistema
(`PlatformSystem`), pase un texto escrito para Windows al de la Mac. En
Windows devuelve **el mismo texto, sin tocarlo**. Con pruebas de cada caso.

Lo que cambia en la Mac (la tabla va en la pieza, no repartida):

| En Windows | En la Mac | Por qué |
|---|---|---|
| `Ctrl+K`, `Ctrl+Enter`, `Ctrl+Z`… | `⌘K`, `⌘+Enter`, `⌘Z`… | ⌘ es la tecla de comando |
| `Ctrl+clic` | `⌘+clic` | En la Mac, control+clic es el clic derecho |
| `Ctrl + rueda del mouse` | `⌘ + rueda del mouse` | Ya lo lee así (`CommandModifiers`) |
| `Ctrl+Y` (rehacer) | `⌘⇧Z` | Es el de la Mac; ⌘Y sigue andando (punto 3) |
| `Supr` / `Suprimir` | `borrar` (con ⌘ o fn; ver punto 3) | El teclado de la Mac no tiene Supr |
| `F3` de buscar en la letra | `⌘G` | Sin fn, F3 abre Mission Control (punto 3) |
| `F1` a `F4` de la salida | `⌘1` a `⌘4` | Ídem, con brillo y sonido (punto 2) |

Decidí vos la forma exacta de cada frase (si queda «⌘K» o «⌘+K»), pero que
sea **una sola** en todo el programa y la que ya usa la Mac donde existe
(«⌘V» en `BibleFormatHelpViewModel`). Si
algún reemplazo no se puede hacer sin entender la frase (por ejemplo «F3»
de Logo contra «F3» de buscar), la pieza recibe la frase entera, no busca y
reemplaza a ciegas: mejor una tabla de frases que un `Replace` que rompa otra.

### 2. ⌘1 a ⌘4 en la Mac

En la Mac, F1 a F4 sin fn son brillo y Mission Control (plan, sección 13:
«Se suman ⌘1 a ⌘4. F1–F4 siguen funcionando»). Hoy la ventana sólo tiene
`F1` a `F4` (`MainWindow.axaml`, `Window.KeyBindings`, líneas 128 a 131).

- Sumá ⌘1 (Black), ⌘2 (Clear), ⌘3 (Logo) y ⌘4 (Sin fondo) **sólo en la
  Mac** (con `CommandModifiers`, como `AddCommandKeys`; en Windows Ctrl+1 a
  Ctrl+4 no existen y no se agregan). F1 a F4 quedan.
- En la Mac, lo que muestra el botón en el diseño de aprendizaje
  (`ShortcutHint.Text`, hoy «F1»…«F4») dice «⌘1»…«⌘4», y las ayudas («tecla
  F1») y el menú Proyección (`InputGesture="F1"`) igual. En
  `TransitionsWindow.axaml` («Pantalla negra (F1)», «Logo (F3)») también.
- Mirá que ⌘1 a ⌘4 no los use ya otra cosa de la ventana ni una caja de texto.
- **Prueba:** con `AvaloniaKeyboardState(KeyModifiers.Meta)` y la tecla de
  verdad (como en la 21a), ⌘1 pone Black y ⌘3 el logo; en la ventana de
  Windows, Ctrl+1 no hace nada.

### 3. Borrar, buscar en la letra y rehacer en el teclado de la Mac

- **Supr.** Quitan con Supr (`Key.Delete`): la playlist
  (`PlaylistBlock.axaml.cs`, línea 135), la lista de audios
  (`MusicTab.axaml.cs`, `AudioListKeys`), la barra de medios
  (`MediaBar.axaml.cs`, `MediaBarKeys`) y el diseñador del escenario
  (`StageDesignerWindow.axaml.cs`, línea 475). En la Mac, la tecla «borrar»
  grande es `Key.Back`; fn + borrar da `Key.Delete`. Lo de Mac es
  **⌘ + borrar** para quitar algo de una lista: sumalo en la Mac a esas cuatro
  (fn + borrar sigue andando). Borrar solo, sin ⌘, **no** quita nada: es muy
  fácil apretarlo sin querer. Lo que hace cada tecla ya es común
  (`AudioListKeys`, `MediaBarKeys`): la regla nueva va ahí, con prueba, y la
  playlist y el escenario la usan igual. Ojo: dentro de una caja de texto,
  ⌘ + borrar es de la caja.
- **F3 de buscar en la letra** (`SlidesBlock.axaml.cs`, líneas 40 y 41, y
  `LyricsSearchKeys`): en la Mac sumá **⌘G** (siguiente) y **⌘⇧G**
  (anterior), que es lo de la Mac para «buscar el siguiente». F3 queda.
- **Rehacer:** en la Mac sumá **⌘⇧Z** al lado de ⌘Y (`AddCommandKeys`).
- **Prueba:** cada tecla nueva con tecla de verdad, y en Windows que no haya
  ninguna nueva.

### 4. Los textos de la ventana de la Mac

Todos los textos de las pantallas de Avalonia que nombran una tecla de
Windows, el Explorador o Windows. Encontrados el 11/12:

| Dónde | Qué dice hoy |
|---|---|
| `Controls/BibleTab.axaml` 160, 230, 255, 272 | «Ctrl+clic» (cuatro ayudas y la línea bajo las versiones) |
| `Controls/BibleTab.axaml` 352 | «Ctrl+K busca en canciones, Biblia y medios a la vez» |
| `Controls/MediaBar.axaml` 193 | «Ctrl + rueda del mouse sobre la barra» |
| `Controls/SlidesBlock.axaml` 244 | «↓ o F3 la siguiente» |
| `Controls/SlidesBlock.axaml` 377 | «Ctrl + rueda del mouse sobre la grilla» |
| `Controls/QuickTextTab.axaml` 15, 20, 35 | «Ctrl+Enter» (el atajo del botón y dos ayudas) |
| `Controls/MusicTab.axaml` 117 | «Supr: quitar de la lista» |
| `Controls/PlaylistBlock.axaml` 71 | «Supr: quitar» |
| `Controls/MainMenu.axaml` 109 | «Reiniciar el sonido»: «la salida de audio de Windows… siguen solos la salida de Windows» |
| `Views/MainWindow.axaml` 94 | El volumen: «No toca el volumen de Windows» |
| `Views/MainWindow.axaml` 237 a 269 | «F1»…«F4» (punto 2) |
| `Views/MainWindow.axaml` 316 | «(Ctrl+K)» del buscador de arriba |
| `Views/StageDesignerWindow.axaml` 110, 132 | «(Suprimir)», «Suprimir lo quita» |
| `Views/TransitionsWindow.axaml` 29, 45 | «Logo (F3)», «Pantalla negra (F1)» |

Cómo:

- **El texto escrito en el `.axaml` sigue siendo el de WPF** (así las
  pruebas de contenido siguen comparando contra WPF), y en la Mac se muestra
  el que da la pieza del punto 1. Buscá la forma más simple que lo logre sin
  repetir el texto: por ejemplo una extensión de marcado
  (`{controls:Keys 'texto de WPF'}`) o un convertidor. Si las pruebas de
  contenido leen el atributo, que sepan leer adentro de la extensión: no se
  saca ningún texto de esas pruebas con «22».
- Lo que no es una tecla (el volumen y «Reiniciar el sonido») va como
  `SettingsViewModel.SoundText`: el ViewModel elige el texto según el sistema,
  y `WindowTextTests` / `MainWindowTests.*Content` lo dejan afuera con su
  motivo. Que diga lo que hay en la Mac (el volumen del sistema, la salida de
  sonido elegida en Ajustes del Sistema), sin prometer nada que no esté.
- **Prueba:** una prueba recorre todas las pantallas de Avalonia
  (`Views/*.axaml` y `Controls/*.axaml`) y, como Mac, ningún texto que se ve
  dice «Ctrl», «Supr», «Suprimir», «Windows» ni «Explorador» (salvo las
  excepciones con motivo, que tienen que ser pocas y nombradas). En Windows,
  lo que se ve es letra por letra lo de hoy.

### 5. Los textos del ViewModel

Textos que arma `MainViewModel` y salen en la barra de estado o en una ayuda:

- «Ctrl+K busca en todo» (`MainViewModel.Bible.cs`, 478 y 486).
- «…presioná Ctrl+Enter» (`MainViewModel.cs`, 170).
- «Ctrl+Z la trae de vuelta», «Ctrl+Z lo deshace» (`MainViewModel.Songs.cs`,
  366 y 398).
- Las ayudas de deshacer y rehacer y el aviso del candado, con Ctrl+Z / Ctrl+Y
  (`MainViewModel.SongTools.cs`, 39, 64 a 90 y 119).
- El de «Seguir la canción» que dice «silenciada en Windows»
  (`MainViewModel.Listening.cs`, 263) no se ve en la Mac (no hay
  `Feature.FollowSong`): se deja.
- Lo de proyectar otra ventana y el WebView2 (`MainViewModel.Window.cs`,
  `.Web.cs`, `.YouTube.cs`) tampoco se ve en la Mac: se deja.

Pasan por la pieza del punto 1 con `_platformInfo.System`. Con pruebas en
`EcclesiaCast.Presentation.Tests` (una plataforma de prueba Mac, como
`SettingsViewModelTests`): en Windows dicen lo de hoy, en la Mac lo de la Mac.

### 6. Los tutoriales y el recorrido

**El recorrido** (`Core/Ui/WelcomeTour.cs`):

- «Biblia» dice «Ctrl+clic suma una segunda» (línea 52; esto no estaba
  anotado en la fase 3).
- «Medios» dice «Imágenes, videos, PDF y PowerPoint» (línea 58). En la Mac
  no se trae PowerPoint (no hay `Decks`; `DocumentImporter` da el aviso):
  tiene que decir «PDF» sin PowerPoint. También dice «Arrastrá archivos acá»:
  después de la 22b es cierto en la Mac, así que queda.

**Los tutoriales** (`Core/Tutorials/*.txt`):

| Archivo | Línea | Qué dice |
|---|---|---|
| 02 | 24 | «un PDF o un PowerPoint de la barra de medios» |
| 03 | 32 | «Con Ctrl+clic sumás otra» |
| 04 | 9 | «tus imágenes, videos, PDF y PowerPoint» |
| 04 | 14 | «arrastrar los archivos desde el Explorador» |
| 04 | 50 | «F4», «F1, F2 y F3» |
| 06 | 27 | «La primera vez, Windows puede preguntar por la red» |
| 09 | 1 y 9 | El título («Proyectar YouTube, web, ventanas y más») y el paso de entrada nombran YouTube, la web y otra ventana, que en la Mac no están |
| 10 | 27 y 45 | «Ctrl+Enter», «Clear (F2)» |
| 11 | 39 | «Ctrl+Enter» |

Cómo:

- **Cada paso que cambia en la Mac lleva su texto de Mac escrito a mano** en
  el mismo archivo: una línea opcional `texto-mac:` (y `titulo-mac:` para el
  título del 09) que el lector de tutoriales (`Core/Ui/Tutorial.cs`) acepta.
  Así se lee y se corrige fácil, sin reemplazos escondidos. Lo mismo para el
  recorrido: un texto de Mac opcional en `TourStep`, y una forma de pedir los
  pasos de un sistema (`WelcomeTour.StepsFor(PlatformSystem)` o parecido).
  Windows usa `texto:` como hoy.
- El de la red (06) dice lo mismo que `RemoteControlViewModel.MacNetworkNote`.
- El 09 en la Mac: título y entrada que hablen de lo que queda (fondos de
  Pixabay y uno al azar).
- **Prueba:** una prueba lee todos los tutoriales y el recorrido y, para la
  Mac, ningún paso que se muestra (después de `StepsHere`) dice «Ctrl»,
  «Supr», «Explorador», «Windows», «PowerPoint» ni «F1»…«F4». Y otra que en
  Windows los pasos son letra por letra los de hoy.
- Imágenes nuevas del banco de Avalonia, como Mac (con la plataforma y el
  teclado de prueba de Mac): `principal-mac` (la ventana entera, diseño de
  aprendizaje, con ⌘1…⌘4 en los botones) y `recorrido-biblia-mac` (la
  tarjeta de Biblia). Si el banco no puede hacerse pasar por Mac sin tocar
  mucho, se dice y se prueba con pruebas de texto.

### Cierre de la 22a

- `CHANGELOG.md`, «Sin publicar»: una línea para la Mac («En la Mac, los
  textos y las ayudas dicen ⌘ y las teclas de su teclado; ⌘1 a ⌘4 hacen lo
  de F1 a F4»).
- La guía, sección 7: «Ya está (tanda 22a)» con lo aprendido.

---

## 22b — Lo que le habla a la Mac

### 7. El menú arriba de la pantalla

Hoy el menú de la Mac es el de la ventana (`Controls/MainMenu.axaml`, un
`Menu` dentro de la ventana, igual que en Windows). En la Mac va **arriba de
la pantalla**, con `NativeMenu` (plan, sección 13).

- **Un solo menú.** Las filas siguen escritas una vez, en `MainMenu.axaml`.
  En la Mac, el menú de arriba se arma **a partir de esas filas** (título,
  comando, `Tag` de `MenuRequest`, tilde, atajo, si está prendida o visible)
  y el menú dentro de la ventana se esconde. En Windows queda como hoy. Que
  ninguna fila exista sólo en uno de los dos: una prueba arma el menú de la
  Mac en memoria y lo compara fila por fila con el de la ventana.
- **El menú del programa** (el primero, «EcclesiaCast»): «Acerca de
  EcclesiaCast», «Ajustes…» (⌘,) y «Salir de EcclesiaCast» (⌘Q). En la Mac
  esas tres filas **no** se repiten en Archivo y Ayuda. Avalonia suma solo
  una fila de salir al menú del programa: comprobá en qué idioma la pone; si
  sale en inglés y no se puede cambiar, se pone la propia y se dice en el
  informe. Los títulos sin el `_` de los atajos de Windows («_Archivo»).
- **Lo que cambia mientras el programa corre:** los tildes de Ver (hoy se
  ponen al abrir el menú, `MenuRequest.ViewMenuOpening`), Ayuda → Tutoriales
  (se llena al abrir Ayuda, `HelpMenuOpening`), «Colaborar…» (sólo con
  página) y los diseños de aprendizaje y avanzado (`TickUiMode`). En el menú
  de arriba eso se hace cuando el sistema lo pide (`NativeMenu.NeedsUpdate`,
  o lo que tenga Avalonia 12.1.6).
- **Con otra ventana adelante** (Ajustes, el editor de canciones…), arriba
  queda sólo el menú del programa: está bien así en la Mac.
- **Los tutoriales que abren un menú de la barra** (`abrir: menu:…` en el
  03, 04, 05 y 08: `MenuBibles`, `MenuBackgrounds`, `MenuBroadcast`,
  `MenuSongs`) no pueden abrir el menú de arriba ni iluminarlo. En la Mac esos
  pasos **se muestran igual, sin iluminar nada y sin abrir nada** (la tarjeta
  sola, como el saludo): el texto («En el menú Biblias…») sigue siendo cierto.
  La regla va a lo común (`TourParts`), con prueba; en Windows no cambia. Lo
  mismo con cualquier paso del recorrido que señale el menú.
- **No se pone ⌘W** en la ventana principal: cerraría el programa.
- **Prueba:** el armado del menú de la Mac, en memoria, en Windows (todas las
  filas, sus atajos y sus tildes) y que un clic en una fila del menú de
  arriba hace lo mismo que la de la ventana (`OnMenuRow`). Que el menú se vea
  arriba de verdad queda para la Mac: decilo.

### 8. ⌘Q y «Salir» preguntan lo mismo que cerrar la ventana

Hoy, «Salir» de Archivo llama a `Close()` y pregunta bien. Pero ⌘Q y «Salir»
del menú del programa (y clic derecho en el Dock → Salir) llegan como pedido
de cierre del programa: Avalonia da `ShutdownRequested` y cierra cada ventana
con `CloseReason` de programa, y `MainWindow.OnClosing` **no pregunta** con
`ApplicationShutdown` (lo anotó la fase 3).

- En la Mac, ⌘Q tiene que hacer **lo mismo que cerrar la ventana**: la
  pregunta de los comentarios cuando toca, y después salir. Por ejemplo:
  frenar `ShutdownRequested` y pedirle a la ventana principal que se cierre
  como si fuera el operador.
- **El apagado de la Mac no pregunta ni frena** (como hoy en Windows). Mirá
  si Avalonia deja distinguir el apagado de ⌘Q; si no deja, se dice en el
  informe y se elige lo que nunca frena un apagado.
- `RecordEnd` sigue pasando **una sola vez** (`ProgramRun.End`), salga por
  donde salga.
- **Prueba:** en memoria, un pedido de cierre del programa con la pregunta
  pendiente pregunta una vez y después cierra; un segundo ⌘Q mientras tanto
  no abre otra; con apagado no pregunta (con `ClosingQuestion`, común).

### 9. Una sola copia abierta

Windows lo hace en WPF con un `Mutex` y piezas de Windows
(`App/Services/SingleInstance.cs`, llamado al empezar `App.xaml.cs`): si ya
hay una copia con la misma carpeta de datos, la trae al frente y se va. **Eso
no se toca.** El programa de Avalonia todavía no tiene nada.

- Una **traba en la carpeta de datos** (plan, sección 13): un archivo que la
  copia abierta tiene tomado (`FileShare.None`) mientras corre, con su número
  de proceso adentro. Va en lo común (sin WPF), y la usa el programa de
  Avalonia en `Program.cs` o al empezar `App`, **antes** de abrir la
  biblioteca y de escribir el registro.
- Si ya hay una: la segunda trae al frente a la primera y se va sin abrir
  nada. En la Mac, con el número de proceso y la parte de Mac que ya llama al
  sistema (`Platform.Mac/ObjC.cs`, por ejemplo con `NSRunningApplication`);
  si no se puede, un aviso corto («EcclesiaCast ya está abierto») y se va.
- **Esperar un momento** a que se suelte la traba, como WPF (1,5 segundos):
  al volver a abrirse después de restaurar una copia, `Relaunch` arranca la
  nueva (`open -n` en la Mac) mientras la vieja todavía se cierra.
- Con `ECCLESIACAST_DATA_DIR` apuntando a otra carpeta, otra copia **sí**
  abre (como en Windows): la traba es por carpeta.
- Abierto desde el Finder, la Mac ya no abre una segunda copia (trae la
  primera). Abierto desde la terminal sí la abriría: para eso es la traba.
- **Prueba:** dos trabas sobre la misma carpeta temporal (la segunda no
  entra), una que se suelta deja entrar a la que espera, y dos carpetas
  distintas entran las dos. Sin abrir ningún programa.

### 10. Soltar archivos desde el Finder

En WPF se pueden soltar archivos del Explorador en **dos** lugares
(`MainWindow.xaml.cs`, `DroppedFiles` y alrededores):

- **La barra de medios** (`MediaPanel_DragOver`, `_Drop`): borde de color
  mientras pasan por encima, y al soltar `vm.ImportMediaFiles(files)`
  **fuera del soltar** (`Dispatcher.BeginInvoke`: un PDF abre un diálogo y el
  Explorador queda trabado mientras el soltar no termina).
- **La lista de audios** (`AudioList_DragOver`, `_Drop`): acepta si alguno es
  audio (`AudioFiles.IsAudio`) y llama a `vm.AddAudioFiles(files)`.

**La playlist no recibe archivos en WPF** (sólo filas, canciones y medios del
programa; `PlaylistBody_Drop`): el encargo de la 21 la nombraba, pero gana el
código. No se agrega en la Mac.

- En la Mac, lo mismo en `Controls/MediaBar` y `Controls/MusicTab`, con
  `DataFormat.File` y `TryGetFiles()` (cada archivo por `Path.LocalPath`).
  Lo que el programa arrastra adentro (canciones, filas, medios, con sus
  formatos de `RowDrag` y `SlidesBlock.Drag`) **pasa sin tocar**: el soltar de
  archivos sólo mira archivos. Ojo con la barra de medios, que ya recibe
  tarjetas sobre sus pestañas (`MediaBar.Drag.cs`).
- Qué se acepta y con qué efecto (copiar, nada) va a lo común si hoy lo decide
  la ventana de WPF, con prueba, y WPF lo usa igual sin cambiar lo que hace.
- Los textos que hoy se sacaron en la Mac por esto (`NotOnTheMac` con «22» en
  `MainWindowTests.MediaContent.cs`: «Arrastrá acá tus audios…» y «También se
  pueden arrastrar desde el Explorador.») **vuelven**, el segundo con «el
  Finder» en la Mac (como `OpenFolderText`).
- **Prueba:** si `Avalonia.Headless` deja simular soltar archivos, los casos
  (medios a la barra, audios a la lista, un archivo que no es audio a la
  lista no entra, una tarjeta del programa sigue moviéndose como antes); si
  no, la parte común y que la ventana llame bien, y se dice que el arrastre
  desde el Finder queda para la visita a la Mac. Con archivos de
  `tests/medios/` y una carpeta de datos temporal.

### 11. Lo demás de la sección 13 que es de esta tanda

- **El Dock:** con la ventana minimizada, un clic en el ícono del Dock la
  vuelve a mostrar (en Avalonia, `IActivatableLifetime` con
  `ActivationKind.Reopen`). Si ya lo hace sola, no se agrega nada; decilo.
- **Nada más:** la pantalla completa, Spaces, App Nap, que no se duerma, el
  firewall y el permiso de «Red local» son de otras tandas o ya están (la
  salida, `MacPowerGuard`). No se tocan.

### 12. Cierre de la tanda

- `plan-mac-fase-3.md`: marcar como hechas «Cosas de Mac (tanda 22)», «Falta
  para la tanda 22» (los textos de tutoriales y recorrido) y lo de ⌘Q; sacar
  de las tablas lo que diga «tanda 22» y ya esté, y dejar en «Sin comprobar en
  una Mac» lo que sólo se ve allá.
- La guía, sección 7: «Ya está (tanda 22b)» con lo aprendido, y sacar de
  «Falta» el menú global, Cmd en los textos, soltar desde el Finder y los
  textos de los tutoriales.
- `plan-mac.md`, sección 12: la fila «Atajos» ya dice lo que quedó.
- `CHANGELOG.md`, «Sin publicar»: una línea por lo que se nota en la Mac (el
  menú arriba, ⌘Q pregunta como cerrar, una sola copia, soltar desde el
  Finder).

## No entra

- La tanda 23 (revisión cruzada de la fase).
- Ayuda → «Qué falta en Mac» y la tabla de la página (plan, sección 12): fase 4.
- PowerPoint en la Mac por Keynote: fase 6. El aviso al elegir un `.pptx`
  (`DocumentImporter`) queda como está; si en la Mac dice algo falso, anotalo
  en el informe para la fase 6, no se cambia acá.
- Que una flecha apretada frene al final de un elemento de la playlist
  (Avalonia no avisa la tecla repetida).
- yt-dlp para la Mac: tanda 24.
- El video en las placas de nombre de la salida de Mac.
- Probar en una Mac de verdad: queda para la visita.

## Terminado (cada sesión)

- Compila sin advertencias. Pasan todas las pruebas: núcleo, parte común y
  Mac, más las nuevas (cuántas al empezar y cuántas al terminar).
- El banco de render de WPF da idéntico a la referencia y el de Avalonia sigue
  en 195 de 195.
- Las imágenes del banco de pantallas de Avalonia (corrido en Windows) son
  iguales byte a byte antes y después. Las nuevas «-mac», miradas enteras.
- **En Windows no cambia nada:** ni un texto, ni una tecla, ni el menú. Las
  pruebas de contenido contra WPF siguen sin excepciones nuevas por esta
  tanda (salvo las que pasan al ViewModel, con su motivo).
- Ni las pruebas ni los bancos salen a internet, abren un puerto o abren el
  programa.
- Lo que sólo se ve en una Mac (el menú arriba, ⌘Q, el Dock, la copia que
  viene al frente, soltar desde el Finder, ⌘1 a ⌘4 y ⌘G en un teclado de
  Mac) queda sin comprobar hasta que se suba: decilo, y sumalo a la lista de
  la visita (`docs/plan-mac.md`, sección 7.3).

**Informe final**, como piden las reglas, más: qué de la guía no sirvió o
faltaba (para corregirla antes de la sesión siguiente).

## Instrucción para pegar en la sesión nueva

Para la 22a (Sonnet):

```text
Hacé la tanda 22a de la versión de Mac. Hablame siempre en español, simple.
Tu rama sale de claude/encargo-tanda-22-mac. Si tu rama salió de main y no tiene commits propios, adelantala hasta claude/encargo-tanda-22-mac.
Leé enteros antes de empezar: docs/plan-mac-reglas.md (cumplí todas las reglas), docs/plan-mac-22.md, docs/guia-wpf-a-avalonia.md y docs/plan-mac-fase-3.md.
Empezá por «Antes de tocar nada» y hacé los puntos 1 a 6 (las teclas y los textos), con sus pruebas y el cierre de la 22a. No hagas la 22b.
En Windows no puede cambiar nada: ni un texto, ni una tecla.
No abras el programa ni ninguna ventana. Antes de correr el banco de WPF, revisá que no corra el dispatcher. Nada de internet ni de puertos abiertos en las pruebas. No toques mi biblioteca.
No hagas push ni fusiones: lo reviso yo.
Al final, el informe que pide el encargo y un resumen corto.
```

Para la 22b (Opus, después de revisar la 22a):

```text
Hacé la tanda 22b de la versión de Mac. Hablame siempre en español, simple.
Tu rama sale de la rama de la 22a revisada (te la digo yo).
Leé enteros antes de empezar: docs/plan-mac-reglas.md (cumplí todas las reglas), docs/plan-mac-22.md, docs/guia-wpf-a-avalonia.md, docs/plan-mac-fase-3.md y docs/plan-idiomas.md (aprobado el 11/12).
Hacé «Antes de tocar nada» y los puntos 7 a 12 (el menú de arriba, ⌘Q, una sola copia, soltar desde el Finder y el cierre de la tanda). No arranques la tanda 23.
Todo texto nuevo que escribas (menús, avisos, preguntas) dejalo concentrado en pocos lugares, completo y sin armar frases con pedazos sueltos, como se hizo con KeyNames y SystemTexts en la 22a: así la tanda I1 de idiomas lo migra fácil. No agregues texto repartido por el código. Anotá en el informe qué archivos tienen los textos nuevos.
En Windows no puede cambiar nada: el menú, el cierre y la copia única de WPF quedan como están.
No abras el programa ni ninguna ventana. Antes de correr el banco de WPF, revisá que no corra el dispatcher. Nada de internet ni de puertos abiertos en las pruebas. No toques mi biblioteca.
No hagas push ni fusiones: lo reviso yo.
Al final, el informe que pide el encargo y un resumen corto.
```
