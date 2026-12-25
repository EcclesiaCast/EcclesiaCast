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

### Fallas de la interfaz de siempre (WPF) para arreglar antes de publicar la 1.7.0 (25/12/2026)

Las encontraron las revisiones 28w a 28ac al comparar las dos interfaces. En la nueva ya están bien; en la de
siempre siguen. Salen de leer el código: no se probaron con el programa abierto. Cada una dice de qué commit
de esta línea tomar el arreglo.

**Ojo:** la 1.7.0 sale de la rama de la prueba.7 (`claude/test-1.7.0-prueba.7`), que no tiene el proyecto
`Presentation`. Los archivos nombrados son los de esa rama, y se comprobó que las quince están ahí. Los commits
no se pueden traer enteros: hay que copiar el arreglo a mano, con su prueba.

**Pueden arruinar un culto o borrar trabajo (conviene arreglarlas sí o sí)**

1. **Editar la letra pierde imágenes y corre los diseños.** Una canción con una diapositiva que sólo tiene
   una imagen: abrir la letra y guardar. La diapositiva desaparece y su diseño pasa a la siguiente. Agregar o
   partir un párrafo también corre un lugar los diseños que siguen. `Views/SongEditorWindow.xaml.cs`, al guardar.
   Arreglo: `dd7b2940`, pasando `KeepDesigns` de `SongEditorViewModel.cs`. (En esta línea, WPF alcanza con
   que abra el modelo con `FollowsTheWords = true`.)
2. **«Aplicar formato a todas» cambia el fondo de las demás.** Ponerle fondo propio a una diapositiva y tocar el
   botón: lo copia a todas; desde una sin fondo, se los saca. `Views/SongDesignerWindow.xaml.cs`,
   `ApplyToAll_Click`: falta conservar `BackgroundMediaId`. Arreglo: `aa3e8683` (`KeepOwn`).
3. **Sacar el patrón de prueba apaga la salida en uso.** Con la salida apagada, poner el patrón de la LED,
   proyectar una canción sin sacarlo y cerrar Ajustes: se apaga con la canción en vivo.
   `MainViewModel.OutputArea.cs` (`_patternTurnedOutputOn`). Lo mismo con el escenario. Arreglo: `b0c3f05c`,
   sin la condición `GuardsTheChoice`, que ahí no existe. (En esta línea alcanza con quitar esa condición de
   `OutputIsNoLongerThePatterns` y `StageIsNoLongerThePatterns` y ajustar su prueba en `DisplayChoiceTests`.)
4. **«Destacar» con toda la canción elegida proyecta `[Coro]`.** Los títulos de sección quedan como `*[Coro]*` y
   dejan de ser títulos. Sobre una parte de `*uno dos*` deja asteriscos que se ven, y varios renglones ya
   destacados no se pueden volver atrás. `EmphasisText.Toggle`, desde `Views/SongEditorWindow.xaml.cs`. Arreglo:
   `17123752`; llamar a `EmphasisText.ToggleGroups`, que recibe y devuelve lo mismo, y borrar `Toggle`.
5. **«Restablecer diapositiva» de una canción** borra las imágenes, el fondo propio y los cuadros con su texto o su
   QR; y si tenía un diseño guardado, al guardar vuelve ése. `ResetSlide_Click`. Arreglo: `aa3e8683`, y los
   cuadros en la revisión de la 28ac. En un sermón pierde el fondo propio, y un versículo con el formato de la
   Biblia también las imágenes (`SermonSlides.Restore`, en `Core`: en esta línea ya está arreglado en las dos,
   `aa3e8683`). La guía de uso dice que las imágenes se quitan: corregirla también.
6. **Poner un diseño de «Mis diseños»** saca sin avisar las imágenes y figuras de la diapositiva, y no hay
   deshacer. También pierde un cuadro cuando el diseño tiene un QR en ese lugar, y al revés.
   `Views/SongDesignerWindow.Elements.cs`, `ApplyLayout`, y `OwnSlideLayouts.Apply`. Arreglo: `59764597` (la
   pregunta) y `dd7b2940` (los cuadros).
