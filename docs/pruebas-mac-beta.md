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
   `Apache-2.0.txt`, `SkiaSharp-HarfBuzz-avisos.txt`, `dotnet-avisos.txt`,
   `Ortografia.md` y `Hunspell.txt`.
   En `Contents/Resources/bibles` está `LICENCIAS.md` y en `fondos`,
   `LICENCIA.md`.

## 3. Pasar la biblioteca desde Windows

Desde la tanda 28o las copias son como en Windows: las mismas ventanas, con
las mismas palabras. Conviene que la copia del pendrive tenga algún nombre con
acento («Canción de entrada.mp4») y que en la PC haya quedado algún medio fuera
de la copia.

1. Archivo → «Restaurar desde una copia…» con la copia `.ecbackup` de
   Windows 1.6 del pendrive (el diálogo es el de la Mac, se elige el archivo
   sin escribir rutas). Se abre «Restaurar desde una copia»: dice qué tiene
   (canciones, sermones, Biblias, temas, medios, playlists y cuántos archivos
   trae), con una casilla por cada cosa y por cada pestaña de medios, «Todo» y
   «Nada», y «Sumar…» elegido. Elegir «Reemplazar lo que tengo por lo de la
   copia» con todo marcado → «Seguir»: pregunta «Reemplazar todo», aparece la
   barra «Copiando las imágenes, los videos y la música…» con el porcentaje, y
   el programa se cierra y se vuelve a abrir solo.
2. Las canciones, Biblias y playlists están. Las imágenes y videos de la copia
   se ven en sus pestañas y se proyectan (quedaron en la carpeta `medios`),
   también el del nombre con acento.
3. Si algún medio de la PC no venía en la copia: al volver a abrir, con la
   ventana ya abierta y antes de cualquier otro aviso (en Windows sale antes de
   abrir la ventana), pregunta **una sola vez** «Faltan archivos de la copia» con
   hasta tres nombres (sólo el nombre, no la ruta `C:\…`); ningún otro cartel
   sale encima mientras pregunta. «Ahora no» lo deja para después. Archivo →
   «Buscar archivos que faltan…» lo vuelve a contar y, eligiendo una carpeta
   donde estén (un pendrive), los encuentra por el nombre, aunque el acento se
   haya escrito distinto. Los medios aparecen sin cerrar el programa.
4. **Sumar:** restaurar otra vez la misma copia con «Sumar lo de la copia a lo
   que ya tengo». Sale «Ya tenés cosas con el mismo nombre»: arriba cuántas y
   cuántas son iguales; empieza mostrando «Sólo las distintas». Probar el
   filtro por tipo, el de iguales/distintas y «Buscar por nombre…»; los botones
   «Con…» cambian sólo las que se ven, y el renglón de abajo cuenta todas. En
   un medio se ven las dos imágenes (lo que tenés y lo de la copia) con fecha y
   tamaño. Elegir en uno «Reemplazar lo que tengo» y en otro «Traer como copia»
   → «Sumar a la biblioteca» → barra → se reinicia: lo de antes sigue, lo nuevo
   está, el reemplazado ocupa el mismo lugar en las playlists y el traído como
   copia dice «(copia)». Sumar **otra vez la misma copia**: ahora todo sale
   «igual» y elegido «No traer»; después no hay nada repetido, salvo las
   playlists, que vuelven con «(copia)» (en Windows pasa lo mismo).
5. **Reemplazar en parte:** restaurar marcando sólo «Canciones» y «Reemplazar»:
   pregunta «Restaurar parte de la copia» con la lista «• Canciones». Después
   las canciones son las de la copia y los sermones, Biblias y medios quedaron
   como estaban.
6. **Cancelar no rompe nada:** restaurar una copia grande (con videos) y apretar
   «Cancelar» en la barra a la mitad, y otra vez cerrando la ventana con el
   botón rojo: dice «Cancelando…», se cierra sola, el programa no se reinicia y
   la biblioteca y la carpeta `medios` quedan como estaban.
7. Archivo → «Guardar una copia de la biblioteca…»: la ventana lista los
   archivos por pestaña (Fondos, Logos, Música, Fondos de los temas…) con
   cuántos son y cuánto pesan, y suma el total abajo; si hay medios que no
   están, lo avisa en amarillo. Desmarcar una pestaña → «Guardar la copia…» →
   elegir dónde (diálogo de la Mac) → barra «Guardando la biblioteca y sus
   archivos…» → aviso «Copia guardada» con el lugar y el tamaño. Probar
   «Cancelar» en la barra: no queda ningún archivo a medias.
8. **De vuelta a Windows:** antes de guardar la copia en la Mac, poner en la
   biblioteca una imagen cuyo nombre tenga un signo que Windows no acepta
   («¿Quién es?.jpg»). Llevar esa copia a la PC y
   restaurarla en Windows («Sumar»): vienen las imágenes y videos de la Mac (a la
   carpeta `medios`; la de los signos llega como «¿Quién es_.jpg» y se ve), los
   nombres con acento se reconocen como iguales a los de la PC, y lo que no
   viajó aparece en «Buscar archivos que faltan…». Restaurarla también con
   «Reemplazar» y todo marcado en otra PC (o en una carpeta de datos aparte):
   canciones, sermones con su diseño y versículos, temas con su fondo, placas,
   cuenta regresiva y playlists quedan como en la Mac.

