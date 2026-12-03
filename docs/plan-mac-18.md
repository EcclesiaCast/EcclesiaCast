# Tanda 18 (Sonnet) — Remoto y transmisión

Reglas: [plan-mac-reglas.md](plan-mac-reglas.md) (todas). Cómo se traduce
cada pantalla: [guia-wpf-a-avalonia.md](guia-wpf-a-avalonia.md) (**leela
entera antes de empezar**: se corrigió con lo que dejaron las tandas 17a y
17b). Contexto: [plan-mac-fase-3.md](plan-mac-fase-3.md).

**Rama:** la de esta sesión, cortada de `mac` (con la tanda 17 revisada).
**Tamaño:** mediano. **Una sola sesión.** No arranques la tanda 19.

Lo que sigue se comprobó contra el código el 2/12/2026. Si algo no coincide,
gana el código y se anota en el informe.

## Para qué

Que en la Mac funcionen las cuatro ventanas del celular y de la transmisión,
con el mismo aspecto que en Windows: el control desde el celular (hoy una
ventana provisoria hecha a mano), la salida para OBS o vMix y los estilos de
la transmisión (hoy responden «Esto todavía no está en la versión de Mac»,
`NotOnMacYet` en `Desktop/Composition.cs`), y buscar fondos en Pixabay (que en
Mac no existe).

## Antes de tocar nada

- **Primero, lo que dejó la revisión de la 17** (un commit cada uno):
  1. `CHANGELOG.md` dice «En la versión de Mac la diapositiva ya muestra las
     placas de nombre». No es así todavía: sólo las dibuja la vista previa del
     diseñador; la salida de la Mac no usa `NamePlate`
     ([plan-mac-fase-3.md](plan-mac-fase-3.md), primera tabla). Cambiá esa
     línea por lo que de verdad se nota: el diseñador de placas muestra la
     placa con su entrada y su salida.
  2. **Íconos de colores.** En `MediaTabRuleWindow.axaml` el 🔇 del texto y el
     📑 de «Usar como presentación» salen como emoji de colores (no tienen la
     letra de los signos). Y el 🗑 (U+1F5D1) no está en «Segoe UI Symbol» ni en
     «Apple Symbols»: aunque lleve la clase `sign`, cae en la letra de emoji y
     sale de color o como una mancha gris (temas, logos, los tres
     diseñadores). En el diseñador del escenario el ✏ sale como una rayita.
     En la Mac va a ser peor: «Apple Symbols» no tiene esos signos y sale el
     emoji de Apple. Hacé esos signos (🗑, ✏, 🔇, 📑) como dibujo (`PathIcon`
     o `Path` con su `Geometry`, del color del texto), en un solo lugar
     (recursos en `Styles/`), y usalos en todas las ventanas de Avalonia que
     los tienen. Windows no se toca. Anotalo en la guía (sección «Íconos sin
     color»).
- **El banco de WPF nunca corre el dispatcher** (guía, sección 5). La ventana
  de Pixabay busca y baja con `await`, y los estilos de la transmisión arman un
  `WebView2` en `Loaded`: en el banco no se llama nada de eso. Antes de correr
  el banco, buscá esas palabras en `tests/EcclesiaCast.ScreenBench.Wpf`.
- **Nada sale a internet en los bancos ni en las pruebas.** Las miniaturas de
  Pixabay se bajan de una dirección (`ThumbnailUrlConverter` en WPF): en los
  datos de muestra van con una imagen del disco (`tests/medios/`), nunca con
  una dirección de internet. Las búsquedas van con un trabajo falso.
- **Sumá primero las pantallas al banco de WPF «como están hoy»**, en un commit
  aparte y antes de tocar WPF (como las tandas 15 a 17). Los datos de muestra
  van en `tests/pantallas-de-muestra/`. El servidor del celular
  (`RemoteControlServer`) **no se prende** en el banco ni en las pruebas de
  pantallas: si la ventana lo necesita para leer la dirección y el PIN, pasale
  lo que lee (dirección, PIN, nombre de la PC) en vez del servidor, o usá un
  servidor armado sin arrancar. Fijate qué hace `ProgramTests` con
  `StopRemote()`.
