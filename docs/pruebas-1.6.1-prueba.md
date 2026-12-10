# Qué probar en la 1.6.1 de prueba.5 (10/12/2026)

Instalador: `dist\EcclesiaCast-1.6.1-prueba.5-setup.exe`. No está publicado.
Trae la prueba.4 más las tandas A a F (tus respuestas del 9/12). Antes de probar,
guardá una copia de la biblioteca (💾).

## Sermones: todo dentro del editor (tandas A y B)

1. **Diseño y tema adentro del editor:** abrí «Editar sermón». Abajo están «Diseño del sermón…» y «Tema del sermón…». Al elegir un diseño, las diapositivas cambian enseguida y queda al guardar.
2. **Error de pasaje más claro:** «Versículos de la Biblia…» con «Salmo 170». Tiene que decir que Salmos tiene 150 capítulos y dejarte corregirlo.
3. **Orden de los puntos separados:** una diapositiva con 3 puntos. Separá primero el 3 y después el 2. Tiene que quedar: puntos, 2, 3.
4. **Restablecer diapositiva:** cambiá una diapositiva del sermón (letra, lugar, color) y usá «Restablecer diapositiva». Tiene que volver a su formato con el diseño del sermón, sin borrar lo escrito.
5. **Versículos con formato a elegir:** «Versículos de la Biblia…» ahora pregunta el formato. Probá «el del sermón» (con su diseño, la cita aparte) y «el de la Biblia» (como desde la pestaña Biblia, con la cita abajo).
6. **Pestaña «Versículos» del editor** (a la derecha, al lado de Texto y Caja): muestra cada pasaje con sus diapositivas. Probá:
   - corregir el texto de un versículo;
   - sacar una diapositiva y sacar un pasaje entero;
   - agregar otro pasaje desde ahí;
   - «＋1 antes», «＋1 después» y «Extender…» (de «Juan 2:3-7» a «Juan 2:1-10»);
   - cambiar el formato del pasaje entre sermón y Biblia: el texto que corregiste no se tiene que perder.
7. Los versículos que agregaste con la prueba.4 también tienen que aparecer en esa pestaña.
8. **Copiar formato:** clic derecho en una diapositiva → «Copiar formato». Después, en otra del mismo tipo, «Pegar formato», y también «Pegar formato en todas las de…». Pasan los cuadros, la letra, los colores y los lugares; el texto no cambia. Probalo en la grilla y en la lista del editor.
9. En el editor, «Aplicar formato a las de este tipo» con una diapositiva elegida: título a títulos, versículo a versículos, puntos a puntos. Las de otro tipo no tienen que cambiar.

## La grilla del centro (tanda C)

10. **Las tarjetas se ven como la pantalla:** en una canción con líneas largas, los cortes de renglón de la tarjeta tienen que ser los mismos que en EN VIVO, y atrás tiene que ir el fondo. Mirá también un sermón (con sus cuadros) y un capítulo de la Biblia.
11. Abrí un capítulo largo (Salmo 119) y una canción larga: ¿la grilla anda fluida en la notebook?
12. **Supr** borra la diapositiva elegida en canciones y sermones. Con el orden trabado (🔒) tiene que preguntar antes. Escribiendo en un cuadro, Supr borra letras y nada más.
13. Clic derecho en una diapositiva: tiene que estar **Duplicar** y **Eliminar**.
14. **Arrastrar** una diapositiva a otro lugar en una canción y en un sermón. Con el orden trabado no se tiene que poder.
15. **Candado aparte:** destrabá el orden en un sermón y andá a una canción. La canción tiene que seguir trabada, y al revés también.
16. **Foco:** después de mover, duplicar, pegar o borrar, la grilla se queda en esa diapositiva (o en la de al lado si la borraste), no vuelve al principio.

## Transmisión (tanda D)

17. Transmisión → Estilos de la transmisión…: hay una pestaña **Sermones**. Cambiale la letra o el color y mirá que en OBS cambie el sermón y no las canciones.
18. La dirección nueva `/salida/sermones` en OBS muestra sólo los sermones.
19. Transmisión → Salida para OBS o vMix…: la primera vez aparece un **aviso** que cuenta el cambio. La segunda vez ya no aparece.
20. En esa ventana, destildá por ejemplo canciones y placas. En `/salida` ya no tienen que salir, y el resto sí. Las direcciones separadas (`/salida/canciones`, etc.) siguen funcionando igual.

## Varios (tanda E)

21. **Ventana maximizada:** cerrá el programa maximizado y abrilo: abre maximizado. Dejalo sin maximizar, en otro tamaño, cerralo y abrilo: tiene que abrir con ese tamaño y en ese lugar.
22. **YouTube con sonido:** bajá un video de YouTube y proyectalo: tiene que sonar. Uno bajado antes se arregla con «🔇 Sin sonido» debajo del EN VIVO.
23. **Pixabay:** buscá videos y dejá el mouse sobre uno: se reproduce sin sonido en la tarjeta, y al sacar el mouse vuelve la miniatura. **Ojo:** esto necesita el servicio nuevo pegado en Cloudflare (`servicios/api/worker.js`). Si todavía no lo pegaste, queda la miniatura y nada más.

## Restaurar una copia (tanda F)

24. Archivo → Restaurar con la copia que guardaste al principio. Tenés que poder elegir qué traer (canciones, sermones, Biblias, temas, playlists y cada pestaña de medios) y si se **suma** o **reemplaza**.
25. Con «sumar», lo que ya tenés con el mismo nombre aparece aparte para elegir: traer como copia, reemplazar el tuyo o no traerlo. Los iguales vienen marcados para no traerlos, y hay un botón para todos.
26. Las imágenes y los videos que chocan se muestran con miniatura, fecha y peso.
27. El resumen de la copia cuenta los sermones aparte de las canciones.
28. Después de restaurar con «reemplazar», todo lo de la copia está y los medios abren (incluso en un programa recién instalado).