## 4. Preparar el culto (sin proyector)

1. Canciones: «➕ Agregar → Buscar en internet…» por nombre o número de himno;
   «Traer de otro programa…» con ProPresenter (la Mac pide permiso para
   Documentos: aceptar) y con archivos de Holyrics.
2. Biblia: buscar «juan 3 16»; ⌘ + clic suma una segunda versión.
   **La Biblia en su propia sección** (Ver → «La Biblia en su propia sección…», viene
   tildada): con la pestaña Biblia la columna de la izquierda se ensancha y el centro lee el
   capítulo, una fila por versículo, con el nombre de cada versión arriba y las dos lado a
   lado si hay dos. Un clic proyecta (con «Ver antes de proyectar», marca); destildarla
   vuelve a las tarjetas y al ancho de antes. Con la sección, la playlist se pliega sola (como en
   Windows, no es falla): abrirla a mano y comprobar que, al volver a la Biblia, sigue abierta.
   Con la lectura y un menú de clic derecho abierto, ↑ y ↓ se mueven por el menú, no por los
   versículos. Ver → «Libros de la Biblia con colores (en la
   lista)»: cada libro de la lista lleva su barra y su fondo del color del grupo, como las
   fichas de la grilla; destildado, vuelven a ser blancos sobre fondo liso. Al cerrar y abrir
   el programa quedan como se dejaron.
   **Tarjetas ⇄ lectura:** sobre los versículos, el botón dice «📖 Lectura ⇄» (con la
   lectura puesta) o «▦ Tarjetas ⇄»; al tocarlo pasa al otro modo y vuelve. Con la lectura
   abierta y una caja sin el cursor, ↑ y ↓ pasan de versículo como ← y →, y no hacen nada
   con ⇧ o ⌘ apretados; con las tarjetas, ↑ y ↓ no pasan nada. Con el cursor en la caja de
   la cita o en una lista, ↑ y ↓ son de esa caja o lista. Ver → «Ocultar la grilla de
   Versículos con la lectura abierta», con la Biblia en grilla: queda sólo la grilla de
   capítulos, a todo el ancho; con las tarjetas, la grilla de versículos vuelve.
3. Playlist: arrastrar canciones, versículos y medios; cambiar el orden
   arrastrando; ⌘ + borrar saca la fila elegida.
4. Diapositivas: arrastrar para cambiar el orden; buscar en la letra con ⌘G y
   ⇧⌘G; ⇧⌘Z rehace; ⌘ + rueda cambia el tamaño.
5. Medios: soltar imágenes y videos **desde el Finder** sobre la barra (se
   marca el borde) y audios sobre la lista de Música; ⌘ + borrar quita una
   tarjeta y un audio; ⌘ + rueda cambia el tamaño de las tarjetas. Arrastrar
   el borde derecho de las pestañas: se ensanchan y afinan sin saltos; al
   cerrar y abrir queda igual; doble clic vuelve al ancho de siempre.
6. **PDF:** el de 20 páginas, uno con una página acostada y uno con fotos.
   Pregunta en qué pestaña van; entra cada página como imagen, nítida,
   derecha y con los colores de Vista Previa. Anotar cuánto tarda el de 20
   páginas y que la ventana no se congele. Clic derecho en una página →
   «Volver a importar en alta calidad…». Un PDF con contraseña: avisa que hay
   que guardarlo sin ella. Un PDF con un cuadro de texto **escrito encima en
   Vista Previa**: el texto sale en la imagen.
7. **PowerPoint:** soltar la `.pptx` en los medios: avisa enseguida que hay
   que pasarla a PDF. Canciones → «Importar canciones desde PowerPoint…»: abre
   la ventana en PowerPoint; elegir dos o tres `.pptx` con letras (una hecha en
   Keynote y exportada a PowerPoint, si hay): una canción por archivo, el 👁
   muestra las diapositivas y «Importar» las deja en la lista. Un `.ppt` viejo
   dice que hay que guardarlo como `.pptx`.
8. **YouTube (yt-dlp):** pegar el link de un video con 🔗: la primera vez baja
   las herramientas solo (yt-dlp y Deno) y después el video, que se proyecta.
   «Descargar para uso local» y 💾 en una tarjeta de YouTube. En la pestaña
   Música, sumar el sonido de un video de YouTube y que suene. Anotar cuánto
   tardó la primera vez.
9. **Ver antes de proyectar:** prenderlo abajo de las diapositivas (y, en
   otra vuelta, desde Proyección): si PREVIEW está escondido o mostrando el
   escenario, pregunta. Un clic en una diapositiva y en un versículo sólo lo
   muestra en PREVIEW; doble clic o Enter lo proyecta (Enter apretado no sigue
   pasando). Un fondo y un video de la barra: esperan en PREVIEW con su nombre
   y una ✕; doble clic o proyectar la diapositiva los pone. Las flechas siguen
   pasando lo que está en pantalla. Al cerrar y abrir queda como estaba.
10. Temas y diseñador de canciones: mover la caja con las flechas; con ⌘ va de
   a poco. Diseñador del escenario: ⌘ + borrar quita un recuadro.
