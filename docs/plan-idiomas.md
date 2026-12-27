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
| **I1** ✅ 13/12 | Después de la 23, antes de la 24 | La base (§3) y la regla nueva en `plan-mac-reglas.md`: ningún texto escrito a mano en `Desktop` ni en `Presentation` | Opus | M |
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

### Cómo quedó la I1 (13/12/2026, rama `claude/tanda-i1-mac-idiomas`, sobre la 23b)

- **Textos:** `Presentation/Strings/Textos.resx` y uno por idioma; la clase
  `Textos` la escribe el build (`Textos.Ajustes_General_Idioma`). El español
  va dentro del programa; cada idioma es una carpeta aparte (`pt-BR/`, `en/`,
  `it/`, `qps-ploc/`). Una clave que no existe se ve como ⟦clave⟧.
- **Pantallas:** `{t:T clave}` (`Desktop/Texts/TExtension.cs`). Ya pasa el
  texto por `KeyNames`, así que reemplaza a `{controls:Keys …}` cuando el
  texto se saca; la prueba que compara con WPF lee `{t:T …}` como su texto en
  español.
- **Idioma:** Ajustes → **General** (sección nueva, la primera). Se guarda en
  el ajuste `ui.language`; si no hay, el del sistema (cualquier portugués es
  el de Brasil); si no, español. Se aplica al abrir, después de preparar la
  biblioteca y antes de la ventana principal: **la pantalla de carga sale
  antes y queda en el idioma del sistema** (la I4 puede moverla o dejarla sin
  texto). Sólo cambia el idioma de los textos; fechas y números siguen al
  sistema (eso se revisa en la I7).
- **Pruebas:** `TextFileTests` (claves en todos los idiomas, con aviso si
  falta una; pseudo-idioma al día), `LooseTextTests` (la lista
  `tests/EcclesiaCast.Desktop.Tests/textos-sueltos.txt`: **2.388 renglones en
  150 archivos** al empezar) y `LanguageSettingsTests` (elegir, guardar, abrir
  en portugués, y Ajustes dibujado en pseudo-idioma).
- **Para probar en la Mac:** que la primera vez tome el idioma de macOS (en
  Windows lo da `CurrentUICulture`; en macOS conviene mirarlo con la Mac
  prestada, con el sistema en portugués o inglés).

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

## 5b. Dónde quedan textos escritos a mano (para la I1)

Medido en la tanda 23 (12/12/2026), sobre la rama de la 23, **sin sacar
nada**. El número es aproximado: renglones con un texto para la gente (en los
`.axaml`, atributos como `Text`, `Content`, `Header`, `ToolTip.Tip`, `Title`
que no son un enlace; en los `.cs`, textos entre comillas con palabras en
español, sin contar los del registro, los comentarios ni las excepciones
internas). Sirve para la lista de excepciones inicial de la prueba de «textos
sueltos» (§3) y para repartir el trabajo. Total: unos **1.175** renglones en
49 `.axaml` de `Desktop`, **unos 30** en 18 `.cs` de `Desktop` y unos
**1.040** en 83 `.cs` de `Presentation`.

**Desktop, pantallas (`.axaml`) — I4, I5 e I6:**

| Tanda | Archivos (renglones) |
|---|---|
| I4 (diálogos simples, Biblia y canciones) | `SettingsWindow` (48), `SongEditorWindow` (19), `BibleFormatHelpWindow` (18), `SongImportWindow` (16), `FeedbackWindow` (14), `CountdownWindow` (14), `TransitionsWindow` (12), `AboutWindow` (12), `WebSongSearchWindow` (9), `BibleImportWindow` (9), `TrashWindow` (7), `BiblePackageWindow` (5), `SplashWindow` (4), `QuickTextWindow` (4), `GlobalSearchWindow` (4), `TextPromptWindow` (3), `LightCopyWindow` (3), `YouTubeDownloadWindow` (2), `NoticeWindow` (2), `ChoiceWindow` (2), `Controls/NumericField` (3) |
| I5 (diseño, remoto y transmisión) | `ThemeManagerWindow` (153), `BroadcastStyleWindow` (77), `SongDesignerWindow` (74), `MediaInspectorWindow` (68), `NamePlateDesignerWindow` (63), `LogoManagerWindow` (53), `StageDesignerWindow` (29), `MediaTabRuleWindow` (22), `BroadcastWindow` (18), `RemoteControlWindow` (13), `ColorPickerWindow` (13), `PixabayWindow` (12) |
| I6 (ventana principal y recorrido) | `MainWindow` (91), `Controls/MainMenu` (88), `BibleTab` (35), `PlatesTab` (29), `TimesTab` (24), `SlidesBlock` (20), `SongsTab` (18), `MusicTab` (18), `MediaBar` (16), `OverlayTab` (10), `NotesTab` (6), `PlaylistBlock` (5), `WelcomeTourOverlay` (3), `QuickTextTab` (3), `HighlightTab` (3), `SlideView` (1) |

