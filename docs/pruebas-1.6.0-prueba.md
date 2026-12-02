# Qué probar en la 1.6.0 de prueba (2/12/2026)

Instalador: `dist\EcclesiaCast-1.6.0-prueba.3-setup.exe`. No está publicado en
ningún lado. Se instala encima de la `1.6.0-prueba.2`, la `.1` o la 1.5.0.

Trae las **tandas 7 a 10** del plan (`docs/plan-tandas-formulario.md`) y, nuevo
en la prueba.3, el **himnario** en «Buscar en internet» (sección 0). Las
tandas 1 a 6 ya las probaste con la prueba.1.

**Nada de esto se probó con el programa abierto.** Compila y pasan las 1851
pruebas, pero ninguna de estas pantallas se usó con el mouse. Lo esperable es
encontrar detalles: anotá lo que veas raro, con una foto si se puede.

## Antes de instalar

1. **Hacé una copia de la biblioteca:** Archivo → «Guardar una copia de la
   biblioteca…».
2. Si usás OBS, tenelo abierto con la fuente de `/salida`: varias pruebas
   comparan lo que se ve ahí.

## 0. Nuevo en la prueba.3: himnario «Himnos y Cánticos del Evangelio»

Pedido del formulario (la iglesia de República Dominicana, más de 400 himnos).
Los himnos no vienen con el programa: se leen del sitio
himnosycanticosdelevangelio.org al elegirlos. **Hace falta internet.**

1. **Canciones → ➕ → «Buscar en internet…»**. El texto de arriba tiene que
   nombrar también el himnario y el número.
2. Escribí **`15`** y Enter: arriba de todo salen el **himno 15** y el **coro 15**,
   con «Himnos y Cánticos del Evangelio · himnosycanticosdelevangelio.org» abajo
   del título. Con un solo número (`7`) también tiene que buscar.
3. Escribí **`santo`**: salen varios himnos («279 - ¡Santo! ¡Santo! ¡Santo!»…)
   y, más abajo, lo de musica.com. Probá **`fidelidad grande`** (otro orden,
   sin tildes ni mayúsculas): tiene que encontrar «Es tu fidelidad tan grande».
4. Elegí un himno: a la derecha aparece **la letra en diapositivas** y el
   título lleva el número («500 - Señor, yo he prometido»). Un himno con
   **coro** (el 1, «A casa vete») tiene que traer el coro marcado como `[Coro]`.
5. **Importá** uno y proyectalo: ¿las diapositivas se leen bien? Mirá que no
   quede el «Coro:» escrito en la letra.
6. La **primera búsqueda** del himnario tarda un poco más (baja la lista de
   himnos); las siguientes, no. Sin internet tiene que decir que no pudo
   conectarse, sin trabar el programa.
7. Escribí algo que no es un himno (`renuévame`): el himnario no aporta nada y
   siguen saliendo los resultados de musica.com.

**De paso, un caso que escribió Yisaira (RD):** en un tema de la Biblia con
transición «fundido», el **primer** versículo entraba con fundido pero **al
pasar al siguiente** el cambio era brusco. Con las tres transiciones por tema
(entrada, entre diapositivas y salida) tendría que andar: poné un tema de Biblia
con fundido en las tres, proyectá un versículo y pasá al siguiente con →.
¿Hace fundido los dos? Si no, anotalo.

## 1. Tanda 10: Biblia en su propia sección

1. Abrí la pestaña **Biblia**. El panel de la izquierda se tiene que
   **ensanchar**. Volvé a **Canciones**: recupera su ancho.
2. Abrí un capítulo (por ejemplo `juan 3`). El centro muestra el **capítulo
   para leer**: una fila por versículo, con el número a la izquierda y el
   nombre de la versión arriba.
3. Con **Ctrl+clic** sumá una segunda versión: aparece **al lado**, en otra
   columna, con su nombre arriba. ¿Quedan bien alineadas las dos columnas y
   sus títulos?
4. **Clic** en un versículo: se proyecta. La fila queda **en rojo**. Las
   **flechas ← →** pasan de versículo y la fila roja lo sigue.
5. Con **«Ver antes de proyectar»** prendido: un clic lo marca **en azul** y
   lo muestra en PREVIEW; **doble clic** o **Enter** lo proyecta.
6. Un versículo largo con **Dividir** prendido: sale en varias filas
   seguidas. Mirá que se lea bien.
7. Las filas **◀ Anterior / ▶ Siguiente** del principio y del final: un clic
   abre el capítulo **sin proyectar**, como antes.
8. El botón **«📖 Lectura ⇄»** arriba de los versículos vuelve a las
   **tarjetas** (y dice «▦ Tarjetas ⇄»). Tocalo de nuevo y vuelve la lectura.
   Lo mismo desde **Ver → «La Biblia en su propia sección»**.
9. Cerrá y abrí el programa: tiene que recordar si lo dejaste en lectura o
   en tarjetas, y el ancho del panel si lo arrastraste.
10. Con una **canción** abierta, el centro sigue con las tarjetas de siempre.

## 2. Tanda 10: Multivista

1. El botón **⧉** al lado de LIVE · PREVIEW · ESCENARIO · TRANSMISIÓN (o
   **Ver → Multivista**) abre una ventana: el **público** grande a la
   izquierda; el **escenario** arriba a la derecha y la **transmisión (OBS)**
   abajo.
2. Proyectá una canción, un versículo, un video y una placa: las tres vistas
   tienen que seguir lo que pasa. La de OBS, igual que la pestaña TRANSMISIÓN.