11. Mirar con los ojos: los signos de los botones (🗑 ✏ 🎵 📖 🎞 y los demás)
    salen de un solo color, no como emoji de Apple; la letra de la interfaz se
    lee bien; las ayudas aparecen y se quedan mientras el mouse está encima.
11. **Atajos propios** (Ajustes → Atajos): darle ⌘B al cronómetro y F6 (con y
    sin fn) a «Sumar 30 segundos». Probar ⌘1, ⌘Q, ⌘W, ⌘H, ⇧⌘4 y ⌘F5: ninguna
    se puede elegir, el programa dice por qué y **no** se cierra, no se esconde
    ni se pone en negro (⇧⌘4 y ⌘F5 pueden hacer lo de macOS: ⌘F5 otra vez apaga
    VoiceOver). Esc cancela la elección sin cerrar Ajustes.
12. Con Ajustes cerrado: ⌘B arranca el cronómetro. **Mantenerla apretada** tres
    segundos lo cambia una sola vez. Con ⌘ siempre apretada, tocar B tres veces
    seguidas lo cambia **tres** veces. Lo mismo con F6 mantenida y tocada.
    Escribiendo en una caja de texto, ⌘B también funciona y no escribe nada.
13. Si en Windows había un atajo Ctrl+1: en la Mac se ve «⌘1 (no en Mac)», y
    ⌘1 sigue siendo Black.
14. **Fondo de color:** en una canción, «🖼 Fondo → Color o degradé…», elegir un
    degradé «En diagonal» y proyectarla: se ve como en Windows. «Otro color…»
    abre el selector y lo elegido queda marcado. Al pasar a «Degradé» los
    botones de abajo siguen a la vista.
15. **Pixabay:** dejar el mouse quieto sobre un video: a los pocos segundos se
    mueve dentro de la tarjeta, sin sonido y con los colores bien. Barrer el
    mouse por muchas tarjetas, buscar otra cosa y cerrar la ventana con uno
    andando: nada se traba ni se cierra.
16. **Comentarios:** Ayuda → «Enviar comentarios…» abre enseguida. Al mirar el
    resumen de uso, en uno o dos segundos dice el procesador, la memoria, la
    placa de video y las pantallas. Anotar si alguno dice «no se pudo saber».
17. **Sermones (tanda 28f):** al lado de «Canciones» y «Biblia» hay una pestaña
    «Sermones» (con el panel angosto las tres siguen a la vista o la última baja
    de renglón). Con ella elegida, el título dice SERMONES, el botón de arriba es
    «➕ Nuevo» y la lista muestra sólo sermones; si no hay, dice «Todavía no hay
    sermones.» con un botón. «➕ Nuevo» (y Edición → «Nueva presentación o
    sermón…») pide un nombre y abre el editor con una diapositiva de título. Buscar
    por una palabra filtra sólo los sermones. Clic derecho sobre uno: «Editar
    diapositivas», «Cambiar el nombre…», «Diseño del sermón…», «Retocar el diseño
    del sermón…», «Agregar a la playlist», «Duplicar» y «Eliminar». Arrastrar un
    sermón a la playlist y proyectarlo con doble clic. «Editar diapositivas»
    abre el diseñador de sermones (punto 25). **Anotar**
    si la pestaña Sermones baja de renglón con el panel ancho normal, o si alguna
    de las tres se corta.
18. **Estilos de la transmisión (tanda 28g):** Transmisión → «Estilos de la transmisión…». Hay
    cuatro capas arriba (Biblia, Canciones, Sermones, Anuncios) y, debajo, «Formato» y
    «Transiciones». En «Sermones» cambiar el tamaño de la letra, «Guardar», volver a abrir:
    quedó. Con la transmisión prendida, «Ver en el navegador» abre la página de esa capa y,
    después de «Guardar», muestra el cambio. En «Transiciones»: tocar «Elegante» y mirar que la
    entrada diga «Subir» y que sólo esa plantilla quede marcada; cambiar un efecto la desmarca;
    «Corte (sin movimiento)» apaga los segundos de su fila. Sólo en «Anuncios» aparecen los
    tiempos de imágenes, videos y aviso al pie. «Volver a los de fábrica» con «Transiciones»
    abierta deja las de fábrica y no toca el formato. «Guardar» y, en OBS o vMix, mirar una
    canción: entra y se va como se eligió. **No está** «Ver cómo queda» (no hay vista previa
    adentro del programa en Mac): no es falla. **Anotar** si algún número se ve cortado o si
    las listas de efecto se abren mal. Tampoco es falla (pasa igual en Windows): con «Elegante»
    el cambio se ve 0,4 (es 0,45) y, si después se toca otro tiempo de esa capa, queda en 0,4 y
    la plantilla se desmarca. **Con Windows:** pasar a la Mac una copia de la biblioteca con
    estilos y transiciones guardados en Windows (con Sermones cambiado) y mirar que se vean
    iguales; al revés, lo guardado en la Mac abre igual en Windows.