- **Copiar** es `IClipboardText` (ya está en los dos programas). **Abrir una
  página** es `IShell.OpenUrl`. **Pedir archivos** es `IDialogs`. **Las letras
  instaladas** son `IFontCatalog`. Nada de `Clipboard`, `Process.Start`,
  `Microsoft.Win32` ni `Fonts.SystemFontFamilies` en lo común ni en Avalonia.

## Las pantallas

| Pantalla de WPF | Interfaz | Qué decide hoy el `.xaml.cs` de WPF (mudarlo primero) |
|---|---|---|
| `RemoteControlWindow` | `IRemoteControlDialog` | El código QR (con `QRCoder`, igual en los dos: va a lo común como los bytes del PNG), los textos que arma con la dirección y el nombre de la PC (`NameNote`), y **cambiar el PIN**: pregunta, pide uno nuevo (`server.ChangePin()`), avisa con `pinChanged` y lo muestra. La ventana de Mac de hoy (`Desktop/Views/RemoteControlWindow.cs`, hecha con código) **se reemplaza** por una `.axaml` igual a la de WPF, con «Cambiar el PIN». El aviso del cortafuegos (`FirewallNote`) es de Windows: en la Mac va el texto de la ventana provisoria («la Mac puede preguntar si permitís que EcclesiaCast reciba conexiones: tocá «Permitir»»), elegido en lo común según `IPlatformInfo` |
| `BroadcastWindow` | `IBroadcastDialog.ShowPages` | La dirección de OBS y el aviso de que no cambia (`StableNote`, con `NetworkBroadcastAddress`), copiar la dirección general y la de cada canal (Biblia, canciones, anuncios) con su mensaje «✓ Copiada…» o «No se pudo copiar…», y **cambiar el PIN de OBS** (pregunta, `ChangeObsPin()`, avisa con `obsPinChanged`, vuelve a mostrar las direcciones). Va a un ViewModel común con `IClipboardText`. «Estilos de la transmisión…» abre la ventana de estilos encima de esta (`Modal.Owner`) |
| `BroadcastStyleWindow` | `IBroadcastDialog.ShowStyles` | Ya tiene `BroadcastStyleViewModel`. El `.xaml.cs` tiene 461 renglones y 17 `if`: llenar los controles desde un estilo y leerlos (`Fill`, `Chosen`), qué paneles se ven (`Refresh`), pedir el fondo con `Microsoft.Win32.OpenFileDialog` y sus filtros (pasa a `IDialogs`), la lista de letras (`IFontCatalog`), el texto de muestra de cada capa (`Sample()`) y lo que se le manda a la página (`PushPreview`: el JSON). Todo eso va a lo común; la ventana sólo lee y escribe controles. **La vista previa es un `WebView2`**: en la Mac no hay (lo decidió [plan-mac.md](plan-mac.md): «sin vista previa dentro del programa»). En su lugar va un texto y un botón «Ver en el navegador» que abre con `IShell.OpenUrl` la página de esa capa (`BroadcastAddressFor(canal)`) si la transmisión está prendida; si no, el texto dice cómo prenderla. Windows queda igual |
| `PixabayWindow` | **Nueva:** `IPixabayWindow` | Hoy la abre `MainWindow.xaml.cs` (`Pixabay_Click`): una sola ventana, **no modal**, al lado del programa, que se trae al frente si ya está abierta. Hacé la interfaz en `Presentation/Services` con `Show()`, su servicio en los dos programas (WPF: lo que hace hoy `MainWindow`, que pasa a llamar al servicio) y su línea en `Composition.cs`. El ViewModel (`PixabayViewModel`) ya decide casi todo; la ventana abre el crédito con `Process.Start`: pasa a `IShell.OpenUrl`. **Las miniaturas:** en Avalonia una imagen no se baja sola de una dirección. Hacé en lo común quien las baje (con `HttpClient`, de a varias, achicadas a 320 de ancho como WPF, y que se cancelen al cerrar) y que la tarjeta tenga la imagen ya bajada; la pantalla sólo la muestra |

- **El orden:** primero el control desde el celular (es el que ya existe a
  medias y el que más se usa), después la salida para OBS, después los estilos
  (los abre la de OBS) y Pixabay al final.
- **Cambiar los PIN** se prueba con el servidor armado sin arrancar, o con lo
  que haga falta para no abrir un puerto: la prueba comprueba que `pinChanged`
  recibe el PIN nuevo y que la ventana lo muestra. Si preguntar (`Notice.Confirm`)
  se contesta «no», no cambia nada.
