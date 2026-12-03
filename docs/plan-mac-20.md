# Tanda 20 (Sonnet) — Ventana principal, parte 2: canciones, playlist y grilla de diapositivas

Reglas: [plan-mac-reglas.md](plan-mac-reglas.md) (todas). Cómo se traduce
cada pantalla: [guia-wpf-a-avalonia.md](guia-wpf-a-avalonia.md) (**leela
entera antes de empezar**: se corrigió con lo que dejaron las tandas 19a y
19b). Contexto: [plan-mac-fase-3.md](plan-mac-fase-3.md) (tabla «Ventana
principal», las filas de la tanda 20).

**Rama:** la de esta sesión, cortada de `claude/tanda-20-mac-encargo-294d66`
(la 19b revisada, con este plan). **Tamaño:** grande. **Dos sesiones**, como la 19:
la **20a** (de «Antes de tocar nada» al punto 4: canciones y playlist) y la
**20b** (puntos 5 a 9: la grilla de diapositivas). La 20b sale de la rama de
la 20a ya revisada. No arranques la tanda 21.

Lo que sigue se comprobó contra el código el 3/12/2026. Si algo no coincide,
gana el código y se anota en el informe.

## Para qué

Que en la Mac la columna izquierda y el centro de la ventana del operador
sean los de verdad, con el mismo aspecto que en Windows: la pestaña
**Canciones** (buscar, lista, agregar, editar, borrar, el menú del botón
derecho), la **playlist** (elegir, crear, renombrar, duplicar, borrar,
abrir, proyectar, quitar con Supr) y la **grilla de diapositivas** con su
barra (líneas por diapositiva, tema, fondo de la canción, candado, buscar en
la letra, deshacer y rehacer, «➕ Diapositiva», el tamaño de las tarjetas).
Y **arrastrar**: canciones a la playlist, cambiar el orden de la playlist y
cambiar el orden de las diapositivas.

Todo lo que deciden estas partes ya está en `MainViewModel` (`Songs`,
`SearchText`, `Playlists`, `SelectedPlaylist`, `PlaylistItems`, `Slides`,
`MainViewModel.SongTools.cs`, `.SongBackground.cs`, `.Playlist.cs`,
`.CardZoom.cs`). Lo que todavía decide la ventana de WPF va primero a lo
común (cada punto dice qué).

Las búsquedas y la playlist **sin fijarse en tildes** ya son comunes
(`SongTitles.Normalize` en `MainViewModel.Search.cs`): en la Mac salen solas
al enlazar las listas. Sumá una prueba en la Mac que lo muestre («cuan»
encuentra «Cuán grande es Él»).

## Antes de tocar nada

- **El banco de WPF nunca corre el dispatcher** (guía, sección 5). La ventana
  de WPF lleva la grilla a la diapositiva en vivo con `Dispatcher.InvokeAsync`
  (`ScrollSlideIntoView`, `BringSlideIntoView`) y hace titilar el candado con
  una animación: en el banco no se llama nada de eso. Antes de correr el
  banco, buscá esas palabras y las de la guía en
  `tests/EcclesiaCast.ScreenBench.Wpf`.
- **La muestra (`tests/pantallas-de-muestra/MainWindowSamples.cs`)** ya tiene
  tres canciones y «Cuán grande es Él» abierta. Sumale una **playlist con un
  elemento de cada clase** que se pueda armar sin internet: una canción, un
  pasaje de la Biblia (si la muestra no tiene Biblia, una de juguete en la
  carpeta temporal, como `ViewModelWorld`) y un medio de `tests/medios/`. Si
  armar una presentación (`Presentation`) pide archivos que no hay, va sin
  ella y se dice en el informe. Nada de puertos ni de internet; al terminar,
  `StopRemote()` como hoy.
