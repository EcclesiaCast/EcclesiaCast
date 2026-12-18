# Qué probar en la 1.7.0 de prueba.5 (17/12/2026)

Instalador: `dist\EcclesiaCast-1.7.0-prueba.5-setup.exe`. No está publicado.
Junta en una sola instalación todo lo que hay sin publicar: lo de main (placas de nombre nuevas,
panel LIVE con transiciones, seguridad del celular y de OBS), las pantallas LED y la tanda T
(prueba.1 a .4) y las tandas nuevas **U** (diseñar con la forma real), **V** (pestaña Placas) y
**W** (Propiedades del medio) y **X** (anuncios con QR).

**Qué probar primero:** las secciones H a L (puntos 66 a 109), que son lo nuevo. Las
secciones A a F (puntos 1 a 42) ya las probaste en la prueba.1 y .2 y salieron «ok»; la G (43 a 65)
es la tanda T de la prueba.4, que sigue sin probar. Alcanza con mirar de nuevo A a F rápido, para
ver que nada se rompió al juntar todo.

## A. Placas de nombre nuevas (lower thirds)

1. Pestaña Placas → «Estilo»: aparecen los ocho nuevos (Foto y degradé, Bloques, Tarjeta con foto, Evento, Mensaje de hoy, Canción, Redes con QR y Elegante) además de los que ya tenías.
2. Si ya tenías estilos propios guardados, siguen estando y los nuevos se suman a la lista (no se pierde ninguno).
3. Con un estilo que los usa, la pestaña muestra «Etiqueta» y «Enlace QR»; con uno que no los dibuja, no aparecen.
4. «Redes con QR»: poné un enlace en «Enlace QR» y escanealo con el celular desde la pantalla: abre la dirección correcta.
5. Los diseños con foto («Foto y degradé», «Tarjeta con foto»): elegí una imagen y se ve en la placa. Un video no se puede poner (sólo imagen).
6. Mostrá y sacá cada una en el proyector: la entrada y la salida se ven animadas y no tapan la letra ni la Biblia.
7. «✏ Diseñar…»: cambiá colores, letra, ícono, forma de la imagen, etiqueta, posición, entrada, salida y tamaño de toda la placa. La vista previa cambia al instante y el proyector sale igual al guardar.
8. «✏ Diseñar…» también en una placa clásica (de antes): el tamaño y los colores cambian igual.
9. OBS / transmisión: la placa sale igual que en el proyector, también después de cambiarle el tamaño.
10. Cerrá y abrí el programa: los estilos y lo que cambiaste en «Diseñar…» siguen ahí.

## B. Panel LIVE con transiciones

11. Con un tema que tenga fundido, pasá de una diapositiva a otra: el panel LIVE hace el mismo fundido que la pantalla de proyección (antes cambiaba de golpe).
12. Probá también con la Biblia y con una canción que tenga otra transición: LIVE y proyector se ven iguales.
13. Prendé «Modo PC de bajo rendimiento»: LIVE y proyector cortan de golpe, los dos.

## C. Pantalla LED: área de salida y patrón de prueba

14. Ajustes → Pantallas → «Pantalla LED»: tildá «La imagen ocupa sólo una parte de esta salida» y escribí 1152 de ancho y 768 de alto, desde la izquierda 0 y desde arriba 0.
15. Tocá el botón del patrón de prueba: en la LED tiene que verse el borde rojo entero, las cuatro esquinas, la grilla, el círculo redondo y el tamaño escrito en el medio.
16. Si falta un lado o el círculo sale ovalado, ajustá los números con ↑ y ↓ (de a 1; con Shift, de a 10) hasta que quede bien. Anotá qué números quedaron.
17. Cerrá Ajustes: el patrón se va. Si la salida estaba apagada antes de abrirlo, vuelve a quedar apagada.
18. Proyectá una canción, la Biblia, una foto y un video: todo sale dentro de la LED y lo que queda afuera de 1152×768 en la salida está negro.
19. El panel LIVE toma la misma forma (más angosto que 16:9).
20. Escribí un número absurdo (por ejemplo 5000 de ancho): el programa no lo deja salir de la pantalla.
21. Destildá la casilla: todo vuelve a ocupar la salida entera.
22. Cerrá y abrí el programa con la casilla tildada: los números siguen guardados para esa salida (y si tenés otra salida, como la de escenario, ésa no cambió).

