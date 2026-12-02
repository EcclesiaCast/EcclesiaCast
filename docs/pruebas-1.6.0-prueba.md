# Qué probar en la 1.6.0 de prueba.5 (2/12/2026)

Instalador: `dist\EcclesiaCast-1.6.0-prueba.5-setup.exe`. No está publicado en
ningún lado. Se instala encima de la `1.6.0-prueba.4` o cualquier anterior, y de
la 1.5.0.

Trae todo lo de la prueba.4 más los arreglos de lo que marcaste en ella (2.5 y
3.4) y la pestaña nueva de la cuenta regresiva.

**Nada de lo nuevo se probó con el programa abierto.** Compila y pasan las 1912
pruebas automáticas (más 3 de pantallas WPF sin ventana).

## Antes de instalar

1. **Hacé una copia de la biblioteca:** Archivo → «Guardar una copia de la
   biblioteca…».
2. Si usás OBS, tenelo abierto con la fuente de `/salida`.

## 0. Nuevo en la prueba.5

### 0.1 Capítulos con los versículos ocultos

1. Ver → activá **«Ocultar la grilla de Versículos con la lectura abierta»**.
2. Abrí un capítulo en lectura. A la izquierda tienen que quedar los **libros** y
   abajo los **capítulos**, a todo el ancho, sin la grilla de versículos.
3. Tocá otro capítulo: el centro pasa a ese capítulo.
4. Elegí otro libro: aparecen sus capítulos y podés elegir uno.
5. Con «Ocultar capítulos» (el botón sobre las fichas) se siguen ocultando, y con
   «Mostrar capítulos» vuelven.
6. Destildá la opción: vuelven capítulos y versículos, uno al lado del otro.

### 0.2 La cuenta regresiva y la letra no se pisan

1. Proyectá un versículo y empezá una cuenta regresiva: la letra tiene que
   **irse** y quedar sólo la cuenta.
2. Lo mismo con una canción.
3. Con la cuenta corriendo, proyectá una canción o un versículo: tiene que
   **irse la cuenta** (también los controles de abajo a la derecha).
4. Después de empezar una cuenta, apretá F2 (quitar texto) dos veces: la letra
   vieja **no** tiene que volver debajo de la cuenta.
5. Cuenta con **fondo «El logo»**: tiene que verse el logo con la cuenta encima.
6. **«Sólo transmisión»**: proyectá una canción y empezá la cuenta. El proyector
   sigue con la letra (podés pasar diapositivas y la cuenta no se corta); en OBS
   se ve la cuenta sin letra. Al detenerla, la letra vuelve a OBS.

### 0.3 Pestaña «Cuenta regresiva» (abajo a la derecha)

1. Está junto a Texto rápido, Notas, Música y Tiempos. Mirá que las pestañas
   entren bien y que, con el panel achicado, quede su ícono ⏳.
2. Tocá **5 min**: la cuenta sale con un solo clic.
3. Con la cuenta en marcha, en la misma pestaña: **⏸ / ▶**, **−10 s**, **+30 s**,
   **+1 min** y **✕ Detener**.
4. Escribí otros minutos (ej. `7`) y **«min ▶»**; después una hora (ej. `20:30`) y
   **«hora ▶»**.
5. Cambiá el **texto de arriba**, el **mensaje al llegar a cero**, el **estilo**,
   el **fondo** y **dónde sale**, y empezá otra: tiene que salir así.
6. **«Y además, al llegar a cero»** → «Ir a negro», con 1 min: al terminar, negro.
7. **«Todas las opciones…»**: elegí un video para el final y proyectá. Volvé a la
   pestaña: el video tiene que figurar en «al llegar a cero».
8. Cerrá y abrí el programa: la pestaña recuerda lo último que usaste.

### 0.4 Importar PowerPoint (archivos de prueba)

Los archivos están en `dist\pruebas-powerpoint\`. Antes, abrí los dos que dicen
«(guardar como ppt)» en PowerPoint, F12 → «Presentación de PowerPoint 97-2003», y
sacales el «(guardar como ppt)» del nombre.

1. **Canciones → «Importar canciones desde PowerPoint…»** y elegí los cinco (los
   tres `.pptx` y los dos `.ppt`). La lista tiene que mostrar los cinco, con 👁
   para mirar cada uno.
2. **Al amanecer:** cuatro diapositivas con `Verso 1`, `Coro`, `Verso 2`, `Coro`.
3. **123 - Camino contigo:** tres diapositivas; la oculta y los números de página
   no entran.
4. **Río de paz:** el artista queda «Ministerio de Prueba». Es esperable (hoy) que
   la portada entre como primera diapositiva y que «Estrofa 1» y «Coro» queden
   escritos en la letra: decime si te molesta.
5. **Los dos `.ppt`:** tienen que entrar como los demás, y PowerPoint no tiene que
   quedar abierto.

## Ya probado: prueba.4 y anteriores (2/12)

Probaste el 2/12 la prueba.4: ver la transmisión, Biblia en lectura, relleno del
escenario, acción al llegar a cero y buscador de canciones en internet. Todo bien
salvo los capítulos ocultos (2.5) y la cuenta sobre la letra (3.4), que son lo de
arriba. De antes: el himnario y las tandas 7 a 10. El detalle está en el
historial de este archivo (`git log -p docs/pruebas-1.6.0-prueba.md`).

## Si algo falla

Anotá qué hiciste, qué esperabas y qué pasó. **Ayuda → Enviar comentarios**
manda el resumen de uso, con los errores, si querés.