- **Sumá primero al banco de WPF «como están hoy»**, en un commit aparte y
  antes de tocar WPF, las partes nuevas (`MainWindowScreens.cs`, con
  `CaptureOf` como la 19a), con estos nombres, que van iguales en el banco de
  Avalonia:

  | Nombre | Qué |
  |---|---|
  | `principal-canciones` | El panel de la biblioteca con la pestaña Canciones, con la canción abierta elegida |
  | `principal-canciones-busqueda` | Lo mismo con «cuan» escrito en el buscador |
  | `principal-canciones-vacia` | Biblioteca sin canciones (el texto y los tres botones) |
  | `principal-playlist` | La playlist con sus cuatro clases de elementos y uno elegido |
  | `principal-playlist-vacia` | Una playlist sin nada (el texto de ayuda) |
  | `principal-diapositivas` | El panel del centro con la canción abierta, la barra y una tarjeta en vivo |
  | `principal-diapositivas-busqueda` | Lo mismo con una búsqueda en la letra que encuentra dos y el orden destrabado |
  | `principal-diapositivas-vacia` | Sin nada en la grilla (el texto de ayuda) |

  La 20a hace las cinco primeras y la 20b las tres últimas (cada una suma al
  banco de WPF, primero, las suyas). Si alguna no se puede armar sin correr el
  dispatcher, queda afuera y se dice.

## 20a — Canciones y playlist

### 1. La pestaña Canciones (`LibraryPanel`)

Hoy el panel dice «CANCIONES Y BIBLIA» y adentro tiene el control
**provisorio** (`Desktop/Controls/ProvisionalLibrary.cs`).

- **La cabecera:** las dos pestañas «Canciones» y «Biblia» (`TabButton`, con
  el punto rojo `IsSongsOnAir` / `IsBibleOnAir` y su ayuda «En vivo»), como
  `MainWindow.xaml` de WPF («Selector de pestaña»). Las opciones van sueltas
  en el mismo panel, sin `GroupName` (guía 5). Los dos botones ▾ y ⇤ ya
  están.
- **La pestaña Canciones**, igual a la de WPF («Pestaña Canciones»): «➕
  Agregar» (que pasa a «➕» con el panel angosto: hoy es
  `SongsHeaderRow_SizeChanged` con 260 escrito en la ventana; el número va a
  lo común como constante y las dos ventanas la usan), ✏ y 🗑 (con los
  dibujos del tema, como en la 18), el título «CANCIONES» que achica el panel,
  la caja de búsqueda, la lista con título y artista (el renglón del artista
  no ocupa lugar si no hay), los dos textos de lista vacía y de «Ninguna
  canción con eso.», y los botones de la lista vacía.
- **Lo que hace el mouse y el teclado en la lista:** clic elige; doble clic
  proyecta la primera (`ProjectFirstSlideCommand`); Enter lo mismo. En
  Avalonia el doble clic se lee con `ClickCount` o `DoubleTapped`; comprobá
  con una prueba que el doble clic llega aunque la fila se quede con el
  clic (en WPF por eso se lee en `Preview…`).
- **El menú del botón derecho de cada canción** (seis filas, con sus
  separadores). Es la primera vez que se usa la forma de la guía 3.5
  (`$parent[ListBox]…`): confirmala con una prueba que abra el menú sobre una
  fila y apriete cada comando, y corregí el ejemplo de la guía si hace falta.
- **El menú de «➕ Agregar»** lo arma hoy el código de WPF
  (`BuildAddSongMenu`, con ayudas en cada fila). Va a lo común como filas
  (`MenuRow`, como `TopBarMenus`), con prueba, y las dos ventanas lo arman
  con esas filas. `MenuRow` no tiene ayuda: sumale `ToolTip` (WPF la sigue
  mostrando igual). El tutorial «Nueva canción» abre ese mismo menú en WPF
  (`BuildAddSongMenu` lo usa `MainWindow.Tour.cs`): que siga andando.
- **Las filas salen más altas en Avalonia** (guía 2.1): ajustalas en la
  ventana y compará la altura en la imagen, no sólo los textos.
- **La pestaña Biblia** todavía es de la tanda 21: mientras tanto va ahí la
  parte de la Biblia del control provisorio (ver punto 4).

### 2. La playlist (`PlaylistPanel`)

