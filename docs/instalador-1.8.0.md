# El instalador de la 1.8.0 (las dos interfaces)

Instala la interfaz nueva como **EcclesiaCast** y deja la de siempre como **EcclesiaCast (interfaz anterior)**,
sólo en el menú Inicio. Las dos usan la misma biblioteca, los mismos ajustes y la misma carpeta.

## Cómo se arma

```powershell
.\installer\armar-dos-interfaces.ps1 -Version 1.8.0
iscc /DInterfaces=ambas /DAppVersion=1.8.0 installer\EcclesiaCast.iss
```

El flujo `release.yml` lo hace solo desde la 1.8.0. Con un número menor arma WPF sola, con los mismos comandos
de siempre; sin `/DInterfaces`, el instalador también es el de siempre.

- **El programa nuevo se llama `EcclesiaCast.App.exe`**, el nombre que siempre tuvo. Así siguen sirviendo los
  accesos directos (también los de la barra de tareas y los de Inicio que alguien haya hecho), el permiso del
  firewall y las actualizaciones de las versiones ya instaladas. El de siempre pasa a `EcclesiaCast.Anterior.exe`.
- **Van en la misma carpeta y comparten los archivos.** Si alguna vez trajeran versiones distintas de una pieza, el
  armado se corta y dice cuál. Cinco archivos de .NET son distintos a propósito: queda el de WPF, que es más completo.
- **Firma:** si algún día se prende SignPath, hay que crear ahí la configuración `app-exes`
  (`.signpath/artifact-configuration-apps.xml`), que firma los dos programas.

| Instalador | Tamaño |
|---|---|
| El actual (1.7.0-prueba.9, WPF) | 172 MB |
| **1.8.0 con las dos** | **134 MB** |
| La nueva sola (tanda 34) | 107 MB |

Es más chico aunque lleve dos programas porque ya no van VLC ni el reconocimiento de voz para procesadores x86 y ARM,
que nunca se usaban (el programa es sólo x64). La interfaz anterior suma 27 MB. Al actualizar, esos archivos viejos
se borran y se liberan unos 185 MB del disco.

## Qué pasa al actualizar

- Desde adentro de la 1.6.2 o la 1.7.0: baja el mismo archivo de siempre, se cierra, instala y **abre la nueva**. Si se
  actualiza desde la interfaz anterior, también se abre la nueva.
- Las opciones que se eligieron la vez pasada (Biblias, fondos, acceso en el escritorio) se respetan.
- Se puede cancelar hasta tocar «Instalar». Después no: a medio copiar, el programa quedaría roto.
- La biblioteca no la toca nunca el instalador, ni al desinstalar.
- La primera vez que la interfaz **anterior** use el celular o el OBS de otra computadora, Windows puede volver a pedir
  permiso para la red, porque su archivo cambió de nombre.

## Volver atrás

1. **Lo más simple: abrir «EcclesiaCast (interfaz anterior)».** No hay que desinstalar ni restaurar nada. No pueden estar
   las dos abiertas: la segunda trae al frente la primera, o avisa que ya está abierto.
2. **A la 1.7.0:** la biblioteca es la misma. Conviene desinstalar la 1.8.0 e instalar la 1.7.0. Si se instala
   encima también funciona, pero queda el acceso «interfaz anterior», que abre la misma 1.7.0.
3. **A la 1.6.2:** abre la biblioteca ya actualizada y puede leer y guardar (se probó con su propio código). No muestra lo
   que no conoce, como la letra para destacar. El brillo y el tinte de los medios quedan en cero: los borró la 1.7.0.
4. **Si hiciera falta la biblioteca de antes:** al actualizar desde el programa queda una copia en
   `%APPDATA%\EcclesiaCast\respaldos\antes-de-1.8.0.db`, sin lo que se haya hecho después. Bajando el instalador a mano
   esa copia no se hace: conviene guardar una antes desde Archivo.

La prueba `An_older_version_can_still_read_and_write_it` avisa si una migración futura rompe el punto 3.

## Retirar la interfaz anterior (tanda 34)

Se arma con `-Interfaces nueva` y `/DInterfaces=nueva`. Borra su acceso y los archivos que sólo usaba ella
(`installer/archivos-interfaz-anterior.txt`; esa lista se controla en cada armado). El resultado es idéntico a instalar la
nueva desde cero. **Ese archivo no se borra junto con el proyecto WPF:** hace falta mientras alguien pueda saltar desde
la 1.8. Sólo quedaría un acceso que el usuario haya copiado al escritorio o anclado por su cuenta.

## Pruebas a mano

En una PC o máquina virtual que **no** sea la de la iglesia, con una copia de la biblioteca.

1. Instalar la 1.6.2, abrirla, cargar una canción, anclarla a la barra de tareas y prender el control del celular (permitir
   en el firewall). Instalar la 1.8.0 encima. **Tiene que pasar:** el acceso anclado, el del escritorio y el de Inicio abren la nueva;
   la canción está; el celular entra sin que Windows vuelva a preguntar; en «Aplicaciones instaladas» hay un solo EcclesiaCast.
2. Lo mismo desde la 1.7.0.
3. En Inicio, abrir «EcclesiaCast (interfaz anterior)» con la nueva abierta, y al revés. **Tiene que pasar:** no se abren las dos.
4. Cambiar en cada una la pantalla de salida, un tema y el tamaño de los paneles, y pasar a la otra. **Tiene que pasar:** no se pierde nada.
5. Instalar con la nueva abierta y proyectando; repetir con la anterior abierta. **Tiene que pasar:** el instalador ofrece
   cerrarla, se cierra sola y termina bien.
6. Cancelar antes de «Instalar». **Tiene que pasar:** la versión que había sigue abriendo.
7. Actualizar desde adentro (necesita una versión publicada más nueva). **Tiene que pasar:** se cierra, instala y vuelve a abrirse, y se
   puede arrastrar un archivo desde el Explorador.
8. Proyectar un video y probar «seguir la canción» y YouTube en las dos.
9. Desinstalar. **Tiene que pasar:** desaparecen los dos accesos y la carpeta del programa; `%APPDATA%\EcclesiaCast` sigue entera, y al
   reinstalar está todo.
10. Instalar la 1.7.0 encima de la 1.8.0. **Tiene que pasar:** abre con la biblioteca.
