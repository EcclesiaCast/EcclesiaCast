# Pendientes

Lista única de lo que falta. Si algo no está acá, no está anotado en ningún
lado. Al cerrar un punto, borralo y anotalo en el [CHANGELOG](../CHANGELOG.md).

Hay cuatro tipos de cosas, cada una en su sección:

1. **Para probar**: ya está programado; falta que Alexis lo pruebe con el
   programa abierto, porque desde acá no se pudo.
2. **Después de publicar la v1.0.0**: comprobar la versión publicada,
   la firma digital y la página web.
3. **Para hacer después de la 1.0**: cambios que todavía hay que programar.
4. **Para versiones futuras**: ideas que quedan para más adelante.

## 1. Para probar (lo prueba Alexis)

Una sola lista numerada con **todo lo que todavía no probaste o de lo que no diste tu opinión**,
sea de la versión que sea. Va primero lo más nuevo (lo de la 1.6.0), después lo de versiones
anteriores. Cuando pruebes algo, decile a Claude el número («el 7 anduvo, el 12 falla así…») y
pasa a [pendientes-hecho.md](pendientes-hecho.md).

### Falta probar

Nada. La **1.6.1** se probó con los instaladores `1.6.1-prueba.1` a `.14` y se publicó el
11/12/2026. La **1.6.2** (sólo el instalador con la página de privacidad y la casilla del conteo)
se probó con `1.6.2-prueba.1` y se publicó el mismo día.

### Al publicar la 1.5.0 (no es para probar antes)

- **Contador de uso.**
  1. Subir el `worker.js` nuevo y borrar lo contado (pasos en `servicios/api/LEEME.md`, «Empezar
     de cero»).
  2. Con la 1.5.0 **instalada**, proyectar algo: a los minutos tiene que aparecer en el resumen.
     Un instalador de prueba (`1.5.0-prueba.N`) no aparece.
- (Hecho al publicar) La página `sitio/cargar-canciones.html` ya dice «➕ Agregar».

### Ya probado

Está en [pendientes-hecho.md](pendientes-hecho.md).

## 2. Después de publicar la v1.0.0

**La 1.0.0 salió el 21/10/2026** como versión estable, sin firma:
<https://github.com/EcclesiaCast/EcclesiaCast/releases/tag/v1.0.0>. Además se
armó en esta PC el instalador con Biblias (el último:
`dist\EcclesiaCast-1.0.1-con-biblias-setup.exe`, de la 1.0.1), que lleva
adentro el paquete `Biblias.ecbiblias` del Escritorio (del 16/10), **sólo para
las computadoras de la iglesia**: no se sube a ningún lado. Para armarlo de
nuevo (con otro paquete o con otra versión), después de `dotnet publish`:
`iscc /DAppVersion=<versión> /DPaqueteBiblias="<ruta del .ecbiblias>" installer\EcclesiaCast.iss`.

- Para las próximas versiones: el flujo de publicación toma las notas de la
  sección `## [<versión>]` del `CHANGELOG.md` (por ejemplo `## [1.0.1] - fecha`)
  y, si no la hay, de `## [Sin publicar]`.