19. **Multivista (tanda 28h):** Ver → «Multivista (público y escenario)…» (primera fila) y el
    botón ⧉ junto a LIVE · PREVIEW · ESCENARIO (y junto a «Siguiente» · «Escenario» con los
    recuadros separados) abren una ventana: el público grande a la izquierda y el escenario
    arriba a la derecha; abajo a la derecha no hay nada (la transmisión no está: no es falla).
    Proyectar una canción, un versículo, un video de fondo y la cuenta regresiva: la ventana
    sigue lo mismo que el LIVE, sin tirones y sin que el procesador suba más que con ella
    cerrada (Monitor de Actividad). Cambiar el diseño del escenario (▾ Escenario): la ventana lo
    cambia. Apretar ⧉ otra vez no abre una segunda: trae la que está. Agrandarla, llevarla a otra
    pantalla y cerrarla: al volver a abrirla queda en el mismo lugar y tamaño; con el monitor
    desenchufado se abre centrada. Maximizarla, cerrarla y abrirla: vuelve maximizada y, al
    sacarla de ahí, al tamaño de antes. Achicarla hasta que quede baja y ancha: el escenario usa
    todo el alto de la derecha (no queda a la mitad). Con Ajustes abierto y adelante, Ver →
    Multivista desde la barra de menú y después cerrar Ajustes: la Multivista sigue abierta;
    cerrar la ventana principal sí la cierra. **Con Windows:** una biblioteca traída de Windows
    que tenía la Multivista en un segundo monitor tiene que abrirla centrada en la Mac, nunca
    fuera de la pantalla. Abrirla **no** debe prender el servidor de OBS ni cambiar la
    salida. **Anotar** si algo se corta con la ventana chica (mínimo 520 × 300) o si el
    escenario se ve distinto al de la pantalla de escenario real.
20. **Barra de arriba y alto de LIVE/PREVIEW (tanda 28i):** Ver → «Achicar la barra de arriba»
    (o el botoncito ▴ a la izquierda de la barra): Black, Clear, Logo, Temas, Escenario, la
    salida y «Poner en vivo» quedan más chicos, sin el título; todos se siguen pudiendo tocar y
    el botón pasa a ▾. Cerrar y abrir el programa: sigue achicada. Con «Separar el PREVIEW del
    LIVE», arrastrar el divisor entre los dos recuadros, y con cualquiera de las dos vistas el de
    abajo (entre la vista y las pestañas): el recuadro cambia de alto y la imagen se achica para
    entrar sin salirse; al reabrir el programa quedan igual. «Volver al diseño original» deja todo
    como venía. **Con Windows:** copiar la biblioteca de uno al otro: ambas cosas deben verse igual.
    **Anotar** si algún botón de la barra finita queda cortado o no responde.
    **Biblioteca de una pantalla más alta:** en Windows, con la ventana maximizada en un monitor
    grande, alargar mucho LIVE y PREVIEW; abrir esa biblioteca en la Mac: los recuadros tienen que
    verse más bajos, con las pestañas de abajo (Texto rápido, etc.) enteras y a la vista, y al
    agrandar la ventana tienen que crecer hasta lo elegido. **Con un video sonando** y un recuadro
    acortado: **anotar** si la imagen queda demasiado chica (en Mac los controles del video ocupan
    más alto que en Windows). Con la barra achicada y una versión nueva avisada, «⬆ Versión nueva»
    tiene que verse entero. En el menú de arriba de la Mac, Ver → «Achicar la barra de arriba»
    tiene que mostrar el tilde cuando está achicada.
21. **Brillo, carrusel y transiciones de la letra (tanda 28j)**, con el proyector conectado y
    mirando a la vez el proyector y el LIVE:
    - **Brillo:** poner un fondo de «Fondos» y, abajo de Medios, bajar «Brillo» a −50: el fondo se
      oscurece en el proyector, en LIVE, en PREVIEW y en la Multivista, y la letra **no** se
      oscurece. Subirlo a +50: se aclara. Probarlo con una imagen y con un video de 1080p y de 4K
      (el video tiene que seguir igual de suave). Poner otro fondo de la misma pestaña: sale con
      el mismo brillo; uno de otra pestaña, con el suyo. ✕ lo vuelve a 0. Cerrar y abrir el
      programa: el brillo de la pestaña sigue.
    - **Configurar una pestaña** (clic derecho → «Configurar…»): la ventana ancha de dos columnas,
      como en Windows. Cambiar ahí el brillo, «Animación entre uno y otro» y «La animación dura»;
      «Guardar» y volver a abrir: quedó lo elegido. Con «Ninguna (corte)» la duración se apaga.
    - **Carrusel:** en la pestaña «Carrusel» (▶ al lado del nombre), con tres o cuatro imágenes
      y un video, probar cada animación (Fundido, Deslizar, Acercar suave) con 0,5 s y con 2 s.
      **Anotar** si alguna da saltos o tirones, sobre todo entre una imagen y un video de 1080p,
      y de 4K, y si el procesador se dispara durante el paso (Monitor de Actividad). Elegir otro
      medio a mano en medio de un paso: la animación se corta enseguida, sin quedar a medias.
      Con «bajo rendimiento» prendido los pasos son cortes.
    - **Letra:** en Temas → Transición, darle a un tema una entrada «Hacia arriba (entra por
      abajo)» de 1 s, entre diapositivas «Fundido» y una salida «Se achica (zoom)» de 1 s (con
      «▶ Ver ejemplo» se ven las tres en la vista previa). Proyectar la primera diapositiva (sube), pasar a la segunda
      (funde), Clear (se achica y se va) y volver (sube). Lo mismo con Logo. **Anotar** si algo
      parpadea o salta al final de un movimiento. Con «bajo rendimiento» la letra corta en el
      proyector y en el LIVE.
    - **Cortes a mitad de camino:** con transiciones de 1 s, pasar varias diapositivas seguidas
      bien rápido, y apretar Black y Clear en medio de un movimiento: al terminar no tiene que
      quedar letra vieja a medio ir ni corrida de lugar. Apagar la salida (o cerrar el programa)
      en medio de un fundido de la letra y de un paso del carrusel: no tiene que aparecer ningún
      aviso de error, y al volver a prender la salida se ve bien.
