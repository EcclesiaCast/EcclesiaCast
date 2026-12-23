# Guía: traducir una pantalla de WPF a Avalonia

Para las tandas 15 a 21 de la versión de Mac. Se escribió en la tanda 14
(26/11/2026), con Avalonia 12.1.6, y se corrigió con lo que dejaron las tandas
15, 16, 17a y 17b.
Antes de leerla hay que leer las reglas
([plan-mac-reglas.md](plan-mac-reglas.md)), que siguen valiendo todas.

**La idea en una línea:** la pantalla de Avalonia es una copia de la de WPF,
con los mismos textos, tamaños y colores. La lógica no se copia: ya está en
su ViewModel o en un servicio de `EcclesiaCast.Presentation`. Si algo de la
ventana de WPF decide algo y no está en la parte común, primero se muda ahí
(con su prueba) y después se traduce la pantalla.

## 1. Dónde va cada cosa

| Qué | Dónde |
|---|---|
| La pantalla | `src/EcclesiaCast.Desktop/Views/<Nombre>Window.axaml` y su `.axaml.cs` (mismo nombre que en WPF) |
| Un control propio | `src/EcclesiaCast.Desktop/Controls/` |
| Lo que abre la pantalla (la interfaz que pide el ViewModel, por ejemplo `ITextPrompt`) | Una clase en `src/EcclesiaCast.Desktop/Services/` y su línea en `Composition.cs`, donde hoy dice `NotOnMacYet.For<ITextPrompt>()` |
| Los estilos de todo el programa | `src/EcclesiaCast.Desktop/Styles/EcclesiaCastTheme.axaml` (es el `App.xaml` de WPF) |
| Los convertidores | `src/EcclesiaCast.Desktop/Converters/Converters.cs` |
| La prueba que dibuja la pantalla | `tests/EcclesiaCast.Desktop.Tests/ScreenBenchTests.cs` (y su gemela en `tests/EcclesiaCast.ScreenBench.Wpf/Program.cs`) |

`Desktop` no puede usar nada de WPF ni de Windows. Si hace falta algo del
sistema, va detrás de una interfaz de `Presentation/Platform` (sección 5.2 del
plan).

## 2. Tabla de traducción

| WPF | Avalonia |
|---|---|
| `xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"` | `xmlns="https://github.com/avaloniaui"` |
| `xmlns:local="clr-namespace:EcclesiaCast.App.X"` | `xmlns:local="using:EcclesiaCast.Desktop.X"` |
| Archivo `.xaml` | Archivo `.axaml`. En el `.axaml.cs`, el constructor llama a `InitializeComponent()` (no a `AvaloniaXamlLoader.Load`, que deja en `null` los controles con nombre) |
| `x:Name="ValueBox"` | `Name="ValueBox"` (o `x:Name`; las dos andan) |
| `Style="{StaticResource DarkButton}"` | `Theme="{StaticResource DarkButton}"`. En este programa, todos los estilos con nombre de `App.xaml` son `ControlTheme` y se piden con `Theme` |
| Estilo sin nombre en `App.xaml` (menús, listas, ayudas, barras) | Ya está: se aplica solo a todas las ventanas |
| `Visibility="Collapsed"` / `Visible` | `IsVisible="False"` / `True` |
| `Visibility="{Binding X, Converter={StaticResource BoolToVis}}"` | `IsVisible="{Binding X}"` |
| `InverseBoolToVis`, `InverseBool` | `IsVisible="{Binding !X}"`, `IsEnabled="{Binding !X}"` |
| «no es nulo» | `{Binding X, Converter={x:Static ObjectConverters.IsNotNull}}` |
| «texto no vacío» | `{Binding X, Converter={x:Static StringConverters.IsNotNullOrEmpty}}` |
| `HexToBrush`, `IndexIs`, `NonZeroToBool`, `FirstNonNull`, `TabMutedToVis` | `{x:Static conv:Converters.HexToBrush}`, `.IndexIs`, `.NonZero`, `.FirstNonNull`, `.InSet` (este último da un `bool` para `IsVisible`), con `xmlns:conv="using:EcclesiaCast.Desktop.Converters"` |
| `DataTrigger` | Una clase que sigue al dato y un estilo para esa clase (ver 3.2) |
| `Trigger Property="IsMouseOver"` | `Style Selector="^:pointerover"` dentro de un `ControlTheme`, o `Selector="Button:pointerover"` |
| `IsPressed`, `IsChecked`, `IsEnabled=False`, `IsSelected`, `IsKeyboardFocusWithin` | `:pressed`, `:checked`, `:disabled`, `:selected`, `:focus-within` |
| `TargetName="bd"` en un disparador | `Selector="^:pointerover /template/ Border#bd"` |
| `ToolTip="…"` | `ToolTip.Tip="…"` |
| `InputGestureText="Ctrl+K"` (en un menú) | `InputGesture="{OnPlatform Ctrl+K, macOS=Meta+K}"`: en la Mac sale ⌘K. La tecla de verdad se ata aparte (`KeyBindings` de la ventana; tanda 19 y 22) |
| `IsCheckable="True"` | `ToggleType="CheckBox"` |
| `SubmenuOpened` | `SubmenuOpened` también existe, pero salta también por los submenús: mirar que `e.Source` sea el propio menú |
| `MenuItem.Click` | `Click` existe. Si el ViewModel tiene el comando, mejor `Command="{Binding …}"` |
| `Window.ShowDialog()` y leer `DialogResult` | `Modal.Run(ventana)` (espera como WPF) y una propiedad propia con la respuesta (ver 3.3) |
| `IsCancel="True"` cierra la ventana | En Avalonia **no la cierra**: `IsCancel` sólo hace que Esc apriete el botón. El botón necesita su `Click` que llame a `Close()` |
| `WindowStartupLocation="CenterOwner"` | Lo pone `Modal.Run` |
| `Background="{StaticResource BgBrush}" FontFamily="Segoe UI"` en la ventana | No hace falta: el tema ya le da a toda ventana el fondo oscuro, letra blanca, la fuente del programa y tamaño 12 |
| `TextElement.Foreground` | `TextElement.Foreground` existe; para un `TextBlock` suelto, `Foreground` |
| `RelativeSource={RelativeSource AncestorType=X}` | `{Binding $parent[X].Propiedad}` |
| `ElementName=Root` | `{Binding #Root.Propiedad}` |
| `ActualWidth` | `Bounds.Width` |
| `DockPanel`, `Grid`, `StackPanel`, `WrapPanel`, `Border`, `ScrollViewer`, `UniformGrid` | Iguales. `Grid` acepta la forma corta `ColumnDefinitions="*,16,*"` |
| `StackPanel` con márgenes entre hijos | Igual, o `Spacing="8"` |
| `CaretBrush`, `SelectionBrush` | Iguales |
| `Run`, `Hyperlink` dentro de un `TextBlock` | `Run` existe. `Hyperlink` no: `<HyperlinkButton Classes="inline" …>`, al lado del texto en un `WrapPanel` (ver `FeedbackWindow.axaml` y `AboutWindow.axaml`) |
| `ProgressBar` finita de una ventana que hace esperar | `<ProgressBar Classes="work" Height="6" …>`, sin repetir sus colores |
| `RadioButton` con una caja de texto adentro | `controls:HolderRadioButton`. El `RadioButton` de Avalonia se queda con **Enter** y con la barra espaciadora aunque vengan de adentro, y Enter no llega al botón principal (ver 2.1: les pasa también a listas, casillas y desplegables) |
| `ComboBox` con `DisplayMemberPath="Label"` | `ItemTemplate` con un `DataTemplate` (y su `x:DataType`) que muestra `Label`: es lo que dibuja también la opción elegida, con el desplegable cerrado (ver 2.1) |
| `ListBox` con filas propias (`ItemTemplate`) | Igual, pero las filas salen más altas: ver 2.1 |
| `HorizontalContentAlignment` en un `DarkButton` o `AccentButton` | **No se copia**: ver abajo |
| `TextChanged` | Existe, pero llega **más tarde** que en WPF: ver abajo |
| `SharedSizeGroup`, `Grid.IsSharedSizeScope` | Iguales |
| `DrawingImage`, `DrawingBrush`, `GeometryDrawing` | Iguales. En `DrawingBrush`, `Viewport="0,0,40,40" ViewportUnits="Absolute"` pasa a `DestinationRect="0,0,40,40"` |
| `MessageBox` | Nunca. Se pregunta por `INotices` (lo hace el ViewModel) |
| `Dispatcher.Invoke` | `IUiDispatcher` en el ViewModel; en la pantalla, `Dispatcher.UIThread.Post` |
| `x:Static` a una constante de la parte común | Igual: `{x:Static local:Clase.Campo}` |

### 2.1 Trampas de la tabla

**Se copia la alineación que Windows muestra, no la que dice el código.** El
`DarkButton` de WPF centra el texto aunque se le pida a la izquierda: su
plantilla tiene el centrado escrito fijo, así que un
`HorizontalContentAlignment="Left"` en la ventana de WPF no hace nada (pasa en
`ChoiceWindow` y en las pastillas de Ajustes, que en WPF dicen `Left` en un
estilo propio y se ven centradas). La plantilla de Avalonia sí obedece esa
propiedad: si se copia, el texto sale a la izquierda y no se parece. Lo mismo
con cualquier propiedad que una plantilla de `App.xaml` tape: antes de copiar
un `Alignment`, un `Padding` o un color de la ventana de WPF, mirá la imagen de
WPF del banco. Para que un botón ocupe todo el ancho,
`HorizontalAlignment="Stretch"`.

