# Licencias de terceros: EcclesiaCast para Mac

EcclesiaCast es software libre con licencia **GPL-3.0**. Su código está en
<https://github.com/EcclesiaCast/EcclesiaCast>.

La versión de Mac (el `.dmg`) lleva adentro las piezas de otros proyectos que
siguen, cada una con su licencia. Los textos completos que se nombran como
archivo están dentro del programa, en
`EcclesiaCast.app/Contents/Resources/licencias`.

## Video y sonido

- **LibVLC 3.0.24** y sus complementos, del paquete `VideoLAN.LibVLC.Mac`
  3.1.3.2. © VideoLAN y colaboradores. LGPL 2.1 o posterior; algunos
  complementos, GPL 2 o posterior (`LGPL-2.1.txt` y `GPL-2.0.txt`). Los
  complementos usan otras bibliotecas libres, como FFmpeg. Código:
  <https://code.videolan.org/videolan/vlc> (etiqueta `3.0.24`). Más detalles
  en `LibVLC.md`.
- **LibVLCSharp 3.10.0**. © VideoLAN. LGPL 2.1 o posterior. Código:
  <https://code.videolan.org/videolan/LibVLCSharp>

## Ventanas y dibujo

- **Avalonia 12.1.6** (`Avalonia`, `Avalonia.Desktop`,
  `Avalonia.Themes.Fluent` y las que vienen con ellas).
  © 2013-2026 The AvaloniaUI Project. Licencia MIT. Código:
  <https://github.com/AvaloniaUI/Avalonia>
- **MicroCom.Runtime 0.11.6**. © 2021 Nikita Tsukanov. MIT. Código:
  <https://github.com/kekekeks/MicroCom>
- **Tmds.DBus.Protocol 0.94.1**. © Tom Deseyn. MIT. Código:
  <https://github.com/tmds/Tmds.DBus>
- **SkiaSharp 3.119.4** y **HarfBuzzSharp 8.3.1.3**. © 2015-2016 Xamarin,
  Inc.; © 2017-2018 Microsoft Corporation. MIT. Código:
  <https://github.com/mono/SkiaSharp>
- **Skia** (dentro de SkiaSharp). © 2011 Google Inc. Licencia BSD de 3
  cláusulas (abajo). Código: <https://github.com/google/skia>. Skia incluye a
  su vez libpng, libjpeg-turbo, libwebp, FreeType, expat y otras; sus avisos
  completos, tal como los publica SkiaSharp, están en
  `SkiaSharp-HarfBuzz-avisos.txt`.
- **HarfBuzz** (dentro de HarfBuzzSharp). © Google, Mozilla, Red Hat,
  Codethink, Nokia, Behdad Esfahbod, David Turner, Werner Lemberg y otros.
  Licencia «Old MIT» (abajo). Código: <https://github.com/harfbuzz/harfbuzz>

## Programa y datos

- **.NET 10** (el motor que va dentro del programa) y
  **Microsoft.Extensions.DependencyInjection** 10.0, con las otras
  `Microsoft.Extensions` que vienen con ella y con Entity Framework Core
  (`Logging`, `Caching`, `Options`...). © .NET Foundation and Contributors.
  MIT. Código: <https://github.com/dotnet/runtime>. Lo que .NET lleva de otros
  proyectos (zlib, Brotli y más) está en `dotnet-avisos.txt`.
- **System.Drawing.Common 6.0** y **Microsoft.Win32.SystemEvents 6.0** (vienen
  con QRCoder). © .NET Foundation and Contributors. MIT. Código:
  <https://github.com/dotnet/runtime>
- **Entity Framework Core** y **Microsoft.Data.Sqlite** 10.0.
  © .NET Foundation and Contributors. MIT. Código: <https://github.com/dotnet/efcore>
- **SQLitePCLRaw 2.1.14**. © 2014-2024 SourceGear, LLC. Apache 2.0
  (`Apache-2.0.txt`). Código: <https://github.com/ericsink/SQLitePCL.raw>