22. **Miniaturas, escenario y controles del video (tanda 28k):**
    - **Tarjetas de diapositivas:** con una canción con fondo, las tarjetas se ven con el fondo del
      tema (o el que tenga), la letra del mismo tamaño que en pantalla y, en un sermón, la tarjeta
      y la barra. Bajar el «Brillo» de la pestaña de Medios a −40 y subirlo a +40: el fondo de las
      tarjetas se oscurece y se aclara, la letra no. Pasar el mouse y recorrerlas con Tab: se
      marcan. Arrastrar una diapositiva sigue andando. Una canción con color o degradado propio
      (el botón del fondo propio, arriba de las diapositivas): las tarjetas lo muestran. Abrir un capítulo largo
      (Salmos 119): la ventana no se traba y las tarjetas se completan enseguida. **Anotar** si se
      ven distintas de Windows (la letra de la Mac puede salir apenas más gruesa).
    - **Sermón en pantalla:** proyectar un sermón con un diseño que tenga tarjeta y barra (o raya
      debajo): en el proyector, LIVE y PREVIEW se ven igual que en su tarjeta.
    - **Escenario:** en el diseñador (Escenario → Diseñar…) elegir una caja y probar «Borde» (ancho,
      color, «a todas») y «Relleno» (liso, transparencia, degradado); se ve en el diseñador y en
      la pantalla de escenario. Poner letra y relleno del mismo color: aparece el aviso y su botón
      lo arregla.
    - **LIVE con un video sonando** y el recuadro en su mínimo (150): la imagen tiene que verse tan
      alta como en Windows (unos 60 píxeles), con los controles en dos filas. El botón ▾ esconde el
      volumen y baja los botones a la fila del avance; ▸ lo vuelve. Pasar a una letra o a la
      Biblia: los controles siguen ahí, apagados, el recuadro no cambia de alto y el volumen se
      sigue moviendo (con música sonando, cambia). Achicar la ventana: el «%» del volumen se
      esconde antes de que la barra desaparezca. **Anotar** si algo queda cortado.
    - **Estilos de la transmisión → Transiciones → «Elegante»:** los segundos muestran 0,45 y
      siguen en 0,45 después de tocar otro campo y guardar (también en Windows).
23. **Cuenta regresiva (tanda 28l):** Proyección → «Cuenta regresiva…» (o «⚙ Abrir la ventana…» de la
    pestaña «Cuenta regresiva» de las herramientas).
    - **La ventana:** a la derecha se ve cómo queda (cinco minutos quietos) y cambia al escribir el
      texto de arriba, al tocar un estilo listo (Clásico, Grande, Elegante, Moderno, Neón, Sobrio) y al
      cambiar la letra o el color (el cuadrado de color abre el selector). Cada letra de las listas
      se ve en la vista previa; **anotar** si alguna de Windows (Bahnschrift, Georgia, Consolas) sale
      cambiada en la Mac, que no las tiene todas.
    - **Las cifras no bailan:** empezar una cuenta de 1 minuto con «Grande» (en la Mac va con
      Helvetica Neue, porque no tiene Bahnschrift), otra con «Neón» (Consolas pasa a Menlo) y otra
      con «Clásico». Mirar el número en el proyector los últimos 20 segundos: no se tiene que correr
      de costado al cambiar cada segundo (sobre todo al pasar por los 1, como 0:11 o 0:01).
      «Elegante» usa Georgia, que la Mac sí tiene: se tiene que ver igual que en Windows.
      **Anotar** cuál se mueve.
    - **En el proyector, LIVE y PREVIEW:** empezar una cuenta con «Moderno» (caja oscura y letra
      en mayúsculas) y con «Elegante» (número fino): se ve igual en el proyector, en LIVE, en
      PREVIEW, en la multivista y en el escenario. En la pestaña «Cuenta regresiva» de las
      herramientas, la lista «Estilo» elige el estilo con el que arranca la cuenta que se empiece
      desde ahí (los botones «5 min», «10 min»…).
    - **Al llegar a cero:** probar con una cuenta de 1 minuto: «Poner el logo», «Ir a negro», «Poner un
      video» (elegir uno con «Elegir…»), «Poner un fondo» y «Poner un anuncio». Al llegar a cero la
      cuenta se va y sale lo elegido, una sola vez. Sumar 30 segundos antes del cero: sale al
      llegar al cero nuevo. «Poner un video» sin elegir uno abre la lista sola; cerrarla sin elegir no
      deja nada puesto.
    - **Dónde sale:** «Sólo en la transmisión» no la muestra en el proyector (pero sí en OBS o
      vMix); «En la pantalla principal y en la transmisión» la muestra en las dos. La casilla
      «En la transmisión, también con el fondo» sólo se puede tocar si sale en la transmisión.
    - **Fondo:** «El logo» pone el logo atrás; «Uno de la biblioteca» abre la lista, y la imagen o el
      video elegido se ve atrás en la vista previa. Si se cierra la lista sin elegir, vuelve a «El
      fondo que esté puesto».
    - **Cambiar sin reiniciar:** con una cuenta corriendo, abrir la ventana, cambiar el texto y el
      estilo y apretar «Cambiar sin reiniciar»: el tiempo sigue donde estaba (no vuelve a empezar) y
      lo nuevo se ve enseguida. Con la cuenta en pausa, sigue en pausa.
    - **Anotar** cualquier cosa que se vea distinta de Windows en la ventana o en la pantalla.