**Enter se queda en listas, casillas, opciones y desplegables.** En WPF, Enter
con el foco en una `ListBox`, una `CheckBox`, un `RadioButton` (también las
pastillas, que son `RadioButton`), un `ToggleButton` (los botones que quedan
apretados, como «Negrita» o «Ajuste fino») o un `ComboBox` cerrado **no los
toca**: llega al botón `IsDefault` y, si no hay, no hace nada. En WPF sólo un
`Button` común se queda con Enter (el que tiene el foco se aprieta). En
Avalonia esos controles se lo quedan: tildan, eligen, se prenden o abren la
lista, y **el botón principal no responde**. Para eso está
`Desktop/Views/WpfEnter.cs`, que atrapa Enter antes (`Tunnel`) cuando sale de
cualquier `ToggleButton` (casillas y opciones incluidas, porque lo son) o de un
desplegable cerrado:

- `WpfEnter.ReachesTheDefaultButton(this, Aceptar)` en una ventana con botón
  principal: Enter hace lo mismo que ese botón (`ColorPickerWindow`,
  `MediaTabRuleWindow`);
- `WpfEnter.IgnoredByTogglesAndLists(this)` en una ventana sin botón principal:
  Enter no hace nada (`ThemeManagerWindow`, `MediaInspectorWindow`,
  `LogoManagerWindow`).

Con el desplegable abierto, Enter elige la opción, como en los dos. Las listas
van aparte: si en WPF Enter hace algo con el foco en una lista, la ventana lo
atrapa a mano (`TrashWindow`); `SettingsWindow` (tanda 16) todavía lo hace a
mano para pastillas, casillas y desplegables, y se puede pasar a `WpfEnter`.
La prueba del teclado (sección 5) prueba Enter **con el foco en cada clase** de
control, no sólo en las cajas de texto. La 17a se olvidó de los `ToggleButton`
y se encontró en la revisión. En la 17b, la lista de recuadros del diseñador
del escenario se quedaba con Enter: `StageDesignerWindow` la atrapa con su
propio `KeyDown` en `Tunnel` y guarda, como WPF. Un `NumericField` **sí** se
queda con Enter (reescribe el número y nada más), igual que en WPF: se prueba
aparte que ahí Enter no guarda. Un `TextBox` con `AcceptsReturn` también se
queda con Enter (nuevo renglón).

**Mover el cursor de una caja sin foco corre el formulario.** Poner
`CaretIndex` (o `SelectAll`) en un `TextBox` le pide a su `ScrollViewer` que lo
muestre: si el formulario se está llenando, la ventana abre corrida hacia
abajo (pasaba en los logos). Al escribir en una caja desde el
código, el cursor se mueve **sólo si la caja tiene el foco** (`if
(Entry.IsFocused)`, como en `NumericField`).

**Íconos sin color.** Los signos de los botones y las filas (➕ ⧉ 🗑 🖼 📅 ↔ ↕)
en WPF salen de una sola tinta. En Avalonia, sin decir la letra, salen como
emoji de colores. Se les pone la letra por nombre: una clase en
`Window.Styles` (`<Style Selector="Button.sign"><Setter Property="FontFamily"
Value="Segoe UI Symbol, Apple Symbols"/></Style>`) o `FontFamily` en el
`TextBlock`. Si el signo va dentro de un texto («Centrar ↕»), va en su propio
`Run` con esa letra. No sale idéntico: WPF dibuja algunos con otra letra (en la
lista de logos los ve casi negros, el calendario dice «15»), y un signo finito
de 11 puntos se ve con bordes de color por el suavizado. En los diseñadores
(17b), el lápiz ✏ sale acostado y el tacho 🗑 más chico que en WPF, que usa el
dibujo de contorno de la letra de emoji. Se acepta; lo que no va es el emoji de
colores.

**Signos que ninguna de las dos letras tiene: van dibujados** (tanda 18). 🗑, ✏,
🔇 y 📑 no están en «Segoe UI Symbol» ni en «Apple Symbols»: aunque lleven la
clase `sign`, caen en la letra de emoji y salen de color, como una mancha gris
o como una rayita (y en la Mac, con el emoji de Apple). Esos van como dibujo,
del color del texto que los rodea. Los dibujos están en un solo lugar, el tema
(`TrashSign`, `PencilSign`, `MutedSign`, `PresentationSign` y `PaletteSign`
para 🎨, en una caja de 16 × 16; desde la 20a también `NoteSign`, `BookSign` y
`FilmSign` para 🎵 📖 🎞), y se usan así:

```xml
<!-- un botón con sólo el signo -->
<Button Theme="{StaticResource DarkButton}" FontSize="11" Padding="6,3" ToolTip.Tip="Eliminar tema">
    <PathIcon Data="{StaticResource TrashSign}" Width="15" Height="11"/>
</Button>
<!-- signo y texto -->
<StackPanel Orientation="Horizontal">
    <PathIcon Data="{StaticResource PresentationSign}" Width="13" Height="13" VerticalAlignment="Center"/>
    <TextBlock Text="Usar como presentación" Margin="4,0,0,0"/>
</StackPanel>
<!-- dentro de un párrafo, en un solo renglón del .axaml -->
<TextBlock><Run Text="… con un "/><InlineUIContainer BaselineAlignment="Center"><PathIcon Data="{StaticResource MutedSign}" Width="11" Height="11"/></InlineUIContainer><Run Text="."/></TextBlock>
```

El alto es el tamaño de la letra de al lado. En un botón que sólo tiene el
signo, el ancho es un tercio más (el emoji de WPF es más ancho que alto: así el
botón mide lo mismo); el dibujo queda centrado. Si una pantalla nueva
trae otro signo que en la imagen sale de color, se dibuja igual y se suma ahí.

**Opciones: `Checked` de WPF es `IsCheckedChanged` en Avalonia, y avisa dos
veces** (tanda 18). En WPF, `Checked` sólo llega a la opción que se marca. En
Avalonia, `IsCheckedChanged` llega también a la que se desmarca: el manejador
mira `sender is RadioButton { IsChecked: true }` y deja pasar la otra
(`BroadcastStyleWindow`). Para las casillas sí cuentan los dos cambios, como
`Checked` y `Unchecked` juntos. **Ojo:** dentro de ese manejador, marcar otra
opción del mismo grupo no queda: Avalonia termina de marcar la primera después
y la desmarca. Si hay que volver atrás (los estilos vuelven a «Transparente»
cuando no se elige archivo), se hace con `Dispatcher.UIThread.Post`.

**Una imagen que se agranda para llenar (`UniformToFill`) se recorta distinto.**
WPF la deja arriba a la izquierda y corta lo que sobra abajo; Avalonia la
centra y corta arriba y abajo. Con una foto de 4:3 en una tarjeta de 16:9 se
nota (Pixabay, en el banco). Se acepta: las miniaturas de Pixabay casi siempre
son de 16:9.

**Una imagen no se baja sola de una dirección.** En WPF, `Source` con una
dirección de internet (o un convertidor, como `ThumbnailUrlConverter`) baja la
imagen. En Avalonia no: la baja la parte común y la tarjeta ya la tiene. Así lo
hace `PixabayThumbnails` (de a cuatro, leídas a 320 de ancho con
`IImageFactory.FromBytes(bytes, decodeWidth)`, y se cortan al cerrar), con
`PixabayCardViewModel.Thumbnail`. En las pruebas y en el banco se le pasa quien
lee los bytes de un archivo, nunca de internet.
Windows sigue con sus signos de letra.

**Transformaciones con nombre.** Un `ScaleTransform` o `TranslateTransform` con
`x:Name` dentro de `RenderTransform` no queda como campo de la ventana o del
control (en WPF sí). Si el código las anima, se crean en el código y se ponen
juntas en un `TransformGroup` (`SlideView.NamePlate.cs`).

**Desplegables con títulos de grupo.** El `ComboBox` de Avalonia no tiene
grupos (`GroupStyle`). Cada título es una fila más, apagada
(`ComboBoxItem { IsEnabled = false }`), y las opciones son `ComboBoxItem` con
el dato en `Tag`; el orden y los títulos salen de la parte común
(`FillOptionGroups`), así los dos programas listan igual. Ejemplo:
`Desktop/Services/FillOptionsBox.cs`, con `Selected` y `Select` para leer y
elegir sin tropezar con los títulos.

**Calendario.** El `DatePicker` de WPF es `CalendarDatePicker` en Avalonia
(`FirstDayOfWeek="Monday"`, `SelectedDateFormat="Custom"`,
`CustomDateFormatString="d/M/yyyy"`). Para que la fecha no se escriba a mano y
un clic en cualquier parte abra el calendario, la caja de adentro va
`IsReadOnly` (estilo `CalendarDatePicker /template/ TextBox#PART_TextBox`) y la
ventana abre la lista en `PointerReleased`. Los colores de la caja van como
recursos `CalendarDatePickerBackground` y `CalendarDatePickerBorderBrush`.
Ejemplo: `MediaInspectorWindow.axaml`.

**Vista previa para encuadrar.** La imagen o el video con el rectángulo de la
pantalla es `Desktop/Controls/FramedMediaPreview` (con `ScreenWidth` y
`ScreenHeight`), dentro de `AspectFitBox`, que le da la proporción. Lo que
hacen el arrastre, la ruedita y las flechas está en `FramingGestures` (común):
la pantalla sólo lee el mouse y escribe en los campos «Correr» y «Zoom». El
cuadro va `Focusable="True"` y toma el foco al abrir (`Opened`) y al hacerle
clic, para que las flechas anden enseguida. Ejemplos: `MediaInspectorWindow` y
`LogoManagerWindow`.