Igual a la de WPF (`MainWindow.xaml`, desde el título «PLAYLIST» hasta
`PlaylistDropLine`): los cuatro botones ➕ ✏ ⧉ 🗑 con sus ayudas, el título
que la achica (ya está), el desplegable de playlists (**con `ItemTemplate`**,
guía 2.1, no `DisplayMemberPath`), el texto de ayuda de la lista vacía y la
lista.

- **Cada fila:** el signo según la clase (`Type`: 🎵 canción, 📖 pasaje,
  🎞 medio, 📑 presentación; en WPF es un `DataTrigger`, acá una clase por
  tipo o un convertidor) y el texto (`Caption`) cortado con «…». El 📑 ya es
  dibujo (`PresentationSign`); mirá en la imagen si los otros tres salen de
  colores y, si salen, dibujalos como dice la guía.
- **Clic abre sin proyectar** (`OpenPlaylistItemCommand`) y **doble clic
  proyecta** (`ProjectPlaylistItemCommand`); Enter proyecta. El menú del
  botón derecho: Subir, Bajar, Quitar de la playlist.
- **Supr quita el elegido y elige el que quedó en su lugar**, así varias
  pulsaciones seguidas borran varios (`PlaylistList_PreviewKeyDown`). Cuál
  queda elegido después de quitar va a lo común, con prueba; la ventana pone
  el foco en esa fila.
- **En la Mac no hay tecla Supr** (es fn + borrar). No se cambia ahora:
  anotalo en el informe para la tanda 22, junto con F3 (ver punto 7).

### 3. Arrastrar a la playlist y dentro de ella

En WPF, una canción arrastrada desde la lista se suelta en la playlist (en el
lugar que marca la línea de acento) y una fila de la playlist arrastrada
cambia de lugar. También se sueltan medios de la barra de medios
(`InsertMediaInPlaylist`): la barra de medios es de la 21, pero la playlist ya
tiene que aceptarlos (prueba con el dato, sin la barra).

- **Lo que decide la ventana de WPF va a lo común**, con pruebas:
  - **Dónde cae** (`PlaylistDropPoint`): dadas las filas (arriba y alto de
    cada una, las escondidas no cuentan) y la altura del puntero, el lugar en
    la lista y la altura de la línea. Antes de la fila cuya mitad de arriba
    está bajo el puntero; si no, después de la última.
  - **Qué se hace con lo que se suelta** (fila de la playlist → mover;
    canción → insertar; medios → insertar): ya son métodos de `MainViewModel`
    (`MovePlaylistItemBefore`, `InsertSongInPlaylist`,
    `InsertMediaInPlaylist`). La ventana sólo los llama.
  - **Cuándo un apretar se vuelve arrastre**: en WPF, el doble de
    `SystemParameters.MinimumHorizontalDragDistance` (en Windows, 8 px). En la
    Mac va el mismo número, como constante común. WPF sigue con lo suyo.
- **En Avalonia:** mirá la forma de arrastrar de Avalonia 12.1.6
  (`DragDrop.DoDragDropAsync` y el dato que lleva) y llevá el objeto adentro
  del mismo programa, como WPF. La línea que marca el lugar va igual
  (`PlaylistDropLine`, 3 px, del color de acento). Salir del panel la
  esconde; pasar sobre una fila hija, no.
- **Prueba:** si `Avalonia.Headless` deja simular el arrastre en la ventana
  en memoria, probá los tres casos así (canción al medio de la playlist, fila
  de arriba abajo, soltar fuera no cambia nada). Si no deja, se prueba la
  parte común y que la ventana llame bien a cada método, y se dice en el
  informe que el arrastre de verdad queda para la visita a la Mac.
- **No entra:** soltar archivos desde el Finder (tanda 22) ni arrastrar
  medios entre pestañas de la barra (tanda 21).

### 4. El control provisorio, más chico

Las canciones y la grilla dejan de ser provisorias (la grilla llega en la
20b). En la 20a:

- Sacá de `ProvisionalLibrary` la lista de canciones y su búsqueda. Lo que
  queda (Biblia, diapositivas, videos de fondo) va **adentro de la pestaña
  Biblia**, para que la Mac se siga pudiendo probar. Sin agregarle nada.
