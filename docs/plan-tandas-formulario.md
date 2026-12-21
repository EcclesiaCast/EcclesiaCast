# Tandas: pedidos de Alexis y del formulario (30/11/2026)

Orden aprobado por Alexis. Una tanda por sesión. Los códigos **F** son los pedidos y fallas del
formulario de comentarios.

**Instalador de prueba `1.6.0-prueba.1`** (30/11): tandas 1 a 6 juntas, revisadas entre sí sin
choques; compila y pasan las 1780 pruebas. Queda en `dist\`, no se publicó.

**Instalador de prueba `1.6.0-prueba.2`** (1/12): tandas 7 a 10; compila y pasan las 1851
pruebas. Queda en `dist\`, no se publicó. Qué probar: `docs/pruebas-1.6.0-prueba.md`.

**Instalador de prueba `1.6.0-prueba.3`** (2/12): lo mismo que la prueba.2 más el **himnario
«Himnos y Cánticos del Evangelio»** en «Buscar en internet» (por número o nombre; pedido del
formulario); compila y pasan las 1859 pruebas. Queda en `dist\`, no se publicó. Qué probar:
`docs/pruebas-1.6.0-prueba.md`, sección 0.

**Instalador de prueba `1.6.0-prueba.4`** (2/12): la prueba.3 más cuatro sesiones fusionadas: ver la
transmisión (pestaña TRANSMISIÓN y Multivista vacías, botón ⧉), Biblia en lectura y panel (número
cortado, 2:1 tras «SIGUIENTE», flechas ↑↓, libros con colores, ocultar grillas, el centro sigue a la
pestaña), relleno del escenario y acción al llegar a cero de la cuenta regresiva, y «Himno»/«Coro» más
aviso al importar en el buscador de internet; compila y pasan las 1908 pruebas (más 3 de WPF sin
ventana). Queda en `dist\`, no se publicó. Qué probar: `docs/pruebas-1.6.0-prueba.md`, sección 0.

**Instalador de prueba `1.6.0-prueba.5`** (2/12): la prueba.4 (probada el 2/12) más lo que Alexis marcó
en ella: al ocultar la grilla quedan los capítulos (sólo se van los versículos), la cuenta regresiva y la
letra ya no se pisan, y la cuenta tiene su pestaña abajo a la derecha. Compila y pasan las 1912 pruebas
(más 3 de WPF sin ventana). Queda en `dist\`, no se publicó. Qué probar:
`docs/pruebas-1.6.0-prueba.md`, sección 0. **Probada por Alexis el 2/12: todo bien** (capítulos,
cuenta regresiva y letra, la pestaña nueva y la importación de `.pptx` y `.ppt`).

**Instalador de prueba `1.6.0-prueba.6`** (2/12): la prueba.5 más un botón en la pestaña «Cuenta
regresiva» que abre la ventana completa, y la barra de arriba achicable (a prueba). Compila y pasan las
1912 pruebas (más 3 de WPF sin ventana). Queda en `dist\`, no se publicó. Qué probar:
`docs/pruebas-1.6.0-prueba.md`, sección 0. **Probada por Alexis el 2/12: perfecta.** Con eso se publica la
**1.6.0** (2/12).

## Tanda 1: Biblia sin proyectar y correo en comentarios

**Programada el 30/11** (compila y pasan las pruebas). Probada por Alexis el 30/11 con el instalador `1.6.0-prueba.1`: todo bien.

- [x] **Cambiar de capítulo sin proyectar.** Hacer clic en la tarjeta «Anterior» o «Siguiente» sólo
      muestra el capítulo; el operador elige qué versículo proyectar. Hoy lo pone en vivo
      (`MainViewModel.Projection.cs`, `JumpTarget`). Las flechas, con un versículo en vivo, siguen
      pasando de capítulo sin cortarse.
- [x] **Pedir el correo.** Al enviar un comentario sin correo, avisar que con el correo se puede
      contestar, con «Agregar correo» y «Enviar sin correo». Sigue siendo opcional, se pregunta una
      vez por envío y no se borra lo escrito.

## Tanda 2: placas de nombre

**Programada el 30/11** (compila y pasan las pruebas). Probada por Alexis el 30/11 con el instalador `1.6.0-prueba.1`: todo bien.

- [x] La placa no tapa la Biblia ni las canciones: es una cosa o la otra, en cada salida donde se
      vea (una placa sólo para la transmisión no cambia el proyector). Cuando la placa se va, vuelve
      el versículo o la letra. Reemplaza lo decidido el 19/11.
- [x] El orden no cambia con el uso: se ordenan a gusto y las nuevas entran arriba.
- [x] Doble clic muestra la placa sin cargarla en los campos (un solo clic tampoco). Un lápiz para
      editar.
- [x] Botón para limpiar lo escrito, sin borrar la guardada.
- [x] Elegir a la vista, para una placa o para todas, que salgan sólo en la transmisión (estaba
      en «✏ Diseñar…», por estilo).
- [x] Clear, Black y Logo sacan la placa, con su animación de salida, de todos lados. Después se
      puede mostrar otra encima de Black, Clear o Logo. En ese caso queda lo que diga el botón.

Decidido por Alexis al programarla (30/11):

- Proyectar otra diapositiva (clic o flechas) saca la placa.
- Son dos casillas («Esta placa sólo en la transmisión» y «Todas sólo en la transmisión»). Se sacó
  «Dónde se ve» de «✏ Diseñar…» y no hay más «sólo en el proyector».
- ~~El texto rápido se esconde igual que la letra.~~ Cambiado el 21/12 (pedido de Keldir Hernández):
  el texto rápido es la excepción. Queda en pantalla con la placa, en el lugar de arriba de ella, y
  proyectarlo ya no saca la placa. Canciones y Biblia siguen igual.

Resuelto por Claude, a confirmar en la prueba:

- El avance de «Seguir la canción» también saca la placa. (El texto rápido ya no: ver arriba, 21/12.)
- La dejan: un cambio de tema (sólo redibuja lo que está), y las imágenes, los videos y las páginas
  de una presentación (no tienen letra que tapar).

Para la tanda 3: la letra se esconde en cada dirección que dibuja la placa (`/salida` y
`/salida/anuncios`). Quien arme OBS por capas con `/salida/biblia` y `/salida/anuncios` va a ver las
dos cosas juntas hasta que se resuelva con `/salida/placas`: decidir ahí si las capas de Biblia y
canciones también se esconden.

## Tanda 3: transmisión (OBS y vMix)

**Programada el 30/11** (compila y pasan las pruebas; la página de OBS se probó con estados de
ejemplo en Edge sin ventana, sin abrir el programa). Probada por Alexis el 30/11 con el instalador `1.6.0-prueba.1`: todo bien.

- [x] **La dirección con todo (`/salida`) no muestra imágenes ni videos.** En
      `MainViewModel.Remote.cs`, `Media` sólo se manda al canal de anuncios. La guía dice que
      muestra todo junto. (Visto en el código; falta reproducirlo.)
- [x] Dirección nueva **`/salida/placas`**. `/salida/anuncios` se queda, sin las placas.
- [x] Marcar qué carpetas de medios salen en los anuncios de OBS.
- [x] Casilla «sale en anuncios de OBS» para el texto rápido, el aviso al pie y la cuenta
      regresiva, cada uno por separado.
- [x] Transiciones configurables en la transmisión, distintas de las del proyector.

Decidido por Alexis al programarla (30/11):

- Las casillas empiezan **todas destildadas** (texto rápido, aviso, cuenta regresiva y carpetas),
  y el tilde se tiene que ver fácil. Lo destildado tampoco sale en `/salida`. Reemplaza la
  propuesta anterior. A quien ya transmite le cambia: está avisado en el CHANGELOG.
- Con una placa, `/salida/biblia` y `/salida/canciones` esconden la letra.
- Las transiciones llevan tiempos de fundido y tipo (fundido, subir o deslizar).

Resuelto por Claude, a confirmar en la prueba:

- ~~El texto rápido de `/salida/anuncios` también se esconde bajo la placa; sus imágenes, no.~~
  Desde el 21/12 el texto rápido no se esconde: en las direcciones que dibujan la placa se acomoda
  arriba de ella.
- El tipo se elige sólo para la letra. Imágenes y videos, y aviso con cuenta, sólo se funden.
- Mientras no se cambien las transiciones, la transmisión se ve como antes.
- Con una imagen o un video solo en pantalla, la transmisión ya no deja la letra tapada.
- Un fondo que queda solo después de Clear sale en la transmisión sólo si su carpeta está
  tildada.


## Tanda 4: reportes y fallas

**Programada el 30/11** salvo F23 (compila y pasan las pruebas; la lectura de la computadora y la
anotación de errores se probaron en esta PC con un banco sin ventanas). Se tilda cuando Alexis la
pruebe.

- [x] **F36.** El resumen de uso guardaba sólo la primera línea del error: sumar el tipo de error y
      dónde ocurrió, sin datos personales.
- [x] **F35.** El resumen sólo tomaba `[ERR]`, así que los fatales (`[FTL]`) no viajaban.
      Incluirlos y avisar si la vez anterior se cerró mal.
- [x] **F33 y F34.** Sumar al resumen procesador, memoria, placa de video y pantallas.
- [ ] **F23. Pendiente:** control remoto en iPhone. Alexis cree que no estaban en la misma red; al
      30/11 todavía no lo había probado. Según salga, mostrar en la ventana del celular qué revisar.

Resuelto por Claude, a confirmar en la prueba:

- El resumen ya no copia líneas del registro (algunas nombraban archivos o canciones). Los errores
  se anotan aparte, en `logs\errores-resumen.jsonl`: la frase fija del código, con los huecos sin
  llenar (`{Path}`, `{Title}`; sólo se completan números y sí/no), el tipo, las causas y los
  métodos. El mensaje de la excepción no va. `RecentErrors.cs` se borró.
- Un error repetido ocupa un lugar y dice cuántas veces. Van los 5 últimos y siempre el último
  fatal. Cada uno lleva fecha y versión.
- Los errores que quedaron en el registro con versiones anteriores no viajan: la lista empieza
  vacía al actualizar.
- «La vez anterior se cerró mal» también queda anotado en el registro. Una caída del motor de
  video puede no dejar error fatal: ahí sólo queda este aviso.
- Se actualizaron `docs/privacidad.md` (no tenía la fila de comentarios) y
  `sitio/privacidad.html`.

## Tanda 5: Biblia

**Programada el 30/11** (compila y pasan las pruebas; sin abrir el programa, así que no se vio
nada en pantalla). Probada por Alexis el 30/11 con el instalador `1.6.0-prueba.1`: todo bien.

- [x] **F22.** Tres animaciones por separado: entrada del primer versículo, entre versículos y
      salida.
- [x] **F21.** Ver antes de proyectar, como opción que se prende. Al prenderla, si el PREVIEW de la
      derecha está escondido, preguntar si quiere mostrarlo.

Decidido por Alexis al programarla (30/11):

- Las tres animaciones van en **todos los temas**, de Biblia y de canciones.
- Con «Ver antes de proyectar», se proyecta con **doble clic o Enter**. Las flechas, con una
  diapositiva en vivo, siguen cambiando lo proyectado.
- Vale para **todas las diapositivas**: versículos, canciones y páginas de presentaciones.
- Al mostrar el PREVIEW escondido, se **separan LIVE y PREVIEW** en dos recuadros.

Resuelto por Claude, a confirmar en la prueba:

- «Entrada» es cuando no había letra en pantalla (también al volver de Clear, Black o Logo, y
  después de una diapositiva en blanco). Otro pasaje u otra canción con letra en pantalla cuenta
  como cambio. De la Biblia a una canción, o al revés: salida de uno y entrada del otro.
- Black sigue con su propio tiempo. Los temas guardados arrancan con las tres iguales a la que
  tenían. La leyenda (la cita) sigue apareciendo y desapareciendo de golpe, como antes.
- La casilla está al pie de las diapositivas y en el menú Proyección.
- No esperan confirmación: el doble clic de la lista de canciones, la playlist, el historial y los
  resultados de la Biblia, el Enter de los buscadores, el celular y «Seguir la canción». En la
  barra de medios, sólo las páginas de presentaciones esperan; los fondos y anuncios no.
- En una grilla nueva sin nada en vivo, → proyecta la marcada (como antes con el versículo
  buscado).
- El PREVIEW no adelanta el fondo propio de la canción o de la Biblia.

## Tanda 6: canciones

**F18 programado el 30/11** (compila y pasan las pruebas; la lectura se probó en esta PC, con un
banco sin ventanas, sobre un `.pptx` hecho con PowerPoint. No se pudo fabricar un `.ppt` de verdad
y no se vio nada en pantalla). Probado por Alexis el 30/11: bien.

- [x] **F18.** Importar canciones desde PowerPoint, varios archivos a la vez. Avisar que cada
      presentación es una canción y cada diapositiva un párrafo. Al elegir, mostrar la lista de
      canciones, con un ojito para ver cómo quedó cada una y elegir cuáles importar.
- [x] **F16.** Himnarios: espera un ejemplo. Se le pidió por correo a quien lo reclamó (borrador
      del 30/11, lo envía Alexis). El pedido del 28/11 (PDF con MP3) no dejó correo.

Resuelto por Claude en F18, a confirmar en la prueba:

- Es una cuarta opción de «Traer canciones», con entrada propia en el menú Canciones y en
  ➕ Agregar. La ventana pasó a llamarse «Traer canciones».
- El nombre del archivo es el título; «Título - Artista» separa el artista, salvo que antes del
  guion haya sólo un número.
- Entran todas las diapositivas con texto, también una portada con el título (se borra después en
  el editor). Se saltean las ocultas, las vacías, el pie de página, la fecha y el número.
- Las líneas en blanco dentro de una diapositiva se sacan, para que siga siendo un párrafo. Una
  línea `[Coro]` nombra esa diapositiva y las siguientes, como en el editor.
- El 👁 sólo muestra: para corregir la letra hay que importar y usar el editor.
- Las presentaciones sin letra o que no se pueden leer quedan en la lista, con el motivo.
- `.ppt` y `.pps` se convierten con el PowerPoint instalado. De paso: traer un PDF o PowerPoint
  como medio ya no cierra un PowerPoint que estuviera abierto.

## Pedidos de la prueba del 30/11 (sin programar)

Salieron al probar `1.6.0-prueba.1`. Orden propuesto, a aprobar por Alexis.

### Tanda 7: ver y ajustar la transmisión

**Programada el 30/11** (compila y pasan las 1783 pruebas; sin abrir el programa. La página de OBS
se probó en esta PC con un servidor de ejemplo: el encuadre con capturas de Edge sin ventana, y las
transiciones en el navegador integrado). Se tilda cuando Alexis la pruebe.

- [x] **Ver lo que sale en OBS.** Pestaña **TRANSMISIÓN** al lado de LIVE, PREVIEW y ESCENARIO que
      muestra `/salida` tal cual (la misma página que ve OBS). LIVE sigue siendo el proyector.
- [x] **La foto se ve distinta en OBS que en el proyector.** A la página ahora le llegan el zoom,
      el desplazamiento y el tamaño fijo de las Propiedades del medio, y los aplica con las mismas
      cuentas que el proyector (`MediaFraming` / `FillFraming`).
- [x] **Transiciones dentro de «Estilos de la transmisión».** Debajo de Biblia, Canciones y
      Anuncios, dos pestañas: Formato (lo que había) y Transiciones, con plantillas listas y
      entrada, cambio y salida por separado. Se borró la ventana «Transiciones de la transmisión…»
      y su entrada del menú.

Decidido por Alexis al programarla (30/11):

- Cada capa (Biblia, Canciones, Anuncios) tiene sus transiciones. En `/salida` se usan las de lo
  que está en pantalla.
- Imágenes, videos, aviso al pie y cuenta regresiva siguen con un solo tiempo de fundido (en la
  pestaña de Anuncios). Sólo la letra lleva entrada, cambio y salida con tipo.
- La pestaña TRANSMISIÓN prende sola la salida para OBS si estaba apagada, y queda prendida.
- Con los recuadros separados, TRANSMISIÓN es un tercer botón del PREVIEW: Siguiente · Escenario ·
  Transmisión.

Resuelto por Claude, a confirmar en la prueba:

- **Lo ya configurado no se pierde:** lo que se guardó en la ventana de la tanda 3 pasa a las tres
  capas (su efecto y tiempo a la entrada y al cambio; la salida, fundido con el mismo tiempo, que es
  lo que hacía). Se guarda en el mismo ajuste, con el formato nuevo.
- Movimientos: fundido, subir (entra desde abajo, sale hacia arriba), deslizar (entra desde la
  izquierda, sale hacia la derecha), acercar (se acomoda desde un poco más grande) y corte.
- Plantillas: Ágil (la de fábrica), Suave, Elegante, Ascenso, Noticiero, Cine y Al corte. Un clic
  las pone y las muestra en la vista previa; «▶ Ver cómo queda» repite la entrada, el cambio y la
  salida. «Volver a los de fábrica» vuelve lo que esté abierto (formato o transiciones).
- En `/salida`, pasar de una canción a la Biblia (o al revés) es la salida de una capa y la entrada
  de la otra, como en los temas. El cambio: el texto anterior se va con el mismo movimiento con el
  que llega el nuevo.
- El texto rápido y lo que no es Biblia ni canción usan las transiciones de Anuncios.
- La pestaña TRANSMISIÓN muestra la página sobre el oscuro del recuadro (como OBS la pone sobre la
  cámara), a 960×540 achicada al recuadro, sin poder tocarla. Mientras no se ve, queda en una página
  vacía: no consulta a la computadora ni reproduce videos. Recuerda si estaba elegida en el PREVIEW
  separado. Si se apaga el control remoto con ella abierta, queda en blanco hasta volver a elegirla.
- Con cuatro pestañas, la fila pasa a la línea de abajo si el panel es angosto.
- Encuadre: con tamaño fijo, sólo «Rellenar» recorta a la caja (en «Ajustar» y «Estirar» el zoom
  puede pasarse de la caja, como en el proyector). Lo que queda fuera de la caja sigue
  transparente en OBS, no del color de relleno; un medio que rellena con **otro** medio tampoco lo
  lleva a OBS.

### Tanda 8: cuenta regresiva

**Programada el 30/11** (compila y pasan las 1798 pruebas; sin abrir el programa. La ventana y la
cuenta en el proyector se dibujaron con un banco sin ventanas; la página de OBS sólo se revisó que
el código se lea bien, no se vio en un navegador). Se tilda cuando Alexis la pruebe.

- [x] Elegir dónde sale: sólo OBS, sólo la pantalla principal, o las dos.
- [x] Fondo elegible (o dejar el logo) y estilos listos, como el resto.
- [x] Abajo a la derecha: los controles de la cuenta en el programa.
- [x] Pausar y sumar segundos mientras corre.

Decidido por Alexis al programarla (30/11):

- «Abajo a la derecha» son **los controles en el programa**: una barrita abajo a la derecha
  mientras corre, con lo que falta, pausar, sumar tiempo y detener. En pantalla la cuenta sigue
  grande en el centro.
- Fondo: **el que esté puesto, el logo o uno de la biblioteca** (con miniatura), y se recuerda.
- En OBS, el fondo es **elegible** con una casilla («En la transmisión, también con el fondo»);
  destildada, va transparente sobre la cámara.
- Estilos: **estilos listos con vista previa, más letra y color** del texto y del número.

Resuelto por Claude, a confirmar en la prueba:

- La casilla 📡 de la cuenta sólo estaba en su ventana: «Dónde sale» la reemplaza y guarda lo mismo
  (`broadcast.include.countdown`), así que la tanda 3 sigue igual para quien la tenía tildada. Vale
  al proyectar, ya no apenas se toca. Sin elegir nada, queda en la pantalla y en OBS sólo si la
  casilla estaba tildada (como antes).
- «Sólo en la transmisión»: el proyector y la copia del proyector en el escenario no la muestran, y
  el escenario sigue con la letra; el recuadro «Cuenta regresiva» del escenario la muestra igual.
- Seis estilos: Clásico (el de siempre), Grande, Elegante, Moderno (con recuadro oscuro), Neón y
  Sobrio. En OBS el número conserva su tamaño de antes (más chico que en el proyector) y el estilo
  le cambia la letra, el color, el brillo, el recuadro y el tamaño relativo.
- El fondo «el logo» pone el estado Logo (como el botón). «Uno de la biblioteca» lo pone de fondo
  como cualquier fondo, y al detener la cuenta queda puesto. «El que esté puesto» no toca nada. En
  OBS, «con el fondo» manda el archivo elegido, el del logo o el fondo puesto (si es una imagen o
  un video que el navegador puede mostrar).
- La barrita: ⏸ Pausar / ▶ Seguir, −10 s, +10 s, +30 s, +1 min, ⚙ (abre la ventana) y ✕. Sumar
  tiempo funciona también en pausa; si ya había llegado a cero, vuelve a contar desde ese tiempo.
  Restar nunca baja de cero. Al pasar el mouse sobre el número dice dónde sale.
- En la ventana, con una cuenta corriendo, **«Cambiar sin reiniciar»** le cambia el texto, el
  estilo, el fondo y el lugar sin tocar el tiempo (o la pausa). «Proyectar» arranca una nueva.
- Pausar, sumar o cambiar el estilo no la hace aparecer de nuevo con fundido: cambia en el lugar.

### Tanda 9: varios

**Programada el 1/12** (compila y pasan las 1805 pruebas; sin abrir el programa, así que nada de
esto se vio en pantalla: ni el PREVIEW con el fondo elegido, ni los divisores, ni OBS. Lo de OBS se
revisó leyendo el código). Se tilda cuando Alexis la pruebe.

- [x] **Texto rápido sobre una imagen o un video de primer plano:** hoy no se ve. Mientras está
      el texto rápido, el fondo pasa a negro; al sacarlo vuelve el medio.
- [x] **«Ver antes de proyectar» también para los medios:** elegir un fondo lo muestra en PREVIEW
      con la diapositiva marcada, para ver cómo queda una canción con ese fondo antes de ponerlo.
- [x] **Nombre de la iglesia en un solo lugar:** el de «Enviar comentarios» y el de Ajustes →
      Actualización son el mismo; escribirlo en uno lo completa en el otro.
- [x] **Paneles de la derecha con altura ajustable** (LIVE/PREVIEW y las pestañas de abajo), y que
      se recuerde.

Decidido por Alexis al programarla (1/12):

- El texto rápido sobre un medio de primer plano deja el fondo **negro**; al sacarlo **vuelve el
  medio**. Revisar cómo queda en OBS.
- Los medios esperan en PREVIEW **sólo con «Ver antes de proyectar» prendido**; apagado, un clic
  los pone como siempre.
- Se ponen con **doble clic o Enter**, y proyectar la diapositiva marcada **también lleva el fondo**.
- Los de **primer plano también esperan en PREVIEW**, solos (sin la letra), y doble clic los pone.
- Las alturas de los paneles **se recuerdan**.

Resuelto por Claude, a confirmar en la prueba:

- **Texto rápido:** «sacarlo» es **Clear (F2)** (también desde el celular). Si después de eso se
  vuelve a apretar F2, el texto vuelve y el medio se aparta otra vez. Proyectar una canción o un
  versículo, poner otro medio o F4 olvidan el medio: no vuelve. Black y Logo lo dejan esperando.
- El medio vuelve **desde el principio** (un video arranca de nuevo; una imagen con segundos vuelve
  a contarlos). Sólo vuelven las **imágenes y videos de la biblioteca**: una página web, una ventana
  o YouTube se apartan igual, pero no vuelven (se cortaron al salir). Una página de una
  presentación ya volvía a lo que había antes, como hasta ahora.
- **En OBS:** con el medio apartado, a `/salida` le llega sólo el texto rápido (si su casilla 📡
  está tildada) sobre transparente, igual que el negro del proyector; sin la casilla, no sale nada.
  Al volver el medio, sale como antes (si su pestaña está tildada).
- **Medios en PREVIEW:** esperan las imágenes y los videos. Los PDF y PowerPoint ya esperaban como
  páginas; las páginas web, ventanas y YouTube salen al primer clic (el PREVIEW no los puede
  reproducir). Al elegir uno, el recuadro pasa a PREVIEW (o a «Siguiente» con los recuadros
  separados). Abajo del PREVIEW una franja dice qué espera, con una **✕** para dejarlo sin poner.
  Poner cualquier otro medio, o apagar la opción, lo olvida. Con un fondo esperando, Enter sin
  diapositiva marcada lo pone solo.
- **Nombre de la iglesia:** se guarda en los dos ajustes a la vez. Un nombre escrito antes sólo en
  los comentarios aparece ahora en Ajustes, y **por eso también sale con la cuenta anónima** (si
  está prendida). En la ventana de comentarios se guarda al enviar, como antes. Apagar la cuenta
  borra el nombre de los dos. Ambos campos admiten 60 letras y avisan que es el mismo nombre.
  Se actualizó `docs/privacidad.md`.
- **Alturas:** hay un divisor entre el recuadro (o el de abajo, si están separados) y las
  pestañas, y otro entre LIVE y PREVIEW cuando están separados. Hasta que se arrastra uno, los
  recuadros quedan como siempre (tan altos como la imagen). Con una altura elegida, la imagen crece
  o se achica para entrar, centrada y sin deformarse. Se guardan aparte la altura del recuadro
  único, la del LIVE y la del PREVIEW. Con las pestañas achicadas no hay divisor hacia ellas.
  «Volver al diseño original» las vuelve a automáticas.

### Tanda 10: sugerencias del issue #52 (GitHub, 30/11)

**Programada el 1/12** (compila y pasan las 1851 pruebas; sin abrir el programa, así que nada de
esto se vio en pantalla: ni la lectura de la Biblia, ni la Multivista, ni Ajustes → Atajos, ni los
bordes). Se tilda cuando Alexis la pruebe.

- [x] **Multivista:** ver a la vez la pantalla del público, el escenario y OBS.
- [x] **La Biblia en una sección aparte** («como Holyrics»), porque falta espacio.
- [x] **Atajos de teclado asignables:** a los escenarios y a los temporizadores.
- [x] **Escenario: bordes en cada recuadro**, para separar la diapositiva actual de la siguiente.

Decidido por Alexis al programarla (1/12):

- **Multivista en una ventana aparte** (Ver → Multivista y un botón ⧉ junto a las pestañas), que se
  puede agrandar o llevar a otro monitor y recuerda dónde quedó. No como pestaña del recuadro: ahí
  las tres quedarían muy chicas.
- **Biblia: opción A, una sección en la misma ventana**, tomando de modelo la imagen que mandó
  Alexis: a la izquierda libros, capítulos y versículos; en el centro el capítulo para leer con las
  dos versiones lado a lado; a la derecha lo que está en pantalla. Se descartaron la ventana que se
  separa (en una notebook con proyector no hay dónde ponerla) y sólo ensanchar el panel.
- **Atajos en Ajustes → Atajos**: F5 a F12, o Ctrl (con o sin Shift) y una letra o un número. No
  deja elegir los que ya existen ni Alt (abre los menús), dice con qué choca, y vienen vacíos.
  Andan con la ventana principal adelante, no con otro programa activo.
- **Bordes por recuadro** en el editor del escenario (color y grosor) y «Poner este borde a todos».
  Los escenarios de fábrica traen un borde gris; los guardados no cambian.

Resuelto por Claude, a confirmar en la prueba:

- **Multivista:** el público grande a la izquierda; a la derecha el escenario arriba y la
  transmisión abajo. Sólo para mirar (no se hace clic). La transmisión es la misma página que la
  pestaña TRANSMISIÓN: abrir la ventana prende la salida para OBS si estaba apagada, y al cerrarla
  la página queda en blanco (deja de consultar). Una sola a la vez: pedirla de nuevo la trae
  adelante. Si el monitor donde quedó ya no está, se abre en el medio.
- **Biblia:** viene **prendida** (se apaga con «📖 Lectura ⇄» arriba de los versículos o en Ver →
  «La Biblia en su propia sección», y se recuerda). Con la pestaña Biblia, el panel usa el ancho de
  la grilla de la Biblia (420 de fábrica, ajustable), también en la vista Lista; al volver a
  Canciones recupera el suyo. La lectura usa las mismas diapositivas que las tarjetas: un versículo
  dividido sale en varias filas, y las filas «◀ Anterior / ▶ Siguiente» siguen al principio y al
  final. Con dos versiones se proyectan las dos, como antes (en la imagen había «Proyectar KJV» para
  una sola versión: no se hizo). En la lectura no está el menú de clic derecho de las tarjetas.
  El versículo en el aire se marca en rojo; el marcado en PREVIEW, en azul.
- **Atajos:** las acciones son poner cada escenario (uno por escenario guardado), prender o apagar
  la pantalla de escenario, el cronómetro (arrancar o pausar, a cero), el temporizador (arrancar o
  pausar, siguiente sección, +1 y −1 minuto) y la cuenta regresiva (pausar o seguir, +30 s, +1 min,
  detener). F10 tampoco se deja (abre el menú en Windows), ni Ctrl+C/V/X/A ni Ctrl+Shift+Z. Un
  escenario borrado o renombrado pierde su atajo. Mantener apretada la tecla no repite la acción, y
  mientras se escribe en una página web no andan.
- **Bordes:** el grosor va de 1 a 30 (en el lienzo de 1920×1080), gris #4A5266 de fábrica. En
  Cantantes lo llevan la letra en vivo y la próxima; en Predicador, las notas. Un aviso al pie con
  borde propio deja de mostrar su línea azul de arriba.

## No se hace o queda para después

- **No:** F20 (e-Sword), F24 (varias pantallas: se resuelve con un duplicador de señal), F25 (NDI,
  por ahora), F31 y F32.
- **Después:** F26 (más fondos, sin prioridad), F27 (interfaz, para ver más adelante), F17 (himnos
  con MP3, muy a futuro).