**Las filas de una lista salen más altas.** El `ListBoxItem` de Avalonia trae
más relleno y un alto mínimo que el de WPF no tiene: con la misma plantilla de
fila entran menos resultados y la imagen no se parece. Se ajusta en la ventana:

```xml
<Window.Styles>
    <Style Selector="ListBox#ResultsList ListBoxItem">
        <Setter Property="Padding" Value="5,1"/>
        <Setter Property="MinHeight" Value="0"/>
    </Style>
</Window.Styles>
```

(`GlobalSearchWindow.axaml`). Compará la altura de las filas en la imagen lado a
lado, no sólo los textos.

**En los desplegables va `ItemTemplate`.** WPF muestra el texto de cada opción
con `DisplayMemberPath`. En Avalonia se escribe un `ItemTemplate` con su
`x:DataType`: con eso salen bien tanto la lista abierta como **la opción
elegida**, que es lo único que se ve con el desplegable cerrado y lo que sale
en la imagen (`SongEditorWindow`, `SettingsWindow`). Sin plantilla, la caja
cerrada muestra lo que da el objeto por sí solo (su `ToString()`), no el
texto de la opción. Mirá la caja cerrada en la imagen lado a lado.

**`TextChanged` llega más tarde que en WPF.** En WPF se avisa en la misma línea
que cambia el texto; en Avalonia, después. El truco de WPF de prender una
bandera (`_writing = true`), escribir en la caja y apagarla **no alcanza**:
cuando llega el aviso la bandera ya está apagada. Hay que reconocer lo propio
por el contenido (¿el texto es el que yo escribiría para el valor actual?), como
`Desktop/Controls/NumericField`. En las pruebas, después de escribir en una caja
va `Dispatcher.UIThread.RunJobs()` antes de comprobar.

## 3. Ejemplos del proyecto

### 3.1 Un botón con su estilo y su atajo

WPF (`App/MainWindow.xaml`):

```xml
<Button Content="Black" Style="{StaticResource DarkButton}"
        controls:ShortcutHint.Text="F1" Command="{Binding ToggleBlackCommand}"/>
```

Avalonia:

```xml
<Button Content="Black" Theme="{StaticResource DarkButton}"
        controls:ShortcutHint.Text="F1" Command="{Binding ToggleBlackCommand}"/>
```

con `xmlns:controls="using:EcclesiaCast.Desktop.Controls"`. El atajo se ve
sólo en el diseño de aprendizaje: lo cambia `EcclesiaCastTheme.ShowHints`. Un
texto de ayuda que sólo va en ese diseño usa `Theme="{StaticResource LearningHint}"`.

### 3.2 Un disparador de datos (`DataTrigger`)

WPF (`VersionChip` en `App.xaml`) prende el botón con `DataTrigger` sobre
`IsPrimary` e `IsSecondary`. En Avalonia el tema tiene las clases `primary` y
`secondary`, y la pantalla dice cuál va:

```xml
<Button Content="{Binding Abbreviation}" Theme="{StaticResource VersionChip}"
        Classes.primary="{Binding IsPrimary}" Classes.secondary="{Binding IsSecondary}"/>
```

Si el disparador cambia un texto, se hace igual. El menú
(`Desktop/Controls/MainMenu.axaml`) lo hace con «Cuenta regresiva…»:

```xml
<MenuItem Classes="countdown" Classes.running="{Binding IsCountdownRunning}"
          Command="{Binding OpenCountdownCommand}">
    <MenuItem.Styles>
        <Style Selector="MenuItem.countdown">
            <Setter Property="Header" Value="Cuenta regresiva…"/>
        </Style>
        <Style Selector="MenuItem.countdown.running">
            <Setter Property="Header" Value="✔ Cuenta regresiva en marcha… (detener o cambiar)"/>
        </Style>
    </MenuItem.Styles>
</MenuItem>
```

Si son sólo dos estados que se ven o no se ven, alcanza con dos controles,
uno con `IsVisible="{Binding X}"` y otro con `IsVisible="{Binding !X}"`.

### 3.3 Un diálogo entero: pedir un texto (`TextPromptWindow`, tanda 15)

WPF tiene la ventana (`App/Views/TextPromptWindow.xaml`) y un servicio
(`App/Services/TextPromptService.cs`) que la abre y devuelve lo escrito. En
Avalonia van las mismas dos piezas:

```xml
<!-- Desktop/Views/TextPromptWindow.axaml -->
<Window xmlns="https://github.com/avaloniaui"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        x:Class="EcclesiaCast.Desktop.Views.TextPromptWindow"
        Width="420" SizeToContent="Height" CanResize="False">
    <Grid Margin="20" RowDefinitions="Auto,Auto,Auto,Auto,Auto">
        <TextBlock Name="MessageText" FontSize="13" Foreground="{StaticResource MutedBrush}"
                   TextWrapping="Wrap" Margin="0,0,0,8"/>
        <TextBox Grid.Row="1" Name="ValueBox" Padding="8,6" FontSize="14"/>
        <TextBlock Grid.Row="2" Name="SecondMessageText" FontSize="13" Foreground="{StaticResource MutedBrush}"
                   TextWrapping="Wrap" Margin="0,14,0,8" IsVisible="False"/>
        <TextBox Grid.Row="3" Name="SecondValueBox" Padding="8,6" FontSize="14" IsVisible="False"/>
        <StackPanel Grid.Row="4" Orientation="Horizontal" HorizontalAlignment="Right" Margin="0,16,0,0">
            <Button Content="Cancelar" Theme="{StaticResource DarkButton}" IsCancel="True"
                    Padding="18,9" Click="Cancel_Click"/>
            <Button Content="Aceptar" Theme="{StaticResource AccentButton}" IsDefault="True"
                    Padding="18,9" Margin="10,0,0,0" Click="Accept_Click"/>
        </StackPanel>
    </Grid>
</Window>
```

```csharp
// Desktop/Views/TextPromptWindow.axaml.cs
public sealed partial class TextPromptWindow : Window
{
    public TextPromptWindow(string title, string message, string initialValue)
    {
        InitializeComponent();
        Title = title;
        MessageText.Text = message;
        ValueBox.Text = initialValue;
        Opened += (_, _) => { ValueBox.Focus(); ValueBox.SelectAll(); };
    }

    /// <summary>True when the operator accepted (WPF's DialogResult).</summary>
    public bool Accepted { get; private set; }

    public string Value { get; private set; } = string.Empty;

    private void Accept_Click(object? sender, RoutedEventArgs e)
    {
        Value = (ValueBox.Text ?? string.Empty).Trim();
        Accepted = true;
        Close();
    }

    private void Cancel_Click(object? sender, RoutedEventArgs e) => Close();
}
```

El servicio (`Desktop/Services/AvaloniaTextPrompt.cs`) hace
`var window = new TextPromptWindow(…); Modal.Run(window);` y devuelve
`window.Accepted ? window.Value : null`, como el de WPF. Después, en
`Composition.cs`, `NotOnMacYet.For<ITextPrompt>()` se cambia por el servicio
nuevo. Así hacen todos los de la tanda 15.

**La advertencia AVLN3001.** Una ventana como ésta, que sólo tiene un
constructor con parámetros, da `AVLN3001`: el cargador de XAML en tiempo de
ejecución no la puede crear. El programa no usa ese cargador (las ventanas se
arman desde el código, con sus datos), así que está **silenciada en
`EcclesiaCast.Desktop.csproj`** (`NoWarn`). No hay que hacer nada: ni agregar un
constructor vacío, ni silenciarla de nuevo, ni sumar otras advertencias ahí.

Fijate en lo que cambió y en lo que no:

- los textos, tamaños, márgenes y colores son los mismos;
- se fueron `Background`, `FontFamily` y los colores de cada `TextBox`: el
  tema ya los pone;
- `Visibility` pasó a `IsVisible`, y `Style` a `Theme`;
- `Cancelar` tiene su `Click`, porque `IsCancel` no cierra la ventana;
- `DialogResult` pasó a una propiedad propia;
- el foco se pone en `Opened`, porque en el constructor la ventana todavía no
  existe.

**Cajas de texto, casillas, opciones, enlaces y barra de progreso.** De fábrica
se ven distintos en Avalonia; la tanda 15 ya lo resolvió en
`EcclesiaCastTheme.axaml`. `TextBox`, `CheckBox` y `RadioButton` salen solos
como en WPF; para el enlace y la barra van las clases `inline` y `work` (tabla
de la sección 2). **No se copian** de la ventana de WPF `Background`,
`Foreground`, `BorderBrush` ni `CaretBrush` de las cajas; sí `Padding`,
`FontSize` y el ancho (si se repiten, con una clase en `Window.Styles`, como en
`CountdownWindow.axaml`). Si otro control no se parece, se arregla en el tema,
no ventana por ventana.

**Barras deslizantes y cajas apagadas** (tanda 17a, también en el tema). El
`Slider` ya sale como el de WPF: una línea fina clara y una manija cuadrada
(`SliderHandle`), con pasos de 0,1 con las flechas y apagado a media luz. Una
caja de texto apagada queda **oscura y con la letra gris**, como las cajas con
estilo de WPF (recursos `TextControl…Disabled`). Ojo: en WPF, una caja sin
estilo propio se ve blanca y, apagada, gris claro (`SecondsBox` de
`MediaTabRuleWindow`); en Avalonia toma el aspecto oscuro del resto. Se acepta
esa diferencia: no se copia la caja blanca.

**Ventanas que trabajan solas** (copia liviana, descarga). El trabajo, su avance
y su cancelación van en el ViewModel; la ventana sólo lo arranca y se cierra
cuando se lo piden. En Avalonia **se arranca con `Dispatcher.UIThread.Post`**
dentro de `Opened`:

```csharp
copy.CloseRequested += Close;
Opened += (_, _) => Dispatcher.UIThread.Post(async () => await copy.RunAsync());
```

Sin el `Post`, un trabajo que termina enseguida pide cerrar la ventana mientras
todavía se está abriendo. Y como entre abrir y arrancar la pueden cerrar, el
ViewModel no empieza nada si ya recibió `Closed()`.

### 3.4 Lo que en WPF resuelve el código de la ventana

Si un `Click` de WPF llama a un comando del ViewModel, en Avalonia se enlaza el
comando. Si hace algo de la ventana (abrir otra ventana, cambiar el diseño),
la pantalla avisa y lo hace quien la contiene. El menú es el ejemplo:
`MainMenu` tiene el evento `Requested` con un `MenuRequest` (`Settings`,
`Exit`, `Pixabay`, las filas de Ver…). La ventana principal (tanda 19 en
adelante) se suscribe y hace lo mismo que `MainWindow.xaml.cs`. Para tildar las
filas de Ver cuando se abre ese menú, la ventana usa `SetChecked`. Las
tutorías las carga en `MainMenu.Tutorials` (tanda 21).

### 3.5 Un menú del botón derecho

Cuando las filas dependen de cómo están las cosas al abrirlo (la tarjeta de una
diapositiva), no se escribe en la plantilla: las filas son `MenuRow` de la parte
común, el control escucha `ContextRequestedEvent` (sirve para el botón derecho y
la tecla de menú), arma `MainWindow.MenuOf(filas)` y lo abre con
`menu.Open(tarjeta)` (`SlidesBlock.OnCardMenu`). `MenuOf` hace submenús
(`MenuRow.Rows`), pone el ícono de «va encima de todo» (`OnTop`) y muestra tal
cual los nombres puestos por la persona (`IsName`: un «_» no es atajo).

Un menú fijo se escribe igual que en WPF (`ContextMenu` con `MenuItem` y `Separator`) y
toma solo el aspecto del programa. Lo que cambia son los enlaces que buscaban
`PlacementTarget`. Esta forma está confirmada con prueba (tanda 20a, lista de
canciones): el `ContextMenu` va en el borde de arriba del `DataTemplate` de la
fila, no en el `ListBoxItem`.

```xml
<!-- WPF -->
Command="{Binding PlacementTarget.Tag.RenameBibleVersionCommand, RelativeSource={RelativeSource AncestorType=ContextMenu}}"
<!-- Avalonia: el menú hereda el DataContext del control donde está -->
Command="{Binding $parent[ListBox].((vm:MainViewModel)DataContext).RenameBibleVersionCommand}"
CommandParameter="{Binding}"
```

## 4. Enlaces compilados

`Desktop` compila los enlaces (`AvaloniaUseCompiledBindingsByDefault`): cada
`.axaml` dice de qué tipo es su `DataContext` con `x:DataType`, y un nombre
mal escrito no compila. Eso es bueno: si no compila, el nombre está mal.

```xml
<UserControl … xmlns:vm="using:EcclesiaCast.Presentation.ViewModels"
             x:DataType="vm:MainViewModel">
```

Dentro de un `DataTemplate`, otro `x:DataType` con el tipo de cada fila.

## 5. Probar y comparar cada pantalla

Cada pantalla nueva tiene una prueba que la dibuja en memoria, y su imagen de
WPF al lado.

1. **En WPF**, sumá la pantalla a la lista de `Screens` de
   `tests/EcclesiaCast.ScreenBench.Wpf` con un nombre (`"texto-pedir"`), cómo se
   arma y su ancho. Los diálogos de la tanda 15 están en `DialogScreens.cs` y los
   de la tanda 16 en `LibraryScreens.cs` y `SettingsScreens.cs`; cada tanda puede
   hacer un archivo igual y sumarlo en `Screens`. Los datos de muestra que usan
   los dos bancos van en `tests/pantallas-de-muestra/` (lo compilan los dos
   proyectos), así las dos imágenes salen con lo mismo. Se arma la ventana real
   de `App`, **sin mostrarla**, y se dibuja su contenido, porque una ventana no
   se puede poner adentro de otra cosa. Lo hace `DialogScreens.Take(ventana)`:
   - saca el contenido (`var c = (FrameworkElement)w.Content; w.Content = null;`);
   - **le pasa el `DataContext`** de la ventana (`c.DataContext = …`): al
     sacarlo lo pierde y los enlaces salen vacíos;
   - **le pasa los recursos y los nombres** de la ventana: los estilos que la
     ventana declara en `Window.Resources` y el `NameScope` (los enlaces con
     `ElementName` y los disparadores que apuntan a un `x:Name`). Sin eso, lo
     dibujado pierde su aspecto propio o sus enlaces entre controles, sin error;
   - si la ventana tiene altura fija, se la pone al contenido, descontando la
     barra de título.

   **Nunca hay que correr el dispatcher en el banco de WPF**: ni `PushFrame`,
   ni `DoEvents`, ni `Dispatcher.Yield`, ni `Dispatcher.Invoke` con prioridad,
   ni `Run()`, ni esperar un reloj (`DispatcherTimer`). El banco crea el `App`
   del programa para tener sus estilos, y el constructor de cualquier
   `Application` deja su arranque esperando en la cola del dispatcher: la
   primera vez que la cola corre, **arranca el programa de verdad**, con sus
   ventanas, el control del celular y la biblioteca de la persona. Pasó en la
   tanda 16 y borró las miniaturas. Lo que en el programa espera un reloj o un
   `await` se llama a mano (`SearchNow()` en el buscador) y lo que espera
   `Loaded` se dispara con `RaiseEvent` (importar canciones). Como segundo
   candado, `Program.Main` apunta `ECCLESIACAST_DATA_DIR` a una carpeta temporal
   vacía antes de crear el `App`: no lo saques. Antes de correr el banco,
   buscá en sus archivos que nadie haya sumado algo de esto. (El banco de
   render, `RenderBench.Wpf`, sí deja correr la cola un momento: puede porque
   crea un `Application` vacío, no el `App` del programa. Que siga así.)

   **Ojo con `GroupName`:** los botones de opción con nombre de grupo dependen de
   la ventana que los contiene, y al sacar el contenido la foto puede salir mal
   marcada. Si los botones van sueltos en el mismo panel, no hace falta
   `GroupName`: así forman su grupo (`CountdownWindow`).

   Como la ventana no se muestra, `Loaded` no se dispara: nada empieza a
   trabajar.
2. **En Avalonia**, una prueba `[AvaloniaFact]` que arma la misma ventana con los
   mismos datos. Para un diálogo entero se usa `DrawWindow(ventana,
   "texto-pedir", alto)` (en `ScreenBenchTests.Dialogs.cs`), que la muestra en
   memoria, la fotografía y la cierra; `Draw(contenido, nombre)` es para un
   control suelto. El nombre tiene que ser el mismo en los dos lados.

   **Mostrar la ventana dispara `Opened`**, también en memoria. Si la pantalla
   trabaja sola (copia, descarga, búsqueda, lo que sea que salga a internet o
   toque archivos), en el banco va con un **trabajo falso** que no termina
   (`new TaskCompletionSource<bool>().Task`). Con el de verdad, la prueba
   copiaría o bajaría cosas.

   **Una ventana que lee un servidor o el programa entero** (tanda 18): no se
   le pasa el servidor ni `MainViewModel`, sino una interfaz con lo que lee.
   El celular y OBS leen `IRemoteAccess` (dirección, PIN, cambiar el PIN), que
   `RemoteControlServer` cumple; en el banco y en las pruebas va
   `BroadcastSamples.Access`, escrita a mano: no se prende nada ni se abre un
   puerto. Pixabay lee `IPixabayLibrary` (la búsqueda y las pestañas), que
   cumple `MainViewModel`; en el banco va `BroadcastSamples.Library`, que
   nunca sale a internet. Ojo: al pasar de leer el programa vacío a leer la
   muestra, algún enlace que salía vacío en la imagen de WPF se llena («Agregar
   a» de Pixabay pasó a decir «Fondos»): es la muestra, no un cambio de
   Windows. Se anota en el informe, con la zona que cambió.

   **Una ventana no modal, una sola, que se trae al frente** (Pixabay, Ajustes):
   su servicio guarda la ventana abierta; si ya está, `Activate()`; si no, la
   arma, la muestra con `Show(Modal.Owner)` y la olvida en `Closed`
   (`AvaloniaPixabayWindow`). Esc la cierra con un botón `IsCancel`, igual que
   en un diálogo.
3. Corré los dos:

   ```powershell
   dotnet build tests/EcclesiaCast.ScreenBench.Wpf
   ```

   ```powershell
   .\tests\EcclesiaCast.ScreenBench.Wpf\bin\Debug\net10.0-windows10.0.19041.0\EcclesiaCast.ScreenBench.Wpf.exe
   ```

   ```powershell
   dotnet test tests/EcclesiaCast.Desktop.Tests --filter "FullyQualifiedName~ScreenBench"
   ```

   No se abre ninguna ventana. Quedan `artifacts/pantallas/wpf/`,
   `artifacts/pantallas/avalonia/windows/` y, con las dos, la imagen lado a
   lado en `artifacts/pantallas/comparacion/<nombre>.png`. El banco de WPF
   deja `resultado.txt` en su carpeta.
4. **Mirá cada imagen lado a lado** (con la herramienta de leer imágenes). Lo
   que importa: textos, orden, tamaños, colores, márgenes, qué está prendido o
   apagado. Anotá en el informe lo que quedó distinto y por qué.

