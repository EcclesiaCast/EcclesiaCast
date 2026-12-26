# Guía de uso de EcclesiaCast

Guía práctica para operar un servicio. Si es tu primera vez, seguí las
secciones en orden.

La guía describe la versión de **Windows**. Si usás una **Mac**, leé antes la
sección [16. EcclesiaCast en Mac](#16-ecclesiacast-en-mac-beta): cómo instalarlo,
qué teclas cambian y qué todavía no tiene.

## 1. Elegir la pantalla de salida

Arriba a la derecha, en **Salida**, elegí el monitor del proyector (EcclesiaCast
prefiere solo el que no es el principal). El botón **🔴 Poner en vivo** enciende
y apaga la proyección; **Esc**
también la apaga.

La pantalla elegida se recuerda para la próxima vez.

Si la barra de arriba te ocupa mucho lugar, la flechita **▴** de la izquierda (o
**Ver → Achicar la barra de arriba**) la deja finita, con los mismos botones.

Al abrir el programa aparece una pantalla de carga con el logo y la versión,
que se va sola cuando carga la ventana principal. La ventana abre **maximizada**;
si la última vez la dejaste sin maximizar, abre con ese tamaño y en ese lugar. La **primera vez** que se
abre, además, se muestra **Acerca de EcclesiaCast**: tocá **Aceptar** y sigue.
No vuelve a aparecer, pero lo podés abrir cuando quieras en **Ayuda → Acerca de
EcclesiaCast**.

### Pantallas LED

La controladora de una pantalla LED suele recibir 1920×1080 y mostrar sólo un
rectángulo del tamaño de la pantalla (por ejemplo 1152×768). Para que la imagen
entre justa, en **Ajustes → Pantallas → «Pantalla LED»**:

1. En **Ajustar** elegí la salida o la pantalla del escenario: cada una tiene su
   área y su forma.
2. Marcá **La imagen ocupa sólo una parte de esta salida** y escribí el **ancho** y
   el **alto**, en píxeles. Una LED vertical se escribe igual, con el alto más grande.
3. En **Dónde va** elegí el lugar (casi siempre **Arriba a la izquierda**). «Desde la
   izquierda» y «Desde arriba» se calculan solos.
4. Tocá **Mostrar el patrón de prueba en la pantalla** y ajustá los números, con las
   flechas **↑** y **↓** (con Shift, de a 10), hasta ver el **borde rojo entero** y el
   **círculo redondo**. Si falta un lado, la imagen está cortada o corrida para ese lado;
   si el círculo se ve ovalado, la controladora estira la imagen.

El patrón se va al cerrar Ajustes, y si la salida estaba apagada se apaga con él, salvo
que mientras tanto hayas proyectado algo. El resto de la salida queda negro.

La letra, la Biblia, las placas, los avisos, las miniaturas, LIVE y PREVIEW toman la
forma de tu pantalla, y los editores de diseño preguntan si querés trabajar con esa
forma o en 16:9. Con una pantalla común no cambia nada.

Una LED más ancha que la salida (por ejemplo 2048×768 con una salida de 1920×1080) no
entra entera: poné en Windows una resolución que la contenga, o escribí un tamaño con la
misma forma que entre.

## 2. Cargar canciones

En la pestaña **Canciones**:

- **➕ Agregar** es el botón para agregar canciones y ofrece cinco caminos (el primero
  también está arriba, en el menú **Canciones → Crear canción desde cero…**):
  **Crear desde cero**, **Buscar en internet…**, **Traer de otro programa…**,
  **Importar desde PowerPoint…** e
  **Importar archivo (.txt, .pro)…**. Crear desde cero abre una canción en
  blanco: pegá la letra, y **cada párrafo** (bloque separado por
  una línea en blanco) es una diapositiva. Opcionalmente, una línea `[Coro]` o
  `[Estrofa 1]` no se proyecta, solo le pone nombre a los párrafos que siguen:
  los botones **Coro**, **Estrofa**, **Puente** y **Final**, arriba de la letra,
  la escriben por vos sobre el párrafo donde está el cursor.
  - **Destacar palabras con otra letra:** las palabras entre asteriscos, como
    `Cristo *vive* en mí`, se proyectan con la **letra para destacar** del tema
    (y sin los asteriscos). Elegí las palabras y tocá **Destacar** (o **Ctrl+B**);
    otra vez, y los asteriscos se van. Un asterisco suelto, o con un espacio
    pegado (`5 * 3`), se proyecta tal cual. Lo destacado no pasa de un renglón
    al siguiente: si elegís varios renglones, cada uno lleva su par. En el
    escenario, el celular y «Seguir la canción» la letra va sin asteriscos y con
    la letra de siempre.
- **➕ → Traer de otro programa…** trae **todas** las canciones de ProPresenter o de
  EasyWorship de una vez. Arriba elegís el programa (cada opción dice cuántas
  canciones encontró); la ventana busca sola dónde está instalado (ProPresenter
  también en la carpeta de OneDrive), te muestra sus bibliotecas con cuántas
  canciones tiene cada una y las importa. Si una canción ya está, pregunta qué
  hacer. Si están en otro lado (un disco externo, una copia de otra máquina), usá
  **Elegir carpeta…**: en EasyWorship es la que tiene `Songs.db` y `SongWords.db`.
  **Holyrics** se trae desde un archivo que Holyrics mismo guarda (sirve con el plan gratis): en
  Holyrics, Canción → Exportar → «Exportación en lote…», elegí las canciones, tipo JSON, Guardar;
  después, en la ventana, tocá **Abrir archivos…** y elegí ese archivo.
- **➕ → Buscar en internet…** (también en el menú **Canciones**) trae una canción
  nueva sin copiar y pegar: escribí el **nombre**, el **artista** o **una frase
  de la letra** y apretá Enter. Busca en musica.com y, si no está ahí, en
  lrclib.net. Al elegir un resultado ves la letra ya separada en diapositivas
  (con [Coro], [Verso 1]… cuando la página los marca); corregila ahí mismo si
  hace falta y apretá **Importar a la biblioteca**. Podés importar varias sin
  cerrar la ventana. Necesita internet, claro; una vez importada, la canción
  funciona sin internet. También busca en el himnario **Himnos y Cánticos del
  Evangelio**: escribí el **número** (`15` trae el himno 15 y el coro 15) o
  palabras del nombre. Cada resultado dice si es «Himno» o «Coro», y al importar
  aparece «✓ Importada».
- **➕ → Importar desde PowerPoint…** (también en el menú **Canciones**, y en «Traer de otro
  programa» como **PowerPoint**): **cada presentación es una canción y cada diapositiva, un
  párrafo**. Tocá **Abrir archivos…** y elegí una o varias. Aparece la lista de canciones: con el
  **👁** ves cómo quedó cada una, marcás las que querés y apretás **Importar**. Si una ya está en la
  biblioteca, pregunta qué hacer.
  - El **nombre del archivo** es el título. «Título - Artista» separa el artista; si antes del guion
    hay sólo un número (el del himno), queda todo como título.
  - Se trae **la letra, no el diseño**: la canción usa tu tema. El texto que es una imagen no se
    puede leer. Las diapositivas ocultas o sin texto se saltean, igual que el pie de página, la
    fecha y el número de diapositiva.
  - Si la primera diapositiva es una portada con el título, entra como un párrafo más: se borra
    después con el editor de canciones.
  - Una línea `[Coro]` en una diapositiva no se proyecta: le pone nombre a esa y a las que siguen.
  - Sirven `.pptx`, `.ppsx`, `.pptm` y `.ppsm` sin tener PowerPoint instalado. Los `.ppt` y `.pps`
    viejos necesitan PowerPoint en esta computadora; si no lo tenés, guardalos como `.pptx` donde sí
    esté. Las que no se pueden leer quedan en la lista, con el motivo.
- **➕ → Importar archivo…** trae archivos sueltos `.txt` o `.pro`.
- El buscador filtra por título, artista o texto de la letra.
- **Supr** sobre una canción de la lista (o un sermón, en la pestaña Sermones) pregunta si
  mandarla a la papelera, igual que clic derecho → **Eliminar**. Después queda elegida la de
  abajo. Mientras escribís en el buscador, Supr borra letras.

Al escribir la letra, las palabras dudosas se **subrayan en rojo**. El clic
derecho ofrece las correcciones y también **agregar la palabra al diccionario**
de la iglesia, que ya viene con vocabulario bíblico. (En Windows necesita el
corrector de español de Windows, que viene instalado con el idioma. En Mac el
diccionario viene con el programa y funciona sin internet.)

**Proyectar:** clic en una diapositiva, o doble clic en la canción para empezar
desde la primera. Las flechas **←→** navegan en vivo. Si preferís mirarla antes,
prendé **Ver antes de proyectar** (ver *Durante el servicio*).

Cada tarjeta de la grilla es una **miniatura de la pantalla**: los renglones se
cortan donde se cortan en el proyector y atrás va el fondo (el propio de la
canción, o el del tema). Vale para canciones, sermones (con sus cuadros) y la
Biblia. Lo que no se ve en la tarjeta es la sombra y el contorno de la letra, para
que la grilla no se ponga lenta.

### Arriba de las diapositivas de una canción

Lo mismo vale para las diapositivas de un sermón.

- **🔍 Buscar en la letra…**: escribí unas palabras y se marcan en amarillo las
  diapositivas que las tienen («1 de 2»). **Enter** proyecta la marcada, **↓** o
  **F3** pasa a la siguiente, **↑** a la anterior y **Esc** borra la búsqueda. Sirve
  cuando el cantante salta a otra parte y no sabés dónde está.
- **➕ Diapositiva** escribe una diapositiva nueva al final. Para ponerla en otro
  lugar: clic derecho sobre una diapositiva → **Nueva diapositiva después de
  esta…**. En **Editar canción (diseño)** también está **➕ Nueva diapositiva**,
  debajo de la lista.
- **Adentro del editor** (de canciones y de sermones), la lista de diapositivas
  de la izquierda hace lo mismo que la grilla: **Supr** borra la elegida, el clic
  derecho tiene **Duplicar** y **Eliminar**, y se arrastra una diapositiva a otro
  lugar (una raya marca dónde va a caer). Ahí no hace falta destrabar el
  candado: nada queda hasta que tocás **Guardar**, y **Cancelar** lo deja como
  estaba. Mientras escribís en un cuadro, Supr borra letras.
- **↶ / ↷** (o **Ctrl+Z** / **Ctrl+Y**) deshacen y rehacen los cambios de la
  canción: mover, agregar, borrar, duplicar o pegar diapositivas, la edición
  rápida, el diseño y el editor de la letra. Cada canción tiene los suyos y se
  guardan mientras el programa está abierto.
- **🔒 Orden trabado**: así arranca, para que las diapositivas no se desacomoden
  sin querer al hacer clic. Si arrastrás una, no se mueve y abajo te dice cómo
  destrabarlo. Tocá el candado y queda **🔓 Orden destrabado** (en amarillo):
  ahí sí se arrastran a otro lugar (una raya marca dónde va a caer). Tocalo otra
  vez para trabarlo. El programa se acuerda. Las canciones y los sermones tienen
  **un candado cada uno**: destrabar un sermón para acomodarlo no deja
  destrabadas las canciones.
- **Supr** borra la diapositiva elegida (la última que tocaste, que tiene el borde
  más claro), igual que clic derecho → **Eliminar**. Con el orden trabado pregunta
  antes. Mientras escribís en un cuadro, Supr borra letras como siempre. El clic
  derecho también tiene **Duplicar**, **Copiar** y **Pegar**.
- Después de mover, duplicar, pegar o borrar una diapositiva, la grilla se queda
  en esa (o en la de al lado, si la borraste), no vuelve al principio.
- Una canción **sin fondo** (con un tema sin imagen ni color de fondo) muestra
  en su tarjeta la cuadrícula gris de «sin fondo», la misma del **Tablero** de la
  ventana Temas.
- **🖼 Fondo**: el fondo propio de la canción. Poné una imagen o un video de
  fondo y tocá **🖼 → Usar el fondo que está en pantalla**, o hacé clic derecho
  en una imagen o video de Medios → **Usar como fondo de «…»**. Desde ahí, cada
  vez que proyectes esa canción su fondo se pone solo (le gana al **🎲 al azar
  por canción**). Si en medio de la canción cambiás el fondo a mano, se respeta
  hasta la canción siguiente. **🖼 → Quitar el fondo propio** lo saca.
- **🖼 → Color o degradé…**: en vez de una imagen o un video, el fondo propio puede ser un
  **color liso** o un **degradé** de dos colores (sirve igual para canciones y sermones). Elegís
  «Color liso» o «Degradé», tocás un color de la paleta (son colores que se ven bien en un
  proyector) o **Otro color…** para cualquiera, y en el degradé el segundo color y la dirección, o
  uno de los **degradés listos**. Arriba ves cómo queda con la letra. **Usar este fondo** lo deja
  guardado: el botón pasa a decir **🎨 Fondo: color** o **🎨 Fondo: degradé**, y las tarjetas de la
  grilla, la vista previa y la galería de diseños ya lo muestran. Al proyectar la canción le gana
  al fondo del tema y saca la imagen o el video que hubiera en pantalla, para que se vea. Si elegís
  después una imagen o un video propio, lo reemplaza; **Quitar el fondo propio** lo saca.
  La ventana tiene dos columnas, la vista previa a la izquierda y los colores a la derecha, y los
  botones siempre abajo: entra entera aun en una pantalla chica (si no alcanza, sólo la parte de
  los colores se desplaza).
- Sin una imagen o un video propio, el botón dice qué fondo trae su look: un
  sermón con un diseño de color o degradé dice **🎨 Fondo del diseño: degradé**
  (o «color», o «imagen»), y una canción con tema propio con fondo, **🎨 Fondo de
  su tema: …**. Ese fondo se ve mientras no haya un fondo de Medios en pantalla,
  que lo tapa. Sólo si no tiene ninguno de los dos dice **🖼 Sin fondo propio**.
- **Fondo de cada diapositiva**: clic derecho en una diapositiva → **Fondo de esta diapositiva**.
  Ahí elegís **Usar el fondo que está en pantalla** o uno de **Elegir un fondo de la biblioteca**
  (una imagen, un video o un YouTube). Por ejemplo, un fondo para las estrofas y otro para el coro.
  Al proyectar esa diapositiva el fondo cambia solo, y la siguiente que no tiene fondo propio
  vuelve al de la canción (o, si la canción no tiene, al que estaba antes). Si en medio cambiás el
  fondo a mano, se respeta. **Poner este fondo en todas las «Coro»** se lo pone a las demás
  diapositivas con el mismo nombre, y **Quitar el fondo de esta diapositiva** lo saca. La tarjeta
  de la grilla lo muestra detrás de la letra. Pegar un formato o volver todo al tema no lo borra.
  Sirve también en los sermones.

### Diapositiva de título y diapositiva final

En **⚙ Ajustes → Canciones** hay dos casillas, apagadas de entrada. **Empezar cada
canción con una diapositiva del título y el autor** suma antes de la letra una
diapositiva con el nombre de la canción y, abajo, el autor (si no tiene autor, sólo
el título), con el tema de la canción. **Terminar cada canción con una diapositiva
vacía** suma al final una diapositiva sin letra: se ve sólo el fondo, para cuando
terminan de cantar. Las pone el programa solo al abrir la canción y **no se guardan
en la letra**: si apagás la casilla, desaparecen de todas las canciones. Funcionan
como cualquier diapositiva (flechas, vista previa, escenario, celular y OBS), pero
no se editan, no se copian, no se borran ni se arrastran a otro lugar. Los sermones
no las llevan.

## Presentaciones y sermones

Van en la pestaña **Sermones**, aparte de las canciones. **➕ Nuevo** pide un nombre
y abre el editor, ya con la diapositiva del título.

- **Agregar diapositivas:** **➕ Nueva diapositiva** en el editor, **➕ Diapositiva**
  arriba de la grilla, o clic derecho sobre una → **Nueva diapositiva después de
  esta**. Elegís el formato: título; título y texto; título y puntos; título,
  puntos y texto; versículos de la Biblia; o en blanco. Escribí encima de los
  textos de muestra con doble clic: lo que dejes sin cambiar sale en pantalla.
  **Versículos de la Biblia…** no crea una diapositiva vacía: te pregunta el
  pasaje (ver más abajo). Sólo si no tenés ninguna Biblia instalada crea una
  diapositiva de versículo para escribirlo a mano.
- **Diseños:** en el editor del sermón, abajo, **🎨 Diseño** (el botón dice cuál
  tiene puesto), o clic derecho en el sermón → **Diseño del sermón…**. Se abre una
  galería, como las plantillas listas de Temas: cada tarjeta es **tu sermón**
  dibujado con uno de los 10 diseños: Amanecer, Cartel, Mar profundo, Bosque,
  Vino, Alto contraste, Atardecer, Pizarra, Pergamino y Luz. Cada uno tiene su
  fondo (casi todos en degradé), su letra y su forma de destacar los títulos (una
  raya, una barra, un cuadro o un bloque de color).
  - **Pasá el mouse** por una tarjeta y la ves grande a la izquierda. **Un clic**
    la elige; **doble clic** (o **Usar «…»**) la pone.
  - Debajo de la vista grande hay otras diapositivas del sermón (un título, unos
    puntos, un versículo) con el mismo diseño. **Clic en una** para verla grande
    y en todas las tarjetas. Si al sermón todavía le falta alguna, aparece una de
    ejemplo.
  - La marca verde **✓ Puesto** dice cuál tiene. Si elegiste otro, el que tenía
    queda marcado **Como estaba**: elegilo para volver.
  - Desde el editor, el diseño se ve enseguida en las diapositivas y queda al
    **Guardar** (**Cancelar** lo deja como estaba). Desde el clic derecho, se
    guarda al tocar **Usar**.
  - Lo que escribiste no se toca: cambian los colores, la letra, el tamaño y el
    lugar de los títulos, los puntos, los versículos y las citas. Las diapositivas que agregues después salen con el mismo
    diseño.
  - **Sin fondo** (abajo en la galería): todos los diseños sin su fondo, para
    usar el sermón sobre la cámara o un video.
  - Si el sermón tiene un fondo propio, la galería lo muestra detrás de cada diseño.
- **Retocar el diseño:** **✏ Retocar el diseño…** (en la galería y al lado de
  🎨 Diseño en el editor) o clic derecho en el sermón → **Retocar el diseño del
  sermón…**. Abajo de la vista grande elegís qué diapositiva retocar: **Título**,
  **Puntos** o **Versículo**. A la derecha:
  - **Fondo de todas las diapositivas:** el color, un **degradé** hacia un segundo
    color (de costado, de arriba abajo o en diagonal) o **Sin fondo** (para la
    cámara o un video).
  - **El bloque que retocás:** en Puntos se elige entre **El título** y **Los
    puntos**; en Versículo, entre **El versículo** y **La cita**. Para cada uno:
    letra, tamaño, negrita, cursiva, mayúsculas, color, alineación y lugar
    (**Arriba ↕ abajo**, **Ancho** y **Alto**). En la vista grande, una línea
    punteada marca dónde empieza y termina cada cuadro, con su nombre; el que
    estás tocando va resaltado en amarillo. Esa línea es sólo del editor: no sale
    en la pantalla ni en las miniaturas.
  - **Para que se destaque:** un **cuadro de color detrás** (un color
    semitransparente deja ver el fondo) y una **barra al costado** o una **raya
    debajo**, con su color.
  - Al terminar, dos botones (los dos lo ponen en todas las diapositivas del
    sermón, sin tocar lo escrito):
    - **Usar sólo en este sermón:** queda como diseño de este sermón. En la
      galería aparece primero, con el nombre del diseño y «(retocado)».
    - **Guardar como diseño nuevo…:** le ponés un nombre y queda en la galería de
      **todos** los sermones, en el grupo **Tus diseños**, con su vista previa. Si
      ya tenés uno con ese nombre, te pregunta si lo reemplaza.
  - **Volver a «…»** deshace lo que cambiaste en la ventana.
- **Tus diseños** (en la galería): al elegir uno aparecen **✎ Renombrar…** y
  **🗑 Borrar**. Borrarlo lo saca de la galería; los sermones que ya lo tienen
  puesto lo conservan. Se guardan en la biblioteca, así que entran en la copia
  de seguridad.
- **Restablecer diapositiva** (abajo, en el editor) devuelve la diapositiva a su
  formato: un título a título, un versículo a versículo, unos puntos a puntos,
  con los cuadros en su lugar y el diseño del sermón. Lo que escribiste queda,
  y también las imágenes, las figuras, el fondo propio y los cuadros que
  agregaste.
- **Versículos de la Biblia:** **➕ Diapositiva** (arriba de la grilla) o
  **➕ Nueva diapositiva** (en el editor) → **Versículos de la Biblia…**.
  Escribí el pasaje (por ejemplo `Juan 2:3-7`), cuántos versículos van en cada
  diapositiva (uno por diapositiva, o de a dos o tres juntos) y su formato:
  - **El del sermón:** con el diseño del sermón y la cita en un cuadro aparte,
    abajo.
  - **El de la Biblia:** como se proyecta desde la pestaña Biblia, con el tema de
    la Biblia (letra, fondo y la cita donde la pone ese tema).

  **Versión:** de qué Biblia salen los versículos. Arranca en la que estás
  usando, pero podés elegir cualquier otra instalada sin cambiar la de la
  pestaña Biblia.

  **Segunda versión:** si tenés más de una Biblia instalada, podés elegir otra
  para que cada diapositiva muestre el versículo en las dos, como la pestaña
  Biblia con dos versiones: `[RV1909] …` arriba y `[BLM] …` debajo. Funciona
  con los dos formatos. Con **Ninguna** sale sólo la versión elegida arriba. En
  la lista no aparece la que elegiste como versión principal.

  Cada versión va en **su propio cuadro**, así le cambiás a cada una la letra,
  el tamaño, el color y el estilo por separado. En el editor, en la lista de
  cuadros (el selector arriba del panel de formato, a la derecha) se llaman
  por su versión: **Versión RV1909** es la principal y **Versión BLM** la segunda. La segunda arranca
  debajo de la primera, en cursiva y un poco más chica, y se achica sola si el
  versículo es largo para que entre en su cuadro. Los versículos con dos
  versiones hechos con la 1.6.1-prueba.8 se siguen viendo igual. Si abrís el
  sermón en el editor y tocás **Guardar**, pasan a tener cada versión en su
  cuadro.

  La ventana se acuerda de la versión y de la segunda versión que elegiste la
  última vez, también después de cerrar el programa.

  Si el pasaje no existe, la ventana te dice por qué (por ejemplo «Salmos tiene
  150 capítulos: no hay capítulo 170») y te deja corregirlo.
- **Los versículos en el editor del sermón:** la pestaña **Versículos** (a la
  derecha, al lado de **Texto** y **Caja**) aparece cuando la diapositiva
  elegida es de un versículo. Lista cada pasaje (con su versión, o las dos:
  «Juan 2:3-7 · RV1909 + BLM · formato del sermón») y, debajo, sus
  diapositivas. Elegí una para verla en el lienzo; al elegir un versículo en la
  lista de la izquierda, la pestaña también lo marca.
  - Una diapositiva de versículo **sin pasaje** (hecha a mano, o con una prueba
    anterior en la que «Versículo» la creaba vacía) también muestra la pestaña:
    **➕ Agregar pasaje…** pone los versículos en su lugar.
  - El **texto de un versículo no se cambia** (es el de la Biblia), ni ahí ni en
    el lienzo. La cita (su cuadro) y el formato sí.
  - **🗑 Sacar** saca el pasaje entero, o sólo la diapositiva si elegiste una.
  - **➕ Agregar pasaje…** suma otro, después de la diapositiva elegida.
  - **＋1 antes** y **＋1 después** suman un versículo de ese lado de la
    diapositiva elegida. Primero rellenan lo que falta adentro del pasaje (si
    sacaste la de Salmos 23:2 y estás en la del 23:1, **＋1 después** la trae de
    vuelta); cuando no falta nada, suman el anterior o el siguiente al pasaje.
    Sólo avisa «no tiene más versículos de ese lado» cuando de verdad no hay más.
  - **✏ Editar pasaje…** (o doble clic en el renglón del pasaje, el de
    «Salmos 23:1-6 · formato del sermón») abre la misma ventana de cuando lo
    agregaste, con la cita, cuántos versículos van en cada diapositiva y el
    formato. Escribí el pasaje como lo querés: de `Juan 2:3-7` a `Juan 2:1-10`
    suma dos antes y tres después, rellena los que falten en el medio, y si lo
    achicás saca las diapositivas que quedan afuera. Lo que ya tiene queda como
    está. Si cambiás cuántos van en cada diapositiva, la **versión** o la
    segunda versión (sumarla, cambiarla o sacarla con **Ninguna**), las del
    pasaje se hacen de nuevo, con la letra que les habías puesto a cada versión.
    Los versículos que se suman con **＋1** o al editar el pasaje salen con las
    mismas versiones que el resto y con la misma letra, tamaño, color y lugar
    de cada versión que la primera diapositiva del pasaje.
  - **Formato del pasaje:** **El del sermón** o **El de la Biblia**. Se rehacen
    las diapositivas del pasaje; el texto queda.
- **Copiar el formato** de una diapositiva a otras del mismo tipo: un título a
  otro título, un versículo a otro versículo, unos puntos a otros puntos. Clic
  derecho → **Copiar formato**, y en la otra **Pegar formato** (o **Pegar formato
  en todas las de…**). Está en la grilla y en la lista de diapositivas del
  editor, y se puede copiar en uno y pegar en el otro. Pasan los cuadros, la
  letra, los colores y los lugares; lo escrito no se toca. En el editor,
  **Aplicar formato a las de este tipo** (abajo) pasa el de la diapositiva
  elegida a todas las de su tipo.
- **Viñetas y números:** **• Viñetas** y **1. Números** los ponen o los sacan en
  los renglones elegidos. Escribiendo, **Enter** agrega el siguiente y **Enter**
  en uno vacío termina la lista.
- **Un punto como diapositiva de título:** clic derecho en la diapositiva →
  **Separar un punto como diapositiva de título**. Queda una diapositiva nueva
  después de ésa; el punto sigue en la original. Los puntos separados quedan en
  el orden de la lista aunque los separes salteados: con tres puntos, separar el
  3 y después el 2 deja puntos → 2 → 3.
- En la transmisión (OBS o vMix) salen el texto principal, el título y la cita
  de cada diapositiva, uno debajo del otro, con el estilo de la pestaña
  **Sermones** de Transmisión → Estilos de la transmisión…. Tienen su propia
  dirección, `/salida/sermones` (ver el capítulo 10).

### Anuncios con QR

Para «Tiempo de ofrendas», «Sumate al grupo de jóvenes» y parecidos: un título
grande, un texto corto si querés y un QR grande para escanear con el celular.

- **Crearlo:** en la pestaña Sermones, **➕ QR** (o **Edición → Nuevo anuncio con
  QR…**). Queda como un sermón con el nombre del título, listo para proyectar.
  Para sumarlo dentro de un sermón que ya tenés, agregá una diapositiva y elegí
  **Anuncio con QR…**.
- **El QR:** pegá el enlace (o escribí un texto). Al costado se ve cómo queda.
  Probalo con el celular antes del culto.
- **QR guardados:** tildá **Guardar este QR para usarlo de nuevo** y ponele un
  nombre («QR de ofrendas»). La próxima vez lo elegís de la lista. **Borrar** lo
  saca de la lista; las diapositivas que ya lo usan no cambian.
- **Cambiar el QR de una diapositiva:** en el editor, doble clic sobre el QR. El
  título y el texto se cambian con doble clic, como siempre.
- **Diseños:** con **🎨 Diseño** (o clic derecho → **Diseño del sermón…**)
  aparecen primero los cuatro de anuncios: **QR · Ofrenda**, **QR · Bienvenida**,
  **QR · Aviso claro** y **QR · Noche**. Los otros diez también sirven. El QR va
  siempre oscuro sobre blanco, con su margen, para que se pueda leer.
- En la transmisión salen el título, el texto y, debajo, el QR.

## 3. Biblia

La Biblia tiene **su propia sección**: con la pestaña **Biblia** abierta, el
panel de la izquierda se ensancha (para los libros, capítulos y versículos) y el
centro muestra el **capítulo para leer**, una fila por versículo, con las dos
versiones lado a lado si usás dos, y el nombre de cada una arriba. El versículo
que está en pantalla se marca en rojo. Se usa igual que las tarjetas: un clic
lo proyecta (o lo marca en PREVIEW, con «Ver antes de proyectar»), doble clic o
Enter, y las flechas. El botón **📖 Lectura ⇄** de arriba de los versículos
vuelve a las tarjetas (y **▦ Tarjetas ⇄** a la lectura); también en **Ver → La
Biblia en su propia sección**. Al volver a Canciones, el panel recupera su
ancho.

Con el capítulo en lectura, **↑ ↓** cambian de versículo, igual que **← →**.
En **Ver** tenés **Libros de la Biblia con colores** (la lista toma los colores
de la grilla) y **Ocultar la grilla de Versículos con la lectura abierta**:
quedan los libros y los capítulos, con más lugar. Al pasar de la pestaña
Canciones a Biblia, y al revés, el centro vuelve a lo último que tenías abierto.

En la pestaña **Biblia**:

- **Fondo de la Biblia**: con la pestaña **Biblia** abierta, clic derecho en una imagen o video de
  Medios → **Usar como fondo de la Biblia**. Se pone solo al proyectar un versículo después de otra
  cosa. Con versículos en la grilla, el botón **🖼** de arriba dice cuál está puesto y permite usar el
  fondo que está en pantalla, elegir uno de la biblioteca por pestaña o quitarlo (también: clic
  derecho en un medio → **Quitar el fondo de la Biblia**). Las carpetas de medios que van encima de
  todo llevan un ícono de dos cuadros superpuestos, en amarillo: lo que hay ahí no sirve de fondo.
  En ese botón, **Color o degradé…** le pone a la Biblia un color liso o un degradé en vez de una
  imagen (el mismo selector de las canciones); el botón dice **🎨 Biblia: color** o **🎨 Biblia:
  degradé**, y al proyectar un versículo después de otra cosa saca la imagen o el video que hubiera.
- **Dividir**: al lado del botón **🖼**, la casilla **Dividir** y su número (máximo de caracteres por
  diapositiva) parten los versículos largos en varias diapositivas, sin abrir el editor de temas. Es
  la misma opción del tema de la Biblia (ver **Temas**): queda guardada ahí, y el pasaje abierto se
  rearma sin salir del versículo que está en pantalla. También está en el celular.
- **A− / A+**: al lado de **Dividir**, agrandan o achican la letra del versículo que está en
  pantalla, sin tocar el tema de la Biblia (sirve para que un versículo corto no se vea chico). El
  número del medio dice el tamaño, con 100 % para el del tema, y un clic en él vuelve al tema. El
  tamaño dura mientras sigas en el mismo capítulo: el primer versículo de otro capítulo sale al
  tamaño del tema. Si un versículo no entra, se achica solo como siempre. Se ve igual en la
  pantalla, en las vistas previas, en el escenario (en la copia de la pantalla) y en OBS / vMix. Para
  cambiarlo para siempre, está **Tamaño de la letra** en el tema de la Biblia (ver **Temas**).
- **🕘 Historial**, a la derecha de la caja de la cita, tiene los versículos que proyectaste (con
  las flechas, los que quedaron en pantalla unos segundos): un
  clic lo carga y lo marca, doble clic lo proyecta (también se abre con la flecha ↓ en la caja
  vacía). Con el panel angosto el botón es sólo 🕘.
- **📥** importa una Biblia en **JSON** o en **XML** (Zefania, o el de OpenSong que usan ProPresenter, Holyrics y FreeShow). Si la tuya está en otro formato (Word, PDF, texto), **Biblias → Cómo preparar una Biblia para importar…** trae un ejemplo de cada formato y unas instrucciones para pedirle a una IA que la convierta.
- El instalador te deja elegir qué **Biblias libres** instalar (Reina-Valera
  1909, Biblia libre para el mundo y Versión Biblia Libre); aparecen solas la
  primera vez que abrís el programa. Las que tienen derechos (RVR1960, NVI…)
  no vienen con el instalador: para llevarlas a otra computadora tuya, en
  **Biblias → Exportar paquete de Biblias…** marcás las versiones y se guarda
  un archivo `.ecbiblias`; en la otra, **Biblias → Importar paquete de
  Biblias…** (o la página «Paquete de Biblias propio» del instalador) las
  trae. Usá los paquetes sólo en tus propias computadoras.
- Las versiones van en una fila de botones con su abreviatura. Un **clic**
  usa sólo esa versión; **Ctrl+clic suma o saca una segunda**, que se proyecta
  debajo de la primera (cada texto lleva su abreviatura entre corchetes,
  `[RVR]`, `[NTV]`). Las activas se ven encendidas: la primera llena, la
  segunda con borde. El botón **▸** abre la lista con los nombres completos.
  Con **clic derecho** sobre una versión: **editar** su nombre y abreviatura,
  **exportar** a un archivo que el programa vuelve a importar (con 📥), o
  **eliminar**.
- **➕ Playlist** abre una cajita con la cita que agregaría (la del buscador, el
  versículo en pantalla o el capítulo). Ahí podés escribir otra
  (`juan 8 del 5 al 10`), leer el pasaje y tocar **Agregar**.
- Elegí **libro → capítulo**, o escribí una referencia: `Juan 3:16`,
  `jn 3:16-18`, `sal 23`, `1 co 13`. Con una referencia, **Enter** proyecta el
  versículo indicado.
- Escribir una palabra suelta busca en el texto de la versión activa.
- Cada capítulo empieza y termina con tarjetas **◀ Anterior / ▶ Siguiente**. Un
  **clic** abre ese capítulo **sin proyectar nada**, y elegís el versículo.
  Con las **flechas**, en cambio, recorrés la Biblia entera en pantalla, cruzando
  de libro.

## 4. Fondos (imágenes y videos)

En la barra **MEDIOS**, abajo:

- Las **pestañas** (Fondos, Anuncios, Carrusel, y las que agregues con **＋**) van en
  una lista a la izquierda y organizan los medios. Con **clic derecho** sobre
  una: **Cambiar nombre…** (sirven los emojis), **Configurar…** y **Eliminar…**
  (los medios dejan de verse en el programa; los archivos no se borran).
- **Configurar…** abre una ventana con dos columnas de recuadros; cada opción
  trae una explicación corta:
  - **Dónde va**: todo lo de la pestaña como *fondo*, como *primer plano* o
    *como diga cada medio*; para primer plano, «Al terminar, mostrar el logo».
  - **Sonido y transmisión**: **🔇 Silenciar los medios de la pestaña** y
    **📡 Sale en la transmisión (OBS o vMix)**. Esta última es la misma casilla
    «📡 en transmisión» de arriba de Medios y del clic derecho en la pestaña:
    cambiada en un lugar, cambia en todos.
  - **Brillo** de todos sus medios (más abajo se explica).
  - **Carrusel** y **Presentación** (más abajo).
- **Fondos de ejemplo.** Si en el instalador dejaste tildado «Agregar 10 fondos
  en video», la primera vez que abrís el programa aparecen en una pestaña
  **Fondos de ejemplo**: videos que se mueven en bucle, sin sonido (luces que
  flotan, una aurora, un cielo con estrellas, tres cruces al atardecer y
  otros), pensados para poner letra encima. Son de dominio público. Si quitás
  uno de la biblioteca no vuelve a aparecer.
- **📥 Agregar** importa imágenes y videos a la pestaña activa, y también
  **PDF** y **presentaciones de PowerPoint**: cada página entra como un medio
  de pantalla completa, numerado y en orden. El PDF lo dibuja Windows sin
  instalar nada; el `.pptx` lo convierte el PowerPoint de la máquina (si no
  tenés PowerPoint, exportá la presentación a PDF y entra igual).
- También podés **arrastrar archivos desde el Explorador** a la barra: se
  agregan a la pestaña elegida (el borde se marca mientras arrastrás).
- **Ordenar las tarjetas:** arrastrá una tarjeta (o varias elegidas) a otro lugar
  de la misma pestaña; una **raya de color** marca entre qué dos tarjetas va a
  caer. Ese orden queda guardado y es el que sigue el carrusel *en orden*. Lo
  que agregás entra al final de la pestaña, y lo que llevás a otra pestaña
  (soltándolo sobre su nombre) queda al final de ésa.
- **Clic** en una miniatura la aplica al instante. El fondo **persiste entre
  diapositivas**: cambiar de verso no reinicia el video.
- **Clic derecho → Propiedades** abre el Inspector:
  - **Comportamiento**: *Fondo* (detrás del texto) o *Primer plano* (pantalla
    completa, tapa el texto — para anuncios o videos institucionales).
  - **Escala**: *Rellenar* (recorta), *Ajustar* (entero, con bordes) o
    *Estirar*. Un video nuevo entra como diga **Archivo → Ajustes… → Videos**:
    de fábrica, *Ajustar* con **el mismo video, desenfocado** en los bordes,
    así un video vertical, cuadrado o 4:3 (o cualquiera en un proyector de
    1024×768) se ve entero y sin franjas negras. Cambiar ese ajuste no toca
    los videos que ya están en la biblioteca.
  - **Qué sigue después**: en un video, repetir en bucle, nada, el logo u
    **otro medio de la biblioteca**. En una imagen en primer plano, cuántos
    segundos se ve y qué pasa pasados esos segundos (nada: sale de la
    pantalla; el logo; u otro medio).
  - **Audio**: silenciar o volumen propio de ese video. Para todo lo que suena en la
    salida (videos, música y YouTube) está la barra **Volumen** debajo del panel EN VIVO,
    con el botón **Sin sonido / Suena** del video al lado.
  - **Desenfoque**: difumina el fondo para que la letra se lea encima.
  - **Encuadre**: **zoom** para acercar o alejar (100 % es como está), y
    **correr** la imagen a los lados o arriba y abajo. Con **tamaño fijo en
    pantalla** le das una medida exacta (1280×720, cuadrado, vertical…), para
    cuando la pantalla de la iglesia no tiene la forma de lo que tira el
    proyector.
  - **Al borde**: **← Izq.**, **Der. →**, **↑ Arriba** y **↓ Abajo** llevan la
    imagen contra ese borde de la pantalla. Al arrastrarla en la vista previa,
    un **imán** la sostiene cuando queda centrada o pegada a un borde, y una
    línea de puntos muestra dónde se pegó (con las flechas del teclado se mueve
    sin imán).
  - **Color**: el **brillo** propio de esa imagen o video, de −100 a +100
    (menos de 0 oscurece, más de 0 aclara), y un **tinte** de color con su
    intensidad. El brillo **se suma** al de la pestaña (al lado dice cuánto
    pone la pestaña). **Sin color** vuelve a 0 y saca el tinte. Se ve en la
    pantalla, en PREVIEW y LIVE, y en las tarjetas; en la transmisión no se
    aplica. Oscurecer es, junto con el desenfoque, lo que hace que la letra se
    lea sobre un fondo cargado.
  - **Recorte del video**: desde qué segundo arranca y hasta cuál llega. Sirve
    para saltear la cortina o el logo del principio; el bucle respeta el
    recorte y vuelve al segundo que marcaste, no al cero.
  - **Los bordes se rellenan con**: un color, **la misma imagen o el mismo
    video, desenfocado** (parece uno solo, sin bordes), u **otra imagen o
    video** de la biblioteca detrás. El video desenfocado sale de los mismos
    cuadros que ya se están dibujando: no abre un segundo reproductor.
- **Sin fondo (F4)**, arriba, lo quita **sin sacar la letra**.
- Debajo del EN VIVO está la **barra de reproducción**, en dos filas bajas: arriba **⏮** (volver al
  principio), **⏪ ⏩** (±10 segundos), **▶/⏸**, el botón **🔊/🔇** (clic: silenciar el video
  o darle sonido) y la barra del volumen (en pantallas chicas el «100 %» se esconde); abajo, sola, la barra para moverte por el video, con el tiempo. Queda
  siempre en su lugar, **apagada (gris) mientras no hay video**, así el cuadro
  EN VIVO no cambia de tamaño al pasar a la Biblia o a una letra. El **▾** de la
  punta la achica a una sola fila (esconde el volumen y deja los botones con la barra de avance) y **▸**
  lo vuelve a mostrar.
  En la barra de medios, abajo, está el **desenfoque**, que se ajusta en vivo y
  queda guardado en ese medio.
- Al lado del desenfoque está el **Brillo** (de −100 a +100): menos de 0
  oscurece el medio y más de 0 lo aclara, para que resalte la letra; 0 lo deja
  como es y la **✕** vuelve a 0. A diferencia del desenfoque, queda guardado en
  la **pestaña**: todos sus medios salen con ese brillo (por ejemplo, «Fondos»
  en −30). Para uno solo está el brillo de sus **Propiedades**, que se suma a
  éste. También se pone en clic derecho en la pestaña → **Configurar…** →
  «Brillo de todos sus medios». Se ve igual en imágenes, videos y YouTube, en
  la vista previa y en las tarjetas de la grilla. No aparece cuando el fondo
  es un logo o una página web en vivo, que no son de ninguna pestaña. En la
  transmisión no se aplica.
- **▶▶ continua** hace que la pestaña funcione como playlist: al terminar un
  video arranca el siguiente, y al final vuelve al primero. Ideal para dejar un
  bucle de avisos antes de la reunión.
- **▶ Carrusel.** La pestaña **Carrusel** viene lista para pasar sola sus
  imágenes y videos: arrastrá ahí los anuncios, hacé **clic en uno** y siguen
  solos, en orden, a pantalla completa, **10 segundos cada imagen** (los videos
  hasta que terminan; una imagen con sus propios segundos en Propiedades usa
  esos) y con un **fundido** entre uno y otro. Al llegar al último vuelve al
  primero. Se corta cuando elegís otra cosa: una canción, otro medio o **Sin
  fondo (F4)**, y también con **Apagar salida (Esc)**: con la salida apagada
  queda parado y no vuelve solo; al poner de nuevo un medio de la pestaña,
  sigue desde ahí. Va en primer plano porque los anuncios se leen solos: como
  fondo quedarían tapados por la letra.
  - **Cualquier pestaña puede ser un carrusel**: clic derecho → **Configurar…**
    → recuadro **▶ Carrusel: pasar los medios solos**, *en orden* o *al azar*
    (sin repetir hasta que salgan todos). Ahí elegís cuántos segundos dura cada
    imagen, la **animación entre uno y otro** (ninguna, fundido, deslizar o
    acercar suave) y cuánto dura la animación. Las pestañas que son carrusel
    llevan un **▶** en la lista.
  - Con **bajo rendimiento** prendido la animación es un corte directo.
  - Si borrás la pestaña Carrusel no vuelve a aparecer; si ya tenías una con
    ese nombre, el programa no la toca.
- **🎲** pone un fondo al azar de la pestaña que estés viendo, en el momento.
- **🎲 al azar por canción** hace que **cada canción que proyectás se lleve un
  fondo distinto** de esa pestaña. Marcalo en *Fondos* y esa pasa a ser la
  pestaña de la que sortea (por eso la casilla sólo se ve tildada ahí).

> El sorteo **no repite** ningún fondo hasta haber usado todos, y nunca te da
> el mismo dos canciones seguidas. Si en medio de una canción aplicás un fondo
> a mano, se respeta hasta la canción siguiente. Sólo entran los medios
> marcados como *Fondo*: los de *Primer plano* taparían la letra.
- Un video de **YouTube** recién agregado, para reproducir por internet o descargado, **entra
  con sonido** (salvo que su pestaña esté silenciada en *Configurar…*). Los agregados antes de
  la 1.6.1 que entraron silenciados siguen así: tocá **🔇 Sin sonido** debajo del EN VIVO para
  que suenen (el video lo recuerda).
- La **ventana de ▶ YouTube** para buscar abre **sin sonido**, así no suena encima de lo que se
  proyecta. Si querés escuchar un video antes de agregarlo, tocá **🔇 Sin sonido** arriba (pasa
  a **🔊 Con sonido**).
- **Buscar fondos en Pixabay.** El botón **🎞 Fondos** de la barra de medios (o el menú
  Fondos → «Buscar fondos en Pixabay…») busca videos y fotos de fondo que se pueden usar
  gratis. **Dejá el mouse sobre un video** y se reproduce un poco, sin sonido, para ver cómo
  se mueve; al sacarlo vuelve la miniatura. Elegís los que quieras con un clic y **Bajar los
  elegidos** los trae a la pestaña que digas. Los que ya tenés aparecen marcados.
- **Videos de YouTube.** Con **▶ YouTube** los buscás dentro del programa, y con **🔗**
  pegás el link de uno. Al sumarlos elegís **🌐 Reproducir por internet** o
  **💾 Descargar para usar sin internet**. Los que quedan por internet toman solos el **título
  del video** (los agregados antes con un código, como «YouTube DctG4SabK9k», se arreglan la
  próxima vez que abras el programa con internet; un nombre que les pusiste vos no se toca). Ojo: un video pasado por internet **puede mostrar
  anuncios en la pantalla** (con cuenta Premium, no); la copia descargada no los tiene. Para
  buscar no hace falta cuenta. Uno que quedó por internet se baja después con
  **clic derecho → Descargar para uso local**: así no dependés de internet durante el
  servicio. La copia queda en la pestaña que tengas abierta. La primera vez, EcclesiaCast
  baja solo lo que necesita para descargar (no hay que instalar nada). Para llegar a
  1080p, tocá **Activar 1080p** en la ventana de la descarga: el programa baja solo ffmpeg
  (unos 110 MB, una única vez) y el video empieza de nuevo en la mejor calidad (en H.264,
  que se ve nítido en cualquier computadora). Se descargan videos de a uno, no listas de reproducción enteras.
  Descargá solo videos
  propios o con licencia que lo permita.
- Si YouTube **no deja pasar un video** fuera de su página (pasa con muchos videos
  con derechos de autor), la pantalla queda en negro y el programa avisa que ese
  video sólo se puede usar descargándolo, con un botón **Descargar ahora**.

> Al apagar la salida, el video se **pausa** y retoma donde estaba cuando la
> volvés a prender.

> **Videos pesados (4K o de 60 cuadros por segundo):** si tocaste
> **Activar 1080p** al descargar un video de YouTube (o ya tenés ffmpeg
> instalado), EcclesiaCast les hace solo una **copia
> liviana** en 1080p y a 30 cuadros, que se ve igual en el proyector y le
> cuesta varias veces menos a la computadora (un 4K a 60 bajó de 107 % a 20 %
> de un núcleo). Tu biblioteca sigue apuntando siempre al archivo original:
> la copia se usa en su lugar sólo al proyectar, y nunca si le pusiste zoom
> para acercar. Las copias se hacen de a una, con la menor prioridad, y
> **nunca empiezan con la salida prendida**; la barra de abajo avisa cuando
> una está lista. Los videos que ya son livianos (como los loops de 1080p a
> 30) se reproducen directo del original.
>
> **Al agregar un video pesado** (4K, o de 50 cuadros o más), el programa
> pregunta «¿Hago una copia más liviana?». Con **Sí** la copia se hace en ese
> momento, con una barra de avance (y **Cancelar** si no querés esperar); con
> **No** se proyecta el original y no se vuelve a preguntar. Para hacerla más
> tarde: clic derecho sobre el video → **Hacer una copia liviana…**. En el panel
> LIVE, estos videos se muestran con su imagen quieta en vez de moverse.

> Para que el texto se vea *sobre* el fondo, el tema tiene que tener el fondo
> transparente (los temas nuevos ya vienen así).

### Proyectar una página web

El botón **🌐 Web** de la barra de medios abre una página web **en el lugar de
las diapositivas** (el cuadro central). La usás ahí con el mouse y el teclado
como en cualquier navegador, y la mandás a la pantalla de dos formas. Hace
falta el componente WebView2 de Microsoft (el mismo de YouTube).

- **La dirección.** Escribí una dirección (`google.com`) y apretá Enter, o
  escribí lo que quieras buscar (`juan 3 16 comentario`) y lo busca en Google.
  Con ◀ ▶ ⟳ volvés, avanzás y recargás. Las ventanas nuevas que abre una página
  se abren en este mismo panel. Si iniciás sesión (Google, Canva), queda
  guardada y vale también para YouTube.
- **Lo que ves es lo que se proyecta.** La página se arma siempre como en una
  pantalla de 1920×1080 y se achica para entrar en el panel (con barras a los
  costados si sobra lugar). **A−** y **A+** achican y agrandan la letra de la
  página, para que se lea en la pantalla grande.
- **📷 Proyectar foto.** Saca una foto de la página tal como está y la
  proyecta, **en primer plano** (tapa la letra, como un anuncio) y entera. Si
  seguís navegando, la pantalla **no cambia** hasta la próxima foto. Las fotos
  se guardan en la carpeta `capturas` y las de más de 7 días se borran solas
  al abrir el programa, salvo las que guardaste en medios.
- **🔴 En vivo.** La pantalla muestra la página **en movimiento**: lo que te
  desplazás, un video o una animación. Con **Mostrar el puntero** (prendido de
  entrada; se recuerda) se dibuja en la pantalla una flecha donde tenés el
  mouse sobre la página, para que la congregación vea qué señalás. Se apaga con
  el mismo botón, o solo cuando proyectás otro fondo o una diapositiva. Si
  tocás **✕ Cerrar** y volvés a las diapositivas, la página **sigue en vivo**.
  Con el **modo de PC de bajo rendimiento**, tus paneles LIVE y PREVIEW
  muestran una foto que se renueva cada 2 segundos (la pantalla siempre va en
  movimiento).
- **Guardar en medios.** Si sacaste una foto de la página que tenés abierta, la
  guarda como imagen en la pestaña elegida. Si no, guarda **la página**: una
  tarjeta 🌐 con su título y una miniatura. Un **clic** en una tarjeta 🌐 abre
  la página en el panel, sin proyectarla (se proyecta con los botones). Se
  puede agregar a la playlist: al elegirla se abre el panel, y el **doble
  clic** la pone en vivo. Su menú de clic derecho tiene sólo lo que sirve:
  cambiar nombre, mover de pestaña, agregar a la playlist y quitar.
- **El teclado.** Mientras escribís en la página o en la caja de dirección, los
  atajos del programa (Esc, las flechas que cambian de diapositiva, Ctrl+K)
  no se disparan; vuelven cuando hacés clic afuera de la página. **F1 a F4
  siguen andando siempre**, para poner la pantalla en negro o limpiarla en un
  apuro.
- La página con **protección de copia** (Netflix, Spotify) se ve negra en la
  pantalla; no es un problema del programa.

### Proyectar otra ventana

El botón **🖥 Ventana** de la barra de medios pone en la pantalla **otra
ventana de esta computadora**, en vivo y tal como se ve: un PowerPoint en
presentación, un reproductor de video, un navegador, una planilla. Sirve para lo
que no se puede pasar por el programa. Usa la captura de ventanas del propio
Windows (hace falta Windows 10 versión 1903 o más nueva) y no necesita
internet.

- **Elegir la ventana.** El botón abre la lista de ventanas abiertas, con el
  ícono, el título y el programa de cada una (la de EcclesiaCast no está: se
  vería a sí misma sin fin). Elegí una y tocá **Proyectar ▶** (o doble clic).
  **↻ Actualizar** vuelve a buscarlas. **Elegir con la ventana de Windows…**
  abre el selector de Windows, que sirve también para proyectar **una pantalla
  entera**.
- **Mostrar el puntero.** Tildada, la flecha del mouse también se ve en la
  pantalla. Se recuerda; viene apagada.
- **💾 Guardar en medios.** En vez de proyectarla ahora, deja en la pestaña
  elegida una tarjeta **🖥 ventana** con el nombre de la ventana (el programa y
  su título; no se guarda ninguna imagen). Un **clic** en la tarjeta busca esa
  ventana entre las abiertas y la proyecta; si el programa no está abierto, lo
  avisa. Si el título cambió un poco (un documento al que se le agregó
  «[modificado]»), la encuentra igual; si el programa tiene varias ventanas y
  ninguna se parece, prefiere avisar antes que mostrar la equivocada. Se puede
  **agregar a la playlist** como cualquier medio: el doble clic la proyecta.
  Su menú de clic derecho tiene sólo lo que sirve (cambiar nombre, mover de
  pestaña, agregar a la playlist, quitar). No sirve para lo elegido con el
  selector de Windows.
- **Se ve entera.** La ventana se achica para entrar completa y va **en primer
  plano** (tapa la letra, como un anuncio). Se apaga con **F4** (sin fondo) o
  cuando proyectás otro fondo o una diapositiva.
- **Tené en cuenta.**
  - Windows dibuja un **borde amarillo** alrededor de la ventana elegida: se ve
    sólo en la pantalla del operador, no en la de la congregación.
  - Si **minimizás** la ventana, en la pantalla queda el **último cuadro**;
    restaurala para que siga. Si la **cerrás**, se deja de proyectar sola.
  - Si el programa de esa ventana está abierto **como administrador**, Windows
    no deja capturarlo, salvo que EcclesiaCast también lo esté.
  - La ventana con **protección de copia** (Netflix, algunos reproductores) se
    ve negra.
  - Con el **modo de PC de bajo rendimiento**, la captura baja a 12 cuadros por
    segundo y tus paneles LIVE y PREVIEW muestran una foto que se renueva cada
    2 segundos.

## 5. Temas: tipografía, colores y márgenes

Botón **🎨 Temas** en la barra superior:

- Editás tipografía, tamaño (con **auto-ajuste**: si un versículo no entra, se
  achica solo), negrita/cursiva, color, alineación, márgenes e interlineado.
- **Transición**: son **tres, cada una por separado**. **Entrada** es cómo
  aparece la primera diapositiva, cuando no había letra en pantalla (al empezar
  una lectura o una canción, o al volver de *Clear*, *Black* o *Logo*). **Entre
  diapositivas** es cómo pasa de un versículo o una parte de la canción a la que
  sigue. **Salida** es cómo se va la letra con *Clear* o *Logo*. Al pasar de una
  canción a la Biblia (o al revés), lo que estaba se va con su salida y lo nuevo
  llega con su entrada. Cada una puede ser sin transición (corte), fundido, de
  costado, hacia arriba o zoom, con su duración en segundos. **▶ Ver ejemplo**
  muestra las tres seguidas en la vista previa. Como son parte del tema, podés
  tener las canciones con fundido y la Biblia con corte seco. *Black* tiene su
  propio tiempo (**Proyección → Transiciones…**), igual que la transmisión.
- **Uso de mayúsculas**: como está escrito, TODAS MAYÚSCULAS, Cada Palabra,
  como oración o todas minúsculas — cambia lo proyectado sin tocar el texto
  guardado.
- **Sombra** con intensidad y difusión, y **contorno** de la letra con grosor y
  color: es lo que salva la letra blanca sobre un fondo blanco.
- **Fondo en degradé** (sección **Fondo**): tildá «Degradé hacia un segundo
  color», elegí ese color y para dónde va (de costado, de arriba abajo o en
  diagonal).
- Los tamaños se escriben como número y se ajustan de a un punto con **−** y
  **+** (con Shift, de a diez).
- La **caja de texto** se arrastra sobre el lienzo, se redimensiona desde
  cualquiera de sus 8 manijas y se ajusta fino con las flechas.
- La **leyenda** (título y artista en canciones, referencia en la Biblia) tiene
  su propia tipografía, color, tamaño y posición; podés ocultarla.
- **Letra para destacar** (sección **Letra**, debajo del color): la segunda
  tipografía, para las palabras que en la canción van entre asteriscos, y su
  color. Vacía, esas palabras salen con la misma letra pero más gruesa; sin
  color, del mismo color que el resto. En el diseñador de la canción cada
  diapositiva puede tener la suya. El tamaño se ajusta contando la segunda
  letra, así que un verso largo sigue entrando.
- **Usar en canciones / Usar en Biblia** fija el tema por defecto de cada uno.
- **Dividir versículos largos** (en un tema de Biblia, sección **Biblia**) viene
  apagada. Al tildarla elegís el **máximo de caracteres por diapositiva** (150
  para empezar, de 50 a 500; cuentan las letras, los espacios y los signos). Un
  versículo más largo pasa en varias diapositivas de largo parecido, con la cita
  marcada **Juan 3:16 (1/2)**, **(2/2)**, y se avanza con las flechas como
  siempre. Corta de preferencia en un punto o un punto y coma; si no hay uno
  cerca, en una coma o dos puntos; y si no, entre dos palabras: nunca parte una
  palabra. El tamaño de la letra y **Se achica hasta** siguen valiendo para cada
  parte (si una parte no entra, se divide una vez más). Con dos versiones, las
  dos se dividen en la misma cantidad de partes, la que necesite la más larga.
  Cambiar la opción con un capítulo abierto lo rearma sin salir del versículo
  que está en pantalla. Vale para la Biblia que usa el tema marcado con **Usar
  en Biblia**.

En el diseñador, arriba del panel de formato hay un selector: **Letra de la
canción** o **Cuadro 1, 2, 3…**. Con **➕ Texto** agregás otro cuadro
a esa diapositiva — el nombre de la serie, la cita del pasaje, una traducción —
y lo movés, lo estirás y lo escribís (doble clic) igual que la caja de la letra.
Cada cuadro lleva su tipografía, tamaño, color y alineación; la papelera lo
quita.

### Imágenes, figuras, sombras y bordes

En el mismo editor (canciones y sermones):

- **🖼 Imagen…** pone una imagen (PNG sin fondo, JPG o BMP). El programa guarda
  su propia copia, así que podés mover o borrar el archivo original. Al
  cambiarle el tamaño no se deforma.
  Si el archivo parece incompleto (una descarga cortada), pregunta antes de agregarlo.
- **◼ Figura ▾** agrega un rectángulo, un rectángulo redondeado, un círculo o
  una línea (con **⟳ Horizontal / vertical** la girás).
- En la pestaña **Elemento** están el color, la **Opacidad**, las **Esquinas**
  del redondeado, el **Grosor** de la línea, la **Sombra** y el **Borde**.
  **Detrás de la letra** la pone debajo de todo lo escrito; sin tildar, va
  encima. **▲ Traer adelante** y **▼ Enviar atrás** ordenan las imágenes y
  figuras entre sí.
- **⧉ Repetir en todas las diapositivas** pone ese elemento en las demás, en el
  mismo lugar (sirve para un logo).
- Los cuadros de texto también tienen la pestaña **Elemento**: **Tarjeta de
  fondo** (color y opacidad), sombra y borde. El **código QR**, sombra y borde.
- **💾 Guardar como diseño…** guarda el armado entero de la diapositiva
  (imágenes, figuras, cuadros con sus textos de ejemplo y lugares).
  **Mis diseños ▾** lo pone en otra diapositiva, sin pisar lo que ya tiene
  escrito, o lo borra. Si esa diapositiva tiene imágenes o figuras que el
  diseño no trae, antes pregunta.
- En la **transmisión** (OBS o vMix) las imágenes y figuras salen igual, detrás o
  delante de la letra. La sombra, el borde y las tarjetas de los cuadros de
  texto y del QR se ven sólo en el proyector.
- **Aplicar formato a todas** (o a las de este tipo) no copia ni borra imágenes
  ni figuras, ni el fondo propio de cada diapositiva; **Restablecer
  diapositiva** tampoco las saca.

Cada **canción puede tener su propio tema**, y cada **diapositiva** su propio
diseño (clic derecho sobre la canción → *Editar canción (diseño)*).

**El tema de una canción, con vista previa.** El botón **🎨 Tema** de la canción
(arriba de la grilla, dice qué tema usa), el clic derecho → **Tema de esta
canción…** y el botón **🎨 Tema** abajo en el editor de la canción abren una
galería con la canción dibujada en cada opción:

- **Tus temas:** **Tema principal** (la canción lo sigue: si cambiás el principal,
  cambia también ella; es lo que tienen todas al principio), los otros temas de
  canciones que hiciste, y **Su tema propio** si ya tiene uno.
- **Plantillas listas:** las mismas de Temas (Clásico, Claro, Sobre video, Tercio
  inferior, Tercio superior (la letra en una franja arriba), Elegante, Alto contraste, Franjas…). Elegir una la pone como **tema
  propio** de la canción: el tema principal no cambia y ya no la toca.
  Vienen sin la leyenda del nombre y el autor (si la querés, Temas → Leyenda).
- **Sin fondo** (abajo): todas las opciones sin su fondo, para la cámara o un
  video. Si elegís así el tema principal u otro tuyo, queda como tema propio.
- Si la canción tiene **fondo propio** (una imagen o un video), la galería lo
  muestra detrás de cada opción, como va a salir. Sin fondo propio, lo que no
  tiene fondo se ve a cuadros.
- Se usa igual que la galería de los sermones: pasar el mouse para verla grande,
  clic para elegir, **Usar «…»** o doble clic para ponerla. Abajo de la vista
  grande, otras partes de la canción (verso, coro, puente). La marca **✓ Puesto**
  dice cuál tiene.
- **✏ Retocar letra, colores y fondo…** abre el editor de temas de la canción,
  como antes, para cambiar lo que haga falta.

## 6. Playlist del servicio

En el panel **PLAYLIST**:

- **➕** crea la playlist del domingo; **⧉** duplica la del domingo pasado.
- Agregá contenido: clic derecho en una canción → *Agregar a la playlist*; en
  la Biblia, cargá un pasaje y tocá **▶➕**; clic derecho en un medio →
  *Agregar a la playlist*.
- **Clic** carga el ítem, **doble clic** lo proyecta. Clic derecho para
  **subir/bajar/quitar**.
- Con la playlist en uso, las flechas **←→** siguen de largo: al terminar una
  canción, la flecha derecha pasa al siguiente ítem del culto.

## 7. Buscar en todo de una vez

Botón **🔍** de la barra de arriba, o **Ctrl+K**. Una sola caja que busca a la
vez en las **canciones**, en **todas las Biblias** que tengas instaladas (cada versículo
dice de qué versión es, y se abre en esa) y en los **medios**. Una frase
escrita de corrido se encuentra aunque en la letra esté partida en dos renglones.
Las flechas **↑↓** recorren los resultados sin sacar el cursor de la caja, y
**Enter** carga el que elijas: la canción queda lista para proyectar, el
versículo se carga en la pestaña Biblia y el medio se aplica de fondo.

## 8. Durante el servicio

**LIVE, PREVIEW, ESCENARIO y TRANSMISIÓN** son las pestañas del recuadro de
arriba a la derecha: *LIVE* es lo que se está proyectando, *PREVIEW* la
diapositiva que sigue, *ESCENARIO* lo que ven los músicos, esté prendida o no
esa pantalla, y *TRANSMISIÓN* lo que sale en OBS o vMix: la misma página de
`/salida`, con los estilos y las transiciones de la transmisión y las placas que
van sólo ahí (LIVE no las muestra). Al abrir TRANSMISIÓN se prende la salida
para OBS si estaba apagada. Con un video en pantalla, sus botones se ven tanto
en LIVE como en PREVIEW. Si preferís dos recuadros, uno arriba del otro, tildá
**Ver → Separar el PREVIEW del LIVE** (ahí, PREVIEW tiene **Siguiente /
Escenario / Transmisión**); el programa recuerda lo que elijas.

**Multivista**: para ver las tres cosas a la vez, el botón **⧉** al lado de las
pestañas (o **Ver → Multivista**) abre una ventana con la pantalla del público
grande a la izquierda y, a la derecha, el escenario y lo que sale en OBS. Es
sólo para mirar: se puede agrandar o llevar a otro monitor, y la próxima vez se
abre en el mismo lugar. Como la pestaña TRANSMISIÓN, prende la salida para OBS
si estaba apagada.

El **alto** de esos recuadros también se ajusta: arrastrá la línea que hay entre
el recuadro y las pestañas de abajo (texto rápido, aviso, placas…) para darle
más lugar a uno o a las otras, y con los recuadros separados, la línea entre
LIVE y PREVIEW. El cuadro de adentro crece con el alto sin deformarse. El
programa recuerda las alturas; **Ver → Volver al diseño original** las vuelve a las de fábrica
(cada recuadro tan alto como su imagen).

**Ver antes de proyectar** (la casilla al pie de las diapositivas, o
**Proyección → Ver antes de proyectar**) viene apagada. Prendida:

- **Un clic** en un versículo, una parte de una canción o una página de una
  presentación sólo la muestra en **PREVIEW**: en pantalla no cambia nada. La
  tarjeta queda marcada en azul. Vale también para los botones con el número de
  versículo y para las páginas tocadas en la barra de medios.
- **Doble clic o Enter** la proyecta.
- **Las flechas** siguen como siempre: con una diapositiva en vivo, pasan a la
  que sigue o a la anterior en pantalla.
- Lo que ya pedía más que un clic proyecta igual que antes: el doble clic en una
  canción, la playlist, el historial o un resultado de la Biblia, y el Enter de
  los buscadores. El celular y «Seguir la canción» tampoco esperan.
- Si al prenderla el PREVIEW está escondido (es una pestaña junto a LIVE, o está
  mostrando el escenario), el programa pregunta si querés mostrarlo. Si decís
  que sí, LIVE y PREVIEW quedan en dos recuadros.
- **Las imágenes y los videos de la barra de medios también esperan.** Un clic
  en un fondo lo muestra en PREVIEW **detrás de la diapositiva marcada**, para
  ver cómo queda la canción con ese fondo antes de ponerlo; un medio de primer
  plano (un anuncio) se ve solo, como va a salir. Abajo del PREVIEW dice qué
  medio espera, con una **✕** para dejarlo sin poner. Se pone con **doble clic**
  en su tarjeta o **Enter**; un fondo también entra al proyectar una
  diapositiva. Los PDF y PowerPoint son páginas: esperan como diapositivas. Las
  páginas web, las ventanas y YouTube salen al primer clic, como siempre.
- Fuera de eso, el PREVIEW muestra el fondo que está puesto: si al proyectar
  entra el fondo propio de la canción o de la Biblia, ese cambio se ve recién en
  pantalla.

| Atajo | Qué hace |
|---|---|
| **←→** | Diapositiva anterior / siguiente (y salta al ítem contiguo de la playlist) |
| **F1** | *Black* — pantalla negra |
| **F2** | *Clear* — oculta el texto, deja el fondo |
| **F3** | *Logo* |
| **F4** | Quita el fondo, dejando la letra |
| **Esc** | Apaga la salida |
| **Ctrl+Enter** | Proyecta el texto rápido |

**Atajos propios**: en **Ajustes → Atajos** le das una tecla a lo que usás
seguido: poner cada escenario, prender o apagar la pantalla de escenario, el
cronómetro (arrancar o pausar, volver a cero), el temporizador de la sección
(arrancar o pausar, la siguiente, sumar o restar un minuto) y la cuenta
regresiva (pausar o seguir, sumar 30 segundos o 1 minuto, detener). Tocá el
botón de la acción y apretá la tecla: **F5 a F12**, o **Ctrl** (con o sin
**Shift**) y una letra o un número. Las que ya usa el programa (F1 a F4, Esc,
Enter, las flechas, Ctrl+K, Ctrl+Z, Ctrl+C…) no se pueden elegir, ni una que ya
tenga otra acción: el programa dice con cuál choca. La **✕** se lo saca. Vienen
todos vacíos y andan con la ventana principal adelante.

- **Logos**: la flecha **▾** al lado de *Logo (F3)* elige cuál se muestra —
  podés tener uno para la reunión general, otro para jóvenes, otro para
  mujeres. Cada logo puede ser una **imagen**, un **video en bucle** o un
  **texto libre** con su tipografía y colores; se arman en *Administrar
  logos…*. Una imagen o un video que no es 16:9 (un logo cuadrado, por
  ejemplo) se acomoda igual que un fondo: entero, rellenando o estirado, con
  zoom, corrido, a un tamaño fijo, y con los bordes del color de fondo, de la
  misma imagen desenfocada o de otra imagen de la biblioteca. En la vista
  previa se arrastra para correrlo y la ruedita hace zoom. El botón **🖼▦** de
  al lado pone el logo **de fondo**, detrás de la letra, con el desenfoque que
  le hayas puesto.
  De fábrica viene el logo de **EcclesiaCast** (el ícono con el nombre), **al final de la lista**.
  Llega una sola vez a todas las instalaciones, también a las que ya tienen logos propios, y no
  cambia el que tenías elegido: sólo queda elegido si no había ninguno, para que F3 muestre algo
  desde el primer día. Si lo borrás en *Administrar logos…*, no vuelve.

- **Texto rápido**: escribí un anuncio y proyectalo al momento.
- **Aviso al pie**: un mensaje que aparece sobre todo lo demás (ideal para
  "el auto ABC 123 está mal estacionado"). Se quita con **Quitar**.

  Texto rápido y Aviso al pie se usan parecido (escribís y mandás, con **Ctrl+Enter**);
  lo que cambia es la pantalla principal. El texto rápido la ocupa entera, con el tema de
  las canciones, en lugar de la letra o el versículo, se ve antes en PREVIEW y se saca con
  **Clear** o proyectando otra cosa. Si había una imagen o un video **en primer plano**
  (que tapa la letra), mientras está el texto rápido el fondo queda **negro**, en la
  pantalla y en OBS; al sacarlo con **Clear** vuelve ese medio (un video, desde el
  principio). Si en cambio proyectás una canción o un versículo, el medio no vuelve,
  como pasa siempre que entra la letra. El aviso es una franja abajo que no reemplaza nada,
  sale incluso con **Black** puesto, tiene su propia letra y tamaño, y sólo se va con
  **Quitar** (Clear no lo saca).
- **Placas de nombre** («lower third»): escribí el **nombre** y, si querés, el
  **cargo** («Pastor Juan Pérez» / «Predicación») y tocá **Mostrar** (o Enter).
  Aparece una tarjeta en el proyector y en la transmisión. En **Dura** elegís cuánto
  queda: hasta que toques **Quitar**, o 5, 10 o 15 segundos.
  La placa **nunca tapa la letra ni el versículo**: mientras está, la canción o la
  Biblia se esconden, y vuelven cuando la placa se va. Si mientras tanto proyectás otra
  diapositiva, la placa se va sola y se ve lo que elegiste. El **texto rápido** es la
  excepción: queda junto con la placa, arriba de ella (y se achica si no entra), así
  podés tener el nombre de quien predica en la placa y el tema del mensaje en el texto
  rápido. Da igual qué ponés primero: proyectar el texto rápido no saca la placa. **Clear**, **Black** y **Logo** también la sacan de todas las
  pantallas; después podés mostrar otra encima, y cuando se va queda lo que diga el
  botón.
  Con la casilla **Esta placa sólo en la transmisión** sale sólo en OBS o vMix, y el
  proyector sigue con su letra; se guarda con la placa. **Todas sólo en la
  transmisión**, arriba de la lista, hace lo mismo con todas.
  Cada placa que mostrás o guardás queda en la lista de **Guardadas**: el próximo
  domingo es **doble clic** y listo, sin tocar lo que estés escribiendo. La lista queda
  **en tu orden**: las nuevas entran arriba, usarlas no las mueve, y las acomodás
  arrastrándolas (o con clic derecho, «Subir» y «Bajar»). El **✏** carga una placa en
  los campos para cambiarla (**Guardar** la actualiza en su lugar), el 🗑 la borra y
  **Limpiar** vacía lo escrito sin borrar ninguna guardada.
  Con **Elegir…** le ponés una **imagen o un video corto** al costado (uno de tus
  logos o cualquier archivo de la computadora; el video va en bucle y sin sonido),
  **a la izquierda o a la derecha** del texto (el botón «◧» / «◨» la cambia de lado; un logo apaisado queda ancho; para OBS el
  video tiene que ser MP4 común, H.264: los videos HEVC de iPhone se ven en el proyector pero
  no en la transmisión, donde la placa sale sin el video). Un **GIF animado** se convierte
  solo en un video corto y se mueve.
  En **Estilo** elegís cómo se ve: Clásica, Moderna, Noticias, Vidrio, Mínima, Centrada,
  uno de los **diseños con dibujo** (Foto y degradé, Bloques, Tarjeta con foto, Evento, Mensaje
  de hoy, Canción, Redes con QR y Elegante) o los que hagas vos. Según el diseño aparecen
  **Etiqueta** (una tercera línea chica) y **Enlace QR**; una placa lleva imagen o QR, no los
  dos. Abajo, la **vista previa** la muestra con la forma de tu pantalla, y **Tamaño** agranda o
  achica esa placa sola, sin tocar el estilo. **✏ Diseñar…** abre la ventana «Estilos de placa», con la placa a la
  vista mientras cambiás: color, opacidad y esquinas del recuadro;
  **ancho y alto** (0 = que se acomode a las palabras); la franja de color (dónde, color y
  grosor, o el nombre sobre un bloque de ese color); tipografía, tamaños y colores del
  nombre y del cargo; negrita, mayúsculas y sombra; el lugar (abajo a la izquierda, al
  centro o a la derecha) y la distancia a los bordes; y **cómo entra y cómo sale**, con
  cuánto tarda (en milésimas: 400 es casi medio segundo). «▶ Ver cómo entra» y «◼ Ver
  cómo sale» lo muestran. Con **Guardar** queda para todas las placas de ese estilo.
  Todo queda guardado con la placa.
- **Resaltar en vivo**: escribí una o varias palabras o frases separadas por
  **;** (`gracia; fe`) y se pintan como con marcador, en todas las veces que
  aparecen. También podés marcar con el mouse sobre el panel LIVE: un clic en
  una palabra o un arrastre sobre una frase la resalta **sólo esa vez**;
  con **Shift** se suma otra marca sin perder las anteriores, y marcar de
  nuevo algo resaltado lo saca. Al cambiar de diapositiva se borra todo.
- **Tiempos**: las **secciones de la reunión** con su duración (por ejemplo
  Alabanza 25 minutos, Anuncios 5, Prédica 35), que cambiás escribiendo. Elegís
  una con el círculo y la manejás con **▶ Iniciar / ⏸ Pausar**, **⟲** (vuelve
  al tiempo completo), **−1 min**, **+1 min** y **Siguiente ⏭**. Si se pasa del
  tiempo sigue contando en negativo y el número se pone **rojo**. Abajo está el
  **cronómetro** del servicio: iniciar, pausar y poner en cero. En la pantalla
  de escenario, el recuadro **Temporizador** muestra lo que le queda a la
  sección en marcha; la **cuenta regresiva** que se proyecta antes de empezar
  es otra cosa, con su propio recuadro.

## 9. Pantalla de escenario

Botón **🎭 Escenario** en la barra superior. Es un tercer monitor, de cara a la
plataforma, para que los músicos y quien predica vean:

- la **letra que está proyectada**, en grande y blanco sobre negro;
- la **diapositiva que sigue**, para llegar preparados al cambio;
- la **hora** y un **cronómetro** de cuánto lleva la reunión;
- el **aviso al pie**, si hay uno puesto.

Con **Clear** o **Black** la congregación deja de ver la letra, pero el
escenario **la sigue mostrando** y avisa cuál de los dos estados está activo —
que es justamente para lo que sirve.

Abajo de todo aparecen las **notas**: las escribís en la pestaña **Notas** de
la columna derecha y tocás *Mostrar*. Se ven sólo acá — el guion de quien
predica, «cantamos el coro dos veces» — y nunca llegan a la congregación. Si
son muchas, se achican para entrar enteras.

### Varios escenarios y el editor

Lo de arriba es lo que muestra el escenario **Cantantes**. Vienen tres armados,
y podés hacer los que quieras:

- **Cantantes**: la letra en vivo grande y la que sigue.
- **Predicador**: la hora, el cronómetro, la cuenta regresiva y las notas.
- **Igual a la pantalla principal**: un solo recuadro con lo mismo que se
  proyecta, con su fondo.

La flecha **▾** de al lado del botón elige el escenario (se cambia al instante,
también con la pantalla prendida), abre el **editor**, elige en qué pantalla
va y **⟲ pone el cronómetro en cero**. No te deja elegir la misma pantalla que
la salida. Si es una pantalla LED, se ajusta aparte (ver «Pantallas LED»). El editor también está en **Proyección → Editar los escenarios…**.

En el editor, cada **recuadro** se mueve arrastrándolo y se agranda con las
manijas de los bordes; en el panel de la derecha elegís **qué muestra** (letra
en vivo, próxima diapositiva, hora, cronómetro, temporizador de la sección,
cuenta regresiva, notas, nombre de lo que está en vivo, texto fijo, aviso al pie o igual a la pantalla principal),
el tamaño de letra, el color y la alineación, y si lleva **borde**, con su
grosor y color, para que la letra y la próxima diapositiva no se vean pegadas.
**Poner este borde a todos** copia el borde del recuadro elegido a los demás
(o se los saca, si ese no tiene). Los escenarios Cantantes y Predicador de
fábrica traen un borde gris suave; los que ya tenías no cambian. Con **＋** hacés un escenario
nuevo, con ⧉ lo duplicás y con **Usar este escenario** elegís cuál se ve. Lo
que tenías configurado antes (hora, cronómetro, siguiente, notas) quedó
guardado como un escenario llamado **Mi escenario**.

Cada recuadro puede llevar además un **relleno**: color sólido, degradé o «el
mismo color del borde», con su opacidad. Si la letra casi no se lee, el editor
avisa y ofrece **Ajustar el color de la letra**.

## 10. Controlar desde el celular

Botón **📱** en la barra superior. Abre una ventana con un **código QR**, la
dirección y un **PIN de cuatro dígitos**.

- El celular tiene que estar en la **misma red wifi** que la computadora.
- Escaneás el QR (o escribís la dirección, tipo `http://192.168.1.40:8080`),
  ponés el PIN una vez y listo — el celular lo recuerda.
- Desde ahí manejás: **◀ ▶** para las diapositivas, **Clear / Black / Logo**,
  **Sin fondo**, prender y apagar la **salida**, tocar cualquier **diapositiva**
  y cualquier ítem de la **playlist**. Arriba se ve la letra en vivo y la que
  sigue.
- Con versículos abiertos aparece **Dividir versículos largos**, con su máximo de
  caracteres (**−** y **+**). Es lo mismo que la casilla **Dividir** de la
  computadora: lo que cambiás en un lado se ve en el otro.
- La primera vez, **Windows pregunta si permitís el acceso a la red**: aceptá
  para *redes privadas*.
- Queda encendido para el próximo servicio. Se apaga desde la misma ventana.

### La salida en una ventana (Discord, una sola pantalla)

En la lista **Salida:** elegí **⧉ En una ventana**. Al poner en vivo se abre una
ventana común (en Windows y en Mac) con lo mismo que ve la congregación: se mueve,
se agranda, se minimiza y se comparte por Discord o por una videollamada como
cualquier otra. Cerrarla es lo mismo que **Apagar salida**. Con una sola pantalla es
la primera de la lista y viene elegida.

Con el **clic derecho** sobre la ventana elegís la **forma** (16:9, 4:3 o **9:16 vertical**, para una pantalla parada o una
transmisión vertical; la letra queda en una franja al medio), un
**tamaño** rápido (por ejemplo 1280×720) y **Siempre visible**. Al arrastrar un
borde la imagen conserva la forma; si la maximizás, sobran bandas negras a los
costados. El programa recuerda la forma, el tamaño y el lugar para la próxima vez.

### Para la transmisión (OBS o vMix)

En **Transmisión → Salida para OBS o vMix…** están las direcciones **para la
transmisión**. Copiá la que te sirva y pegala en un **Browser Source** de OBS o en
un **Web Input** de vMix: vas a ver la letra que está proyectada, sola, con el
**fondo transparente**, lista para poner encima de la cámara. No hace falta placa
capturadora ni otra computadora.

**Si OBS está en esta misma PC**, usá la de **OBS en esta misma PC** (empieza con
`http://localhost`). No cambia al reiniciar.

**Si OBS está en otra PC de la red**, la dirección con `localhost` no sirve: en esa
otra PC, «localhost» es ella misma. Usá la del recuadro **OBS en otra PC de la
red**, que tiene dos:

- la que lleva el **nombre** de la PC de EcclesiaCast (probá primero ésta);
- la que lleva el **número (IP)**, por si la otra PC no encuentra el nombre. El
  router puede cambiar ese número al reiniciar: si un día deja de funcionar, copiala
  de nuevo.

Las dos PC tienen que estar en la misma red. La primera vez, Windows puede
preguntar si permitís que EcclesiaCast use la red: aceptá para **redes privadas**,
y si tu red figura como «pública», cambiala a «privada».

Para las capas y la pantalla completa, elegí primero **¿Dónde está el OBS?** (en
esta PC, en otra PC, o en otra PC con el número IP): los botones **Copiar** dan la
dirección que corresponde.

- Se actualiza sola, tres veces por segundo.
- Respeta el tema: tipografía, color, contorno y alineación.
- Muestra **todo junto**: los versículos, las canciones, los sermones, las
  placas y los anuncios que tengas tildados (ver abajo). Lo que no quieras ahí
  lo destildás en la misma ventana (ver «Qué sale en la dirección general»).
- Con **Clear**, **Black** o **Logo** la letra desaparece de la transmisión,
  igual que en el proyector.
- Si tu programa no maneja transparencia, agregale `&fondo=negro` al final de
  la dirección.

#### Transmitir en vertical

En la misma ventana, **Forma de la transmisión** tiene dos opciones: **Horizontal 16:9**
(YouTube, Facebook, una pantalla común) y **Vertical 9:16** (Instagram, TikTok). En
vertical, la fuente de OBS va en **1080×1920**: la letra, las placas, la cuenta regresiva
y los medios se acomodan a esa forma, y también la pestaña TRANSMISIÓN y la Multivista.
Es aparte de las pantallas: lo que ve la congregación no cambia.

#### Qué sale en la dirección general

En **Transmisión → Salida para OBS o vMix…**, debajo de la dirección, está
**Qué sale en esta dirección**, con una casilla para cada cosa: **Biblia**,
**Canciones**, **Sermones**, **Anuncios** (texto rápido, imágenes, videos, el
aviso al pie y la cuenta regresiva) y **Placas**. Al principio están todas
tildadas, así que la dirección muestra lo mismo que antes.

- Lo que destildás deja de salir en `/salida` enseguida, sin tocar nada en OBS.
  En el proyector se sigue viendo como siempre.
- Así no hace falta pegar una dirección para cada cosa: por ejemplo, si sólo
  querés la Biblia y las canciones en la transmisión, destildás lo demás y usás
  una sola fuente en OBS.
- Las direcciones separadas (ver «Cada cosa en su propia capa») **no miran estas
  casillas**: siguen mostrando cada una lo suyo, igual que antes.
- Si destildás las placas, la letra se esconde mientras hay una placa, como en
  las capas separadas: así podés poner `/salida/placas` arriba sin que se
  encimen.
- La primera vez que abrís la ventana después de actualizar, un aviso cuenta
  este cambio.

#### Qué anuncios salen en la transmisión

Los versículos, las canciones, los sermones y las placas de nombre salen
siempre (salvo que los destildes en la dirección general). Los anuncios los elegís vos, y **al principio están todos destildados**:

| Qué | Dónde está su casilla |
|---|---|
| Texto rápido | pestaña **Texto rápido**, «📡 Sale en la transmisión» |
| Aviso al pie | pestaña **Aviso al pie**, «📡 Sale en la transmisión» |
| Cuenta regresiva | ventana de la **cuenta regresiva**, «Dónde sale» (las opciones con transmisión) |
| Imágenes, videos y presentaciones | barra de medios: «📡 en transmisión», una vez por pestaña (o clic derecho sobre la pestaña, también en «Configurar…») |

- La casilla vale apenas la tocás, aunque la cosa ya esté en pantalla, y queda
  guardada. La de la cuenta regresiva vale al proyectar o con «Cambiar sin
  reiniciar».
- Las pestañas de medios que salen llevan un **📡** al lado del nombre.
- Lo destildado se ve en el proyector como siempre, pero no sale en `/salida`
  ni en `/salida/anuncios`.
- Un fondo que queda solo en pantalla (por ejemplo, después de **Clear**) cuenta
  como imagen o video: sale sólo si su pestaña está tildada. Si querés la
  transmisión limpia con Clear, dejá destildada la pestaña de los fondos.

#### Transiciones de la transmisión

Están en **Transmisión → Estilos de la transmisión…**, pestaña **Transiciones**
(debajo de Biblia, Canciones, Sermones y Anuncios; la otra pestaña, **Formato**, es el
diseño). Son aparte de las del proyector, y cada capa tiene las suyas, como los
temas:

- **Entrada:** cuando aparece letra donde no había.
- **Cambio:** de un versículo, una estrofa o un texto al siguiente.
- **Salida:** cuando la letra se va y no viene otra (Clear, Black, Logo, una
  imagen).

Cada una con su movimiento (fundido, subir, deslizar, acercar o corte) y sus
segundos; con 0 corta de golpe. Las **plantillas listas** (Ágil, Suave,
Elegante, Ascenso, Noticiero, Cine y Al corte) ponen las tres de un clic, y
**▶ Ver cómo queda** las muestra en la vista previa. En la dirección con todo,
pasar de una canción a la Biblia (o al revés) es la salida de una capa y la
entrada de la otra. Los **sermones** usan las mismas transiciones que las
canciones: cambiarlas en una pestaña las cambia en la otra. En **Anuncios** están además los segundos de fundido de las
**imágenes y videos** y del **aviso al pie con la cuenta regresiva**.

Mientras no cambies nada queda como siempre: la letra con estilo propio se funde
en 0,2 s y lo demás corta (apenas guardás otros valores, las transiciones valen
también para la letra que sigue el estilo del proyector). Lo que se había
elegido en la ventana anterior, «Transiciones de la transmisión…», pasó a las
tres capas. Las placas se mueven como dice su estilo. Con `&formato=no` todo
corta.

#### Sólo el texto, para darle estilo desde OBS

Agregale `&formato=no` al final de la dirección (por ejemplo
`.../salida/biblia?pin=1234&formato=no`) y la página manda **sólo las palabras**:
la cita (o «CORO»), el texto y la segunda versión, en blanco, sin tema ni placa
ni fondo. El estilo lo ponés vos en el Browser Source de OBS, en **CSS
personalizado**. Por ejemplo, para letra amarilla, grande y a la izquierda:

```css
body { background: transparent; }
#raw { color: #ffd54a; font-size: 64px; text-align: left; }
#rlabel { font-size: 28px; }
```

Los tres párrafos se llaman `#rlabel` (la cita), `#rmain` (el texto) y
`#rsecondary` (la segunda versión). Sirve también con OBS en otra computadora.

#### La pantalla completa, como la ve la congregación

`/salida/pantalla` manda a OBS o vMix **la imagen de la salida**: el fondo
(imagen, color, degradé o video), el diseño de la diapositiva (por ejemplo los de
**Sermones**), las placas y todo lo demás, tal cual se ve en el proyector. Sirve
con OBS en esta PC o en otra. La copiás en el recuadro **La pantalla completa**.

- **No es transparente**: usala como una fuente aparte, a pantalla completa, no
  encima de la cámara. Para letra encima de la cámara seguí usando `/salida`.
- No mira las casillas de «Qué sale» ni la 📡 de los medios: sale lo que está en
  la pantalla. Tampoco sus estilos de transmisión ni la forma vertical: tiene la
  forma de tu pantalla (con una pantalla LED, la del área).
- Los **videos** se ven con menos fluidez que en el proyector (unas pocas imágenes
  por segundo) y **sin sonido**.
- **YouTube sale en negro**: es una ventana aparte que el programa no puede copiar.
- Con la salida apagada, o si elegiste **sólo la transmisión** (sin ventana de
  salida), no hay nada que mostrar y se ve negro.
- Mientras OBS la está mirando, la PC trabaja un poco más. Si la notebook va
  justa, activá el **bajo rendimiento** (la imagen se manda más chica y menos
  veces), o usá la letra sola de `/salida`.

#### Cada cosa en su propia capa

La dirección de arriba muestra **todo junto**. Si querés ponerlas en capas
separadas de la transmisión (y mostrar u ocultar cada una por su cuenta), en la
misma ventana hay cinco botones que copian la dirección de cada una. Se pegan en
un **Browser Source** distinto cada una:

| Dirección | Qué muestra |
|---|---|
| `/salida/biblia` | sólo los versículos |
| `/salida/canciones` | sólo la letra de las canciones |
| `/salida/sermones` | sólo las diapositivas de los **sermones** (con el título y la cita), con su propio estilo |
| `/salida/anuncios` | el texto rápido, las **imágenes y videos** que están solos en pantalla (también las páginas de una presentación), el aviso al pie y la cuenta regresiva; de cada uno, sólo lo que tengas tildado |
| `/salida/placas` | sólo las **placas de nombre** |
| `/salida/pantalla` | la **pantalla completa**, con fondo y diseño, tal cual se ve en el proyector (ver «La pantalla completa») |

- En OBS, poné la fuente de las **placas arriba** de las otras. Mientras hay una
  placa, las capas de Biblia, canciones, sermones y texto rápido **esconden su letra**,
  para que no se encimen. Eso pasa aunque no hayas agregado la capa de placas.
- Si el aviso al pie sale en la transmisión, la placa se acomoda arriba de él.

- Cada página muestra lo suyo sólo cuando eso está al aire en el proyector, y
  queda vacía (transparente) el resto del tiempo.
- Las imágenes y los videos se ajustan como en el proyector (Rellenar, Ajustar o
  Estirar), y si los bordes llevan la misma imagen o el mismo video
  desenfocado, también. El zoom, el desplazamiento y el tamaño fijo de sus
  Propiedades también se respetan: la foto sale encuadrada igual que en el
  proyector.
- El video **va sin sonido** en la transmisión, porque el sonido ya sale por la
  computadora del proyector. Si lo querés ahí, agregá `&sonido=1` al final.
- Un video en la transmisión empieza cuando aparece, no necesariamente al mismo
  tiempo que en el proyector: son dos reproducciones separadas.
- La dirección que no lleva nada atrás (`/salida`) sigue siendo la de siempre,
  con todo junto, salvo lo que destildes en «Qué sale en esta dirección».

> El PIN existe porque cualquiera conectado a la wifi podría, si no, manejar la
> proyección. Cambiá de PIN apagando y volviendo a prender el control remoto.

## 11. Cuenta regresiva

Menú **Proyección → Cuenta regresiva…**, para el rato antes de empezar.

Lo más rápido es la pestaña **Cuenta regresiva**, abajo a la derecha: un clic en
**1, 3, 5, 10, 15 o 30 min** la empieza, o escribís los minutos o la hora. Ahí
mismo se cambian los textos, el estilo, el fondo, dónde sale y qué pasa al final;
arriba, un botón abre la ventana completa.

La cuenta y la letra **no se pisan**: al empezarla se saca la letra, y si
proyectás una canción o un versículo, se saca la cuenta. Si va sólo a la
transmisión, el proyector sigue con la letra.

- Elegís **en cuántos minutos** empieza (con atajos de 5, 10, 15 y 30) o **a
  qué hora del reloj** (10:30, 19:00). Si la hora ya pasó, se entiende que es
  la de mañana.
- El **texto de arriba** («Empezamos en») y el de **cuando llega a cero**
  («¡Bienvenidos!») los escribís vos, y quedan guardados para la próxima.
- **Cuando llega a cero**, además del mensaje, podés elegir que se ponga un
  video, un fondo, un anuncio o el logo, o ir a negro.
- **Dónde sale:** en la pantalla principal y en la transmisión (OBS / vMix),
  sólo en la pantalla principal, o sólo en la transmisión. Reemplaza la casilla
  «📡 Sale en la transmisión»: vale al proyectar (o al «Cambiar sin
  reiniciar») y queda guardado.
- **Cómo se ve:** a la derecha hay una vista previa y **estilos listos**
  (Clásico, Grande, Elegante, Moderno, Neón y Sobrio). Después de elegir uno
  podés cambiar la **letra y el color** del texto y del número.
- **Fondo:** el que esté puesto (como antes), **el logo** (como el botón Logo)
  o **uno de la biblioteca**, que se elige con su miniatura en «Elegir…». En
  la transmisión sale transparente sobre la cámara, salvo que tildes **«En la
  transmisión, también con el fondo»**.
- También aparece en la **pantalla de escenario**, para que los músicos sepan
  cuánto falta (si sale sólo en la transmisión, el escenario sigue con la
  letra; el recuadro «Cuenta regresiva» del escenario la muestra igual).

Mientras corre, **abajo a la derecha** del programa aparece una barrita con lo
que falta y sus controles:

- **⏸ Pausar** congela el número en pantalla; **▶ Seguir** sigue desde ahí.
- **−10 s**, **+10 s**, **+30 s** y **+1 min** le sacan o suman tiempo, también
  en pausa. Si ya había llegado a cero, vuelve a contar desde ese tiempo.
- **⚙** abre la ventana: con **«Cambiar sin reiniciar»** cambiás el texto, el
  estilo, el fondo o dónde sale, y sigue con su tiempo.
- **✕** la detiene. Al llegar a cero se queda con el mensaje final hasta que la
  detengas.

## 12. Copia de seguridad

Botón **💾** en la barra de arriba:

- **Guardar una copia de la biblioteca…** escribe un archivo `.ecbackup`.
  Las canciones, Biblias, temas, playlists y la lista de medios van siempre.
  Antes de guardar elegís qué **archivos** van adentro: cada pestaña de
  medios, los logos, la música y los fondos de los temas, con lo que pesa
  cada uno. Lo que no marques queda sólo con su nombre: en otra computadora
  no se va a ver. Con videos la copia puede pesar varios GB. Se puede hacer
  con el programa abierto, incluso proyectando. Guardala fuera de la
  computadora (un pendrive, la nube): si se rompe el disco, la copia se va
  con él. Las imágenes que pusiste en diapositivas van siempre.
- **Restaurar desde una copia…** te muestra qué trae la copia (cuántas
  canciones, sermones, Biblias, temas, medios, playlists y archivos) antes
  de tocar nada, y te deja elegir:
  - **Qué traer:** canciones, sermones, Biblias, temas, playlists y cada
    pestaña de medios (y los logos y la música), con **Todo** y **Nada**.
  - **Sumar o reemplazar:**
    - **Sumar lo de la copia a lo que ya tengo:** no se borra nada de lo
      tuyo. Si algo de la copia ya está con el mismo nombre (una canción,
      un sermón, una Biblia, un tema o un medio), te lo muestra antes y
      elegís qué hacer con cada uno: **traer como copia** (entra con
      «(copia)» en el nombre), **reemplazar lo que tengo** (queda la de la
      copia en el mismo lugar, así las playlists la siguen encontrando) o
      **no traer**. Los que son iguales vienen marcados para no traerlos, y
      arriba hay botones para hacer lo mismo con todos. Si la lista es larga,
      los **filtros** de arriba la achican: el tipo (canciones, sermones,
      Biblias, temas, cada pestaña de medios…), «Sólo las distintas», «Sólo
      las iguales» o las dos, y un buscador por nombre. Arranca mostrando sólo
      las distintas, que son las que hay que decidir. Con un filtro puesto, los
      botones dicen «Con las 4 que se ven:» y cambian sólo esas; el resumen de
      abajo sigue contando todas. En las imágenes y los
      videos ves las dos miniaturas con su fecha y lo que pesan, para saber
      cuál es la más nueva. Las playlists de la copia llegan con sus
      canciones, pasajes y medios; si tenía una con el mismo nombre, la de
      la copia entra como «(copia)».
    - **Reemplazar lo que tengo por lo de la copia:** con todo marcado, tu
      biblioteca pasa a ser la de la copia, como siempre. Con sólo una parte
      marcada (por ejemplo, las canciones), sólo eso queda como en la copia
      y lo demás no se toca.

  Al aceptar, EcclesiaCast se cierra y se vuelve a abrir solo. Los archivos
  de la copia quedan en la carpeta `medios` de EcclesiaCast. Sumes o
  reemplaces, la biblioteca que tenías queda guardada al lado, como
  `ecclesiacast.db.before-restore`, por si te arrepentís.
- **Buscar archivos que faltan…** sirve cuando un medio aparece con su
  nombre pero sin imagen: una copia vieja (de antes de que llevara los
  archivos), una pestaña que no marcaste o archivos que moviste de carpeta.
  Elegís una carpeta o un pendrive y EcclesiaCast busca cada archivo por su
  nombre, también en las carpetas que tenga adentro. Después de restaurar,
  si falta algo, el programa te lo ofrece solo.

> **Sumar** nunca borra nada de lo que tenés. **Reemplazar** cambia lo que
> marcaste por lo de la copia: lo que la copia no tiene de eso se va.

## 13. PC de bajo rendimiento

Para computadoras viejas o notebooks sin placa de video. Se prende en
**Ver → Modo PC de bajo rendimiento** (con tilde), y el instalador pregunta si
querés dejarlo prendido desde el principio. Con el modo prendido:

- las **transiciones cortan** en la pantalla, sin animación;
- el panel **LIVE** muestra la imagen fija del video en vez del video en
  movimiento;
- las **vistas previas** del operador se dibujan sin sombra ni contorno en la
  letra.

Lo que ve la congregación **no cambia**: la letra conserva su sombra y su
contorno, y el video se proyecta igual.

## 14. Música

En la columna derecha, abajo, la pestaña **Música** tiene tres partes.

**Audios.** Una lista propia de archivos de sonido (mp3, wav, m4a, ogg y flac)
para la música de antes de la reunión, la ofrenda o lo que haga falta.

- **➕** agrega audios (o arrastralos desde el Explorador a la lista). El archivo
  se queda donde está: la lista sólo se acuerda de dónde.
- **↑ ↓** suben o bajan el audio elegido; **A–Z** ordena toda la lista por
  nombre. **🗑** lo saca de la lista (el archivo no se borra; también con *Supr*).
- **Doble clic** (o *Enter*) reproduce el audio. Abajo está la barra: **⏮ ⏪ ▶/⏸ ⏩ ⏭**
  (anterior, 10 segundos atrás, reproducir o pausar, 10 segundos adelante,
  siguiente), la barra para moverte dentro del audio y el **volumen de los
  audios**, que es sólo de ellos: no cambia el del video ni el de Windows.
- Al terminar un audio sigue solo con el de abajo; al terminar el último, se
  detiene. **⏮** vuelve al principio del audio si ya pasaron unos segundos, y
  recién ahí pasa al anterior.
- El botón **🔁** al lado del nombre de lo que suena cambia cómo sigue la
  música: apagado (sin repetir), **🔁 repetir la lista** (después del último
  vuelve al primero) o **🔁 1 repetir ésta** (el mismo audio una y otra vez,
  ideal para un pad debajo de una canción).
- Los audios suenan por la salida de sonido de la computadora, igual que el
  video. Para que no se pisen con otra cosa, bajales el volumen o pausalos
  antes de proyectar un video con sonido.

**Buscar en YouTube (sólo el audio).** Debajo del reproductor hay un buscador
para sacar música o pads de YouTube **sin mostrar nada**: suena sólo el audio,
por el mismo reproductor de arriba, y lo que está en pantalla (el logo, la letra,
la Biblia) no cambia. Tampoco hay propagandas.

- Escribí un artista, una canción o, por ejemplo, «pad en Re», y tocá **🔍** (o
  *Enter*). También podés pegar un link de YouTube.
- Los botones **Pads: Do, Do#, Re…** buscan directamente pads en ese tono.
- En cada resultado: **▶** lo escucha ya, sin tocar la lista; **➕** lo suma al
  final de la lista; **💾** guarda el audio en la computadora y lo suma a la
  lista. **➕ Sumar todos** pone todos los resultados en la lista, para tener
  música de fondo de corrido.
- La primera vez que suena una canción tarda unos segundos (se trae el audio de
  YouTube; la barra de abajo de la ventana dice cómo va). Las siguientes veces
  arranca enseguida.
- En la lista, lo que viene de YouTube lleva **🌐**: necesita internet la primera
  vez. Para que funcione sin internet, elegilo y tocá **💾** arriba de la lista:
  el audio queda guardado en la carpeta **Música › EcclesiaCast** de Windows y el
  🌐 desaparece. Conviene hacerlo antes de la reunión.
- El volumen es el mismo de los audios, y la barra **Volumen** de abajo de EN VIVO
  también lo sube o lo baja.

**Spotify u otro reproductor.** Los botones **⏮ ⏯ ⏭** y de volumen mandan las
**teclas multimedia de Windows**, así que manejan el **Spotify instalado en la
computadora** (o el reproductor que esté abierto). Ojo con el volumen: ése es el
de toda la computadora, el mismo que sale por el proyector.

La cuenta común de Spotify es para uso personal: pasar música en una reunión
pública queda por cuenta de la iglesia.

## 15. Actualizaciones

EcclesiaCast se fija solo si hay una versión nueva: **una vez por día**, a los
pocos segundos de abrirlo, le pregunta a GitHub cuál es la última. No manda
nada tuyo, y si no hay internet no te avisa de nada.

Si hay una versión nueva, se abre un aviso que dice qué trae, con tres botones:

- **Actualizar ahora** baja el instalador (se ve el avance, y **Cancelar** lo
  corta), comprueba que el archivo sea el que se publicó, guarda una copia de tu
  biblioteca y abre el instalador. Windows te pide permiso de administrador:
  aceptalo. EcclesiaCast se cierra, se actualiza y **se vuelve a abrir solo**,
  con todas tus canciones y lo demás como estaban. Si algo falla, el aviso dice
  qué pasó y se puede reintentar; no se instala nada a medias.
- **Más tarde** cierra el aviso. Vuelve a avisar la próxima vez que se mire (como
  mucho, mañana).
- **Saltar esta versión** no avisa más por esa versión. Cuando salga una más
  nueva, avisa de nuevo.

**Nunca interrumpe mientras proyectás.** Con la salida prendida no se abre
ninguna ventana: aparece un botón **⬆ Versión nueva** arriba a la derecha, en la
fila del menú, y al tocarlo se abre el aviso. El botón queda hasta que
actualices o saltes esa versión. Si actualizás con la salida prendida, antes te
pregunta, porque la proyección se va a cerrar.

En el menú **Ayuda**:

- **Buscar actualizaciones…** busca en el momento, aunque ya se haya buscado hoy
  y aunque hayas saltado esa versión. Si no hay nada nuevo, dice «Tenés la última
  versión».
- **Buscar actualizaciones al abrir** (con tilde de entrada) apaga la búsqueda
  automática. Podés seguir buscando a mano.

En **Ajustes → Actualizaciones** está también la cuenta anónima de uso y, si
querés, el **nombre de tu iglesia**. Es el mismo nombre que el de **Ayuda →
Enviar comentarios**: escribirlo en un lugar lo completa en el otro (en la
ventana de comentarios, se guarda al enviar). Si apagás la cuenta, el nombre se
borra de los dos.

Antes de cada actualización queda una copia de la biblioteca en
`%APPDATA%\EcclesiaCast\respaldos` (se guardan las tres últimas), por si la
versión nueva no te gusta y querés volver: se restaura desde **Archivo →
Restaurar desde una copia…**.

## 16. EcclesiaCast en Mac (beta)

Hace falta una Mac con **chip Apple** (M1 o más nuevo) y **macOS 15 o más
nuevo**. La versión de Mac funciona sin internet, como la de Windows, pero está
en **beta**: probala con tiempo antes de usarla en una reunión.

### Instalar y abrir

1. Bajá el `.dmg` de [ecclesiacast.org](https://ecclesiacast.org/) o de la
   [página de versiones](https://github.com/EcclesiaCast/EcclesiaCast/releases).
2. Arrastrá **EcclesiaCast** a **Aplicaciones** y abrilo desde ahí (no desde la
   ventana del `.dmg`: desde ahí no se puede actualizar).
3. La primera vez la Mac no lo quiere abrir porque no está firmado por Apple:
   **Configuración del Sistema → Privacidad y seguridad → Abrir igualmente**.

El paso a paso, con qué hacer si no se actualiza, está en
[Cómo abrirlo en Mac](https://ecclesiacast.org/mac.html).

La Mac puede preguntar dos cosas más: si permitís **conexiones entrantes** (hace
falta para el control desde el celular y la salida para OBS o vMix) y si
EcclesiaCast puede leer **Documentos, Escritorio o Descargas** (por ejemplo, al
traer canciones de ProPresenter). En los dos casos, **Permitir**.

### Conectar el proyector

Conectalo, y en **Configuración del Sistema → Pantallas** usalo como pantalla
**aparte**, no en espejo. Después elegilo arriba a la derecha, en **Salida**.

### Teclas

Donde esta guía dice **Ctrl**, en la Mac es **⌘** (Cmd).

| En Mac | Qué hace |
|---|---|
| **⌘1 a ⌘4** | Black, Clear, Logo y quitar el fondo. F1 a F4 también sirven (en una notebook, con **fn**) |
| **⌘K** | Buscar en todo |
| **⇧⌘Z** | Rehacer |
| **⌘G** y **⇧⌘G** | Siguiente y anterior al buscar en la letra |
| **⌘ + borrar** | Quitar (lo que en Windows es **Supr**; también **fn + borrar**) |
| **⌘,** | Ajustes |
| **⌘Q** | Salir (pregunta antes si estás proyectando) |

En **Ajustes → Atajos** se puede elegir **F5 a F9**, **F12** o **⌘** (con o sin
**⇧**) y una letra o un número. Las que ya usa macOS no se pueden. Si en la PC
elegiste una que la Mac usa para otra cosa, al lado dice «no en Mac»: elegí otra.

El menú está arriba de la pantalla, como en cualquier programa de Mac. Cerrar la
ventana principal cierra el programa.

### Qué todavía no tiene

La versión de Mac todavía no hace todo lo que hace la de Windows. La lista, al
día con la versión que tenés, está en el programa: **Ayuda → Qué falta en Mac**.

Lo que conviene saber antes de una reunión: **no abre PowerPoint** (exportá la
presentación a PDF y cargá el PDF) y **YouTube se descarga** y se pasa desde la
Mac, no se reproduce directo.

Las bibliotecas libres que usa y sus licencias están en **Ayuda → Acerca de
EcclesiaCast → Licencias de terceros**.

### Copias de seguridad entre Windows y Mac

Una copia guardada en la Mac se puede restaurar en Windows, y una hecha en
Windows se restaura en la Mac. Para pasar tu biblioteca de la PC a la Mac:

1. En la PC, **💾 → Guardar una copia de la biblioteca…** y marcá los archivos
   que querés llevar (cada pestaña de medios, los logos, la música y los fondos
   de los temas). Guardá el `.ecbackup` en un pendrive.
2. En la Mac, **💾 → Restaurar desde una copia…** y elegí ese archivo. Te dice qué
   trae y, como en Windows, elegís si **sumarlo** a lo que ya tenés o **reemplazar
   todo**, qué traer y qué hacer con lo repetido.

Los archivos que viajaron en la copia quedan en la carpeta `medios`, al lado de
la biblioteca, y cada medio ya los usa desde ahí. Si dejaste alguno afuera,
copiá esa carpeta a la Mac y usá **Buscar archivos que faltan…**.

También sirve el archivo `ecclesiacast.db` solo (de
`%APPDATA%\EcclesiaCast`, con el programa cerrado), pero sin los archivos.

## Dónde quedan tus datos

Todo (canciones, Biblias, temas, medios y playlists) vive en un solo archivo:

```
%APPDATA%\EcclesiaCast\ecclesiacast.db
```

**Copiar ese archivo es tu backup.** Los logs, por si algo falla, están en
`%APPDATA%\EcclesiaCast\logs\`.

Las copias livianas de los videos pesados están aparte, en
`%LOCALAPPDATA%\EcclesiaCast\copias-livianas\`. No hace falta respaldarlas:
si borrás esa carpeta, el programa vuelve a usar los originales y las rehace
solo. Si cambiás un video original (por ejemplo, lo volvés a exportar), su
copia vieja se descarta y se hace una nueva.

**En Mac** la base y los logs están en
`~/Library/Application Support/EcclesiaCast` (en el Finder: **Ir → Ir a la
carpeta**, ⇧⌘G, y pegá esa dirección), los videos bajados en
`Películas/EcclesiaCast`, los audios guardados en `Música/EcclesiaCast` y las
copias livianas en `~/Library/Caches/EcclesiaCast`.