- En la 20b, al poner la grilla de verdad, se sacan también las diapositivas
  y sus botones. Lo de los videos pasa al lugar de la barra de medios
  (`MediaPanel`, hoy vacío) en un control provisorio aparte
  (`ProvisionalMedia`, con la palabra «PROVISORIO» en su comentario); la
  Biblia queda sola en su pestaña. Los dos los borra la tanda 21.

### Imágenes y pruebas de la 20a

- Las cinco imágenes de la 20a en los dos bancos, con los mismos nombres.
- Una prueba de contenido como `The_menu_has_every_row_of_the_WPF_one`: cada
  botón, texto y ayuda de la pestaña Canciones y de la playlist de WPF está en
  la de Avalonia.
- Pruebas con teclas de verdad (`KeyPressQwerty`): Enter en la lista de
  canciones proyecta; Enter y Supr en la playlist; las flechas ← y → con el
  foco en la caja de búsqueda no pasan de diapositiva y con el foco en la
  lista sí (lo decide `SlideArrows`, de la 19a: comprobá que la lista no se
  queda con las flechas).

## 20b — La grilla de diapositivas

### 5. El panel del centro (`SlidesPanel`)

Igual al de WPF («Panel central: la grilla de diapositivas»), salvo lo de la
Biblia y la página web (ver «No entra»).

- **El borde rojo** mientras lo de la grilla está en pantalla (`IsGridOnAir`):
  una clase, como el LIVE de la 19a.
- **La cabecera** (`GridHeader`): el título (`GridTitle`), la etiqueta «EN
  VIVO» (`ShowGridLiveBadge`), «En vivo: …» cuando en pantalla hay otra cosa
  (`ShowOtherLive`, `LiveTitle`), y con una canción: «Líneas por
  diapositiva», el botón del tema (`SongThemeLabel`, `EditSongThemeCommand`)
  y el botón del fondo (`SongBackgroundLabel`); con una presentación, «➕
  Playlist».
- **Las tarjetas:** `ItemsControl` con `WrapPanel`, del tamaño que da
  `SlideCardWidth` y `SlideCardHeight`. El texto (`PreviewText`), el rótulo
  en la esquina (`Label`) y, en una página de presentación, la miniatura
  (`PageImage`, que ya viene leída con `IImageFactory`) o 🎞 si no hay. Los
  bordes según el estado, **en el mismo orden de prioridad que los
  `DataTrigger` de WPF** (el último que se cumple gana): encontrada en la
  búsqueda, la encontrada actual, la del PREVIEW, la última proyectada de esta
  grilla, la que está en el aire. Copiá los colores sueltos tal cual
  (`#B8932A`, `#E8B931`, `#2A2818`, `#7A4048`, `#1A2030`). Clic proyecta
  (`ProjectSlideCommand`). La ayuda de cada tarjeta es `CardToolTip`.
- **Un medio de la playlist abierto con un clic** (`HasPreviewMedia`): se ve
  en el centro con su botón para ponerlo en pantalla
  (`ProjectPreviewMediaCommand`).
- **El texto de ayuda** con la grilla vacía.
- **El tamaño de las tarjetas** al pie: 🔍 y el `Slider` (`SlideCardScale`,
  0,6 a 1,8, de a 0,1). **Ctrl + rueda** sobre la grilla cambia el tamaño
  (`CardZoom.Nudge`, que ya es común); en la Mac, ⌘ + rueda, con
  `PlatformSettings.HotkeyConfiguration.CommandModifiers` como las teclas de
  la 19a. Sin la tecla, la rueda desplaza.
- **Llevar a la vista** la tarjeta en vivo al moverse con las flechas
  (`LiveSlideIndex`), la del PREVIEW después de una búsqueda
  (`PreviewSlideIndex`) y la encontrada en la letra (`LyricsMatchFocused`); y
  volver arriba cuando la grilla se llena de nuevo (`Slides` con `Reset`).
  Con `Dispatcher.UIThread.Post` después de que se dibujen las tarjetas.

### 6. El menú del botón derecho de cada tarjeta

