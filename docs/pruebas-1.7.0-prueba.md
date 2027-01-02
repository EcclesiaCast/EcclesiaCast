# Qué probar en la 1.7.0 de prueba.5 (17/12/2026)

Instalador: `dist\EcclesiaCast-1.7.0-prueba.5-setup.exe`. No está publicado.
Junta en una sola instalación todo lo que hay sin publicar: lo de main (placas de nombre nuevas,
panel LIVE con transiciones, seguridad del celular y de OBS), las pantallas LED y la tanda T
(prueba.1 a .4) y las tandas nuevas **U** (diseñar con la forma real), **V** (pestaña Placas) y
**W** (Propiedades del medio) y **X** (anuncios con QR).

**Qué falta probar:** las secciones H a L (puntos 66 a 109). Las secciones A, B, C, D y F (1 a 42)
salieron «ok» en la prueba.1 y .2, y la G (43 a 65, tanda T) también salió «ok» en la prueba.4, así
que se sacaron de esta lista. Se dejó la E, por si algo se rompió al juntar todo. Los números de
los puntos no cambian.

## E. Lo de siempre

33. Instalá encima de la 1.6.2: canciones, Biblias, fondos, placas y ajustes siguen ahí.
34. Un servicio completo de punta a punta (canciones, Biblia, video, placas, celular): nada se traba ni se cierra.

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