7. **Cambiar o rehacer un pasaje en un sermón.** Rehacerlo pierde el fondo propio
   (`Views/SongDesignerWindow.Verses.cs`) y, con otra cantidad de versículos, deja sólo las imágenes de la
   primera diapositiva. Pasarlo al formato de la Biblia borra los cuadros puestos a mano
   (`SermonVerses.Relook`). Arreglo: `aa3e8683` y `dd7b2940`.
8. **«Aplicar formato a las de este tipo» y «Pegar formato»** pueden convertir un cuadro de texto en un código QR.
   `SlideFormats.CopyFormat`. Arreglo: `dd7b2940` (`CopyFormatKeeping`).

**Molestan, pero no pierden nada**

9. **La actualización dice «No se pudo descargar»** si el antivirus tiene abierto el instalador recién bajado.
   `Services/UpdateChecker.cs`: pasar `BusyFilePatience` a `UpdateDownloader`. Arreglo: `dd7b2940`. La Mac
   tampoco lo usa.
10. **«Tamaño de la caja (%)» deforma** imágenes y círculos cuando se diseña en una pantalla que no es 16:9: el
    círculo queda ovalado. `SizePercent_Changed`. Arreglo: `5c6cabf1` (`PercentChosen`).
11. **Imágenes y líneas chicas.** Escribir la X o la Y de una línea la agranda (los campos no bajan de 100×60), y
    agarrar la esquina de un logo de menos de 120×80 lo hace saltar a ese tamaño. `BoxField_Changed` y
    `Handle_DragDelta`. Arreglo: `59764597` y `dd7b2940`.
12. **Imágenes que sobran en la carpeta** y viajan en las copias: las que no se pudieron leer y las agregadas
    antes de cancelar. Una imagen cortada por la mitad se acepta. `AddImage_Click`. Arreglo: `59764597` y
    `dd7b2940`.
13. **Con un nombre de diseño ya usado, Esc guarda igual** (un segundo diseño). `SaveLayout_Click`. Arreglo:
    `59764597`.
14. **«▶ Reproducir» en «Propiedades del medio»** muestra el video mucho más borroso que en la salida.
    `Controls/FramedMediaPreview.cs`. Arreglo: `b23b851b`.
15. **Escribir «NaN»** en un campo de números se toma como valor. `Controls/NumericField.xaml.cs`, `TryParse`. Arreglo: `42bb0af8`.

### En las dos interfaces, encontradas en las mismas revisiones (25/12/2026)

- La tarjeta de una diapositiva con fondo propio usa el brillo y el tinte del fondo de la canción, no los del
  suyo. En la salida está bien.
- El desenfoque de la salida se mide en puntos de esa ventana, no en proporción a su ancho: en una salida de menos
  de 1920 puntos (una LED chica, o con escala de 150 %) el fondo se ve algo más borroso que en la vista previa.

### Una placa con QR y nombre largo se sale de una salida vertical (24/12/2026)

Encontrado al revisar la tanda 28y, dibujando la interfaz nueva; la de siempre usa las mismas medidas,
así que por el código le pasa lo mismo (no se dibujó).

- En 9:16, la placa del diseño con QR («Seguinos») con un nombre muy largo («Iglesia Evangélica Bautista
  Central de la Ciudad») queda más ancha que la pantalla y el código no se ve entero. Con un nombre corto
  entra y se lee. El texto tiene un ancho máximo fijo de 1300 (`NamePlateArt.cs`, `Text`) y el lienzo
  vertical mide 1080: hay que limitarlo por el ancho del lienzo menos el QR, en las dos interfaces a la vez.

### OBS en otra PC de la red (comentario de Instagram, 17/12/2026)