Hoy WPF decide en el código qué menú sale (`SlideCard_ContextMenuOpening` y
`ShowVerseMenu`): una página de presentación sólo tiene «Propiedades…»; un
versículo, «Agregar 3:16 a la playlist» y, si corresponde
(`RangeFromLive`), «Agregar 3:16-18 a la playlist»; una tarjeta para saltar
de capítulo, ninguno; una de canción, las nueve filas con sus separadores.
**Eso va a lo común** como filas (`MenuRow`), con prueba de cada caso, y las
dos ventanas arman el menú con esas filas. Lo que se ve en Windows no cambia.

### 7. La barra de herramientas de la canción (`SongToolsBar`)

Sólo con una canción abierta (`IsSongOpen`), igual a la de WPF:

- **El candado** (`ToggleSlidesOrderLockCommand`): «🔒 Orden trabado» o, con
  `SlidesOrderLocked` en falso, «🔓 Orden destrabado» en amarillo (`#E8B931`
  con letra `#1A1A1A`), cada uno con su ayuda: dos clases. Los dos candados
  casi seguro salen de colores: dibujalos en el tema (`LockSign` y
  `UnlockSign`, 16 × 16) como dice la guía.
- **Deshacer y rehacer** (↶ ↷, `UndoSongChangeCommand` y
  `RedoSongChangeCommand`) con sus ayudas, **también con el botón apagado**
  (`ToolTipService.ShowOnDisabled`: en Avalonia es
  `ToolTip.ShowOnDisabled`; comprobá que exista en la 12.1.6). Las teclas
  Ctrl+Z y Ctrl+Y ya son de la 19a.
- **«➕ Diapositiva»** (`NewSlideCommand`).
- **Buscar en la letra:** la caja con su texto de fondo «🔍 Buscar en la
  letra…» y el estado (`LyricsSearchStatus`). Las teclas de la caja
  (`LyricsSearchBox_PreviewKeyDown`): Enter proyecta la encontrada, ↓ y F3 la
  siguiente, ↑ y Mayús+F3 la anterior, Esc borra (con la caja vacía, Esc
  sigue de largo y hace lo de siempre). **Qué hace cada tecla va a lo común**
  (como `SlideArrows`), con prueba; la ventana sólo lee la tecla, en el túnel
  para que F3 (Logo) y las flechas no lleguen a la ventana. En la Mac F3 es
  de Mission Control salvo con fn: anotalo para la tanda 22.
- **El titileo del candado** cuando se intenta arrastrar con el orden trabado
  (`BlinkSlidesLock`: dos veces, 180 ms, de 1 a 0,25 de opacidad) con una
  animación de Avalonia. El aviso de la barra de estado ya lo da
  `TellSlidesOrderIsLocked()`.

### 8. El fondo de la canción y arrastrar diapositivas

- **El menú del botón del fondo** (`SongBackgroundButton_Click` y
  `AddBackgroundChoices`): «Usar el fondo que está en pantalla», «Quitar el
  fondo propio» (apagado sin fondo propio) y «Elegir un fondo de la
  biblioteca» con **un submenú por pestaña** (hasta 60 fondos cada una) y el
  ícono de «va encima de todo» (`OnTopMark`, que la Mac ya tiene) en las
  pestañas o fondos que lo llevan; sin fondos, la fila apagada que lo dice.
  Va a lo común como filas: a `MenuRow` le faltan **las filas de adentro** de
  un submenú y la marca de «va encima»: sumáselas, y que WPF arme su menú con
  las mismas filas sin cambiar lo que se ve (ojo con el `_` de los nombres,
  que WPF duplica para que no sea atajo; en Avalonia también se usa `_` como
  atajo: comprobalo). La tanda 21 usa lo mismo para el fondo de la Biblia.
- **Reordenar diapositivas arrastrando**, como WPF: sólo las de la canción
  (`IsSongSlide`); con el orden trabado (`CanMoveSlide` en falso) no se mueve,
  se avisa y titila el candado, y **soltar no proyecta**. Mientras dura, la
  tarjeta queda a 0,35 de opacidad y una copia sigue al mouse
  (`SlideDragAdorner` de WPF: en Avalonia, la capa de adornos o un `Canvas`
  encima de la grilla). La barra que marca el hueco, cerca del borde de
  arriba o de abajo la grilla se desplaza sola (36 px, de a 12), y al soltar
  `MoveSlideTo`.
