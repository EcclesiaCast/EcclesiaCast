# EcclesiaCast: guía rápida para Claude

Programa de proyección para iglesias (letras, Biblia, medios, transmisión). C# / .NET 8, WPF (MVVM),
SQLite + EF Core, LibVLCSharp, WebView2. Buscá primero en la carpeta que indica el mapa.

## Comandos

```
dotnet build
dotnet test
```

La app no se abre sin avisarle a Alexis (trabaja en esta PC): se verifica con build, tests y render.

## Mapa

- `src/EcclesiaCast.Core/`: dominio sin interfaz; acá van la lógica y sus pruebas.
  - `Presentation/` lo que está en vivo (`PresentationService`), placas, cuenta regresiva, transiciones.
  - `Songs/` letras, sermones, importadores. `Bible/` referencias e importadores. `Media/` fondos,
    video, YouTube, Pixabay. `Themes/`, `Stage/` (escenario), `Remote/` (transmisión y celular),
    `Listening/` (seguir la canción), `Updates/`, `Feedback/`, `Ui/`.
  - `Tutorials/*.txt`: textos de los tutoriales. `Abstractions/`: interfaces de los repositorios.
- `src/EcclesiaCast.Data/`: `Persistence/` (contexto, repositorios, copia y restauración) y `Migrations/`.
- `src/EcclesiaCast.App/`: la interfaz WPF.
  - `ViewModels/MainViewModel.<Tema>.cs`: el view model principal, partido por tema (Songs, Bible,
    Media, YouTube, Remote, Sermons, NamePlates...). Abrí sólo el del tema.
  - `MainWindow.xaml` (+ `MainWindow.*.cs`): la ventana del operador; es muy grande, buscá con Grep
    y leé por partes.
  - `Views/` las demás ventanas (`OutputWindow`, `StageWindow`, editores). `Controls/` lo que se
    dibuja (`SlideView`, `ProjectedView`, `StageView`). `Services/` diálogos y todo lo de Windows.
  - `Remote/`: servidor web para el celular y las salidas de OBS o vMix.
- `tests/`: `Core.Tests` (mismas carpetas que Core) y `Ui.Tests`.
- `installer/` (Inno Setup), `sitio/` (ecclesiacast.org), `servicios/api/` (Cloudflare Worker).

## Reglas

- Todo lo que se proyecta pasa por `PresentationService`; salida y vistas previas sólo escuchan `Changed`.
- `Core` no conoce WPF.
- Código y commits en inglés; la interfaz y los documentos, en español («funciona», «español»).
- Cada cambio se anota en `CHANGELOG.md`, sección «Sin publicar». Versiones sólo cuando Alexis lo pide.
- La versión para Mac (Avalonia) vive en ramas aparte: ver `docs/plan-mac.md` en esas ramas.

## Documentos grandes (no leerlos enteros)

- `docs/pendientes.md`: lo abierto. `docs/pendientes-hecho.md`: archivo, sólo para buscar con Grep.
  Al cerrar un punto, movelo al archivo y anotalo en el CHANGELOG.
- `CHANGELOG.md`: alcanza con leer las primeras líneas.
- `docs/guia-de-uso.md`: buscar la sección con Grep.
- `docs/plan-*.md` y `docs/pruebas-*.md`: encargos y listas viejas; abrirlos sólo si te los nombran.