Una usuaria con una PC para proyectar y otra para transmitir pegó el link en OBS, en el mismo wifi,
y no le salió nada. Lo más probable es que haya copiado el de `localhost`. En **Transmisión →
Salida para OBS o vMix…** el link para otra PC está en letra gris chica, sin botón para copiarlo.

- [ ] **Link para otra PC a la vista**: ponerlo en su propio recuadro, con su botón
  «Copiar» y un texto claro de cuál usar en cada caso: misma PC o otra PC.
- [ ] **Sumar la dirección con la IP** (hoy sólo aparece en la ventana del celular), para cuando
  el nombre de la PC no se encuentra en la red.
- [ ] **Aviso del firewall** en esa ventana, igual que en la del celular: aceptar para redes
  privadas y, si la red está como «pública», cambiarla a «privada».
- [ ] Actualizar la guía de uso, en «Para la transmisión (OBS o vMix)», con el caso de OBS en otra PC.

### Pedidos nuevos del formulario (12 al 17/12/2026)

- [ ] **Dirección para OBS con la pantalla completa** (Guatemala, lo mandó dos veces el 17/12; se
  le prometió para la próxima versión): lo mismo que ve la congregación, con el fondo y el diseño
  (por ejemplo, los diseños de Sermones), no sólo el texto transparente de `/salida`. Que funcione
  también con OBS en otra PC. Mientras tanto se le indicó «Captura de pantalla» del monitor del
  proyector, o «En una ventana» + «Captura de ventana», con OBS en la misma PC.
- [ ] **Brillo y tinte propios de cada imagen y video** (Keldir, Tierra Fértil, 13/12; se le prometió
  para la próxima versión). Se sacaron de Propiedades el 15/10 (commit `431da3f`), pero
  `MediaItem.Brightness` y `MediaItem.Tint` siguen en la base sin dibujarse. Revivirlos en
  Propiedades y que se sumen al brillo de la pestaña. Ojo: los medios que nunca se volvieron a
  guardar pueden traer valores viejos; ponerlos en cero con la migración, para que nada cambie solo
  al actualizar. Sacar también la línea vieja de [guia-de-uso.md](guia-de-uso.md) («Color:
  brillo… y un tinte», en Propiedades) o reescribirla cuando esté hecho.
- [ ] **Fondo por parte de la canción, preparado de antemano** (16/12, viene de Holyrics): por
  ejemplo, un fondo para las estrofas y otro para el coro, que se ponga solo al pasar. Hoy el fondo
  propio es uno solo para toda la canción.

- [ ] **Tanda X — Anuncios con QR** (pedido de Alexis en la 1.7.0-prueba.1 y .2, extra 4).
  **Decidido el 17/12/2026: va como plantilla de Sermones**, no como un apartado propio: se reusan
  la galería de diseños, los fondos, guardar y proyectar. Un QR grande generado por el programa
  (por ejemplo «Tiempo de ofrendas» con el QR de la iglesia), con diseños listos y QR guardados
  para volver a usarlos. Si se usa mucho, más adelante puede tener su apartado.

### A quién avisar cuando salga (respuestas del 17/12/2026)

El repositorio es público: acá no van correos ni usuarios. Los correos están en la hoja de
respuestas del formulario («Contanos cómo te fue con EcclesiaCast»), en la fila de esa fecha.

- **Link de OBS para otra PC con botón para copiar:** la persona del comentario de Instagram en el
  carrusel «Le manda la letra a tu transmisión» (17/12). Se le contestó ahí y por privado.
- **Dirección para OBS con la pantalla completa:** Dany, de Guatemala (formulario, 17/12, dos filas).
- **Brillo y tinte propios de cada medio:** Keldir, Iglesia Congregacional Tierra Fértil
  (formulario, 13/12).
- **Letra con la forma real de la pantalla (LED vertical):** Fernando (formulario, 15/12). Sale con
  las tandas de pantallas LED (1.7.0).
- **Fondo por parte de la canción:** Nicolás (formulario, 16/12). Se le dijo «para una próxima
  versión», sin fecha.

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

