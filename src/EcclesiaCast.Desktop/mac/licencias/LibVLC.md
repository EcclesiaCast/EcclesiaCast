# LibVLC dentro de EcclesiaCast para Mac

EcclesiaCast usa **LibVLC**, el motor de video de VLC, para los videos de
fondo, los medios y el sonido. Va dentro del programa, en
`EcclesiaCast.app/Contents/MacOS/libvlc/osx-arm64/lib`: `libvlc.dylib`,
`libvlccore.dylib` y sus complementos (`vlc/plugins`).

- **Qué versión:** VLC 3.0.24 («Vetinari»), para Mac con chip Apple, tal como
  la arma VideoLAN en el paquete `VideoLAN.LibVLC.Mac` 3.1.3.2. EcclesiaCast
  no le cambia nada.
- **Licencia:** LibVLC se distribuye con la licencia **GNU LGPL 2.1 o
  posterior** (texto completo en `LGPL-2.1.txt`). Algunos complementos de VLC
  llevan la **GNU GPL 2 o posterior** (texto completo en `GPL-2.0.txt`).
  EcclesiaCast es GPL-3.0, compatible con las dos.
- **Código fuente de VLC:** <https://code.videolan.org/videolan/vlc> (etiqueta
  `3.0.24`) y <https://download.videolan.org/pub/videolan/vlc/3.0.24/>.
- **Cómo se arma el paquete:** <https://code.videolan.org/videolan/libvlc-nuget>.
- **Código fuente de EcclesiaCast:** <https://github.com/EcclesiaCast/EcclesiaCast>.

Se puede reemplazar LibVLC por otra compilación compatible: basta con poner
otras `libvlc.dylib`, `libvlccore.dylib` y `vlc/plugins` en esa misma carpeta
y volver a firmar el programa (`codesign --force --deep --sign -`).

VLC y LibVLC son marcas y trabajo de VideoLAN y sus colaboradores
(<https://www.videolan.org>).