3. Si la salida para OBS estaba apagada, abrir la Multivista la prende.
4. Agrandala, llevala a otro monitor si tenés, y cerrala. Al abrirla otra vez
   aparece en el mismo lugar y del mismo tamaño.
5. Con la Multivista abierta, tocá **⧉** otra vez: no abre una segunda, trae
   la que está.
6. Mirá si con la Multivista abierta el programa anda más lento (videos,
   transiciones). Es la PC del servicio: importa.

## 3. Tanda 10: atajos propios

1. **Ajustes → Atajos** (Ctrl+,): una lista con cada escenario, la pantalla
   de escenario, el cronómetro, el temporizador y la cuenta regresiva. Todos
   dicen **«Sin atajo»**.
2. Tocá el botón de **«Poner el escenario Predicador»** y apretá **Ctrl+2**.
   Tiene que decir «Listo». Hacé lo mismo con Cantantes y **Ctrl+1**.
3. Probá teclas que **no** tiene que dejar, y que diga por qué: **F1**, **F10**,
   **Ctrl+K**, **Ctrl+Z**, una letra sola (**B**), **Alt+B**. Y **Ctrl+1** en otra
   acción: tiene que decir que ya es el atajo de Cantantes.
4. **Esc** mientras espera la tecla: cancela sin cambiar nada.
5. Cerrá Ajustes y, en la ventana principal, apretá **Ctrl+1** y **Ctrl+2**:
   cambia el escenario (abajo lo dice). Probalo con la pantalla de escenario
   prendida.
6. Poné **F5** al cronómetro y **F6** a la cuenta regresiva (+30 s). Probalos
   con una cuenta corriendo.
7. Escribiendo en una caja de texto (el buscador de la Biblia, el texto
   rápido), **F5** igual tiene que andar, y las letras se escriben normal.
8. La **✕** saca un atajo. Cerrá y abrí el programa: los atajos siguen.

## 4. Tanda 10: bordes en el escenario

1. **Proyección → Editar los escenarios…**. Elegí un recuadro: abajo de
   «Negrita» está **Borde**. Tildá **Con borde**: aparece un marco.
2. Cambiá el **grosor** y el **color**. Destildá y volvé a tildar: vuelve con
   el grosor que tenía.
3. **«Poner este borde a todos»**: todos los recuadros quedan con el mismo
   borde. Desde uno sin borde, se lo saca a todos.
4. **Guardar** y mirá la pantalla de escenario (o la pestaña ESCENARIO): los
   bordes se ven como en el editor.
5. Tus escenarios guardados **no** tienen que haber cambiado. (Los de fábrica
   traen un borde gris en la letra y en la próxima, pero eso sólo se ve en
   una instalación nueva, sin escenarios guardados.)

## 5. Tanda 9: varios

1. **Texto rápido sobre una imagen o video de primer plano:** poné un anuncio
   de primer plano y proyectá un texto rápido. El fondo pasa a **negro** y se
   lee el texto. **Clear (F2)** saca el texto y **vuelve el medio** (un video,
   desde el principio). Mirá OBS en los dos momentos.
2. **Medios en PREVIEW:** con «Ver antes de proyectar» prendido, un clic en un
   fondo lo muestra en PREVIEW detrás de la diapositiva marcada, con una franja
   abajo y una **✕**. **Doble clic** o **Enter** lo pone. Proyectar la
   diapositiva marcada también lleva el fondo. Un anuncio de primer plano se
   ve solo en PREVIEW.
3. **Nombre de la iglesia:** escribilo en Ajustes → Actualizaciones y abrí
   «Enviar comentarios»: tiene que estar el mismo. Y al revés.
4. **Alto de los paneles:** arrastrá la línea entre el recuadro LIVE/PREVIEW y
   las pestañas de abajo; con los recuadros separados, también la que hay
   entre LIVE y PREVIEW. Cerrá y abrí: se recuerda. «Ver → Volver al diseño
   original» las vuelve a como estaban.

## 6. Tanda 8: cuenta regresiva

1. **Proyección → Cuenta regresiva…**: elegí **dónde sale** (pantalla y OBS,
   sólo pantalla, sólo OBS) y comprobá cada una.
2. **Estilos** con vista previa (Clásico, Grande, Elegante, Moderno, Neón,
   Sobrio), y el color y la letra del texto y del número.
3. **Fondo:** el que está, el logo, o uno de la biblioteca (con miniatura). En
   OBS, la casilla «En la transmisión, también con el fondo».
4. Mientras corre, la **barrita abajo a la derecha**: pausar, −10 s, +10 s,
   +30 s, +1 min, ⚙ y ✕. «Cambiar sin reiniciar» en la ventana no toca el
   tiempo.

## 7. Tanda 7: ver y ajustar la transmisión

1. Pestaña **TRANSMISIÓN**: muestra lo mismo que OBS. Si la salida estaba
   apagada, se prende.
2. Una **foto con zoom o corrida** (Propiedades del medio) se ve igual en OBS
   que en el proyector.
3. **Transmisión → Estilos de la transmisión… → Transiciones:** plantillas
   (Ágil, Suave, Elegante…), «▶ Ver cómo queda», y entrada, cambio y salida
   por separado. Mirá que en OBS se vean como las elegiste, también al pasar
   de una canción a la Biblia.

## Si algo falla

Anotá qué hiciste, qué esperabas y qué pasó. **Ayuda → Enviar comentarios**
manda el resumen de uso, con los errores, si querés.
