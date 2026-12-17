# Pruebas de la beta de Mac en una Mac real

Armado el 17/12/2026, después de la tanda 28, con la sección 7.3 de
[plan-mac.md](plan-mac.md) puesta al día (desde entonces llegaron yt-dlp, la
actualización, las copias de Windows, las licencias y «Qué falta en Mac») y lo
que [pendientes.md](pendientes.md) pide antes de publicar la beta.

Está ordenado como **un culto entero de mentira**: se sigue de arriba abajo y
al lado de cada punto se anota **bien**, **mal** (con una foto del celular) o
**no se pudo**. Lo que la Mac todavía no tiene (punto 9) no se anota como falla.

Hace falta: la Mac con chip Apple, un proyector o TV con su cable, el celular,
un pendrive con una copia `.ecbackup` hecha en Windows 1.6 (con imágenes y
videos), un PDF de anuncios de unas 20 páginas, una presentación `.pptx`, un
video de 1080p y uno de 4K, y conexión a internet.

## 0. Antes de ir

1. En GitHub, correr `desktop-mac.yml` sobre la rama de la beta: tiene que
   terminar en verde (las pruebas en la Mac de GitHub, incluida
   `MacPdfRendererTests`) y dejar el `.dmg` y el `.zip`.
2. Para la prueba de actualización hacen falta **dos versiones publicadas**
   (por ejemplo `-mac.1` y `-mac.2`): instalar la vieja y dejar la nueva
   publicada.

## 1. Instalar y abrir (sin proyector)

1. Bajar el `.dmg` con Safari y abrirlo: se ve el programa con su ícono y la
   carpeta Aplicaciones al lado. Arrastrar el programa.
2. El primer intento lo frena macOS. Ajustes del Sistema → Privacidad y
   seguridad → «Abrir igualmente». **Sacar capturas de cada cartel** (son para
   `mac.html`).
3. El ícono se ve bien en el Dock, en Aplicaciones y en Launchpad.
4. Finder → Obtener información: dice la versión (sólo números, como `1.7.0`).
5. La primera vez sale «Acerca de» sola, una vez; después el recorrido de
   bienvenida.
6. El recorrido: detrás de la tarjeta la ventana se ve **borrosa y oscura**;
   los pasos de los menús de arriba (03, 04, 05 y 08) muestran la tarjeta
   sola; se saltean YouTube, web, imágenes de internet y otra ventana.
7. Ayuda → «Tutoriales»: las ventanas que abre un tutorial quedan a la derecha
   de la principal y el marco titila.
8. El menú de arriba: todas las filas, con sus atajos y tildes; cómo se ve
   «⌘1»; que **sí** estén «Buscar actualizaciones…» y «Buscar actualizaciones
   al abrir»; que **no** esté «Seguir la canción»; que diga «Modo de bajo
   rendimiento» (sin «PC»).
9. Con el programa abierto, abrirlo otra vez desde la terminal
   (`open -n /Applications/EcclesiaCast.app`): trae al frente el primero, o
   avisa que ya está abierto.

## 2. Licencias y «Qué falta en Mac»

1. Ayuda → «Qué falta en Mac»: dice la versión que tenés, los dos grupos
   («Cosas que la Mac todavía no hace» y «Lo que llegó a Windows en la 1.6»)
   y se lee entero, con scroll si hace falta. Los signos (🌐 🖼 ▶ 📡) se ven.
2. Leerla con el programa abierto al lado: nada de lo que dice que falta
   aparece en la ventana, y nada que aparece figura como que falta.
3. «Acerca de EcclesiaCast» → «Licencias de terceros»: abre la lista, sin
   asteriscos ni signos raros; se puede seleccionar y copiar texto.
4. En Finder, clic derecho en el programa → «Mostrar contenido del paquete» →
   `Contents/Resources/licencias`: están `EcclesiaCast-GPL-3.0.txt`,
   `THIRD-PARTY-NOTICES.md`, `LibVLC.md`, `LGPL-2.1.txt`, `GPL-2.0.txt`,
   `Apache-2.0.txt`, `SkiaSharp-HarfBuzz-avisos.txt` y `dotnet-avisos.txt`.
   En `Contents/Resources/bibles` está `LICENCIAS.md` y en `fondos`,
   `LICENCIA.md`.

## 3. Pasar la biblioteca desde Windows

1. Archivo → «Restaurar desde una copia…» con la copia `.ecbackup` de
   Windows 1.6 del pendrive: dice cuántos archivos trae, avisa que reemplaza
   todo, y el programa se cierra y se vuelve a abrir solo.
2. Las canciones, Biblias y playlists están. Las imágenes y videos de la copia
   se ven en sus pestañas y se proyectan (quedaron en la carpeta `medios`).
3. Si algún medio de la PC no venía en la copia: «Buscar archivos que
   faltan…» lo cuenta (aunque tenga una ruta `C:\…`) y, eligiendo una carpeta
   donde estén, los encuentra por el nombre.
4. Archivo → «Guardar una copia de la biblioteca…»: guarda el `.ecbackup` y
   dice dónde quedó y cuánto pesa (en Mac guarda sólo la biblioteca, sin los
   archivos: es lo esperado).

## 4. Preparar el culto (sin proyector)

1. Canciones: «➕ Agregar → Buscar en internet…» por nombre o número de himno;
   «Traer de otro programa…» con ProPresenter (la Mac pide permiso para
   Documentos: aceptar) y con archivos de Holyrics.
