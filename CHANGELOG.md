# Cambios

Formato basado en [Keep a Changelog](https://keepachangelog.com/es-ES/1.1.0/).
Este proyecto usa [versionado semántico](https://semver.org/lang/es/).

## [Sin publicar]

### Versión para Mac (en preparación)

- En Mac, el contador de uso sólo cuenta la app instalada: las pruebas automáticas ya no se suman como si fueran
  iglesias.
- En Mac, el fondo de la transmisión y el de las placas que vienen de una biblioteca de Windows muestran sólo el
  nombre del archivo, y no toda su ruta.
- En la interfaz nueva, las fechas y los números siguen el idioma elegido, los plurales ya no salen con «(s)» en
  portugués, inglés e italiano, y se acomodaron los textos que quedaban cortados, partidos o en español. En
  español no cambia nada. Falta que lo revise una persona de cada idioma.
- En la interfaz nueva, en portugués de Brasil, inglés e italiano salen los nombres de los libros de la Biblia (y el buscador los entiende, además de los de español), los estilos, plantillas, escenarios y pestañas que trae el programa, y los avisos de importadores, actualizaciones, atajos y medios. Lo que se proyecta no cambia con el idioma del programa.
- En la interfaz nueva, el menú, la ventana principal con sus pestañas, el recorrido de bienvenida y los once tutoriales salen en portugués de Brasil, inglés e italiano. La cita de la Biblia se puede escribir también con coma («3,16»). Falta que lo revise una persona de cada idioma.
- En la interfaz nueva, los temas, los diseñadores de canción, placa, escenario y transmisión, los logos, las
  propiedades de un medio, el control desde el celular y los carteles de la salida salen en portugués de Brasil,
  inglés e italiano. Falta que lo revise una persona de cada idioma.
- En la interfaz nueva, las ventanas de canciones y de Biblia, Ajustes y las demás ventanas chicas salen en
  portugués de Brasil, inglés e italiano. Falta que lo revise una persona de cada idioma.
- En la interfaz nueva ya salen en portugués de Brasil, inglés e italiano los avisos, preguntas y mensajes de
  abajo de la ventana, además de la página del celular. Faltan los textos escritos en las propias pantallas.
- La interfaz nueva está traducida entera en lo que ya sale del archivo de textos: portugués de Brasil,
  inglés e italiano tienen los 1455 textos (antes 227). Falta que la revise una persona de cada idioma.
- En la interfaz nueva, la placa de nombre vuelve a entrar y salir con su movimiento. Y si mostrás otra mientras
  la anterior se está yendo, la nueva entra y queda, en vez de no verse.
- En la interfaz nueva, la salida cubre toda la pantalla desde la primera vez que se prende. Con Windows en una
  escala distinta en cada pantalla (125 % en la tuya y 100 % en el proyector) quedaba más chica y se veía el
  escritorio a la derecha y abajo, hasta apagarla y prenderla de nuevo.
- En la interfaz nueva, con un menú del clic derecho abierto, Esc sólo lo cierra. Antes lo dejaba abierto y
  apagaba la salida, y las flechas cambiaban la diapositiva en vivo. Ahora las flechas y Enter eligen dentro del
  menú, y Esc tampoco apaga la salida con una lista desplegada.
- En la interfaz nueva, si prendés la salida o el escenario encima de la Multivista, ésta vuelve sola a tu
  pantalla. El degradé en diagonal sale igual que en la de siempre también en una pantalla que no es 16:9, y
  los avisos con opciones largas ya no se cortan.
- En la interfaz nueva, Mayús+F10 abre los menús del clic derecho, y la tecla Menú ahora también los abre en la
  lista de canciones y sermones y en la del culto.
- En la interfaz nueva, si la Multivista quedó guardada en la pantalla de la salida o del escenario y están
  prendidos, se abre sobre la ventana principal en vez de quedar tapada.
- El instalador de Windows de la 1.8.0 está preparado: instala la interfaz nueva como «EcclesiaCast» y deja la
  de siempre a mano en Inicio, como «EcclesiaCast (interfaz anterior)», con la misma biblioteca. Se actualiza
  encima de lo que haya, sin perder accesos ni permisos, y pesa menos: 134 MB en vez de 172. Una vez que
  empezó a copiar ya no se puede cancelar, para no dejar el programa a medias.
- La interfaz nueva se cierra cuando se lo pide un instalador o al cerrar la sesión de Windows. Antes contestaba que no, y la
  actualización quedaba trabada.
- En la interfaz nueva, con una pantalla que no es 16:9 (una LED, una vertical), ya se diseña en la forma de
  la pantalla: la primera vez pregunta en qué forma querés diseñar esa canción o ese sermón y lo recuerda; en
  Temas y en los estilos de placa pregunta cada vez. Una barra dice en qué forma se está diseñando y la
  cambia, sin mover ni deformar cuadros, imágenes ni códigos QR. También la galería de diseños se ve en esa
  forma. Con una pantalla 16:9 no cambia nada.
- El diseñador de canciones y sermones de la interfaz nueva ya suma imágenes y figuras: «🖼 Imagen…»,
  «◼ Figura ▾» (rectángulo, redondeado, círculo y línea) y la sección «Elemento», con color, opacidad,
  esquinas, grosor, detrás de la letra, repetir en todas, tarjeta, sombra y borde. Se mueven y se agrandan
  con el ratón, las flechas o los números, y las imágenes y los círculos no se deforman.
- También están «💾 Guardar como diseño…» y «Mis diseños ▾».
- «Propiedades del medio» de la interfaz nueva es la de Windows: la sección «Color» (brillo, tinte,
  «Sin color» y cuánto suma la pestaña), «Al borde», el imán al arrastrar con sus guías, decimales en la
  posición, la vista previa con la forma de la salida y «▶ Reproducir», que nunca suena ni toca lo que
  está en vivo. En las tarjetas de Medios se ve la veladura del color propio. En pantallas chicas la
  ventana se desplaza, con «Guardar» y «Cancelar» siempre a la vista.
- En esa ventana, un video sin miniatura también se puede encuadrar mientras se reproduce: «Al borde», el
  imán y el relleno de los bordes ya funcionan. «El mismo video, desenfocado» se mueve en los bordes como
  en la salida, y deslizar de costado en un trackpad no cambia el zoom.
- La ventana «Salida para OBS o vMix» de la interfaz nueva es la de Windows: direcciones para un OBS en
  otra computadora (por nombre y por IP, con el aviso del firewall, que en Mac habla de la Mac), «La
  pantalla completa», «¿Dónde está el OBS?» para copiar las capas y «Forma de la transmisión» (16:9 o
  9:16). En una Mac, la dirección por nombre termina en «.local», que es como la encuentra otra
  computadora.
- En la interfaz nueva ya está «Destacar»: el botón y Ctrl+B (⌘B en Mac) en el editor de la canción,
  «Letra para destacar» y su color en Temas, y la letra para destacar de cada diapositiva en el
  diseñador.
- En pantallas chicas o con la escala de Windows en 150 %, las ventanas de la salida para OBS, Temas, el
  diseñador y el editor de canciones de la interfaz nueva se abren del tamaño que entra en la pantalla.
- En la interfaz nueva ya se arma el anuncio con código QR, desde el menú, desde «➕ QR» en Sermones y
  desde el diseñador, donde además se cambia el enlace de uno puesto. La pestaña «Placas» muestra la
  placa en la forma de la salida, deja elegir el «Tamaño» de cada una, apaga la imagen o el QR cuando el
  otro está puesto y tiene un solo desplazamiento; ✏ lleva arriba.
- En el diseñador de la interfaz nueva, el cuadro del código se llama «Código QR» (decía «Cuadro 2») y ya
  no deja tocar letra, tamaño, negrita, cursiva ni color, que en un QR no hacen nada.
- En la interfaz nueva ya se puede configurar una pantalla LED (Ajustes → Pantallas → «Pantalla LED»),
  con su patrón de prueba, que se va al cerrar Ajustes; achicar y agrandar la letra del versículo en
  vivo (A− y A+ en la barra de la Biblia); y prender las diapositivas del título y la vacía en Ajustes
  → «Canciones». Con la cuenta regresiva esperando la salida, la barra de abajo dice «detenida».
  «Qué falta en Mac» y la página de Mac nombran lo que todavía no está de la 1.7.0.
- En la «Pantalla LED» de la interfaz nueva, un número a medio escribir ya no pasa a otra salida al
  cambiarla o al desenchufar el proyector, ni se toma al cerrar Ajustes con Esc. «Qué falta en
  Mac» muestra aparte lo que llegó con la 1.7, y se corrigieron sus textos en los cuatro idiomas.
- La interfaz nueva recibe la 1.7.0 de Windows. Ya dibuja en la salida el brillo y el tinte propios de
  cada medio, el fondo propio de cada diapositiva, las imágenes, figuras y códigos QR, las palabras
  para destacar, el texto rápido junto a la placa, la forma de cada salida y el área de una pantalla
  LED, con su patrón de prueba. El fondo de cada diapositiva se elige ahí mismo; lo demás, por ahora,
  se arma y se ajusta en la de siempre. Cuando corre en Windows ofrece «Activar 1080p» al bajar un
  video de YouTube; en Mac ffmpeg no se baja solo: se usa el que haya instalado.
- En la interfaz nueva las sombras (de la letra, las figuras, los QR, las placas) caen abajo y a la
  derecha, como en la de siempre: caían arriba y a la izquierda. Y la negrita de los cuadros de texto
  es tan gruesa como ahí.
- En la interfaz nueva, cuando corre en Windows, la pantalla elegida para la salida y el escenario es la
  misma que la de siempre (y al revés). Si la pantalla recordada no está, no elige la del operador;
  tampoco con dos monitores iguales, si Windows les cambió el número o si el programa se abre en otra
  pantalla. Y si se desenchufa el proyector y se elige otra, al volver se respeta lo elegido.
- En la interfaz nueva, si la vista de la transmisión se cae queda el aviso a la vista, y «Ver cómo
  queda» espera a una computadora lenta. Cerrada maximizada la primera vez, la ventana recuerda a qué
  tamaño volver. En Mac, ⌘ + borrar funciona dos veces seguidas.
- En la interfaz nueva: la flecha apretada frena al final del elemento de la lista; Ctrl+Z dentro de un
  cuadro deshace lo escrito y no la canción; Supr borra la diapositiva y manda a la papelera la canción
  o el sermón de la lista (preguntando, como siempre); y la grilla sigue a la diapositiva movida,
  duplicada o borrada.
- La interfaz nueva, cuando corre en Windows, muestra la transmisión adentro del programa: en el
  recuadro PREVIEW, en la Multivista y en «Estilos de la transmisión», con «Ver cómo queda». En Mac
  todavía no, pero ya no olvida que se había elegido verla.
- La interfaz nueva suma los botones de la cuenta regresiva abajo, el degradé en el editor de temas y
  la miniatura del fondo en «Fondo», «Biblia» y los menús «Elegir…» de la cuenta regresiva.
- En la interfaz nueva los avisos suenan con el sonido del sistema (Windows y Mac), y al dejar el
  mouse sobre una tarjeta de Medios su imagen se va leyendo, así sale sin esperar.
- La ventana de la interfaz nueva se abre como la de siempre: maximizada la primera vez y en pantallas
  chicas, y si no, con el tamaño y el lugar en que se la dejó.
- En la interfaz nueva, un carrusel vacío explica cómo arranca, «en transmisión» se guarda al achicar
  la barra de medios, y Esc o doble clic sobre la salida traen de vuelta la ventana principal.
- En la interfaz nueva en Windows, «Versión nueva» aparece en la fila del menú, y «Actualizar» suma el
  título «Lo que trae» y las ayudas al dejar el mouse.
- En la interfaz nueva las tarjetas de Medios se reordenan arrastrándolas dentro de su pestaña, con la
  tarjeta siguiendo al mouse.
- La interfaz nueva, cuando corre en Windows, ya busca, baja e instala la versión nueva como la de
  siempre (con los mismos controles sobre lo que baja y una copia de la biblioteca antes), y ofrece
  importar el paquete de Biblia elegido en el instalador. Desde que se controla lo bajado hasta que
  se instala, ningún otro programa puede cambiarlo.
- La interfaz nueva trae el logo de fábrica (también en Mac), avisa si queda poco espacio en disco,
  anota los problemas del video y si el programa se traba, y al cerrarse corta la copia liviana que
  estaba haciendo. En Windows, abrirla por segunda vez trae al frente la que ya está abierta (aunque
  sea la de siempre), y tiene el ícono y la versión del programa.
- Edición de prueba de la interfaz nueva para Windows: se arma en un `.zip`, guarda todo en una
  carpeta aparte (no toca tu biblioteca ni los programas auxiliares de la de siempre), usa otra
  dirección para el control desde el celular, lo dice en el título y no busca actualizaciones.
- En la interfaz nueva: Ctrl+, abre Ajustes, Esc cierra «Actualizar», el botón de salida dice «Esc»
  (alcanza con una vez), «Líneas por diapositiva» no aparece con un sermón, abre con el tamaño de
  ventana guardado por la de siempre y la Ayuda de Windows ya no muestra «Qué falta en Mac».
- En las dos interfaces, si PowerPoint se queda trabado con una presentación, las siguientes avisan en
  vez de esperar para siempre; tu PowerPoint abierto no se cierra aunque esté ocupado; y si un PDF o
  una presentación falla a la mitad, no queda nada a medio hacer ocupando lugar.
- En la interfaz nueva, cuando corre en Windows, una presentación con contraseña o dañada dice qué le
  pasa y qué hacer (antes decía que faltaba PowerPoint).
- En la interfaz nueva, cuando corre en Windows, la ventana que se está proyectando sigue en pantalla
  si se reinicia la placa de video (antes se cortaba y decía que se había cerrado), y al pasar rápido
  de canción ya no aparece la anterior en «Spotify u otro reproductor».
- La interfaz nueva y la de siempre ya no se abren a la vez sobre la misma biblioteca: la segunda avisa
  que EcclesiaCast ya está abierto.
- La interfaz nueva, cuando corre en Windows, ya tiene el botón «🖥 Ventana», como la de siempre:
  elegir otra ventana (o usar el selector de Windows), mostrarla en vivo en la pantalla y en LIVE,
  PREVIEW y multivista, y guardarla en medios. En Mac sigue sin estar.
- La interfaz nueva, cuando corre en Windows, ya puede «Seguir la canción» (beta) como la de
  siempre, donde esté activada: elegir de dónde escucha y qué hace, bajar el reconocedor de voz y
  verlo trabajar abajo. En Mac sigue sin estar.
- La interfaz nueva, cuando corre en Windows, ya muestra las miniaturas de las imágenes y los
  videos como la de siempre, la barra «Volumen» maneja el volumen del programa en Windows y el
  sonido sigue al parlante cuando se cambia la salida.
- La interfaz nueva, cuando corre en Windows, ya trae los PDF y las presentaciones de PowerPoint
  como la de siempre (antes pedía pasarlos a mano). Las presentaciones se convierten de a una, con
  un botón para cancelar; si la computadora no tiene PowerPoint, lo avisa. En las dos interfaces,
  PowerPoint ya no queda abierto sin verse cuando no puede guardar una presentación, y la abre
  siempre con las macros desactivadas.
- La pestaña Música de la interfaz nueva, cuando corre en Windows, ya muestra lo que suene en la
  computadora (Spotify u otro reproductor), con la carátula, los botones y el volumen, como la de
  siempre. En Mac sigue sin estar.
- La interfaz nueva, cuando corre en Windows, ya reproduce YouTube por internet, como la de siempre:
  pausa, avance, volumen, repetir, listas, y la miniatura en LIVE, PREVIEW y multivista. También está
  el botón «▶ YouTube» para buscar, entrar con la cuenta de la iglesia y agregar el video, y la
  búsqueda de letras por una frase. Si el reproductor se cierra solo, se abre otra vez donde iba el
  video, y si el video no arranca lo dice abajo. Si se apaga la pantalla mientras el video carga, no
  empieza a sonar. En Mac sigue sin estar.
- La interfaz nueva, cuando corre en Windows, ya tiene el panel «🌐 Web» y las «🖼 Imágenes» de
  Google, como la de siempre: abrir una página, moverse adentro con el mouse, la rueda y el teclado,
  proyectar una foto o la página en vivo con el puntero, y guardarla en medios. Si el navegador se
  cierra solo, el programa lo avisa y lo vuelve a abrir con la misma página; si estaba en vivo, la
  pantalla muestra mientras tanto la última imagen, sin quedar en negro. En Mac sigue sin estar.
- En Mac, las cajas de texto (letras, título, texto rápido, avisos, notas, cuenta regresiva, logos,
  diseñador y comentarios) subrayan en rojo las palabras dudosas, como en Windows. El clic derecho
  ofrece las correcciones, agregar la palabra al diccionario de la iglesia o ignorarla en ese texto.
  El diccionario de español viene con el programa y funciona sin internet: acepta «tenés» y
  «tienes», y trae nombres de la Biblia y palabras de iglesia. El menú de Cortar, Copiar y Pegar de
  las cajas está en español. «Qué falta en Mac» ya no nombra el corrector.
- La interfaz nueva (la de Mac) ya tiene la salida «⧉ En una ventana», como en Windows: para
  compartir la imagen por Discord o usar el programa con una sola pantalla. Se mueve, se agranda
  sin perder la forma (16:9, 4:3 o 9:16, con el clic derecho), recuerda el tamaño y el lugar, y
  cerrarla apaga la salida.
- En Mac, la placa de nombre con un video corto al lado ya lo muestra en el proyector y en las
  vistas, en bucle y sin sonido, sin tocar el video de fondo. «Qué falta en Mac» ya no nombra
  ninguna de las dos cosas.
- En Mac, las copias de seguridad quedan como en Windows. «Guardar una copia…» deja elegir qué
  imágenes, videos y música van adentro (por pestaña, con cuánto pesan) y la copia los lleva.
  «Restaurar desde una copia…» dice qué trae la copia y deja elegir qué traer (canciones,
  sermones, Biblias, temas, playlists y cada pestaña de medios) y si se suma a lo que ya tenés o lo
  reemplaza. Al sumar, lo que ya está con el mismo nombre se muestra (con las dos imágenes, sus
  fechas y tamaños) para elegir si viene como copia, reemplaza lo tuyo o no se trae, con filtros y
  botones para todas. Guardar y restaurar muestran una barra con «Cancelar»; si se cancela o algo
  falla, la biblioteca queda como estaba. Después de restaurar, si faltan archivos, ofrece
  buscarlos en una carpeta (con la ventana ya abierta y antes de cualquier otro aviso). Una copia
  hecha en Windows se restaura en Mac y al revés, aunque los nombres tengan acentos. «Qué falta en
  Mac» ya no nombra las copias de seguridad.
- En Mac, el diseñador de sermones queda como en Windows. «➕ Nueva diapositiva» (en el diseñador y
  el «➕ Diapositiva» de arriba de las diapositivas) ofrece los formatos: Título, Título y texto,
  Título y puntos, Título, puntos y texto, Versículos de la Biblia y En blanco, ya con el diseño del
  sermón. En el diseñador están «• Viñetas» y «1. Números», «Aplicar formato a las de este tipo»
  (un título a los títulos, un versículo a los versículos) y «Restablecer diapositiva», que vuelve
  al formato sin borrar lo escrito. «🎨 Diseño…» abre la galería de diseños (cada tarjeta es el
  sermón con ese diseño; «Sin fondo»; renombrar o borrar un diseño propio) y «✏ Retocar el
  diseño…» abre la ventana «Diseño del sermón»: el título, los puntos y el versículo uno por uno
  (letra, tamaño, color, alineación, lugar, cuadro detrás, raya o barra, y el fondo de todo el
  sermón), con las mismas opciones y valores que Windows; se usa sólo en ese sermón o se guarda
  como diseño nuevo para todos. Lo mismo desde el clic derecho de un sermón («Diseño del
  sermón…» y «Retocar el diseño del sermón…»), y en una canción «🎨 Tema…». Lo diseñado en
  Windows se ve igual en Mac y al revés.
- En Mac, el diseñador de sermones trae versículos de la Biblia, como en Windows. «Versículos de la
  Biblia…» (en «➕ Nueva diapositiva» del diseñador y en el «➕ Diapositiva» de la ventana
  principal) pide el pasaje —por ejemplo «Juan 2:3-7»—, cuántos versículos van en cada
  diapositiva, el formato (el del sermón o el de la Biblia), la versión y una segunda versión, y
  los agrega como diapositivas; sin una Biblia instalada sigue siendo una diapositiva para escribir
  el versículo a mano. Los versículos tienen su pestaña «Versículos» en el panel de la derecha: cada
  pasaje con sus diapositivas, «➕ Agregar pasaje…», «🗑 Sacar» (el pasaje o una diapositiva),
  «✏ Editar pasaje…» (también con doble clic), «＋1 antes» y «＋1 después», y el formato del pasaje.
  Se guardan como en Windows, así que un sermón armado en uno se abre igual en el otro.
- En Mac, la lista de diapositivas del diseñador hace lo mismo que la de Windows: Supr (⌘ + borrar)
  elimina la diapositiva elegida, el clic derecho (o Control + clic) ofrece «Duplicar», «Eliminar» y,
  en un sermón, «Copiar formato», «Pegar formato» y «Pegar formato en todas las de…», y una
  diapositiva se arrastra a otro lugar viendo una raya donde va a caer. Nada se guarda hasta
  «Guardar». «Qué falta en Mac» ya no nombra al diseñador de sermones.
- En Mac, en la galería de diseños, las flechas, Inicio y Fin pasan de tarjeta en tarjeta por
  encima de los títulos de grupo, como en Windows (antes ↓ no salía del primer grupo e Inicio no
  hacía nada). En «Diseño del sermón», un color escrito como `rgb(…)` o `hsl(…)` no se toma,
  porque Windows no lo leería: se escribe con `#` o con su nombre.
- En Mac, los cuadros de texto extra de una diapositiva (el título de una diapositiva de puntos, la
  cita de un versículo) salen en el proyector con su cuadro de color y su raya, como en Windows y
  como ya salían en las tarjetas.
- En Mac, las tarjetas de las diapositivas (a la derecha del programa) se dibujan como en Windows:
  con el fondo del tema o el propio de la diapositiva, aclarado u oscurecido con el «Brillo» de
  la pestaña de Medios, la tarjeta de los sermones con su barra, las cajas extra y el pie. Al pasar
  el mouse o recorrerlas con el teclado se marcan igual, y el color o degradado propio de una
  canción también se ve. Como en Windows, un capítulo largo aparece enseguida y sus tarjetas se
  completan solas, sin trabar la ventana. «Qué falta en Mac» ya no nombra «Detalles».
- En Mac, la tarjeta y la barra (o la raya de abajo) de un diseño de sermón también salen en el
  proyector, en LIVE y en PREVIEW, como en Windows; antes sólo se veían en las tarjetas.
- En Mac, las cajas de la pantalla de escenario dibujan su borde y su relleno (color liso con
  transparencia o degradado), y el diseñador del escenario tiene «Borde» y «Relleno» como en
  Windows, con el aviso cuando la letra y el relleno se confunden y el botón para arreglarlo.
- En Mac, los controles del video bajo LIVE y PREVIEW pasaron a dos filas, con los márgenes de
  Windows: la imagen de LIVE ya no queda aplastada con el recuadro en su alto mínimo. El botón ▾/▸
  esconde el volumen y deja todo en una fila, como en Windows. Bajo LIVE quedan siempre en su
  lugar, apagados sin video (el recuadro ya no cambia de tamaño al pasar a la Biblia), y el volumen,
  que también es el de la música, se puede mover sin video. El «%» se esconde si no entra.
- En Mac, la cuenta regresiva queda igual que en Windows. Sus estilos (Clásico, Grande, Elegante,
  Moderno, Neón, Sobrio, o la letra y el color que se elijan) se ven en el proyector, en LIVE y
  PREVIEW, en la multivista y en el escenario: la letra, los colores, el resplandor, la caja
  oscura, el tamaño del número y el texto de arriba en mayúsculas. La ventana de la cuenta es la
  completa: vista previa que se mueve con lo que se toca, estilos listos, letra y color, qué pasa al
  llegar a cero (un video, un fondo, un anuncio, el logo o la pantalla negra, con la lista de la
  biblioteca para elegir), dónde sale (la pantalla, la transmisión o las dos) y el fondo propio (el
  que esté puesto, el logo o una imagen o un video de la biblioteca, y si la transmisión lo lleva).
  Con una cuenta corriendo, «Cambiar sin reiniciar» le pone los textos, el estilo, el fondo y el
  lugar nuevos y sigue con su tiempo. La pestaña «Cuenta regresiva» de las herramientas tiene la
  lista «Estilo». «Qué falta en Mac» ya no nombra la cuenta regresiva.
- En Mac, el estilo «Grande» de la cuenta regresiva se dibuja con Helvetica Neue (la Mac no tiene
  Bahnschrift): todas sus cifras miden lo mismo, así que el número no se corre cada segundo.
- En Windows y en Mac, los segundos de entrada, cambio y salida de «Estilos de la transmisión»
  muestran dos decimales: el 0,45 que trae «Elegante» ya no se guarda como 0,4 al tocar otro campo.
- En Mac, las placas de nombre quedan igual que en Windows. Los ocho diseños nuevos (Foto y degradé,
  Bloques, Tarjeta con foto, Evento, Mensaje de hoy, Canción, Redes con QR y Elegante) se dibujan con
  las mismas medidas y colores en el proyector, en LIVE, en la multivista y en la página de la
  transmisión, con su foto o su ícono, la etiqueta (la línea chica) y el código QR del enlace. Mientras
  hay una placa la letra de la diapositiva se esconde y vuelve al irse la placa, y el tamaño del
  estilo agranda toda la placa desde su esquina (grande, un nombre largo pasa a otra línea en lugar
  de salirse de la pantalla). En la pestaña «Placas» están «Etiqueta» y «Enlace QR»
  (sólo con los diseños que los dibujan), «Esta placa sólo en la transmisión» y «Todas sólo en la
  transmisión» (el proyector no la muestra), el ✏ para editar una guardada, «Limpiar», y ordenarlas
  arrastrando o con clic derecho → Subir / Bajar. «Diseñar…» tiene las opciones de los diseños:
  diseño, tamaño, 2.º y 3.er color, ícono, etiqueta, círculo, adornos y 2.ª letra. «Qué falta en Mac»
  ya no nombra las placas nuevas, y ahora avisa que una placa con un video al lado sale en el
  proyector de la Mac sólo con el nombre y el cargo (la transmisión sí pasa el video).

- En Mac, «Brillo» de los medios como en Windows: abajo de Medios, con un medio de una pestaña en
  pantalla, se oscurece (menos) o se aclara (más) para que resalte la letra. Queda guardado en la
  pestaña, así que todos sus medios salen igual, y se ve en el proyector, en LIVE, en PREVIEW, en
  la Multivista y en el escenario; la letra no cambia. Sirve para imágenes y para videos.
- En Mac, el carrusel pasa de un medio al otro con la animación de la pestaña (fundido, deslizar o
  acercar suave) y en el tiempo elegido, como en Windows, también entre una imagen y un video. La
  pestaña que pasa sola sus medios lleva un ▶ al lado del nombre. Con «bajo rendimiento» es un corte.
- En Mac, clic derecho en una pestaña de medios → «Configurar…» abre la ventana ancha de Windows,
  en dos columnas: dónde van los medios, sonido y transmisión, el brillo de sus medios, el
  carrusel con «Animación entre uno y otro» y «La animación dura», y «Usar como presentación».
- En Mac, la letra entra, cambia y se va cada una con su propia transición del tema (por ejemplo,
  sube al aparecer, funde entre diapositivas y se achica al hacer Clear o Logo), como en Windows.
  En Temas → Transición se eligen las tres por separado, cada una con su tiempo. El LIVE se mueve
  igual que el proyector, y con «bajo rendimiento» la letra corta en los dos.
- «Qué falta en Mac» ya no nombra «Brillo y transiciones».
- En Mac, apagar la salida en medio de un movimiento de la letra o de un paso del carrusel ya no
  deja la ventana cerrada ocupando memoria hasta cerrar el programa.

- En Mac, la ventana principal ya tiene lo de la 1.6: Ver → «Achicar la barra de arriba» (y el
  botoncito ▴/▾ al principio de la barra) deja los mismos botones más chicos en una barra finita,
  y LIVE y PREVIEW (o el recuadro único) se pueden alargar o acortar arrastrando el divisor que
  los separa entre sí y de las pestañas de abajo. Las dos cosas se recuerdan con los mismos nombres
  que en Windows, así que una biblioteca pasa de uno al otro sin perderlas, y «Volver al diseño
  original» las deja como vienen. «Qué falta en Mac» ya no nombra la ventana principal.
- En Mac, si la biblioteca viene de una pantalla más alta (por ejemplo, de la compu de escritorio
  con Windows) y LIVE o PREVIEW quedaron más altos de lo que entra en la ventana, se achican lo
  justo para que las pestañas de abajo y su divisor sigan a la vista. Lo guardado no cambia: en
  una ventana más grande, o de vuelta en Windows, vuelven a medir lo de antes.

- En Mac, Ver → «Multivista (público y escenario)…» y el botón ⧉ junto a las pestañas LIVE,
  PREVIEW y ESCENARIO abren una ventana con lo que se proyecta (grande, a la izquierda) y la
  pantalla de escenario (a la derecha), para mirar. Se puede agrandar o llevar a otro monitor, y
  la próxima vez se abre donde la dejaste. Falta lo que en Windows va abajo a la derecha, la
  transmisión (OBS), porque en Mac todavía no se ve adentro del programa: «Qué falta en Mac» lo
  dice. Mirarla no prende nada ni cambia lo que sale. Mientras tanto el escenario usa todo el alto
  de la derecha (se nota con la ventana baja y ancha), y la ventana se cierra con la principal
  aunque la hayas abierto con Ajustes o Pixabay adelante.
- En Mac, Transmisión → «Estilos de la transmisión…» como en Windows 1.6: pestaña «Sermones» (su
  propio diseño y su dirección) y, en cada capa, «Formato» o «Transiciones». Las transiciones
  tienen las plantillas listas (Ágil, Suave, Elegante, Ascenso, Noticiero, Cine, Al corte), cómo
  entra, cambia y se va la letra, el tiempo de las imágenes, los videos, el aviso al pie y la cuenta
  regresiva (en Anuncios), y «Volver a los de fábrica» vale para la parte que tenés abierta. Se
  guardan con «Guardar» y OBS o vMix las toman solos. Falta «Ver cómo queda», porque en Mac no hay
  vista previa adentro del programa: para ver un cambio, «Ver en el navegador», después de
  «Guardar». «Qué falta en Mac» dice sólo eso de la transmisión. La ayuda del menú ya es la de
  Windows.

- En Mac, la pestaña «Sermones» de la biblioteca, como en Windows: al lado de «Canciones» y
  «Biblia», con su punto rojo cuando lo que sale es un sermón. Trae la lista de sermones, el
  botón «➕ Nuevo» (también Edición → «Nueva presentación o sermón…»), la búsqueda y el menú de
  clic derecho de cada sermón (editar diapositivas, cambiar el nombre, diseño, duplicar, eliminar).
  Con eso, «Sermones» sale de «Qué falta en Mac», que ahora nombra aparte lo que sigue
  pendiente: el diseñador de sermones, sus formatos de diapositiva y la galería de looks.
  También coinciden con Windows los textos de los botones de editar y eliminar y el de «Nada con eso.».

- En Mac, el cambio entre tarjetas y lectura de la Biblia: el botón «📖 Lectura ⇄» / «▦ Tarjetas ⇄»
  arriba de los versículos dice cómo se ven ahora y, al tocarlo, pasa al otro modo (tarjetas, o el
  capítulo para leer). Con la lectura abierta, ↑ y ↓ pasan de versículo, igual que ← y →. Y Ver →
  «Ocultar la grilla de Versículos con la lectura abierta» deja a la izquierda sólo los libros y
  los capítulos. Con esto, el tutorial 03 («📖 Lectura ⇄») ya es cierto en Mac, y «Qué falta en
  Mac» deja de nombrar la Biblia.

- En Mac, Ver → «Libros de la Biblia con colores (en la lista)»: la lista de libros lleva la
  barra y el fondo del color de su grupo (Ley, Historia, Poesía…), igual que las fichas de la
  grilla. Queda guardado.

- En Mac, la Biblia en su propia sección, como en Windows: Ver → «La Biblia en su propia sección
  (más ancha, con lectura)». Con la pestaña Biblia abierta, la columna de la izquierda se
  ensancha y el centro muestra el capítulo para leer, una fila por versículo y una columna por
  versión (con el nombre de cada una arriba). Un clic proyecta el versículo, o lo marca con
  «Ver antes de proyectar». Viene prendida, igual que en Windows. También como en Windows, la
  columna ancha pliega la playlist para dar lugar a la Biblia; si la abrís a mano, queda abierta
  desde ahí.

- En Mac, «Ver antes de proyectar» (en el menú Proyección y abajo de las diapositivas), como en
  Windows: un clic muestra en PREVIEW y el doble clic o Enter proyecta, también con los fondos y
  videos de la barra de medios y con los versículos. Si el PREVIEW no está a la vista, lo pregunta.
  Dejar apretado Enter no proyecta lo que recién se marcó.
- En Mac, una biblioteca traída de Windows con el PREVIEW en «Transmisión» lo abre en «Siguiente»
  (esa vista todavía no está en Mac, y el botón «Escenario» no respondía).
- En Mac, los tutoriales muestran también los pasos de las casillas 📡, que se salteaban.
- En Mac, las pestañas de medios se ensanchan arrastrando su borde; queda guardado y el doble
  clic vuelve al ancho de siempre.
- En Mac, «Traer canciones» trae también las canciones de presentaciones de PowerPoint
  (`.pptx`), una por archivo, y con el 👁 se ve cómo quedó cada una antes de importarla. Está
  en Canciones → «Importar canciones desde PowerPoint…» y en «➕ Agregar». Las del formato
  viejo (`.ppt`) hay que guardarlas como `.pptx`.
- En Mac, «🖼 Fondo» → «Color o degradé…» para canciones, sermones y la Biblia: un color liso o
  dos colores con su dirección. Los temas en degradé ahora también se ven en degradé (antes se
  veía sólo el primer color), con los mismos colores en cada lugar que en Windows, también en
  diagonal.
- En Mac, «Buscar fondos en Pixabay»: al pasar el mouse por un video, se ve moverse en la
  tarjeta, sin sonido, como en Windows.
- En Mac, «Buscar canciones en internet»: al importar aparece el cartel grande «✓ Importada»,
  y los resultados ya importados lo dicen, como en Windows. La ayuda de la ventana dice que
  también busca en un himnario, por nombre o por número de himno (ya lo hacía, sin decirlo).
- En Mac, «Enviar comentarios» pregunta una vez «¿Nos dejás tu correo?» si no lo escribiste, y
  el resumen de uso lleva el procesador, la memoria, la placa de video y las pantallas.
- En Mac, las casillas 📡 de «Texto rápido», «Aviso al pie» y de cada pestaña de medios (arriba
  de Medios, en «Configurar…» y la marca 📡 en la lista), y en «Salida para OBS o vMix» las
  casillas «Qué sale en esta dirección» con las capas de sermones y placas.
- En Mac, Ajustes → Atajos: darle una tecla (F5 a F9, F12, o ⌘ con una letra o un número) al
  escenario, el cronómetro, el temporizador y la cuenta regresiva. Una elegida en Windows que
  la Mac usa para otra cosa (Ctrl+1) se ve como «⌘1 (no en Mac)». En «Actualizaciones» el
  nombre de la iglesia se comparte con «Enviar comentarios».
- En Mac, la pestaña «Cuenta regresiva» de las herramientas (sin los estilos): empezarla con un
  clic, pausarla, sumarle tiempo, elegir el fondo, qué pasa al llegar a cero y dónde sale.
- En Mac, una cuenta regresiva «Sólo en la transmisión» ya no se ve en el proyector,
  tampoco si se empieza desde su ventana; y al pausarla o sumarle tiempo no parpadea.
- Ayuda → «Qué falta en Mac»: explica en palabras simples lo que la versión de Mac todavía
  no hace, incluida la salida «En una ventana», el botón ▶ YouTube y 🖼 Imágenes.
- «Acerca de» → «Licencias de terceros»: las bibliotecas libres que lleva la versión de Mac y
  sus licencias (`THIRD-PARTY-NOTICES.md`, también dentro del `.app`, junto con los avisos
  completos de Skia, HarfBuzz y .NET).
- La Mac restaura una copia `.ecbackup` hecha en Windows 1.6 o más nuevo, con sus imágenes,
  videos y música: quedan en la carpeta `medios` y cada medio ya los usa desde ahí. Antes decía
  que no era una copia. Restaura todo en lugar de todo; elegir qué traer o sumar sigue siendo
  de Windows.
- Archivo → «Buscar archivos que faltan…» en Mac (faltaba la fila del menú): encuentra también los
  medios que la biblioteca recuerda con una ruta de Windows (`C:\…`).

- La guía de uso, la política de privacidad y el README explican la versión de Mac: cómo
  instalarla, qué teclas cambian, qué todavía no tiene y cómo pasar la biblioteca desde la PC.
- Web: guía «Cómo abrirlo en Mac» (ecclesiacast.org/mac.html): el .dmg, arrastrarlo a
  Aplicaciones, «Abrir igualmente» la primera vez y qué hacer si no se actualiza.
- Web: el botón de descargar elige según la computadora (instalador en Windows, .dmg en
  Mac con chip Apple), siempre con un enlace al otro. La web menciona la Mac recién cuando
  hay un .dmg publicado.
- Web: las descargas se cuentan por sistema («descargar-windows» y «descargar-mac-chip-apple»,
  más las aperturas de la guía de Mac), con el mismo contador sin cookies.
- «Importar canciones» ya no se puede cerrar con la X mientras importa: antes las canciones
  se seguían guardando sin que se viera y al terminar aparecía un error en la barra de abajo.
- La pregunta al bajar o importar una Biblia que ya tenés sale con el mismo estilo que los demás avisos.
- El programa pasa a .NET 10, la versión con soporte de Microsoft hasta 2028. No cambia nada a la vista.
- Por dentro, sin cambios para quien usa el programa: lo que deciden la ventana «Diseño del
  sermón» y la galería de diseños está en `SermonDesignEditor` y `LookGalleryModel` (comunes, los
  usa la Mac); las de Windows siguen como estaban y unas pruebas comparan las dos.
- Por dentro, sin cambios para quien usa el programa: las pruebas del núcleo
  ahora también corren en una Mac, y los nombres de archivo que arma el programa
  (fondos de Pixabay, instalador descargado) siguen las mismas reglas en todos los sistemas.
- Por dentro, sin cambios para quien usa el programa: lo que no dibuja (servicios, control
  remoto, avisos, carpetas) pasó a una parte común, para que la versión de Mac use la misma lógica.
- Por dentro, sin cambios para quien usa el programa: los modelos de vista (la lógica de cada
  pantalla) ya no dependen de las ventanas de Windows; piden esas cosas por medio de avisos
  y servicios, para poder pasarlos a la parte común.
- Por dentro, sin cambios para quien usa el programa: esos modelos de vista ya viven en la
  parte común, y hay pruebas nuevas que arman el programa completo sin pantalla (abrir una
  canción, proyectar, elegir un versículo, la cuenta regresiva) y corren también en una Mac.
- Por dentro, sin cambios para quien usa el programa: un juego fijo de 65 diapositivas de
  prueba (canciones, Biblia, franjas, contorno, sombra, cuenta regresiva, logo, escenario) y un
  programa que las dibuja sin mostrar nada, para comprobar que la versión de Mac corte la letra igual.
- Por dentro, sin cambios para quien usa el programa: lo que deciden y guardan las ventanas
  Papelera, Pixabay, Logos, Buscar letra en internet, Propiedades del medio, Importar canciones,
  Estilos de la transmisión, el diseñador del escenario, el diseñador de canciones y lo que la
  ventana principal recuerda de un servicio a otro (tamaños, lugares, bloques plegados)
  pasó a la parte común (con pruebas), para que la versión de Mac no tenga que repetirlo.
- Por dentro, sin cambios para quien usa el programa: la cuenta que elige el tamaño de la
  letra y dónde corta cada renglón pasó a la parte común, y la versión de Mac ya dibuja la
  diapositiva y los recuadros del escenario con esa misma cuenta, con tres fuentes libres
  incluidas (Selawik, Carlito y Anton) para cuando falta la del tema. También arma todo lo
  que va debajo y encima de la letra: el video de fondo en bucle sin cuadro negro, la imagen
  de fondo, el relleno, el logo (también en video) y el fundido entre un medio y otro. Las
  cuentas del video y del encuadre que usan las dos versiones pasaron a la parte común.
  En la versión de Mac, el aviso al pie sale en seminegrita como en Windows (antes a veces salía
  fino, según qué letra se hubiera dibujado antes) y una letra sin negrita propia, como Impact,
  se engrosa y se ensancha igual que en Windows (también la Impact que trae la Mac, que la Mac
  toma por negrita y antes no engrosaba). En la Mac, el celular ya ve las miniaturas de
  los medios (antes la Mac nunca las encontraba dentro de su carpeta). Con interlineado propio, la
  versión de Mac ya no corta la parte de abajo del último renglón y pone la letra a la misma altura
  que Windows. Con la letra alineada a la derecha, los renglones largos llegan hasta el borde como
  en Windows (antes quedaban un espacio más adentro). La diapositiva de Windows
  lee el estilo (tema más los cambios de cada diapositiva) de la misma pieza común que la de Mac.
  Las medidas de la letra de la versión nueva en Windows quedan guardadas, para que la Mac se
  compare sola con Windows cada vez que GitHub arma el programa de prueba.
- Por dentro, sin cambios para quien usa el programa: la versión de Mac dibuja las mismas 65
  diapositivas de prueba y un comparador dice caso por caso si la letra se ve igual que en Windows.
- Por dentro, sin cambios para quien usa el programa: lo que ponen a pantalla completa la salida
  y el escenario sin quitarle el teclado al operador, y lo que evita que la computadora frene el
  programa, pasó a una pieza común. La versión de Mac ya tiene sus ventanas de salida y de
  escenario (por encima de la barra de menú, en todos los escritorios, sin que la Mac se duerma)
  y un programa de prueba para llevar a una Mac con proyector; si se desenchufa el proyector, la
  salida se apaga y avisa.
- Por dentro, sin cambios para quien usa el programa: todo lo de la 1.5.0 se trajo a la versión de
  Mac. La lógica nueva (placas de nombre, música de YouTube, dividir versículos, fondos de la
  Biblia y de cada canción, canciones de Holyrics, diapositiva nueva, cambiar el PIN) quedó en la
  parte común, con pruebas. Lo que la versión de Mac todavía no muestra está anotado en
  `docs/plan-mac-fase-3.md`.
- Por dentro, sin cambios para quien usa el programa en Windows: la versión de Mac ya tiene el
  aspecto oscuro del programa (colores, botones, menús, listas desplegables, ayudas al pasar el
  mouse y barras de desplazamiento) y el menú de la ventana principal con los mismos textos y
  atajos (con ⌘ en la Mac). El programa de prueba de la Mac se ve oscuro. Un banco nuevo dibuja
  cada pantalla de Windows y de Mac sin mostrar nada, para compararlas una al lado de la otra.
- En la versión de Mac ya funcionan las ventanas chicas, con el mismo aspecto que en Windows:
  abrir y guardar archivos, las preguntas y los avisos, la edición rápida, la cuenta regresiva,
  la copia liviana de un video y la descarga de un video de YouTube. Quedan hechas, y se van a
  poder abrir desde el menú cuando esté la ventana principal de Mac, las de «Acerca de»,
  transiciones de la pantalla y enviar comentarios. Las cajas de texto de Mac todavía no marcan
  las faltas de ortografía.
- Por dentro, sin cambios para quien usa el programa en Windows: lo que deciden las ventanas de
  comentarios, cuenta regresiva, copia liviana y descarga de YouTube, y cómo se leen los números
  de los campos con − y +, pasó a la parte común (con pruebas).
- En la versión de Mac ya están hechas las ventanas de canciones, Biblias y biblioteca, con el
  mismo aspecto que en Windows: el editor de canciones, importar canciones de otro programa,
  buscar una letra en internet, importar una Biblia, bajar, exportar e importar paquetes de
  Biblias, la ayuda con los formatos, el buscador general, la papelera, Ajustes y las copias de
  seguridad. Se van a poder abrir desde el menú cuando esté la ventana principal de Mac. Por
  ahora en la Mac la letra se busca en internet por nombre o artista (no por una frase) y no se
  marcan las faltas de ortografía.
- En la versión de Mac ya está el selector de colores, y con él se puede elegir en Ajustes el
  color de fondo de los videos. Todavía no tiene el «Gotero» (tomar un color de la pantalla),
  que está sólo en Windows.
- En la versión de Mac ya está el editor de temas, con el mismo aspecto que en Windows: la
  vista previa con la caja del texto (se arrastra y se ajusta con las flechas; con ⌘, de a poco),
  las plantillas listas y el tema de una canción. Se va a poder abrir desde el menú cuando esté
  la ventana principal de Mac.
- En la versión de Mac ya están las propiedades de un medio (con la vista previa para encuadrar
  con el mouse, la ruedita y las flechas) y la configuración de una pestaña de medios, con el
  mismo aspecto que en Windows. Se van a poder abrir cuando esté la ventana principal de Mac.
- En la versión de Mac ya está la ventana de los logos de la iglesia (imagen, video o texto, con
  el encuadre desde la vista previa), con el mismo aspecto que en Windows. Se va a poder abrir
  cuando esté la ventana principal de Mac.
- Por dentro, sin cambios para quien usa el programa en Windows: lo que deciden las ventanas de
  canciones, Biblias, buscador, papelera, Ajustes y copias de seguridad pasó a la parte común
  (con pruebas).
- Por dentro, sin cambios para quien usa el programa en Windows: lo que deciden el selector de
  colores, la caja de texto del editor de temas, las propiedades de un medio, la configuración
  de una pestaña de medios y los logos pasó a la parte común (con pruebas).
- En la versión de Mac ya están los tres diseñadores, con el mismo aspecto que en Windows: el de
  canciones, el del escenario (los recuadros se arrastran con el mouse, se estiran desde las
  esquinas y se mueven con las flechas, de a 10 con Mayúsculas; Supr borra el elegido) y el de
  placas de nombre, con su vista previa animada. Se van a poder abrir cuando esté la ventana
  principal de Mac.
- En la versión de Mac el diseñador de placas de nombre muestra la placa con su entrada y su
  salida, como en Windows. La salida de la Mac todavía no las proyecta, y las placas con video
  salen sin el video.
- En la versión de Mac ya están el control desde el celular (con «Cambiar el PIN»), la salida
  para OBS o vMix (con «Cambiar el PIN de OBS»), los estilos de la transmisión y la búsqueda de
  fondos en Pixabay, con el mismo aspecto que en Windows. Los estilos no tienen vista previa
  adentro: «Ver en el navegador» abre la página de cada capa cuando la transmisión está prendida.
  Se van a poder abrir cuando esté el menú de la Mac. Los signos de borrar, editar, sin sonido y
  presentación de las ventanas de la Mac se ven dibujados de un solo color, como en Windows, y no
  como emoji de colores.
- Por dentro, sin cambios para quien usa el programa en Windows: lo que deciden las ventanas del
  celular, de la salida para OBS, de los estilos de la transmisión y de Pixabay pasó a la parte
  común (con pruebas), y «Buscar fondos en Pixabay» se abre por medio de un servicio.
- Por dentro, sin cambios para quien usa el programa en Windows: lo que deciden el diseñador de
  placas de nombre y el arrastre y las flechas del diseñador del escenario pasó a la parte común
  (con pruebas).
- En la versión de Mac, «Copiar instrucciones para una IA» (ayuda de formatos de Biblias) y
  «Abrir ubicación del archivo» (propiedades de un medio) llevan su signo dibujado de un solo
  color, como en Windows, y no el emoji de colores de la Mac.
- En la versión de Mac, al buscar otra cosa en Pixabay se dejan de bajar las miniaturas de la
  búsqueda anterior, así las nuevas aparecen antes con internet lento. «Ver más resultados» no
  corta nada. Los botones que muestran sólo un dibujo o un color tienen nombre para el lector de
  pantalla (VoiceOver).
- Por dentro: dónde va cada bloque de la ventana principal (y qué se achica) lo decide ahora una
  parte común que van a usar Windows y Mac. En Windows no cambia nada.
- En la versión de Mac (en preparación), la ventana de prueba deja su lugar a la ventana principal
  de verdad, con la misma forma que la de Windows. Por ahora tiene vacíos los lugares de la
  playlist, las diapositivas, los medios y las herramientas; las listas de prueba quedan en el
  lugar de canciones y Biblia. Las filas del menú Ver ya mueven y achican los bloques.
- En la versión de Mac, la barra de arriba es la de Windows: Black, Clear, Logo, Sin fondo, Temas,
  Escenario, Celular, Buscar, la pantalla de salida y «Poner en vivo», con sus signos de un solo
  color y el punto rojo.
- En la versión de Mac, a la derecha están el LIVE y el PREVIEW, separados o juntos como pestañas,
  con el borde rojo mientras se proyecta y, si hay un video, sus botones y un solo volumen.
- En la versión de Mac funcionan las teclas de Windows: F1 a F4, Esc, las flechas para pasar de
  diapositiva y ⌘K, ⌘F, ⌘Z y ⌘Y (en Windows siguen siendo con Ctrl). Cuándo las flechas pasan
  de diapositiva y cuándo son de la caja de texto lo decide ahora una parte común.
- En la versión de Mac, el menú ya abre todo lo que estaba hecho: Ajustes, Pixabay, el celular,
  la salida para OBS, los estilos de la transmisión, las transiciones, «Acerca de», enviar
  comentarios, la guía y «Colaborar». También eligen el diseño de aprendizaje o avanzado,
  reinician el sonido y «Salir» cierra el programa.
- En la versión de Mac, al abrir el programa por primera vez aparece «Acerca de», después el
  paquete de Biblias elegido al instalar y, si la vez anterior el programa se cerró mal, la
  pregunta para contarnos qué pasó, como en Windows.
- En la versión de Mac, al cerrar el programa aparece, cuando corresponde, la pregunta para
  dejar un comentario, igual que en Windows. Si la computadora se está apagando no pregunta.
- Por dentro: la dirección de la guía de uso y la marca de «Acerca de» de la primera vez quedan
  en la parte común. En Windows no cambia nada.
- En la versión de Mac, la ventana principal ya tiene las pestañas «Canciones» y «Biblia» arriba
  a la izquierda, con el punto rojo de lo que está en vivo. La de Canciones está completa como en
  Windows: buscar, agregar (el mismo menú), editar y mandar a la papelera, la lista con su clic
  derecho y los botones para empezar cuando no hay canciones. Un clic abre la canción y el doble
  clic o Enter la proyecta.
- En la versión de Mac está la playlist como en Windows: elegir cuál, crear, renombrar,
  duplicar y eliminar, y la lista de lo que se va a usar. Un clic muestra sin proyectar, el
  doble clic o Enter proyecta, Supr quita y deja elegido el que quedó en su lugar (en el teclado
  de la Mac es fn + borrar), y con el clic derecho se sube, se baja o se quita. Los signos de
  cada fila van dibujados de un solo color.
- En la versión de Mac, una canción se arrastra a la playlist y las filas se cambian de lugar
  arrastrándolas, con la línea que marca dónde caen. Cuando esté la barra de medios, también se
  van a poder arrastrar sus medios. Soltar archivos desde el Finder todavía no.
- Por dentro: dónde cae lo que se suelta en la playlist y cuál queda elegido al quitar una fila
  lo decide ahora una parte común. En Windows no cambia nada.
- En la versión de Mac (en preparación), lo que queda provisorio (Biblia, diapositivas y videos
  de fondo) pasó adentro de la pestaña «Biblia».
- En la versión de Mac, en el medio ya está la grilla de diapositivas como en Windows: el título
  de lo abierto, las líneas por diapositiva, el tema y el fondo de la canción, las tarjetas (con
  el borde rojo de lo que está en pantalla y la letra que se achica hasta entrar), el medio de la
  playlist que se mira antes de proyectarlo y el tamaño de las tarjetas, también con ⌘ + rueda.
- En la versión de Mac, el clic derecho en una diapositiva ofrece lo mismo que en Windows
  (editar, copiar, duplicar, eliminar, o agregar versículos a la playlist).
- En la versión de Mac están las herramientas de la canción: buscar en la letra (Enter, flechas,
  F3 y Esc), diapositiva nueva, deshacer y rehacer, y el candado del orden. Con el candado abierto
  las diapositivas se arrastran para cambiarlas de lugar; con el candado cerrado parpadea y no se
  mueve nada.
- En la versión de Mac (en preparación), lo provisorio que queda es la Biblia (en su pestaña) y
  los videos de fondo (en el lugar de la barra de medios).
- Por dentro: el menú de las diapositivas, el de los fondos, las teclas del buscador de la letra,
  dónde cae una diapositiva arrastrada y cómo se achica la letra de las tarjetas los decide ahora
  una parte común. En Windows no cambia nada.
- En la versión de Mac, la pestaña «Biblia» ya es la de Windows: las versiones (en fila o en
  lista, con ⌘+clic para sumar una segunda), «➕ Playlist» y «📥 Biblias», la caja de la cita
  (Enter proyecta, ↓ con la caja vacía abre el historial), el historial de versículos («🕘
  Historial», un clic abre el capítulo y doble clic lo proyecta), los libros en lista o en
  fichas de colores, capítulos, versículos y la búsqueda por palabras con «?». Ya no queda nada
  provisorio de la Biblia.
- En la versión de Mac, arriba de la grilla, con un capítulo abierto, están «Dividir» (los
  versículos largos en varias diapositivas) y el fondo propio de la Biblia; si no entran al lado
  del título, bajan a una fila propia, como en Windows.
- Por dentro: qué hace cada tecla en la caja de la Biblia y en el historial, cuándo el botón
  del historial se achica a «🕘 Hist.» y cuándo las herramientas de la Biblia bajan bajo el
  título los decide ahora una parte común. En Windows no cambia nada.
- En la versión de Mac está la barra de medios de Windows: las pestañas a la izquierda (con el
  🔇 de las silenciadas y la marca de lo que va encima de todo), «＋», «▶▶ continua», «🎲 al azar
  por canción», 📥 Agregar, 🎞 Fondos y 🎲, las tarjetas con su encuadre (elegidas en azul, la que
  está en pantalla en rojo), el tamaño de las tarjetas (también con ⌘ + rueda), el desenfoque y
  el sonido del fondo. Un clic proyecta, ⌘+clic o Mayús+clic sólo eligen, el clic derecho abre
  el menú de la tarjeta o de la pestaña, y ⌘A, Supr (fn + borrar) y Esc funcionan como en
  Windows. ▶ YouTube, 🌐 Web, 🖼 Imágenes, 🖥 Ventana y 🔗 (pegar un link de YouTube) todavía no
  van en la Mac: sin el navegador de adentro ni el descargador de videos no podrían terminar bien.
- Por dentro: el menú de las pestañas y de las tarjetas de medios y las teclas de la barra los
  decide ahora una parte común. En Windows no cambia nada.
- En la versión de Mac, en la barra de medios se puede arrastrar un rectángulo sobre el espacio
  vacío para elegir varias tarjetas (con ⌘ se suman a las que ya estaban; un clic en el vacío
  las suelta), y las tarjetas se arrastran a la lista del culto, justo donde marca la línea, o a
  otra pestaña para pasarlas ahí. Si se arrastra una de las elegidas, van todas juntas.
- Por dentro: qué tarjetas toca el rectángulo de selección lo decide ahora una parte común. En
  Windows no cambia nada.
- En la versión de Mac, las herramientas de texto tienen sus siete pestañas (Texto rápido, Aviso
  al pie, Placas de nombre, Resaltar, Notas, Música y Tiempos) con sus ayudas. Achicadas, quedan
  en una tira de íconos dibujados, y un clic en cualquiera las vuelve a abrir en esa pestaña.
- Por dentro: la lista de las pestañas de las herramientas con su ícono es ahora una sola para
  Windows y Mac. En Windows no cambia nada.
- En la versión de Mac está la pestaña Música: la lista de audios con ➕, ↑, ↓, A–Z y 🗑, el ▶ del
  que está cargado, el menú de cada audio, y el reproductor (repetir, posición, volumen, ⏮ ⏪ ⏯ ⏩
  ⏭). Doble clic o Enter reproduce y Supr (fn + borrar) quita de la lista. Un clic en «AUDIOS»
  achica la lista. Buscar en YouTube sólo el audio, 💾 y «Spotify u otro reproductor» todavía no
  van en la Mac, y soltar audios desde el Finder llega más adelante.
- En la versión de Mac nunca se baja ni se abre el descargador de videos de Windows.
- Por dentro: las teclas y el doble clic de la lista de audios y el menú de cada audio los
  decide ahora una parte común. En Windows no cambia nada.
- Por dentro: en la ventana principal de la Mac ya no queda nada provisorio. La barra de medios,
  las herramientas y Música tienen sus imágenes de comparación con Windows y pruebas de que
  están todos los textos y ayudas, y de que las teclas funcionan.
- En la versión de Mac están las pestañas Texto rápido, Aviso al pie, Resaltar y Notas, como en
  Windows (⌘+Enter proyecta o muestra lo escrito), y se puede resaltar señalando con el mouse
  sobre el LIVE: un clic marca la palabra, arrastrar marca la frase, Shift suma otra marca y un
  clic sobre lo resaltado la saca. Una frase escrita en Resaltar también se pinta cuando la
  diapositiva la corta en dos renglones.
- Por dentro: qué palabras se marcan al señalar sobre el LIVE lo decide ahora una parte común.
  En Windows no cambia nada.
- En la versión de Mac están las pestañas Placas de nombre y Tiempos, como en Windows: los datos
  de la placa (Enter la muestra), «Elegir…» con tus logos o un archivo, «Diseñar…», cuánto dura,
  las guardadas (doble clic para mostrar), la sección en marcha con su reloj, las secciones que
  se editan ahí mismo y el cronómetro. Una placa con video todavía no muestra el video en la
  salida de la Mac.
- Por dentro: el menú «Elegir…» de la imagen de una placa lo decide ahora una parte común.
  En Windows no cambia nada.
- Por dentro: lo que hacen en cada paso los tutoriales y el recorrido (qué se ilumina, qué
  pestaña o menú se abre, qué dice la tarjeta, las teclas y cómo queda todo al terminar) lo
  decide ahora una parte común. En Windows se ven igual.
- La versión de Mac tiene el recorrido de bienvenida (se abre solo la primera vez, y desde
  Ayuda) y los tutoriales de Ayuda → «Tutoriales», también los tuyos puestos en la carpeta
  «Tutoriales». Se saltean los pasos sobre lo que en la Mac todavía no está (YouTube, páginas
  web, imágenes de internet y otra ventana).
- En la versión de Mac, las tarjetas de Medios ahora muestran el borde rojo en la que está en
  pantalla y el relleno azul en las elegidas, y el botón «Salir al aire en la transmisión»
  muestra su antena.
- En la versión de Mac, los textos y las ayudas ahora hablan con las teclas de la Mac: dicen ⌘
  en lugar de Ctrl, «⌘ + borrar» en lugar de Supr, «Finder» en lugar de Explorador, y ya no
  nombran PowerPoint (en la Mac se abre el PDF). Lo mismo en el recorrido de bienvenida y en
  los tutoriales, que además dejan de hablar de lo que la Mac no tiene.
- En la versión de Mac, ⌘1, ⌘2, ⌘3 y ⌘4 hacen lo que en Windows hacen F1, F2, F3 y F4 (Black,
  Clear, Logo y «Sin fondo»), porque en un teclado de Mac esas teclas
  son de brillo y sonido. Están escritas en los botones y en la ayuda.
- En la versión de Mac, ⌘ + borrar saca el elemento elegido de la playlist, de la lista de
  audios, de la barra de medios y del diseñador del escenario (en Windows sigue siendo Supr).
  ⌘G va a la siguiente coincidencia al buscar en la letra y ⇧⌘G a la anterior; ⇧⌘Z rehace.
- En la versión de Mac, el menú va arriba de la pantalla, como en todo programa de Mac, con
  las mismas filas que en Windows. «Acerca de EcclesiaCast», «Ajustes…» (⌘,) y «Salir de
  EcclesiaCast» (⌘Q) están en el primer menú, el del programa. Los tutoriales que hablan de un
  menú muestran su tarjeta sin abrirlo.
- En la versión de Mac, ⌘Q y «Salir» del Dock hacen lo mismo que cerrar la ventana: si toca,
  preguntan primero, y después el programa se cierra. Mientras una ventana espera una
  respuesta no hacen nada. Cuando la Mac se apaga, el programa se cierra sin preguntar.
- En la versión de Mac, no se abren dos copias del programa sobre la misma biblioteca: si ya
  hay una abierta, la segunda la trae al frente y se va (si no puede, avisa que ya está
  abierto y dónde buscarlo). En Windows sigue como siempre.
- En la versión de Mac, se pueden soltar archivos desde el Finder sobre la barra de medios
  (se marca el borde y se agregan a la pestaña abierta) y audios sobre la lista de Música,
  como en Windows con el Explorador. Las ayudas lo vuelven a decir.
- En la versión de Mac, con la ventana minimizada, un clic en el ícono del Dock la vuelve a
  mostrar como estaba (agrandada o no).
- En la versión de Mac, Ayuda ya no muestra «Buscar actualizaciones…» ni «Buscar
  actualizaciones al abrir»: la Mac todavía no se actualiza sola, y la búsqueda no decía nada.
  Proyección tampoco muestra «Seguir la canción», aunque esté prendida a mano: en la Mac todavía
  no escucha.
- En la versión de Mac se pueden sumar PDF, como en Windows: cada página entra como una imagen
  nítida (4K), en la pestaña que elijas, y «Volver a importar en alta calidad…» también
  funciona. Las páginas las dibuja el lector de PDF que ya trae la Mac (el mismo de Vista
  Previa), sin instalar nada. Un PDF con contraseña para abrirlo avisa que hay que guardarlo
  sin ella desde Vista Previa.
- En la versión de Mac, una presentación de PowerPoint avisa enseguida que hay que pasarla a
  PDF desde PowerPoint o Keynote (Archivo → Exportar → PDF), en lugar de preguntar dónde poner
  las páginas y después fallar dejando una copia en la carpeta del programa.
- En la versión de Mac, los textos ya no le dicen «PC» a la computadora: «Modo de bajo
  rendimiento», «el nombre de la Mac» en el control desde el celular y «al reiniciar la Mac»
  en la salida para OBS.
- En la versión de Mac, la ayuda de «➕ Agregar → Buscar en internet…» ya no promete buscar
  por una frase de la letra: en la Mac se busca por nombre o artista, como dice su ventana.
- En la versión de Mac, una placa de nombre mostrada desde la pestaña «Placas de nombre» ya
  sale en el proyector y en el LIVE (antes no aparecía). Una placa con estilo «sólo en la
  transmisión» no sale en el proyector, como en Windows. La imagen de la placa sale; el video
  de una placa todavía no.
- En la versión de Mac, los resultados de «Buscar en todo» llevan su signo (canción, versículo,
  imagen, video, página) dibujado en blanco, en lugar de un emoji de colores.
- Por dentro, sin cambios para quien usa Windows: qué archivos soltados se aceptan en la barra
  de medios y en la lista de audios pasó a la parte común (`FileDrops`), y la ventana de
  Windows la usa igual que antes.
- Por dentro, sin cambios para quien usa Windows: el nombre de cada tecla según el sistema
  vive en un solo lugar (`KeyNames`), con pruebas, y las ventanas de Windows no cambian ni un
  texto ni una tecla.
- En la versión de Mac, Ajustes tiene una sección nueva, «General», para elegir el idioma del
  programa: español, português (Brasil), English o italiano. La primera vez usa el de la
  computadora; el cambio se ve la próxima vez que se abre el programa. Lo que se proyecta no
  cambia. Por ahora casi todo sigue en español: los textos se van pasando en las próximas tandas.
- Por dentro, sin cambios para quien usa Windows: la base de los idiomas (archivos de textos
  por idioma, un pseudo-idioma para encontrar textos cortados y una prueba que no deja escribir
  textos nuevos a mano en las pantallas de Mac).
- La versión de Mac (beta, para Mac con chip Apple) ya se arma lista para bajar: un `.dmg`
  con EcclesiaCast para arrastrar a Aplicaciones, con su ícono, y con todo adentro (no hay que
  instalar nada más, ni siquiera VLC). Dentro del programa van las licencias de EcclesiaCast y
  de VLC, con dónde está su código. Cada versión publicada suma el `.dmg` y un `.zip` (para la
  actualización desde adentro del programa) junto al instalador de Windows, con el mismo número.
- En la versión de Mac vuelve YouTube sin navegador: 🔗 para traer un video pegando su link (en
  la Mac se baja enseguida a la computadora, porque todavía no se puede reproducir por
  internet), «Descargar para uso local» en el clic derecho de un video de YouTube, 💾 para
  guardar un audio de YouTube, y «Buscar en YouTube (sólo el audio)» en la pestaña Música, con
  los pads por tono. El programa baja solo la versión de Mac del descargador (yt-dlp) y del
  componente que necesita para YouTube (deno), los guarda en su carpeta de datos y los
  mantiene al día; no hay que instalar nada. Si la Mac tiene ffmpeg (de Homebrew), los videos
  se bajan en 1080p; si no, en la mejor calidad que venga en un solo archivo.
- La versión de Mac se actualiza sola, como la de Windows. Vuelven «Buscar actualizaciones…» y
  «Buscar actualizaciones al abrir» (en Ayuda y en Ajustes) y el botón «⬆ Versión nueva» arriba.
  Con «Actualizar ahora» baja la versión nueva mientras seguís trabajando, comprueba que el
  archivo esté entero y, cuando cerrás el programa (o con «Cerrar y actualizar»), cambia
  EcclesiaCast por la versión nueva y lo vuelve a abrir, sin pedir «Abrir igualmente» de nuevo.
  La versión anterior no se borra hasta que la nueva está completa, y antes se guarda una copia
  de la biblioteca. Nunca aparece sola mientras se proyecta, y se puede saltear una versión. Si
  el programa está abierto desde el `.dmg` o desde Descargas, o tu usuario no puede escribir en
  Aplicaciones, lo explica y te manda a la guía o a la página de descarga. Si cancelás la
  descarga, aunque sea en el último segundo, no queda nada esperando para el cierre.
- Mac: la versión de Mac se puso al día con la 1.6 de Windows en todo lo que no es pantalla.
  Ya funcionan en Mac, entre otras cosas, la búsqueda en el himnario «Himnos y Cánticos del
  Evangelio» (también por número), el resumen de uso con los errores y la computadora, la
  seguridad nueva del control remoto y de la salida para OBS, y el menú de la pestaña de medios
  con «📡 Sacar en la transmisión».
  Las pantallas nuevas de la 1.6 (sermones, cuenta regresiva, placas nuevas, transiciones de la
  transmisión, copias con archivos) llegan a la Mac en las próximas tandas.
- Por dentro, sin cambios para quien usa el programa en Windows: los movimientos de la letra y
  del carrusel de la Mac se dibujan con un reloj propio, y sus números (cuánto se corre, se
  achica o se ve cada capa en cada momento, con las mismas curvas que Windows) están en la parte
  común, con pruebas. Las pruebas de Mac dibujan el principio, el medio y el final de cada
  movimiento sin esperar el tiempo real.
- Por dentro: pruebas de la Mac que comparan con el código de Windows cuánto se corre y se achica
  la letra, las curvas, el carrusel y dónde va el velo del brillo, y que la letra cortada a mitad
  de un movimiento (cambios rápidos, Black, Clear, cerrar la ventana) termina limpia.
- Por dentro, sin cambios para quien usa el programa de siempre: el vigía de cuelgues y traer al
  frente la otra copia pasaron a las partes que comparten las dos interfaces.

### Agregado

- **Diseñar con la forma real de la pantalla.** Si la salida principal no es 16:9 (por ejemplo una
  pantalla LED de 3:2), al abrir un editor de diseño (canciones, sermones, temas o placas) el
  programa pregunta si querés diseñar en la forma de tu pantalla o en 16:9. En las canciones y los
  sermones la respuesta queda guardada con cada uno. Arriba del lienzo un aviso dice en qué forma
  estás diseñando, con un botón para cambiarla. El lienzo, la vista previa, las miniaturas y la
  galería de diseños usan esa forma. Con una pantalla 16:9 no cambia nada.
- El título de las ventanas de diseño dice qué canción o qué sermón estás editando.
- **Imágenes y figuras en las diapositivas** (editor de canciones y sermones):
  imágenes PNG sin fondo (o JPG), rectángulos, rectángulos redondeados,
  círculos y líneas, con opacidad, delante o detrás de la letra.
  - **Sombra y borde** para imágenes, figuras, QR y tarjetas de texto; los
    cuadros de texto suman además **Tarjeta de fondo**.
  - **Repetir en todas las diapositivas** y **diseños de diapositiva propios**
    («Guardar como diseño…» / «Mis diseños»).
  - Las imágenes se copian a la carpeta del programa y van siempre en la copia
    de seguridad.
  - Las imágenes y figuras salen también en la transmisión.
- **Anuncios con QR, en Sermones:** un título grande, un texto corto opcional y un código QR grande
  que genera el programa a partir de un enlace o un texto.
  - Botón **➕ QR** de la pestaña Sermones (o **Edición → Nuevo anuncio con QR…**), y «Anuncio con
    QR…» entre los formatos de diapositiva de un sermón.
  - Cuatro diseños pensados para anuncios (Ofrenda, Bienvenida, Aviso claro y Noche), que aparecen
    en la galería de los sermones que tienen un QR. Los otros diez diseños también lo acomodan.
  - **QR guardados** con nombre, para volver a usarlos sin escribir el enlace.
  - Sale en el proyector y en la transmisión. El QR va siempre oscuro sobre blanco, con su margen.
- **Un fondo distinto para cada diapositiva de una canción.** Clic derecho en la diapositiva →
  «Fondo de esta diapositiva»: el que está en pantalla o uno de la biblioteca (imagen, video o
  YouTube). Al proyectarla el fondo cambia solo, y la siguiente sin fondo propio vuelve al de la
  canción. «Poner este fondo en todas las «Coro»» lo copia a las del mismo nombre, y la tarjeta
  lo muestra detrás de la letra. Funciona también en los sermones y viaja en las copias de
  seguridad.
- **Dos letras en un mismo verso, para destacar palabras.** Las palabras entre asteriscos, como
  `Cristo *vive* en mí`, se proyectan con una segunda tipografía (sin los asteriscos). Pedido desde
  Copiapó (Chile).
  - En el editor de la canción: elegí las palabras y tocá **Destacar** o **Ctrl+B**; otra vez, y
    se sacan. Un asterisco suelto o con un espacio pegado (`5 * 3`) se proyecta tal cual.
  - En el tema, sección Letra: **Letra para destacar** y su color. Si no elegís ninguna, esas
    palabras salen con la misma letra, más gruesa. En el diseñador de la canción, cada diapositiva
    puede tener la suya.
  - Sale igual en la pantalla, en las vistas previas, en las miniaturas y en la salida para OBS o
    vMix. El escenario, el celular y «Seguir la canción» reciben la letra sin asteriscos.
- **La pantalla completa en OBS o vMix (`/salida/pantalla`).** La dirección manda la imagen de la
  salida tal cual la ve la congregación: fondo, diseño de la diapositiva (por ejemplo los de
  Sermones), placas y videos. Los videos se ven menos fluidos y sin sonido, YouTube sale en negro y
  con la salida apagada no hay imagen. Sólo gasta recursos mientras OBS la mira.
- **Direcciones para OBS en otra PC de la red (Transmisión → Salida para OBS o vMix…).** La de otra
  PC tiene su propio recuadro, con el nombre de la PC y con el número IP, cada una con su botón
  «Copiar», y el aviso del firewall. Las capas y la pantalla completa se copian para esta PC o para
  otra. La ventana pasó a dos columnas.
- **Ocho diseños nuevos de placas de nombre («lower thirds»):** Foto y degradé, Bloques, Tarjeta con
  foto, Evento, Mensaje de hoy, Canción, Redes con QR y Elegante. Se eligen en «Estilo», en la
  pestaña Placas, y salen igual en el proyector y en la transmisión.
  - En «✏ Diseñar…» se les cambian los colores, las letras, el ícono, la forma de la imagen, la
    etiqueta, la posición, la entrada, la salida y el tamaño de toda la placa (también a las
    clásicas).
  - La pestaña Placas suma «Etiqueta» y «Enlace QR» en los diseños que los dibujan, debajo del
    estilo.
  - **Vista previa en la pestaña**, con la forma de la pantalla, y **«Tamaño»** para agrandar o
    achicar esa placa sola (se guarda con ella) sin tocar el estilo.
  - Una placa lleva imagen o QR, no los dos.
  - Toda la pestaña se desplaza junta: lo que se escribe y las guardadas.
  - Llevan imagen (no video). Si ya tenías estilos propios, los nuevos se agregan a tu lista.
- **Cada imagen y cada video con su brillo y su tinte** (clic derecho → Propiedades → «Color»). El
  brillo propio se suma al de la pestaña, y se ve en la pantalla, en PREVIEW, en LIVE y en las
  tarjetas. Al actualizar arrancan todos en cero: nada cambia solo, ni aunque el medio tuviera
  valores guardados de antes de octubre.
- **Llevar la imagen a un borde** (Propiedades → «Al borde»: izquierda, derecha, arriba y abajo).
  Al arrastrarla en la vista previa, un imán con líneas guía la sostiene centrada o contra un borde.
- **Pantallas LED de cualquier tamaño (Ajustes → Pantallas → «Pantalla LED»).** Las controladoras
  reciben 1920×1080 y muestran sólo un rectángulo del tamaño de la pantalla (por ejemplo 1152×768).
  Escribís ese tamaño, y si hace falta dónde empieza, y la imagen va ahí con su forma: el resto de
  la salida queda negro. El panel LIVE toma la misma forma. Se guarda por cada salida.
  - **Patrón de prueba:** un borde rojo, las esquinas, una grilla y un círculo, con el tamaño en el
    medio. Si falta un lado, la imagen está cortada o corrida para ese lado; si el círculo se ve
    ovalado, la controladora estira la imagen. En los números, ↑ y ↓ suman o restan 1 (con Shift, 10).
  - **La letra toma la forma de la pantalla.** La letra, la Biblia, las placas de nombre, la cuenta
    regresiva y los avisos ya no se arman sobre un 16:9 fijo: en una LED de 3:2 la letra sale más
    grande, y en una pantalla ancha (2,5:1) el fondo y la letra llegan de punta a punta. Lo mismo
    con un monitor que no es 16:9 (por ejemplo 16:10) y con la ventana flotante. Las miniaturas de
    las diapositivas, PREVIEW, LIVE y el espejo de la pantalla de escenario toman la misma forma.
    Los cuadros que dibujaste en un diseño se estiran a la pantalla sin cambiar el tamaño de su
    letra.
  - **Cada salida con su forma.** La pantalla de escenario ya no copia la forma de la LED: toma la
    de su monitor, y también puede tener su propia área («Ajustar: La pantalla del escenario»). Sus
    cuadros se estiran a esa forma, y el cuadro «Igual a la pantalla principal» arma la letra con
    la forma del cuadro, sin barras.
  - **Dónde va la LED, de una lista:** arriba a la izquierda, al centro o a la derecha, en el medio
    o abajo. «Desde la izquierda» y «Desde arriba» se calculan solos, y si después cambiás el
    tamaño la imagen se queda en ese lugar.
- **Transmisión horizontal o vertical (Transmisión → Salida para OBS o vMix…).** Elegís
  «Horizontal 16:9» o «Vertical 9:16», aparte de las pantallas. En vertical la página de OBS
  (/salida y las demás) arma la letra, las placas, la cuenta regresiva y los medios en un 9:16:
  en OBS la fuente va en 1080×1920. La pestaña TRANSMISIÓN y la Multivista toman esa forma.
- **Diapositiva de título y diapositiva final en las canciones** (pedido del formulario): en
  Ajustes → Canciones, dos casillas apagadas de entrada. Una suma al principio de cada canción una
  diapositiva con el título y el autor; la otra, al final, una vacía donde se ve sólo el fondo. Las
  pone el programa al abrir la canción y no se guardan en la letra: al apagar la casilla
  desaparecen de todas. Los sermones no las llevan.
- **Videos de YouTube en 1080p con un botón.** Si falta ffmpeg, la ventana de la descarga muestra
  «Activar 1080p»: el programa lo baja solo (unos 110 MB, una única vez) y empieza el video de nuevo en
  la mejor calidad. También sirve para las copias livianas y los GIF animados. Si no se puede bajar, el
  video sigue en calidad baja (por lo general 360p).
  - El archivo lleva la calidad en el nombre, «Título (1080p)»: si ya tenías el video en una calidad
    menor, el nuevo se baja aparte y el anterior queda como estaba.
  - La ventana de la descarga muestra el porcentaje, que no se veía.

### Cambiado

- **La ventana «Salida para la transmisión» es más ancha que alta:** dos columnas (la dirección y
  las capas a la izquierda; la forma, el PIN y los estilos a la derecha), para que entre en
  pantallas bajas sin cortarse.
- **Pestaña Placas de nombre: un solo scroll para todo**, del nombre hasta las placas guardadas
  (antes sólo corría la lista de guardadas).
- **La vista previa de «Propiedades del medio» tiene la forma de la pantalla.** El rectángulo
  blanco ya no es siempre 16:9: en una LED de 3:2 (o una pantalla ancha) se ve con esa forma, así
  que las barras, el recorte de «Rellenar» y el estirado se ven como van a salir. En un video,
  **▶ Reproducir** lo muestra moviéndose ahí mismo, siempre sin sonido y con el recorte elegido.
- **A− y A+ para el versículo en vivo.** Arriba de los versículos, al lado de «Dividir»: agrandan o
  achican la letra del versículo proyectado sin tocar el tema de la Biblia, para que un versículo
  corto no se vea chico. El número del medio dice el tamaño (100 % es el del tema) y un clic en él
  vuelve al tema. Dura mientras sigas en el mismo capítulo; el primer versículo de otro sale al tamaño
  del tema. Si el versículo no entra, se achica solo como siempre. Se ve igual en la pantalla, en las
  vistas previas, en la copia de la pantalla del escenario y en la transmisión (OBS / vMix).
- **La placa de nombre y el texto rápido, juntos.** Ahora podés poner el nombre de quien predica
  en una placa y el tema del mensaje con «Texto rápido»: el texto se acomoda arriba de la placa (y
  se achica si no entra), sin taparse. Proyectar el texto rápido ya no saca la placa, y poner una
  placa ya no esconde el texto rápido. Se ve igual en la pantalla, en las vistas previas, en la
  copia de la pantalla del escenario y en OBS. Las canciones y la Biblia siguen igual: la placa las
  esconde, y proyectarlas la saca.
- **El panel LIVE muestra las transiciones igual que la pantalla de proyección.** Antes cambiaba
  siempre de golpe, y parecía que el fundido del tema no andaba aunque en la pantalla de proyección
  sí se veía. Con el «Modo PC de bajo rendimiento» prendido corta igual que la pantalla de proyección.

### Corregido

- La cuenta regresiva sólo corre si está en vivo, en la pantalla o en la transmisión. Con la salida
  apagada (o si la cuenta no sale en ningún lado) queda detenida y sigue desde ahí al prenderla. La
  cuenta «hasta una hora» (por ejemplo 10:30) sigue el reloj como antes.
- El panel del centro a veces no seguía a la pestaña elegida: volvía vacío o con la Biblia si el
  buscador escondía la última canción abierta, y el ícono «Canciones» de la columna achicada no
  la traía de vuelta desde Sermones.
- **El fondo propio de una canción ya no queda en negro** al volver a proyectarla después de un
  video «encima de todo»: al sacarse el video, la canción vuelve a poner su fondo.
- **El desenfoque se ve igual en LIVE, PREVIEW, la Multivista y «Propiedades» que en la pantalla.** Antes las
  vistas chicas lo mostraban mucho más fuerte de lo que salía.
- **La Multivista ya no queda tapada:** si está en la pantalla de la salida o del escenario, vuelve sola a la tuya.
- **La cuenta regresiva ya no prende la salida sola.** Si llega la hora con la salida apagada, el video, el fondo
  o el anuncio elegido para el final no se pone, y la barra de abajo lo dice.
- **Al cambiar un pasaje, el programa avisa antes de perder lo que agregaste.** Si un versículo queda afuera y su
  diapositiva tenía un QR, una imagen o un texto tuyo que no está en otra, pregunta antes de sacarla.
- **YouTube:** si pegás otra vez el link de un video que quedó sin bajar, el programa ofrece descargarlo en vez
  de decir sólo que ya estaba.
- Los avisos con opciones largas (el nombre de un documento, por ejemplo) ya no se cortan.
- **Cambiar rápido una placa de nombre por otra ya no la deja invisible.** Si mostrabas una placa
  mientras la anterior todavía se estaba yendo, la nueva desaparecía con ella; ahora entra y se ve.
- **Editar la letra ya no pierde las diapositivas que sólo tienen imagen**, y cada diseño sigue a
  sus palabras aunque agregues, partas, saques o corrijas párrafos, también todo a la vez. Una canción
  que es sólo de imágenes también se puede abrir y guardar. Al unir dos párrafos, si uno solo tenía
  diseño, queda ése.
- **Una diapositiva con letra agregada desde el diseño («Nueva») ya no les pasa su nombre** a los
  párrafos numerados que la siguen al guardar la letra.
- **«Aplicar formato a todas» ya no cambia el fondo propio** de las demás diapositivas.
- **Sacar el patrón de prueba ya no apaga la salida ni el escenario** si mientras tanto proyectaste
  algo, diste play a un video o a una imagen con tiempo, pusiste, pausaste o seguiste una cuenta regresiva,
  mandaste notas al escenario o los prendiste vos. Tampoco si adelantaste el video, elegiste otro logo,
  la cuenta sale sólo en la transmisión o le tildaste «📡 Sale en la transmisión». Y si lo que cambió fue solo (terminó una imagen, un video o
  la cuenta, «Seguir la canción» pasó de diapositiva, se redibujó la que estaba), la salida que prendió
  el patrón se apaga con él.
- **Cerrar una ventana que estabas proyectando, o apagar «🔴 En vivo» de una página web, con la salida apagada, ya
  no prende la salida.**
- **«Destacar» ya no marca los títulos de sección** (`[Coro]`) ni deja asteriscos sueltos, y apretado
  otra vez saca el destacado de varios renglones.
- **«Restablecer diapositiva» ya no borra** las imágenes, figuras, el fondo propio ni los cuadros con
  su texto o su QR, y no vuelve el diseño guardado antes. En un sermón, el enlace de un QR ya no
  aparece escrito como título.
- **Poner un diseño de «Mis diseños»** pregunta antes si va a sacar imágenes o figuras, y ya no pierde
  un texto o un QR cuando el diseño tiene en ese lugar un cuadro del otro tipo.
- **Cambiar o rehacer un pasaje** conserva el fondo propio, las imágenes de cada diapositiva y los
  cuadros puestos a mano, también al pasarlo al formato de la Biblia o al poner otros versículos,
  tengan o no la misma cantidad por diapositiva. Si no queda ningún versículo del anterior, lo de cada
  diapositiva (cuadros, QR, imágenes, fondo) pasa a la que ocupa su lugar, y lo que sobra, a la última (de
  varios fondos queda el primero).
- **«Aplicar formato a las de este tipo» y «Pegar formato»** ya no convierten un cuadro de texto en un QR, y la
  cita toma el formato de la cita aunque haya un QR antes que ella.
- **La actualización espera** si el antivirus tiene abierto el instalador recién bajado, en vez de decir
  que no se pudo descargar.
- **Abrir el programa cuando ya está abierto como administrador** avisa que ya está abierto, en vez de dar error.
- **Al apagar Windows o al instalar una versión**, el programa se cierra sin quedarse preguntando por los comentarios.
- **«Tamaño de la caja (%)» ya no deforma** imágenes y círculos en pantallas que no son 16:9.
- **Las líneas y los logos chicos ya no se agrandan** al escribir su X o Y ni al agarrar una esquina.
- **Las imágenes que no se pudieron leer o que no se guardaron ya no quedan en la carpeta**, y si
  una imagen parece incompleta el programa avisa antes de agregarla. Cancelar no borra una que usa otra canción.
- **Con un nombre de diseño ya usado, Esc cancela** en vez de guardar un segundo diseño.
- **«▶ Reproducir» en «Propiedades del medio»** muestra el desenfoque como en la salida, no mucho más borroso.
- **Escribir «NaN» o «Infinity»** en un campo de números ya no se toma como valor.
- **Arrastrar una diapositiva con «Líneas por diapositiva» la dejaba en otro lugar.** Con las
  estrofas partidas en varias tarjetas, el lugar se contaba por tarjetas y no por estrofas, y la
  diapositiva caía corrida. Ahora cae donde marca la raya.
- «Buscar fondos en Pixabay»: un video con un tamaño disparatado ya no puede cerrar el programa al
  pasarle el mouse por encima; se queda la miniatura.
- **Cambiar la pantalla del escenario con el escenario prendido lo mueve en el momento.** Antes, elegir
  otra pantalla en el ▾ al lado de 🎭 (o en Ajustes → Pantallas) no hacía nada hasta apagar y volver a
  prender el escenario, y recién ahí se guardaba la elección. Ahora se mueve ahí mismo y queda guardada
  para la próxima vez. Si la pantalla elegida es la misma de la salida, avisa y el escenario se queda
  donde estaba.
- **Control desde el celular y salida para OBS: una página web ajena ya no puede mandar órdenes.** El
  servidor sólo responde si se lo llama por una dirección IP, por «localhost» o por el nombre de la PC,
  y sólo acepta órdenes de sus propias páginas. Si usabas otra dirección (por ejemplo un nombre puesto
  en el router), cambiala por la IP o por el nombre de la PC.
- **Control desde el celular y salida para OBS: es mucho más difícil frenar el programa desde la red.**
  Tienen tope el tamaño de cada pedido, el tiempo para recibirlo y para entregar la respuesta, y la
  cantidad de conexiones a la vez; las búsquedas desde el celular se hacen de a una.
- **Control desde el celular y salida para OBS: más difícil adivinar el PIN.** Ahora se bloquea al
  quinto PIN distinto equivocado, aunque lleguen todos seguidos, y hay un tope entre todos los
  equipos (los que ya habían entrado siguen funcionando). Acertar el PIN de OBS ya no borra los fallos
  del PIN del celular.
- **Una copia hecha en una Mac se restaura bien en Windows.** Sus imágenes, videos y música que no
  vienen adentro cuentan como «archivos que faltan» y se pueden buscar en una carpeta (antes no
  aparecían). Un nombre con acento escrito en la Mac («Canción») ahora es el mismo que el escrito
  en Windows: al sumar una copia se reconoce como repetido, y «Buscar archivos que faltan…» lo
  encuentra en la carpeta. Un archivo de la Mac con un signo que Windows no acepta en un nombre
  («¿Quién es?.jpg») ya no hace fallar toda la restauración: llega como «¿Quién es_.jpg». Sumar
  dos veces la misma copia de la Mac no repite sus medios. Ningún archivo de una copia, por raro
  que sea su nombre, puede quedar fuera de la carpeta `medios` del programa.
- La ayuda de «Buscar en internet…», en el menú de agregar canciones, nombra también el himnario.
- Reordenado (sin cambios para quien usa el programa en Windows): la línea de la Mac trae main
  (1.6.x) y lleva a la parte común lo que se puede compartir: el lector de canciones de PowerPoint,
  el aviso de poco espacio, las copias de los ajustes de la transmisión, los menús de sermones y de
  medios, el diseño de la ventana (barra compacta, alto de LIVE y PREVIEW) y casi 200 textos nuevos
  a `Textos.resx`.

## [1.6.2] - 2026-12-11

### Agregado

- **El instalador muestra la política de privacidad y deja elegir si se cuenta el uso.** Una página
  explica qué manda el programa a internet, y una casilla («Contar en forma anónima que se usó el
  programa») viene tildada: si la destildás, el programa arranca con el conteo apagado. Se sigue
  cambiando en Ajustes → Actualizaciones, y una actualización no pisa lo que ya elegiste.

## [1.6.1] - 2026-12-11

### Agregado

- **Presentaciones y sermones**, en su propia pestaña («Sermones», al lado de Canciones y Biblia).
  Con «➕ Nuevo» le ponés un nombre y se abre el editor de diseño, ya con la diapositiva del título.
  Se proyectan, van a la playlist, tienen su tema y su fondo, y entran en la papelera y en las
  copias de seguridad como las canciones, sin mezclarse con ellas.
  - **Formatos al agregar una diapositiva** (en el editor y arriba de la grilla): título; título y
    texto; título y puntos; título, puntos y texto; versículos de la Biblia; o en blanco. Los
    cuadros ya vienen acomodados. «Versículos de la Biblia…» te pregunta el pasaje en vez de crear
    una diapositiva vacía (sólo sin ninguna Biblia instalada queda para escribirlo a mano).
  - **Galería de diseños con vista previa**, como las plantillas listas de Temas: cada tarjeta es
    tu sermón dibujado con ese diseño (letra, colores y de qué lado van los títulos). Pasás el mouse
    y lo ves grande; abajo, otras diapositivas del mismo sermón (título, puntos, versículo) con ese
    diseño, y un clic en una la muestra en todas las tarjetas. Si al sermón le falta un título, unos
    puntos o un versículo, aparecen de ejemplo. Una marca verde dice cuál está puesto, y el que tenía
    queda marcado «Como estaba» para volver. Se abre con **🎨 Diseño** (abajo en el editor del
    sermón, con el nombre del que está puesto) o con clic derecho → «Diseño del sermón…». Desde el
    editor se ve enseguida en las diapositivas y queda al guardar; desde el clic derecho se guarda
    al tocar «Usar». «✏ Retocar el diseño…» abre el editor del diseño del sermón (abajo).
    Las diapositivas que agregues después salen con el mismo diseño.
  - **Diez diseños nuevos** (Amanecer, Cartel, Mar profundo, Bosque, Vino, Alto contraste, Atardecer,
    Pizarra, Pergamino y Luz): fondos en degradé, títulos con una raya o una barra de color, sobre
    un cuadro semitransparente o en un bloque de color, letras con carácter y buen contraste para
    leer de lejos. El diseño ahora decide también dónde va y de qué tamaño es cada cosa.
  - **Editor del diseño del sermón** («✏ Retocar el diseño…» en la galería y en el editor, o clic
    derecho → «Retocar el diseño del sermón…»). Se retocan uno por uno los tres tipos de
    diapositiva (título, puntos y versículo), cada uno con su vista previa: para el título, los
    puntos, el versículo y la cita, la letra, el tamaño, el color, la alineación, el lugar (más
    arriba o más abajo, ancho y alto), un cuadro de color detrás y una raya al costado o debajo. Y
    para todo el sermón el fondo: un color, un degradé o **sin fondo** (para usarlo sobre la cámara
    o un video). Lo retocado se pone en todas sus diapositivas de cada tipo, sin tocar lo escrito.
    Una **línea punteada** marca en la vista grande dónde empieza y termina cada cuadro (el que
    estás tocando, resaltado), así se ve qué cambia con el ancho, el alto o «Arriba ↕ abajo»; no
    sale en la pantalla ni en las miniaturas.
  - **Diseños propios:** al terminar de retocar elegís **Usar sólo en este sermón** («(retocado)»)
    o **Guardar como diseño nuevo…**: con un nombre, queda en la galería de todos los sermones, en
    «Tus diseños», donde se puede renombrar o borrar. Se guardan en la biblioteca y entran en la
    copia de seguridad; borrar uno no cambia los sermones que ya lo tienen.
  - **El botón del fondo** arriba de la grilla ya no dice «Sin fondo propio» en un sermón cuyo
    diseño trae color o degradé: dice «🎨 Fondo del diseño: degradé» (o color, o imagen). Lo mismo
    una canción con tema propio con fondo («🎨 Fondo de su tema: …»).
  - **Plantilla «Tercio superior»** en Temas y en la galería de canciones: la letra en una franja
    arriba, sin fondo y con contorno, para dejar libre la parte de abajo de la imagen. Sin la
    leyenda del nombre y el autor, como las demás.
  - **Versículos de la Biblia:** «➕ Diapositiva» → «Versículos de la Biblia…». Escribís el pasaje
    («Juan 2:3-7»), cuántos versículos van en cada diapositiva y su formato: **el del sermón** (su
    diseño, con la cita en un cuadro aparte) o **el de la Biblia** (como se proyecta desde la
    pestaña Biblia, con su tema y la cita abajo). Si el pasaje no existe, te dice por qué («Salmos
    tiene 150 capítulos: no hay capítulo 170») y te deja corregirlo. Está también en «➕ Nueva
    diapositiva» del editor.
  - **Versículos en dos versiones:** en esa misma ventana podés elegir una segunda Biblia, y cada
    diapositiva muestra el versículo en las dos, como la pestaña Biblia con dos versiones
    («[RV1909] …» y debajo «[BLM] …»). Funciona con el formato del sermón y con el de la Biblia; la
    pestaña «Versículos» lo muestra («RV1909 + BLM») y lo conserva al extender o editar el pasaje.
  - **Elegir la versión principal** de los versículos: la ventana tiene **«Versión»** además de la
    segunda, con todas las Biblias instaladas, sin cambiar la de la pestaña Biblia. La segunda no
    puede ser la misma. Se acuerda de las dos que elegiste la última vez, también al volver a abrir
    el programa, y se cambia después con «✏ Editar pasaje…» (rehace las diapositivas del pasaje).
  - **Cada versión en su cuadro, con su letra:** con dos versiones, la segunda va en un cuadro
    propio debajo de la primera, así se les cambia la letra, el tamaño, el color y el estilo por
    separado. En el editor se llaman «Versión RV1909» y «Versión BLM». La segunda se achica sola
    para entrar en su cuadro. Se conserva al extender, rellenar o editar el pasaje (las
    diapositivas nuevas salen con la letra de la primera), al cambiar de formato, al poner un
    diseño y al restablecer. «Copiar formato / Pegar formato» y «Aplicar formato a las de este
    tipo» pasan la letra de cada versión a su versión. Los versículos con dos versiones de la
    1.6.1-prueba.8 se siguen viendo igual; al abrir el sermón en el editor y guardar, pasan a tener
    cada versión en su cuadro.
  - **Los versículos, adentro del editor del sermón:** la pestaña «Versículos» (a la derecha, al
    lado de Texto y Caja, sólo cuando la diapositiva elegida es de un versículo) muestra cada pasaje
    con sus diapositivas. Desde ahí sacás un pasaje o una diapositiva, agregás otro pasaje y lo
    extendés: «＋1 antes» y «＋1 después» primero rellenan lo que falta adentro del pasaje (si
    sacaste el 23:2, vuelve) y después suman el de afuera. «✏ Editar pasaje…» (o doble clic en el
    pasaje) cambia la cita, cuántos versículos van en cada diapositiva y el formato; lo que ya
    tiene queda como está. El formato del pasaje también se cambia ahí mismo, entre el del sermón
    y el de la Biblia. El texto de un versículo no se edita (es el de la Biblia), ni ahí ni en el
    lienzo; la cita y el formato sí. Los versículos agregados con la prueba anterior también
    aparecen. Una diapositiva de versículo todavía sin pasaje también muestra la pestaña, y
    «➕ Agregar pasaje…» la llena.
  - **Copiar el formato de una diapositiva a otras del mismo tipo** (un título a otro título, un
    versículo a otro versículo, unos puntos a otros puntos): clic derecho → «Copiar formato» y
    después «Pegar formato» o «Pegar formato en todas las de…», en la grilla y en la lista de
    diapositivas del editor. Pasan los cuadros, la letra, los colores y los lugares; lo escrito no
    se toca. En el editor del sermón, «Aplicar formato a las de este tipo» hace lo mismo con la
    diapositiva elegida.
  - **Viñetas y números:** «• Viñetas» y «1. Números» ponen o sacan la marca; escribiendo, Enter
    agrega la siguiente.
  - **Un punto como diapositiva de título:** clic derecho en la diapositiva → «Separar un punto
    como diapositiva de título». Los puntos separados quedan en el orden de la lista, aunque los
    separes salteados.
  - **«Restablecer diapositiva»** en un sermón la devuelve a su formato (título, título y texto,
    puntos, versículo) con el diseño del sermón, sin borrar lo que escribiste.
  - **En la transmisión (OBS o vMix)** ahora sale también el título y la cita, no sólo el texto.
  - **Estilo propio en la transmisión:** en Transmisión → Estilos de la transmisión… hay una
    pestaña **Sermones**, como las de la Biblia y las canciones (las transiciones son las mismas
    que las de las canciones). Y tienen su propia dirección para OBS, `/salida/sermones`.
- **El tema de una canción, eligiéndolo con vista previa.** El botón **🎨 Tema** de la canción
  (arriba de la grilla), el clic derecho → «Tema de esta canción…» y el botón nuevo **🎨 Tema**
  del editor de la canción abren una galería con la canción dibujada en cada opción: el tema
  principal, tus otros temas y las plantillas listas de Temas (Clásico, Claro, Sobre video, Tercio
  inferior, Franjas…). Pasás el mouse y la ves grande, con otras partes de la canción (verso,
  coro…) abajo. «Tema principal» la deja siguiendo al principal, como hasta ahora; una plantilla
  pasa a ser su tema propio. «✏ Retocar letra, colores y fondo…» abre el editor de temas, como
  antes.
  - **Las plantillas vienen sin la leyenda** del nombre de la canción y el autor (se vuelve a poner
    en Temas → Leyenda) y varias tienen ahora un fondo en degradé. Se agregó «Aurora».
  - **«Sin fondo»** abajo en la galería (de canciones y de sermones): todas las opciones sin su
    fondo, para usarlas sobre la cámara o un video. Si la elegida es el tema principal u otro tema
    tuyo, queda como tema propio de la canción (el tema en sí no cambia).
  - **La galería muestra el fondo propio de la canción** (la imagen, o un cuadro del video) detrás
    de cada opción, como va a salir. Sin fondo propio, lo que no tiene fondo se ve a cuadros.
- **Degradé en el fondo de los temas:** Temas → Fondo → «Degradé hacia un segundo color», de
  costado, de arriba abajo o en diagonal.
- **Elegir qué sale en la dirección general de la transmisión** (`/salida`). En Transmisión →
  Salida para OBS o vMix… tildás qué querés ahí: Biblia, canciones, sermones, anuncios (texto
  rápido, imágenes, videos, aviso al pie y cuenta regresiva) y placas. Así no hace falta pegar una
  dirección para cada cosa. Al principio sale todo, como antes, y las direcciones separadas siguen
  igual. La primera vez que abrís esa ventana, un aviso cuenta el cambio.
- **Restaurar una copia sin perder lo que tenés.** Al restaurar elegís qué traer (canciones,
  sermones, Biblias, temas, playlists y cada pestaña de medios) y si se **suma** a tu biblioteca o
  la **reemplaza**. Sumar no borra nada: si algo de la copia ya está con el mismo nombre, te lo
  muestra y elegís traerlo como copia, reemplazar el tuyo o no traerlo (los iguales vienen marcados
  para no traerlos, y hay un botón para todos). Las imágenes y los videos se comparan con su
  miniatura, su fecha y lo que pesan. Las playlists llegan con sus canciones, pasajes y medios, y
  las canciones con su tema propio. Antes de cambiar nada, la biblioteca que tenías queda guardada
  aparte. El resumen de la copia cuenta los sermones aparte de las canciones.
  - **Filtros en la lista de lo que ya tenés.** Arriba de la lista elegís el tipo (canciones,
    sermones, Biblias, temas, cada pestaña de medios, logos, música, con cuántas hay de cada uno),
    «Sólo las distintas», «Sólo las iguales» o las dos, y buscás por nombre (sin importar tildes ni
    mayúsculas). Arranca mostrando sólo las distintas, que son las que hay que decidir. Los botones
    dicen sobre cuántas actúan («Con todas (141):» o «Con las 4 que se ven:») y cambian sólo las que
    se ven; el resumen de abajo sigue contando todas.
- **Buscar archivos que faltan** (Archivo → Buscar archivos que faltan…): si la biblioteca no
  encuentra imágenes, videos o música, elegís una carpeta o un pendrive y EcclesiaCast los busca
  por su nombre, también en las carpetas que tenga adentro. Sirve para las copias viejas y para
  cuando movés tus archivos de lugar.
- **Supr borra la diapositiva elegida** en canciones y sermones, como clic derecho → «Eliminar».
  Con el orden trabado (🔒) pregunta antes. Mientras escribís en un cuadro, Supr borra letras como
  siempre. **También adentro del editor** de canciones y de sermones: en su lista de diapositivas,
  Supr borra, el clic derecho tiene «Duplicar» y «Eliminar», y se arrastra una diapositiva a otro
  lugar. Nada queda hasta «Guardar».
- **Supr sobre una canción o un sermón de la lista** de la izquierda pregunta si mandarlo a la
  papelera, como clic derecho → «Eliminar». Después queda elegida la de abajo. Mientras escribís en
  el buscador, Supr borra letras como siempre.
- **Un candado del orden para las canciones y otro para los sermones.** Destrabar un sermón para
  acomodarlo ya no deja destrabadas las canciones. La primera vez, los sermones arrancan como
  estaba el candado.
- **Pixabay: vista previa de los videos.** Al dejar el mouse sobre un video encontrado, se
  reproduce sin sonido en la misma tarjeta; al sacarlo vuelve la miniatura. Usa la versión chica
  que da Pixabay (unos pocos MB, no el video entero) y no escribe nada en el disco. Con internet
  lento queda la miniatura hasta que llega.
- **Carrusel de medios.** Una pestaña nueva, **«Carrusel»**, ya armada para pasar sola sus imágenes
  y videos: arrastrás los anuncios, hacés clic en uno y siguen solos, en orden, 10 segundos cada
  imagen (los videos hasta que terminan), con un fundido entre uno y otro, a pantalla completa.
  Aparece una sola vez, también en los programas que se actualizan; si ya tenías una pestaña con ese
  nombre no se toca, y si la borrás no vuelve. Vacía, dice qué hacer. Cualquier pestaña puede ser un
  carrusel: clic derecho → **Configurar…** → **▶ Carrusel: pasar los medios solos** (en orden o al
  azar), y la pestaña lo muestra con un **▶**.
  - **Animación entre un medio y el siguiente**, elegida en esa misma ventana: ninguna (corte),
    fundido, deslizar o acercar suave, y cuánto dura (de 0,3 a 3 segundos). Funciona igual con
    imágenes y con videos. Con «bajo rendimiento» prendido es un corte, para no cargar la máquina.
  - **Con «Apagar salida» (Esc) el carrusel se para.** Ya no vuelve solo con el siguiente al
    cumplirse el tiempo de la imagen: queda parado hasta que pongas de nuevo un medio de la pestaña,
    y desde ahí sigue. Lo mismo si proyectás otra cosa o sacás el fondo (F4).
- **La ventana «Configurar…» de cada pestaña de medios, ordenada.** Clic derecho en la pestaña →
  **Configurar…**: ahora en dos columnas de recuadros, sin barra para desplazarse (entra en una
  pantalla de 1366×768). A la izquierda, **Dónde va** (fondo, primer plano o como diga cada medio),
  **Sonido y transmisión** y **Brillo**; a la derecha, **Carrusel** y **Presentación**. Cada opción
  trae una explicación corta. Se suma **«📡 Sale en la transmisión (OBS o vMix)»**, que es la misma
  casilla «📡 en transmisión» de arriba de Medios y del clic derecho en la pestaña: lo que cambies
  en un lugar se ve en los otros.
- **Brillo de los medios, por pestaña**, para que resalte la letra. Abajo de Medios, al lado del
  desenfoque, **«Brillo − 0 + ✕»**: menos de 0 oscurece el medio que está en pantalla y más de 0 lo
  aclara (de −100 a +100). Queda guardado en la **pestaña**, no en el medio: todos los medios de
  «Fondos», por ejemplo, salen igual de oscuros. También se cambia en clic derecho en la pestaña →
  **Configurar…** → «Brillo de todos sus medios». Funciona igual con imágenes, videos y YouTube, y
  se ve en la vista previa, en el EN VIVO, en la multivista, en el escenario y en las tarjetas de
  la grilla que muestran el fondo propio de la canción o de la Biblia. No cuesta nada a la máquina:
  es un velo negro o blanco por encima del medio y por debajo de la letra. En la transmisión (OBS,
  vMix) no se usa: ahí los fondos no salen, y los medios que salen lo hacen solos, sin letra encima.
  El desenfoque, en cambio, sigue quedando en cada medio.
- **Logo de EcclesiaCast de fábrica.** Todas las instalaciones, nuevas y las que se actualizan,
  reciben **una sola vez** el logo de EcclesiaCast con el nombre (el ícono y la palabra), como
  opción nueva **al final de la lista**, aunque ya tengan logos propios. No cambia el logo que
  tenías elegido: sólo queda elegido si no había ninguno, así **Logo (F3)** muestra algo prolijo
  desde el primer día. Si lo borrás en *Administrar logos…*, no vuelve.
- **La ventana de YouTube arranca sin sonido.** Mientras buscás un video no suena encima de lo
  que se proyecta. Arriba, el botón **🔇 Sin sonido** la prende (**🔊 Con sonido**) si querés
  escuchar.
- **Fondo de color o degradé** para la Biblia, cada sermón y cada canción. En el botón del fondo,
  arriba de la grilla, **«Color o degradé…»** abre un selector chico: un color liso o un degradé de
  dos colores con su dirección (de arriba hacia abajo, de izquierda a derecha o en diagonal), con
  vista previa. Trae colores pensados para el proyector (oscuros y profundos, para que la letra
  blanca resalte, y además crema y blanco para temas de letra oscura), degradés listos, y «Otro
  color…» para cualquier otro. Queda como su fondo propio, igual que una imagen o un video de
  Medios: le gana al fondo del tema y, al proyectar, saca la imagen o el video que esté en pantalla
  para que se vea. Se ve igual en la pantalla, la vista previa, el EN VIVO, las tarjetas de la
  grilla y la galería de diseños. El botón dice **🎨 Fondo: color** o **🎨 Fondo: degradé** (en la
  Biblia, **🎨 Biblia: color** o **🎨 Biblia: degradé**). Elegir una imagen o un video lo
  reemplaza, y **«Quitar el fondo propio»** lo saca. Entra en la copia de seguridad, y al duplicar
  una canción o un sermón la copia sale con su fondo propio.
  La ventana va en **dos columnas** (la vista previa a la izquierda y los colores a la derecha) con
  **Cancelar** y **Usar este fondo** siempre abajo: al elegir «Degradé» ya no se sale de la pantalla,
  ni en una de 1366×768. Si crece, se acomoda sola; si aun así no alcanza, sólo la columna de los
  colores se desplaza.
- **Arrastrar para ordenar los medios de una pestaña.** En la barra de medios, arrastrás una tarjeta
  (o varias elegidas) a otro lugar de la misma pestaña: una **raya de color** marca entre qué dos
  tarjetas cae, y al soltar queda ahí. Ese orden queda guardado y es el que sigue el **carrusel «en
  orden»**. Lo nuevo que agregás entra al final de su pestaña, y un medio que llevás a otra pestaña
  también queda al final de esa. Arrastrar archivos desde el Explorador, a la playlist o a otra
  pestaña sigue igual.

### Cambiado

- **La lista de pestañas de Medios se puede ensanchar o angostar** arrastrando su borde derecho,
  así entran los nombres largos. Queda guardado; doble clic en el borde vuelve al ancho de siempre.
- **Los controles del video debajo del LIVE quedan siempre en su lugar.** Antes desaparecían al
  proyectar la Biblia o una letra sin fondo y el cuadro LIVE se agrandaba de golpe; ahora quedan
  apagados (grises) mientras no hay video y el cuadro no cambia de tamaño. Son más bajos y ocupan
  dos filas: arriba ⏮ ⏪ ▶/⏸ ⏩, el botón **🔊/🔇** (suena o silenciado) y la barra del
  volumen, que ocupa lo que sobra; abajo, sola, la **barra de avance** de punta a punta, con el
  tiempo. Entran también en monitores chicos: el «100 %» se esconde solo si no hay lugar. El botón **▾** achica todo a una sola fila: esconde
  el volumen y deja los botones, la barra de avance y el tiempo; **▸** lo vuelve a mostrar y
  queda guardado. El volumen sigue andando sin video, porque es también el de la música.
- **Un video de YouTube agregado «por internet» entra con sonido** (desde el 19/11 entraba
  silenciado). Si su pestaña está silenciada a propósito, sigue sin sonar. Los que ya estaban
  silenciados quedan como estaban: se les da sonido con el botón **🔇** debajo del LIVE.
- **«Colaborar con EcclesiaCast…» abre la parte de donar de la página web**, con todas las formas
  de donar: PayPal desde cualquier país y Mercado Pago desde Uruguay.

### Corregido

- **Galería de temas y diseños: la tarjeta y la vista grande coinciden.** Las tarjetas no dibujaban
  las franjas («Franjas blancas» se veía tenue y sin franja) y ahora usan el mismo dibujo que la
  pantalla para el fondo, los cuadros y las rayas. «Tema principal» sin fondo ya no aparece con una
  foto de fondo inventada: se ve como es.
- **Una canción con un video de fondo propio** mostraba las tarjetas de la grilla en negro
  mientras EN VIVO se veía el video. Ahora se saca un cuadro del video (un poco después del
  comienzo, que suele ser negro) y va detrás de las tarjetas.
- **Los videos de YouTube «por internet» llevan su título**, no «YouTube DctG4SabK9k». Al
  agregarlos, en un momento toman el nombre del video. Los que ya estaban con el código se arreglan
  solos la próxima vez que abras el programa con internet; sin internet quedan como estaban. Un
  nombre que le pusiste vos no se toca.
- **Las tarjetas de la grilla se ven como la pantalla.** Cada una es una miniatura de lo que sale
  en el proyector: los renglones se cortan en los mismos lugares (antes una línea larga se partía
  en la tarjeta y en la pantalla entraba entera) y atrás va el fondo de la canción o el del tema.
  Vale para canciones, sermones (con sus cuadros) y la Biblia. Las tarjetas se dibujan a medida
  que el equipo está libre, así un capítulo largo no frena la grilla.
- **Después de mover, duplicar, pegar o borrar una diapositiva, la grilla se queda en esa** (o en
  la de al lado, si la borraste), en vez de volver al principio. Y ya no pestañea: las tarjetas
  que no cambiaron se dibujan enseguida.
- **Los puntos separados de un sermón quedan justo después de la diapositiva de puntos**, en el
  orden de la lista. Iban a parar arriba de todo: al guardar, las diapositivas agregadas en el
  medio (también los versículos) tomaban el lugar del principio.
- **Una canción sin fondo muestra en su tarjeta la cuadrícula de «sin fondo»** (la del
  «Tablero» de la ventana Temas), no un negro liso.
- **En «Salida para OBS o vMix» se leen las casillas** (Biblia, Canciones, Sermones, Anuncios,
  Placas): el texto salía oscuro sobre el fondo oscuro.
- **La copia de seguridad ahora lleva las imágenes, los videos y la música.** Antes guardaba sólo
  la lista: restaurada en otra computadora, los medios aparecían con su nombre pero vacíos. Al
  guardar elegís qué pestañas de medios van (y logos, música y fondos de los temas), con lo que
  pesa cada una. Al restaurar, los archivos quedan en la carpeta «medios» de EcclesiaCast. Si
  falta alguno, el programa avisa y ofrece buscarlo. Las copias hechas antes se siguen abriendo.
- **El historial de versículos muestra los libros en el idioma de cada Biblia.** Un versículo leído
  en una Biblia italiana aparece como «Giovanni 3:16», no «Juan 3:16». Si esa Biblia ya no está
  instalada, se muestra el nombre en español.
- **El botón «Apagar salida» dice «Esc»,** no «Esc ×2»: alcanza con un toque.
- **Ya no se cierra al buscar fondos en Pixabay** cuando no puede escribir en el disco: las
  miniaturas (también las de YouTube) se bajan a memoria. Si queda poco espacio, el programa avisa
  al abrirse y antes de bajar un fondo.
- **La ventana principal abre maximizada.** Si la última vez la dejaste sin maximizar, abre con
  el tamaño y en el lugar que tenía (si sigue entrando en la pantalla; si no, centrada o
  maximizada). En pantallas chicas (1366×768, o con Windows al 125 %) minimizar y cerrar quedan
  siempre a la vista.
- **Un video bajado de YouTube ahora suena.** La copia descargada heredaba el silencio del video
  por internet. Ahora entra con sonido; si la pestaña está silenciada, sigue sin sonar. Los que
  bajaste antes se arreglan con el botón **🔇** debajo del EN VIVO o en sus Propiedades.
- **La playlist no se vuelve a plegar sola** si la abrís con la Biblia en grilla.
- **El historial de versículos guarda también los que proyectás con un clic.** Con las flechas,
  entran los que quedan en pantalla unos segundos.

## [1.6.0] - 2026-12-02

### Antes de actualizar, si transmitís con OBS o vMix

- **Ahora elegís qué anuncios salen en la transmisión, y todos empiezan destildados.** El texto
  rápido, el aviso al pie, la cuenta regresiva y cada pestaña de medios tienen su casilla «📡», a la
  vista donde se usan. Si ya los mostrabas en tu transmisión, **tildalos una vez**. Los versículos,
  las canciones y las placas salen siempre, y en el proyector se ve todo igual que antes.
- **Las placas de nombre tienen su propia dirección, `/salida/placas`** (botón «Copiar: Placas»).
  Si en OBS las veías por `/salida/anuncios`, agregá la de placas arriba de las otras.

### Agregado

**Canciones**
- **Himnario «Himnos y Cánticos del Evangelio» en «Buscar en internet»:** buscá por **número** (`15`
  trae el himno 15 y el coro 15) o por palabras del nombre. Son 517 himnos y 49 coros. La letra llega
  ya en diapositivas, con el coro marcado.
- **Importar canciones desde PowerPoint,** varias presentaciones a la vez (Canciones → Importar
  canciones desde PowerPoint…, o ➕ Agregar). Cada presentación es una canción y cada diapositiva un
  párrafo; antes de importar las mirás y elegís. Se trae la letra, no el diseño. Los `.pptx` y
  `.ppsx` no necesitan PowerPoint instalado; los `.ppt` y `.pps` viejos, sí.

**Biblia**
- **La Biblia en su propia sección:** con la pestaña Biblia abierta, el centro muestra el capítulo
  para leer, una fila por versículo, con las dos versiones lado a lado. «📖 Lectura ⇄» vuelve a las
  tarjetas. Las flechas, también ↑ y ↓, cambian de versículo.
- **Libros con colores en la lista** y **ocultar la grilla de Versículos** con la lectura abierta
  (los dos en Ver).
- Al pasar de la pestaña Canciones a Biblia (y al revés), el centro vuelve a lo último que tenías
  abierto.

**En pantalla**
- **Tres transiciones por tema:** entrada, cambio entre diapositivas y salida, cada una con su tipo y
  su duración. Tus temas quedan como estaban.
- **«Ver antes de proyectar»** (opcional): un clic sólo muestra en PREVIEW, y se proyecta con doble
  clic o Enter. También para las imágenes y los videos.
- **Cuenta regresiva con más opciones:** una **pestaña abajo a la derecha** para empezarla con un
  clic; estilos listos, letra, colores y fondo; dónde sale (proyector, transmisión o los dos);
  pausar, seguir y sumar o restar tiempo mientras corre; y **qué pasa al llegar a cero** (un video,
  un fondo, un anuncio, el logo o negro).

**Transmisión**
- **Transiciones propias de la transmisión** para Biblia, Canciones y Anuncios, con plantillas listas
  y vista previa (Transmisión → «Estilos de la transmisión…» → Transiciones).
- **Pestaña TRANSMISIÓN** al lado de LIVE, PREVIEW y ESCENARIO: muestra lo que sale en OBS o vMix.
- **Multivista:** el botón ⧉ (o Ver → Multivista) abre una ventana con la pantalla del público, el
  escenario y la transmisión a la vez.

**Escenario**
- **Bordes y relleno en los recuadros** (color, degradé o el color del borde), con aviso si la letra
  casi no se lee. Los escenarios que armaste vos no cambian.

**El programa**
- **Atajos de teclado propios** (Ajustes → Atajos) para los escenarios, el cronómetro, el
  temporizador y la cuenta regresiva.
- **La barra de arriba se puede achicar** (la flechita ▴, o Ver → «Achicar la barra de arriba»).
- **Alto ajustable** de LIVE, PREVIEW y las pestañas de abajo: arrastrá la línea que los separa.

### Cambiado

- **La cuenta regresiva y la letra ya no se pisan:** al empezar la cuenta se saca la letra, y si
  proyectás letra mientras corre, se saca la cuenta. Si la cuenta va sólo a la transmisión, el
  proyector sigue con la letra.
- **Placas de nombre:** ya no tapan la Biblia ni las canciones (la letra se esconde y vuelve después);
  Clear, Black y Logo las sacan; las guardadas quedan en tu orden (arrastrando) y se cambian con el
  lápiz ✏; «Sólo en la transmisión» es una casilla a la vista.
- **Las tarjetas «◀ Anterior» y «▶ Siguiente» de la Biblia ya no proyectan:** abren el capítulo para
  elegir el versículo. Con las flechas se sigue leyendo de corrido.
- **Miniaturas al elegir un fondo,** y en los botones «Fondo: …» y «Biblia: …».
- **Texto rápido sobre una imagen o un video de primer plano:** ahora se ve, sobre fondo negro.
- El nombre de la iglesia es uno solo en «Enviar comentarios» y en Ajustes. Si mandás un comentario
  sin correo, el programa pregunta una vez si lo querés dejar.
- El resumen de uso de los comentarios ayuda más a encontrar fallas (tipo de error, equipo y
  pantallas). Sigue siendo opcional y se puede leer antes de enviar.

### Corregido

- **Biblias en otros idiomas:** una Biblia importada en italiano, inglés u otro idioma muestra los
  libros con sus propios nombres («Genesi», «Giovanni») en la lista, la grilla, los títulos y la
  lista del culto, en lugar de los nombres en español. La cita se puede escribir en su idioma
  («Giovanni 3:16», «Giov 3 16») o en español («Juan 3:16»). Las Biblias en español siguen igual.
- Una imagen o un video se ven en OBS con el mismo zoom, posición y tamaño que en el proyector.
- La dirección `/salida` muestra las imágenes y los videos que están solos en pantalla, y ya no deja
  la letra puesta cuando uno la tapa.
- Traer un PowerPoint como medio ya no cierra el PowerPoint que tuvieras abierto.
- El resumen de uso ya no puede llevar nombres de archivos ni de canciones.

## [1.5.0] - 2026-11-26

### Agregado

**Música**
- **Música de YouTube, sólo el audio.** En la pestaña **Música** podés buscar un artista o una
  canción, pegar un link o tocar un tono en **Pads** para buscar pads. **▶** escucha, **➕** suma a
  la lista y **💾** guarda el audio para usarlo sin internet. Lo que está en pantalla no cambia. Lo
  que todavía necesita internet lleva 🌐 en la lista.
- **Repetir la música:** sin repetir, 🔁 la lista o «🔁 1» un solo audio, ideal para un pad.
- **Clic derecho en la lista de audios:** reproducir, repetir sólo ese, guardar para usar sin
  internet, copiar el link, mostrar en la carpeta, subir, bajar y eliminar.

**Biblia**
- **Dividir versículos largos** en varias diapositivas, con la cita «Juan 3:16 (1/2)». Se activa en
  la barra de la Biblia («Dividir»), desde el celular o en el editor de temas, con el máximo de
  caracteres que quieras. Viene apagado.
- **Fondo propio para la Biblia:** clic derecho en una imagen o video → «Usar como fondo de la
  Biblia», o con el botón 🖼 arriba de los versículos.
- **Importar Biblias en el XML de OpenSong,** el que usan ProPresenter, Holyrics y FreeShow (y
  páginas como Beblia).

**Canciones**
- **Fondo propio de cada canción:** se pone solo al proyectarla. (GitHub #32)
- **Traer las canciones de Holyrics,** desde los archivos que exporta Holyrics (también la versión
  gratis): en Holyrics, Canción → Exportar → «Exportación en lote…» en JSON. Después elegís cuáles traer.
- **Buscar en la letra** de la canción abierta; Enter proyecta la diapositiva encontrada. (GitHub #32)
- **Deshacer y rehacer** (Ctrl+Z / Ctrl+Y). (GitHub #32)
- **Diapositiva nueva vacía** y **«Crear canción desde cero…»** en el menú Canciones. (GitHub #32)

**En pantalla y transmisión**
- **Placas de nombre:** el nombre y el cargo de quien predica o canta, en una tarjeta al pie, con
  seis estilos para elegir o diseñar los tuyos, imagen o video opcional, en el proyector y en OBS.
  (GitHub #37)
- **La salida en una ventana,** para compartirla en una videollamada o probar con una sola pantalla.
- **Salida en vertical (9:16).**

**Celular y OBS**
- **Fondos y medios desde el celular:** elegís la carpeta y tocás una imagen o un video para ponerlo
  en pantalla.
- **Cambiar el PIN del celular,** y un **PIN aparte para OBS o vMix** que no sirve para manejar la
  proyección. Quien ya tenía OBS armado no tiene que cambiar nada.

**Ayuda**
- **Tutoriales paso a paso** en Ayuda → «Tutoriales», sobre el programa de verdad: canciones, la
  lista del domingo, la Biblia, fondos y videos, OBS y vMix, el celular, placas, importar canciones,
  YouTube y web, mensajes en pantalla y lo que se usa durante la reunión.

### Mejorado

- **Buscar sin fijarse en tildes ni mayúsculas,** en la computadora y en el celular: «senor tu estas»
  encuentra «Señor, tú estás». Tampoco cuentan las comas ni los puntos.
- **Un solo volumen** debajo del EN VIVO para todo lo que suena en la salida, y la barra de los audios
  cambia el sonido **mientras la arrastrás**, sin saltos ni cortes.
- **La dirección de OBS y vMix ya no cambia al reiniciar la computadora.**
- **Una sola copia del programa:** si lo abrís de nuevo, trae al frente el que ya está abierto.
- **Las carpetas de medios que van encima de todo** se reconocen por un ícono, y si intentás usar de
  fondo uno de esos medios, un aviso explica cómo arreglarlo.
- **Los videos de YouTube se descargan en mejor calidad** y los recién agregados entran sin sonido.
- **Aviso sobre los anuncios de YouTube:** un video pasado por internet puede mostrarlos en la
  pantalla; la copia descargada, no.
- Si YouTube no deja ver un video fuera de su página, la pantalla queda en negro y el programa te
  ofrece descargarlo.

### Cambiado

- **El orden de las diapositivas viene trabado (🔒)** para no desacomodarlas sin querer; un clic en
  el candado lo destraba. Trabado, tampoco funcionan deshacer y rehacer.
- El botón de la Biblia dice la vista en la que estás («Lista» o «Grilla») y el del historial,
  «Historial».
- «Guardar» en Placas guarda la placa sin mostrarla.
- «➕ Agregar» en Canciones ahora lo dice con la palabra, y los comentarios necesitan texto.
- Las copias de prueba ya no cuentan en el contador anónimo de uso.

### Quitado

- «Agregar paquete de fondos (.zip)…» del menú Fondos.
- «Corregir el texto…» de los versículos: la Biblia no se modifica desde el programa.

### Arreglado

- Los títulos de YouTube con acentos salían mal.
- Volver a descargar un video de YouTube que habías sacado de la biblioteca daba error.
- Con una sola pantalla, un video de YouTube podía dejarte sin poder volver al programa.
- La ventana «Cómo preparar una Biblia para importar» ahora entra en una notebook.
- El globito del botón Logo y los de las versiones de la Biblia volvieron a explicar qué hacen.
- Con Windows configurado para zurdos, los submenús se abrían mal.

## [1.4.0] - 2026-11-17

### Agregado

- **La grilla de la Biblia, más cómoda.** Un botón arriba de las fichas cambia cómo se
  ven, un toque cada vez: «Gn» (sólo la abreviatura, chicas), «Gn + nombre» o «Nombre». «Ocultar
  capítulos» deja los libros más grandes. El programa recuerda las dos cosas, y
  al escribir una cita («1jn 3 1») la grilla se mueve hasta ese libro y lo deja
  marcado.
- **El programa recuerda qué Biblia estaba abierta** (y la segunda, si había)
  al cerrarlo y volver a abrirlo.
- **Volumen en el LIVE.** Debajo de los controles del video en pantalla, un
  botón dice si el video suena o está silenciado, un control ajusta el volumen
  de ese video, y otro el volumen de toda la salida (videos y música), sin
  tocar el volumen de Windows. El de la salida se mueve suave, como el de Windows.
- **Intensidad del degradé desde el borde** en el diseño de la transmisión,
  para que quede tan oscuro o tan suave como quieras.
- **Nombre de la iglesia, opcional,** en Ajustes → Actualizaciones, junto a
  la cuenta de uso. Es sólo informativo y se puede dejar vacío o borrar.
- Las imágenes para rellenar los bordes (en Logos y en las Propiedades de un
  medio) aparecen **agrupadas por pestaña**, para saber de dónde sale cada una.
- **Gotero en la paleta de colores:** «💧 Gotero» toma un color de cualquier
  parte de la pantalla.

- **Vista en grilla para buscar en la Biblia.** Un botón nuevo en el panel de
  la Biblia, «▦ Grilla» (y «☰ Lista» para volver), muestra los 66 libros como
  fichas chicas con la abreviatura (Gn, Ex, Jn, 1Co…; el nombre completo sale
  al dejar el mouse encima), todos a la vista sin bajar con la barra, y con
  un color por grupo: Ley, Históricos, Poéticos, Profetas mayores y
  menores, Evangelios, Hechos, Cartas de Pablo, Cartas generales y
  Apocalipsis. Al tocar un libro aparecen sus capítulos y, al tocar un
  capítulo, sus versículos al lado; tocar un versículo lo proyecta, igual que
  un clic en su diapositiva. Escribir una cita («jn 3 16», «Juan 3:16») y
  Enter sigue funcionando con la grilla abierta. Las fichas se acomodan al
  ancho del panel y, con una Biblia de menos libros (sólo el Nuevo
  Testamento, por ejemplo), sólo aparecen los que tiene. El programa
  recuerda qué vista elegiste; la lista de siempre queda como estaba.
  La grilla tiene **su propio ancho del panel**: si la agrandás para ver más
  fichas, las canciones y la Biblia en lista siguen con el ancho que tenían, y
  al volver a la grilla el panel recupera el suyo. El programa recuerda los dos.
  Los capítulos y los versículos se reparten el alto con los libros. Al
  entrar en la grilla, **la playlist se pliega sola** para dejarle lugar, y
  se abre otra vez al volver a la lista o a las canciones.

- **Los videos de otra forma entran enteros, con los bordes desenfocados.** Un
  video vertical, cuadrado o 4:3 (o cualquier video en un proyector de
  1024×768) ya no sale recortado: se ve entero y lo que queda libre se rellena
  con el mismo video, agrandado y desenfocado, así parece uno solo, sin franjas
  negras. Si el video ya tiene la forma de la pantalla no cambia nada. Vale
  para los videos que se agregan desde ahora (también los GIF animados y los
  YouTube descargados); los que ya están en la biblioteca siguen como estaban.
  En **Ajustes → Videos** se elige otra cosa para los nuevos: con un color de
  fondo, rellenar (recorta) o estirar. En Propiedades de cada video, «Los
  bordes se rellenan con» ahora ofrece «el mismo video, desenfocado». No abre
  un segundo reproductor: usa los mismos cuadros que ya se dibujan. La página
  de salida para OBS y vMix también lo dibuja.
- **Botones para marcar el coro y las estrofas** en el editor de canciones:
  «Coro», «Estrofa», «Puente» y «Final», arriba de la letra. Con el cursor en
  un párrafo, ponen la línea [Coro] o [Estrofa 1] arriba (la estrofa se
  numera sola). Las canciones ya cargadas no cambian.
- **Degradé desde el borde en cualquier diseño de la transmisión.** En el
  diseño de la transmisión, debajo de las placas, la casilla «Degradé oscuro
  desde el borde, detrás de la placa» suma el degradé de «Clásica» a
  cualquier otra (por ejemplo a «Noticiero»).
- **Bordes de un logo de video con una imagen fija del mismo video,**
  desenfocada: en Logos → Encuadre → «Los bordes se rellenan con».

- **Encuadre del logo, como el de los fondos.** En Logos, una imagen o un
  video que no tiene la forma de la pantalla (un logo cuadrado, por ejemplo)
  ahora tiene lo mismo que Propiedades de un medio: zoom, correrlo, tamaño
  fijo en pantalla y con qué se rellenan los bordes: el color de fondo, **la
  misma imagen desenfocada** (así no se ven bordes) u otra imagen de la
  biblioteca. En la vista previa se arrastra para correrlo y la ruedita hace
  zoom.

- **Buscar fondos en Pixabay.** El botón **🎞 Fondos** de la barra de medios
  (y el menú Fondos → «Buscar fondos en Pixabay…») busca videos y fotos de fondo que
  se pueden usar gratis. Elegís los que quieras con un clic y se bajan a la
  pestaña que digas, listos para usar. Los que ya tenés aparecen marcados.

- **Cuenta anónima de uso.** La primera vez que se proyecta algo en el día,
  el programa avisa que esta instalación se usó, con un número al azar, el
  día y la versión. Del lugar se anota sólo el país: nada de la iglesia, ni
  la ciudad, ni lo que se proyecta, y no se guarda la dirección IP. Sirve
  para saber cuántas iglesias lo usan cada fin de semana y en qué países. Se apaga en Ajustes → Actualizaciones, y al apagarlo el número
  se borra.
### Cambiado

- **Cada canción puede tener su tema propio.** Clic derecho en una canción (o en
  una diapositiva) → **«Tema de esta canción…»**, o el botón **🎨 Tema** arriba
  de las diapositivas, que muestra si sigue al tema principal, si tiene tema
  propio o si usa otro tema. Lo que cambies ahí (letra, fondo, franjas…) queda
  como tema propio de esa canción, y editar el tema principal ya no la toca.
  Desde ahí mismo se puede volver al tema principal o elegir otro tema.
- **Editar el tema principal ya no cambia las canciones con tema propio.**
  Para que todas lo tomen, en **Temas**, con el tema principal elegido, está el
  botón **«Aplicar a todas las canciones…»**: avisa cuántas canciones cambian
  y deja elegir si se borran también los diseños hechos diapositiva por
  diapositiva. Ya no aparece la pregunta al guardar un tema.
- **El menú Archivo quedó más corto.** Tenía 16 opciones; ahora lo de las
  canciones, las Biblias y los fondos está en tres menús nuevos al lado:
  **Canciones**, **Biblias** y **Fondos**. En Archivo quedan las copias de la
  biblioteca, Ajustes y Salir.

- **Editor de temas rehecho.** La vista previa queda en el medio y más grande,
  los campos van a la derecha repartidos en secciones (Letra, Sombra y franjas,
  Fondo, Leyenda, Transición y Biblia) y las plantillas listas se ven como
  dibujos en vez de botones con el nombre. La lista de temas muestra cómo se ve
  cada uno y cuál está en uso para las canciones y para la Biblia.
- **Probar el tema sin salir del editor:** «Probar sobre» pone detrás una foto
  oscura o una clara para ver si la letra se lee, «Texto largo» muestra hasta
  dónde se achica, y «Ver la caja» la esconde para mirar el tema limpio.
- Los colores muestran el color al lado del código, la alineación y el lugar
  de la leyenda se eligen tocando, y la tipografía cambia en la vista previa
  apenas se elige (antes había que hacer clic en otro lado).

- **La lista de canciones vacía dice qué hacer:** «Todavía no hay canciones»
  con los botones «Buscar en internet», «Traer de otro programa» y «Escribir
  una nueva». Si el buscador no encuentra nada, avisa «Ninguna canción con
  eso.» (La playlist vacía ya explicaba cómo agregar canciones.)

- Las pestañas «Texto» y «Caja» del diseñador de canciones se ven como las
  pastillas del editor de temas, en vez del aspecto blanco de Windows.

- **Papelera para canciones y temas.** Borrar una canción o un tema ya no es
  definitivo: va a la papelera (Edición → «Papelera…») y se guarda 30 días,
  con la fecha en que se borró y los días que le quedan. Desde ahí se puede
  restaurar, borrar del todo o vaciar. Pasados los 30 días se borra solo al
  abrir el programa.

- **La paleta de colores es más fácil.** Arriba hay una paleta grande (diez
  tonos en seis claridades y una fila de grises), abajo los «Usados hace
  poco» (se acuerdan de un día para otro), y las barras se escondieron detrás
  de «Ajuste fino», que ahora mueve Tono, Intensidad y Claridad en vez de
  rojo, verde y azul. Enter acepta.

- **Ventana de Ajustes.** Archivo → «Ajustes…» (o Ctrl+,) junta en un solo
  lugar las pantallas, el sonido, las transiciones, el celular, el modo de
  bajo rendimiento, las actualizaciones y el aspecto. Por ahora usa los mismos
  ajustes que los menús, que siguen donde estaban.

- **Avisos y preguntas con diseño propio.** Los avisos y preguntas del
  programa tienen su diseño (oscuros, con botones que dicen lo que hacen) en
  vez de los carteles grises de Windows.

### Corregido

- **Los videos ya no entran silenciados.** Entran con su sonido, duren lo que
  duren; silenciarlos lo decidís vos (🔇 en el LIVE o en sus Propiedades). Los
  videos que ya estaban en la biblioteca siguen como los dejaste.
- **Las teclas F1 a F4 con la salida apagada** ahora prenden la salida
  mostrando lo que dicen (Black, Clear, Logo, Sin fondo) y no vuelven a la
  canción o al versículo de antes.
- **El logo de video se ve moviéndose en el panel LIVE** (antes quedaba negro).
- **El relleno desenfocado de un logo o de un video quedaba pegado arriba**:
  ahora la imagen de relleno está centrada.
- **Ya no se puede tener dos veces la misma Biblia.** Si bajás o importás una
  Biblia que ya está en tu biblioteca, el programa te avisa antes (una sola
  pregunta para todas las repetidas). Si decís que sí, la nueva reemplaza a la
  que tenías, y las listas que la usaban siguen andando con la nueva. Si decís
  que no, se bajan sólo las que no tenías.
- **Con una sola pantalla ya no quedás atrapado en la salida.** Si la salida
  ocupa la misma pantalla que el programa (una notebook, o un proyector que
  duplica la pantalla), la primera vez que se prende muestra unos segundos
  arriba «Para volver al programa: tecla Esc o doble clic en esta pantalla».
  Y ahora el doble clic sobre la salida la apaga, como ya pasaba con el
  escenario. Con el proyector en una pantalla aparte no cambia nada.
- **Un logo de video se veía negro** si no había un video de fondo, y una
  imagen de fondo quedaba encima de él. Ahora el video del logo se dibuja en
  la capa del logo, como una imagen: tapa cualquier fondo, aparece y se va
  con el mismo fundido y usa el encuadre y el color de fondo.
- **Los cambios en el diseño de la transmisión se ven en OBS recién al tocar
  «Guardar»,** no mientras se editan.
- **Un error inesperado ya no frena al operador.** Antes salía un cartel que
  había que cerrar para seguir pasando la letra; ahora el programa sigue y
  avisa en la barra de estado (como mucho cada 30 segundos). Las caídas en
  segundo plano también quedan anotadas en el registro.
- **Los cambios de un tema ya no se pierden en silencio.** Al pasar a otro
  tema, crear uno nuevo o cerrar con cambios sin guardar, el programa pregunta
  si guardarlos. Abajo avisa «Cambios sin guardar» y hay un botón «Deshacer
  cambios».
- **El sonido vuelve solo cuando la salida se cae y regresa** (un cable HDMI
  flojo, un proyector que renegocia la señal, un parlante que se apaga y se
  prende). Antes sólo se reabría si Windows pasaba a otra salida; si era la
  misma, lo que sonaba quedaba mudo hasta «Reiniciar el sonido».
- La paleta de colores se abre encima de la ventana que la pidió.
- Guardar un tema con una biblioteca grande ya no relee cada canción una por
  una.

## [1.3.1] - 2026-11-09

### Agregado

- **Elegir el idioma en «Bajar Biblias».** Arriba de la lista hay un selector
  de idioma que abre en español (o «Todos los idiomas»). Lo que marcás queda
  marcado aunque cambies de idioma, y el botón dice cuántas se van a bajar.

## [1.3.0] - 2026-11-08

### Agregado

- **Bajar Biblias desde el programa.** En la pestaña Biblia, **📥 Biblias →
  «Bajar Biblias de internet…»** muestra las Biblias disponibles por idioma
  (español, inglés, portugués y francés para empezar): marcás las que querés y
  se baja sólo eso. El mismo botón importa un paquete `.ecbiblias` o una
  Biblia suelta.
- **Recorrido de bienvenida.** La primera vez que se abre el programa, un
  recorrido corto muestra parte por parte dónde está cada cosa: canciones,
  Biblia, playlist, diapositivas, medios, herramientas, LIVE y cómo salir en
  vivo. Se vuelve a ver desde **Ayuda → «Recorrido del programa»**.

## [1.2.0] - 2026-11-08

### Agregado

- **Franjas detrás de cada renglón.** En **Temas**, «Franjas detrás de cada
  renglón»: negras con letra blanca o blancas con letra negra (o del color que
  quieras), al ancho del texto o de borde a borde de la pantalla.
- **Ocho plantillas nuevas** en **Temas**: Franjas negras, Franjas blancas,
  Franja negra de borde a borde, Franja blanca de borde a borde, Franjas
  abajo, Moderno, Cálido y Pizarra. Sirven para la letra y para la Biblia.
- **Botón de sonido del video en pantalla.** En la barra «Fondo en pantalla»,
  **🔇 Sin sonido** / **🔊 Con sonido** muestra si el video suena y lo cambia
  con un clic (queda guardado en sus Propiedades).

### Cambiado

- **Las notas de una actualización son una lista corta**, un renglón por
  cambio; «Ver los detalles» muestra todo.
- **Un video largo con sonido entra con sonido** (un testimonio, un anuncio).
  Los cortos, que suelen ser fondos, siguen entrando sin sonido.

### Corregido

- **Videos que no sonaban.** El video que rellena los bordes y el logo en
  video silenciaban también al video principal, y el volumen de la lista de
  música cambiaba el de los videos. Ahora cada uno tiene su propio sonido.
  Además, el registro anota por qué un video no suena.

## [1.1.3] - 2026-11-05

### Agregado

- **Presentación con una pestaña de medios.** Clic derecho en la pestaña →
  **Configurar…** → «Pasar los medios solos»: en orden, de forma continua, o al
  azar sin repetir hasta que salgan todos. Hacés clic en un medio y sigue solo:
  cada video hasta que termina y cada imagen los segundos que elijas (o los
  suyos, si los tiene en Propiedades). Se corta al elegir otra cosa o al sacar
  el fondo.

- **Plantillas listas para el proyector.** En **Temas**, arriba del editor hay
  siete looks (Clásico, Claro, Sobre video, Tercio inferior, Elegante, Alto
  contraste, A la izquierda) que sirven para la letra y para la Biblia: un clic
  cambia tipografía, colores, sombra, fondo y lugar del texto, y después se
  retoca. No se guarda hasta «Guardar».
- **Configuración extra del recuadro** en **Transmisión → Estilos de la
  transmisión…** (escondida: se abre con un clic). Permite un recuadro propio:
  sin recuadro, color liso o degradé a transparente (con la dirección que
  quieras), borde con su grosor y color, esquinas, espacio adentro y desenfoque.
- **Cambiar el orden de la playlist arrastrando** un renglón a otro lugar
  («Subir» y «Bajar» del clic derecho siguen).
- **Lo que editás en los estilos de la transmisión se ve en OBS mientras lo
  editás**, sin esperar a «Guardar». Con «Cancelar» la transmisión vuelve a
  como estaba.

### Cambiado

- **Las notas de una actualización suman todas las versiones** que te
  perdiste (la más nueva primero), no sólo la última.
- La **Opacidad** ahora cambia también la sombra de las placas Sólida, Filete y
  Línea, el halo (antes no bajaba de 60 %) y el vidrio.
- La página del celular dice «En pantalla» para el estado de la salida.

### Corregido

- **Pestañeo en la transmisión al cambiar de Biblia** (o de texto): ahora el
  texto viejo se desvanece mientras entra el nuevo, sin un instante vacío. Un
  cambio de diseño solo se aplica al instante, sin fundido.
- **Editar una canción (como texto, edición rápida o diseño) ya no vuelve a la
  primera diapositiva**: queda en la que estabas, aunque la sección esté
  partida en varias, y la playlist conserva su lugar.
- Al subir o bajar un renglón de la playlist, las flechas del teclado siguen
  desde el mismo renglón.

## [1.1.2] - 2026-10-30

### Agregado

- **Colaborar.** **Ayuda → Colaborar** y el enlace de **Acerca de** ahora
  llevan a la página de PayPal del proyecto, para quien quiera ayudar a que
  siga adelante. Es opcional: el programa sigue siendo gratis y completo.

## [1.1.1] - 2026-10-30

### Agregado

- **Enviar comentarios.** **Ayuda → Enviar comentarios…** abre una ventana para
  contarnos qué anduvo bien, qué falló o qué te faltó. Se puede tildar
  «Adjuntar el resumen de uso» (versión, cuántas veces se abrió, minutos de uso
  y últimos errores; nada de tu biblioteca) y ver el texto exacto antes de
  enviar. No se manda nada hasta apretar «Enviar»; cerrar la ventana o tocar
  «Ahora no» no manda nada.
- **Aviso al cerrar el programa.** Después de un rato de uso, una vez por
  versión, pregunta si querés enviar un comentario. Tiene el check «No volver a
  mostrar este aviso al cerrar». Es temporal: se apaga solo el 30/06/2027. No
  aparece al actualizar ni al restaurar una copia.
- **Aviso tras un cierre de golpe.** Si la última vez el programa no terminó por
  su cuenta, al abrir ofrece contarnos qué pasó, con el resumen de uso ya
  tildado.

## [1.1.0] - 2026-10-29

### Agregado

- **Bajar más fondos de internet.** **Archivo → Bajar más fondos de internet…**
  baja de GitHub un paquete de 9 fondos en video (unos 22 MB, de dominio
  público), comprueba que sea exactamente ese archivo y los deja en «Fondos
  agregados». Si ya los tenías, avisa y no los repite.
- **Agregar paquete de fondos.** **Archivo → Agregar paquete de fondos (.zip)…**
  abre un .zip con videos o imágenes y los deja en la pestaña «Fondos agregados»,
  en bucle y sin sonido. Sirve para sumar fondos sin agrandar el instalador.
- **Lugar para colaborar.** Ayuda → «Colaborar con EcclesiaCast…» y una línea
  en «Acerca de» abren la página donde se puede ayudar a que el programa siga.
  Quedan ocultos hasta que se cargue el enlace, así no hay un botón vacío.
- **Sólo el texto para OBS.** Agregando `&formato=no` a la dirección de
  `/salida` (o de cualquiera de las capas) la página manda únicamente la cita,
  el texto y la segunda versión, sin tema, placa ni fondo, para darles estilo
  desde el **CSS personalizado** del Browser Source de OBS. La guía trae un
  ejemplo.
- **Etiqueta de los versículos en la transmisión: tamaño y lugar.** En
  **Transmisión → Estilos de la transmisión…**, cada capa tiene un deslizador
  **Etiqueta** (de 50 a 300 %, 100 es el tamaño de siempre) y dónde va:
  izquierda, centro o derecha, arriba o abajo de la letra. Sirve para
  «Juan 3:16 RVR 1960» y para «CORO».
- **Líneas por diapositiva en las canciones.** Con una canción abierta aparece,
  arriba de la grilla, **Líneas por diapositiva: Todas / 1 / 2 / 3 / 4**. Un
  párrafo más largo se parte en diapositivas de ese máximo (cinco líneas con 2
  quedan 2 + 2 + 1) sin cambiar la canción guardada: el editor sigue mostrando el
  párrafo entero. Se recuerda al cerrar el programa.
- **Traer canciones de otro programa: ProPresenter y EasyWorship en una sola
  ventana.** En el menú del **➕** de Canciones (y en Archivo), **Traer de otro
  programa…** abre una ventana donde elegís arriba ProPresenter o EasyWorship;
  cada opción dice cuántas canciones encontró. Busca solo dónde están instalados
  (EasyWorship 6, 7 y 8), muestra sus bibliotecas con la cantidad, deja marcar cuáles
  traer y pregunta lo de siempre si una canción ya está. «Elegir carpeta…» sirve
  para una copia en otro lado. De EasyWorship trae título, autor, derechos y las
  diapositivas como las separó, sin tocar su base. Se probó con una biblioteca
  real de EasyWorship 8 (que guarda sus datos en una carpeta llamada «v6.1»: es la versión del formato, no del programa).
- **Salir al aire sólo en la transmisión, sin ventana de salida.** La lista
  «Salida:» tiene una opción nueva, **📡 Sólo la transmisión (sin ventana)**. Con
  ella, «Poner en vivo» (y proyectar una canción, un versículo, Black, Clear o
  Logo) no abre ninguna ventana en ninguna pantalla: las páginas `/salida` para
  OBS, el celular y el escenario andan igual que cuando proyectás. Sirve cuando el
  proyector no está o cuando la ventana taparía el programa. La barra de abajo
  muestra «📡 EN VIVO SÓLO EN LA TRANSMISIÓN · sin ventana de salida» en rojo y el
  botón dice «Apagar la transmisión». Si cambiás a esa opción con la ventana ya
  abierta, la ventana baja y la transmisión sigue. No se recuerda al cerrar el
  programa: la próxima vez vuelve a la pantalla de siempre. Un video de fondo o una
  página web sólo se mueven en la ventana de salida.
- **Menú «Transmisión» y estilos propios para OBS.** Hay un menú nuevo entre
  «Proyección» y «Ayuda». **Salida para OBS o vMix…** reúne las direcciones de la
  transmisión (la general y la de la Biblia, las canciones y los anuncios), que
  antes estaban en la ventana del celular, y prende el servidor si estaba
  apagado. **Estilos de la transmisión…** deja diseñar cada capa por separado, sin
  copiar el proyector: dónde va la letra (arriba, al centro o abajo), la placa
  (Pestaña, Vidrio, Sólida, Degradé, Halo, Filete, Línea o ninguna), la tipografía,
  el tamaño, los colores, el ancho, el margen, la etiqueta (CORO o la cita) y un
  fondo fijo de color, imagen o video. Tiene vista previa sobre una cámara de
  ejemplo y la opción «Igual que en el proyector» para que la capa se comporte
  como hasta ahora. El texto cambia con un fundido corto y se achica solo si no
  entra. Arriba del editor hay seis **plantillas listas** (Moderna, Vidrio,
  Clásica, Minimalista, Noticiero y Elegante) que cambian la placa, los colores y
  la letra de un clic, y **Volver a los de fábrica** deja la capa como venía.

## [1.0.1] - 2026-10-21

### Agregado

- **Fondos en video.** El instalador trae una casilla nueva, tildada, «Agregar
  10 fondos en video»: videos de 20 segundos que se mueven en bucle sin que se
  note el corte (luces que flotan, una aurora, un cielo con estrellas, tres
  cruces al atardecer y otros), pensados para poner letra encima. La primera vez
  que abrís el programa aparecen en su propia pestaña, **Fondos de ejemplo**. Los
  dibujó el proyecto y son de dominio público. Si quitás uno, no vuelve.

## [1.0.0] - 2026-10-21

Primera versión estable: todo lo que se fue sumando en las betas, probado en los
servicios de la Iglesia Pan de Vida. Si tenés una beta instalada, se actualiza
sin perder canciones, Biblias, medios ni ajustes.

### Qué trae

- **Canciones:** biblioteca con búsqueda al instante, importación desde `.txt` y
  desde ProPresenter 7, y búsqueda de letras en internet.
- **Biblia:** varias versiones, búsqueda por referencia («jn 3:16», «sal 23») o
  por texto, dos versiones a la vez e historial de versículos. El instalador trae
  Biblias libres para elegir (Reina-Valera 1909, Biblia libre para el mundo,
  Versión Biblia Libre y Palabra de Dios para ti); las demás se importan, o se
  llevan de otra computadora tuya con un paquete de Biblias.
- **Medios:** imágenes, videos, GIF, PDF y PowerPoint, en pestañas, como fondo o
  en primer plano. Imágenes y GIF de Google, páginas web y otras ventanas de
  Windows en pantalla, y las imágenes de un evento pasan solas a «Eventos
  pasados» cuando termina.
- **Proyección:** Clear, Black, Logo, aviso al pie, cuenta regresiva,
  transiciones y resaltado de palabras desde el LIVE.
- **Temas y diseño:** tipografía, color, contorno, márgenes y fondo, con un
  editor visual y varios cuadros de texto por diapositiva.
- **Pantalla de escenario** para los músicos, con varios escenarios y su editor.
- **Playlist del servicio**, que se maneja entera con el teclado, y búsqueda de
  todo junto con Ctrl+K.
- **Música:** lista de audios y mini reproductor de Spotify.
- **Desde el celular:** manejar la proyección y buscar canciones o versículos.
- **Para la transmisión (OBS o vMix):** la salida como página transparente, todo
  junto o en tres capas (Biblia, canciones y anuncios).
- **Copia de seguridad**, modo para PC de bajo rendimiento y actualizaciones
  automáticas.

## [1.0.0-beta.5 a 1.0.0-beta.16] — 2026-10-03 a 2026-10-16

Lo que salió del primer servicio en vivo (27/9/2026).

### Agregado

- **Una Biblia libre más en el instalador: «Palabra de Dios para ti»** (PDDPT, de
  la Asociación Bíblica Latinoamericana; licencia libre CC BY-SA 4.0). Se tilda
  en la página de Biblias del instalador, junto a la Reina-Valera 1909, la Biblia
  libre para el mundo y la Versión Biblia Libre. Sigue el texto crítico, así que
  algunos versículos difieren de la Reina-Valera (en Marcos 16 el texto termina
  en el versículo 9).
- **Logo nuevo.** El ícono del programa, la ventana «Acerca de» y la pantalla de
  carga ya no llevan la cruz: ahora es una pantalla con una llama sobre azul
  noche. La pantalla de carga se rehízo: un haz de luz de proyector sobre el
  nombre y la versión, con el lema del programa.

- **La Biblia, las canciones y los anuncios, cada uno en su capa de la
  transmisión.** Además de la dirección de siempre (`/salida`, todo junto), hay
  tres más para pegar en un **Browser Source** distinto de OBS (o un Web Input de
  vMix): `/salida/biblia`, `/salida/canciones` y `/salida/anuncios`. Cada una
  muestra sólo lo suyo, con el fondo transparente, y queda vacía mientras eso no
  está al aire. La de anuncios incluye el texto rápido, las **imágenes y videos**
  que están solos en pantalla (también las páginas de una presentación), el
  aviso al pie y la cuenta regresiva. En la ventana del 📱 hay un botón que copia
  la dirección de cada una. El video va sin sonido (agregando `&sonido=1` suena) y
  se repite si el medio está en bucle. Por dentro, el servidor ahora entrega los
  archivos por tramos, que es lo que hace falta para que un video se repita en
  el navegador de OBS.
- **Cómo preparar una Biblia para importar.** En **Archivo → Cómo preparar una
  Biblia para importar…** hay una ventana que explica los dos formatos que se
  leen (JSON y Zefania XML), con un ejemplo de cada uno que se puede guardar y
  abrir con el Bloc de notas, y un botón **📋 Copiar instrucciones para una IA**:
  un texto para pegar en un chat de IA junto con unas líneas de tu archivo, para
  que arme un programita que convierta tu Biblia (Word, PDF, texto) al formato
  del programa. Los ejemplos se arman con el mismo escritor del programa y las
  pruebas comprueban que el importador los lee, así que no pueden quedar
  desactualizados. Si una importación falla, el mensaje manda a esa ventana.
- **Vencimiento de una imagen.** En Propiedades, «Fecha del evento (opcional)»
  y «se queda N días más» (10 por defecto): cuando llega ese día, la imagen pasa
  sola a la pestaña **Eventos pasados** (que se crea sola) y el programa lo
  avisa en la barra de estado. Se revisa al abrir el programa y al cambiar la
  biblioteca. El archivo no se toca: sólo cambia de pestaña.
- **Una imagen nueva entra en «Ajustar» y con el relleno de la misma imagen
  desenfocada.** Vale al agregarla con ➕, arrastrándola o con «Agregar a
  medios» de Google. Los videos, los PDF y lo que ya estaba no cambian.
- **«➕ Agregar la abierta» en Google Imágenes.** Un botón en la fila de
  imágenes del panel web, y el clic derecho sobre la imagen grande (aunque
  Google la tape con un vínculo), agregan a los medios la imagen original.
- **Imágenes y GIF de Google.** El botón **🖼 Imágenes** de la barra de medios
  abre Google Imágenes en el panel web (en español, con todos sus filtros), y
  el panel tiene una fila para escribir qué buscás, con **🖼 Imágenes**, **🎞 GIF**
  (sólo animados) y «Sólo licencia libre» (el filtro «Derechos de uso» de
  Google). Con clic derecho sobre una imagen (aunque sea una miniatura sin abrir)
  aparece un menú propio, en el lugar del clic, con **➕ Agregar a medios**: baja
  la imagen **original** (la dirección la da el propio Google) y entra a la
  pestaña abierta, y si sólo se conoce la miniatura avisa en vez de bajarla
  borrosa. Un GIF animado se convierte en video en
  bucle como los que arrastrás. Avisa si la imagen es chica para una pantalla
  grande. Quitarla de la biblioteca borra el archivo bajado. No usa API ni
  claves.
- **Buscar desde el celular.** La página del celular tiene arriba una caja para
  buscar canciones y versículos (todas las versiones de la Biblia), con la
  misma búsqueda que Ctrl+K de la computadora, sin los medios: «juan 3 16» da
  el versículo, y una canción que se llama como lo escrito sale antes que las
  que sólo lo dicen en la letra (eso también vale para Ctrl+K). Tocar un
  resultado lo carga en la computadora y la página baja a sus diapositivas
  para elegir cuál proyectar.
- **Rellenar los bordes con la misma imagen, desenfocada.** En Propiedades de
  una imagen, «Los bordes se rellenan con» ofrece **(la misma imagen,
  desenfocada)** además del color sólido: donde la imagen no llega (en
  «Ajustar», con un tamaño fijo o con zoom menor a 100 %) se ve una copia
  agrandada y borrosa de ella misma, para que parezca una sola imagen sin
  borde negro (el desenfoque se dibuja a mano para que no deje un borde negro
  abajo). Al pasar de una imagen a otra, ese relleno sube con el fundido. Se ve
  igual en la vista previa, las tarjetas, el LIVE y la
  pantalla.
- **Ajuste fino con las flechas del teclado en Propiedades.** Con el cuadro de
  vista previa elegido (arranca así), las flechas corren la imagen de a 0,1 %
  de la pantalla, y con Mayús de a 1 %.
- **Achicar la lista de audios.** En la pestaña Música, un clic en el título
  **AUDIOS** (o Ver → «Achicar la lista de audios») esconde la lista y sus
  botones y el reproductor de audios (la música sigue sonando). Se recuerda al
  cerrar el programa.
- **Mini reproductor en la pestaña Música.** Donde estaban los botones de
  «Spotify u otro reproductor» ahora se ve la carátula, el título, el artista,
  de qué programa viene y una barra de avance de lo que suene en la
  computadora, con anterior, pausa y siguiente que le hablan directo al
  reproductor (si no hay ninguno, mandan la tecla multimedia como antes). El
  volumen sigue abajo. Lo lee de los controles multimedia de Windows: no pide
  cuenta de Spotify. Sólo escucha mientras la pestaña está a la vista. No
  muestra la fila de reproducción: Windows no la da.
- **Dos canciones con el mismo título y distinto artista.** La «clave» de una
  canción ahora es título + artista: «Hay Libertad» de IBI y «Hay Libertad» de
  Christina Aguilera entran las dos sin preguntar. Sólo se pregunta qué hacer
  si coinciden las dos cosas (o si una de las dos no tiene artista escrito),
  y la pregunta nombra al artista.
- **Historial de versículos buscados, como en BibleShow.** Al lado de la caja
  de búsqueda de la Biblia hay un botón **🕘** (o la flecha ↓ con la caja
  vacía) que abre la lista de los últimos 30 versículos que proyectaste desde
  ahí, el más reciente arriba, con la versión en que los leíste («Juan 3:16 ·
  NTV»). Un clic carga el capítulo y marca el versículo (también vuelve a
  poner la versión, y la segunda si había, siempre que sigan instaladas); doble
  clic o Enter lo proyecta. **Borrar historial** la vacía. La lista se
  recuerda aunque se cierre el programa. No se anotan los versículos a los que
  se llega con las flechas ni con clics en las tarjetas.
- **Usar una imagen o un video de la barra de medios como logo.** Con clic
  derecho en la tarjeta, **Usar como logo** lo suma a la lista de logos sin
  pasar por el administrador de logos. Si ese archivo ya era un logo, lo deja
  elegido en vez de repetirlo. No cambia lo que hay en pantalla: **F3** lo
  muestra. No aparece en las páginas de un PDF o de una presentación, porque se
  borran junto con el medio.

- **Silenciar una pestaña de medios entera.** Con clic derecho en la pestaña,
  **🔇 Silenciar la pestaña** (y **🔊 Quitar el silencio** para volver): todos los
  videos de esa pestaña se proyectan sin sonido, incluidos los de YouTube, y
  la pestaña muestra un 🔇 al lado del nombre. También está como casilla en
  **Configurar…**. Si lo que suena en pantalla es de esa pestaña, el cambio se
  escucha en el momento, sin reiniciar el video. Las Propiedades de cada medio
  no se tocan: al quitar el silencio, cada uno vuelve a sonar como estaba.

- **Varios cuadros de texto en el diseñador de diapositivas, sin pisarse.** Antes
  el segundo cuadro caía justo encima del primero y no se podía elegir ni
  editar el de abajo. Ahora: cada cuadro nuevo aparece en un lugar libre (abajo
  al centro, arriba al centro, las esquinas…); los otros cuadros se ven con un
  contorno punteado y su nombre («Letra», «Cuadro 2»); un clic en cualquiera lo
  elige, aunque se esté escribiendo en otro; **Tab** pasa al siguiente cuadro; y
  **▲ Traer adelante** / **▼ Enviar atrás** cambian cuál se dibuja encima. Al
  cambiar de cuadro con la lista, la tipografía escrita sin confirmar ya no se
  pierde.

- **Tamaño de las tarjetas.** Al pie de la grilla de diapositivas y debajo de
  las pestañas de medios hay una barra para agrandar o achicar las tarjetas.
  Con Ctrl y la rueda del mouse sobre la grilla o la barra de medios se cambia
  lo mismo. El tamaño queda guardado para la próxima vez.
- **Diseño de aprendizaje o avanzado.** En Ver elegís si los botones muestran
  los atajos de teclado (F1, F2, Esc, Ctrl+Enter) y los textos de ayuda, o si
  los ocultan para ver menos texto. Los atajos andan igual en los dos.
- **Tipografía y tamaño para el aviso al pie.** En la pestaña **Aviso al pie**
  hay una lista **Tipografía** (se elige de las que tiene la computadora, o se
  escribe el nombre) y un **Tamaño** de 20 a 160. El LIVE y la pantalla lo
  muestran al instante, y se recuerda aunque se cierre el programa. Si queda
  vacía, sigue Segoe UI de tamaño 54, como antes.

- **Transiciones en segundos para el logo, los medios, el negro y el apagado.**
  En **Proyección → Transiciones…** se elige cuántos segundos tarda: el logo en
  aparecer y desaparecer (antes aparecía de golpe), el cambio de una imagen o
  video a otro (antes 0,32 s fijos), la pantalla negra (antes 0,25 s fijos) y
  el apagado de la salida, que ahora puede irse a negro de a poco en lugar de
  cerrarse seca (por defecto sigue cortando). El aviso al pie y la cuenta
  regresiva también se funden al irse. Con 0 s cada cosa corta de golpe, y con
  el modo de bajo rendimiento todo corta igual. En los temas, la duración de la
  transición de la letra ahora se escribe en **segundos** (la de siempre, 0,28
  s, queda igual) y el máximo sube a 5 s. Un YouTube no se puede fundir (es una
  ventana aparte de Windows): se esconde de golpe.
- **Los GIF animados se mueven.** Antes un GIF se veía como una foto fija (sólo
  su primer cuadro). Ahora, al agregar un GIF animado (con 📥 o arrastrándolo),
  el programa lo convierte en un video MP4, en bucle y sin sonido, que guarda
  en su carpeta de datos y agrega a la pestaña; el GIF original queda donde
  estaba. La conversión se hace en segundo plano (unos segundos) y la barra de
  estado avisa. Si no se encuentra ffmpeg, o la conversión falla, el GIF entra
  como imagen fija, como hasta ahora. Quitar el video de la biblioteca borra
  también el MP4 convertido.

- **Ver y cambiar las presentaciones desde el celular.** La página del celular
  ahora muestra las páginas de la presentación abierta como miniaturas (no
  como texto), con la que está en pantalla marcada, y un toque en una la
  proyecta. Aparece una sección **Presentaciones** con las pestañas marcadas
  como presentación: un toque la abre en la computadora. Con una página en el
  aire, el cuadro «En vivo» del celular muestra su miniatura en lugar de la
  letra de antes, y «Sigue» muestra la página que viene. Las miniaturas se
  piden una sola vez y el celular las guarda una hora; sólo se envía la
  miniatura chica, nunca la imagen grande ni ningún otro archivo.

- **«En vivo» por sección.** Antes, después de proyectar un versículo y pasar a
  una página de una presentación, la lista de versículos seguía diciendo «EN
  VIVO». Ahora la marca sigue lo que de verdad está en pantalla: la grilla
  central tiene **borde rojo** y «EN VIVO» sólo mientras muestra lo que se
  proyecta; la barra de medios tiene borde rojo cuando lo que está en pantalla
  es un medio (y su tarjeta, también); las pestañas **Canciones** y **Biblia**
  llevan un punto rojo cuando lo que sale viene de ahí. Con Black, el logo o la
  salida apagada, nada queda en rojo. La tarjeta que se proyectó por última vez
  pero ya no está en el aire queda con un borde apagado. Un medio en pantalla
  completa aparece en «En vivo: …», y al volver la letra, vuelve su título. El
  celular marca en vivo sólo lo que de verdad está en el aire.

- **Una pestaña de medios como presentación.** Al importar un PDF o una
  presentación, el programa pregunta si las páginas van a una **pestaña nueva,
  como presentación** (lo recomendado) o a la pestaña que está abierta. Una
  pestaña marcada como presentación (casilla en **Configurar…**, o clic derecho
  → **Abrir como presentación**) se abre en el cuadro central como una canción:
  una tarjeta por página, con su miniatura. Un clic proyecta la página sola
  (sin letra encima), las flechas pasan de una a otra, y el PREVIEW muestra la
  que sigue. Al proyectar una estrofa o un texto rápido, vuelve el fondo que
  había antes. **➕ Playlist** (junto al título de la grilla) agrega la
  presentación entera a la playlist: las flechas la recorren y siguen con lo
  que viene después. Entran las imágenes y los videos de la pestaña, no los de
  YouTube ni las páginas web, y las imágenes no avanzan solas.
- **Proyectar otra ventana de Windows.** El botón **🖥 Ventana** de la barra de
  medios abre la lista de ventanas abiertas (con ícono, título y programa);
  elegís una y se ve en la pantalla **en vivo**, tal como está: un PowerPoint
  en presentación, un reproductor, una planilla. También se puede usar el
  selector de Windows (que deja elegir una pantalla entera) y tildar **Mostrar
  el puntero**. No sale a internet: es la captura de ventanas del propio
  Windows. Se apaga con F4 o al proyectar otro fondo; si cerrás la ventana se
  deja de proyectar sola, y si la minimizás queda el último cuadro. En
  «bajo rendimiento» baja a 12 cuadros por segundo. Con **💾 Guardar en
  medios** la ventana queda como una tarjeta 🖥 (guarda el nombre del programa
  y de la ventana, no una imagen): un clic la busca y la proyecta, y también se
  puede poner en la playlist.

- **Secciones que se achican a íconos.** Además de canciones/Biblia y la
  playlist, ahora se pueden achicar la **barra de medios** (queda sólo su
  cabecera, con los botones 📥 ▶ 🌐 🔗 🎲: un clic en «MEDIOS» la achica y la
  vuelve a agrandar) y las **herramientas de texto** (Texto rápido, Aviso,
  Resaltar, Notas, Música y Tiempos quedan como una tira de íconos; un clic en
  cualquiera la abre en esa pestaña). Y **canciones, Biblia y playlist** pueden
  quedar juntas como una columna angosta de íconos (botón ⇤ del panel, o menú
  **Ver**): cada ícono abre lo suyo. El menú **Ver** tiene una entrada para
  cada una, y «Volver al diseño original» las apaga. Se recuerda para la
  próxima reunión, y el alto o ancho que habías elegido no se pierde al
  achicar.
- **Elegir qué Biblias instalar.** El instalador tiene ahora una página
  **Biblias** con una casilla por versión: **Reina-Valera 1909** (viene
  tildada), **Biblia libre para el mundo** y **Versión Biblia Libre**. Son las
  únicas que se pueden repartir con el instalador: la primera es de dominio
  público, la segunda también (es un borrador que sus autores siguen
  revisando) y la tercera tiene una licencia libre (CC BY-SA 4.0). Las que
  tienen derechos (RVR1960, NVI, NTV…) no vienen, porque el instalador se
  publica para cualquiera. Al abrir el programa, trae a su biblioteca las que
  todavía no tiene y avisa abajo cuáles; si después borrás una, no vuelve a
  aparecer. El origen y la licencia de cada una están en
  `installer/bibles/LICENCIAS.md`.

- **Paquetes de Biblias (`.ecbiblias`).** Para llevar a otra computadora tuya
  las Biblias con derechos que ya tenés: en **Archivo → Exportar paquete de
  Biblias…** (o con clic derecho sobre una versión) marcás las versiones y se
  guarda un solo archivo; en la otra, **Archivo → Importar paquete de
  Biblias…** muestra lo que trae, con las que ya tenés destildadas y marcadas
  «ya está en la biblioteca», e importa las que elijas. El instalador tiene
  además una página opcional **Paquete de Biblias propio**: si elegís el
  archivo ahí, la primera vez que abrís el programa aparece la ventana para
  importarlo (una sola vez). Los paquetes son para usar en tus propias
  computadoras: las versiones con derechos no se pueden repartir.

- **Tipografía para cada recuadro del escenario.** En el diseñador de
  escenarios, cada recuadro (las notas del predicador, la hora, un texto fijo…)
  puede tener su propia letra: se elige de la lista de las que tiene la
  computadora, o se escribe el nombre. Si no se elige ninguna, queda la de
  siempre, así que los escenarios que ya estaban guardados se ven igual.

- **Tipografía para el texto rápido.** En la pestaña **Texto rápido** hay una
  lista **Tipografía** arriba del cuadro: se elige la letra de las que tiene la
  computadora, o se escribe el nombre. La vista previa cambia al instante, y se
  recuerda aunque se cierre el programa. Si queda vacía, sigue la letra del
  tema de las canciones, como antes.

- **Actualizaciones automáticas.** Una vez por día, a los pocos segundos de
  abrir, EcclesiaCast mira en GitHub si hay una versión nueva y, si la hay,
  abre un aviso con lo que trae, en español, y tres botones: **Actualizar
  ahora**, **Más tarde** y **Saltar esta versión**. Actualizar baja el
  instalador (con barra de avance y **Cancelar**), comprueba que el archivo sea
  el publicado (tamaño, SHA-256 y, cuando el programa instalado esté firmado,
  que lo firme el mismo editor), guarda una copia de la biblioteca en
  `respaldos` (las tres últimas), instala y vuelve a abrir el programa solo.
  **Nunca interrumpe mientras se proyecta**: con la salida prendida sólo
  aparece un botón **⬆ Versión nueva** arriba a la derecha, y si se actualiza
  con la salida prendida antes pregunta. Si no hay internet, o GitHub no
  contesta, no avisa de nada. En **Ayuda** están **Buscar actualizaciones…**
  (busca en el momento) y **Buscar actualizaciones al abrir** (se apaga ahí).
  Las notas de cada versión publicada pasan a ser esta lista de cambios, en
  español, en lugar de los títulos de los commits.

- **Proyectar una página web.** El botón **🌐 Web** de la barra de medios abre
  una página en el cuadro central, en lugar de las diapositivas: la usás con el
  mouse y el teclado y la mandás a la pantalla de dos formas. **📷 Proyectar
  foto** saca una foto de lo que se ve y la proyecta en primer plano (si
  seguís navegando, la pantalla no cambia hasta la próxima foto); **🔴 En vivo**
  muestra la página en movimiento (desplazarse, videos, animaciones), con una
  flecha donde tenés el mouse si dejás tildado **Mostrar el puntero**. La
  página se arma como en una pantalla de 1920×1080, así que lo que ves es lo
  que se proyecta; **A−** y **A+** agrandan la letra. Se escribe una dirección
  o lo que quieras buscar en Google. Al cerrar el panel, una página en vivo
  sigue proyectándose. **Guardar en medios** guarda la foto o, sin foto, la
  página como tarjeta 🌐 (un clic la abre; se puede agregar a la playlist, y el
  doble clic la pone en vivo). Mientras escribís en la página, los atajos del
  programa no se disparan, salvo F1 a F4 (negro, limpiar, logo, quitar fondo).
  La página sigue viéndose en la pantalla aunque otro programa tape la ventana
  del operador o la minimices. Las fotos de más de 7 días se borran solas.

- **En Propiedades, el cuadro de vista previa muestra también lo que queda
  afuera de la pantalla.** Se ve la imagen entera, con la parte de afuera
  **oscurecida** y la pantalla marcada con un **rectángulo blanco**, como en un
  recortador de fotos: así se ve qué parte de una página se va a proyectar y
  hacia dónde correrla. Arrastrar y la ruedita funcionan igual (el movimiento
  del mouse ahora se mide contra el rectángulo de la pantalla). El cuadro es un
  poco más alto para tener lugar alrededor, y la ventana crece unos 15 píxeles.
  En las tarjetas de la barra de medios sigue viéndose sólo lo que sale en
  pantalla.

- **Selección múltiple en la barra de medios, como en el Explorador.**
  **Ctrl+clic** suma o saca una tarjeta, **Mayús+clic** elige el tramo desde la
  última, **Ctrl+A** elige todas las de la pestaña, **Esc** limpia la selección
  (cuando hay varias) y arrastrar un **rectángulo** en el espacio vacío elige
  las que toca. Con varias elegidas: **Supr** (o clic derecho → **Quitar de la
  biblioteca**) las quita todas con **una sola** pregunta que dice cuántas;
  **arrastrar** una de ellas a otra pestaña las mueve a todas; arrastrarlas a
  la playlist las agrega todas, en su orden; y clic derecho → **Mover a la
  pestaña…** deja elegir la pestaña de una lista. Un clic común sigue
  proyectando y deja elegida sólo esa tarjeta. Las elegidas se ven con borde y
  fondo azul.

- **La miniatura muestra cómo se va a ver en pantalla.** En **Propiedades del
  medio**, arriba a la derecha, hay un cuadro 16:9 que dibuja la imagen (o el
  póster del video) igual que la salida: con su escala, zoom, corrimiento,
  tamaño fijo, color de relleno, brillo, tinte y desenfoque. Se actualiza **en
  vivo** al cambiar cualquier campo, antes de guardar. Se puede **arrastrar** el
  cuadro para correr la imagen y usar la **ruedita** para el zoom; los números
  de «Zoom» y «Correr» se mueven juntos. Las tarjetas de la barra de medios
  usan el mismo dibujo (sin desenfoque), así que después de guardar se ve el
  encuadre: por ejemplo, una página de PDF con «Ajustar» aparece con sus
  barras.

- **«Selah» y los títulos de los Salmos, a elección.** En el editor de temas,
  en un tema de Biblia, hay una casilla nueva: **Mostrar «Selah» y los títulos
  de los Salmos**. Viene **destildada**: «Selah» no se proyecta y tampoco el
  título que algunos archivos traen como versículo 0 de cada Salmo («Al músico
  principal…»). Tildándola vuelven. Vale en las diapositivas y en los
  resultados de búsqueda. Si un archivo trae el título pegado al principio del
  versículo 1 no hay forma segura de separarlo: se corrige a mano con
  «Corregir el texto…». Ninguna de las Biblias instaladas hoy trae «Selah» ni
  títulos, así que por ahora no se nota; está para las que se agreguen.

- **Corregir el texto de un versículo.** Clic derecho sobre un versículo de la
  grilla → **Corregir el texto…**. Se abre una ventanita con el texto tal como
  está guardado en la Biblia (de la versión principal; con dos versiones, la
  ventanita avisa que se corrige la principal), se arregla y se guarda: queda
  en la Biblia para siempre, no sólo en esa diapositiva, y si el versículo
  está en pantalla se actualiza solo. Si la versión cuenta varios versículos
  como un solo párrafo (la TLA), la corrección va a todos los de la
  diapositiva. Si dos versículos de la misma diapositiva tienen textos
  distintos en la versión principal, avisa y pide corregirlos de a uno.

- **Lista de audios en la pestaña Música.** Además de los botones para
  Spotify, la pestaña tiene ahora una **lista de audios propia**: se agregan
  archivos mp3, wav, m4a, ogg o flac (con ➕ o arrastrándolos desde el
  Explorador), se **ordenan** (↑ ↓, o A–Z por nombre) y se reproducen con su
  propia barra: reproducir y pausa, anterior y siguiente, adelantar y atrasar
  10 segundos, una barra para moverse dentro del audio y un **volumen propio**
  que no toca el del video ni el de Windows. Doble clic (o Enter) reproduce el
  audio elegido; al terminar, sigue solo con el que viene después, y en el
  último se detiene. La lista queda guardada: sólo se anota dónde está cada
  archivo, que no se mueve ni se copia. Va con su propio reproductor, aparte
  del que pasa los videos de fondo.

- **Videos pesados: el programa pregunta y se hace la copia al momento.** Al
  agregar un video de 4K o de 50 cuadros por segundo o más (con el botón
  Agregar o arrastrándolo), aparece «Este video es muy pesado para proyectar.
  ¿Hago una copia más liviana?». Con **Sí** se hace en el momento, con una
  barra que avanza y un botón Cancelar; con **No** el video se proyecta
  tal cual y el programa se acuerda, así que no hace la copia a escondidas.
  Si agregás varios, una casilla permite contestar lo mismo para todos. La
  biblioteca guarda los dos: el original, que no se toca, y la copia liviana,
  que es la que se proyecta. Para hacerla después, clic derecho sobre el
  video → **Hacer una copia liviana…**. Además, en el panel LIVE los videos
  pesados se ven con su imagen quieta (como los de YouTube), porque dibujar
  ahí un segundo video en movimiento le quitaba trabajo al proyector.

- **Pantalla de carga y «Acerca de» la primera vez.** Al abrir el programa
  aparece una pantalla con el logo, el nombre y la versión mientras carga, y se
  va sola cuando se ve la ventana principal. La **primera vez** que se abre, se
  muestra además «Acerca de EcclesiaCast», con el botón **Aceptar** en vez de
  Cerrar; no vuelve a salir (se sigue abriendo cuando quieras desde Ayuda).
  «Acerca de» ahora lleva el logo.

- **Pestaña Tiempos** (abajo a la derecha, junto a Música): las **secciones
  de la reunión** con su tiempo (viene con Alabanza 25 minutos, Anuncios 5 y
  Prédica 35; se cambian, se agregan, se quitan y se ordenan, y quedan
  guardadas). Se elige una y se maneja con Iniciar, Pausar, volver a cero,
  +1 y −1 minuto y Siguiente sección (si estaba corriendo, la que sigue
  arranca sola). Si se pasa del tiempo sigue contando en negativo y se pone
  en rojo. Abajo, el **cronómetro** del servicio con Iniciar, Pausar y Cero;
  es el mismo que muestra el recuadro «Cronómetro» del escenario (que sigue
  arrancando solo al abrir el programa). En el escenario hay un recuadro nuevo,
  **Temporizador**, que muestra lo que le queda a la sección en marcha, en
  rojo al pasarse; se agrega desde el editor de escenarios. El recuadro que
  antes se llamaba «Temporizador (cuenta regresiva)» pasó a llamarse **Cuenta
  regresiva (antes de empezar)** y sigue mostrando la cuenta que se proyecta.

- **Arrastrar medios dentro del programa.** Un medio de la barra se puede
  soltar en la playlist, en el lugar exacto y con la misma línea azul que las
  canciones, o en otra pestaña de la lista de la izquierda, a la que se muda
  (la pestaña de destino se resalta mientras pasás por encima). El archivo no
  se mueve de lugar.

- **Un vigía anota los cuelgues en el registro.** Si la ventana del operador
  se queda sin responder más de 2 segundos, el registro (carpeta «logs»)
  deja una línea «Ventana congelada» con las últimas cosas que hizo el
  programa (proyectar una diapositiva, poner un fondo, abrir un capítulo,
  guardar una canción o la playlist…, cada una con su nombre), y otra
  «Ventana descongelada» con cuánto duró. No cuesta nada mientras todo anda
  bien.

- **Pestaña Música** (abajo a la derecha, junto a Texto rápido, Aviso al pie,
  Resaltar y Notas): botones ⏮ ⏯ ⏭ y de volumen que manejan el Spotify
  instalado en la computadora, o el reproductor que esté abierto, con las
  teclas multimedia de Windows. No lleva ningún reproductor adentro.

- **Modo PC de bajo rendimiento** (Ver → Modo PC de bajo rendimiento, con
  tilde): para computadoras viejas o notebooks sin placa de video. Las
  transiciones cortan en la salida, el panel LIVE muestra la imagen fija del
  video en vez del video en movimiento y las vistas previas del operador se
  dibujan sin sombra ni contorno. Lo que ve la congregación conserva su
  diseño. El instalador ahora tiene una casilla, sin tildar, «Configurar para
  una PC de bajo rendimiento»; si se tilda, el programa arranca con el modo
  prendido (mientras todavía no hayas elegido nada en el menú).

- **Editor de escenario y varios escenarios**: la pantalla de los músicos ya
  no es fija. En el editor (▾ junto al botón Escenario, o Proyección →
  Editar los escenarios…) ubicás y agrandás recuadros sobre la pantalla y a
  cada uno le decís qué muestra: letra en vivo, próxima diapositiva, hora,
  cronómetro, temporizador (lo que falta de la cuenta regresiva), notas para
  el predicador, nombre de lo que está en vivo, texto fijo, aviso al pie o
  «igual a la pantalla principal»; cada recuadro con su tamaño de letra,
  color y alineación. Se guardan varios con nombre y se cambia entre ellos
  desde el ▾, también con la pantalla prendida. Vienen tres armados:
  **Cantantes**, **Predicador** e **Igual a la pantalla principal**. Lo que
  tenías configurado antes (hora, cronómetro, siguiente, notas, tamaño de
  letra) pasa solo a un escenario llamado «Mi escenario». El PREVIEW
  «Escenario» muestra el que está elegido.

- **Arrastrar y soltar archivos en la barra de medios**: soltá desde el
  Explorador imágenes, videos, PDF o PowerPoint y se agregan a la pestaña
  elegida, igual que con «Agregar». Mientras arrastrás, la barra se marca con
  un borde de color; si soltás algo que no sirve, la barra de estado lo avisa.

- **Las transiciones también sacan el texto**: la letra que se va sale con
  el mismo movimiento con que entra la nueva (se funde, se va por la
  izquierda, sube o se achica), también al hacer Clear o poner el logo.
  En Temas, al elegir la transición o su duración, la vista previa muestra
  un ejemplo de ida y vuelta, y hay un botón «▶ Ver ejemplo».

- **Resaltar desde el LIVE como en un cuadro de texto**: mientras arrastrás
  sobre la letra, las palabras se marcan en azul sólo en el LIVE; al soltar
  se resaltan en la pantalla.

- **Reordenar diapositivas se ve**: la tarjeta que llevás sigue al mouse, la
  original queda desvanecida y una barra marca el hueco entre las dos donde
  va a caer. Se pone ahí, sin cambiar de lugar con otra. Cerca del borde de
  arriba o de abajo la grilla se desplaza sola.

- **Nombre arriba de las diapositivas**: el panel central dice qué tiene
  cargado («Mi Gozo — Barak», «Juan 8 · RVR1960») y marca «EN VIVO» cuando
  es lo que está en pantalla. Si en pantalla hay otra cosa (estás mirando lo
  que viene), a la derecha dice «En vivo: …».

- **Los medios de la playlist se ven antes de proyectarlos**: un clic los
  muestra grandes en el centro, y el doble clic (o el botón «Proyectar») los
  pone en pantalla. Con las flechas se siguen proyectando solos, como antes.

- **Arrastrar canciones a la playlist**, desde la lista de canciones, al
  lugar exacto: una línea marca dónde va a caer.

- **Suprimir quita de la playlist** el ítem elegido, y se puede apretar
  varias veces seguidas.

- **Pasajes en la playlist**: el botón «➕ Playlist» de la Biblia abre una
  cajita con una cita ya escrita: el tramo del buscador («juan 8 5-10»), si
  no el versículo que está en pantalla, si no el capítulo. Ahí se puede
  escribir otra («juan 8 del 5 al 10»), ver el texto del pasaje con la
  versión, y tocar «Agregar» (o Enter; Esc cierra). Si la cita no existe en
  esa versión, la cajita lo dice y no deja agregar. Con clic derecho sobre un
  versículo se agrega ese, o todo lo que va desde el que está en pantalla
  hasta él, como antes.

- **Editar el nombre y la abreviatura de una Biblia** (clic derecho sobre la
  versión). La abreviatura nueva sale en la referencia y en los pasajes que
  ya estaban en las playlists.

- **Copias livianas de los videos pesados**: los videos 4K o de 60 cuadros
  por segundo (importados, descargados de YouTube o de logo) tienen solos una
  copia en 1080p a 30 cuadros, en H.264, guardada en
  `%LOCALAPPDATA%\EcclesiaCast\copias-livianas`. La biblioteca sigue apuntando
  al original; la copia se usa sólo al proyectar (y no con zoom para
  acercar). Se ve igual (0,996 de similitud) y un 4K a 60 pasó de 107 % a
  20 % de un núcleo y de 670 a 440 MB. Necesita ffmpeg; las copias se hacen
  de a una, con la menor prioridad, y nunca empiezan con la salida prendida.

- **Buscar canciones en internet** (📥 → Buscar en internet…, o Archivo):
  por nombre, artista o una frase de la letra. Busca en musica.com (su
  búsqueda rápida y su buscador completo, que encuentra por frase) y usa
  lrclib.net de respaldo. La letra llega separada en diapositivas, con los
  rótulos de la página («Coro:», «Verso 1») pasados a [Coro]/[Verso 1] y los
  párrafos largos partidos; se revisa y corrige antes de importar, y avisa si
  ya hay una canción con ese título.
- **Buscador de la Biblia por libro**: al escribir se filtran los libros
  («ju» → Jueces, Juan, Judas) y Enter completa el nombre para seguir con el
  capítulo; un solo libro posible abre directo sus capítulos. «juan 3 16»
  anda sin los dos puntos. Para buscar palabras dentro de los versículos se
  empieza con **?** («?paz»); Ctrl+K sigue buscando en todo.
- **PREVIEW con escenario**: dos botones, «Siguiente» y «Escenario», eligen
  si el PREVIEW muestra la diapositiva que sigue o la pantalla de escenario
  tal como la ven los músicos (aunque no esté prendida). Se recuerda.
- **Reordenar diapositivas arrastrando** en la grilla: la que soltás toma el
  lugar de la otra y el orden queda guardado en la canción.
- **Resaltar desde el LIVE**: clic en una palabra del panel LIVE la resalta en
  el proyector, arrastrar resalta una frase, y otro clic la saca.
- **Achicar la playlist o el panel de canciones y Biblia** con un clic en su
  título, para darle todo el alto al otro.
- **Menú arriba** (Archivo, Edición, Ver, Proyección, Ayuda) con todo lo que
  hoy son botones sueltos, más «Acerca de» y la guía de uso.
- **Diseño de la ventana**, desde el menú Ver: canciones y playlist a la
  derecha o a la izquierda, la playlist arriba o abajo de las canciones, los
  medios arriba o abajo de las diapositivas, y el PREVIEW arriba o abajo del
  LIVE. Todo queda guardado, con los anchos de cada panel, y «Volver al
  diseño original» deshace todo.

### Cambiado

- **Con el logo o el negro puesto, el video de fondo se pausa.** Antes seguía
  decodificándose y dibujándose detrás sin que nadie lo viera (con Black, hasta
  sonaba). Ahora el video de fondo, el video que rellena los bordes y la página
  web o ventana en vivo se detienen mientras el logo o el negro están en
  pantalla, y al sacarlos siguen donde estaban. Usa menos procesador y placa de
  video durante esos momentos.
- **El error de una imagen de Google se nota.** Si no se pudo agregar, la barra
  de abajo parpadea en rojo y el mensaje se destaca unos segundos.
- **La fecha del evento se elige en un calendario.** Ya no se escribe a mano:
  un selector de fecha en español, con ✕ para sacarla.
- **Se sacaron el brillo y el tinte de Propiedades.** Ya no se dibujan; un
  medio que los tenía se ve sin ellos.
- **El tiempo de una imagen se ve en la barra de reproducción.** «Cuánto tiempo
  se ve» vale ahora para cualquier imagen (antes sólo en primer plano), y
  mientras está en pantalla la misma barra de los videos muestra el tiempo
  que pasa: se puede pausar, adelantar, atrasar, arrastrar y volver al
  principio.
- **Las Biblias del instalador se traen antes de abrir la ventana.** La
  primera vez que abrís el programa después de instalarlo, mientras se ve la
  pantalla de carga, se copian a tu biblioteca las Biblias que elegiste (unos
  dos segundos por cada una en una notebook modesta). Antes se copiaban con la
  ventana ya abierta, y si tocabas algo en esos segundos el programa se
  quedaba esperando. Las veces siguientes no se nota: no queda nada por traer.

- **La letra de una canción ya no se dibuja encima de los cuadros de texto
  extra.** Si una diapositiva tiene un cuadro que ocupa al menos la mitad del
  ancho de la letra (un título, una traducción a lo ancho), la letra se achica
  y se acomoda en el espacio que queda, con un respiro de 12 píxeles. Los
  cuadros angostos de una esquina no le sacan nada. **Esto cambia cómo se ven
  las canciones que ya tengan un cuadro a lo ancho**: la letra puede quedar
  algo más chica que antes. Revisalas en el diseñador si alguna no te gusta.

- **Las miniaturas de las imágenes y de las páginas de un documento se dibujan
  con la forma de la imagen**, con 320 píxeles del lado largo (una página
  vertical queda vertical; una imagen 16:9, 320×180 como siempre). Antes las
  armaba Windows con el tamaño que le salía, y a veces no coincidía con lo que
  se proyecta. Así la tarjeta puede encuadrar la imagen igual que la pantalla.
  Las miniaturas que ya existían se rehacen **solas, una sola vez**, en
  segundo plano, al abrir el programa. Las de video no cambian.

- **Las páginas de un PDF o un PowerPoint entran con «Ajustar»**: se ven
  enteras, con barras a los costados si hace falta. Antes llenaban la
  pantalla y una página vertical quedaba recortada a una franja.
- **La ventana de Propiedades de un medio es más ancha y más baja**: dos
  columnas (a la izquierda qué es y cómo se encuadra, a la derecha cómo se
  ve y qué sigue), en vez de una sola que no entraba en una notebook.
- **Las notas de la edición impresa ya no se proyectan.** Algunos archivos de
  Biblias traen pegadas al texto cosas del libro de papel. Ahora se sacan al
  mostrar: las **rayas** (`----------`) y la nota entre corchetes que viene
  después (por ejemplo, la de Juan 7:52 y la de Marcos 16:8 en la NTV), los
  **títulos cortos entre corchetes** como «[Final largo de Marcos]» y los
  **números de versículo que la TLA deja en el medio** («43b (44) Sin
  embargo…»). Un párrafo entre corchetes que es texto de la Biblia, como el de
  1 Samuel 10:27 en la NTV, se queda. Vale en las diapositivas, en los
  resultados de búsqueda (Ctrl+K y el `?`) y en la cajita de «➕ Playlist», y
  por lo tanto también en el escenario, el control remoto y la salida web. Lo
  guardado no cambia, así que la búsqueda y la exportación siguen igual. En
  la biblioteca de prueba cambia 3 versículos de la NTV y 3 de la TLA; la
  RVR1960 y la NVI quedan como estaban.

- **LIVE, PREVIEW y ESCENARIO en un solo recuadro.** Arriba a la derecha, en
  vez de dos recuadros uno abajo del otro, ahora hay uno solo con tres
  pestañas: **LIVE** (lo que se proyecta), **PREVIEW** (la diapositiva que
  sigue) y **ESCENARIO** (lo que ven los músicos). Así queda más lugar para
  Texto rápido, Tiempos y las demás pestañas de abajo. Si hay un video en
  pantalla, sus botones (pausa, adelantar, la barra) se ven también en la
  pestaña PREVIEW. Para volver a los dos recuadros: **Ver → Separar el PREVIEW
  del LIVE**; el programa se acuerda de lo que elijas.

- **Menús, listas desplegables y globitos oscuros.** Los menús de arriba, los de
  clic derecho, las listas desplegables (la pantalla de salida, la playlist, los
  tipos de letra…) y los globitos que explican cada botón salían con el blanco
  de Windows, que desentonaba con todo lo demás. Ahora son oscuros, con la
  misma paleta del programa: lo que está bajo el mouse se marca en azul, lo
  tildado lleva una tilde clara y el valor actual de una lista se ve
  resaltado. Los globitos largos ya no se cortan: bajan de renglón.

- **Pestañas de medios: nombre, regla y borrado.** Con clic derecho sobre una
  pestaña: **Cambiar nombre** (se pueden usar emojis; sus medios y sus
  opciones la acompañan), **Configurar…** y **Eliminar** (avisa que los medios
  ya no se van a ver en el programa y que los archivos no se borran). En
  Configurar se elige que todo lo de la pestaña vaya como **fondo**, como
  **primer plano** o **como diga cada medio**; para primer plano hay una
  casilla «Al terminar, mostrar el logo». El programa ahora se acuerda de las
  pestañas por sí mismo: una pestaña vacía, o en otro orden, sigue ahí al
  volver a abrirlo.

- **Qué sigue después de un medio**, en Propiedades. Un video puede repetirse,
  quedar quieto, mostrar el logo o **seguir con otro medio de la biblioteca**.
  Una imagen en primer plano puede tener **segundos**: pasados, sale de la
  pantalla, muestra el logo o sigue con otro medio (por ejemplo, un aviso que
  se ve 10 segundos y deja paso al siguiente). Con 0 segundos se queda hasta
  que cambies.

- **Se sacó la lista inteligente** (botón ✨, ventana y menú). Casi nadie la
  usaba y complicaba la playlist. Las listas inteligentes que hubiera se borran
  solas al abrir esta versión (no guardaban canciones, sólo la regla); las
  playlists armadas a mano no se tocan.

- **Canción repetida: el programa pregunta.** Al guardar una canción nueva o
  traerla (escrita desde cero, de un archivo, de ProPresenter o de internet)
  con un título que ya existe (sin distinguir mayúsculas ni acentos), una
  ventanita ofrece **Guardar como «Título (1)»** (con el primer número libre;
  las dos quedan), **Reemplazar** la que ya estaba (conserva su tema) o
  **Descartar** la nueva. Si se traen varias juntas, una casilla «Hacer lo
  mismo con las demás» evita responder una por una. Antes los archivos y
  ProPresenter salteaban en silencio las repetidas, y desde cero se guardaba
  una segunda igual. En la ventana de ProPresenter ya no está la casilla
  «Omitir las que ya están»: la pregunta la reemplaza.

- **Resaltar: varias cosas, y sólo la que elegís.** Al marcar en el LIVE
  (clic o arrastre) se resalta sólo esa vez en el texto, no todas las veces que
  aparece la palabra. Con **Shift** se suma otra marca sin perder las
  anteriores, y marcar de nuevo algo resaltado lo saca. En la pestaña Resaltar
  se pueden escribir varias palabras o frases separadas por **;** («gracia;
  fe»), y esas sí se pintan en todas las veces que aparecen. Al cambiar de
  diapositiva se borra todo. El resaltado también sale en la página para OBS y
  vMix.

- **Las versiones de la Biblia, en una fila.** Cada versión es un botón con su
  abreviatura (RVR1960, NVI, NTV, TLA): un clic usa sólo esa; Ctrl+clic suma
  o saca una segunda, que se proyecta debajo de la primera (si ya había dos,
  la nueva reemplaza a la segunda y la primera se queda; debajo de la fila lo
  dice «Ctrl+clic: sumar una segunda versión»). Las activas se ven
  encendidas, la primera llena y la segunda con borde. El botón ▸ abre la
  lista con los nombres completos y el programa se acuerda si la dejaste
  abierta. Con clic derecho sobre una versión: editar nombre y abreviatura,
  eliminar y **exportar a un archivo** que el mismo programa vuelve a importar
  (📥), para llevarla a otra computadora. Los botones ✏️ y 🗑 sobraron y se
  fueron.

- **Videos de YouTube más claros en la barra de medios.** Al agregar uno (por
  el navegador o pegando el link) el programa pregunta si se reproduce por
  internet o si se descarga para usarlo sin conexión. Los que se reproducen por
  internet llevan una marca «🌐 internet» en la tarjeta, y los descargados no.
  La descarga queda en la pestaña de medios que estaba elegida (ya no en
  «Descargados»), y «Descargar para uso local» aparece sólo en el menú de los
  videos de YouTube.

- **Las pestañas de medios van apiladas a la izquierda**, una debajo de la
  otra y con la elegida resaltada, en vez de en fila arriba. El ＋ para
  agregar una pestaña quedó junto al título MEDIOS. La barra de medios
  arranca un poco más alta (170 en vez de 150) para que entren.
- **Se fue el botón «Sin fondo» de la barra de medios**: queda el de la barra
  de arriba, el menú Proyección y la tecla F4.
- **Un solo ➕ para agregar canciones**: al tocarlo ofrece Crear desde cero,
  Buscar en internet…, Traer de ProPresenter… e Importar archivo (.txt,
  .pro)…. Desaparece el botón 📥 ▾ que estaba al lado.
- **Menos botones arriba**: el ⏱ (cuenta regresiva) y el 💾 (copia de
  seguridad) salieron de la barra, porque ya estaban en los menús. En
  Proyección → Cuenta regresiva… el ítem lleva una tilde y dice «en marcha»
  mientras la cuenta corre; guardar y restaurar copias siguen en Archivo.
- **Ayuda → Acerca de** es una ventana propia, oscura como las demás: quién
  desarrolló el programa, para qué se hizo, el versículo (Mateo 10:8), la
  licencia y el enlace a GitHub, que se abre con un clic.
- **Ctrl+K busca en todas las Biblias instaladas** y cada versículo dice de qué
  versión es («Salmos 55:22 · RVR1960»). Al elegirlo se abre en esa versión,
  no en la que estaba elegida. Cada versión aporta como mucho unos pocos
  resultados, para que una no tape a las demás. En la Biblia la frase tiene
  que empezar al principio de una palabra: «echa sobre» ya no se llena de
  «derecha sobre» antes de llegar a «Echa sobre Jehová tu carga».
- **F1 es Black y F2 es Clear** (antes al revés), y los botones de arriba
  quedaron en ese orden.
- El panel **LIVE va arriba** y el PREVIEW debajo: lo que está en pantalla es
  lo que más se mira.
- La **barra de reproducción del video** (reproducir, pausar, ±10 s y la
  barra para moverse) pasó de la barra de medios a **debajo del LIVE**. Con el
  logo puesto se oculta, porque el video que sigue corriendo detrás no es lo
  que ve la congregación.
- **Un clic en un ítem de la playlist lo carga sin proyectarlo** (antes hacía
  falta el clic derecho). El doble clic lo proyecta, como siempre. En los
  medios de la playlist el clic sólo lo marca, porque cargar un medio ya lo
  pone en pantalla.
- **Fondo al azar por canción**: si elegiste un fondo a mano, se respeta. El
  sorteo sólo elige cuando no hay fondo o cuando el que está salió sorteado.
- **Los versículos llenan la pantalla**: el tema de Biblia arranca en letra
  120 (era 76). Un versículo corto ya no queda chico en el medio, y uno largo
  se sigue achicando hasta entrar. Si ya habías cambiado ese tamaño a mano,
  no se toca.
- Las **tarjetas de las diapositivas** son un poco más grandes, todas iguales,
  y muestran la letra entera: si no entra, se achica en vez de cortarse con
  «…».
- En la lista de canciones, las que no tienen artista ocupan un solo renglón.
- **El texto nunca se sale del recuadro.** Si ni con la letra mínima del tema
  entra, el versículo se reparte en dos o más diapositivas («2:2-18 (1/2)»),
  cortando al final de una oración. Con dos versiones se reparten las dos
  juntas. En las canciones, que no se parten, la letra se sigue achicando
  por debajo del mínimo en vez de cortarse. Probado con el versículo más
  largo (Ester 8:9) y uno de los más cortos (Juan 11:35).
- **Los versículos que la TLA cuenta juntos van en una sola diapositiva**
  («Génesis 32:3-4»), sin los números que la TLA pone al principio («3-4
  (4-5)»). Antes el mismo párrafo se repetía en cada versículo: en 2 Crónicas
  2 eran 17 diapositivas iguales de casi 3.000 letras.
- **El texto ya no se pisa con la referencia**: si el recuadro del tema pasa
  por encima de la referencia, el texto se acomoda en lo que queda libre.
- El **número de la tarjeta** va abajo a la derecha, encima del texto, en vez
  de ocupar un renglón arriba.

### Corregido

- **Textos de ejemplo libres.** Las vistas previas del editor de temas y de
  escenarios mostraban «Grande es tu fidelidad», «Sublime gracia» y la RVC/NTV,
  que tienen derechos de autor. Ahora muestran «Santo, santo, santo» y Juan 3:16
  en la Reina-Valera 1909 y la Biblia libre para el mundo.
- **La página del celular decía «Content»** (en inglés) arriba a la derecha:
  ahora dice «En pantalla».
- **El ícono de cada ítem de la playlist se veía negro** sobre el fondo oscuro:
  ahora es blanco.

- **El cambio de una imagen a otra es un fundido limpio.** Grabando la salida
  cuadro por cuadro se vio que el relleno desenfocado de la imagen vieja
  desaparecía de golpe al empezar el cambio (bordes negros) y el de la nueva
  aparecía de golpe al terminar. Ahora la imagen vieja queda entera, con su
  relleno, mientras la nueva se funde encima con el suyo.
- **El cambio de una imagen a otra ya no se demora.** Se midió: la imagen nueva
  se leía en el momento del cambio y bloqueaba la ventana (120 ms una portada
  de 1350 px, 60 ms una página 4K), la agrandaba al leerla aunque fuera más
  chica que la pantalla, y el relleno desenfocado se dibujaba en vivo (250 ms,
  y de nuevo en cada paso del fundido). Ahora se lee en segundo plano (la
  imagen vieja sigue en pantalla hasta que la nueva está lista), se empieza a
  leer cuando apoyás el mouse sobre la tarjeta, no se agranda de más, y el
  relleno desenfocado es una imagen chica ya desenfocada (9 ms).
- **El menú del teclado se ve en los tooltips.** Con el diseño avanzado las
  teclas F1, F2, F3, F4, Esc y Ctrl+Enter ya no están escritas en los botones;
  ahora las dice el globito de cada uno.
- **La flecha pasa al versículo siguiente después de buscar uno.** Escribías
  «juan 3 16», Enter, y al apretar → el cursor se movía dentro de la caja en
  lugar de ir al 17. Ahora, mientras no escribas nada más ni hagas clic en la
  caja, las flechas ← → siguen moviendo las diapositivas, como en BibleShow.
  Además, si marcabas un versículo sin proyectarlo y apretabas →, saltaba al
  capítulo anterior: ahora proyecta el versículo marcado (y ← el anterior).
- **El sonido vuelve solo si cambiás la salida de audio de Windows.** Al
  cambiar los parlantes por los auriculares (o un parlante Bluetooth) y
  volver, la música y los videos quedaban mudos hasta cerrar y abrir el
  programa. Ahora el programa se entera del cambio: lo que está sonando se
  vuelve a abrir en la salida nueva, en el mismo lugar, y lo que se ponga
  después ya arranca bien. Por las dudas, en **Ver → Reiniciar el sonido**
  hay un botón que hace lo mismo a mano. Los videos de YouTube siguen la
  salida de Windows por su cuenta.

- **Al elegir otro medio ya no hay un salto a negro.** Pasar de una imagen a
  otra, de un video a una imagen o de una imagen a un video hacía un
  parpadeo negro: la imagen vieja desaparecía de golpe y la nueva subía desde
  la nada. Ahora la anterior se queda en pantalla (la imagen, o el último
  cuadro del video) y la nueva se funde por encima. Con **bajo rendimiento**
  se mantiene lo anterior en pantalla pero el cambio es directo, sin fundido.
  Hacia un video de YouTube todavía hay un instante negro mientras carga.

- **El logo y el negro tapan también a un video de YouTube.** Con un YouTube
  sin descargar en pantalla, F3 (logo) y F1 (negro) no lo tapaban: había que
  cambiar a otro medio para que el logo se viera. Ahora, mientras el logo o el
  negro están en pantalla, el YouTube se esconde y se pausa (no suena por
  detrás), y al volver sigue desde donde estaba.

- **El aviso de cada tarjeta de la grilla dice lo que hace.** En la Biblia el
  globo de ayuda decía «Arrastrar: cambiarla de lugar», pero los versículos y
  los capítulos no se pueden arrastrar. Ahora cada tarjeta muestra lo suyo: el
  versículo dice cómo agregarlo a la playlist o corregirlo, y las tarjetas
  **ANTERIOR** y **SIGUIENTE** dicen a qué capítulo llevan. Las canciones
  siguen diciendo que se pueden arrastrar.

- **La imagen del tema no tapa al medio elegido.** Si el tema tenía una imagen
  de fondo (como el de la Biblia), esa imagen quedaba encima del video o de la
  foto que el operador había puesto, y se veía la del tema. Ahora, mientras hay
  un medio en pantalla, gana el medio; la imagen del tema vuelve cuando se
  quita el medio.

- **Con «Clear (F2)» se van también los cuadros de texto extra.** Al quitar la
  letra de la pantalla se iba el texto principal, pero los cuadros que se le
  agregaron a una diapositiva quedaban a la vista. Ahora se van y vuelven junto
  con la letra.

- **Varios cuadros de texto en una diapositiva del diseñador.** Con más de un
  cuadro sólo se podía editar el que elegías en la lista de la derecha, y el
  marco grande de la letra quedaba encima de los cuadros chicos sin dejar
  tocarlos. Ahora un clic (o doble clic para escribir) sobre cualquier cuadro
  lo elige, y si se superponen gana el más chico.

- **El zoom y el corrimiento de «Rellenar» trabajan sobre la imagen entera.**
  Antes, «Rellenar» recortaba lo que sobraba **primero** y el zoom y el
  corrimiento movían ese pedazo ya recortado: con una página vertical (la tapa
  de un manual) no se podía mostrar la parte de abajo, y al alejar el zoom el
  recorte se achicaba con negro alrededor en vez de mostrar más de la página.
  Ahora la imagen se dibuja entera y lo único que recorta es el borde de la
  pantalla: alejando el zoom se ve más de la imagen (con el color de relleno
  donde no llega), y corriéndola se llega de arriba a abajo. El zoom ahora gira
  alrededor del **centro de la pantalla**. «Ajustar» y «Estirar» no cambiaron.
  Vale para la salida, el LIVE y el PREVIEW, los videos y las miniaturas. Para
  poder llegar al final de una página alta, **«Correr» ahora admite hasta
  ±1000 %** de la pantalla (antes ±100 %). Con un tamaño fijo, el cuadro se
  queda quieto y la imagen se mueve y se agranda detrás.

- **«Rellenar» deja la imagen centrada.** Antes quedaba pegada arriba a la
  izquierda: una foto vertical mostraba sólo su parte de arriba y una muy
  ancha, sólo su parte izquierda. Ahora lo que sobra se recorta parejo de los
  dos lados, como en los demás programas. Las imágenes 16:9 se ven igual; si
  alguna otra ya tenía un corrimiento puesto, puede que haya que acomodarla.

- **Las páginas de PDF y PowerPoint se ven nítidas con zoom.** Se dibujaban a
  1920 píxeles, justo el tamaño de la pantalla, y al hacer zoom en el Encuadre
  se agrandaba esa copia y se pixelaba. Ahora las páginas nuevas se dibujan al
  **doble** (4K: 3840 píxeles del lado largo, sea la página vertical o
  apaisada), y al proyectar una imagen con zoom se lee al tamaño que de verdad
  hace falta (el ancho de la pantalla por el zoom, sin pasar del tamaño del
  archivo ni de 4096). Sin zoom todo se lee igual que antes. Las páginas que ya
  estaban importadas siguen como estaban: clic derecho sobre una página →
  **Volver a importar en alta calidad…** dibuja de nuevo todo ese documento
  (usa el PDF que el programa guarda desde ahora; para páginas viejas pide
  elegir el original una vez). Cada documento guarda ahora una copia de su PDF
  junto a sus páginas, y se borra con la última página.

- **Cambiar la escala o el encuadre de un medio que está en pantalla no
  llegaba a la pantalla principal**: el LIVE lo mostraba, pero la salida
  seguía igual hasta volver a elegirlo. Ahora se ve en el momento, y un video
  no se reinicia por eso.
- **La barra azul al reordenar diapositivas ya no se escapa.** Si se movía el
  mouse rápido, la barra (y la copia de la tarjeta) aparecían encima de la
  barra de medios. Ahora se dibujan sólo dentro del panel de diapositivas, y
  la barra se esconde si el mouse está afuera.

- **LIVE y PREVIEW ya no se deforman al cambiar el ancho del panel
  derecho.** Los dos cuadros mantienen siempre la proporción de la pantalla
  elegida en «Salida» (por ejemplo 16:9). Si el panel se ensancha, el cuadro
  no crece hacia abajo: queda del alto que tenía, centrado, con espacio a los
  costados; si se angosta, se achica entero.

- **El PREVIEW ya no muestra la letra encima del anuncio.** Con un medio en
  primer plano en pantalla, el cuadro «Siguiente» dibujaba la próxima
  diapositiva sobre la imagen del anuncio, pero al proyectarla el anuncio
  sale. Ahora el PREVIEW muestra la letra sobre el fondo que va a quedar (el
  fondo normal, o ninguno).

- **Las flechas ya no se pasan solas al ítem siguiente de la playlist.** Con
  la tecla apretada, las flechas llegaban al final del pasaje, ponían de fondo
  el video que seguía en la playlist y saltaban al ítem de después, todo en
  menos de un segundo. Ahora se frenan en el final (o el principio) de cada
  ítem y la barra de estado avisa «Fin del pasaje: → otra vez pasa a «…»».
  Sólo una pulsación nueva (no la repetición de la tecla apretada) pasa al
  siguiente ítem, y la repetición de esa misma pulsación se ignora.

- **Las vistas previas de las imágenes volvían en blanco al reabrir el
  programa** (se notaba en Anuncios). La miniatura es un archivo aparte de
  la imagen; si ese archivo desaparecía, la biblioteca seguía apuntando a él
  y sólo se rehacía en los videos. Ahora al abrir se vuelven a hacer las de
  las imágenes que la necesiten, y la limpieza de miniaturas ya no borra las
  que se están creando en ese momento. Además, un medio sin pestaña (no se
  veía en ninguna) pasa a Fondos, y una copia de prueba del programa ya no
  toca las miniaturas de la biblioteca real.
- **Los saltos de línea ya no cortan la búsqueda en las letras**: «las cadenas
  de la muerte» encuentra *Hay Libertad* aunque la letra tenga un salto entre
  «cadenas» y «de». Los espacios de más y los saltos cuentan como uno solo,
  tanto en lo que se escribe como en lo guardado, y también vale para el
  texto de la Biblia. Sirve en Ctrl+K y en el buscador de la lista de
  canciones.
- **El resaltado quedaba puesto** al pasar a otra diapositiva o versículo,
  marcando la misma palabra en el texto nuevo. Ahora cada diapositiva
  arranca sin resaltar.
- **El doble clic en la playlist no proyectaba**: la fila se quedaba con el
  clic antes de que la lista lo viera. Ahora lo atiende la fila misma, y lo
  mismo en la lista de canciones y en los resultados de búsqueda de la
  Biblia, que estaban armados igual.
- Abrir un capítulo entero desde la playlist podía proyectar, con doble
  clic, un versículo que había quedado marcado de lo anterior.
- **Un versículo solo quedaba corrido hacia arriba**: el lugar de la segunda
  versión se reservaba igual aunque no hubiera segunda versión, y en uno
  largo eso sacaba la última línea del recuadro.
- **Descargar de YouTube ahora anda solo, sin instalar nada.** Fallaba con
  «Could not copy Chrome cookie database» y con el error 403 porque el
  programa de descargas (yt-dlp) de la PC era viejo. Ahora EcclesiaCast baja
  y mantiene su propio yt-dlp y el componente que YouTube exige hoy (unos 60
  MB, con una barra de progreso la primera vez), lo actualiza cada tres días y, si YouTube lo rechaza, lo actualiza y
  vuelve a intentar. La sesión de YouTube de la iglesia se la pide al
  navegador del programa, en lugar de leer el archivo que Windows tiene
  bloqueado. Si igual falla, el aviso lo explica en español y recuerda que
  el video se puede proyectar por internet.
- **Playlist que mostraba siempre lo primero**: si en el buscador de
  canciones quedaba algo escrito, las canciones de la playlist que no
  coincidían con esa búsqueda no se podían abrir. Ahora se borra el filtro.
- **Volver de la Biblia a la misma canción** dejaba el capítulo en la
  grilla, porque la canción «ya estaba elegida».
- Enter en la caja de la Biblia, con una referencia escrita de antes y una
  canción en la grilla, proyectaba una diapositiva de la canción.
- **El video tironeaba con el ahorro de energía de Windows**: ahora lo
  decodifica la placa de video. Medido con los loops HEVC de 1920×1280 de la
  iglesia: cerca de la cuarta parte del procesador que antes, y 22 de 22 a 30
  cuadros por segundo.
- **Imagen después de un video quedaba trancada en el LIVE**: al poner una
  imagen (la de la ofrenda) sobre un video, el panel LIVE del operador seguía
  mostrando el último cuadro del video, y en el proyector ese cuadro quedaba
  escondido detrás de la imagen. Un cuadro que ya estaba en camino se dibujaba
  después de borrar la pantalla: pasaba en 19 de 20 cambios; ahora en 0.
- **El panel LIVE ya no carga la PC con el video**: recibía el cuadro entero
  del proyector (1920×1280, unos 10 MB) 30 veces por segundo para mostrarlo
  en una cajita de 300 píxeles. Ahora recibe una copia chica, 15 veces por
  segundo. Un video pausado y reemplazado por una imagen ya no queda abierto
  ocupando memoria.
- Windows ya no pone a EcclesiaCast en «modo eficiencia» cuando la ventana
  del operador no está al frente (plan Equilibrado), que es lo que puede
  hacer tironear el video si se hace clic en otro programa.

## [1.0.0-beta.4] — 2026-09-11

### Agregado

- PDF y PowerPoint: al agregar medios ahora se pueden elegir archivos `.pdf`
  y `.pptx`. Cada página entra como un fondo de pantalla completa, en orden,
  listo para poner en la playlist y pasar con las flechas. El PDF lo dibuja
  el propio Windows (no hace falta instalar nada) y las presentaciones las
  convierte el PowerPoint que tengas; si no tenés PowerPoint, el programa te
  dice que la exportes a PDF.
- Buscador único (botón 🔍 o **Ctrl+K**): una sola caja que busca al mismo
  tiempo en canciones, en la Biblia activa y en los medios. Las flechas
  recorren los resultados sin sacar el cursor de la caja y Enter carga el que
  elijas.
- Salida para la transmisión: la ventana del control remoto (📱) ahora trae
  una dirección para pegar en el «Browser Source» de OBS o el «Web Input» de
  vMix. Sale la letra que está proyectada, sola y con el fondo transparente,
  para ponerla encima de la cámara — sin placa capturadora ni una segunda
  computadora. Agregando «&fondo=negro» se ve sobre negro, para los programas
  que no manejan transparencia.
- Listas inteligentes (botón ✨ del panel PLAYLIST): listas que se arman
  solas con la biblioteca — lo que agregaste hace poco, lo que hace rato que
  no cantás, todo lo de un artista o todo lo que diga una palabra. Para que
  la segunda funcione, ahora se anota cuándo se proyectó cada canción.
- Recorte y color de los medios, en el Inspector: elegís desde qué segundo
  arranca un video y hasta cuál llega (para saltear la cortina con que
  arrancan muchos videos, y que el bucle respete el recorte), y ajustás el
  brillo —oscurecer un fondo cargado es lo que hace legible la letra— y un
  tinte de color.
- Varios cuadros de texto por diapositiva, desde el diseñador: además de la
  letra, podés agregar los que quieras (el nombre de la serie, la cita, una
  traducción), moverlos y redimensionarlos igual que la caja de siempre, y
  darle a cada uno su tipografía, tamaño, color y alineación. Se escriben con
  doble clic sobre la diapositiva. «Aplicar formato a todas» reparte el
  formato, no las palabras: cada diapositiva conserva sus propios cuadros.
- Encuadre de imágenes y videos en el Inspector de medios: zoom hacia adentro
  y hacia afuera, correrlo a los lados o arriba y abajo, y un tamaño fijo en
  pantalla (con medidas comunes a mano) para cuando la pantalla de la iglesia
  no tiene la forma de la imagen del proyector. Lo que el medio no cubre se
  rellena con un color o con otra imagen o video de la biblioteca — el truco
  de siempre es una copia desenfocada del mismo video.
- Transiciones por tema: además del fundido de siempre, la diapositiva puede
  entrar desde la derecha, subir desde abajo, acomodarse con un zoom suave o
  no tener transición (corte). Se elige en el editor de temas, con su
  duración, así las canciones pueden fundir y la Biblia cortar. Los temas que
  ya existen se quedan con el fundido que venían haciendo.
- Notas para la plataforma, en la pestaña «Notas» de la columna derecha: se
  ven sólo en la pantalla de escenario — el guion de quien predica, un aviso
  para la banda — y nunca llegan a la congregación. Si son muchas, se achican
  para entrar enteras, y quedan guardadas para la próxima vez.
- Cuenta regresiva antes del servicio, en el botón ⏱ de la barra de arriba:
  se proyecta sobre el fondo que tengas puesto, contando los minutos que
  faltan o hasta una hora del reloj, con un texto arriba («Empezamos en») y
  otro para cuando llega a cero («¡Bienvenidos!»). También se ve en la
  pantalla de escenario, para que la banda sepa cuánto falta. Lo que escribís
  queda guardado para el domingo siguiente.
- Respaldo y restauración de la biblioteca desde el programa, en el botón 💾
  de la barra de arriba: guarda todo (canciones, Biblias, temas, medios y
  playlists) en un solo archivo `.ecbackup` con el programa abierto, y lo
  vuelve a poner cuando hace falta. La restauración se aplica al reabrir el
  programa y deja guardada la biblioteca anterior por las dudas.
- Límite de intentos del PIN en el control remoto: cinco PINes equivocados
  desde el mismo teléfono lo dejan afuera cinco minutos, con la espera a la
  vista y contando. Cada teléfono cuenta por su cuenta, así que uno bloqueado
  no deja afuera al resto del equipo, y apagar y prender el control remoto
  destraba a quien se bloqueó solo.
- Varios logos de iglesia, uno por tipo de reunión: cada uno puede ser una
  imagen, un video en bucle o texto libre con su tipografía, tamaño y colores.
  La flecha al lado de Logo (F3) los lista y cambia al vuelo; se administran
  en su propia ventana con vista previa.
- El logo se puede poner de fondo, detrás de la letra, con el desenfoque que
  tenga configurado.
- Importación nativa desde ProPresenter: busca sola dónde está instalado
  (incluida la carpeta de OneDrive), muestra sus bibliotecas con cuántas
  canciones tiene cada una y las trae todas de una vez, salteando las que ya
  están. También se puede señalar una carpeta a mano.
- Corrector ortográfico en español al escribir letras, avisos y textos de
  logo: subraya las palabras dudosas y ofrece sugerencias con el clic derecho.
  Trae un diccionario propio con vocabulario bíblico, al que se le pueden
  agregar palabras desde el mismo menú.
- Reproducción continua por pestaña de medios: al terminar un video arranca
  el siguiente y al final vuelve al primero, para dejar un bucle de avisos.
- Descarga de videos de YouTube para uso local (requiere yt-dlp instalado
  aparte), que quedan en su propia pestaña «Descargados».
- Fondo al azar: un botón que sortea uno de la pestaña que estés viendo, y una
  opción para que cada canción se lleve un fondo distinto al proyectarla. El
  sorteo no repite hasta agotar la pestaña ni da el mismo dos veces seguidas.
- Pantalla de escenario: un tercer monitor para los músicos y el predicador,
  con la letra que está proyectada, la que sigue, la hora y un cronómetro del
  servicio. Muestra la letra incluso con Clear o Black puestos, y avisa cuál
  de los dos está activo. Se elige qué mostrar y de qué tamaño.
- Control desde el celular por la red de la iglesia: flechas, Clear / Black /
  Logo, sin fondo, prender y apagar la salida, saltar a cualquier diapositiva
  y a cualquier elemento de la playlist. Se entra escaneando un código QR y
  con un PIN de cuatro dígitos, y queda encendido para el próximo servicio.

- Los tamaños se escriben como número, con botones − y + de a un punto (Shift
  salta de a diez): tamaño de letra, interlineado, tamaño de la caja en
  porcentaje y su posición exacta en píxeles.
- Contorno de la letra (grosor y color) e intensidad y difusión de la sombra,
  tanto en el tema como diapositiva por diapositiva. Resuelve la letra blanca
  sobre fondo blanco.
- El tema elige el uso de mayúsculas: como está escrito, TODAS MAYÚSCULAS,
  Cada Palabra, como oración o todas minúsculas.
- Barra de reproducción del fondo: volver al principio, ±10 segundos,
  reproducir/pausar y una barra de progreso arrastrable, para videos de
  archivo y de YouTube.
- Desenfoque del fondo (imagen, video o YouTube) ajustable en vivo desde la
  barra de medios, y guardado con cada medio en el Inspector.
- "Sin fondo" pasó a la barra de arriba con la tecla F4.

### Cambiado

- El texto rápido ocupa la columna derecha, desde abajo del Live hasta el pie.
- La barra de medios se ubica abajo a la izquierda, se agranda arrastrando
  (el alto queda guardado) y los medios se recorren en vertical.
- Los botones explican qué hacen al pasar el mouse, y los globos duran 30 s.

### Corregido

- Leer un capítulo a mano ya no salta al siguiente elemento de la playlist:
  antes, si la playlist tenía un pasaje (ej. Juan 3:16-18) y el operador
  recorría ese mismo capítulo por su cuenta, al llegar al final del rango la
  flecha se iba al elemento siguiente.
- El panel LIVE del operador muestra el video de fondo **en movimiento**, no
  una foto fija: dibuja el mismo cuadro que está en el proyector, sin
  decodificar nada dos veces (+32 MB y la misma CPU). Los videos de YouTube
  siguen mostrándose como póster.
- El video de fondo usa casi 100 MB menos de memoria (742 → 649 MB con un
  1080p): el colchón de lectura de VLC pasó de segundo y medio a medio
  segundo, que para un archivo del disco de la misma PC alcanza.
- La página para la transmisión ya no se bloquea sola: si la dirección pegada
  en OBS tiene un PIN viejo, el programa la rechaza pero **no** deja afuera a
  esa computadora, y al corregir la dirección entra en el acto. Antes se
  bloqueaba a segundo y medio de insistir, y quedaba cinco minutos afuera aun
  con la dirección ya corregida.
- Un lector de pantalla ahora dice qué es cada cosa: las canciones, las
  diapositivas, los pasajes y los ítems de la playlist se anuncian por su
  nombre en vez del nombre interno del tipo, y los botones que son sólo un
  ícono llevan su nombre escrito.
- Apagar la salida dejaba el video sonando y avanzando; ahora se pausa y
  retoma donde estaba cuando la salida vuelve.
- Quitar el fondo dejaba la pantalla vacía cuando el fondo se había aplicado
  sin diapositiva en vivo; ahora la letra vuelve sola.

## [1.0.0-beta.2] — 2026-07-20

### Corregido

- Al navegar la playlist con las flechas, entrar a un pasaje bíblico caía en
  el versículo 1 del capítulo en vez del primer versículo del pasaje, el
  pasaje no terminaba nunca (la flecha seguía de largo por el capítulo y hasta
  cruzaba de capítulo en vez de pasar al siguiente elemento), y entrar a un
  medio proyectaba encima el texto del elemento anterior.
- Apretar Enter dos veces sobre una referencia tipeada ("Juan 3:16")
  proyectaba el versículo 1 del capítulo; ahora repite el versículo pedido.

## [1.0.0-beta.1] — 2026-07-19

Primera versión instalable de EcclesiaCast.

### Proyección

- Salida a un segundo monitor, con selector de pantalla y encendido/apagado.
  La ventana de salida nunca roba el foco del teclado.
- Estados Clear / Black / Logo (F1, F2, F3) y apagado de salida (Esc).
- Vista previa de la diapositiva siguiente y de lo que está en vivo.
- Aviso al pie (lower third) por encima de todo lo proyectado.
- Resaltado tipo marcador sobre el texto en vivo.
- Texto rápido para anuncios al momento (Ctrl+Enter).

### Canciones

- Biblioteca de canciones con autor, edición y borrado.
- Importación desde archivos `.txt` y desde archivos nativos de ProPresenter 7
  (`.pro`), incluidos los bloques RTF embebidos.
- Grilla de diapositivas con desplazamiento automático hacia la que está en vivo.

### Biblia

- Varias versiones importables desde JSON (formato de repositorios libres y
  formato tipo YouVersion) y desde XML Zefania.
- Catálogo de los 66 libros con abreviaturas en español y búsqueda de
  referencias tolerante ("Juan 3:16", "jn 3:16-18", "sal 23").
- Hasta dos versiones en pantalla a la vez.
- Navegación continua entre capítulos y libros con tarjetas de salto.

### Temas

- Temas de formato editables, con tema propio por canción.
- Diseñador de diapositiva con caja arrastrable, manijas de tamaño y edición
  del texto en el lugar.
- Tipografía, color, alineación, sombra, fondo y oscurecedor configurables.

### Fondos y medios

- Biblioteca de medios con pestañas por categoría.
- Fondos de imagen y de video en bucle, con el texto por encima.
- Comportamiento Fondo o Primer plano, escalas Rellenar / Ajustar / Estirar,
  fin del video en Bucle / Detener / Logo, silencio y volumen.
- Videos de YouTube proyectados con el reproductor oficial, usando la sesión
  del propio navegador integrado.
- Inspector de propiedades por medio.

### Playlist

- Playlists del servicio con canciones, pasajes y medios.
- Navegación continua con las flechas entre los elementos de la playlist.
- El tamaño de los paneles y de la ventana se recuerda entre sesiones.

### Instalación

- Instalador para Windows de 64 bits, con .NET y VLC incluidos: no hace falta
  instalar nada más.
- El runtime de WebView2 (necesario para YouTube) se instala automáticamente
  si falta.
- Los datos (canciones, Biblias, temas y medios) viven en
  `%APPDATA%\EcclesiaCast` y **no** se borran al desinstalar.