24. **Placas de nombre (tanda 28m):** herramientas de texto → «Placas». Con el proyector conectado:
    - **Los ocho diseños:** en «Estilo» elegir cada uno (Foto y degradé, Bloques, Tarjeta con foto,
      Evento, Mensaje de hoy, Canción, Redes con QR, Elegante), escribir un nombre y un cargo y
      «Mostrar». Se ve igual en el proyector, en LIVE y en la multivista, con la letra de la
      diapositiva escondida mientras la placa está y de vuelta al «Quitar» (probar también «Quitar»
      enseguida de «Mostrar», mientras la placa todavía entra: la letra tiene que volver igual).
      Mirar con ojo que las letras entren en sus cajas: Georgia viene con la Mac; Segoe UI no, y en
      su lugar se ve Selawik, parecida, así que una línea larga puede medir un poco distinto.
    - **Foto o ícono:** con una imagen (🖼 «Elegir…») el diseño la lleva en su cuadrado o círculo;
      sin imagen, la figura o el ícono del estilo (libro, nota, cruz…).
    - **Etiqueta y QR:** con «Tarjeta con foto», «Mensaje de hoy» y «Redes con QR» aparece
      «Etiqueta» y sale como línea chica (vacía, la del estilo); con «Redes con QR» aparece «Enlace QR».
      Escribir una dirección y probar el código con el celular: abre esa dirección.
    - **Sólo en la transmisión:** marcar «Esta placa sólo en la transmisión» y «Mostrar»: el proyector
      no la muestra (LIVE tampoco); con la transmisión (OBS o vMix) abierta, sí. «Todas sólo en la
      transmisión» lo hace con cualquier placa y apaga la otra casilla; al desmarcarla, una placa que
      está en pantalla vuelve a verse.
    - **Guardadas:** «Guardar» la deja en la lista (la nueva, arriba). ✏ la carga arriba (aparece
      «Editando…»); «Guardar» la cambia donde estaba. «Limpiar» vacía los campos y no toca las
      guardadas. Arrastrar una placa sobre otra la pone en su lugar (y un clic o un arrastre corto no
      la muestran: sólo el doble clic); clic derecho → Mostrar, Editar, Subir, Bajar. **Probar
      también Control+clic** sobre una placa: en la Mac es el clic derecho; anotar si el menú no
      aparece (pasaría lo mismo en las demás listas). Cerrar y abrir el programa: el orden se mantiene.
    - **«Diseñar…»:** con un diseño listo elegido aparecen Diseño, Tamaño, 2.º y 3.er color, Ícono,
      Etiqueta, círculo, adornos y 2.ª letra; con «Clásica», las de la franja. El «Tamaño» agranda
      toda la placa desde su esquina; la vista previa de la ventana se mueve con lo que se toca. Con
      «Tamaño» 200 y un nombre largo, el nombre pasa a otra línea y la placa no se sale de la pantalla
      (a la izquierda, al centro y a la derecha).
    - **Placa con video (tanda 28p):** con un video corto en «Elegir…», «Mostrar»: el video se ve al
      lado del nombre, **sin sonido y en bucle**, en el proyector y en el LIVE, con un **video de fondo**
      andando que no se corta ni se traba. Probarlo a la izquierda y a la derecha (◧ / ◨), con un video
      parado (de celular) y un MOV o HEVC de iPhone. Sacar la placa y volver a ponerla; cambiarla por
      una con foto. Apagar y prender la salida con la placa puesta. La página de la transmisión también
      pasa el video.
    - **Anotar** cualquier diferencia con Windows en los ocho diseños.