Ojo: muchos ya van envueltos en `{controls:Keys '…'}` (tanda 22a). La I1 tiene
que decidir cómo convive esa extensión con la de textos (`{t:T …}`): lo más
simple es que la de textos devuelva el texto ya pasado por `KeyNames`.

**Desktop, código (`.cs`) — I6, salvo lo marcado:** `Composition.cs` (9: los
nombres de las funciones que faltan), `Controls/TutorialPicture.cs` (5),
`Views/StageWindow.cs` (2), `Views/OutputWindow.cs` (2),
`Views/MainWindow.Layout.cs` (2), `Services/NotOnMacYet.cs` (2: «Esto todavía
no está en la versión de Mac»), y uno en `WebSongSearchWindow.axaml.cs`,
`SplashWindow.axaml.cs`, `SongDesignerWindow.axaml.cs`,
`NoticeWindow.axaml.cs`, `MainWindow.axaml.cs`, `FullScreenWindow.cs`,
`AboutWindow.axaml.cs`, `Services/VideoReport.cs`,
`Platform/AvaloniaServices.cs`, `Platform/AvaloniaDisplayProvider.cs`
(«Pantalla 2 · 1920×1080»), `Controls/StageBoxView.cs` y `App.axaml.cs`.

**Presentation — I2 (ViewModels) e I3 (servicios y `Remote/`):**

| Tanda | Archivos (renglones) |
|---|---|
| I2, `MainViewModel.*` | `.Media` (73), `.Songs` (48), `.Bible` (32), `.YouTube` (29), `.Web` (26), `.Projection` (25), `.Playlist` (25), `.Audio` (24), `.YouTubeMusic` (23), `.NamePlates` (21), `.BiblePackages` (21), `.Window` (20), `.BibleDownload` (19), `.WebImages` (18), `.BibleBackground` (18), `.SongTools` (17), `.Listening` (16), `.Search` (13), `.BundledBackgrounds` (12), `.Stage` (11), `.Presentation` (10), `.SongBackground` (9), `.Pixabay` (9), `.Remote` (8), `.Timing` (6), `.BackgroundSound` (4), `.Updates` (3), `.Logos` (3), y 2 en `MainViewModel`, `.VerseSplit`, `.Themes`, `.NewVideoFit` |
| I2, otros ViewModels | `SongImportViewModel` (52), `ThemeManagerViewModel` (49), `MediaMenus` (34), `WebSongSearchViewModel` (21), `StageDesignerViewModel` (18), `LibraryMenus` (15), `FeedbackViewModel` (13), `BroadcastStyleViewModel` (13), `PixabayViewModel` (11), `RemoteControlViewModel` (9), `LogoManagerViewModel` (9), `BroadcastPagesViewModel` (8), `YouTubeDownloadViewModel` (7), `TrashViewModel` (7), `BibleFormatHelpViewModel` (7), `SongEditorViewModel` (6), `SlideMenus` (6), `TopBarMenus` (5), `SlideItemViewModel` (5), `NamePlateDesignerViewModel` (5), `MediaInspectorViewModel` (5), `LightCopyViewModel` (4), `FramingGestures` (3), y 1 o 2 en `NamePlateMenus`, `MediaTabRuleForm`, `GlobalSearchViewModel`, `CountdownViewModel`, `BiblePackageViewModel`, `BibleImportViewModel`, `SongDesignerViewModel`, `SettingsViewModel` |
| I3, servicios | `Services/BackupDialog` (25), `YtDlp` (16), `DocumentImporter` (14), `YtDlp.Music` (12), `BiblePackageDialog` (11), `ToolInstaller` (10), `MainLayout` (7), `SongSaver` (6), `LightVideoCache` (3), `VlcAudioPlayer` (2), `RangedHttpStream`, `PlayerSound`, `ICountdownDialog` (1) |
| I3, `Remote/` y `Rendering/` | `Remote/RemoteControlServer` (8), `Remote/RemotePage` (6: la página del celular, §4), `Rendering/StageBoxText` (10: lo que dicen los recuadros del escenario, «SIGUIENTE») |
| No se traducen así | `Platform/KeyNames` (13) y `Platform/SystemTexts` (12): son textos por sistema y cada idioma necesita los suyos (I7); `Rendering/RenderCase` (2) es del banco de pruebas; `Platform/PlatformServices` (1) es un error interno |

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