### Respuestas de Alexis a la 1.7.0-prueba.1 y .2 (15/12/2026)

Probó los 42 puntos: todos «ok» (placas nuevas, LIVE con transiciones, LED con área y letra con
la forma de la pantalla, vista previa de Propiedades del medio). Arreglado ya en la rama de
prueba: **el fondo propio de una canción quedaba en negro** al volver a proyectarla después de un
video «encima de todo» (no era por la pantalla de 1920×1200; se veía en el registro del 15/12,
13:57). Pedidos, agrupados en tandas:

- **Tanda T — Pantallas y transmisión** (hecha el 16/12, en la 1.7.0-prueba.4, probada «ok» por Alexis):
  - Área LED: botones o combo para el punto de partida (arriba izq., arriba centro, arriba der.,
    medio…, abajo…) que calculen solos «Desde la izquierda» y «Desde arriba» (punto 14).
  - La pantalla de escenario NO toma la forma de la LED: cada salida con su propia forma y su
    propia área, independientes (punto 27). Hoy `OutputCanvas` es uno solo para todo.
  - Transmisión con forma propia (16:9 horizontal o 9:16 vertical) en la configuración de la
    transmisión, independiente de las pantallas (puntos 9 y 30).
  - Pantallas LED verticales (formulario) y la del campamento de 2048×768: revisar que el área
    sirva y explicarlo en la ayuda.
- **Tanda U — Diseñar con la forma real** (hecha el 17/12, falta probar): los editores de diseño (canciones, sermones, temas,
  placas) hoy dibujan en 16:9 aunque la salida tenga otra forma (punto 29). Preguntar al usuario si
  diseña en 16:9 o en la forma de la pantalla, guardarlo por canción y mostrar bien a la vista en
  qué formato está. En el título de la ventana «Diseño de la canción/sermón» poner el nombre de lo
  que se edita (extra 11).
- **Tanda V — Placas de nombre:** «Etiqueta» y «Enlace QR» arriba de los botones Mostrar/Guardar
  (punto 3; se queda «Etiqueta» porque no siempre es un título: es la tercera línea chica); el
  scroll de la pestaña Placas abarca todo (edición y guardadas, un solo bloque; extra 1); con QR
  no se pone imagen y al revés (extra 2); vista previa de la placa en la forma de la salida, para
  ajustar el tamaño de esa placa sin entrar a diseñar el estilo (extra 3).
- **Tanda W — Propiedades del medio:** botones para llevar la imagen al borde izquierdo/derecho/
  arriba/abajo además de «Reencuadrar», y al arrastrar un «imán» con líneas guía visibles cuando
  queda centrada o pegada a un borde (punto 42.1).
  **Hecha el 17/12, falta probar.** Se sumó el brillo y tinte propios de cada medio (prometido a
  Keldir por el formulario del 13/12).
- **Tanda X — Anuncios con QR:** hecha el 17/12 como plantilla de Sermones («Anuncio con QR», cuatro
  diseños y QR guardados); falta que Alexis la pruebe con el programa abierto, en la pantalla y en
  la transmisión (extra 4).
- **Arreglos sueltos:** la cuenta regresiva sólo corre si está en vivo (pantalla o transmisión);
  con la salida apagada se detiene (extra 10). Al moverse mucho entre Canciones, Biblia y Sermones,
  a veces el panel del centro no sigue a la pestaña elegida: reproducir y arreglar (extra 7).