## D. Pantalla LED: la letra con la forma de la pantalla

23. Con la LED en 1152×768: la letra de una canción sale más grande que antes y ocupa bien la pantalla (no una franja 16:9 achicada).
24. La Biblia, con un versículo largo: entra completo, y si el tema divide los versículos largos, los corta pensando en la forma de la LED.
25. Una placa de nombre y la placa «Elegante» (que va de lado a lado) se ven enteras y bien ubicadas en la LED.
26. La cuenta regresiva y un aviso en pantalla se ven enteros en la LED.
27. Las miniaturas de las diapositivas, PREVIEW, LIVE y el espejo de la pantalla de escenario tienen la misma forma que la LED.
28. Una canción con un diseño propio (cuadros dibujados en el editor): los cuadros se estiran a la pantalla pero la letra no cambia de tamaño. Que no quede nada cortado.
29. Los editores de diseño (temas, sermones, placas) siguen en 16:9: es a propósito. *(Ojo: con la tanda U esto cambió, ahora preguntan la forma; ver sección H.)*
30. OBS / transmisión sigue en 16:9 y se ve como antes.
31. Sin LED, en esta laptop (monitor común 16:9): todo se ve exactamente igual que en la 1.6.2.
32. Si tenés a mano un monitor 16:10 o la ventana flotante con otra forma: la letra y el fondo llegan de punta a punta.

## E. Lo de siempre

33. Instalá encima de la 1.6.2: canciones, Biblias, fondos, placas y ajustes siguen ahí.
34. Un servicio completo de punta a punta (canciones, Biblia, video, placas, celular): nada se traba ni se cierra.

## F. Agregado en la prueba.2: vista previa de «Propiedades del medio»

35. Con la LED puesta (1152×768), abrí las propiedades de un video o una foto: el rectángulo blanco tiene la forma de la LED (3:2), no 16:9.
36. Cambiá «Escala» entre Ajustar, Rellenar y Estirar: la vista previa muestra las barras, el recorte o el estirado tal como sale en la LED.
37. Con «Ajustar», cambiá el color de los bordes o elegí «(el mismo video, desenfocado)»: la vista previa cambia igual.
38. En un video, tocá «▶ Reproducir»: se mueve adentro del recuadro, sin sonido aunque el video tenga sonido y «Silenciar audio» esté destildado. «⏹ Detener» lo para.
39. Con el video reproduciéndose, cambiá zoom, correr, escala y desenfoque: se ve al instante sin que se corte.
40. Cambiá «Recorte del video»: arranca de nuevo desde el segundo nuevo.
41. Cerrá la ventana con el video reproduciéndose: no queda ningún sonido ni se traba nada, y el video de la pantalla no se toca.
42. Sin LED (casilla destildada), el recuadro vuelve a ser 16:9.

## G. Prueba.4 (16/12): tanda T, pantallas y transmisión

Instalador: `dist\EcclesiaCast-1.7.0-prueba.4-setup.exe`. Trae lo de la prueba.3 (el fondo
propio de la canción vuelve después de un video «encima de todo») y la tanda T.

**Dónde va la LED (punto 14)**

43. Ajustes → Pantallas → «Pantalla LED»: con la casilla tildada aparece «Dónde va», con nueve lugares (arriba, al medio y abajo; a la izquierda, al centro y a la derecha).
44. Con 1152×768, elegí «En el medio»: «Desde la izquierda» pasa a 384 y «Desde arriba» a 156 solos, y con el patrón de prueba la imagen queda centrada.
45. Con «En el medio» elegido, cambiá el ancho (por ejemplo a 1000): la imagen sigue centrada (los números de abajo cambian solos).
46. Escribí a mano un número que no sea ningún lugar (por ejemplo 10 desde la izquierda): la lista dice «Otro lugar (los números de abajo)».
47. «Arriba a la izquierda» deja 0 y 0, como estaba en la iglesia.

**El escenario con su forma (punto 27)**