- [ ] **Firma digital del instalador.** Hoy Windows muestra «Editor
      desconocido» y hay que darle a «Más información → Ejecutar de todas
      formas».

      **Estado (15/10/2026): SignPath Foundation rechazó la solicitud.** No
      dijeron nada contra el programa: piden que el proyecto ya tenga
      «visibilidad pública» (estrellas, bifurcaciones, colaboradores, notas de
      prensa, menciones en Reddit, YouTube o Stack Overflow, respaldo de una
      institución) y hoy el repositorio tiene 0 estrellas y 5 descargas. Se
      puede **volver a pedir** cuando haya más. El README ya no dice que el
      instalador está firmado: explica cómo instalarlo igual.

      El flujo de GitHub que firma el programa y el instalador **queda armado y
      apagado** (no hace nada sin las claves), por si algún día se consigue un
      certificado, sea el que sea.

      Opciones que quedan (averiguadas el 15/10/2026):
      1. **Seguir sin firmar y juntar visibilidad** (costo 0). La 1.0 sale sin
         firma, con las instrucciones del README. Para volver a pedir a SignPath:
         un video corto mostrando el programa, contarlo en comunidades de iglesias y
         de tecnología para iglesias, y que otras iglesias lo usen y lo
         marquen con estrella. Nada de estrellas compradas: lo notan.
      2. **Certificado propio de Certum, en la nube** (SimplySign): desde unos
         49 € según su tienda, a **tu nombre** (Windows mostraría tu nombre como
         editor), con un plazo más corto desde marzo de 2026 que hay que mirar
         antes de comprar. Windows igual puede avisar al principio, hasta que el
         programa junta «reputación». Habría que averiguar cómo firmar desde
         GitHub (lo más probable es firmar en tu PC al armar el instalador).
      3. **SignPath con suscripción paga**
         (<https://docs.signpath.io/change-subscription>): no hay precios
         públicos que se vean (los planes dependen de cuántos proyectos), hay que
         pedir cotización, y falta confirmar si el certificado viene incluido o
         hay que comprarlo aparte.
      4. **Azure Artifact Signing** (Microsoft): **no sirve**, sólo da firma a
         personas de Estados Unidos y Canadá y a organizaciones de EE.UU., Canadá,
         la Unión Europea y el Reino Unido.
      5. Sin averiguar: distribuir por la Microsoft Store (Microsoft firma el
         paquete), que cambiaría cómo se instala y se actualiza el programa.

      **Decidido (15/10/2026): la opción 1.** La 1.0 sale sin firma y se junta
      visibilidad (ver «Página web y visibilidad», abajo). La Microsoft Store
      (opción 5) queda como proyecto para después.
- [ ] **Página web y visibilidad** (decidido el 15/10/2026: se sigue sin firma y
      se junta visibilidad). Una página en GitHub Pages que muestre el programa
      (gratis): el encargo completo está en
      [sitio-web-encargo.md](sitio-web-encargo.md). **Estado (15/10/2026):
      publicada en <https://ecclesiacast.org/>, con logo
      nuevo, capturas y un video de 40 segundos; el flujo `pages` la vuelve a
      publicar con cada cambio en `sitio/` y después de cada versión.** **Las capturas reales del aviso de
      Windows («Ejecutar de todas formas») ya están en la página (30/10/2026).**
      Es sólo para la página, no tiene que ver con la firma (para la firma lo
      que falta es visibilidad). Después: un video de
      demostración, contarlo en comunidades de iglesias y que otras iglesias lo
      usen y lo marquen con estrella. Volver a pedir la firma a SignPath cuando
      haya señales.

## Pedidos de permiso para Biblias con derechos (enviados el 15/10/2026)

Alexis pidió permiso para ofrecer estas versiones dentro del programa. Hasta
que haya un sí por escrito, no se incluyen ni se ofrecen para bajar.

**8/11/2026, a la mañana:** Alexis contó que contestaron todas que no. **El
mismo día, más tarde,** dijo que le permitieron ofrecerlas **para bajar desde el
programa, sólo para quien las use**, y que los correos están en una PC de la
iglesia. Hecho: Biblia → **📥 Biblias** → «Bajar Biblias de internet…» lee una
lista (`catalogo.json`) en Cloudflare R2 y baja sólo lo que se marca (ver
[installer/biblias-para-bajar/README.md](../installer/biblias-para-bajar/README.md)).
La lista empieza con 8 Biblias libres (español, inglés, portugués y francés),
listas en el Escritorio, carpeta «Biblias para subir a R2».

- [x] **Cuenta de Cloudflare R2** (8/11/2026): bucket `ecclesiacast-biblias`
      con acceso público en `https://pub-ec2cd8b767e842a2970aa9564a3ea4fb.r2.dev`,
      ya en `AppInfo.BibleCatalogUrl`. Las 8 Biblias y la lista se bajaron de ahí
      con la misma huella SHA-256 que los archivos del Escritorio.
- [ ] **Las con derechos (NTV, NVI, RV1960, TLA)** entran a la lista sólo con el
      correo de cada editorial anotado acá (quién, qué versiones, qué
      condiciones). Claude no las sube sin haber visto el permiso.

| Versión | A quién | Cómo | Respuesta |
|---|---|---|---|
| RVR1960 y TLA | Sociedad Bíblica del Uruguay | info@sociedadbiblica.org.uy | — |
| RVR1960 | American Bible Society | licensing@americanbible.org (sin el formulario adjunto: los datos van en el correo) | — |
| NVI | Biblica, Inc. | formulario en biblica.com (sin las capturas) | Respuesta automática: mínimo 15 días hábiles, no escribir para apurar |
| NTV | Tyndale | permisos@tyndale.com → reenviado a pedidos-tyndale@tyndale.com | Respuesta automática: la persona se jubiló |
| PDT | Bible League International | formulario en bibleleague.org/contact-us | — |
| TCB | Proyecto Evanggelio | jcontreras@ con copia a edarocha@proyectoevanggelio.org | — |

Si para el 5/11/2026 no contestaron: llamar a la Sociedad Bíblica del Uruguay
(2411 0034) y escribir a Proyecto Evanggelio por Facebook o Instagram. A Biblica
no escribirle antes de esa fecha. **5/11/2026: no contestó nadie** (aparte de
las respuestas automáticas de la tabla); toca dar estos pasos.

## 3. Para hacer después de la 1.0

### Fallas del formulario (7/12/2026)

- En el mismo resumen hay «VLC no pudo reproducir el video de fondo» (×2): falta el registro
  del 4/12 para saber cuál.
- [x] **Se cierra al buscar fondos en Pixabay** (hecho el 7/12, falta probar) (1.6.0, dos respuestas de la misma PC). Muy
  probablemente el disco lleno (no reproducido; un antivirus o un permiso darían lo mismo): las
  miniaturas las baja WPF (`BitmapImage` con dirección de internet) a un archivo temporal, y si no
  puede escribirlo el error no lo atrapa nadie. Arreglo:
  - bajar las miniaturas a memoria desde el programa (revisar también las de YouTube);
  - avisar claro si queda poco espacio, al abrir y antes de bajar;
  - `FeedbackCoordinator.Start` cortado a la mitad deja `_startedAt` vacío y al salir suma unos
    1.065 millones de minutos de uso.

- [x] **No entra en una pantalla de 1366×768** (hecho el 7/12, falta probar) (formulario 4/12, 1.6.0; el código de instalación es
  el de la Iglesia de Cristo en Sevilla). La ventana abre en 1280×800 centrada y la barra con
  minimizar, maximizar y cerrar queda afuera. Si no entra (también un tamaño guardado en otro
  monitor), abrir maximizada; revisar el alto mínimo de 640 para Windows al 125 %. No probado en
  una pantalla así. Mientras tanto: Windows + flecha arriba.
- [x] **La playlist se vuelve a plegar** (hecho el 7/12, falta probar) cada vez que se entra a la Biblia en grilla o en su
  sección (misma respuesta). Recordar lo que elige el operador: si la reabre, que no se pliegue
  más sola.
  - En el mismo resumen hay «VLC no pudo reproducir el video de fondo» (×2): falta el registro
    del 4/12 para saber cuál.

- [x] **El historial de versículos no guarda todos** (hecho el 7/12, falta probar) (una amiga de Alexis). Hoy es a propósito:
  los clics en las tarjetas y las flechas no entran (`RememberVerse`). Que un clic entre siempre, y
  con las flechas sólo el que queda unos segundos en pantalla.

### También entra en la 1.6.1 (decidido por Alexis el 7/12/2026)

- [x] **Presentación o sermón** (formulario 6/12 y una amiga de Alexis; unas dos tandas):
  - «Nueva presentación / Sermón»: pide un nombre y abre directo el editor de diseño;
  - al agregar una diapositiva, elegir formato: título; título y puntos; título, puntos y texto;
    versículo; en blanco (cuadros ya acomodados, sin animaciones);
  - guardarlas aparte de las canciones;
  - de paso: viñetas cómodas para los puntos, y quizá sacar un punto como placa.
  - **Tanda 1 hecha (7/12), sin probar en pantalla:** pestaña «Sermones», nombre y editor directo,
    guardado aparte (columna `Songs.IsSermon`).
  - **Tanda 2 hecha (7/12), sin probar en pantalla:** formatos al agregar una diapositiva (editor,
    botón de la grilla y clic derecho), viñetas, un punto como placa y las pestañas que bajan de
    renglón si el panel es angosto. Falta probar y decidir la versión.
  - **Tanda 3 hecha (9/12), probada en la prueba.4:** título y texto, 10 diseños, versículos de la
    Biblia, números, un punto como título y la transmisión con título y cita. Todo «ok», con
    los pedidos de abajo.

### Respuestas de Alexis a la 1.7.0-prueba.1 y .2 (15/12/2026)

Probó los 42 puntos: todos «ok» (placas nuevas, LIVE con transiciones, LED con área y letra con
la forma de la pantalla, vista previa de Propiedades del medio). Arreglado ya en la rama de
prueba: **el fondo propio de una canción quedaba en negro** al volver a proyectarla después de un
video «encima de todo» (no era por la pantalla de 1920×1200; se veía en el registro del 15/12,
13:57). Pedidos, agrupados en tandas:

- **Tanda T — Pantallas y transmisión** (hecha el 16/12, en la 1.7.0-prueba.4, **probada el 17/12**;
  lo único que salió: la ventana de la transmisión quedó muy larga, ya rediseñada en dos columnas
  más ancha que alta, falta ver en pantalla):
  - Área LED: botones o combo para el punto de partida (arriba izq., arriba centro, arriba der.,
    medio…, abajo…) que calculen solos «Desde la izquierda» y «Desde arriba» (punto 14).
  - La pantalla de escenario NO toma la forma de la LED: cada salida con su propia forma y su
    propia área, independientes (punto 27). Hoy `OutputCanvas` es uno solo para todo.
  - Transmisión con forma propia (16:9 horizontal o 9:16 vertical) en la configuración de la
    transmisión, independiente de las pantallas (puntos 9 y 30).
  - Pantallas LED verticales (formulario) y la del campamento de 2048×768: revisar que el área
    sirva y explicarlo en la ayuda.
- **Tanda U — Diseñar con la forma real:** los editores de diseño (canciones, sermones, temas,
  placas) hoy dibujan en 16:9 aunque la salida tenga otra forma (punto 29). Preguntar al usuario si
  diseña en 16:9 o en la forma de la pantalla, guardarlo por canción y mostrar bien a la vista en
  qué formato está. En el título de la ventana «Diseño de la canción/sermón» poner el nombre de lo
  que se edita (extra 11).
- **Tanda V — Placas de nombre:** «Etiqueta» y «Enlace QR» arriba de los botones Mostrar/Guardar
  (punto 3; se queda «Etiqueta» porque no siempre es un título: es la tercera línea chica); el
  scroll de la pestaña Placas abarca todo (edición y guardadas, un solo bloque; extra 1: hecho el
  17/12, falta probar); con QR
  no se pone imagen y al revés (extra 2); vista previa de la placa en la forma de la salida, para
  ajustar el tamaño de esa placa sin entrar a diseñar el estilo (extra 3).
- **Tanda W — Propiedades del medio:** botones para llevar la imagen al borde izquierdo/derecho/
  arriba/abajo además de «Reencuadrar», y al arrastrar un «imán» con líneas guía visibles cuando
  queda centrada o pegada a un borde (punto 42.1).
- **Tanda X — Anuncios con QR:** generar un QR grande (por ejemplo «Tiempo de ofrendas» con el QR
  de la iglesia), con diseños listos y QR guardados para reusar. Dónde: un apartado «Anuncios» o
  una plantilla de Sermones; decidir con Alexis (extra 4).
- **Arreglos sueltos:** la cuenta regresiva sólo corre si está en vivo (pantalla o transmisión);
  con la salida apagada se detiene (extra 10). Al moverse mucho entre Canciones, Biblia y Sermones,
  a veces el panel del centro no sigue a la pestaña elegida: reproducir y arreglar (extra 7).
- **Para más adelante:** avisar cuando se sube una versión nueva de una Biblia ya instalada
  (actualizar desde el catálogo, extra 13). Letras animadas propias y, quizá, paquetes pagos para
  canciones puntuales (extra 5; ojo con los derechos de cada canción).

### Respuestas de Alexis a la 1.6.1-prueba.11 a .14 (11/12/2026)

- **Prueba.11:** todo bien. Pidió invertir las filas de los controles del LIVE (volumen arriba,
  avance abajo) y poder ensanchar la lista de pestañas de Medios: salió en la prueba.12.
- **Prueba.12 y .13:** con el dibujo aprobado, arriba los botones y el volumen, abajo sólo el
  avance; achicado, todo menos el volumen.
- **Prueba.14:** en monitores chicos la barra del volumen desaparecía; quedó un botón 🔊/🔇 en vez
  de las palabras, y el «100 %» se esconde si no hay lugar. La probó la esposa de Alexis: «lo
  damos por bueno». Con eso la 1.6.1 quedó lista.

### Respuestas de Alexis a la 1.6.1-prueba.10 (11/12/2026)

Todo bien (carrusel parado con la salida apagada, «Configurar…» en dos columnas, controles fijos
del LIVE, YouTube sin sonido al buscar y con sonido por internet, fondo de color o degradé), salvo
el logo.

**Tanda S — Arreglos de la prueba.10**
- [x] **Logo de EcclesiaCast:** no apareció porque Alexis ya tenía logos propios. Tiene que
  aparecer igual, **una sola vez**, como opción nueva **al final de la lista** (sin elegirlo si ya
  hay otro elegido). Si lo borran, no vuelve.
- [x] **Arrastrar para ordenar los medios** de una pestaña (sirve para el orden del carrusel).
- [x] Debajo del LIVE, la **barra de avance más larga** que la del volumen.
- [x] Ventana «Fondo de color o degradé»: al elegir degradé, el botón de aceptar queda fuera de la
  pantalla. Que entre sola (más ancha, en dos columnas o con desplazamiento), sin que la persona
  tenga que moverla.

### Respuestas de Alexis a la 1.6.1-prueba.9 (11/12/2026)

Todo bien del 1 al 52 (carrusel, diseños propios, Tercio superior, botón del fondo, versión
principal, cada versión en su cuadro y brillo por pestaña), salvo el punto 4.

**Tanda P — Carrusel y configuración de pestañas**
- [x] Con «Apagar salida» (Esc), el carrusel sale de la pantalla, pero al cumplirse el tiempo
  vuelve solo con el siguiente. Si no se está proyectando, tiene que pararse; al ponerlo de nuevo,
  arranca otra vez.
- [x] La ventana «Configurar…» de la pestaña: mejor orden y, si se puede, sin barra de desplazamiento.
- [x] Llevar a esa ventana «Silenciar la pestaña» y «Sale en la transmisión» (📡), cada uno con una
  explicación corta.

**Tanda Q — EN VIVO, YouTube y logo**
- [x] El cuadro LIVE no puede cambiar de tamaño al proyectar Biblia o letra sin fondo: dejar los
  controles (barra de avance, volumen, etc.) apagados en vez de esconderlos, y compactarlos (una
  opción, como la barra de título).
- [x] La ventana de YouTube para buscar arranca **sin sonido** (un botón grande arriba para
  prenderlo), así no suenan dos cosas mientras se busca.
- [x] Un video de YouTube agregado «por internet» tiene que entrar **con sonido** (hoy entra sin
  sonido; cambia lo decidido el 19/11).
- [x] **Logo por defecto:** el de EcclesiaCast con el nombre, en todas las instalaciones (nuevas y
  las que actualizan, si no tienen logo). Se puede borrar.

**Tanda R — Fondo de color o degradé**
- [x] En el fondo de la Biblia, de cada sermón y de cada canción, poder poner un **color** o un
  **degradé** (hoy el menú del fondo sólo ofrece medios de la biblioteca).

### Respuestas de Alexis a la 1.6.1-prueba.8 (11/12/2026)

Probado y bien del 1 al 32 (diseños nuevos «se leen bien, me gustan», editor del diseño, galería
de canciones, «Sobre video», degradé, versículos con dos versiones, huecos, editar pasaje,
filtros al restaurar, YouTube con título, Supr en la lista). El carrusel (33–45) falta probar.

**Tanda M — Diseño del sermón y plantillas**
- [x] Al guardar un diseño retocado: elegir **guardarlo como diseño nuevo** (queda en la galería
  para otros sermones) o **sólo para este sermón**.
- [x] En el editor del diseño, una **línea punteada** que marque el borde de cada cuadro, para ver
  qué cambia al tocar ancho, alto o arriba/abajo.
- [x] Una plantilla de canciones con la letra en el **tercio de arriba** (como «Tercio inferior»,
  pero arriba).
- [x] Un sermón con fondo de color o degradé no puede decir «Sin fondo propio» arriba de la grilla.

**Tanda N — Versículos**
- [x] En la ventana del pasaje, elegir también la **versión principal** (como la segunda).
- [x] Con dos versiones, poder cambiar la **letra de cada versión por separado**; si hace falta,
  cada versión en su cuadro.

**Tanda O — Brillo de los medios**
- [x] Como el «Desenfoque» de un medio, poder **oscurecer o aclarar** el fondo para que resalte la
  letra. Queda guardado por pestaña.

### Carrusel (pedido el 10/12/2026, entra en la 1.6.1)

**Tanda L.** Ya se podía hacer que una pestaña de medios pase sola (en orden o al azar, con
segundos por imagen), pero estaba escondido en las reglas de la pestaña.
- [x] Una pestaña **«Carrusel»** de fábrica, ya configurada para pasar sola, así la gente sabe
  que existe. Cualquier otra pestaña puede hacer lo mismo. «Carpeta» = pestaña de medios, no una
  carpeta de Windows.
- [x] **Animación entre un medio y el siguiente** (fundido y otras), a elegir, con su duración.

### Respuestas de Alexis a la 1.6.1-prueba.6 (10/12/2026)

Probado y bien: toda la galería de sermones (1–7), la de canciones salvo «Sobre video» (9, 11–13),
puntos separados, versículos no editables, todo el editor (Supr, duplicar, arrastrar), sin
pestañeo, cuadrícula de «sin fondo» («perfecto»), casillas de OBS y toda la restauración (25–28).

**Diseño del sermón**
- [x] «Retocar» abre el editor de temas de canciones. Hace falta un editor propio del diseño del
  sermón, donde se retoquen por lo menos los tres tipos: título, puntos y versículo.
- [x] Casilla para dejar el fondo **transparente** en el diseño del sermón.
- [x] Los diseños «les faltan ganas»: sólo cambian letra y color de fondo. Quiere degradés y algo
  distinto. Preguntó si hay una skill que ayude a diseñar presentaciones.

**Galería de canciones**
- [x] «Sobre video» no se pudo poner.
- [x] Mejorar los diseños. En las plantillas de canciones, por defecto sin la leyenda del nombre de
  la canción y el autor (no se usa).
- [x] A veces la tarjeta y la vista grande no coinciden (texto al centro en una, a la derecha en la
  otra; «Franjas blancas» se ve tenue en la tarjeta y con franja en la grande).
- [x] «Tema principal» sin fondo se muestra con fondo: está mal.
- [x] Casilla «sin fondo», como en el sermón.
- [x] Muestra el fondo del tema, pero la canción puede tener otro: mostrar el de la canción.
- [x] La 14 no se entendió: al pedir opinión, decir «la galería» y qué mirar.

**Versículos**
- [x] Al agregar una diapositiva de formato «Versículo» no pregunta qué versículo buscar. Y que se
  puedan elegir **dos versiones** de la Biblia a la vez.
- [x] No pudo agregar versículos, así que no probó los huecos (17), editar el pasaje (18) ni la
  pestaña «Versículos» (21: no aparece). Revisar por qué.

**Otros**
- [x] Restaurar, lista de choques: poder **filtrar** (141 cosas es una lista interminable).
- [x] Los videos de YouTube «por internet» aparecen como «YouTube DctG4SabK9k»: poner el título.
- [x] Supr sobre una canción de la lista: ofrecer eliminarla.

### Respuestas de Alexis a la 1.6.1-prueba.5 (10/12/2026)

Probado y bien: error de pasaje claro, restablecer, formato de versículos, sacar y agregar
pasajes, versículos de la prueba.4, copiar y pegar formato, tarjetas iguales a la pantalla (fluido
en su PC), candado aparte, toda la transmisión (estilo y dirección de sermones, aviso, elegir qué
sale) y la ventana maximizada («tremendo»). Restaurar (24–28) queda para después. Todo entra en la
1.6.1.

**Tanda G — Diseños con vistas previas, para sermones y canciones (Opus, pensado a fondo)**
- [x] Lo del diseño del sermón «está pero no me gusta». Quiere algo como la ventana Temas de
  proyección («Plantillas listas»: miniaturas con nombre, un clic la pone, después se retoca):
  intuitivo, con vistas previas y buena interfaz, **para sermones y para canciones**.

**Tanda H — Arreglos de la prueba.5**
- [x] **Puntos separados:** tienen que quedar justo después de la diapositiva de puntos, no
  arriba del todo.
- [x] **Un versículo no se edita nunca:** sacar la edición del texto de un versículo.
- [x] **Extender con huecos:** borró 23:2, se paró en 23:1 y «＋1» dijo que Salmos 23 no tiene
  más versículos; esperaba que agregue el 2. Además, el encabezado del pasaje («Salmos 23:1-6 ·
  formato del sermón») tiene que poder editarse y recargar con la misma configuración.
- [x] **Supr, Duplicar/Eliminar y arrastrar adentro de los editores** de sermones y de
  canciones (en la grilla ya funciona).
- [x] **Pestañeo** de un instante después de mover, duplicar o borrar en la grilla: evitarlo.
- [x] La pestaña «Versículos» del editor sólo aparece si la diapositiva es de versículo.
- [x] Una canción sin fondo muestra en la tarjeta la cuadrícula de «sin fondo» (como en Temas).
- [x] «Salida para OBS o vMix»: el texto de las casillas (Biblia, Canciones…) sale oscuro sobre
  fondo oscuro; que se lea.

### Respuestas de Alexis a la 1.6.1-prueba.4 (9/12/2026)

Probado y bien: título y texto, números, versículos de a uno o de a dos, la transmisión con título
y cita, y todo lo de la prueba.3. Restaurar la copia en un programa desde cero también funcionó
(9/12). **Todo lo de abajo entra en la 1.6.1** (decidido por Alexis el 9/12).

**Tanda F — Restaurar eligiendo qué y sin borrar lo que hay**
- [x] **Elegir qué se restaura:** canciones, sermones, Biblias, temas, playlists y cada pestaña de
  medios, como al guardar la copia. El resumen cuenta los sermones aparte de las canciones (hoy
  «44 canciones» los incluye).
- [x] **Fusionar o reemplazar:** preguntar si se suma lo de la copia a lo que ya hay, o si pasa
  todo por arriba. Hoy sólo reemplaza.
- [x] **Avisar lo que se pisa y preguntar:** una canción, sermón, Biblia, tema o medio que ya está
  con el mismo nombre. Si es igual, sugerir no traerlo.
- [x] **Los medios con miniatura** y su fecha (de creación o modificación), para comparar el de la
  copia con el que ya hay.

**Tanda A — Todo dentro del editor del sermón**
- [x] **«Diseño del sermón…» y el tema, adentro del editor del sermón.** Hoy el diseño está en el
  clic derecho de la lista, y «Tema de este sermón…» abre el editor de temas de las canciones.
- [x] **Separar un punto respeta el orden de los puntos.** Con 3 puntos: separar el 3 deja
  puntos → 3; separar después el 2 deja puntos → 2 → 3. Hoy queda «donde le pinta».
- [x] **«Restablecer diapositiva» vuelve a su formato** (título a título, versículo a versículo…).
  Hoy la deja como diapositiva de texto solo.
- [x] **Pasaje que no existe: un mensaje claro** (probó «Salmo 170»). Decir qué falta: «El libro
  de los Salmos tiene 150 capítulos».

**Tanda B — Versículos y formatos dentro del editor del sermón**
- [x] **«Versículos de la Biblia…» adentro del editor.** Que muestre qué versículos se agregaron y
  deje editarlos, sacar, agregar y extender el pasaje que ya está.
- [x] Al agregarlos, elegir entre **el formato de la Biblia** (su tema) o **el del sermón**.
- [x] **Copiar el formato entre diapositivas del mismo sermón** (letra, tamaño, fondo),
  respetando el tipo de cada una (el de un título va a otro título).

**Tanda C — La grilla de diapositivas (canciones, sermones y Biblia)**
- [x] **La tarjeta se ve igual que la pantalla:** los mismos cortes de renglón y, si corresponde,
  el fondo. En la captura del 9/12, la tarjeta 1 parte los renglones distinto que el proyector.
- [x] **Supr elimina la diapositiva elegida**, y el clic derecho tiene Duplicar y Eliminar, en
  canciones y en sermones. (Revisar qué hay hoy: el clic derecho ya tiene algunas.)
- [x] **Arrastrar para cambiar el orden.**
- [x] **El candado del orden va aparte** para canciones y para sermones. Hoy destrabar uno
  destraba el otro.
- [x] Después de mover una diapositiva, **el foco queda en la que se movió**, no vuelve al principio.

**Tanda D — Transmisión**
- [x] **Temas para la transmisión de los sermones**, como los que tienen las canciones y la Biblia.
- [x] **En la salida general, elegir qué sale** (Biblia, canciones, anuncios, placas, sermones),
  en vez de tener que usar una dirección para cada cosa. Las direcciones separadas siguen
  funcionando para quien ya las usa. Al abrir la ventana por primera vez después del cambio, un
  aviso que explique qué cambió.

**Tanda E — Varios**
- [x] **La ventana arranca siempre maximizada**, salvo que el operador la haya dejado sin
  maximizar la vez anterior.
- [x] **Un video bajado de YouTube queda sin sonido.** Tiene que tener sonido.
- [x] **Pixabay: al pasar el mouse por un video, que se reproduzca un poco**, como vista previa.

### Pedidos prometidos por mensaje y por correo (7/12/2026)

A los tres se les contestó que se van a hacer, sin fecha. La cámara y la grabación quedan para
más adelante.

- **En espera: botón para congelar la pantalla** (pedido por mensaje, 3/12). Se le sugiere probar
  «Ver antes de proyectar»; se hace sólo si contesta que no le alcanza. Lo único que sumaría es
  editar lo que está en vivo sin que se vea.
- [ ] **Cámara como entrada de video** (Iglesia de Cristo en Sevilla): elegir una cámara o
  capturadora, proyectarla desde el programa y poder ponerle texto, versículos o placas encima. No
  sirve resolverlo capturando la ventana de otra aplicación. Falta ver si sale por OBS y cuánto
  pesa en una PC modesta.
- [ ] **Grabar el audio de la predicación y exportarlo a MP3** (Iglesia de Cristo en Sevilla), para
  subirlo a su web.

### Pedidos de la prueba de la 1.4.0 prueba.11 (17/11/2026)

- [ ] **Para próximas versiones (pedidos del 17/11/2026):**
      1. **Máximo de caracteres por versículo:** poder poner el tope; si el
         versículo lo pasa, se corta y sigue en la diapositiva que viene.
      2. **Proyectar a una ventana** en lugar de a una pantalla (para quien
         tiene una sola pantalla).
      3. **Mandar la salida principal o la del escenario por wifi** a un
         navegador (como la página que se usa con OBS, pero para ver la
         pantalla entera, en un celular o una tele).
      4. **Cuenta de uso:** hoy sólo se pide el nombre de la iglesia
         (opcional). Alexis no quiere el correo.

> **«Seguir la canción» sale escondida en la 1.4.0.** Para verla: crear un
> archivo vacío `seguir-la-cancion.txt` en `%APPDATA%\EcclesiaCast` y volver a
> abrir el programa. Sus entradas del CHANGELOG están guardadas al final de
> [plan-seguimiento-por-audio.md](plan-seguimiento-por-audio.md).

- [ ] **Medios: ninguna pestaña silenciada de entrada.** El programa ya no
      silencia ninguna por su cuenta; en la biblioteca de Alexis «Fondos»
      quedó silenciada (regla guardada `item+mute`), seguramente por un clic
      en «Silenciar la pestaña». Se quita con clic derecho en la pestaña →
      «Quitar el silencio». Decidir si además hace falta un aviso más
      visible de que una pestaña está silenciada.

### Lo que quedó de las pruebas del 13, 14 y 15/11/2026

- [ ] **Seguir la canción anda lento** (1). Con lo que suena en la PC
      reconoce bien la letra, pero tarda: el registro del 12/11 muestra que
      cada pedazo de 8 s tarda unos 2,7 s en pasarse a texto y se escucha
      cada 3 s, así que va unos 6 s atrás; además salta mal a veces (de la 1
      a la 6, de la 10 a la 14) porque decide con pocas palabras. Con el
      micrófono no entendió nada. **Se rehace en una sesión aparte** (rama
      propia) con el modelo más fuerte: usar la placa de video, pedazos más
      cortos, un reconocedor que sólo busque las palabras de la canción y la
      forma de la canción (estrofa, coro) para no saltar. Puede pedir la PC
      para probar.
- [ ] **Micrófono de la notebook: nivel 0,000**, ni ruido. El aviso nuevo
      («No llegó sonido por esta entrada…») salió bien. Puede ser la tecla
      de silenciar micrófono o que Windows no lo deja a programas abiertos
      desde Claude: Alexis lo mira el domingo con el instalado.
- [ ] **YouVersion: en pausa** (5/11/2026). Programada en la rama
      `claude/youversion-integracion`, sin fusionar; no tocarla hasta que Alexis
      la retome. Lo averiguado está en [pendientes-hecho.md](pendientes-hecho.md).

- [ ] **Que lo encuentren en Google, por partes** (28/10/2026). 1) ~~Registrar
      la página en Google Search Console y Bing Webmaster y mandar el sitemap~~
      (hecho el 30/10/2026: Bing leyó el sitemap; Google decía «No se ha podido
      leer», es la demora normal de un sitio nuevo: volver a mirar en uno o dos
      días). 2) Un video en YouTube. 3) Páginas cortas para
      lo que la gente busca («programa gratis para proyectar letras en la
      iglesia», «alternativa gratis a ProPresenter / EasyWorship», «letra en
      OBS»). 4) Contarlo en grupos de iglesias. 5) ~~Ver si conviene un
      dominio propio~~ (decidido el 30/10/2026: se queda la dirección de
      GitHub). La de «alternativa gratis a ProPresenter y EasyWorship» está hecha
      (`sitio/alternativa-propresenter-easyworship.html`, 16/12/2026).

