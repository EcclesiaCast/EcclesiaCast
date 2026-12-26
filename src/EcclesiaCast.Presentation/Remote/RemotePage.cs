using EcclesiaCast.Core.Media;

namespace EcclesiaCast.Presentation.Remote;

/// <summary>
/// The page the phone loads. One self-contained file — no CDN, no build step —
/// because it is served from the operator's laptop on a network that may well
/// have no internet at all. It polls the state twice a second and posts one
/// action at a time.
/// </summary>
internal static class RemotePage
{
    private const string OnTopSvg =
        "<svg class=\"ontop\" viewBox=\"0 0 16 16\" aria-label=\"§Remoto.Pagina.Encima§\"><path d=\"" + OnTopIcon.PathData + "\"/></svg>";

    /// <summary>The page in the language the program is in.</summary>
    internal static string Html => PageTexts.Fill(Template.Replace("__ONTOP__", OnTopSvg));

    private const string Template = """
        <!doctype html>
        <html lang="__LANG__">
        <head>
        <meta charset="utf-8">
        <meta name="viewport" content="width=device-width,initial-scale=1,viewport-fit=cover">
        <meta name="theme-color" content="#14161c">
        <title>EcclesiaCast</title>
        <style>
          *{box-sizing:border-box;-webkit-tap-highlight-color:transparent}
          body{margin:0;background:#14161c;color:#fff;font:16px/1.4 system-ui,-apple-system,"Segoe UI",sans-serif;
               padding:env(safe-area-inset-top) env(safe-area-inset-right) env(safe-area-inset-bottom) env(safe-area-inset-left)}
          header{padding:12px 14px;background:#1c1f27;border-bottom:1px solid #2a2e3a;
                 display:flex;align-items:center;gap:10px;position:sticky;top:0;z-index:5}
          header b{font-size:15px}
          .dot{width:10px;height:10px;border-radius:50%;background:#4a5266;flex:none}
          .dot.on{background:#c43b3b}
          main{padding:14px;max-width:720px;margin:0 auto}
          .card{background:#1c1f27;border:1px solid #2a2e3a;border-radius:10px;padding:14px;margin-bottom:12px}
          .label{font-size:11px;letter-spacing:.08em;color:#5b6070;text-transform:uppercase;margin-bottom:6px}
          .live{font-size:21px;font-weight:600;white-space:pre-wrap;word-break:break-word;min-height:1.4em}
          .next{font-size:15px;color:#9aa1b2;white-space:pre-wrap;word-break:break-word}
          .row{display:flex;gap:10px}
          .row>*{flex:1}
          button{font:inherit;color:#fff;background:#232630;border:1px solid #2a2e3a;border-radius:10px;
                 padding:16px 10px;cursor:pointer;touch-action:manipulation}
          button:active{background:#2f63c9}
          button.big{font-size:22px;font-weight:600;padding:26px 10px}
          button.on{background:#2f63c9;border-color:#2f63c9}
          button.live{background:#c43b3b;border-color:#c43b3b}
          .grid{display:grid;grid-template-columns:repeat(auto-fill,minmax(140px,1fr));gap:8px}
          .slide{text-align:left;padding:10px;font-size:13px;line-height:1.3}
          .slide .t{font-size:10px;color:#9aa1b2;margin-bottom:4px}
          .slide.live{background:#c43b3b;border-color:#c43b3b}
          .slide.live .t{color:#ffd9d9}
          .slide img{width:100%;display:block;border-radius:4px;background:#0b0d12;
                     aspect-ratio:16/9;object-fit:contain}
          .shot{width:100%;max-height:38vh;object-fit:contain;display:none;border-radius:6px;background:#0b0d12}
          .item{text-align:left;padding:12px;font-size:14px;margin-bottom:6px;width:100%}
          .status{font-size:12px;color:#5b6070;padding:4px 2px 20px}
          .pin{max-width:320px;margin:60px auto;text-align:center}
          .pin input{font-size:32px;letter-spacing:.4em;text-align:center;width:100%;padding:14px;
                     background:#232630;border:1px solid #2a2e3a;border-radius:10px;color:#fff}
          .err{color:#e08a8a;font-size:14px;min-height:1.3em;margin-top:10px}
          .hide{display:none}
          .split{display:flex;align-items:center;gap:10px;font-size:15px;padding:6px 0}
          .split input{width:22px;height:22px;margin:0}
          .splitrow{display:flex;gap:8px;margin:6px 0}
          .splitrow button{padding:10px 18px}
          .splitrow input{flex:1;min-width:0;font:inherit;text-align:center;background:#232630;color:#fff;
                          border:1px solid #2a2e3a;border-radius:10px}
          .splitrow input:disabled,.splitrow button:disabled{opacity:.4}
          .folders{display:flex;flex-wrap:wrap;gap:6px;margin:8px 0}
          .folders button{padding:10px 12px;font-size:14px}
          .ontop{width:12px;height:12px;fill:#f4b942;vertical-align:-1px;margin-left:6px}
          #onTopHint .ontop{margin:0 4px 0 0}
          #onTopHint.hide{display:none}
          .search input{width:100%;font:inherit;padding:12px 14px;background:#232630;border:1px solid #2a2e3a;
                        border-radius:10px;color:#fff}
          .hits{margin-top:8px;max-height:46vh;overflow-y:auto}
          .hit{display:block;text-align:left;padding:10px 12px;margin-bottom:6px;width:100%}
          .hit .h{font-size:14px;font-weight:600}
          .hit .d{font-size:12px;color:#9aa1b2;margin-top:2px}
          .none{font-size:13px;color:#5b6070;padding:6px 2px}
        </style>
        </head>
        <body>

        <div class="pin" id="pinView">
          <h2>EcclesiaCast</h2>
          <p style="color:#9aa1b2">§Remoto.Pagina.Pin§</p>
          <input id="pinInput" inputmode="numeric" pattern="[0-9]*" maxlength="4" placeholder="····">
          <div class="err" id="pinError"></div>
          <button style="margin-top:14px;width:100%" onclick="savePin()">§Remoto.Pagina.Entrar§</button>
        </div>

        <div id="app" class="hide">
          <header>
            <span class="dot" id="dot"></span>
            <b id="song">EcclesiaCast</b>
            <span style="flex:1"></span>
            <span id="stateLabel" style="font-size:12px;color:#9aa1b2"></span>
          </header>

          <main>
            <div class="card search">
              <input id="q" type="search" placeholder="§Remoto.Pagina.Buscar§" autocomplete="off"
                     enterkeyhint="search" oninput="searchSoon()">
              <div class="hits" id="hits"></div>
            </div>

            <div class="card">
              <div class="label" id="slideLabel">§Remoto.Pagina.EnVivo§</div>
              <div class="live" id="live"></div>
              <img class="shot" id="liveImg" alt="">
            </div>

            <div class="card">
              <div class="label">§Remoto.Pagina.Sigue§</div>
              <div class="next" id="next"></div>
              <img class="shot" id="nextImg" alt="">
            </div>

            <div class="row" style="margin-bottom:12px">
              <button class="big" onclick="cmd('prev')">◀</button>
              <button class="big" onclick="cmd('next')">▶</button>
            </div>

            <div class="row" style="margin-bottom:12px">
              <button id="bClear" onclick="cmd('clear')">Clear</button>
              <button id="bBlack" onclick="cmd('black')">Black</button>
              <button id="bLogo" onclick="cmd('logo')">Logo</button>
            </div>

            <div class="row" style="margin-bottom:12px">
              <button onclick="cmd('nobackground')">§Remoto.Pagina.SinFondo§</button>
              <button id="bOutput" onclick="cmd('output')">§Remoto.Pagina.Salida§</button>
            </div>

            <div class="row" style="margin-bottom:12px">
              <button id="bMedias" onclick="toggleMedias()">§Remoto.Pagina.Medios§</button>
            </div>

            <div class="card hide" id="mediaCard">
              <div class="label">§Remoto.Pagina.TocaUno§</div>
              <div class="folders hide" id="mediaTabs"></div>
              <div class="none hide" id="onTopHint">__ONTOP__ §Remoto.Pagina.CarpetasEncima§</div>
              <div id="mediaList"></div>
            </div>

            <div class="card hide" id="presCard">
              <div class="label">§Remoto.Pagina.Presentaciones§</div>
              <div id="presList"></div>
            </div>

            <div class="card hide" id="splitCard">
              <div class="label">§Remoto.Pagina.Biblia§</div>
              <label class="split"><input type="checkbox" id="splitOn" onchange="splitToggled()"> §Remoto.Pagina.Dividir§</label>
              <div class="splitrow">
                <button onclick="splitStep(-10)" aria-label="§Remoto.Pagina.MenosCaracteres§">−</button>
                <input type="number" id="splitChars" min="50" max="500" step="10" inputmode="numeric"
                       onchange="splitTyped()" aria-label="§Remoto.Pagina.MaximoCaracteres§">
                <button onclick="splitStep(10)" aria-label="§Remoto.Pagina.MasCaracteres§">+</button>
              </div>
              <div class="none">§Remoto.Pagina.MaximoAyuda§</div>
            </div>

            <div class="card">
              <div class="label">§Remoto.Pagina.Diapositivas§</div>
              <div class="grid" id="slides"></div>
            </div>

            <div class="card">
              <div class="label">§Remoto.Pagina.Playlist§</div>
              <div id="playlist"></div>
            </div>

            <div class="status" id="status"></div>
          </main>
        </div>

        <script>
        var pin = localStorage.getItem('ec-pin') || '';
        var busy = false;

        function savePin() {
          var value = document.getElementById('pinInput').value.trim();
          if (value.length !== 4) { document.getElementById('pinError').textContent = '¤Remoto.Pagina.CuatroNumeros¤'; return; }
          pin = value;
          localStorage.setItem('ec-pin', pin);
          poll(true);
        }

        function show(ok) {
          document.getElementById('pinView').className = ok ? 'pin hide' : 'pin';
          document.getElementById('app').className = ok ? '' : 'hide';
        }

        // The PIN is no longer the computer's (it was changed): forget it, stop
        // asking with it (every miss counts toward a lockout) and ask for the new one.
        function pinGone(first) {
          pin = '';
          localStorage.removeItem('ec-pin');
          document.getElementById('pinInput').value = '';
          document.getElementById('pinError').textContent = first
            ? '¤Remoto.Pagina.PinIncorrecto¤'
            : '¤Remoto.Pagina.PinCambio¤';
          show(false);
        }

        // ── Buscar una canción o un versículo (como Ctrl+K en la computadora) ──
        // Se espera un momento después de la última letra, y una respuesta tardía
        // de una búsqueda vieja no pisa a la más nueva.
        var searchTimer = null;
        var searchSeq = 0;

        function searchSoon() {
          clearTimeout(searchTimer);
          var text = document.getElementById('q').value.trim();
          if (text.length < 2) { searchSeq++; showHits([], ''); return; }
          searchTimer = setTimeout(function () { runSearch(text); }, 350);
        }

        function runSearch(text) {
          var mine = ++searchSeq;
          fetch('/api/search?pin=' + encodeURIComponent(pin) + '&q=' + encodeURIComponent(text))
            .then(function (r) { if (r.status === 403) { pinGone(false); return null; } return r.ok ? r.json() : null; })
            .then(function (list) { if (list && mine === searchSeq) showHits(list, text); })
            .catch(function () {});
        }

        function showHits(list, text) {
          var box = document.getElementById('hits');
          box.innerHTML = '';
          if (!list.length && text) {
            var none = document.createElement('div');
            none.className = 'none';
            none.textContent = '¤Remoto.Pagina.Nada¤';
            box.appendChild(none);
            return;
          }
          list.forEach(function (hit) {
            var b = document.createElement('button');
            b.className = 'hit';
            var h = document.createElement('div');
            h.className = 'h';
            h.textContent = (hit.kind === 'song' ? '♪  ' : '†  ') + hit.title;
            var d = document.createElement('div');
            d.className = 'd';
            d.textContent = hit.detail;
            b.appendChild(h);
            b.appendChild(d);
            b.onclick = function () { openHit(hit.index); };
            box.appendChild(b);
          });
        }

        // Carga la canción o el capítulo en la computadora: sus diapositivas
        // aparecen abajo y ahí se elige cuál proyectar.
        function openHit(index) {
          cmd('hit', index, function () {
            document.getElementById('q').value = '';
            searchSeq++;
            showHits([], '');
            document.getElementById('slides').scrollIntoView({behavior: 'smooth', block: 'start'});
          });
        }

        // ── Fondos y medios: elegir otra imagen o video de la biblioteca ──
        // Sirve para volver a poner un fondo después de «Sin fondo», cambiar uno
        // que no se quería, o mandar otro anuncio. La lista se trae al abrirla.
        function toggleMedias() {
          var card = document.getElementById('mediaCard');
          var button = document.getElementById('bMedias');
          if (card.className === 'card') { card.className = 'card hide'; button.className = ''; return; }
          card.className = 'card';
          button.className = 'on';
          var box = document.getElementById('mediaList');
          box.innerHTML = '<div class="none">§Remoto.Pagina.Cargando§</div>';
          fetch('/api/medias?pin=' + encodeURIComponent(pin)).then(function (r) {
            if (r.status === 403) { pinGone(false); return null; }
            return r.ok ? r.json() : null;
          }).then(function (list) { if (list) setMedias(list); })
            .catch(function () { box.innerHTML = '<div class="none">§Remoto.Pagina.NoSeCargo§</div>'; });
        }

        var allMedias = [];
        var onTopSvg = '__ONTOP__';

        // The folders of the library, named as on the computer, one button each
        // (a drop-down can't draw the icon of the ones that go on top); only the
        // pictures of the chosen one are drawn (and asked for).
        var mediaFolder = '';

        function setMedias(list) {
          allMedias = list;
          var tabs = [];
          var onTop = [];
          list.forEach(function (m) {
            if (tabs.indexOf(m.tab) < 0) tabs.push(m.tab);
            if (m.tabOnTop && onTop.indexOf(m.tab) < 0) onTop.push(m.tab);
          });
          var saved = localStorage.getItem('ec-media-tab');
          mediaFolder = tabs.indexOf(saved) >= 0 ? saved : (tabs[0] || '');
          var box = document.getElementById('mediaTabs');
          box.innerHTML = '';
          tabs.forEach(function (t) {
            var b = document.createElement('button');
            b.textContent = t || '¤Remoto.Pagina.SinCarpeta¤';
            if (onTop.indexOf(t) >= 0) {
              b.insertAdjacentHTML('beforeend', onTopSvg);
              b.title = '¤Remoto.Pagina.Encima¤';
            }
            b.setAttribute('data-tab', t);
            b.onclick = function () { mediaFolder = t; showMedias(); };
            box.appendChild(b);
          });
          box.className = tabs.length ? 'folders' : 'folders hide';
          document.getElementById('onTopHint').className = onTop.length ? 'none' : 'none hide';
          showMedias();
        }

        function showMedias() {
          var tab = mediaFolder;
          localStorage.setItem('ec-media-tab', tab);
          Array.prototype.forEach.call(document.getElementById('mediaTabs').children, function (b) {
            b.className = b.getAttribute('data-tab') === tab ? 'on' : '';
          });
          var box = document.getElementById('mediaList');
          box.innerHTML = '';
          var items = allMedias.filter(function (m) { return m.tab === tab; });
          if (!items.length) { box.innerHTML = '<div class="none">§Remoto.Pagina.SinMedios§</div>'; return; }
          var grid = document.createElement('div');
          grid.className = 'grid';
          box.appendChild(grid);
          items.forEach(function (m) {
            var b = document.createElement('button');
            b.className = 'slide';
            var img = document.createElement('img');
            img.loading = 'lazy';
            img.src = thumbUrl(m.id);
            img.onerror = function () { img.style.display = 'none'; };
            var t = document.createElement('div');
            t.className = 't';
            t.style.marginTop = '4px';
            t.textContent = (m.kind === 'video' ? '▶ ' : '') + m.name;
            b.appendChild(img);
            b.appendChild(t);
            b.onclick = function () { cmd('media', m.id); };
            grid.appendChild(b);
          });
        }

        function cmd(action, index, done) {
          if (busy) return;
          busy = true;
          // The phone can be a room away from the laptop; vibrate so the
          // person driving knows the tap registered without looking up.
          if (navigator.vibrate) navigator.vibrate(12);
          fetch('/api/cmd', {
            method: 'POST',
            headers: {'Content-Type': 'application/json'},
            body: JSON.stringify({pin: pin, action: action, index: index === undefined ? null : index})
          }).then(function (r) { if (r.status === 403) { pinGone(false); return null; } return r.ok ? r.json() : null; })
            .then(function (s) { if (s) { render(s); if (done) done(); } })
            .catch(function () {})
            .then(function () { busy = false; });
        }

        function poll(first) {
          fetch('/api/state?pin=' + encodeURIComponent(pin)).then(function (r) {
            if (r.status === 429) {
              // Too many wrong PINs from this phone: the computer is making
              // it wait. Keep counting the wait down so nobody is left
              // wondering whether the app died.
              show(false);
              return r.json().then(function (e) {
                var left = Math.ceil(((e && e.retryAfter) || 0) / 60);
                document.getElementById('pinError').textContent =
                  left > 1 ? '¤Remoto.Pagina.EsperaMinutos¤'.replace('{0}', left) : '¤Remoto.Pagina.EsperaUnMinuto¤';
                return null;
              }).catch(function () { return null; });
            }
            if (r.status === 403) {
              pinGone(first);
              return null;
            }
            return r.ok ? r.json() : null;
          }).then(function (s) {
            if (!s) return;
            show(true);
            render(s);
          }).catch(function () {
            document.getElementById('status').textContent =
              '¤Remoto.Pagina.SinConexion¤';
          });
        }

        function thumbUrl(id) {
          return '/api/thumb?pin=' + encodeURIComponent(pin) + '&id=' + id;
        }

        // The poster is only asked for when the picture changes: setting the
        // same address again would make the phone ask the computer every poll.
        function showShot(elementId, mediaId) {
          var img = document.getElementById(elementId);
          if (!mediaId) { img.style.display = 'none'; img.removeAttribute('data-id'); return; }
          if (img.getAttribute('data-id') !== String(mediaId)) {
            img.setAttribute('data-id', String(mediaId));
            img.src = thumbUrl(mediaId);
          }
          img.style.display = 'block';
        }

        var slidesKey = '';
        var presentationsKey = '';

        // The cards are rebuilt only when what they show changed; between
        // polls only the mark of the live one moves. Rebuilding every 0.7 s
        // would make the pages flicker and ask for their posters again.
        function renderSlides(list) {
          var slides = document.getElementById('slides');
          var key = pin + '\n' + list.map(function (x) { return x.index + '|' + x.label + '|' + x.preview + '|' + (x.mediaId || ''); }).join('\n');
          if (key !== slidesKey) {
            slidesKey = key;
            slides.innerHTML = '';
            list.forEach(function (slide) {
              var b = document.createElement('button');
              b.className = 'slide';
              var t = document.createElement('div');
              t.className = 't';
              t.textContent = slide.label;
              b.appendChild(t);
              if (slide.mediaId) {
                var img = document.createElement('img');
                img.alt = slide.label;
                img.src = thumbUrl(slide.mediaId);
                b.appendChild(img);
              } else {
                var p = document.createElement('div');
                p.className = 'p';
                p.textContent = slide.preview;
                b.appendChild(p);
              }
              b.onclick = function () { cmd('slide', slide.index); };
              slides.appendChild(b);
            });
          }
          for (var i = 0; i < list.length && i < slides.children.length; i++) {
            slides.children[i].className = 'slide' + (list[i].isLive ? ' live' : '');
          }
        }

        function renderPresentations(list) {
          document.getElementById('presCard').className = list.length ? 'card' : 'card hide';
          var key = list.map(function (x) { return x.index + '|' + x.name + '|' + x.pages; }).join('\n');
          if (key === presentationsKey) return;
          presentationsKey = key;
          var box = document.getElementById('presList');
          box.innerHTML = '';
          list.forEach(function (p) {
            var b = document.createElement('button');
            b.className = 'item';
            b.textContent = '📑  ' + p.name + ' (' + p.pages + ')';
            b.onclick = function () { cmd('presentation', p.index); };
            box.appendChild(b);
          });
        }

        // ── Dividir versículos largos: lo mismo que la casilla «Dividir» de la computadora ──
        function splitToggled() {
          cmd('versesplit', document.getElementById('splitOn').checked ? -1 : 0);
        }

        function splitSend(value) {
          if (!document.getElementById('splitOn').checked) return;
          value = Math.min(500, Math.max(50, Math.round(value)));
          document.getElementById('splitChars').value = value;
          cmd('versesplit', value);
        }

        function splitTyped() {
          var value = parseInt(document.getElementById('splitChars').value, 10);
          if (!isNaN(value)) splitSend(value);
        }

        function splitStep(by) {
          var value = parseInt(document.getElementById('splitChars').value, 10);
          splitSend((isNaN(value) ? 150 : value) + by);
        }

        function renderSplit(split) {
          var card = document.getElementById('splitCard');
          card.className = split ? 'card' : 'card hide';
          if (!split) return;
          document.getElementById('splitOn').checked = split.on;
          var box = document.getElementById('splitChars');
          // Not while it is being typed: the next poll would write over it.
          if (document.activeElement !== box) box.value = split.chars;
          Array.prototype.forEach.call(card.querySelectorAll('.splitrow button, .splitrow input'),
            function (e) { e.disabled = !split.on; });
        }

        function render(s) {
          document.getElementById('song').textContent = s.songTitle || 'EcclesiaCast';
          document.getElementById('live').textContent = s.liveText || '';
          document.getElementById('next').textContent = s.nextText || '—';
          document.getElementById('slideLabel').textContent = s.slideLabel || '¤Remoto.Pagina.EnVivo¤';
          document.getElementById('status').textContent = s.status || '';
          document.getElementById('dot').className = 'dot' + (s.isProjecting ? ' on' : '');
          document.getElementById('stateLabel').textContent = ({Content: '¤Remoto.Pagina.EnPantalla¤', Clear: 'Clear', Black: 'Black', Logo: 'Logo'})[s.outputState] || s.outputState;

          document.getElementById('bClear').className = s.outputState === 'Clear' ? 'on' : '';
          document.getElementById('bBlack').className = s.outputState === 'Black' ? 'on' : '';
          document.getElementById('bLogo').className = s.outputState === 'Logo' ? 'on' : '';
          document.getElementById('bOutput').className = s.isProjecting ? 'live' : '';

          // A page on the air (or the next one) shows as its poster, not as text.
          showShot('liveImg', s.liveMediaId);
          showShot('nextImg', s.nextMediaId);
          document.getElementById('live').style.display = s.liveMediaId ? 'none' : '';
          document.getElementById('next').style.display = s.nextMediaId ? 'none' : '';

          renderSplit(s.bibleSplit);
          renderPresentations(s.presentations || []);
          renderSlides(s.slides || []);

          var list = document.getElementById('playlist');
          list.innerHTML = '';
          (s.playlist || []).forEach(function (item) {
            var b = document.createElement('button');
            b.className = 'item';
            b.textContent = item.kind + '  ' + item.caption;
            b.onclick = function () { cmd('playlist', item.index); };
            list.appendChild(b);
          });
        }

        if (pin) { poll(false); } else { show(false); }
        // A hidden tab or a locked phone does not need the live view; it is
        // brought up to date (and the PIN checked) the moment the page is back.
        setInterval(function () { if (pin && !document.hidden) poll(false); }, 700);

        // The light check, every few minutes: has the PIN changed on the computer?
        function checkPin() {
          if (!pin) return;
          fetch('/api/pin?pin=' + encodeURIComponent(pin)).then(function (r) {
            if (r.status === 403) pinGone(false);
          }).catch(function () {});
        }
        setInterval(checkPin, 120000);
        document.addEventListener('visibilitychange', function () { if (!document.hidden) { checkPin(); if (pin) poll(false); } });
        window.addEventListener('pageshow', function () { checkPin(); });
        window.addEventListener('online', function () { checkPin(); });
        document.getElementById('pinInput').addEventListener('keydown', function (e) {
          if (e.key === 'Enter') savePin();
        });
        </script>
        </body>
        </html>
        """;
}