48. Con la LED en 1152×768 y la pantalla de escenario en un monitor común (16:9): el escenario «Igual a la pantalla principal» ocupa todo el monitor, sin barras a los costados, y la letra se arma para esa forma.
49. Los escenarios «Cantantes» y «Predicador» se ven igual que antes en un monitor 16:9.
50. Si el monitor del escenario tiene otra forma (por ejemplo 4:3 o 16:10): los cuadros se estiran a todo el monitor y la letra no cambia de tamaño.
51. En Ajustes → Pantallas, con una pantalla de escenario elegida, aparece «Ajustar» arriba de la casilla. Elegí «La pantalla del escenario»: los números son los del escenario, aparte de los de la salida. Cambialos y fijate que la LED no se mueve.
52. Con «La pantalla del escenario» elegida, el botón del patrón de prueba lo muestra en el monitor del escenario (si estaba apagado lo prende, y al sacar el patrón lo vuelve a apagar).
53. Con un área en el escenario, la vista de los músicos va sólo en ese rectángulo y el resto queda negro.
54. La pestaña ESCENARIO del panel (y la Multivista) muestran el escenario con su forma, no con la de la LED.

**Transmisión horizontal o vertical (puntos 9 y 30)**

55. Transmisión → Salida para OBS o vMix…: aparece «Forma de la transmisión» con «Horizontal 16:9» (marcado, como siempre) y «Vertical 9:16».
56. Con «Horizontal», OBS se ve exactamente igual que antes (letra, placas, cuenta regresiva, fotos y videos).
57. Elegí «Vertical»: el texto de abajo pide ancho 1080 y alto 1920. En OBS, con la escena y la fuente de navegador en 1080×1920, la letra ocupa el ancho del celular y corta en más renglones.
58. Las placas de nombre (las clásicas y las nuevas, también «Elegante», que va de lado a lado) entran enteras en el ancho vertical.
59. Una foto o un video «encima de todo» en la transmisión vertical: llena el 9:16 según su «Escala» (Ajustar, Rellenar, Estirar).
60. Si la fuente de OBS queda en 1920×1080 con «Vertical»: la letra sale en una franja vertical en el medio (es para darse cuenta de que falta cambiar el tamaño).
61. La pestaña TRANSMISIÓN del panel y la Multivista se ven verticales al elegir «Vertical», y vuelven a 16:9 al elegir «Horizontal».
62. Con la salida en «Sólo la transmisión» y la transmisión vertical, el LIVE y las miniaturas toman la forma vertical.
63. La LED y el escenario no cambian al pasar la transmisión a vertical (y al revés: la LED en 3:2 no cambia la transmisión).
64. Cerrá y abrí el programa: la forma de la transmisión, el «Dónde va» y el área del escenario siguen guardados.

**Lo de la prueba.3**

65. Proyectá una canción con fondo propio, poné un video «encima de todo», sacalo y volvé a la canción: el fondo de la canción vuelve (no queda negro).

## H. Prueba.5: tanda U, diseñar con la forma real de la pantalla

Hace falta la LED puesta (1152×768) o una pantalla que no sea 16:9.

66. Abrí el diseño de una canción («Diseño de la canción»): el programa pregunta si diseñás en la forma de tu pantalla o en 16:9.
67. Elegí «la forma de mi pantalla»: el lienzo, la vista previa y las miniaturas tienen esa forma (3:2 con la LED).
68. Arriba del lienzo hay un aviso que dice en qué forma estás diseñando, con un botón para cambiarla. Cambiala: el lienzo cambia al instante y no se pierde nada de lo escrito.
69. Cerrá el editor y abrilo otra vez en esa misma canción: ya no pregunta, usa lo que elegiste.
70. Abrí otra canción: pregunta de nuevo (cada canción guarda su respuesta).
71. Lo mismo con un sermón («Diseño del sermón») y con su galería de diseños: las tarjetas se dibujan con la forma elegida.
72. Los editores de temas y de placas: preguntan la forma al abrirlos.
73. El título de la ventana de diseño dice el nombre de la canción o del sermón que estás editando.
74. Proyectá una canción diseñada en la forma de la pantalla: sale como en el editor, sin cortes ni barras.
75. Con la pantalla en 16:9 (o la LED apagada): no cambia nada y no hace falta responder nada raro.

## I. Prueba.5: tanda V, pestaña Placas