- **SQLite** (la base de datos). Dominio público. <https://sqlite.org>
- **CommunityToolkit.Mvvm 8.4.2**. © .NET Foundation and Contributors. MIT.
  Código: <https://github.com/CommunityToolkit/dotnet>
- **Serilog 4.2.0** y **Serilog.Sinks.File 7.0.0**. © Serilog Contributors.
  Apache 2.0 (`Apache-2.0.txt`). Código: <https://github.com/serilog>
- **QRCoder 1.8.0**. © 2013-2025 Raffael Herrmann; © 2024-2025 Shane Krueger.
  MIT. Código: <https://github.com/Shane32/QRCoder>

## Corrector de ortografía

- **WeCantSpell.Hunspell 7.0.1** (Hunspell para .NET). © 2002-2005 Kevin
  Hendricks, Németh László y otros colaboradores de Hunspell y de esta versión.
  MPL 1.1, GPL 2 o posterior, o LGPL 2.1 o posterior; EcclesiaCast la usa con la
  GPL (`Hunspell.txt`). Código:
  <https://github.com/aarondandy/WeCantSpell.Hunspell>
- **Diccionario de español `es_AR` de LibreOffice** (RLA-ES 2.9). © Santiago
  Bosio y colaboradores. GPL 3 o posterior, LGPL 3 o posterior, o MPL 1.1 o
  posterior; EcclesiaCast lo usa con la GPL 3, la misma del programa, sin
  cambios. Código: <https://github.com/LibreOffice/dictionaries> y
  <https://github.com/sbosio/rla-es>. Más detalles en `Ortografia.md`.

## Letras

Van en `EcclesiaCast.app/Contents/MacOS/Assets/Fonts`, cada una con su
`OFL.txt` (SIL Open Font License 1.1).

- **Anton**. © 2020 The Anton Project Authors.
  <https://github.com/googlefonts/AntonFont>
- **Carlito**. © 2013 The Carlito Project Authors.
  <https://github.com/googlefonts/carlito>
- **Selawik**. © 2015 Microsoft Corporation. Selawik es una marca de Microsoft.

## Biblias y fondos en video

- Las Biblias que vienen con el programa son de dominio público o con licencia
  libre. Cada una está explicada en
  `EcclesiaCast.app/Contents/Resources/bibles/LICENCIAS.md`.
- Los fondos en video los hizo el proyecto EcclesiaCast y son de dominio
  público (CC0 1.0): `Contents/Resources/fondos/LICENCIA.md`.

## Lo que el programa baja aparte (no va en el .dmg)

Sólo si usás YouTube, el programa baja estas dos herramientas desde la página
oficial de cada una y las guarda junto a tu biblioteca.

- **yt-dlp**. El código es de dominio público (Unlicense); el ejecutable para
  Mac que publica el proyecto incluye partes con licencia GPL 3.0 o posterior.
  <https://github.com/yt-dlp/yt-dlp>
- **Deno**. © The Deno authors. MIT. <https://github.com/denoland/deno>

## Sólo en la interfaz nueva para Windows (no va en el .dmg)

- **Microsoft.Web.WebView2 1.0.4078.44**, para el panel web. © Microsoft
  Corporation. Licencia BSD de 3 cláusulas, con el mismo texto que la de Skia
  (abajo) y el nombre de Microsoft Corporation. El navegador no va adentro: es
  el Microsoft Edge WebView2 que ya tiene Windows.
  <https://www.nuget.org/packages/Microsoft.Web.WebView2>
- **NAudio.Wasapi 2.2.1** (con NAudio.Core), para los dispositivos de sonido y
  el volumen del programa. © Mark Heath. MIT. <https://github.com/naudio/NAudio>
- **Whisper.net 1.9.1** (con `Whisper.net.Runtime` y `Whisper.net.Runtime.Vulkan`),
  para «Seguir la canción»: reconoce la voz sin internet. © Sandro Hanea. MIT.
  Adentro va **whisper.cpp** con ggml, © The ggml authors, MIT.
  <https://github.com/sandrohanea/whisper.net>. El modelo de voz (Whisper, de
  OpenAI, MIT) no va en el instalador: se baja cuando se usa la función.
