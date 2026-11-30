# Tandas: pedidos de Alexis y del formulario (30/11/2026)

Orden aprobado por Alexis. Una tanda por sesión. Los códigos **F** son los pedidos y fallas del
formulario de comentarios.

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

- [ ] **F36.** El resumen de uso guarda sólo la primera línea del error (`RecentErrors.cs`): sumar
      el tipo de error y dónde ocurrió, sin datos personales.
- [ ] **F35.** El resumen sólo toma `[ERR]`, así que los fatales (`[FTL]`) no viajan. Incluirlos y
      avisar si la vez anterior se cerró mal.
- [ ] **F33 y F34.** Sumar al resumen procesador, memoria, placa de video y pantallas.
- [ ] **F23.** Control remoto en iPhone. Alexis cree que no estaban en la misma red y lo va a
      probar. Según salga, mostrar en la ventana del celular qué revisar.

## Tanda 5: Biblia

- [ ] **F22.** Tres animaciones por separado: entrada del primer versículo, entre versículos y
      salida.
- [ ] **F21.** Ver antes de proyectar, como opción que se prende. Al prenderla, si el PREVIEW de la
      derecha está escondido, preguntar si quiere mostrarlo.

## Tanda 6: canciones

- [ ] **F18.** Importar canciones desde PowerPoint, varios archivos a la vez. Avisar que cada
      presentación es una canción y cada diapositiva un párrafo. Al elegir, mostrar la lista de
      canciones, con un ojito para ver cómo quedó cada una y elegir cuáles importar.
- [ ] **F16.** Himnarios: espera un ejemplo. Se le pidió por correo a quien lo reclamó (borrador
      del 30/11, lo envía Alexis). El pedido del 28/11 (PDF con MP3) no dejó correo.

## No se hace o queda para después

- **No:** F20 (e-Sword), F24 (varias pantallas: se resuelve con un duplicador de señal), F25 (NDI,
  por ahora), F31 y F32.
- **Después:** F26 (más fondos, sin prioridad), F27 (interfaz, para ver más adelante), F17 (himnos
  con MP3, muy a futuro).