**La pantalla simulada corta las imágenes grandes.** En memoria, Avalonia hace
de cuenta que hay una pantalla de tamaño fijo, y una ventana que se ajusta a
su contenido (`SizeToContent`) no pasa de ese tamaño: lo que sobra se corta
sin aviso. Le pasaba a la imagen lado a lado de las ventanas anchas o altas
(Buscar letra, la ayuda de formato). Por eso la ventana que arma las dos
imágenes juntas tiene su ancho y su alto escritos (`ScreenBenchTests.cs`). Si
una ventana sola sale cortada, dale tamaño fijo en la prueba en vez de
`SizeToContent`. Mirá siempre el borde derecho y el de abajo de cada imagen.

**Diferencias que se esperan y no hay que perseguir:**

- La letra de Avalonia se ve un poco más nítida y algún renglón queda uno o
  dos píxeles más alto. Es el motor de dibujo, no un error.
- En la Mac la letra de la interfaz es Selawik (las medidas de Segoe UI), no
  Segoe UI.
- **Una fila con `Command` sin ViewModel se ve apagada en Avalonia y prendida
  en WPF.** Avalonia apaga el control cuyo comando no pudo enlazar. En las
  imágenes del menú pasa eso porque la prueba no arma un `MainViewModel`; con
  el programa de verdad se ven prendidas. Si la pantalla tiene ViewModel,
  dáselo a las dos y la diferencia desaparece.
- En WPF, un menú abierto o una ayuda flotante no se puede dibujar en memoria
  (es una ventana aparte). El banco dibuja sus filas como un menú del botón
  derecho, que tiene el mismo aspecto. En Avalonia se abre el menú de verdad.

**Además, una prueba de contenido** cuando la pantalla tiene muchos textos:
leer el `.xaml` de WPF y comprobar que cada texto y cada ayuda está en la de
Avalonia. `The_menu_has_every_row_of_the_WPF_one` lo hace con el menú: si
alguien agrega una fila al menú de Windows y no al de Mac, falla.
`WindowTextTests` compara los textos de cada ventana, pero no sirve para una
ventana cuyo texto va partido en `Run` (la salida para OBS, con su ➕): ahí se
compara con la imagen.

**Y una prueba del teclado.** Cada diálogo comprueba **Enter** y **Esc** como en
WPF, con la ventana mostrada en memoria y teclas de verdad
(`KeyPressQwerty`), no apretando el botón desde el código: así se encontró lo de
`HolderRadioButton`. El ejemplo está en `DialogKeyTests.cs`. Probá Enter con el
cursor en cada caja de texto, y también con el foco en una casilla, una opción,
una pastilla, un botón que queda apretado (`ToggleButton`), una lista y un
desplegable.

**Dónde poner el foco en la prueba.** `control.Focus()` sobre una `ListBox` o un
`ComboBox` editable no deja el foco donde lo deja la persona:

- en una lista, el foco va a **la fila elegida**:
  `list.ContainerFromIndex(list.SelectedIndex)`;
- en un desplegable editable (`IsEditable`, como la tipografía), va a **su caja
  de texto de adentro**: `combo.GetVisualDescendants().OfType<TextBox>().Single()`.

Así lo hace `Target(ventana, "nombre")` en `DialogKeyTests.Design.cs`. Después
de enfocar, `Dispatcher.UIThread.RunJobs()`, y comprobá que `Focus()` devolvió
`true` (`FocusOn`): si el control está escondido o apagado, devuelve `false` y
la prueba pasaría sin probar nada.

**Arrastrar** (tanda 20a, `Controls/RowDrag.cs` y `MainWindowTests.Drag.cs`).
`DragDrop.DoDragDropAsync` pide el `PointerPressedEventArgs` del apretón: se
guarda al apretar y se usa cuando el puntero viajó lo suficiente. El objeto va
en un formato que no sale del programa (`DataFormat.CreateInProcessFormat`). El
que recibe lleva `DragDrop.AllowDrop="True"` y los manejadores por código
(`DragDrop.AddDropHandler`…). En memoria se prueba un arrastre entero con
`MouseDown`, `MouseMove` con `RawInputModifiers.LeftMouseButton` y `MouseUp`;
lo que llega sin que haya empezado en la ventana se simula con
`Window.DragDrop(...)`. Cómo arrastra la Mac de verdad se ve en una Mac.

**Un trozo de la ventana principal en el banco de WPF.** No se saca de la
ventana para dibujarlo: se acomoda adentro de la ventana entera y se recorta, y
a las opciones con `GroupName` se les da un grupo propio por imagen (si no,
salen todas sin marcar). Está en `MainWindowScreens.Block`.

## 6. Lo que no se hace

- **Lógica en la pantalla.** Si el `.xaml.cs` de WPF tiene un `if` que decide
  algo (qué se guarda, qué se muestra según un dato), va al ViewModel con su
  prueba en `Presentation.Tests`, y las dos pantallas lo usan.
- **Tocar `App`** (la versión de Windows), salvo para mudar lógica a la parte
  común sin cambiar lo que se ve. El banco de render de WPF tiene que dar
  idéntico.
- **Colores sueltos.** Se usan los pinceles del tema (`SurfaceAltBrush`,
  `MutedBrush`…). Si WPF tiene un color suelto (`#243558`), se copia tal cual.
- **Un estilo nuevo sólo para una ventana**, cuando ya hay uno en el tema que
  hace lo mismo.
- **`MessageBox`, `Process.Start`, rutas de Windows, `System.Windows`.** Todo
  pasa por las interfaces de `Presentation/Platform`.
- **Abrir la ventana para mirarla.** Sólo se mira la imagen en memoria.

## 7. Lo que ya está y lo que falta

**Ya está (tanda 14):** el tema con todo `App.xaml`, `ShortcutHint`, el
diseño de aprendizaje o avanzado, los convertidores, el menú de la ventana
principal y los dos bancos de pantallas.

**Ya está (tanda 15):** los diálogos chicos con sus servicios; `IDialogs`
(`AvaloniaDialogs`, abrir y guardar archivos y elegir carpeta); `NumericField`; el ícono de «va
encima de todo» (`OnTopMark`); `HolderRadioButton`; y en el tema, cajas de
texto, casillas, opciones, enlaces y barra de progreso. `MenuDialogs` (Acerca
de y transiciones) y `FeedbackDialogs` (comentarios) están hechos; los conectó la
tanda 19b.

**Ya está (tanda 16):** el editor de canción, importar canciones (con
Holyrics), el buscador, la papelera, buscar letra en internet, importar
Biblias, los paquetes de Biblias, la ayuda de formato, Ajustes
(`SettingsDialog`: no modal y una sola; la conectó la tanda 19b) y las copias de
seguridad (`BackupDialog`, común a los dos programas). **`AvaloniaDialogs` ahora
sí puede empezar en una carpeta**: `OpenFileRequest.InitialDirectory` (común;
WPF también la usa) pasa a `SuggestedStartLocation`, esperando la respuesta como
el resto. `SaveFileRequest` todavía no tiene carpeta de inicio: si una tanda la
necesita, se suma igual. `UiModeChoice` guarda y aplica el diseño de
aprendizaje o avanzado en los dos programas.

**Ya está (tanda 17a):** el selector de colores (`AvaloniaColorPicker`; abre
encima de la ventana activa y Ajustes ya lo usa; sin «Gotero» en la Mac), el
editor de temas, las propiedades de un medio, la configuración de una pestaña
de medios y los logos, con sus servicios en `Composition.cs`. Para la 17b sirven:
`ColorPickerViewModel`, `ThemePreviewBox` (la caja de texto sobre la vista
previa, con flechas, centrar y manijas), `FramingGestures`,
`FramedMediaPreview`, `AspectFitBox`, `FillOptionsBox`, `WpfEnter` y, en el
tema, el `Slider`. La caja del editor de temas se mueve más fino con Ctrl en
Windows y con ⌘ en la Mac. `IShell.OpenFile`, que pedía el plan, no hizo falta:
«Abrir ubicación del archivo» muestra el archivo en su carpeta
(`IShell.ShowInFolder`), como hacía WPF.

**Ya está (tanda 17b):** los diseñadores de canciones, del escenario y de
placas de nombre, con sus servicios en `Composition.cs`. El plan daba por hecho
que la diapositiva de Avalonia ya dibujaba todo, pero le faltaban las placas de
nombre: ahora `SlideView` las muestra (`SlideView.NamePlate.cs`, con la misma
entrada y salida que WPF) y la vista previa del diseñador las anima. Las placas
con video salen sin el video hasta que la Mac tenga reproductor en la
diapositiva. `IUiDispatcher` tiene `UiPriority.Background` (para esperar a que
la vista previa se dibuje) y en las pruebas hay `HandTimers`, relojes que se
disparan a mano. `StageDesignerViewModel` ya arrastra, mueve con las flechas y
decide el panel (`PressAt`, `DragTo`, `EndDrag`, `NudgeStep`, `ShowsText`).

**Ya está (tanda 18):** el control desde el celular, la salida para OBS o
vMix, los estilos de la transmisión y Pixabay, con sus servicios en
`Composition.cs`; los abre el menú desde la tanda 19b
(`IPixabayWindow.Show()` es nueva y la usa también WPF). Los estilos
de la Mac no tienen vista previa adentro: «Ver en el navegador» abre con
`IShell.OpenUrl` la página de la capa si la transmisión está prendida
(`IBroadcastDialog.ShowStyles` recibe el servidor prendido, o nada); muestra
lo guardado, no el borrador. Sirven para las próximas: `IRemoteAccess`,
`IPixabayLibrary`, `PixabayThumbnails`, `IImageFactory.FromBytes` con ancho y
los signos dibujados del tema.

