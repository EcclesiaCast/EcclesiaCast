# Tandas: pedidos de Alexis y del formulario (30/11/2026)

Orden aprobado por Alexis. Una tanda por sesión. Los códigos **F** son los pedidos y fallas del
formulario de comentarios.

**Instalador de prueba `1.6.0-prueba.1`** (30/11): tandas 1 a 6 juntas, revisadas entre sí sin
choques; compila y pasan las 1780 pruebas. Queda en `dist\`, no se publicó.

## Tanda 1: Biblia sin proyectar y correo en comentarios

**Programada el 30/11** (compila y pasan las pruebas). Se tilda cuando Alexis la pruebe.

- [ ] **Cambiar de capítulo sin proyectar.** Hacer clic en la tarjeta «Anterior» o «Siguiente» sólo
      muestra el capítulo; el operador elige qué versículo proyectar. Hoy lo pone en vivo
      (`MainViewModel.Projection.cs`, `JumpTarget`). Las flechas, con un versículo en vivo, siguen
      pasando de capítulo sin cortarse.
- [ ] **Pedir el correo.** Al enviar un comentario sin correo, avisar que con el correo se puede
      contestar, con «Agregar correo» y «Enviar sin correo». Sigue siendo opcional, se pregunta una
      vez por envío y no se borra lo escrito.

## Tanda 2: placas de nombre

**Programada el 30/11** (compila y pasan las pruebas). Se tilda cuando Alexis la pruebe.

- [ ] La placa no tapa la Biblia ni las canciones: es una cosa o la otra, en cada salida donde se
      vea (una placa sólo para la transmisión no cambia el proyector). Cuando la placa se va, vuelve
      el versículo o la letra. Reemplaza lo decidido el 19/11.
- [ ] El orden no cambia con el uso: se ordenan a gusto y las nuevas entran arriba.
- [ ] Doble clic muestra la placa sin cargarla en los campos (un solo clic tampoco). Un lápiz para
      editar.
- [ ] Botón para limpiar lo escrito, sin borrar la guardada.
- [ ] Elegir a la vista, para una placa o para todas, que salgan sólo en la transmisión (estaba
      en «✏ Diseñar…», por estilo).
- [ ] Clear, Black y Logo sacan la placa, con su animación de salida, de todos lados. Después se
      puede mostrar otra encima de Black, Clear o Logo. En ese caso queda lo que diga el botón.

Decidido por Alexis al programarla (30/11):

- Proyectar otra diapositiva (clic o flechas) saca la placa.
- Son dos casillas («Esta placa sólo en la transmisión» y «Todas sólo en la transmisión»). Se sacó
  «Dónde se ve» de «✏ Diseñar…» y no hay más «sólo en el proyector».
- El texto rápido se esconde igual que la letra.

Resuelto por Claude, a confirmar en la prueba:

- El texto rápido proyectado y el avance de «Seguir la canción» también sacan la placa.
- La dejan: un cambio de tema (sólo redibuja lo que está), y las imágenes, los videos y las páginas
  de una presentación (no tienen letra que tapar).

Para la tanda 3: la letra se esconde en cada dirección que dibuja la placa (`/salida` y
`/salida/anuncios`). Quien arme OBS por capas con `/salida/biblia` y `/salida/anuncios` va a ver las
dos cosas juntas hasta que se resuelva con `/salida/placas`: decidir ahí si las capas de Biblia y
canciones también se esconden.

## Tanda 3: transmisión (OBS y vMix)

**Programada el 30/11** (compila y pasan las pruebas; la página de OBS se probó con estados de
ejemplo en Edge sin ventana, sin abrir el programa). Se tilda cuando Alexis la pruebe.

- [ ] **La dirección con todo (`/salida`) no muestra imágenes ni videos.** En
      `MainViewModel.Remote.cs`, `Media` sólo se manda al canal de anuncios. La guía dice que
      muestra todo junto. (Visto en el código; falta reproducirlo.)
- [ ] Dirección nueva **`/salida/placas`**. `/salida/anuncios` se queda, sin las placas.
- [ ] Marcar qué carpetas de medios salen en los anuncios de OBS.
- [ ] Casilla «sale en anuncios de OBS» para el texto rápido, el aviso al pie y la cuenta
      regresiva, cada uno por separado.
- [ ] Transiciones configurables en la transmisión, distintas de las del proyector.

Decidido por Alexis al programarla (30/11):

- Las casillas empiezan **todas destildadas** (texto rápido, aviso, cuenta regresiva y carpetas),
  y el tilde se tiene que ver fácil. Lo destildado tampoco sale en `/salida`. Reemplaza la
  propuesta anterior. A quien ya transmite le cambia: está avisado en el CHANGELOG.
- Con una placa, `/salida/biblia` y `/salida/canciones` esconden la letra.
- Las transiciones llevan tiempos de fundido y tipo (fundido, subir o deslizar).

Resuelto por Claude, a confirmar en la prueba:

- El texto rápido de `/salida/anuncios` también se esconde bajo la placa; sus imágenes, no.
- El tipo se elige sólo para la letra. Imágenes y videos, y aviso con cuenta, sólo se funden.
- Mientras no se cambien las transiciones, la transmisión se ve como antes.
- Con una imagen o un video solo en pantalla, la transmisión ya no deja la letra tapada.
- Un fondo que queda solo después de Clear sale en la transmisión sólo si su carpeta está
  tildada.


## Tanda 4: reportes y fallas

**Programada el 30/11** salvo F23 (compila y pasan las pruebas; la lectura de la computadora y la
anotación de errores se probaron en esta PC con un banco sin ventanas). Se tilda cuando Alexis la
pruebe.

- [ ] **F36.** El resumen de uso guardaba sólo la primera línea del error: sumar el tipo de error y
      dónde ocurrió, sin datos personales.
- [ ] **F35.** El resumen sólo tomaba `[ERR]`, así que los fatales (`[FTL]`) no viajaban.
      Incluirlos y avisar si la vez anterior se cerró mal.
- [ ] **F33 y F34.** Sumar al resumen procesador, memoria, placa de video y pantallas.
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
nada en pantalla). Se tilda cuando Alexis la pruebe.

- [ ] **F22.** Tres animaciones por separado: entrada del primer versículo, entre versículos y
      salida.
- [ ] **F21.** Ver antes de proyectar, como opción que se prende. Al prenderla, si el PREVIEW de la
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
y no se vio nada en pantalla). Se tilda cuando Alexis lo pruebe.

- [ ] **F18.** Importar canciones desde PowerPoint, varios archivos a la vez. Avisar que cada
      presentación es una canción y cada diapositiva un párrafo. Al elegir, mostrar la lista de
      canciones, con un ojito para ver cómo quedó cada una y elegir cuáles importar.
- [ ] **F16.** Himnarios: espera un ejemplo. Se le pidió por correo a quien lo reclamó (borrador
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

## No se hace o queda para después

- **No:** F20 (e-Sword), F24 (varias pantallas: se resuelve con un duplicador de señal), F25 (NDI,
  por ahora), F31 y F32.
- **Después:** F26 (más fondos, sin prioridad), F27 (interfaz, para ver más adelante), F17 (himnos
  con MP3, muy a futuro).