76. «Etiqueta» y «Enlace QR» están debajo del estilo, antes de los botones Mostrar y Guardar.
77. Toda la pestaña se desplaza junta con la rueda del mouse: lo que escribís y las placas guardadas, un solo bloque (no dos scrolls).
78. Hay una vista previa de la placa con la forma de la salida (3:2 con la LED), y un control «Tamaño».
79. Cambiá «Tamaño» de una placa: se ve al instante en la vista previa, y al mostrarla en el proyector sale con ese tamaño.
80. Guardá esa placa, escribí otra con otro tamaño, y volvé a cargar la primera: conserva su tamaño (cada placa guarda el suyo).
81. Cambiar el «Tamaño» de una placa no cambia el estilo ni las otras placas que usan el mismo estilo.
82. Ponele un enlace QR a una placa que tenía imagen: la imagen se saca. Elegí una imagen en una que tenía QR: el QR se saca. Nunca quedan los dos.
83. En «✏ Diseñar…» el tamaño de la placa sigue siendo el del estilo entero (no el de la placa que tenés abierta).

## J. Prueba.5: tanda W, Propiedades del medio

84. Clic derecho en una foto → Propiedades: en «Color» hay brillo y tinte propios de ese medio.
85. Subí el brillo de esa foto: se ve más clara en la pantalla, en PREVIEW, en LIVE y en la tarjeta. Otra foto no cambia.
86. El brillo propio se suma al de la pestaña de fondos: probá los dos.
87. Lo mismo con un video: brillo y tinte propios.
88. Todos los medios que ya tenías arrancan en cero: ninguno cambió de color solo después de actualizar.
89. «Al borde»: los cuatro botones (izquierda, derecha, arriba, abajo) pegan la imagen contra ese borde de la vista previa.
90. Con la imagen más chica que el recuadro («Ajustar» con zoom bajo), arrastrala con el mouse: al acercarse al centro o a un borde la sostiene (imán) y aparecen líneas guía.
91. Soltá la imagen contra un borde: queda pegada; en la pantalla sale igual que en la vista previa.
92. «Reencuadrar» sigue devolviendo la imagen al centro.

## K. Prueba.5: celular y OBS (seguridad)

93. Abrí el control desde el celular escribiendo la IP de la PC (como siempre): entra y funciona todo.
94. También entra con el nombre de la PC y con «localhost» desde la misma PC.
95. Salida de OBS (/salida y las demás) en una fuente de navegador de OBS, con la IP: sigue andando.
96. Con un PIN equivocado cinco veces seguidas desde el celular: queda bloqueado un rato; con el PIN correcto después del bloqueo, entra.
97. Un celular que ya había entrado antes de actualizar sigue funcionando sin pedir el PIN otra vez.
98. Acertar el PIN de OBS no desbloquea el del celular (si tenés los dos con PIN).
99. Si tenías puesta otra dirección (un nombre del router) en vez de la IP: ahora no entra; con la IP o el nombre de la PC sí.

## L. Prueba.5: tanda X, anuncios con QR (en Sermones)

100. Pestaña Sermones → **➕ QR** (o Edición → «Nuevo anuncio con QR…»): pide un título, un texto corto (opcional) y un enlace o texto para el QR; al costado se ve cómo queda.
101. Creá «Tiempo de ofrendas» con el enlace de la iglesia: queda como un sermón con ese nombre, listo para proyectar.
102. Proyectalo y escaneá el QR con el celular desde la pantalla: abre el enlace correcto. El QR se ve oscuro sobre blanco, con su margen, y es grande.
103. En la transmisión (OBS) salen el título, el texto y, debajo, el QR.
104. Tildá «Guardar este QR para usarlo de nuevo» con un nombre («QR de ofrendas»): en un anuncio nuevo lo elegís de la lista sin escribir el enlace.
105. «Borrar» un QR guardado lo saca de la lista; las diapositivas que ya lo usaban siguen igual.
106. 🎨 Diseño del anuncio: aparecen primero **QR · Ofrenda**, **QR · Bienvenida**, **QR · Aviso claro** y **QR · Noche**. Probá los cuatro: el título se lee y el QR sigue oscuro sobre blanco.
107. Los otros diez diseños de sermón también acomodan el QR sin taparlo.
108. En el editor del anuncio, doble clic sobre el QR: se cambia el enlace; título y texto se cambian con doble clic como siempre.
109. Dentro de un sermón que ya tenés: agregá una diapositiva → «Anuncio con QR…»: se suma con su QR y las demás no cambian.
