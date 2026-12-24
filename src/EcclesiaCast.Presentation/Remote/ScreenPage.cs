namespace EcclesiaCast.Presentation.Remote;

/// <summary>
/// «/salida/pantalla»: the picture of the output window, for a church that
/// wants in its stream what the congregation sees, background and design
/// included. It draws the pictures the program sends; it composes nothing.
/// </summary>
public static class ScreenPage
{
    public const string Html = """
        <!doctype html>
        <html lang="es">
        <head>
          <meta charset="utf-8">
          <title>EcclesiaCast — Pantalla completa</title>
          <style>
            html, body { margin: 0; height: 100%; background: #000; overflow: hidden; }
            canvas { display: block; width: 100%; height: 100%; object-fit: contain; }
          </style>
        </head>
        <body>
          <canvas id="screen" width="16" height="9"></canvas>
          <script>
            var pin = new URLSearchParams(location.search).get('pin') || '';
            var canvas = document.getElementById('screen');
            var context = canvas.getContext('2d');
            var version = 0;
            var refused = 300;

            function later(ms) { setTimeout(poll, ms); }

            function poll() {
              var wait = 500;
              fetch('/api/pantalla?pin=' + encodeURIComponent(pin) + '&v=' + version)
                .then(function (r) {
                  // A wrong PIN asked for quickly would get this PC locked out.
                  if (r.status === 403 || r.status === 429) {
                    wait = refused = Math.min(refused * 2, 10000);
                    return null;
                  }
                  if (!r.ok) return null;
                  refused = 300;
                  wait = Number(r.headers.get('X-Wait')) || 125;
                  if (r.status === 204) return null;
                  var next = Number(r.headers.get('X-Version'));
                  return r.blob().then(function (blob) {
                    if (!blob.size) {
                      context.clearRect(0, 0, canvas.width, canvas.height);
                      version = next;
                      return null;
                    }
                    return createImageBitmap(blob).then(function (picture) {
                      if (canvas.width !== picture.width || canvas.height !== picture.height) {
                        canvas.width = picture.width;
                        canvas.height = picture.height;
                      }
                      context.drawImage(picture, 0, 0);
                      picture.close();
                      version = next;
                    });
                  });
                })
                // The computer went away: the last picture stays.
                .catch(function () { })
                .then(function () { later(wait); });
            }

            poll();
          </script>
        </body>
        </html>
        """;
}