**Ya está (tanda 19a):** la ventana principal de la Mac
(`Desktop/Views/MainWindow.axaml`) en lugar de la de prueba, con la barra de
arriba, el LIVE y el PREVIEW (juntos o separados), la barra de estado y las
teclas. Lo que decide queda en lo común y WPF lo usa igual: `MainLayout` (dónde
va cada bloque, qué se pliega y los tamaños; cada ventana sólo aplica
`Plan()`), `TopBarMenus` con `MenuRow` (las filas de los dos ▾: cada ventana
las convierte en su menú) y `SlideArrows` (cuándo ← y → pasan de diapositiva).
Lo aprendido:

- `Slider` de Avalonia no tiene `IsMoveToPointEnabled`: no hace falta, la
  manija ya va adonde se hace clic.
- Una ayuda con un dato adentro va en `ToolTip.Tip` con `Binding` y
  `StringFormat`; un `TextBlock` puesto ahí no se actualiza.
- El menú de un ▾ se arma con `ContextMenu` y se abre con `menu.Open(anchor)`;
  los títulos de grupo van como `MenuItem` apagado.
- Las teclas con Ctrl se arman en el código con
  `PlatformSettings.HotkeyConfiguration.CommandModifiers` (Ctrl en Windows, ⌘
  en la Mac). Las flechas se leen en el túnel (`RoutingStrategies.Tunnel`) para
  que una lista o un desplegable no se las quede.
- Avalonia no dice si una tecla viene repetida (no hay `IsRepeat`): en la Mac
  una flecha apretada no frena al final de un elemento de la playlist.
- Signos nuevos del tema: `MaskSign`, `PhoneSign`, `SearchSign`,
  `PictureSign`, `SpeakerSign` y `DishSign`.
- Para la imagen de una parte de la ventana se dibuja la parte **dentro** de la
  ventana (`ScreenBenchTests.CaptureOf`): sacada a otra ventana pierde los
  estilos de `Window.Styles`.

**Ya está (tanda 19b):** el menú conectado, el arranque y el cierre como en
WPF. Lo que la ventana principal abre por su cuenta (Ajustes, Pixabay, Acerca
de, transiciones, comentarios, la guía, «Colaborar» y la pregunta del cierre)
pasa por `IMainWindowDialogs` (`MainWindowDialogs` en `Composition.cs`); la
ventana lo recibe con `AttachDialogs`. El arranque y el fin de la sesión son de
`ProgramRun` y `StartupNotices`. Lo aprendido:

- **Un diálogo antes de cerrar no se abre dentro de `Closing`.** La ventana
  cancela el cierre (`e.Cancel = true`), pregunta desde la cola
  (`Dispatcher.UIThread.Post`) y después llama a `Close()` otra vez. Qué hacer
  con cada pedido (preguntar, esperar o cerrar) lo decide `ClosingQuestion`,
  común. `WindowClosingEventArgs.CloseReason` dice quién cierra: con
  `OSShutdown` o `ApplicationShutdown` no se pregunta ni se frena.
- **Para probar una ventana que espera (`Modal.Run`)** sin quedarse colgado:
  `Window.WindowOpenedEvent.AddClassHandler<Window>(…)` ve cada ventana que se
  abre y la cierra con `Dispatcher.UIThread.Post(w.Close)`; el bucle de
  `Modal.Run` lo corre y sigue. Así se prueba que cada fila abre su ventana
  real (`MainWindowTests.Over_the_real_program_each_row_opens_its_window`).
- Una fila de menú con `ToggleType="CheckBox"` se tilda o destilda sola al
  hacerle clic: si el tilde depende de otra cosa (aprendizaje o avanzado), la
  ventana lo vuelve a poner después (`SetChecked`).
- «Colaborar…» se ve en WPF cuando hay página (`AppInfo.HasDonateUrl`, hoy
  sí): en la Mac igual, no escondida.
- El celular y la salida para OBS prenden el servidor dentro del comando de
  `MainViewModel` (`StartRemote`): una prueba no puede apretarlos sin abrir un
  puerto. Se prueba que la fila lleve ese comando y que `Composition` dé las
  ventanas de la tanda 18.

**Ya está (tanda 20a):** las pestañas «Canciones» y «Biblia», la pestaña
Canciones (`Controls/SongsTab`) y la playlist (`Controls/PlaylistBlock`), con
arrastrar canciones a la playlist y cambiar el orden de sus filas
(`Controls/RowDrag`, que sirve para cualquier `ListBox`: la 20b lo puede usar
para las diapositivas si la grilla es una). Lo común que
usa también WPF: `LibraryMenus.AddSong` (las filas de «➕ Agregar»; `MenuRow`
ahora tiene `ToolTip`), `MainLayout.SongsAddWordWidth` y `PlaylistGestures`
(dónde cae lo que se suelta, la línea, cuándo un apretón es arrastre y qué fila
queda elegida al quitar). Lo aprendido:

- **El doble clic se lee en el túnel**, con `ClickCount == 2` en
  `PointerPressed` (`RoutingStrategies.Tunnel`): la fila se queda con el
  apretón antes de que lo vea un manejador de vuelta. Es el `Preview…` de WPF.
  Enter y Supr de una lista, igual.
- **Las pestañas** son `RadioButton` sueltos en el mismo panel, sin
  `GroupName`, con `IsChecked` enlazado `Mode=OneWay` y el comando: el enlace
  sigue andando después de los clics (comprobado en la revisión).
- **La pestaña Biblia** tiene por ahora lo que queda del control provisorio:
  para ver las diapositivas de una canción en la Mac hay que pasar a esa
  pestaña, hasta que la 20b ponga la grilla.

**Ya está (tanda 20b):** la grilla de diapositivas (`Controls/SlidesBlock`):
cabecera, herramientas de la canción, tarjetas, menú, arrastre, vista del medio
de la playlist y tamaño. Lo común que usa también WPF: `SlideMenus.Card`,
`LibraryMenus.SongBackground` y `.BibleBackground`, `LyricsSearchKeys`
(`MainViewModel.PressLyricsSearchKey`), `SlideGestures` y `CardTextFit`. Sirven
para la 21: `FittedText` (letra que se achica hasta entrar), `SignedLabel` (un
texto del ViewModel que empieza con un signo, dibujado), el convertidor
`PathToImage` y los signos `LockSign` y `UnlockSign`. Quedan provisorios la
Biblia (`ProvisionalLibrary`) y los videos de fondo (`ProvisionalMedia`).
Lo aprendido:

- **Los `KeyBindings` corren antes que cualquier manejador de la tecla**, aun
  del túnel. Si una caja necesita una tecla que la ventana usa de atajo (F3,
  Esc), tiene sus propios `KeyBindings`, que se miran primero; con el comando
  apagado (`CanExecute` falso) la tecla sigue hasta la ventana. Enter y las
  flechas, que la ventana no ata, sí se leen en el túnel.
- Un `ContentPresenter` con `Background="Transparent"` hace que el margen de la
  tarjeta reciba clics: sin fondo, el margen es lugar vacío, como en WPF.
- **Arrastrar algo que es un botón:** al pasar la distancia se suelta la captura
  (`e.Pointer.Capture(null)`), así al soltar no cuenta como clic. La copia que
  sigue al puntero es un `Image` con `RenderTargetBitmap` en un `Canvas` encima,
  sin `IsHitTestVisible` y recortado.
- Estados que se pisan (los `Trigger` de WPF): `Classes.x="{Binding …}"` y los
  estilos escritos en el mismo orden; gana el de más abajo.
- La ayuda de un botón apagado se ve con `ToolTip.ShowOnDisabled="True"`.

**Ya está (tanda 21a):** la pestaña Biblia entera (`Controls/BibleTab`) y las
herramientas de la Biblia sobre la grilla (`BibleGridTools` en `SlidesBlock`:
«Dividir» y «🖼 Biblia: …»). `ProvisionalLibrary` ya no existe; queda
`ProvisionalMedia` hasta la 21b. Lo común que usa también WPF:
`BibleSearchKeys` (`MainViewModel.PressBibleQueryKey`),
`MainLayout.BibleHistoryLabel` y `MainLayout.BibleToolsGoBelowTitle`. Signos
nuevos del tema: `ClockSign` (🕘) y `TraySign` (📥).
`AvaloniaKeyboardState` también lee las teclas apretadas al hacer clic (⌘+clic)
y se le puede dar la tecla de comando, para probar la de la Mac en Windows.
Lo aprendido:

- **Un valor escrito en la plantilla le gana al estilo con clase.** En la ficha
  de un libro, `Background` puesto en el `Border` de la `ControlTemplate` no lo
  cambiaba `Button.tile.chosen Border#bd`. Lo que un estado cambia va en un
  estilo de base (`Button.tile Border#bd`, con `x:DataType` si usa enlaces) y
  no en la plantilla.
- **La espera de 250 ms de WPF no hace falta.** En WPF, un clic en 🕘 con el
  historial abierto lo cerraba y lo volvía a abrir. El `Popup` de Avalonia con
  `IsLightDismissEnabled` se queda con el clic que lo cierra y el botón no lo
  ve (hay prueba).
- El doble clic se lee en el túnel con `e.ClickCount == 2`; en las pruebas
  bastan dos `MouseDown`/`MouseUp` seguidos en el mismo punto.
- Una ventana de prueba que tiene que ver ⌘+clic se abre con
  `new OpenWindow(keyboard: new AvaloniaKeyboardState(KeyModifiers.Meta))` y
  el clic lleva el modificador (`MouseDown(punto, botón, RawInputModifiers.Meta)`).
- El banco de WPF no ubica las herramientas de la Biblia (la ventana no se
  muestra y `PlaceBibleGridTools` sale enseguida): en su foto quedan al lado del
  título. El programa de verdad, y la Mac, las bajan a una fila a 658 de ancho.