2. Biblia: buscar «juan 3 16»; ⌘ + clic suma una segunda versión.
3. Playlist: arrastrar canciones, versículos y medios; cambiar el orden
   arrastrando; ⌘ + borrar saca la fila elegida.
4. Diapositivas: arrastrar para cambiar el orden; buscar en la letra con ⌘G y
   ⇧⌘G; ⇧⌘Z rehace; ⌘ + rueda cambia el tamaño.
5. Medios: soltar imágenes y videos **desde el Finder** sobre la barra (se
   marca el borde) y audios sobre la lista de Música; ⌘ + borrar quita una
   tarjeta y un audio; ⌘ + rueda cambia el tamaño de las tarjetas.
6. **PDF:** el de 20 páginas, uno con una página acostada y uno con fotos.
   Pregunta en qué pestaña van; entra cada página como imagen, nítida,
   derecha y con los colores de Vista Previa. Anotar cuánto tarda el de 20
   páginas y que la ventana no se congele. Clic derecho en una página →
   «Volver a importar en alta calidad…». Un PDF con contraseña: avisa que hay
   que guardarlo sin ella. Un PDF con un cuadro de texto **escrito encima en
   Vista Previa**: el texto sale en la imagen.
7. **PowerPoint:** soltar la `.pptx`: avisa enseguida que hay que pasarla a
   PDF.
8. **YouTube (yt-dlp):** pegar el link de un video con 🔗: la primera vez baja
   las herramientas solo (yt-dlp y Deno) y después el video, que se proyecta.
   «Descargar para uso local» y 💾 en una tarjeta de YouTube. En la pestaña
   Música, sumar el sonido de un video de YouTube y que suene. Anotar cuánto
   tardó la primera vez.
9. Temas y diseñador de canciones: mover la caja con las flechas; con ⌘ va de
   a poco. Diseñador del escenario: ⌘ + borrar quita un recuadro.
10. Mirar con los ojos: los signos de los botones (🗑 ✏ 🎵 📖 🎞 y los demás)
    salen de un solo color, no como emoji de Apple; la letra de la interfaz se
    lee bien; las ayudas aparecen y se quedan mientras el mouse está encima.

## 5. Conectar el proyector

1. Como pantalla separada (extendido): la salida tapa la barra de menú y el
   Dock de esa pantalla; no se va al cambiar de escritorio (Spaces).
2. En espejo: la salida tapa al operador y Esc vuelve.
3. Desenchufar y volver a enchufar con la salida prendida: se apaga prolijo y
   avisa; al volver, se puede proyectar de nuevo.
4. Pantalla Retina de la Mac junto a un proyector común: la letra del
   proyector sale del tamaño correcto.
5. La lista de pantallas: muestra el proyector y «sólo la transmisión»; **no**
   tiene «En una ventana» (todavía no está en Mac). La ayuda del selector
   todavía la nombra: anotarlo sólo si confunde.

## 6. El culto (unas dos horas, con la Mac enchufada)

1. F1 a F4 con y sin Fn; ⌘1 a ⌘4 (Black, Clear, Logo, Sin fondo). Que ⌘1 o ⌘K
   no se hagan dos veces.
2. Video de fondo de 1080p y de 4K: anda suave y el procesador no se dispara
   (Monitor de Actividad).
3. Sonido por HDMI. El volumen de debajo del LIVE con un video y la música de
   la pestaña Música sonando a la vez: los dos bajan parejo.
4. Con otro programa adelante (un navegador) la salida no se frena.
5. Dejar la Mac sin tocar más de lo que tarda en apagar la pantalla: no se
   duerme mientras la salida está prendida.
6. El celular: la primera vez la Mac pregunta si deja recibir conexiones
   («Permitir»); con el firewall prendido, el celular entra con el código o
   con el nombre de la Mac. La salida para OBS en otra computadora.

## 7. Actualizar

1. Con la versión vieja abierta: Ayuda → «Buscar actualizaciones…» encuentra
   la nueva y la baja.
2. Con la salida prendida no se abre nada solo: aparece «⬆ Versión nueva» y
   espera.
3. Instalarla: el programa se cierra, se reemplaza y se vuelve a abrir solo,
   **sin** volver a pedir «Abrir igualmente». Ayuda → «Acerca de» dice la
   versión nueva y la biblioteca está intacta.
4. Si se cierra el programa con una versión bajada y sin instalar: al volver
   a abrirlo ya es la nueva.

## 8. Cerrar

1. Con la ventana minimizada, un clic en el ícono del Dock la vuelve a mostrar.
2. ⌘Q y «Salir» del Dock preguntan como la ✕ de la ventana.
3. Apagar la Mac con el programa abierto: no frena el apagado ni pregunta.

## 9. Lo que no se prueba porque todavía no está en la Mac

No se anota como falla (es lo que dice Ayuda → «Qué falta en Mac»):
PowerPoint sin pasar a PDF, el panel web y 🖼 Imágenes, capturar otra
ventana, la salida «En una ventana», YouTube directo y el botón ▶ YouTube,
buscar canciones por una frase, Spotify y las teclas multimedia, seguir la
canción, el corrector, y lo que llegó a Windows en la 1.6 (sermones, la
Biblia en su sección, multivista, ver antes de proyectar, atajos propios, las
opciones nuevas de la cuenta regresiva, de la transmisión y de las placas,
brillo y transiciones nuevas, fondo de color, restaurar en parte y guardar con
archivos, la barra de arriba compacta).