- [ ] **Biblias: cómo distribuirlas, al menos en Uruguay.** Lo averiguado el
      7/10/2026: las versiones con derechos (RVR1960, NVI, NTV, TLA, y
      también la TCB y la PDT que Alexis quiere sumar) no se pueden repartir con el programa ni desde un
      repositorio, aunque se avise; OpenLP y CrossWire no lo hacen por eso.
      Opciones:
      - Pedir permiso a quien tiene los derechos (Sociedad Bíblica del
        Uruguay, American Bible Society para la RVR1960, Biblica para la NVI,
        Tyndale para la NTV, Liga Bíblica para la PDT). Un mail explicando
        que es un programa libre y gratuito para iglesias.
      - ~~Un botón «Agregar Biblias» con un catálogo de Biblias libres~~
        (https://github.com/seven1m/open-bibles): Alexis (28/10/2026) dice que
        nadie las quiere, las iglesias usan la RVR1960, la NVI y la NTV. En pausa.
      - Cómo lo resuelven otros: G-Presenter trae sólo Biblias libres (KJV, ASV
        y Tagalog) e importa Zefania, igual que nosotros. EasyWorship vende las
        versiones con derechos porque les paga licencias a las editoriales. El
        camino legal sigue siendo el permiso de cada editorial.
      - Una carpeta privada `biblias` junto al instalador, para las PCs de la
        iglesia.
      - **API.Bible** (American Bible Society, mirado el 30/10/2026; Alexis dijo
        «por ahora no hagamos nada»). Catálogo de 412 versiones, 13 en español.
        **No trae RVR1960, TLA, DHH ni PDT.** Libres: Nueva Biblia Viva (Biblica
        Open; a Alexis no le gusta), RVR 1909, Versión Biblia Libre, Palabra de
        Dios para ti y Biblia en español sencillo (las tres del medio ya las
        tenemos). Licencia estándar: NTV, LBLA, NBLA. NVI: sólo licencia única,
        con acuerdo directo con Biblica. Plan gratis: sin fines comerciales,
        todas las libres + hasta 3 con derechos a elección, 5.000 consultas por
        mes por cuenta. Piden: renovar el texto guardado cada 30 días, no más
        de 500 versículos seguidos, poner la sigla de la versión. Cada iglesia
        tendría que crear su cuenta y pegar su clave (una clave nuestra
        compartida se gastaría y quedaría pública en el código). Duda: el botón
        «Colaborar» de PayPal frente a «sin fines comerciales» (su guía acepta
        enlaces chicos de donación; confirmarlo con ellos). Si se hace, sería
        una opción para quien quiera, no el camino principal. Retomar junto
        con las respuestas por RVR1960 (5/11/2026).

- [ ] **Se cortó la salida de sonido de la PC** al terminar (hubo que
      desconectar y conectar, 12:53). El programa llevaba 10 minutos sin
      escuchar ni reproducir nada, y «Seguir la canción» no toca el volumen
      ni la salida. Sin indicios de que sea del programa: avisar si se repite.
- No se pudo probar: si el video de fondo se traba mientras escucha.

## 4. Para versiones futuras

- **Conectar con Beblia para bajar Biblias** (pedido de Alexis, 25/11/2026). Beblia
  (https://beblia.com, repositorio `Beblia/Holy-Bible-XML-Format`, «200+ idiomas y 1000+ versiones»)
  da las Biblias en el XML que ya importamos. Claude lo miró el 25/11:
  - La web carga con JavaScript y no se pudo leer; la dirección directa que se probó dio 404, así
    que falta listar el repositorio entero (`git clone` o la API de GitHub) para saber los nombres de
    archivo y cuántas hay en español.
  - El README dice «usalas a tu criterio, sin pedir permiso», pero no aclara el derecho de cada
    versión (la Spanish PDT de Alexis dice «Bible League International»). Por la regla de
    [Biblias con derechos](../docs/pendientes.md#pedidos-de-permiso-para-biblias-con-derechos-enviados-el-15102026),
    no se ofrecen para bajar sin ver el permiso.
  - Camino propuesto: (1) en «Cómo preparar una Biblia para importar…», un enlace a Beblia para que
    cada persona baje la suya; (2) más adelante, sumar al catálogo sólo las de dominio público.
  - El error de importar el XML de Beblia (marca BOM al principio del archivo) ya está arreglado
    (commit `68f6030`).

- **Descartado el 30/11/2026 (Alexis: no se va a hacer).** Los pedidos nuevos del formulario y su
  orden están en [plan-tandas-formulario.md](plan-tandas-formulario.md).
  **Importar Biblias de e-Sword (.bblx)** (pedido del formulario, 20/11/2026). Que cada iglesia
  pueda traer las Biblias que ya tiene en e-Sword. Ojo: muchas de esas versiones tienen derechos
  de autor, así que **no se ofrecen para bajar** en «Bajar Biblias»; sólo las importa cada uno
  con su archivo, como pasa hoy con el JSON y el XML.
- **Versión para Mac** (la piden en Instagram; Alexis quiere hacerla,
  14/11/2026). Es el trabajo más grande que queda:
  - **Qué se aprovecha:** `EcclesiaCast.Core` y `EcclesiaCast.Data` (unas
    24.000 líneas: canciones, Biblias, playlists, base SQLite, control remoto)
    ya son .NET común y funcionan en Mac sin cambios.
  - **Qué hay que rehacer:** la interfaz entera (`EcclesiaCast.App`, unas
    42.000 líneas y 43 ventanas y controles) está hecha con WPF, que sólo
    existe en Windows. El camino es pasarla a **Avalonia**, que se escribe casi
    igual que WPF y funciona en Windows, Mac y Linux. Hacer una sola versión en
    Avalonia para los dos sistemas, no mantener dos interfaces.
  - **Piezas sólo de Windows que necesitan reemplazo:** el video (LibVLC tiene
    versión para Mac y para Avalonia), WebView2 (páginas web, YouTube,
    musica.com: en Mac no existe), y capturar ventanas, teclas multimedia,
    miniaturas de archivos, barra de título oscura, ahorro de energía y la
    lista de pantallas (`Services/` del programa).
  - **Orden propuesto:** primero un prototipo en Avalonia que muestre una
    canción y un versículo en la pantalla del proyector y pase un video de
    fondo, probado en una Mac de verdad. Si eso funciona bien, pasar el resto
    por partes, cuidando que la versión de Windows no empeore.
  - **Cómo probarlo:** GitHub tiene Macs en la nube (gratis para repositorios
    públicos) para compilar, correr las pruebas y sacar capturas de cada
    pantalla; sirve para todo menos el proyector. Para la prueba de verdad
    hace falta una Mac física con proyector o TV: prestada, o de alguno de los
    que la piden en Instagram como probador. Armar Mac con chip Apple
    (arm64) y Mac con Intel (x64).
  - **Instalación en Mac:** sin firma de Apple (cuenta de desarrollador de
    Apple, paga por año) la Mac bloquea el programa y hay que habilitarlo a
    mano en Ajustes del Sistema → Privacidad y seguridad → «Abrir igual».
    Explicarlo en la página con capturas, como el «Ejecutar de todas formas»
    de Windows.
- **Versión para Linux** (formulario 7/12/2026, Iglesia Bautista Berea: AppImage o .deb;
  Alexis, 9/12: pendiente para **después de la Mac**). Avalonia y .NET corren en Linux, así que
  sale con menos trabajo que empezar de cero, pero no es gratis: las piezas que se reemplazan
  para la Mac (video, WebView2, pantallas, capturar ventanas, teclas multimedia) hay que
  revisarlas de nuevo, armar el paquete y probarlo. No hay una PC con Linux para probar.
- **Ideas tomadas de G-Presenter** (gpresenter.com, mirado el 28/10/2026;
  Alexis dijo que sí a las seis, para más adelante):
  1. **Cámara o capturadora como diapositiva**, o de fondo detrás de la letra
     o de la cuenta regresiva (sin sonido hasta que el operador lo prenda).
  2. **Mensajes al escenario** que escribe el operador en el momento
     («Próxima canción», «Oración»), aparte de las notas.
  3. **Cualquier pantalla extra desde un navegador**: una TV o tablet de la
     red local abre una dirección y muestra lo mismo que el proyector, sin
     cables. Las páginas de `/salida` ya son media parte.
  4. **Agrandar o achicar la interfaz**, para notebooks de pantalla chica.
  5. **Exportar canciones a .txt** (hoy sólo se importan).
  6. **Otros idiomas** de la interfaz; el primero sería el portugués (Brasil).
- **Una salida como ventana flotante** (pedido de Alexis, 17/11/2026). Hoy la
  salida para la transmisión es una dirección (Transmisión → «Salida para OBS
  o vMix…») que se pega en OBS. Sumar la opción de que una salida se abra
  como **ventana flotante** en la PC: una ventana común, que se puede mover,
  agrandar y poner en cualquier pantalla, sin ocupar la pantalla entera
  como el proyector. Sirve, por ejemplo, para capturarla con OBS como ventana,
  verla en un monitor chico o tenerla al lado del programa. Pensar al
  hacerlo: qué salida muestra (la del proyector o una de la transmisión:
  Biblia, canciones, anuncios), si la ventana queda siempre encima, y que
  recuerde su lugar y su tamaño de un servicio al otro.
- **NDI para OBS: no sirve para lo de arriba.** NDI manda una imagen (como una
  cámara), con la letra ya dibujada: en OBS no se le puede cambiar la letra ni
  el tamaño. Las salidas separadas ya están como páginas web (`/salida/biblia`,
  `/salida/canciones`, `/salida/anuncios`). NDI de verdad, si algún día hace
  falta para otra cosa, necesita el kit de NDI (con sus condiciones de licencia)
  y el complemento de NDI en el OBS.

## 5. Decisiones tomadas

Descartado (28/10/2026, vuelto a mirar el 1/11/2026 sin novedades: no hay API pública ni condiciones que lo permitan): agregar letras.com a la búsqueda de canciones. Le niega
el acceso a todo lo que no sea un navegador (403) y sus condiciones prohíben
eludir medidas de seguridad. La búsqueda sigue con musica.com primero y LRCLIB de
respaldo. Si algún día se quiere, la salida limpia es pedirles permiso por
escrito (Vignoli Comunicação Ltda.).
Descartado (15/10/2026): bajar una presentación de Google Slides pegando su
enlace. Quien lo necesite descarga el PDF y lo agrega (los PDF y PowerPoint ya
se importan), o abre Canva o Google Slides en el panel **🌐 Web** con la sesión
iniciada y los proyecta como foto o en vivo.

Buscador de imágenes y GIF (14/10/2026): se hace con **Google Imágenes dentro
del panel web**, sin API ni claves. Se descartó Tenor (Google cerró su API el
30/6/2026), la API de Google (cerrada a clientes nuevos y sin imágenes como
las de Google Imágenes) y Giphy (100 búsquedas por hora para todas las
iglesias juntas con una clave compartida, o una clave por iglesia). Google
entiende el español, así que tampoco hace falta traducir.

Descartado: importar las Biblias de BibleShow. Sus archivos `.bib` son bases
de Access protegidas con usuario y contraseña, y NTV, NVI y PDT son textos con
derechos licenciados para usar dentro de BibleShow.

Descartado: pasar a H.264 también los videos HEVC y AV1 (hoy sólo se copian
los 4K o de 60 cuadros). La PC de la iglesia (i5-10400F, 16 GB, RTX 3050)
decodifica HEVC por hardware, y el AV1 de YouTube lo resuelve el procesador
con muy poco esfuerzo. Sólo serviría en una PC sin decodificación por
hardware: ahí el HEVC cuesta 40 % menos en H.264 (medido el 4/10/2026). Si
algún día hace falta, es sumar una condición a `LightCopyPolicy`.

Decidido con Alexis (8/10/2026): «Rellenar» deja la imagen **centrada**, como
lo hacen los demás programas. Hasta la beta.6 quedaba pegada arriba a la
izquierda (así lo hace WPF): una foto 4:3 mostraba su parte de arriba y una
imagen muy ancha, su parte izquierda. Cambió cómo se ven las imágenes que no
son 16:9 (y las 16:9 con un tamaño fijo que no es 16:9); las que tenían un
corrimiento puesto pueden necesitar acomodarse de nuevo.

## 6. Ideas tomadas de Spresenter (10/9/2026)

Comparación completa contra [spresenter.com](https://spresenter.com) hecha el
10/9/2026. Las tres que valían la pena están hechas: salida web para OBS y
vMix, buscador único y soporte de PDF y PowerPoint.

Fuera de alcance a propósito (es otro producto: iglesias grandes con equipo
técnico): edge blending y warp entre proyectores, display slices para paneles
LED, sincronización de varias máquinas en red, automatización OSC/MIDI,
timeline y VFX, macOS. (NDI estaba acá; desde el 8/10/2026 está anotado para versiones futuras: ver sección 4.)

## 7. Conocidos y aceptados

Cosas que ya sabemos y decidimos bancar por ahora. No son bugs nuevos.

- **Subtítulos automáticos de YouTube** se proyectan sobre el video. Vienen de
  la preferencia de la cuenta con sesión iniciada; se comprobó que no se pueden
  apagar desde el reproductor. Hay que desactivarlos en la cuenta de YouTube.
- **El panel LIVE muestra el YouTube como póster fijo.** Los videos comunes ya
  se ven moverse ahí (el preview dibuja el mismo cuadro que el proyector), pero
  para YouTube haría falta un segundo WebView2, que no es trivial ni barato.
- **~650 MB de RAM** con un video 1080p de fondo (medido el 11/9/2026: 275 MB
  con el programa abierto, 331 MB proyectando texto, 649 MB con video, estable
  a los 20 s). Sigue siendo mucho para una PC de proyección modesta, pero ya no
  hay una salida obvia:
  - El buffer **no** es el problema: decodificar a 720p ahorra 75 MB de 742 y
    se pierde nitidez, así que se descartó.
  - Bajar el cache de VLC de 1500 a 500 ms sí bajó de 742 a 649 MB, y es lo
    que está puesto. Si en la PC del proyector el video tironea, subilo.
  - El navegador de YouTube (WebView2, que son cientos de MB) **no se crea**
    salvo que proyectes un YouTube (ni el del panel web, hasta que lo abrís): verificado, 0 procesos con la salida
    encendida y un video local corriendo.