- En las fotos, un «+» chico puede verse amarillo: es el suavizado de la letra
  en la raya vertical, no un color.

**Ya está (tanda 21b):** la barra de medios (`Controls/MediaBar`, con el
rectángulo y el arrastre en `MediaBar.Drag.cs`), el marco de las herramientas
de texto con sus siete pestañas y la pestaña Música (`Controls/MusicTab`).
`ProvisionalMedia` ya no existe: no queda nada provisorio. Lo común que usa
también WPF: `MediaMenus.Tab`, `.Card` y `.Audio`, `MediaBarKeys`,
`AudioListKeys`, `MediaBand` (qué tarjetas toca el rectángulo) y
`MainLayout.ToolTabs`. Lo que la Mac todavía no tiene se esconde con
`Feature.YouTubeBrowser`, `.WebPanel`, `.WindowCapture`, `.YouTubeTools` y
`.NowPlaying` (`MainViewModel.Has…`); `HelperTools.Current` es nulo fuera de
Windows, así que ahí nunca se baja ni se corre un `.exe`. Signos nuevos del
tema: `DiceSign` 🎲, `GlobeSign` 🌐, `RepeatSign` 🔁, `DiskSign` 💾 y los de
las pestañas achicadas (`WritingSign` ✍, `MegaphoneSign` 📢, `PersonSign` 👤,
`HighlighterSign` 🖍, `MemoSign` 📝, `StopwatchSign` ⏱). Lo aprendido:

- **Un `PathIcon` dentro de un `InlineUIContainer` en un `TextBlock` rompe
  todo:** al dibujar, Avalonia corta con «Visual was invalidated during the
  render pass» y la ventana no abre (se vio en todas las pruebas a la vez). Un
  texto con un signo dibujado en el medio va como `StackPanel` horizontal:
  `TextBlock`, `PathIcon`, `TextBlock`.
- **Los estados de una tarjeta que no son del dato** (elegida, en pantalla) se
  ponen desde el código con `Classes.Set("selected", …)` cuando cambian la
  elección o lo que está en pantalla, y al aparecer cada tarjeta
  (`ContainerPrepared`, con `Dispatcher.Post`). `MediaItem` no sabe si está
  elegido, así que no hay `Classes.x="{Binding}"` posible.
- **El `ScrollViewer` puede quedarse con el movimiento del mouse.** El
  rectángulo de selección escucha `PointerMoved` y `PointerReleased` con
  `handledEventsToo: true`; si no, puede no enterarse del arrastre.
- Un rectángulo sin alto (arrastre en línea recta) no se dibuja: en las
  pruebas, el mouse se mueve también un poco para arriba o abajo.
- **Las ayudas que hablan de Windows** («Spotify», «el Explorador», «el volumen
  de Windows») se cambian en la Mac por lo que de verdad hay; se nombran en la
  prueba de contenido.
- El menú de un renglón de una lista en WPF puede ser un `ContextMenu` vacío en
  el estilo del `ListBoxItem` con un `EventSetter` de `ContextMenuOpening` que
  lo llena con las filas comunes: así las dos ventanas muestran lo mismo.

**Ya está (tanda 21c):** las pestañas Texto rápido, Aviso al pie, Placas de
nombre, Resaltar, Notas y Tiempos (`Controls/…Tab`), señalar palabras sobre el
LIVE (`MainWindow.Pointing.cs`, `SlideView.Pointing.cs`), el recorrido de
bienvenida y los tutoriales (`Controls/WelcomeTourOverlay`, `TourPulse`,
`TutorialPicture`, `MainWindow.Tour.cs`, `Services/TutorialWindows.cs`). Lo común
que usa también WPF: `PointedWords`, `NamePlateMenus`, `TourDirector` (con
`ITourStage`), `TourParts`, `TourCard`, `TourKeys`, `WelcomeTour.CardArea` y
`TutorialMenus`. Lo aprendido:

- **Dos manejadores de teclas de la misma ventana en el túnel no corren en el
  orden en que se agregaron.** Si uno tiene que ir antes, van en un solo
  manejador (`OnWindowKey`). Se vio con las flechas: las tomaba la diapositiva y
  el recorrido no se enteraba.
- **Para tapar todas las teclas** no alcanza el túnel: los `KeyBindings` de la
  ventana corren antes. El recorrido los guarda al empezar y los devuelve al
  terminar.
- **Un menú o una lista que se abre sola y hay que poder clickear afuera** (el
  paso de un tutorial): con `IsLightDismissEnabled` el primer clic sólo la cierra
  y se pierde. Se apaga en su `Popup` mientras dura, antes de abrirlo.
- **Buscar un elemento por nombre en toda la ventana:** `FindControl` no entra en
  los `UserControl`. Se recorre `GetLogicalDescendants()`
  (`MainWindow.ElementNamed`). Una prueba lee todos los tutoriales y comprueba
  que cada nombre exista.
- Los nombres de WPF que nadie usaba en la Mac pueden faltar (los menús de arriba,
  `SourceChoices`): se ponen iguales.
- Un `ContentControl` vacío con margen ocupa ese margen, como en WPF: esconderlo
  deja la tarjeta distinta.
- **Un valor puesto en el elemento le gana a los estilos.** Si un estilo lo tiene
  que cambiar (`IsVisible` según una clase), el valor de arranque va en otro
  estilo, no en el elemento. Pasaba con las marcas de las tarjetas de Medios y
  con la antena de «Salir al aire»: las pruebas miraban la clase y no si se veía.
- En las pruebas sin pantalla, lo que está debajo del alto de la ventana no existe
  en una lista: agrandar la ventana antes de buscarlo o clickearlo.
- **Una palabra resaltada y un renglón cortado a mano:** lo resaltado se busca
  en el texto escrito, no en el ya cortado por `BreakWhereWrapped`
  (`SlideView.RenderWithHighlight`). Miden lo mismo, así que las posiciones
  sirven en los dos.

**Ya está (tanda 22a):** las teclas y los textos de la Mac. Lo común:
`KeyNames.Text(sistema, texto)` (un solo lugar que dice cómo se llama cada tecla
en la Mac: Ctrl → ⌘, Supr → ⌘ + borrar, F1–F4 → ⌘1–⌘4, Explorador → Finder, sin
PowerPoint; en Windows devuelve el texto tal cual), `SystemTexts`,
`RemoveKeys.BackspaceRemoves`, y `TourParts.ForSystem` con `TourStep.MacTitle`
y `MacText` (en los tutoriales: `titulo-mac:`, `texto-mac:`, `resumen-mac:`).
En Desktop: `CommandKey` (la tecla de comando del sistema), `RemoveKey` y la
extensión `{controls:Keys '…'}`. Lo aprendido:

- **Un texto de un `.axaml` se queda como el de WPF** y se envuelve en
  `{controls:Keys '…'}`: en Windows muestra lo mismo letra por letra y en la
  Mac lo traduce `KeyNames`. Los textos que arma el ViewModel pasan por
  `MainViewModel.Keys(...)` (sólo la parte escrita a mano, nunca el nombre de
  una canción o un archivo del usuario).
- **Dentro de un `StringFormat={controls:Keys '…'}`, un texto que empieza con
  `{0}` se escribe `'{}{0}…'`**: el `{}` se saca solo (hay prueba que lo
  comprueba) y sin él el compilador de enlaces falla (AVLN2000).
- **Las pruebas de contenido que comparan el `.axaml` con el `.xaml` de WPF**
  sacan primero la envoltura con `KeysText.Unwrap`.
- **Para probar la Mac en Windows:** `new OpenWindow(mac: true)` (sistema Mac y
  ⌘ como tecla de comando) y, si hace falta sólo la tecla,
  `CommandKey.Simulate(KeyModifiers.Meta)`. Hay un `MacTextsTests` que lee todos
  los `.axaml` y comprueba que en la Mac no quede Ctrl, Supr, F1–F4, Windows,
  Explorador ni PowerPoint (con una excepción con nombre: el botón de capturar
  ventana, que está escondido).
- **Los atajos de Mac se suman sólo si `CommandKey.IsMac`:** en Windows, ⌘1 a
  ⌘4 (o Ctrl+1 a 4) no hacen nada. ⌘ + borrar es `Key.Back` con Meta; fn + borrar
  llega como `Key.Delete`, así que Supr sigue andando. Dentro de una caja de
  texto ⌘ + borrar borra la línea y no saca nada de la lista.
- **Una ayuda que antes era un texto fijo y ahora cambia según el sistema** se
  enlaza (`ToolTip.Tip="{Binding OutputVolumeHint}"`): la prueba del menú de WPF
  compara con el texto de Windows de `SystemTexts`.
- Sirve para la 22b: `KeyNames` y `CommandKey` ya están, no hay que armar otro
  mapa de teclas. Sin comprobar en una Mac de verdad: ⌘1–⌘4, ⌘G, ⇧⌘G, ⇧⌘Z y
  ⌘ + borrar con el teclado real, y cómo muestra la barra de menú de la Mac el
  `InputGesture` `Meta+D1` (⌘1).

**Ya está (tanda 22b):** lo que le habla al sistema de la Mac. El menú arriba
de la pantalla (`Controls/MacMenuBar`, armado desde las filas de `MainMenu`),
⌘Q y «Salir» del Dock (`MainWindow.HoldQuit`, `ClosingQuestion.QuitRequested`,
`Services/SystemEnding`), una sola copia por biblioteca (`DataFolderLock` común
y `Platform.Mac/MacOtherCopy`), soltar archivos desde el Finder
(`Controls/DroppedFiles`, `FileDrops` común, que WPF también usa,
`MainWindow.FileDrop.cs`) y el clic en el Dock (`MainWindow.Dock.cs`). Textos
nuevos: `SystemTexts.MacQuitRow` y `SystemTexts.AlreadyOpen`. Lo aprendido:

- **El menú de la Mac se arma de las filas de la ventana, no se escribe dos
  veces.** `MacMenuBar` copia título (sin el `_`), atajo, tilde, si está
  prendida y si se ve; un clic arriba es un clic en la fila de la ventana. En
  cada `NativeMenu.NeedsUpdate` primero se le hace a la fila de la ventana lo
  que hace abrir ese menú (`SubmenuOpenedEvent`: los tildes de Ver, los
  tutoriales de Ayuda) y después se vuelve a leer. El menú de la ventana queda
  escondido (`IsVisible = false`) pero vivo.
- **`RaiseEvent(MenuItem.ClickEvent)` llama a los `Click`, pero no tilda ni
  corre el `Command`**: eso lo hace el menú sólo con el mouse o una tecla.
  `MacMenuBar.Click` lo hace a mano, en el mismo orden.
- **`IsEffectivelyEnabled` de una fila de un submenú cerrado no está al día:**
  se mira `IsEnabled` y `Command.CanExecute`.
- **Avalonia pone en el menú del programa «Hide», «Show All» y «Quit» en
  inglés**, sin forma de traducirlos: se apagan con
  `MacOSPlatformOptions.DisableDefaultApplicationMenuItems` (`Program.cs`) y
  van las tres filas propias. No hay «Ocultar» (⌘H).
- **⌘Q de nuestro menú es la fila «Salir»** (cierra la ventana y pregunta).
  «Salir» del Dock llega como `ShutdownRequested`: se cancela y se cierra la
  ventana como el operador. `Shutdown()` desde el código (restaurar una copia)
  no pasa por ahí.
- **`ShutdownRequestedEventArgs.IsOSShutdown` no es pública en 12.1.6**: se lee
  por nombre (`SystemEnding`), y si un día no está, todo cuenta como apagado
  (nunca frena). Hay una prueba que avisa si desaparece.
- **Mientras una ventana espera (`Modal.IsRunning`)**, las tres filas del menú
  del programa se apagan y «Salir» del Dock no hace nada.
- **`IStorageFile` no se puede escribir a mano** (Avalonia lo prohíbe). Para
  simular un archivo soltado: `window.StorageProvider.TryGetFileFromPathAsync(ruta)`
  y `DataTransferItem.CreateFile(archivo)`, con `Window.DragDrop(...)`.
- **`Border.IsSet(BorderThickness)` es verdadero también por el tema**: para
  saber si la ventana marcó el borde, una marca propia (`IsMediaDropLit`).
- **Los pasos de un tutorial que abren un menú de arriba** se muestran en la
  Mac sin abrir ni iluminar (`TourParts.MenuBarParts`, en `ForSystem`).
- (Revisión) **La luz del recorrido se desliza con un reloj de verdad** (un
  tercio de segundo): una foto sacada enseguida la agarra a mitad de camino y
  cambia de una corrida a otra. La prueba espera a que llegue
  (`WelcomeTourOverlay.IsGliding`). En el banco cambian solas, sin que sea un
  error: `ayuda-formato-biblia` (la barra de desplazamiento), `medio-imagen` y
  `medio-video` (el calendario muestra el día de hoy), y las de la ventana
  principal de Windows según qué pruebas corrieron antes en el mismo proceso
  (el suavizado de la letra del LIVE). Para comparar dos ramas byte a byte,
  dibujar cada imagen sola (`--filter` con el nombre de la prueba).

**Ya está (tanda 23):** la revisión cruzada de toda la fase 3. Se miraron las
100 imágenes lado a lado y las dos de la Mac, el código de cada pantalla y todo
lo que la fase cambió en `App` (sólo mudanzas a lo común: el banco de render y
las 100 pantallas de WPF dan idéntico). Lo que arregló: Ayuda ya no ofrece las
actualizaciones donde no las hay (`MainViewModel.HasUpdates`); «Seguir la
canción» mira también `Feature.FollowSong` (`HasFollowSong`); un PDF o un
PowerPoint en la Mac avisa antes de preguntar nada (`DocumentImporter.CannotBringIn`);
la Mac ya no se llama «PC» (frases nuevas en `KeyNames`, y `MacTextsTests`
prohíbe «PC»); «Buscar en internet…» promete la frase sólo con navegador
(`HasWebPanel`); el paso fino de las flechas de los diseñadores usa
`CommandKey`; y la salida y el LIVE de la Mac muestran las placas de nombre
(`ProjectedView.NamePlate`). Lo aprendido:

- **Una función que falta se esconde en todos los lugares que la ofrecen**, no
  sólo en el primero que se tradujo: Ajustes escondía las actualizaciones y
  «Seguir la canción», y el menú no. Al sumar `Feature.X`, buscá cada fila,
  botón y ayuda que lleve a esa función.
- **Que la parte común calcule algo no quiere decir que la pantalla lo
  muestre.** `ProjectionViewModel.NamePlate` y la placa de `SlideView` estaban
  desde la 17b, pero nadie las unía en la salida de la Mac: hay que probar el
  camino entero (apretar «Mostrar» y mirar la diapositiva del LIVE).
- **Una tecla según el sistema se pregunta siempre a `CommandKey`**, nunca con
  `OperatingSystem.IsMacOS()`: así la prueba puede hacer de Mac en Windows.
- **Un texto común con el nombre de la computadora** (la dirección del celular)
  pasa por `KeyNames` sólo en la parte escrita a mano; la dirección va aparte.

Diferencias de las imágenes que se esperan y no hay que perseguir (sumadas en
la revisión):

- Una barra que corre sin porcentaje (copia liviana, descarga) sale llena en
  WPF y vacía en la Mac: cada banco la fotografía en otro momento de la
  animación.
- La fila elegida de una lista sin estilo propio (buscador, buscar letra,
  estilos de placas) sale gris con borde en WPF porque la ventana del banco no
  está activa; Windows de verdad la pinta celeste. En la Mac es la azul del tema.
- El borde azul alrededor de la pestaña de medios elegida en la Mac es el marco
  del foco del teclado: la prueba deja el foco ahí. Con un clic del mouse no
  aparece.
- Una casilla apagada (Sombra con un cuadro extra en el diseñador) se ve gris en
  la Mac y blanca en WPF: WPF no la pinta distinto, las dos están apagadas.
- Los signos del buscador salen negros en WPF (no dibuja emoji de color y casi
  no se ven sobre el fondo). En la Mac, por decisión de Alexis (12/12), son los
  dibujos del tema en blanco, como en la playlist
  (`Converters.SearchSign`: ♪ † ▣ ▶ 🌐 → `NoteSign`, `BookSign`, `PictureSign`,
  `FilmSign`, `GlobeSign`).
- En la imagen `principal` de WPF las marcas de las pestañas de medios salen en
  las tres; en `principal-medios` (que el banco arregla a mano) coinciden con la
  Mac.
- El recorrido de la Mac sale oscurecido pero no borroso en la foto en memoria;
  el desenfoque está hecho (`BlurEffect`): se mira en la visita.

**Falta, y lo necesita la primera tanda que lo use:**

- El PDF en la Mac (`IDocumentRenderer`): tanda 23b. Mientras tanto se avisa.
- El video en las placas de nombre de la diapositiva de Mac.

- Corrector de ortografía en las cajas de texto (`Feature.SpellCheck`): **ya
  está (tanda 28q)**. En una caja nueva se prende igual que en WPF:
  `controls:SpellChecking.Enabled="True"` (`Controls/SpellChecking.cs`). Una
  prueba cuida que sean las mismas cajas en los dos proyectos.
- Que una flecha apretada frene al final de un elemento de la playlist en la
  Mac (Avalonia no avisa la tecla repetida).
- El navegador de YouTube, la web y la captura de ventanas: fase 6. Sin
  navegador no hay sesión de YouTube (`NoYouTubeSession`): yt-dlp baja sin
  cuenta, y un video que pide cuenta no se puede bajar en la Mac.

**Ya está (tanda 24b): yt-dlp para Mac.** `HelperTools.Mac`: `yt-dlp_macos`
(universal, se actualiza solo con `-U`) y `deno-aarch64-apple-darwin.zip` o
`deno-x86_64-apple-darwin.zip` según el chip, confirmados en las páginas de
cada proyecto el 13/12. Van a `~/Library/Application Support/EcclesiaCast/tools`
(`IPlatformPaths.ToolsFolder`), nunca dentro del `.app` firmado.
`ToolInstaller.MakeRunnable` los deja en 755 y les saca
`com.apple.quarantine` (con `/usr/bin/xattr`; si no la tenían, no pasa nada).
ffmpeg no se baja: se busca también en `/opt/homebrew/bin` y `/usr/local/bin`
(`HelperTools.ExtraFolders`), porque un programa abierto desde el Finder no
tiene Homebrew en el PATH, y entonces se le pasa a yt-dlp con
`--ffmpeg-location`. `AvaloniaPlatformInfo` dice `Feature.YouTubeTools`
donde hay `HelperTools.Current`; volvieron 🔗, «Descargar para uso local», 💾
y la búsqueda de YouTube de Música (con `WebThumbnail`, que lee la miniatura
de internet porque `Image` de Avalonia no lo hace). Como en la Mac no hay
`Feature.YouTubeLive`, 🔗 no pregunta «¿por internet o descargar?»: baja.
La prueba `YtDlpOnThisMacTests` baja yt-dlp y deno en la Mac de GitHub y los
corre con `--version` (sólo con `ECCLESIACAST_PROBAR_YTDLP=1`).