25. **Diseñador de sermones (tanda 28n):** pestaña «Sermones», un sermón abierto, el proyector conectado.
    - **Formatos:** «➕ Diapositiva» (arriba de las diapositivas) abre el menú de formatos (Título,
      Título y texto, Título y puntos, Título, puntos y texto, Versículos de la Biblia, En blanco) y
      agrega la elegida al final, ya con el diseño del sermón («Versículos de la Biblia…», con una
      Biblia instalada, pregunta el pasaje; sin Biblia, hace uno para escribir a mano). En
      una canción, el mismo botón abre el cuadro para escribir, como siempre. En el proyector, el
      título de una diapositiva de puntos lleva su raya o su cuadro de color, como en Windows.
    - **El diseñador** (clic derecho → «Editar diapositivas»): el título dice «Sermón: …»;
      «➕ Nueva diapositiva» ofrece los mismos formatos, con «Versículos de la Biblia…» (pregunta el
      pasaje y arma las diapositivas); «En blanco» abre para escribir y los demás no.
      **Versículos (28n-bis):** al elegir una diapositiva de versículo aparece la pestaña «Versículos»
      con los pasajes; «➕ Agregar pasaje…» (Juan 3:16-18, 2 versículos por diapositiva, formato del
      sermón o de la Biblia, otra versión), «✏ Editar pasaje…» (también con doble clic en el
      pasaje), «🗑 Sacar», «＋1 antes» y «＋1 después».
      Un pasaje que no existe lo dice en la misma ventana. Sin Biblia, «Agregar» está apagado.
      **Lista de diapositivas:** Supr (⌘ + borrar en la Mac) saca la elegida; clic derecho **y
      Control + clic** abren «Duplicar», «Eliminar» (con el atajo) y, en un sermón, «Copiar formato
      de…», «Pegar formato…» y «Pegar formato en todas las de…»; arrastrar una diapositiva muestra una
      raya donde va a caer y la lista se desplaza en los bordes. Nada se guarda hasta «Guardar».
      Una copia de una diapositiva vacía que se deja vacía no queda al guardar (como en Windows).
      **Anotar** si Control + clic abre el menú (sale del mismo lugar que en las otras listas: si
      no lo abre acá, tampoco en Medios ni en Música) y si arrastrar es fluido.
      Escribiendo puntos, «• Viñetas» y «1. Números» ponen o sacan la marca de los renglones
      elegidos; Enter al final de un punto agrega el siguiente y Enter en uno vacío termina la lista.
      «Aplicar formato a las de este tipo» copia el formato sólo a las del mismo tipo (un título a los
      títulos) sin tocar lo escrito. «Restablecer diapositiva» la vuelve a su formato y deja lo escrito.
    - **«🎨 Diseño…»** (abajo en el diseñador, y clic derecho → «Diseño del sermón…»): la galería.
      Pasar el mouse por una tarjeta la muestra grande; un clic la elige, doble clic la usa; abajo,
      clic en «Puntos» o «Versículo» las muestra en todas las tarjetas. «Sin fondo» saca el fondo de
      todas. Desde el diseñador lo elegido se ve enseguida y queda al «Guardar»; desde el clic
      derecho se guarda al «Usar». Con un diseño propio elegido: «Renombrar…» y «Borrar» (pregunta).
      Con el teclado: las flechas, Inicio y Fin pasan de tarjeta en tarjeta, saltando los títulos de
      grupo («Tus diseños», «Diseños para sermones»), y ↓ pasa de un grupo al siguiente.
    - **«✏ Retocar el diseño…»** (y clic derecho → «Retocar el diseño del sermón…», que lo abre solo
      al aparecer el diseñador): la ventana «Diseño del sermón». Las tres pestañas (Título, Puntos,
      Versículo), el bloque elegido marcado con una línea punteada amarilla, y todo lo de la derecha:
      fondo y degradé, letra (cada nombre con su muestra), tamaño, Negrita, Cursiva, MAYÚSCULAS,
      color, alineación, los tres deslizadores, cuadro detrás, raya o barra y su color. «↺ Volver a…»
      deshace. «Usar sólo en este sermón» lo deja con «(retocado)»; «Guardar como diseño nuevo…»
      pide el nombre (si ya existe, pregunta Sí / No / Cancelar) y aparece en la galería de otro
      sermón.
    - **Con Windows:** un sermón diseñado en Windows (copiar la biblioteca) se ve igual en Mac, y uno
      diseñado en Mac, igual en Windows. Un diseño propio guardado en un lado aparece en la galería
      del otro. En «Diseño del sermón» de la Mac, un color escrito como `rgb(…)` no se toma (Windows
      no lo leería): se escribe `#` y el código, o el nombre en inglés.
    - **Control+clic:** sobre una diapositiva del sermón, Control+clic (además del clic derecho o los
      dos dedos) abre el mismo menú, con «Diseño del sermón…» y «Retocar el diseño del sermón…».
      Si no lo abre, anotarlo: falta en todas las listas, no sólo acá.
    - **En una canción:** abajo en el diseñador está «🎨 Tema…» (la galería de temas y plantillas) y
      «✏ Retocar letra y colores…» (el editor de temas).
    - **Anotar** cualquier diferencia con Windows. Las letras de los diseños con serifa (Sitka y
      parecidas) se ven más gruesas en Mac: mirar si molesta.