## Cómo quedó la parte 5 (26/12/2026, rama `claude/languages-5b-final`)

- **Fechas, horas y números** que se ven siguen el idioma elegido (`UiLanguage.Apply`, `Say.Formats`). Lo que
  se guarda, se compara o va en nombres de archivo no cambió. El reloj del escenario sigue en 24 horas.
- **Plurales:** `Strings/Plural.cs`; en los archivos se escribe `{0} {0:canto|canti}`. El español quedó como
  estaba, con «(s)».
- **Prueba de recorte** (`Desktop.Tests/ClippingTests.cs`): dibuja cada pantalla en los cuatro idiomas y falla
  si un texto queda cortado, partido a mitad de palabra, encimado o fuera de su lugar y en español no. Deja los
  dibujos en `artifacts/idiomas/<idioma>/`; en `cortados-tambien-en-espanol.txt` anota lo que ya pasa en
  español y en `iguales-<idioma>.txt` lo que se lee igual que en español. Tarda unos 3 minutos:
  `dotnet test tests/EcclesiaCast.Desktop.Tests --filter FullyQualifiedName~ClippingTests`.

### Qué falta para la puerta 6

- Una persona de cada idioma que lo use y marque lo que suena raro (§5).
- Nombres de teclas y textos por sistema (`KeyNames`, `SystemTexts`) en los otros idiomas.
- Decidir la ayuda para importar Biblias (ver abajo lo que queda en español).
- Revisar en la tabla de §4 la búsqueda de letras y «seguir la canción».
- Probar en una Mac que la primera vez tome el idioma de macOS.

## Lo que queda en `textos-sueltos.txt` de Presentation

Después de la parte 1 (26/12/2026) no queda ningún texto para traducir en `Presentation`. Lo que la prueba
todavía cuenta ahí es:

- `Platform/KeyNames` y `Platform/SystemTexts`: textos por sistema, para la I7. `KeyNames` además reemplaza
  frases en español, así que hoy no hace nada en los otros idiomas.
- Nombres de fuentes, estilos CSS de las dos páginas, respuestas HTTP y un hilo interno.
- Renglones que sólo juntan datos (título, versión, cantidad) o van al registro.
- Muestras de letra y nombres que se guardan en la biblioteca («Estilo nuevo»): no cambian con el idioma.

## Textos que quedan en Core

Desde la primera mitad de la parte 5, lo que la interfaz nueva muestra de `Core`, `Data`, `Platform.*` y `Desktop.Windows` sale traducido:

- **Mensajes**: se escriben en español con `Say.T` o `Say.F` (`Core/Localization/Say.cs`) y se traducen por ese texto (claves `Nucleo.*`, `Strings/CoreMessages.cs`). WPF no instala traductor y sigue igual. Una prueba avisa si a un mensaje le falta la traducción.
- **Nombres de fábrica** (estilos, plantillas, escenarios, pestañas): se traducen sólo al mostrarlos y sin tocar (`Strings/FactoryNames.cs`).
- **Biblia**: libros, abreviaturas, grupos, buscador y citas (`Core/Bible/BibleBookLanguages.cs`).

Queda en español:

- Lo que se **guarda** en la biblioteca: rótulos de diapositivas y secciones («Título», «Pre-coro», «Sin título»), textos de ejemplo de una diapositiva nueva, «Mi diseño», «Mi escenario», «Tu diseño», «Tema propio de «…»», «(copia)», «Página web», «Imagen de Google».
- El diagnóstico y el resumen de uso que se envían al desarrollador (`Core/Diagnostics`, `ComputerInfo`, `ErrorJournal`, `ErrorOrigin`, `UsageStats`) y el tipo de comentario que viaja en el formulario.
- La ayuda para importar Biblias (`Core/Bible/BibleImportHelp.cs`): los ejemplos de XML y JSON y el pedido para una inteligencia artificial. Es largo y falta decidirlo.
- Errores de programación que nadie debería ver (excepciones internas) y los registros.

