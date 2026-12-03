# Tanda 19 — Ventana principal de la Mac y su menú

Reglas: [plan-mac-reglas.md](plan-mac-reglas.md) (todas). Cómo se traduce
cada pantalla: [guia-wpf-a-avalonia.md](guia-wpf-a-avalonia.md). Contexto:
[plan-mac-fase-3.md](plan-mac-fase-3.md) (sección «Para la tanda 19»).

**Rama:** la de esta sesión, cortada de la rama de la tanda 18 revisada.

> El resto del encargo (conectar el menú, `MenuDialogs`, `FeedbackDialogs`,
> el volumen debajo del EN VIVO, abrir Celular, Transmisión y Pixabay con sus
> servicios) todavía no está escrito: se arma a partir de
> [plan-mac-fase-3.md](plan-mac-fase-3.md) antes de empezar la tanda.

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
