# Qué probar en la 1.6.0 de prueba.6 (2/12/2026)

Instalador: `dist\EcclesiaCast-1.6.0-prueba.6-setup.exe`. No está publicado en
ningún lado. Se instala encima de la `1.6.0-prueba.5` o cualquier anterior, y de
la 1.5.0.

Trae todo lo de la prueba.5 más dos cosas chicas.

**Lo nuevo no se probó con el programa abierto.** Compila y pasan las 1912
pruebas automáticas (más 3 de pantallas WPF sin ventana).

## 0. Nuevo en la prueba.6

### 0.1 Botón a la ventana de la cuenta regresiva

1. Abajo a la derecha, pestaña **«Cuenta regresiva»**: arriba de todo está
   **«⚙ Abrir la ventana de la cuenta regresiva…»**.
2. Tocalo: se abre la ventana completa. Cambiá algo y proyectá: sale así.
3. Con una cuenta en marcha, el botón sigue ahí y la ventana ofrece «Cambiar sin
   reiniciar».

### 0.2 Achicar la barra de arriba

1. Tocá la flechita **▴** a la izquierda de «EcclesiaCast»: la barra queda finita,
   sin el nombre, con los botones más chicos.
2. Con la barra achicada probá **Black, Clear, Logo y su ▾, Sin fondo, Temas,
   Escenario y su ▾, 📱, 🔍**, el selector de **Salida**, **↻** y **Poner en
   vivo / Apagar salida**. Todos tienen que andar igual.
3. Los desplegables (logo, escenario, salida): ¿se abren donde corresponde?
4. ¿Se leen bien los textos y los numeritos de los atajos (F1, F2…)? Si queda
   demasiado chico o demasiado grande, decime.
5. Cerrá y abrí el programa: la barra queda como la dejaste.
6. **▾** (o Ver → «Achicar la barra de arriba», destildar): vuelve a su tamaño.

## Ya probado: prueba.5 y anteriores (2/12)

Probaste el 2/12 la prueba.5 y salió todo bien: capítulos con versículos ocultos,
cuenta regresiva y letra, la pestaña nueva e importación de `.pptx` y `.ppt`. El
detalle de esas listas está en el historial de este archivo
(`git log -p docs/pruebas-1.6.0-prueba.md`).

## Si algo falla

Anotá qué hiciste, qué esperabas y qué pasó. **Ayuda → Enviar comentarios**
manda el resumen de uso, con los errores, si querés.