- Con esto quedan hechos en la tabla de [plan-mac-fase-3.md](plan-mac-fase-3.md)
  «Cambiar el PIN del celular y el PIN de OBS» y «Aviso de la dirección fija
  de OBS y vMix (`StableNote`)»: anotalo ahí.

## Para todas

Cada ventana con su servicio en `Desktop/Services`, su línea en
`Composition.cs` en vez de `NotOnMacYet` (y la de Pixabay, nueva), su imagen en
los dos bancos y su prueba del teclado. Un commit por ventana, y uno por cada
lógica que se muda.

**El teclado:** Enter y Esc en cada diálogo, con teclas de verdad
(`DialogKeyTests`), con el foco en cada clase de control (caja de texto, lista,
casilla, opción, botón que queda apretado, desplegable): la guía (2.1 y 5)
dice por qué y cómo, con `WpfEnter`. En Pixabay, además, Enter en la caja de
búsqueda busca (lo que haga WPF) y Esc cierra la ventana aunque no sea modal,
si WPF lo hace.

## No entra

- Conectar el menú (Transmisión, Celular, «Buscar fondos en Pixabay»): tanda
  19. Las ventanas quedan listas para que la 19 sólo llame a su servicio.
- La vista previa de los estilos dentro del programa en la Mac (con
  `Avalonia.Controls.WebView`): más adelante, con el panel web.
- Las placas de nombre en la salida de la Mac, «sólo proyector» o «sólo
  transmisión», y su video ([plan-mac-fase-3.md](plan-mac-fase-3.md)).
- Elegir una ventana para capturar (`IWindowPickerDialog`): fase 6.
- Los tutoriales con el celular y OBS (`RemoteForTutorial`, `KeepRemotePin`,
  `KeepObsPin`): tanda 21.
- La falla de Windows de «Importar canciones» que se cierra mientras importa:
  ya se arregló en la tanda 16 (`24f1510`). No la toques.

## Terminado

- Compila sin advertencias. Pasan todas las pruebas: núcleo, parte común y Mac,
  más las nuevas. (Al empezar la 18: 1.762, 456 y 399.)
- El banco de render de WPF da idéntico a la referencia y el de Avalonia sigue
  en 195 de 195.
- Cada pantalla tiene su imagen de WPF y de Avalonia lado a lado, y la miraste
  entera (bordes incluidos), y de cerca los íconos. Lo que queda distinto va en
  el informe, con el porqué. En los estilos, la vista previa de WPF se ve negra
  en el banco (el `WebView2` no arranca): se compara el resto.
- Windows funciona igual: las pruebas muestran que lo mudado no cambió, y las
  imágenes de WPF del banco de pantallas son iguales antes y después (byte a
  byte: armá el banco en el commit «como están hoy» y en el último, y
  comparalas).
- Ninguna pantalla nueva decide nada que no esté en su ViewModel o servicio.
- Ni las pruebas ni los bancos salen a internet ni abren un puerto.
- La compilación en una Mac queda sin comprobar hasta que se suba: decilo.
- `CHANGELOG.md`, «Sin publicar»: una línea por lo que se nota.

**Informe final**, como piden las reglas, más: qué de la guía no sirvió o
faltaba (para corregirla antes de la tanda 19).

## Instrucción para pegar en la sesión nueva

```text
Hacé la tanda 18 de la versión de Mac. Hablame siempre en español, simple.
Tu rama sale de mac. Si tu rama salió de main y no tiene commits propios, adelantala hasta mac.
Leé enteros antes de empezar: docs/plan-mac-reglas.md (cumplí todas las reglas), docs/plan-mac-18.md, docs/guia-wpf-a-avalonia.md y docs/plan-mac-fase-3.md.
Empezá por lo que dejó la revisión de la 17 («Antes de tocar nada»). No arranques la tanda 19.
No abras el programa ni ninguna ventana. Antes de correr el banco de WPF, revisá que no corra el dispatcher. Nada de internet ni de puertos abiertos en las pruebas. No toques mi biblioteca.
No hagas push ni fusiones: lo reviso yo.
Al final, el informe que pide el encargo y un resumen corto.
```