- **Dónde cae** (`SlideDropGap`: antes o después de la tarjeta según la mitad
  izquierda o derecha; en espacio vacío, después de la última; la barra en el
  medio del hueco) va a lo común con prueba, como el de la playlist.
- Prueba del arrastre como en el punto 3.

### 9. Imágenes, pruebas y cierre de la tanda

- Las tres imágenes de la 20b en los dos bancos, y otra vez `principal` (la
  ventana entera) en los dos, ahora con todo adentro.
- La prueba de contenido de la grilla y su barra (cada texto y ayuda de WPF
  está en Avalonia).
- Pruebas con teclas de verdad de la caja de buscar en la letra (Enter, ↓,
  ↑, F3, Mayús+F3, Esc con texto y vacía).
- `plan-mac-fase-3.md`: marcar como hechas «Barra de las diapositivas…» y
  «Playlist y buscadores sin fijarse en tildes».
- La guía: lo aprendido (sección 7, «Ya está (tanda 20)»), y corregir la 3.5
  si la forma del menú del botón derecho no era así.
- `CHANGELOG.md`, «Sin publicar»: una línea por lo que se nota en la Mac.

## No entra

- La pestaña Biblia de verdad, «Dividir versículos largos» y «🖼 Fondo de la
  Biblia» de la cabecera de la grilla (`BibleGridTools`), la barra de medios,
  el audio, las herramientas debajo del LIVE y los tutoriales: tanda 21.
- El panel web en lugar de la grilla (`WebPanelView`): no hay en la Mac (fase
  5 y 6).
- Soltar archivos desde el Finder, el menú global, ⌘ en todo el programa, Supr
  y F3 en el teclado de la Mac: tanda 22.
- «Seguir la canción»: sólo Windows.

## Terminado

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
- La compilación y el arrastre en una Mac quedan sin comprobar hasta que se
  suba: decilo.

**Informe final**, como piden las reglas, más: qué de la guía no sirvió o
faltaba (para corregirla antes de la tanda 21).

## Instrucción para pegar en la sesión nueva

Para la 20a:

```text
Hacé la tanda 20a de la versión de Mac. Hablame siempre en español, simple.
Tu rama sale de claude/tanda-20-mac-encargo-294d66. Si tu rama salió de main y no tiene commits propios, adelantala hasta claude/tanda-20-mac-encargo-294d66.
Leé enteros antes de empezar: docs/plan-mac-reglas.md (cumplí todas las reglas), docs/plan-mac-20.md, docs/guia-wpf-a-avalonia.md y docs/plan-mac-fase-3.md.
Empezá por «Antes de tocar nada» y hacé hasta el punto 4, con sus imágenes y pruebas. No hagas la 20b.
No abras el programa ni ninguna ventana. Antes de correr el banco de WPF, revisá que no corra el dispatcher. Nada de internet ni de puertos abiertos en las pruebas. No toques mi biblioteca.
No hagas push ni fusiones: lo reviso yo.
Al final, el informe que pide el encargo y un resumen corto.
```

Para la 20b (después de revisar la 20a):

```text
Hacé la tanda 20b de la versión de Mac. Hablame siempre en español, simple.
Tu rama sale de la rama de la 20a revisada (te la digo yo).
Leé enteros antes de empezar: docs/plan-mac-reglas.md (cumplí todas las reglas), docs/plan-mac-20.md, docs/guia-wpf-a-avalonia.md y docs/plan-mac-fase-3.md.
Hacé los puntos 5 a 9 de la 20b (y lo que le toca a la 20b del punto 4). No arranques la tanda 21.
No abras el programa ni ninguna ventana. Antes de correr el banco de WPF, revisá que no corra el dispatcher. Nada de internet ni de puertos abiertos en las pruebas. No toques mi biblioteca.
No hagas push ni fusiones: lo reviso yo.
Al final, el informe que pide el encargo y un resumen corto.
```