- **C#/WinRT** (`WinRT.Runtime`). © Microsoft Corporation. MIT. Código:
  <https://github.com/microsoft/CsWinRT>
- **Microsoft.Windows.SDK.NET**, las llamadas a Windows desde .NET. © Microsoft
  Corporation. Se distribuye con la licencia del SDK de Windows, no con la MIT:
  <https://aka.ms/WinSDKLicenseURL>

## Texto de la licencia MIT

Vale para las piezas marcadas «MIT», cada una con su aviso de copyright de
arriba.

Permission is hereby granted, free of charge, to any person obtaining a copy of
this software and associated documentation files (the "Software"), to deal in
the Software without restriction, including without limitation the rights to
use, copy, modify, merge, publish, distribute, sublicense, and/or sell copies
of the Software, and to permit persons to whom the Software is furnished to do
so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.

## Licencia BSD de 3 cláusulas (Skia)

Copyright (c) 2011 Google Inc. All rights reserved.

Redistribution and use in source and binary forms, with or without
modification, are permitted provided that the following conditions are met:

- Redistributions of source code must retain the above copyright notice, this
  list of conditions and the following disclaimer.
- Redistributions in binary form must reproduce the above copyright notice,
  this list of conditions and the following disclaimer in the documentation
  and/or other materials provided with the distribution.
- Neither the name of Google Inc. nor the names of its contributors may be used
  to endorse or promote products derived from this software without specific
  prior written permission.

THIS SOFTWARE IS PROVIDED BY THE COPYRIGHT HOLDERS AND CONTRIBUTORS "AS IS"
AND ANY EXPRESS OR IMPLIED WARRANTIES, INCLUDING, BUT NOT LIMITED TO, THE
IMPLIED WARRANTIES OF MERCHANTABILITY AND FITNESS FOR A PARTICULAR PURPOSE ARE
DISCLAIMED. IN NO EVENT SHALL THE COPYRIGHT OWNER OR CONTRIBUTORS BE LIABLE
FOR ANY DIRECT, INDIRECT, INCIDENTAL, SPECIAL, EXEMPLARY, OR CONSEQUENTIAL
DAMAGES (INCLUDING, BUT NOT LIMITED TO, PROCUREMENT OF SUBSTITUTE GOODS OR
SERVICES; LOSS OF USE, DATA, OR PROFITS; OR BUSINESS INTERRUPTION) HOWEVER
CAUSED AND ON ANY THEORY OF LIABILITY, WHETHER IN CONTRACT, STRICT LIABILITY,
OR TORT (INCLUDING NEGLIGENCE OR OTHERWISE) ARISING IN ANY WAY OUT OF THE USE
OF THIS SOFTWARE, EVEN IF ADVISED OF THE POSSIBILITY OF SUCH DAMAGE.

## Licencia «Old MIT» (HarfBuzz)

Permission is hereby granted, without written agreement and without license or
royalty fees, to use, copy, modify, and distribute this software and its
documentation for any purpose, provided that the above copyright notice and the
following two paragraphs appear in all copies of this software.

IN NO EVENT SHALL THE COPYRIGHT HOLDER BE LIABLE TO ANY PARTY FOR DIRECT,
INDIRECT, SPECIAL, INCIDENTAL, OR CONSEQUENTIAL DAMAGES ARISING OUT OF THE USE
OF THIS SOFTWARE AND ITS DOCUMENTATION, EVEN IF THE COPYRIGHT HOLDER HAS BEEN
ADVISED OF THE POSSIBILITY OF SUCH DAMAGE.

THE COPYRIGHT HOLDER SPECIFICALLY DISCLAIMS ANY WARRANTIES, INCLUDING, BUT NOT
LIMITED TO, THE IMPLIED WARRANTIES OF MERCHANTABILITY AND FITNESS FOR A
PARTICULAR PURPOSE. THE SOFTWARE PROVIDED HEREUNDER IS ON AN "AS IS" BASIS,
AND THE COPYRIGHT HOLDER HAS NO OBLIGATION TO PROVIDE MAINTENANCE, SUPPORT,
UPDATES, ENHANCEMENTS, OR MODIFICATIONS.
