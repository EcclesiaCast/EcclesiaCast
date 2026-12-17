# EcclesiaCast

Software libre para proyección en iglesias, en Windows y en Mac (beta): letras de canciones, Biblia multiversión, fondos de imagen y video, y formato de texto totalmente personalizable.

🌐 **Página del programa: [ecclesiacast.org](https://ecclesiacast.org/)** — qué hace, capturas, video y descarga.

> ✅ **Instalador para Windows** en la
> [página del programa](https://ecclesiacast.org/) o en la
> [página de releases](https://github.com/EcclesiaCast/EcclesiaCast/releases).
> Está en uso en una iglesia real. Mirá las [novedades de cada versión](https://ecclesiacast.org/novedades.html). Si algo falla,
> [contanos](https://github.com/EcclesiaCast/EcclesiaCast/issues).

> 🍎 **Mac (beta):** para Mac con chip Apple y macOS 15 o más nuevo. El `.dmg` se
> publica en la misma [página de releases](https://github.com/EcclesiaCast/EcclesiaCast/releases);
> si todavía no hay ninguno, la beta no salió. Todavía no tiene todo lo de Windows:
> mirá [EcclesiaCast en Mac](docs/guia-de-uso.md#16-ecclesiacast-en-mac-beta).

## ¿Por qué?

Muchas iglesias necesitan dos programas a la vez (uno para canciones, otro para la Biblia) o pagan licencias costosas. EcclesiaCast fusiona ambas funciones en una sola aplicación gratuita y de código abierto.

## Funcionalidades

- 🎵 **Canciones** — biblioteca con título, artista y letra por párrafos, búsqueda instantánea, e importación desde `.txt` y desde archivos **`.pro` de ProPresenter 7**.
- 📖 **Biblia** — múltiples versiones importables (JSON y Zefania XML), navegación libro → capítulo → versículo, búsqueda por referencia (`Juan 3:16`, `jn 3:16-18`, `sal 23`) y por texto, y **proyección de dos versiones a la vez**.
- 🖥️ **Proyección** — salida a pantalla completa en un segundo monitor, con *Clear*, *Black*, *Logo*, aviso al pie y resaltado de palabras en vivo.
- 🎞️ **Fondos** — imágenes y videos en bucle detrás del texto, organizados en pestañas, con comportamiento fondo/primer plano, escala y control de audio.
- 🎨 **Temas** — tipografía, tamaño con auto-ajuste, color, alineación, márgenes y fondo; tema por canción y diseño por diapositiva, con editor visual estilo ProPresenter.
- 📋 **Playlist del servicio** — canciones, pasajes y medios en orden, operable solo con el teclado de punta a punta.

📖 **[Guía de uso completa](docs/guia-de-uso.md)**

📝 **[Pendientes](docs/pendientes.md)** — lo que falta, en un solo lugar.

## Stack

C# / .NET 10 · WPF en Windows y Avalonia en Mac (MVVM) · SQLite + EF Core · LibVLCSharp

## Compilar y ejecutar

Requisitos: [SDK de .NET 10](https://dotnet.microsoft.com/download/dotnet/10.0).

En Windows 10/11:

```
dotnet build
dotnet run --project src/EcclesiaCast.App
```

En una Mac con chip Apple (la versión de WPF sólo compila en Windows, así que se
compila el proyecto de Avalonia):

```
dotnet run --project src/EcclesiaCast.Desktop
```

El `.app` y el `.dmg` de Mac los arma GitHub Actions
(`.github/workflows/release.yml`).

Tests, en Windows:

```
dotnet test
```

## Estructura

| Proyecto | Responsabilidad |
|---|---|
| `EcclesiaCast.Core` | Entidades y lógica de dominio. Sin dependencias de UI. |
| `EcclesiaCast.Data` | Persistencia SQLite e importadores de Biblias. |
| `EcclesiaCast.Presentation` | Lo que comparten las dos interfaces: modelos de vista, servicios y control remoto. No dibuja. |
| `EcclesiaCast.App` | Aplicación de Windows (WPF): ventana del operador y ventana de salida. |
| `EcclesiaCast.Desktop` | La interfaz en Avalonia: es la que se publica para Mac. |
| `EcclesiaCast.Platform.Windows`, `EcclesiaCast.Platform.Mac` | Lo que le habla a cada sistema. |

## Tus datos

La base (canciones, Biblias, temas, playlists y ajustes) es el archivo
`ecclesiacast.db`, en `%APPDATA%\EcclesiaCast` en Windows y en
`~/Library/Application Support/EcclesiaCast` en Mac. Los videos, imágenes y audios
quedan donde están en tu computadora: para llevar todo junto, usá la copia de
seguridad del programa.

Qué se conecta a internet y cuándo: [política de privacidad](docs/privacidad.md).

## Instalar y firma digital

Los instaladores de EcclesiaCast **todavía no están firmados digitalmente**
(*the installers are not code-signed yet*). Por eso, la primera vez que lo
abrís, Windows puede mostrar «Windows protegió su PC» o «Editor desconocido».
Si lo bajaste de la [página de versiones](https://github.com/EcclesiaCast/EcclesiaCast/releases)
de este repositorio, tocá **Más información → Ejecutar de todas formas**.

Para comprobar que el archivo es el que se publicó, GitHub muestra su huella
**SHA-256** junto a cada instalador, y el programa la verifica antes de
actualizarse solo. El instalador lo compila GitHub Actions a partir del código de
este repositorio (`.github/workflows/release.yml`).

En Mac tampoco hay firma (de Apple): la primera vez hay que tocar **«Abrir
igualmente»**. El paso a paso está en
[ecclesiacast.org/mac.html](https://ecclesiacast.org/mac.html).

- **Privacidad:** [política de privacidad](docs/privacidad.md).

## Contribuir

Se agradecen issues y pull requests: leé [CONTRIBUTING.md](CONTRIBUTING.md).

## Licencia

[GPL-3.0](LICENSE) — EcclesiaCast es y será siempre software libre.

La licencia cubre el código; el nombre y el logo identifican a este proyecto (ver [MARCA.md](MARCA.md)).

> Nota sobre las Biblias: el programa importa el archivo que tengas, pero las traducciones tienen sus propios derechos de autor. El repositorio no distribuye traducciones con copyright: el instalador sólo trae Biblias de dominio público o con licencia libre (origen y licencia de cada una en `installer/bibles/LICENCIAS.md`).
