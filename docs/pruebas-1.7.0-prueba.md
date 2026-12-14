# Qué probar en la 1.7.0 de prueba.2 (14/12/2026)

Instalador: `dist\EcclesiaCast-1.7.0-prueba.2-setup.exe`. No está publicado.
Trae todo lo que hay en main sin publicar (placas de nombre nuevas y panel LIVE con transiciones)
más las dos tandas de pantallas LED (rama `claude/led-screen-canvas-aspect-89bbfa`, todavía fuera
de main).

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
29. Los editores de diseño (temas, sermones, placas) siguen en 16:9: es a propósito.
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
