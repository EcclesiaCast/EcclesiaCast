# Contribuir a EcclesiaCast

¡Gracias por querer ayudar! EcclesiaCast es software libre (GPL-3.0) hecho para
que cualquier iglesia pueda proyectar sus servicios sin pagar licencias.

## Antes de programar, hablemos

EcclesiaCast tiene un orden: hay un plan, tareas en curso y cosas que decidimos
no hacer. Respetamos el tiempo y el trabajo de todos, y esperamos el mismo
respeto por el nuestro.

1. **Contanos tu idea antes de programarla**, en un
   [issue](https://github.com/EcclesiaCast/EcclesiaCast/issues) o a
   somos.ecclesiacast@gmail.com.
2. **Esperá nuestra respuesta.** Puede ser «sí», «más adelante» o «no va con el
   proyecto».
3. **Con el OK, mandá cambios chicos**, de un solo tema y probados. Los pull
   requests están limitados a colaboradores: cuando aprobemos tu idea, te
   decimos cómo mandarla.

Lo que llegue sin haberlo hablado puede no aceptarse y descartarse, aunque esté
bien hecho.

## Si hacés tu propia versión

La licencia lo permite. Te pedimos que:

- Se siga llamando **EcclesiaCast, con un agregado tuyo**: «EcclesiaCast-Pepito»,
  «EcclesiaCast-Fénix». Así se sabe de dónde sale y que no es la oficial.
- Digas que el programa original está en <https://ecclesiacast.org>.
- Atiendas vos las consultas y las fallas de esa versión.

Los detalles están en [MARCA.md](MARCA.md).

## Poner el proyecto en marcha

Necesitás **Windows** y el **SDK de .NET 8**:

```bash
git clone https://github.com/EcclesiaCast/EcclesiaCast.git
cd EcclesiaCast
dotnet build
dotnet test
dotnet run --project src/EcclesiaCast.App
```

No hace falta instalar VLC: las librerías de video vienen en un paquete NuGet.

## Cómo está organizado

| Proyecto | Qué contiene |
|---|---|
| `EcclesiaCast.Core` | Dominio puro: canciones, Biblia, temas, medios, playlists y el `PresentationService`. **Sin dependencias de UI**, y es donde viven los tests. |
| `EcclesiaCast.Data` | Persistencia con SQLite + EF Core, importadores y migraciones. |
| `EcclesiaCast.App` | La interfaz WPF: ventana del operador, ventana de salida, editores. |

Dos reglas que sostienen el diseño:

1. **Todo lo que se proyecta pasa por `PresentationService`.** Es el único que
   sabe qué está en vivo; la ventana de salida y los previews solo escuchan su
   evento `Changed`. Así es imposible que el operador vea algo distinto de lo
   que ve la congregación.
2. **El dominio no conoce WPF.** Si algo se puede resolver en `Core`, va en
   `Core` y se cubre con tests.

## Estilo

- **Código y commits en inglés**; la interfaz, en español.
- Comentá el *por qué*, no el *qué*: el código ya dice qué hace.
- Antes de abrir un PR: `dotnet build` y `dotnet test` en verde.

## Buenas primeras contribuciones

También estas: avisanos antes de empezar, por si alguien ya está en eso.

- Importadores de otros formatos de canciones (OpenSong, OpenLyrics).
- Traducciones de la interfaz.
- Reportar bugs con pasos para reproducirlos — son muy valiosos.

## Reportar un problema

Abrí un [issue](https://github.com/EcclesiaCast/EcclesiaCast/issues) contando
qué esperabas, qué pasó y cómo reproducirlo. Si la app falló, adjuntá el log de
`%APPDATA%\EcclesiaCast\logs\`.
