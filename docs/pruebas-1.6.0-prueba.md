# Qué probar en la 1.6.0 de prueba.4 (2/12/2026)

Instalador: `dist\EcclesiaCast-1.6.0-prueba.4-setup.exe`. No está publicado en
ningún lado. Se instala encima de la `1.6.0-prueba.3`, la `.2`, la `.1` o la 1.5.0.

Trae todo lo de la prueba.3 más **cuatro arreglos y mejoras nuevos** (sección 0).

**Nada de esto se probó con el programa abierto.** Compila y pasan las 1908
pruebas automáticas (más 3 de pantallas WPF sin ventana), pero ninguna de estas
pantallas se usó con el mouse. Lo esperable es encontrar detalles: anotá lo que
veas raro, con una foto si se puede.

## Antes de instalar

1. **Hacé una copia de la biblioteca:** Archivo → «Guardar una copia de la
   biblioteca…».
2. Si usás OBS, tenelo abierto con la fuente de `/salida`: varias pruebas
   comparan lo que se ve ahí.

## 0. Nuevo en la prueba.4

### 0.1 Ver la transmisión (pestaña TRANSMISIÓN y Multivista)

Antes la pestaña TRANSMISIÓN y el cuadro «TRANSMISIÓN · OBS» de la Multivista
se veían **negros** aunque OBS recibiera bien.

1. Abrí la pestaña **TRANSMISIÓN**. Proyectá una canción: tiene que verse la
   misma letra que en OBS, no negro.
2. Abrí la **Multivista**: el cuadro «TRANSMISIÓN · OBS» tiene que mostrar lo
   mismo que la pestaña y que OBS.
3. Poné una imagen o un video en pantalla y mirá que se vean en los dos lugares.
4. En la Multivista, el botón **⧉** tiene que abrir **LIVE y PREVIEW separados**,
   junto a Siguiente · Escenario · Transmisión (cuatro recuadros, no uno
   mezclado).

### 0.2 Biblia en lectura y panel

1. **Número cortado:** con «Dividir versículos largos» encendido, elegí un
   versículo largo (ej. un Salmo). El número tiene que leerse entero
   («6:14 (1/2)»), sin cortarse.
2. **Primer versículo después de «SIGUIENTE»:** leé hasta el final de un
   capítulo (ej. Juan 1 → Juan 2). En la lista, el **2:1 tiene que aparecer
   primero** y la fila «SIGUIENTE» no debe quedar antes que él.
3. **Flechas ↑ ↓:** con la lectura abierta, ↑ y ↓ cambian de versículo igual
   que ← y →. Ahora hacé foco en una lista, un desplegable o una caja de
   texto: ahí las flechas **no** tienen que cambiar el versículo.
4. **Libros con colores:** Ver → «Libros de la Biblia con colores». La lista de
   libros toma los colores de la grilla. Cerrá y abrí el programa: queda
   recordado.
5. **Ocultar grillas:** Ver → activar «Ocultar Capítulos y Versículos con la
   lectura abierta» (viene apagado). Con la lectura abierta, la grilla de la
   izquierda deja el lugar a los libros y el centro lista los versículos. Al
   cerrar la lectura, vuelve todo como estaba. Apagada la opción, todo igual
   que antes.
6. **El centro sigue a la pestaña:** abrí una canción y un capítulo de la
   Biblia. Pasá de la pestaña Canciones a Biblia y de vuelta: el centro tiene
   que cambiar solo a la última canción / al último capítulo que tenías.

### 0.3 Escenario y cuenta regresiva

1. **Relleno del escenario:** Proyección → «Editar los escenarios…». En un
   recuadro, probá el relleno **sólido**, **degradé** (de arriba a abajo) y
   **«el mismo color del borde»**, con la opacidad. Mirá que la vista y la
   pantalla del escenario lo muestren igual.
2. **Aviso de contraste:** poné letra blanca sobre relleno blanco (o letra del
   color del borde con relleno «mismo del borde»): el editor tiene que avisar
   que casi no se lee y ofrecer **«Ajustar el color de la letra»**; al
   aceptarlo, la letra pasa a blanco o negro, el que mejor se lea.
3. Un escenario que ya tenías guardado tiene que quedar **igual, sin relleno**.
4. **Acción al llegar a cero:** abrí la cuenta regresiva y, en «Cuando llega a
   cero», probá cada opción con una cuenta corta (10 segundos): un **video**,
   un **fondo**, un **anuncio**, el **logo**, **negro** y **no hacer nada**
   (queda el mensaje de cierre, como siempre). Tiene que salir lo elegido al
   llegar a cero y la cuenta detenerse ahí.
5. Cerrá y abrí el programa: la acción elegida queda **recordada**.
6. Sumale tiempo a la cuenta ya terminada: la acción tiene que esperar al
   **nuevo** cero.
7. Elegí un video o fondo y después sacalo de la biblioteca: al llegar a cero
   no debe pasar nada raro (queda el mensaje de cierre).

### 0.4 Buscador de canciones en internet

1. **Canciones → ➕ → «Buscar en internet…»**. Escribí **`15`**: en los
   resultados del himnario cada fila tiene que decir **«Himno · Himnos y
   Cánticos del Evangelio»** o **«Coro · …»** (el himno 15 y el coro 15).
2. **Importá** una canción. Tiene que verse claro que salió bien: un **cartel
   verde «✓ Importada»** en el centro de la letra, la fila marcada «✓ Importada» y
   el mensaje de abajo en **verde**.
3. Probá importar una que ya importaste y una de musica.com: el aviso tiene
   que seguir siendo claro, y la canción tiene que quedar en la biblioteca.

## Ya probado: prueba.3 y tandas 7 a 10 (2/12)

El himnario «Himnos y Cánticos del Evangelio» y las tandas 7 a 10 (Biblia en su
propia sección, Multivista, atajos propios, bordes en el escenario, varios de
la tanda 9, cuenta regresiva y ver y ajustar la transmisión) ya las probaste el
2/12. **Sólo volvé a mirar lo que cambió en la prueba.4:** la Multivista y la
pestaña TRANSMISIÓN (0.1), la Biblia en lectura (0.2), el editor de escenarios
y la cuenta regresiva (0.3) y la búsqueda en internet (0.4). El detalle de esas
pruebas está en el historial de este archivo (`git log -p docs/pruebas-1.6.0-prueba.md`).

## Si algo falla

Anotá qué hiciste, qué esperabas y qué pasó. **Ayuda → Enviar comentarios**
manda el resumen de uso, con los errores, si querés.