26. **Corrector de ortografía (tanda 28q):** en el editor de una canción, escribir «una cancion nueva»
    y seguir: un momento después «cancion» queda subrayada en rojo, con la raya justo abajo de la
    palabra. La que se está escribiendo no se marca hasta salir de ella. «tenés», «tienes», «Jehová»,
    `[Coro]` y los acordes no se marcan.
    - **Clic derecho** (con el mouse, con dos dedos y con Control+clic) sobre la palabra: ofrece
      «canción», «Agregar «cancion» al diccionario», «Ignorar en este texto» y Cortar, Copiar y Pegar.
      Elegir «canción» la cambia y ⌘Z la devuelve. En una palabra bien escrita sale el menú común, en
      español.
    - **Acentos:** con el teclado en español, escribir á, é y ñ (´ y después la letra, y dejando la
      tecla apretada) con palabras marcadas en el mismo renglón: la raya no se corre de lugar.
    - **Agregar** una palabra: deja de marcarse en las otras cajas y sigue así al volver a abrir el
      programa.
    - Pegar un sermón largo en el diseñador y escribir en el medio: no se traba.
    - macOS también sabe corregir: anotar si aparece algún otro subrayado o cambio automático.

## 5. Conectar el proyector

1. Como pantalla separada (extendido): la salida tapa la barra de menú y el
   Dock de esa pantalla; no se va al cambiar de escritorio (Spaces).
2. En espejo: la salida tapa al operador y Esc vuelve.
3. Desenchufar y volver a enchufar con la salida prendida: se apaga prolijo y
   avisa; al volver, se puede proyectar de nuevo.
4. Pantalla Retina de la Mac junto a un proyector común: la letra del
   proyector sale del tamaño correcto.
5. La lista de pantallas: muestra el proyector, **«⧉ En una ventana»** y «sólo la
   transmisión».
6. **La salida en una ventana (tanda 28p).** Con el proyector desenchufado,
   «En una ventana» es la primera de la lista y viene elegida (si no habías
   elegido otra cosa). Poner una canción:
   - se abre una ventana común, con sus tres botones de color, sin sacarle el
     teclado al programa;
   - arrastrar un borde y una esquina: la imagen **conserva la forma**; con el
     botón verde, sobran bandas negras y no se estira;
   - clic derecho (y Control+clic) sobre la imagen: forma 16:9, 4:3 y 9:16,
     los tres tamaños y «Siempre visible» (con eso queda arriba de las otras
     ventanas). **Anotar** si el menú no aparece;
   - el botón rojo apaga la salida; ponerla en vivo de nuevo la vuelve a abrir;
     también con la ventana minimizada antes de apagar;
   - cerrar y abrir el programa **dos veces**: recuerda la elección, la forma, el
     tamaño y el lugar. En la pantalla Retina no tiene que salir más grande cada
     vez; repetirlo dejándola en el proyector;
   - con el botón verde (pantalla completa de la Mac), apagar la salida y volver a
     ponerla en vivo: **anotar** si queda una pantalla negra vacía;
   - con la ventana abierta, elegir el proyector en la lista y después volver:
     la salida pasa de una a otra sin apagarse;
   - ⌘Q con la ventana abierta: pregunta como siempre y se cierra todo;
   - compartirla por una videollamada: aparece en la lista de ventanas.
   - **Anotar** si con la ventana al frente cambia la barra de menú de arriba o
     dejan de andar las teclas (F1 a F4, las flechas).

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
7. **Casillas 📡**, mirando OBS y el proyector a la vez: texto rápido, aviso al
   pie y una imagen de una pestaña de medios salen en OBS sólo con su casilla
   tildada; en el proyector salen siempre. La de la pestaña de medios es la
   misma arriba de Medios, en «Configurar…» y con clic derecho, y deja un 📡
   en la pestaña.
8. Transmisión → «Salida para OBS o vMix…»: destildar «Canciones» en «Qué sale
   en esta dirección» saca la letra de OBS en un segundo y no toca el
   proyector; al cerrar y volver a abrir el programa sigue destildada. La
   dirección propia de las canciones las sigue mostrando.
9. **Cuenta regresiva** (pestaña de las herramientas): 1 min con un clic;
   pausar, seguir, +30 s y −10 s: el número cambia **sin parpadear** en el
   proyector. Al llegar a cero con «Poner el logo» y con «Ir a negro».
10. «Dónde sale» en sólo la transmisión: se ve en OBS y **no** en el proyector,
    ni en el escenario si muestra la pantalla principal; lo que había en el
    proyector sigue ahí. Lo mismo empezándola desde su ventana (⚙).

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

No se anota como falla. Es exactamente lo que dice Ayuda → «Qué falta en Mac»
(revisado el 23/12, después de la tanda 28q):

- **Cosas que la Mac todavía no hace:** proyectar un PowerPoint sin pasarlo a
  PDF; el panel 🌐 de páginas web y 🖼 Imágenes; capturar otra ventana; YouTube
  en directo y el botón ▶ YouTube; buscar canciones por una frase de la letra;
  Spotify y las teclas multimedia; seguir la canción.
- **Lo que llegó a Windows en la 1.6:** ver la transmisión adentro del
  programa (la pestaña TRANSMISIÓN, su celda en la Multivista y «Ver cómo
  queda» en «Estilos de la transmisión»).

Todo lo demás de la 1.6 ya está en la Mac y **sí** se prueba (puntos 3 y 4):
las copias de seguridad, el diseñador de sermones con sus versículos, las
miniaturas, el escenario, la cuenta regresiva y las placas.