- **Para más adelante:** avisar cuando se sube una versión nueva de una Biblia ya instalada
  (actualizar desde el catálogo, extra 13). Letras animadas propias y, quizá, paquetes pagos para
  canciones puntuales (extra 5; ojo con los derechos de cada canción).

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
- **Versión para Mac: estado al 17/12/2026.** Tandas 1 a 28 hechas ([plan-mac.md](plan-mac.md)).
  Antes de publicar la beta:
  - Probarla en una Mac de verdad con [pruebas-mac-beta.md](pruebas-mac-beta.md): abrir el `.dmg`, el ícono, el proyector,
    PDF, yt-dlp bajando un video y la actualización entre dos versiones publicadas. Capturas de
    «Abrir igualmente» para `mac.html`.
  - Armar el `.dmg` en GitHub con la tanda 28 y mirar «Licencias de terceros» y «Qué falta en
    Mac» en la Mac real.
  - Página: en el pie, «Software libre (GPL-3.0). Usa Avalonia, LibVLC y otras piezas libres»,
    con enlace a `THIRD-PARTY-NOTICES.md` (plan, sección 14), cuando haya un `.dmg` publicado.
  - Lo que la Mac no tiene de la 1.6.x: plan, sección 21.
- **Versión para Mac, nota inicial** (la piden en Instagram; Alexis quiere hacerla,
  14/11/2026). **El plan completo está en [plan-mac.md](plan-mac.md)**
  (15/11/2026), con las decisiones de Alexis en su sección 19 y los encargos
  en `plan-mac-1.md` a `plan-mac-8.md`. Estado (17/11): el prototipo
  (tanda 1) está hecho en la rama `proto/tanda-1` y GitHub arma su `.zip`;
  falta probarlo en la Mac prestada con `docs/pruebas-mac-1.md` de esa rama.
  El trabajo sigue en la rama `mac`, cortada de la 1.4.0. Lo de abajo es la nota inicial; donde no coincida,
  vale el plan. Es el trabajo más grande que queda:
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
  - **Banco de render de WPF** (tanda 6): la «foto» de cómo dibuja hoy WPF la
    letra proyectada, para comparar con Avalonia. Los 65 casos están en
    `tests/casos-de-render/` (3 temas cada uno; `generar.cs` los escribe).
    Se corre con `dotnet build tests/EcclesiaCast.RenderBench.Wpf` y después
    el `.exe` que queda en su carpeta `bin` (no muestra nada y tarda unos 40
    segundos). Deja las imágenes y las medidas en `artifacts/render/wpf/`
    (carpeta que git ignora; el resultado está en `resultado.txt`). Las
    medidas de referencia, ya guardadas, están en
    `tests/casos-de-render/referencia-wpf/`.
  - **Banco de Avalonia y comparador** (tanda 12): `dotnet test
    tests/EcclesiaCast.Desktop.Tests` dibuja los 65 casos en los 3 temas más
    `selawik` (sólo de este banco) con Avalonia en memoria, sin ventana. Deja
    imágenes y medidas en `artifacts/render/avalonia/<windows|mac>/`. La misma
    corrida arma el comparador (`tests/EcclesiaCast.RenderCompare`): el
    informe queda en `artifacts/render/comparacion/informe.html` y el
    `resumen.txt` al lado. Compara WPF contra Avalonia en Windows (los casos
    que no pasan salen con las dos imágenes lado a lado; las de WPF aparecen
    si antes se corrió su banco) y, si está la carpeta `mac/`, Windows contra
    Mac en `selawik`, que tiene que dar idéntico. GitHub corre el banco en
    Windows y en Mac y deja `artifacts/render/avalonia/` como adjunto de la
    corrida (`render-avalonia-windows` y `render-avalonia-mac`): bajar el de
    Mac y ponerlo en `artifacts/render/avalonia/mac/` para comparar.
  - **Banco de pantallas** (tanda 14): las pantallas del operador, no la
    letra. `tests/EcclesiaCast.ScreenBench.Wpf` (se corre como el de render:
    build y el `.exe`) deja las de WPF en `artifacts/pantallas/wpf/`, y
    `dotnet test tests/EcclesiaCast.Desktop.Tests --filter
    "FullyQualifiedName~ScreenBench"` deja las de Avalonia y, si están las de
    WPF, las dos lado a lado en `artifacts/pantallas/comparacion/`. Cómo se
    suma una pantalla: `docs/guia-wpf-a-avalonia.md`, sección 5.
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
