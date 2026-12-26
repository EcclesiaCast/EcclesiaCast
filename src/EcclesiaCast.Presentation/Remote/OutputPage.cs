namespace EcclesiaCast.Presentation.Remote;

/// <summary>
/// The page a streaming program points at: the words that are on the
/// projector, drawn over nothing at all.
///
/// Transparent on purpose. OBS's Browser Source and vMix's Web Input both
/// keep the alpha channel, so the church gets its lyrics over the camera
/// instead of a photograph of the projector screen, and the operator needs
/// no capture card and no second computer.
/// </summary>
public static class OutputPage
{
    /// <summary>The page, with its tab title in the language of the program.</summary>
    public static string Html => PageTexts.Fill(Template);

    private const string Template = """
        <!doctype html>
        <html lang="__LANG__">
        <head>
          <meta charset="utf-8">
          <title>§Remoto.Salida.TituloPagina§</title>
          <style>
            /* Transparent background: the streaming program composites this
               over the camera. ?fondo=negro paints it black for anyone whose
               setup cannot keep the alpha channel. */
            /* The frame everything is drawn in (tanda T): the whole page for a
               horizontal stream, as always; a 9:16 frame in the middle of the
               page for a vertical one (fitFrame sets it). Every size is in
               --u, one hundredth of the short side of the frame (the old «vh»
               of a 16:9 page), and in --fw, one hundredth of its width. */
            :root { --u: 1vh; --fw: 1vw; --fh: 1vh; }
            html, body {
              margin: 0; height: 100%; background: transparent; overflow: hidden;
              font-family: 'Segoe UI', system-ui, sans-serif;
            }
            body { position: relative; }
            body.opaco { background: #000; }

            #canvas {
              position: absolute; inset: 0;
              display: flex; flex-direction: column;
              padding: calc(4 * var(--u)) calc(6 * var(--fw)); box-sizing: border-box;
            }
            #canvas.arriba { justify-content: flex-start; }
            #canvas.centro { justify-content: center; }
            #canvas.abajo  { justify-content: flex-end; }

            /* The picture or video that is alone on the screen, behind the words
               (the words ride over it, as on the projector). Each one comes in
               its own layer, so two can cross-fade. */
            .mlayer { position: absolute; inset: 0; }
            /* The box it is framed in (frameMedia): the whole screen, or the
               fixed size of its «Propiedades», always in the middle. */
            .mbox { position: absolute; inset: 0; margin: auto; width: 100%; height: 100%; }
            #media {
              position: absolute; left: 0; top: 0; width: 100%; height: 100%;
              background: transparent; transform-origin: 50% 50%;
            }

            /* «Ajustar» with the same picture or video, enlarged and blurred, in
               the bars. A video's copy is a tiny canvas the browser stretches:
               that stretching is most of the blur, and it costs next to nothing. */
            #mediaBackdrop {
              position: absolute; inset: 0; width: 100%; height: 100%;
              object-fit: cover; filter: brightness(.8); overflow: hidden;
            }
            img#mediaBackdrop { filter: blur(40px) brightness(.8); transform: scale(1.1); }

            #main, #secondary { margin: 0; white-space: pre-wrap; line-height: 1.15; }
            /* The QR code of an announcement: its picture brings the white margin. */
            .qr { display: block; width: calc(36 * var(--u)); height: calc(36 * var(--u)); flex: none; margin: calc(2 * var(--u)) auto 0; }
            #canvas .qr { align-self: center; }
            .deco { position: absolute; left: 0; top: 0; width: 100%; height: 100%; object-fit: contain; pointer-events: none; }
            /* The marker pen, the same yellow as on the projector. */
            mark { background: #E8C34A; color: #000; text-shadow: none; }
            #secondary { opacity: .92; font-size: .62em; margin-top: .4em; }
            /* Lives outside #canvas, so it gets its own colour: inheriting
               from the body meant black text on a black stream. */
            #caption {
              position: absolute; right: calc(6 * var(--fw)); bottom: calc(4 * var(--u));
              font-size: calc(2.2 * var(--u)); opacity: .85; color: #fff;
              text-shadow: 0 0 calc(1 * var(--u)) rgba(0,0,0,.9);
            }

            /* The lower third rides over everything, exactly as it does on
               the projector. */
            #overlay {
              position: absolute; left: 0; right: 0; bottom: 0;
              padding: calc(2.2 * var(--u)) calc(5 * var(--fw)); background: rgba(0,0,0,.82);
              border-top: calc(.5 * var(--u)) solid #2F63C9; color: #fff;
              font-size: calc(3.4 * var(--u)); text-align: center;
            }

            /* The name plate (who is speaking), drawn with its style as on the
               projector: colours, size, band, letters, place, and its own way
               in and out (paintPlate sets them). 1 px of the 1920×1080 screen = 1/10.8 of --u. */
            #nplate {
              position: absolute; left: calc(8.3 * var(--u)); bottom: calc(10.2 * var(--u)); max-width: min(calc(166 * var(--u)), calc(100% - 16.6 * var(--u)));
              display: flex; align-items: stretch; color: #fff;
              --dx: calc(-11 * var(--u));
              transition: opacity .32s ease, transform .42s cubic-bezier(.2,.8,.3,1), clip-path .42s ease;
              clip-path: inset(0 0 0 0);
            }
            #nplate.centro { left: 0; right: 0; margin: 0 auto; width: fit-content; }
            #nplate.derecha #nplateMedia { order: 2; }
            #nplateText {
              background: rgba(16,20,32,.91); border-left: calc(1.3 * var(--u)) solid #2F63C9;
              padding: calc(2 * var(--u)) calc(4.8 * var(--u)) calc(2.2 * var(--u)) calc(3.5 * var(--u)); box-sizing: border-box;
              display: flex; flex-direction: column; justify-content: center;
            }
            #nplateMedia {
              min-height: calc(16.3 * var(--u)); box-sizing: border-box; padding: calc(1.3 * var(--u));
              background: rgba(16,20,32,.91);
              display: flex; align-items: center; justify-content: center;
            }
            /* The card's height, and the width its shape asks for (a wide logo stays wide). */
            #nplateMedia img, #nplateMedia video { height: calc(13.7 * var(--u)); width: auto; max-width: calc(48 * var(--u)); object-fit: contain; }
            #nplate.fuera { opacity: 0; }
            /* A ready design comes as one picture: no box, text or padding of the page's own. */
            #nplate.arte { max-width: none; }
            #nplate.arte #nplateText { display: none; }
            #nplate.arte #nplateMedia { background: none !important; padding: 0; margin: 0 !important; min-height: 0; zoom: 1 !important; }
            #nplate.arte #nplateMedia img { max-width: none; }
            /* A plate never lies over the words: a page that draws it keeps them
               back while it is up and until it has finished leaving. (A page that
               draws no plate, like «?formato=no», keeps its words.) */
            #stage, #canvas, #caption { transition: opacity .2s; }
            body.tapado #stage, body.tapado #sgrad, body.tapado #canvas, body.tapado .deco,
            body.tapado #caption, body.cubierto #stage, body.cubierto #sgrad, body.cubierto .deco,
            body.cubierto #canvas, body.cubierto #caption { opacity: 0 !important; }
            #nplate.mov-lado.fuera { transform: translateX(var(--dx)); }
            #nplate.mov-abajo.fuera { transform: translateY(calc(8.3 * var(--u))); }
            #nplate.mov-persiana.fuera { clip-path: inset(0 100% 0 0); }
            #nplateName { font-size: calc(6.1 * var(--u)); font-weight: 600; line-height: 1.15; }
            #nplateRole { font-size: calc(3.7 * var(--u)); color: #C9D3E6; margin-top: calc(.4 * var(--u)); line-height: 1.2; }

            #countdown {
              position: absolute; inset: 0;
              display: flex; flex-direction: column;
              align-items: center; justify-content: center;
              color: #fff; text-align: center;
            }
            #countdownHeading { font-size: calc(5 * var(--u)); font-weight: 300; opacity: .9; }
            #countdownClock { font-size: calc(18 * var(--u)); font-weight: 600; line-height: 1; }
            /* Its background, when the operator gave it one (otherwise the camera shows through). */
            #countdownBack { position: absolute; inset: 0; z-index: 0; }
            #countdownBack img, #countdownBack video { width: 100%; height: 100%; object-fit: cover; display: block; }
            #countdownWords { position: relative; z-index: 1; display: flex; flex-direction: column; align-items: center; }
            #countdownWords.panel { background: rgba(12,16,24,.72); border-radius: calc(3.3 * var(--u)); padding: calc(4.6 * var(--u)) calc(8.3 * var(--u)) calc(5.5 * var(--u)); }

            .oculto { display: none !important; }

            /* The page of the plates gets the «aviso al pie» only to sit above it. */
            body.placas #overlay, body.avisoMedido #overlay { visibility: hidden; }

            /* ── Sin formato (?formato=no) ───────────────────────────────────
               Only the words, white and unadorned, in three paragraphs the
               operator styles from the Browser Source's «CSS personalizado»
               (#raw, #rlabel, #rmain, #rsecondary). */
            #raw { display: none; }
            body.crudo > *:not(#raw):not(script) { display: none !important; }
            body.crudo #raw { display: block; position: absolute; inset: 0; padding: calc(4 * var(--u)) calc(6 * var(--fw)); box-sizing: border-box; color: #fff; font-size: calc(5 * var(--u)); }
            #raw p { margin: 0 0 .3em; white-space: pre-wrap; }
            #rlabel { font-size: .5em; opacity: .85; }
            #rsecondary { font-size: .8em; opacity: .92; }

            /* ── Own design of a layer (Transmisión → Estilos…) ──────────────
               With a style the page draws #plate instead of #canvas: the words
               sit top, centre or bottom with a safety margin, over the plate
               the operator chose. Sizes are em of #stage, so the whole plate
               scales with the font size. */
            body.estilo #canvas, body.estilo #caption { display: none !important; }
            body:not(.estilo) #stage, body:not(.estilo) #sbg, body:not(.estilo) #sgrad { display: none !important; }

            #sbg { position: absolute; inset: 0; background: transparent; overflow: hidden; }
            #sbg img, #sbg video { width: 100%; height: 100%; object-fit: cover; display: block; }

            #sgrad { position: absolute; left: 0; right: 0; opacity: 0; transition: opacity .2s; pointer-events: none; }

            #stage {
              position: absolute; inset: 0; box-sizing: border-box;
              display: flex; flex-direction: column; align-items: center;
              pointer-events: none;
            }
            #stage.p-top { justify-content: flex-start; }
            #stage.p-center { justify-content: center; }
            #stage.p-bottom { justify-content: flex-end; }
            #stage.k-line { align-items: flex-start; }

            #swrap { position: relative; width: max-content; opacity: 0; display: flex; flex-direction: column; }
            #plate {
              position: relative; box-sizing: border-box;
              padding: .4em .85em; text-align: center; line-height: 1.18;
            }
            #stage.k-line #plate { text-align: left; }
            #smain, #ssecondary { margin: 0; white-space: pre-wrap; overflow-wrap: break-word; }
            #ssecondary { font-size: .62em; opacity: .92; margin-top: .35em; }

            /* The small tag over the plate: «CORO», or the reference of a verse. */
            #label {
              width: fit-content; margin: 0 auto .18em;
              font-size: .36em; font-weight: 700; letter-spacing: .16em; line-height: 1;
              text-transform: uppercase; white-space: nowrap;
              color: var(--accent); text-shadow: 0 .1em .4em rgba(0,0,0,.85), 0 0 .15em rgba(0,0,0,.7);
            }
            #stage.k-line #label { margin-left: 0; }

            /* Pestaña: dark rounded plate, a thick accent line under it, the
               label as an accent tab centred on top. */
            #stage.k-tab #plate {
              background: var(--plate); border: 1px solid rgba(255,255,255,.13);
              border-bottom: .12em solid var(--accent); border-radius: .3em;
              padding: .5em 1em .42em; box-shadow: 0 .3em 1em rgba(0,0,0,.38);
            }
            #stage.k-tab #label {
              margin: 0 auto -1px; padding: .42em 1.5em .4em;
              background: var(--accent); color: var(--onaccent); text-shadow: none;
              border-radius: .5em .5em 0 0; position: relative; z-index: 1;
            }

            /* Vidrio: translucent plate that blurs the camera behind it. */
            #stage.k-glass #plate {
              background: linear-gradient(rgba(255,255,255,.1), rgba(255,255,255,.03)), var(--plateglass);
              -webkit-backdrop-filter: blur(calc(1.8 * var(--u))) saturate(1.35); backdrop-filter: blur(calc(1.8 * var(--u))) saturate(1.35);
              border: 1px solid rgba(255,255,255,.3); border-radius: .34em;
              box-shadow: inset 0 1px 0 rgba(255,255,255,.2), 0 .3em 1em rgba(0,0,0,.25);
              padding: .5em 1em; text-shadow: 0 .04em .12em rgba(0,0,0,.45);
            }
            #stage.k-glass #label {
              margin-bottom: .45em; padding: .45em 1.2em; border-radius: 2em; color: #fff;
              background: var(--plateglass); border: 1px solid rgba(255,255,255,.3);
              -webkit-backdrop-filter: blur(calc(1.8 * var(--u))); backdrop-filter: blur(calc(1.8 * var(--u))); text-shadow: none;
            }

            /* Sólida: no plate, one strong even shadow to read over any camera.
               The shadow takes the colour and the opacity of the plate (--pc is
               the colour as «r,g,b», --k the opacity from 0 to 1), so the
               Opacidad slider changes it too. */
            #stage.k-solid #plate, #stage.k-line #plate {
              text-shadow: 0 .04em .06em rgba(var(--pc),calc(var(--k) * 1.1)),
                           0 0 .2em rgba(var(--pc),calc(var(--k) * 1)),
                           0 0 .5em rgba(var(--pc),calc(var(--k) * .7));
            }

            /* Degradé: no box, the colour fades in from the edge (#sgrad). */
            #stage.k-gradient #plate { text-shadow: 0 .04em .14em rgba(0,0,0,.55); }

            /* Halo: a soft dark glow behind the letters. */
            #stage.k-halo #plate {
              text-shadow: 0 0 .22em var(--halo), 0 0 .5em var(--halo), 0 0 1em var(--halo), 0 0 1.6em var(--halo);
            }

            /* Filete: soft shadow and a thin accent line that fades out sideways. */
            #stage.k-fillet #plate {
              text-shadow: 0 .04em .12em rgba(var(--pc),calc(var(--k) * .95)), 0 0 .5em rgba(var(--pc),calc(var(--k) * .55));
              padding-bottom: .5em;
            }
            #stage.k-fillet #plate::after {
              content: ''; position: absolute; left: -4%; right: -4%; bottom: 0; height: max(2px, .04em);
              background: linear-gradient(90deg, transparent, var(--accent) 18%, var(--accent) 82%, transparent);
            }

            /* Línea: like Sólida, with a vertical accent line to the left. */
            #stage.k-line #plate { border-left: .1em solid var(--accent); padding: .1em .7em .1em .6em; }

            /* Ninguna: the thin outline the projector has always had. */
            #stage.k-none #plate {
              text-shadow: -.035em -.035em 0 #000, .035em -.035em 0 #000, -.035em .035em 0 #000, .035em .035em 0 #000,
                           0 -.05em 0 #000, 0 .05em 0 #000, -.05em 0 0 #000, .05em 0 0 #000;
            }
            #stage.k-none #label { text-shadow: -.05em -.05em 0 #000, .05em -.05em 0 #000, -.05em .05em 0 #000, .05em .05em 0 #000; }

            /* Where the label sits (Estilos → Etiqueta): left, centre or right
               of the plate, over it or under it. It comes last so it wins over
               the margins each plate gives the label. */
            #stage.l-left #label { margin-left: 0; margin-right: auto; }
            #stage.l-center #label { margin-left: auto; margin-right: auto; }
            #stage.l-right #label { margin-left: auto; margin-right: 0; }
            #stage.v-below #label { order: 2; margin-top: .18em; margin-bottom: 0; }
            #stage.v-below.k-tab #label { margin-top: -1px; border-radius: 0 0 .5em .5em; }
            #stage.v-below.k-glass #label { margin-top: .45em; }

            /* The operator's own box (Estilos → Configuración extra del recuadro).
               When it is set it wins over the box each plate draws; the plate
               still gives the text shadow, the label and the line. */
            #stage.box-own #plate {
              background: var(--boxbg); border: var(--boxborder); border-radius: var(--boxradius);
              box-shadow: none; padding: var(--boxpady) var(--boxpadx);
              -webkit-backdrop-filter: var(--boxblur); backdrop-filter: var(--boxblur);
            }
            #stage.box-own.k-fillet #plate { padding-bottom: calc(var(--boxpady) + .1em); }
          </style>
        </head>
        <body>
          <div id="sbg"></div>
          <div id="mediaBox"></div>
          <img id="deco0" class="deco oculto" alt=""><!-- // no se traduce -->
          <div id="sgrad"></div>
          <div id="stage" class="p-bottom k-tab">
            <div id="swrap">
              <div id="label" class="oculto"></div>
              <div id="plate">
                <div id="smain"></div>
                <div id="ssecondary" class="oculto"></div>
                <img id="sqr" class="qr oculto" alt=""><!-- // no se traduce -->
              </div>
            </div>
          </div>
          <div id="canvas" class="centro">
            <div id="main"></div>
            <div id="secondary" class="oculto"></div>
            <img id="qr" class="qr oculto" alt=""><!-- // no se traduce -->
          </div>
          <div id="caption" class="oculto"></div>
          <img id="deco1" class="deco oculto" alt=""><!-- // no se traduce -->
          <div id="countdown" class="oculto">
            <div id="countdownBack" class="oculto"></div>
            <div id="countdownWords">
              <div id="countdownHeading"></div>
              <div id="countdownClock"></div>
            </div>
          </div>
          <div id="nplate" class="oculto fuera">
            <div id="nplateMedia" class="oculto"></div>
            <div id="nplateText"><div id="nplateName"></div><div id="nplateRole"></div></div>
          </div>
          <div id="overlay" class="oculto"></div>
          <div id="raw">
            <p id="rlabel" class="oculto"></p>
            <p id="rmain"></p>
            <p id="rsecondary" class="oculto"></p>
          </div>

          <script>
            var params = new URLSearchParams(location.search);
            var pin = params.get('pin') || '';
            if (params.get('fondo') === 'negro') document.body.classList.add('opaco');

            // The page has one address per channel: /salida (everything, or what
            // is ticked on the computer), /salida/biblia, /salida/canciones,
            // /salida/sermones, /salida/anuncios and /salida/placas. The server does the choosing; the page only says
            // which one it is.
            var canal = (location.pathname.replace(/\/+$/, '').split('/')[2] || '').toLowerCase();
            if (canal === 'placas') document.body.classList.add('placas');
            var sound = params.get('sonido') === '1';
            // «&formato=no»: the text alone, to be styled from OBS itself.
            var raw = params.get('formato') === 'no';
            if (raw) document.body.classList.add('crudo');

            var canvas = document.getElementById('canvas');
            var mediaBox = document.getElementById('mediaBox');
            var mediaKey = '';
            var main = document.getElementById('main');
            var secondary = document.getElementById('secondary');
            var caption = document.getElementById('caption');
            var overlay = document.getElementById('overlay');
            var countdown = document.getElementById('countdown');
            var countdownHeading = document.getElementById('countdownHeading');
            var countdownClock = document.getElementById('countdownClock');
            var countdownBack = document.getElementById('countdownBack');
            var countdownWords = document.getElementById('countdownWords');
            var countdownBackKey = '';

            function show(el, on) { el.classList.toggle('oculto', !on); }

            // Sizes in the frame (tanda T): «u(n)» is n hundredths of its short
            // side (the «vh» of a 16:9 page), «fw» and «fh» hundredths of its
            // width and height. As calc() of the variables, so a resize of the
            // source in OBS needs no repaint.
            function u(n) { return 'calc(' + n + ' * var(--u))'; }
            function fw(n) { return 'calc(' + n + ' * var(--fw))'; }
            function fh(n) { return 'calc(' + n + ' * var(--fh))'; }

            // The shape of the stream, chosen in «Salida para OBS o vMix…»:
            // horizontal fills the page, as always; vertical draws a 9:16 frame
            // in the middle of the page (all of it, when OBS gives it 1080×1920).
            var vertical = false;
            function fitFrame() {
              var b = document.body.style, r = document.documentElement.style;
              if (!vertical) {
                b.position = b.left = b.top = b.width = b.height = '';
                r.removeProperty('--u'); r.removeProperty('--fw'); r.removeProperty('--fh');
                return;
              }
              var vw = window.innerWidth, vh = window.innerHeight;
              var w = Math.min(vw, vh * 9 / 16), h = w * 16 / 9;
              b.position = 'absolute';
              b.left = ((vw - w) / 2) + 'px'; b.top = ((vh - h) / 2) + 'px';
              b.width = w + 'px'; b.height = h + 'px';
              r.setProperty('--u', (w / 100) + 'px');
              r.setProperty('--fw', (w / 100) + 'px');
              r.setProperty('--fh', (h / 100) + 'px');
            }
            // A picture framed with «Rellenar» is sized in pixels of its box: again after a change of frame.
            function refreshFrames() {
              var layers = mediaBox.querySelectorAll('.mlayer');
              for (var i = 0; i < layers.length; i++) {
                if (layers[i].media) frameMedia(layers[i], layers[i].media);
              }
            }
            window.addEventListener('resize', function () { fitFrame(); refreshFrames(); });
            function setVertical(on) {
              on = !!on;
              if (on === vertical) return false;
              vertical = on;
              document.body.classList.toggle('vertical', on);
              fitFrame();
              return true;
            }

            // «Transmisión → Estilos de la transmisión… → Transiciones». Each
            // layer (bible, songs, announcements) has the entrance, the change and
            // the exit of its words. The computer says nothing while they are as
            // they come: the words of a styled layer fade in 0.2 s, those that
            // follow the projector cut, and so does everything else.
            var transitions = null;
            var textLayer = 'announcements';
            function msOf(name) { return transitions ? Math.round((transitions[name] || 0) * 1000) : 0; }
            var CUT = { effect: 'cut', seconds: 0 };
            var SOFT = { effect: 'fade', seconds: 0.2 };
            // One of the three movements («enter», «change», «exit») of a layer.
            // «styled»: the default of a layer with its own design is the soft fade.
            function moveOf(which, styled, of) {
              var set = transitions && transitions[of || textLayer];
              return set && set[which] ? set[which] : styled ? SOFT : CUT;
            }
            function moveMs(m) { return !m || m.effect === 'cut' ? 0 : Math.round((m.seconds || 0) * 1000); }
            // Where the words come from, or go to: from below and on up, from the
            // left and on to the right, from a little bigger, or nowhere.
            function offsetOf(m, leaving) {
              var effect = m ? m.effect : 'fade';
              if (effect === 'rise') return leaving ? 'translateY(' + u(-4) + ')' : 'translateY(' + u(4) + ')';
              if (effect === 'slide') return leaving ? 'translateX(' + fw(6) + ')' : 'translateX(' + fw(-6) + ')';
              if (effect === 'zoom') return leaving ? 'scale(1.06)' : 'scale(1.08)';
              return 'none';
            }
            function fadeIn(el, ms, from) {
              el.animate([{ opacity: 0, transform: from || 'none' }, { opacity: 1, transform: 'none' }],
                { duration: ms, easing: 'ease-out' });
            }
            // A copy of what was there, going away on top while the new one comes
            // in. («body.tapado» and «body.cubierto» hide it too: it keeps its id.)
            function leaveGhost(el, m) {
              var ms = moveMs(m);
              if (ms <= 0) return;
              var ghost = el.cloneNode(true);
              el.parentNode.insertBefore(ghost, el.nextSibling);
              var out = ghost.animate([{ opacity: 1, transform: 'none' }, { opacity: 0, transform: offsetOf(m, true) }],
                { duration: ms, easing: 'ease-in', fill: 'forwards' });
              out.onfinish = function () { ghost.remove(); };
              setTimeout(function () { ghost.remove(); }, ms + 500);
            }

            // Shows or hides with a fade of «ms» (0 cuts). While it is on its way
            // out it keeps what it said: «fill» only writes while it is on.
            function fadeShow(el, on, ms, fill) {
              if (on) {
                var entering = el.classList.contains('oculto') || !!el.leaving;
                if (el.leaving) { el.leaving.cancel(); el.leaving = null; }
                fill();
                show(el, true);
                if (entering && ms > 0) fadeIn(el, ms);
              } else if (!el.classList.contains('oculto') && !el.leaving) {
                if (ms <= 0) { show(el, false); fill(); return; }
                var out = el.animate([{ opacity: 1 }, { opacity: 0 }], { duration: ms, fill: 'forwards' });
                el.leaving = out;
                out.onfinish = function () {
                  show(el, false);
                  out.cancel();
                  el.leaving = null;
                };
              }
            }

            // Writes the text with the highlighted stretches ([start, length]
            // pairs, in order) wrapped in <mark>.
            // The text, cut wherever a highlight or a word written between
            // asterisks (emph: the second letter) starts or stops.
            function setText(el, text, marks, emph) {
              el.textContent = '';
              var spans = (emph && emph.marks) || [];
              var cuts = [0, text.length];
              (marks || []).concat(spans).forEach(function (m) {
                cuts.push(Math.min(m[0], text.length), Math.min(m[0] + m[1], text.length));
              });
              cuts = cuts.filter(function (v, i, all) { return all.indexOf(v) === i; })
                .sort(function (a, b) { return a - b; });
              function covers(list, a, b) {
                return (list || []).some(function (m) { return m[0] <= a && m[0] + m[1] >= b; });
              }
              for (var i = 0; i + 1 < cuts.length; i++) {
                var a = cuts[i], b = cuts[i + 1];
                if (b <= a) continue;
                var piece = text.substring(a, b);
                var lit = covers(marks, a, b), strong = covers(spans, a, b);
                if (!lit && !strong) { el.appendChild(document.createTextNode(piece)); continue; }
                var node = document.createElement(lit ? 'mark' : 'span');
                node.textContent = piece;
                if (strong) {
                  node.className = 'emph';
                  if (emph.font) node.style.fontFamily = "'" + emph.font.replace(/["']/g, '') + "', 'Segoe UI', sans-serif"; // no se traduce
                  // With no second letter: the same one, heavier than the text around it.
                  if (emph.heavier) node.style.fontWeight = (parseInt(getComputedStyle(el).fontWeight, 10) || 400) >= 600 ? '900' : '700';
                  if (emph.color && !lit) node.style.color = emph.color;
                }
                el.appendChild(node);
              }
            }

            // Draws the picture or video that is alone on the screen, and takes it
            // away when it goes. The element is only rebuilt when the media
            // changes, or the video would start over at every poll. The video is
            // muted: the projector already plays its sound, and a second copy of
            // it in the stream would be an echo (add «&sonido=1» to hear it).
            function paintMedia(media) {
              var key = media ? media.kind + ':' + media.id + ':' + media.fit + ':' + media.loop + ':' + !!media.backdrop : '';
              if (key === mediaKey) {
                // The same picture with another framing (its «Propiedades» were
                // changed while it was on): moved where it goes, without starting over.
                var shown = mediaBox.lastElementChild;
                if (media && shown && !shown.leaving) frameMedia(shown, media);
                return;
              }
              mediaKey = key;
              var ms = msOf('mediaSeconds');
              Array.prototype.slice.call(mediaBox.children).forEach(function (old) {
                if (ms <= 0) { old.remove(); return; }
                if (old.leaving) return;
                // What is leaving stops being heard at once.
                Array.prototype.forEach.call(old.querySelectorAll('video'), function (v) { v.muted = true; });
                old.leaving = old.animate([{ opacity: getComputedStyle(old).opacity }, { opacity: 0 }],
                  { duration: ms, fill: 'forwards' });
                old.leaving.onfinish = function () { old.remove(); };
              });
              if (!media) return;
              var layer = document.createElement('div');
              layer.className = 'mlayer';
              mediaBox.appendChild(layer);
              if (ms > 0) fadeIn(layer, ms);

              var src = '/api/media?pin=' + encodeURIComponent(pin) + '&id=' + media.id;
              var el = document.createElement(media.kind === 'video' ? 'video' : 'img');
              el.id = 'media';
              el.src = src;
              if (media.backdrop) paintBackdrop(layer, media, el, src);
              // The box it is framed in: the whole screen, or its fixed size.
              var box = document.createElement('div');
              box.className = 'mbox';
              if (media.kind === 'video') {
                el.autoplay = true;
                el.loop = !!media.loop;
                el.muted = !sound;
                el.playsInline = true;
                el.addEventListener('canplay', function () { el.play().catch(function () {}); });
              }
              box.appendChild(el);
              layer.appendChild(box);
              layer.media = media;
              frameMedia(layer, media);
              // «Rellenar» needs the shape of the picture: framed again when it is known.
              el.addEventListener(media.kind === 'video' ? 'loadedmetadata' : 'load', function () {
                if (layer.media) frameMedia(layer, layer.media);
              });
            }

            // Frames the picture as the projector does with its «Propiedades»: a
            // fixed size (over the 1920×1080 screen) centred, the zoom around the
            // middle of the screen and the shift in screens. «Rellenar» is done over
            // the WHOLE picture (drawn at the size that covers its box, centred),
            // so zooming out or shifting shows what the cover cut; with a fixed
            // size the box is a window that stays still while the picture moves.
            function frameMedia(layer, media) {
              layer.media = media;
              var box = layer.querySelector('.mbox');
              var el = box && box.firstElementChild;
              if (!el) return;
              var framed = media.frameWidth > 0 && media.frameHeight > 0;
              box.style.width = framed ? 'min(' + fw(100) + ', ' + fw((media.frameWidth / 19.2).toFixed(3)) + ')' : '100%';
              box.style.height = framed ? 'min(' + fh(100) + ', ' + fh((media.frameHeight / 10.8).toFixed(3)) + ')' : '100%';
              var fit = media.fit || 'cover';
              // Only the fixed window of «Rellenar» cuts the picture; the other modes
              // keep growing past their box when zoomed, as on the projector.
              box.style.overflow = framed && fit === 'cover' ? 'hidden' : 'visible';
              var zoom = media.zoom > 0 ? media.zoom : 1;
              var still = !media.offsetX && !media.offsetY && zoom === 1;
              var move = 'translate(' + fw(((media.offsetX || 0) * 100).toFixed(3)) + ', ' + fh(((media.offsetY || 0) * 100).toFixed(3)) + ') scale(' + zoom + ')';

              var sw = el.naturalWidth || el.videoWidth || 0;
              var sh = el.naturalHeight || el.videoHeight || 0;
              var bw = box.clientWidth, bh = box.clientHeight;
              if (fit === 'cover' && sw > 0 && sh > 0 && bw > 0 && bh > 0) {
                var cover = Math.max(bw / sw, bh / sh);
                var w = sw * cover / bw * 100, h = sh * cover / bh * 100;
                el.style.objectFit = 'fill';
                el.style.width = w.toFixed(4) + '%';
                el.style.height = h.toFixed(4) + '%';
                el.style.left = ((100 - w) / 2).toFixed(4) + '%';
                el.style.top = ((100 - h) / 2).toFixed(4) + '%';
              } else {
                // «Ajustar», «Estirar», or a «Rellenar» whose picture is still on its way.
                el.style.objectFit = fit;
                el.style.width = el.style.height = '100%';
                el.style.left = el.style.top = '0';
              }
              el.style.transform = still ? 'none' : move;
            }

            // The bars of a fitted picture or video, filled with itself, blurred.
            // A picture: the same file again, blurred once by the browser. A
            // video: each of its frames drawn into a canvas of 128 pixels, with
            // no second copy of the video playing.
            function paintBackdrop(layer, media, el, src) {
              if (media.kind !== 'video') {
                var img = document.createElement('img');
                img.id = 'mediaBackdrop';
                img.src = src;
                layer.appendChild(img);
                return;
              }

              var canvas = document.createElement('canvas');
              canvas.id = 'mediaBackdrop';
              layer.appendChild(canvas);
              var ctx = canvas.getContext('2d');
              function frame() {
                if (!el.isConnected) return;
                var w = el.videoWidth, h = el.videoHeight;
                if (w > 0 && h > 0 && el.readyState >= 2) {
                  var step = Math.max(1, Math.min(w, h) / 72);
                  var cw = Math.round(w / step), ch = Math.round(h / step);
                  if (canvas.width !== cw || canvas.height !== ch) { canvas.width = cw; canvas.height = ch; }
                  // Drawn a little bigger than the canvas: the faded edge a blur
                  // leaves falls outside it.
                  ctx.filter = 'blur(2px)';
                  ctx.drawImage(el, -6, -6, cw + 12, ch + 12);
                }
                requestAnimationFrame(frame);
              }
              requestAnimationFrame(frame);
            }

            // Draws what the computer sent (also called by the style editor's
            // preview). With a style the layer has its own design; without one
            // it is drawn as the projector draws it.
            function paint(s) {
              if (setVertical(s.vertical)) refreshFrames();
              if (raw) { paintRaw(s); return; }
              transitions = s.transitions || null;
              textLayer = s.layer || 'announcements';
              paintCover(s);
              paintMedia(s.media);
              document.body.classList.toggle('estilo', !!s.style);
              paintBackground(s);
              if (s.style) paintStyled(s); else paintLegacy(s);
              paintQr(s);
              paintDecor(s);

              var ms = msOf('overlaySeconds');
              fadeShow(countdown, !!s.countdown, ms, function () {
                countdownHeading.textContent = s.countdownHeading || '';
                show(countdownHeading, !!s.countdownHeading);
                countdownClock.textContent = s.countdown || '';
                paintCountdownStyle(s.countdownStyle);
                paintCountdownBack(s);
              });

              // On the page of the plates the «aviso» is there only to be measured,
              // and so on the one with everything when its announcements are off.
              var measured = canal === 'placas' || !!s.overlayHidden;
              document.body.classList.toggle('avisoMedido', !!s.overlayHidden);
              fadeShow(overlay, !!s.overlay, measured ? 0 : ms, function () {
                overlay.textContent = s.overlay || '';
              });
              paintPlate(s);
            }

            // The pictures and shapes of the slide, one layer under the words
            // and one over them, asked for again only when they change.
            function paintDecor(s) {
              [s.decorBehind, s.decorFront].forEach(function (key, i) {
                var img = document.getElementById('deco' + i);
                if (key && img.getAttribute('data-k') !== key) {
                  img.setAttribute('data-k', key);
                  img.setAttribute('src', '/api/elementos?pin=' + encodeURIComponent(pin) + '&k=' + encodeURIComponent(key));
                }
                show(img, !!key);
              });
            }

            function paintQr(s) {
              [document.getElementById('qr'), document.getElementById('sqr')].forEach(function (img) {
                if (s.qr && img.getAttribute('src') !== s.qr) img.setAttribute('src', s.qr);
                show(img, !!s.qr);
              });
            }

            // The countdown's style («Cuenta regresiva…» on the computer): the
            // typeface and colour of each line, the glow and the dark box.
            function paintCountdownStyle(st) {
              st = st || {};
              var glow = st.glowColor || '#000000';
              countdownHeading.style.fontFamily = st.headingFont ? "'" + st.headingFont + "', 'Segoe UI', sans-serif" : ''; // no se traduce
              countdownHeading.style.color = st.headingColor || '';
              countdownHeading.style.textTransform = st.uppercase ? 'uppercase' : '';
              countdownClock.style.fontFamily = st.clockFont ? "'" + st.clockFont + "', 'Segoe UI', sans-serif" : ''; // no se traduce
              countdownClock.style.color = st.clockColor || '';
              countdownClock.style.fontWeight = st.clockBold === false ? '300' : '';
              countdownClock.style.fontSize = u(18 * (st.clockScale || 1));
              var shadow = '0 0 ' + u(1.2) + ' ' + glow + ', 0 0 ' + u(2.4) + ' ' + glow;
              countdownHeading.style.textShadow = shadow;
              countdownClock.style.textShadow = shadow;
              countdownWords.classList.toggle('panel', !!st.panel);
            }

            // The picture or looping video behind the countdown, asked for again
            // only when it is another file.
            function paintCountdownBack(s) {
              var key = s.countdownBackdrop ? s.countdownBackdrop + ':' + s.countdownBackdropKey : '';
              show(countdownBack, !!key);
              if (key === countdownBackKey) return;
              countdownBackKey = key;
              countdownBack.innerHTML = '';
              if (!key) return;
              var el = document.createElement(s.countdownBackdrop === 'video' ? 'video' : 'img');
              if (s.countdownBackdrop === 'video') {
                el.muted = true; el.loop = true; el.autoplay = true; el.playsInline = true;
              }
              el.addEventListener('error', function () { show(countdownBack, false); });
              el.src = '/api/cuenta-fondo?pin=' + encodeURIComponent(pin) + '&k=' + encodeURIComponent(s.countdownBackdropKey);
              countdownBack.appendChild(el);
            }

            // A layer that does not draw the plate (Bible, songs, announcements)
            // keeps its words back while the plate is up on the stream, and
            // until it has had time to leave.
            var coverTimer = 0;
            var coverMs = 0;
            function paintCover(s) {
              if (s.plateCover) {
                clearTimeout(coverTimer);
                coverTimer = 0;
                coverMs = s.plateCoverMs || 0;
                document.body.classList.add('cubierto');
              } else if (document.body.classList.contains('cubierto') && !coverTimer) {
                coverTimer = setTimeout(function () {
                  coverTimer = 0;
                  document.body.classList.remove('cubierto');
                }, coverMs + 30);
              }
            }

            // The name plate, with its style (the same options as on the
            // projector); above the «aviso al pie» when both are on.
            var nplate = document.getElementById('nplate');
            var nplateName = document.getElementById('nplateName');
            var nplateRole = document.getElementById('nplateRole');
            var nplateText = document.getElementById('nplateText');
            // («nplate»: «plate» is already the box behind the words of a styled layer.)
            var nplateMedia = document.getElementById('nplateMedia');
            var nplateMediaKey = '';
            var nplateTimer = 0;
            var nplateStyle = null;
            var nplateMoves = ['mov-lado', 'mov-abajo', 'mov-persiana'];
            function platePx(n) { return u(n / 10.8); }
            function plateRgba(hex, opacity) {
              var m = /^#?([0-9a-f]{6})$/i.exec(hex || '');
              var v = m ? parseInt(m[1], 16) : 0x101420;
              return 'rgba(' + (v >> 16 & 255) + ',' + (v >> 8 & 255) + ',' + (v & 255) + ',' + (opacity / 100) + ')';
            }
            // The plate's way in or out: which «fuera» it starts from (or goes
            // to), and how long. «Aparecer» and «Desvanecerse» only fade.
            function plateMove(kind, ms, out) {
              nplateMoves.forEach(function (a) { nplate.classList.remove(a); });
              if (kind === 'slide') nplate.classList.add('mov-lado');
              else if (kind === 'rise' || kind === 'drop') nplate.classList.add('mov-abajo');
              else if (kind === 'wipe') nplate.classList.add('mov-persiana');
              // The blind opens faster than it fades in, and closes without fading at all.
              var fade = kind !== 'wipe' ? 'opacity ' + ms + 'ms ease' : out ? 'opacity 0ms linear ' + ms + 'ms' : 'opacity ' + Math.min(160, ms) + 'ms ease';
              nplate.style.transition = fade + ', transform ' + ms + 'ms cubic-bezier(.2,.8,.3,1), clip-path ' + ms + 'ms ease';
            }
            function stylePlate(st) {
              var box = plateRgba(st.backgroundColor, st.backgroundOpacity);
              var accent = plateRgba(st.accentColor, 100);
              var card = nplateText.style;
              card.background = box;
              nplateMedia.style.background = box;
              card.borderRadius = nplateMedia.style.borderRadius = platePx(st.cornerRadius);
              card.width = st.width > 0 ? platePx(st.width) : '';
              card.height = st.height > 0 ? platePx(st.height) : '';
              card.borderLeft = card.borderTop = card.borderBottom = 'none';
              var band = platePx(st.accentThickness) + ' solid ' + accent;
              if (st.accentThickness > 0) {
                if (st.accent === 'left') card.borderLeft = band;
                else if (st.accent === 'top') card.borderTop = band;
                else if (st.accent === 'bottom') card.borderBottom = band;
              }
              var font = (st.fontFamily || 'Segoe UI').replace(/["']/g, '');
              nplateName.style.fontFamily = nplateRole.style.fontFamily = '"' + font + '", "Segoe UI", sans-serif';
              nplateName.style.fontSize = platePx(st.nameSize);
              nplateRole.style.fontSize = platePx(st.roleSize);
              nplateName.style.fontWeight = st.nameBold ? '600' : '400';
              nplateName.style.color = plateRgba(st.nameColor, 100);
              nplateRole.style.color = plateRgba(st.roleColor, 100);
              nplateText.style.textTransform = st.uppercase ? 'uppercase' : 'none';
              nplateText.style.textShadow = st.textShadow ? '0 ' + u(.2) + ' ' + u(1.6) + ' rgba(0,0,0,.85)' : 'none';
              nplateText.style.alignItems = st.align === 'center' ? 'center' : 'flex-start';
              if (st.nameOnAccent) {
                // «Noticias»: the name on a block of the band's colour, the role on the box below.
                card.padding = '0';
                nplateName.style.background = accent;
                nplateName.style.padding = platePx(12) + ' ' + platePx(46) + ' ' + platePx(14) + ' ' + platePx(38);
                nplateName.style.alignSelf = 'stretch';
                nplateRole.style.margin = platePx(12) + ' ' + platePx(46) + ' ' + platePx(18) + ' ' + platePx(38);
              } else {
                card.padding = platePx(22) + ' ' + platePx(52) + ' ' + platePx(24) + ' ' + platePx(38);
                nplateName.style.background = 'none';
                nplateName.style.padding = '0';
                nplateName.style.alignSelf = '';
                nplateRole.style.margin = u(.4) + ' 0 0 ' + u(.2);
              }
              // Where: bottom left, centre or right, at its distance from the side.
              nplate.classList.toggle('centro', st.align === 'center');
              nplate.style.left = st.align === 'left' ? platePx(st.marginSide) : '';
              nplate.style.right = st.align === 'right' ? platePx(st.marginSide) : '';
              nplate.style.setProperty('--dx', u(st.align === 'right' ? 11 : -11));
              // Without a box, the picture keeps a little room from the words.
              nplateMedia.style.margin = st.backgroundOpacity > 0 ? '0' : '0 ' + u(1.7);
              nplateText.style.zoom = nplateMedia.style.zoom = (st.scale || 100) / 100;
            }
            // The quick text stays with the plate up: it keeps to the space above
            // it, shrinking until it fits there. Anything else goes under it.
            var canvasSize = '', canvasUnits = 0;
            function roomForPlate(on) {
              if (!on || nplate.classList.contains('oculto')) {
                if (canvas.style.paddingBottom) {
                  canvas.style.paddingBottom = '';
                  if (canvasSize) canvas.style.fontSize = canvasSize;
                }
                return;
              }
              // offsetTop leaves out the plate's way in or out.
              // In the frame, not the window: a vertical stream draws a 9:16 frame.
              var frameHeight = vertical ? document.body.offsetHeight : innerHeight;
              canvas.style.paddingBottom = fh(((frameHeight - nplate.offsetTop) / frameHeight * 100 + 2.8).toFixed(2));
              var units = canvasUnits || 5;
              for (var i = 0; i < 25 && canvas.scrollHeight > canvas.clientHeight + 1 && units > 1.5; i++) {
                units *= 0.93;
                canvas.style.fontSize = u(units.toFixed(2));
              }
            }
            function paintPlate(s) {
              var on = !!(s.plateName || s.plateRole);
              var st = s.plateStyle || nplateStyle;
              var bottom = st ? st.marginBottom / 10.8 : 10.2;
              nplate.style.bottom = s.overlay ? 'max(' + u(bottom) + ', calc(' + overlay.offsetHeight + 'px + ' + u(3.7) + '))' : u(bottom);
              if (on) {
                clearTimeout(nplateTimer);
                nplateTimer = 0;
                document.body.classList.toggle('tapado', !s.plateBesideWords);
                if (st) { nplateStyle = st; stylePlate(st); }
                nplateName.textContent = s.plateName || '';
                nplateRole.textContent = s.plateRole || '';
                show(nplateName, !!s.plateName);
                show(nplateRole, !!s.plateRole);
                nplate.classList.toggle('derecha', !!s.plateImageRight);
                nplate.classList.toggle('arte', s.plateImage === 'arte');
                paintPlateMedia(s);
                if (nplate.classList.contains('oculto')) {
                  // Starts outside (or closed) with its own way in, then comes in.
                  plateMove(st ? st.enter : 'slide', st ? st.enterMs : 420);
                  nplate.classList.add('fuera');
                  show(nplate, true);
                  void nplate.offsetWidth;
                }
                nplate.classList.remove('fuera');
                roomForPlate(!!s.plateBesideWords);
              } else if (!nplate.classList.contains('oculto') && !nplateTimer) {
                // Out the way its style says. The next reports must not start the wait again.
                var ms = nplateStyle ? nplateStyle.exitMs : 320;
                plateMove(nplateStyle ? nplateStyle.exit : 'fade', ms, true);
                void nplate.offsetWidth;
                nplate.classList.add('fuera');
                nplateTimer = setTimeout(function () {
                  show(nplate, false);
                  nplateTimer = 0;
                  nplateMedia.innerHTML = '';
                  nplateMediaKey = '';
                  document.body.classList.remove('tapado');
                  roomForPlate(false);
                }, ms + 30);
              } else if (nplate.classList.contains('oculto')) {
                roomForPlate(false);
              }
            }

            // The plate's picture or looping video, asked for again only when
            // it is another file.
            var nplateMediaOk = true;
            function paintPlateMedia(s) {
              var key = s.plateImage ? s.plateImage + ':' + s.plateImageKey + ':' + (nplateStyle && nplateStyle.scale) : '';
              if (key !== nplateMediaKey) nplateMediaOk = true;
              show(nplateMedia, !!key && nplateMediaOk);
              if (key === nplateMediaKey) return;
              nplateMediaKey = key;
              nplateMedia.innerHTML = '';
              if (!key) return;
              function fail() { nplateMediaOk = false; show(nplateMedia, false); }
              var src = '/api/placa?pin=' + encodeURIComponent(pin) + '&k=' + encodeURIComponent(s.plateImageKey);
              var el = document.createElement(s.plateImage === 'video' ? 'video' : 'img');
              if (s.plateImage === 'video') {
                el.muted = true; el.loop = true; el.autoplay = true; el.playsInline = true;
                // A video the browser cannot draw (HEVC, the iPhone's) plays with
                // no picture: the card then goes without the empty box.
                el.addEventListener('loadedmetadata', function () { if (!el.videoWidth) fail(); });
              }
              el.addEventListener('error', fail);
              if (s.plateImage === 'arte') {
                var scale = (nplateStyle && nplateStyle.scale || 100) / 100;
                el.addEventListener('load', function () { el.style.height = platePx(el.naturalHeight * scale); });
              }
              el.src = src;
              nplateMedia.appendChild(el);
            }

            // The words as plain paragraphs: the reference (or CORO) first, then
            // the text, then the second version. Nothing from the theme.
            function paintRaw(s) {
              var tag = s.label || s.caption || '';
              var text = s.showText ? (s.mainText || '') : '';
              var second = text ? (s.secondaryText || '') : '';
              document.getElementById('rmain').textContent = text;
              document.getElementById('rsecondary').textContent = second;
              document.getElementById('rlabel').textContent = text ? tag : '';
              show(document.getElementById('rsecondary'), !!second);
              show(document.getElementById('rlabel'), !!(text && tag));
            }

            var stage = document.getElementById('stage');
            var swrap = document.getElementById('swrap');
            var plate = document.getElementById('plate');
            var smain = document.getElementById('smain');
            var ssecondary = document.getElementById('ssecondary');
            var label = document.getElementById('label');
            var sgrad = document.getElementById('sgrad');
            var sbg = document.getElementById('sbg');
            var bgKey = '';
            var contentKey = '';
            // The layer of the words on show, for their exit (and to tell a change from a switch of layer).
            var styledLayer = '';
            var styleKey = '';

            // «r,g,b» of a colour, for the shadows that take the plate's colour.
            function rgbOf(hex) {
              var h = String(hex || '').replace('#', '');
              if (h.length !== 6 || isNaN(parseInt(h, 16))) h = '000000';
              var n = parseInt(h, 16);
              return (n >> 16 & 255) + ',' + (n >> 8 & 255) + ',' + (n & 255);
            }

            function rgba(hex, a) {
              var h = String(hex || '').replace('#', '');
              if (h.length !== 6 || isNaN(parseInt(h, 16))) h = '000000';
              var n = parseInt(h, 16);
              return 'rgba(' + (n >> 16 & 255) + ',' + (n >> 8 & 255) + ',' + (n & 255) + ',' + a + ')';
            }

            // Dark text over a light accent, light over a dark one: the tab
            // stays readable whatever colour the operator picks.
            function onColor(hex) {
              var h = String(hex || '').replace('#', '');
              var n = parseInt(h.length === 6 ? h : '000000', 16);
              var l = 0.299 * (n >> 16 & 255) + 0.587 * (n >> 8 & 255) + 0.114 * (n & 255);
              return l > 150 ? '#0A1114' : '#FFFFFF';
            }

            // The fixed picture, video or colour behind everything. It is there
            // while the page is on, and leaves with Black, Clear and Logo like
            // everything else. Rebuilt only when it changes, or the video would
            // start over at every poll.
            function paintBackground(s) {
              var st = s.style;
              var key = '';
              if (st && !s.blank && st.background === 'color') key = 'c:' + st.backgroundColor;
              else if (st && !s.blank && st.background === 'file' && st.backgroundFile)
                key = 'f:' + st.backgroundFile + ':' + (st.backgroundUrl || canal);
              if (key === bgKey) return;
              bgKey = key;
              sbg.textContent = '';
              sbg.style.background = 'transparent';
              if (!key) return;
              if (key.charAt(0) === 'c') { sbg.style.background = st.backgroundColor; return; }

              var video = /\.(mp4|m4v|webm|mov)$/i.test(st.backgroundFile);
              var el = document.createElement(video ? 'video' : 'img');
              el.src = st.backgroundUrl || '/api/fondo?pin=' + encodeURIComponent(pin) + '&canal=' + encodeURIComponent(canal);
              if (video) {
                el.autoplay = true; el.loop = true; el.muted = true; el.playsInline = true;
                el.addEventListener('canplay', function () { el.play().catch(function () {}); });
              }
              sbg.appendChild(el);
            }

            // The layer with its own design: the words inside #plate, set top,
            // centre or bottom with the safety margin.
            function paintStyled(s) {
              var st = s.style;
              var text = s.showText ? (s.mainText || '') : '';
              var tag = st.showLabel ? (s.label || '') : '';
              var kind = st.plate || 'tab';
              var pos = st.position || 'bottom';
              var op = (st.plateOpacity == null ? 85 : st.plateOpacity) / 100;
              var base = st.fontSize / 1080 * 100;

              // Nothing changed: leave it alone, or the fade would replay at every poll.
              // A new text fades; a change of design alone (the style editor
              // is open) is applied on the spot, with no fade at all.
              var cKey = JSON.stringify([text, s.secondaryText, tag, s.mainMarks, s.secondaryMarks, s.emphasis]);
              var sKey = JSON.stringify([st, !!s.overlay]);
              if (cKey === contentKey && sKey === styleKey) return;
              var textChanged = cKey !== contentKey;
              contentKey = cKey;
              styleKey = sKey;

              var shown = swrap.style.opacity === '1' && !!smain.textContent;
              if (!text) {
                // The exit: the words go the way the layer they belong to says.
                var out = moveOf('exit', true, styledLayer);
                var oms = moveMs(out);
                swrap.style.transition = oms > 0 ? 'opacity ' + oms + 'ms ease-in, transform ' + oms + 'ms ease-in' : 'none';
                swrap.style.opacity = '0';
                if (shown && oms > 0) swrap.style.transform = offsetOf(out, true);
                sgrad.style.opacity = '0';
                return;
              }

              var arrive = null;
              if (textChanged) {
                // One text to the next is the change: the old one stays as a copy
                // that goes away while the new one comes in, so there is never a
                // moment with nothing on the screen. From one layer to another
                // (a verse after a song, on the page with everything) it is the
                // exit of the one and the entrance of the other.
                if (!shown) {
                  arrive = moveOf('enter', true);
                } else if (styledLayer !== textLayer) {
                  leaveGhost(stage, moveOf('exit', true, styledLayer));
                  arrive = moveOf('enter', true);
                } else {
                  arrive = moveOf('change', true);
                  leaveGhost(stage, arrive);
                }
                styledLayer = textLayer;
                swrap.style.transition = 'none';
                swrap.style.opacity = '0';
                swrap.style.transform = moveMs(arrive) > 0 ? offsetOf(arrive, false) : 'none';
                void swrap.offsetWidth;
              }

              var own = !!st.box && st.box !== 'auto';
              var m = st.marginPercent || 0;
              stage.className = 'p-' + pos + ' k-' + kind + ' l-' + (st.labelAlign || 'center') + (st.labelBelow ? ' v-below' : '') + (own ? ' box-own' : '');
              label.style.fontSize = (0.36 * (st.labelSize || 100) / 100).toFixed(3) + 'em';
              stage.style.padding = u(m) + ' ' + fw(m) + ' ' + u(s.overlay && pos === 'bottom' ? Math.max(m, 14) : m);
              stage.style.setProperty('--accent', st.accentColor);
              stage.style.setProperty('--onaccent', onColor(st.accentColor));
              stage.style.setProperty('--plate', rgba(st.plateColor, op));
              stage.style.setProperty('--plateglass', rgba(st.plateColor, op * 0.65));
              stage.style.setProperty('--halo', rgba(st.plateColor, op * 0.95));
              stage.style.setProperty('--pc', rgbOf(st.plateColor));
              stage.style.setProperty('--k', op);
              if (own) {
                var angle = st.boxAngle == null ? 90 : st.boxAngle;
                var fill = st.box === 'color' ? rgba(st.plateColor, op)
                  : st.box === 'gradient' ? 'linear-gradient(' + angle + 'deg,' + rgba(st.plateColor, op) + ',' + rgba(st.plateColor, 0) + ')'
                  : 'none';
                var bwid = (st.boxBorderWidth || 0) / 100;
                var pad = (st.boxPadding == null ? 100 : st.boxPadding) / 100;
                stage.style.setProperty('--boxbg', fill);
                stage.style.setProperty('--boxborder', bwid > 0 ? bwid + 'em solid ' + st.boxBorderColor : 'none');
                stage.style.setProperty('--boxradius', ((st.boxRadius == null ? 30 : st.boxRadius) / 100) + 'em');
                stage.style.setProperty('--boxblur', st.boxBlur > 0 ? 'blur(' + u(st.boxBlur / 10) + ')' : 'none');
                stage.style.setProperty('--boxpady', (0.45 * pad) + 'em');
                stage.style.setProperty('--boxpadx', (0.9 * pad) + 'em');
              }
              stage.style.color = st.textColor;
              stage.style.fontFamily = "'" + (st.fontFamily || 'Segoe UI') + "', 'Segoe UI', sans-serif";
              stage.style.fontWeight = st.bold ? '700' : '400';
              stage.style.textTransform = st.uppercase ? 'uppercase' : 'none';
              swrap.style.maxWidth = 'min(' + fw(st.widthPercent) + ', 100%)';

              setText(smain, text, s.mainMarks, s.emphasis);
              show(ssecondary, !!s.secondaryText);
              setText(ssecondary, s.secondaryText || '', s.secondaryMarks);
              show(label, !!tag);
              label.textContent = tag;

              // The words shrink in steps of 5 % until the plate fits in the
              // top half of the screen, as the projector does.
              var scale = 1;
              stage.style.fontSize = u(base.toFixed(2));
              var sqr = document.getElementById('sqr');
              for (var i = 0; i < 20 && swrap.offsetHeight - sqr.offsetHeight > document.body.clientHeight * 0.5 && scale > 0.3; i++) {
                scale -= 0.05;
                stage.style.fontSize = u((base * scale).toFixed(2));
              }

              // The gradient: the third of the screen on the side of the position.
              // An own box replaces it, as it does the box of any other plate.
              // Asked for on its own (edgeGradient), it goes behind any plate or box.
              if (st.edgeGradient || (kind === 'gradient' && !own)) {
                var gi = st.edgeGradientIntensity === undefined ? 1 : st.edgeGradientIntensity / 100;
                var c = rgba(st.plateColor, op * gi), c0 = rgba(st.plateColor, 0);
                sgrad.style.top = pos === 'top' ? '0' : pos === 'center' ? '32%' : 'auto';
                sgrad.style.bottom = pos === 'bottom' ? '0' : 'auto';
                sgrad.style.height = pos === 'center' ? '36%' : '38%';
                sgrad.style.background = pos === 'top' ? 'linear-gradient(to bottom,' + c + ' 0%,' + rgba(st.plateColor, op * gi * 0.55) + ' 55%,' + c0 + ' 100%)'
                  : pos === 'center' ? 'linear-gradient(to bottom,' + c0 + ' 0%,' + c + ' 50%,' + c0 + ' 100%)'
                  : 'linear-gradient(to top,' + c + ' 0%,' + rgba(st.plateColor, op * 0.55) + ' 55%,' + c0 + ' 100%)';
                sgrad.style.opacity = '1';
              } else {
                sgrad.style.opacity = '0';
              }

              if (textChanged) {
                void swrap.offsetWidth;
                var ams = moveMs(arrive);
                swrap.style.transition = ams > 0 ? 'opacity ' + ams + 'ms ease-out, transform ' + ams + 'ms ease-out' : 'none';
                swrap.style.opacity = '1';
                swrap.style.transform = 'none';
              }
            }

            var legacyKey = null;
            var legacyLayer = '';
            function paintLegacy(s) {
              // With transitions set, the words come in, change and go with the
              // movements of their layer. It is written again at every poll, so
              // only a change of words counts.
              var key = s.showText
                ? JSON.stringify([s.mainText, s.secondaryText, s.caption, s.mainMarks && s.mainMarks.length]) : '';
              var changed = legacyKey !== null && key !== legacyKey;
              var arrive = null;
              if (changed) {
                var leave = null;
                if (legacyKey && !key) leave = moveOf('exit', false, legacyLayer);
                else if (legacyKey && legacyLayer !== textLayer) { leave = moveOf('exit', false, legacyLayer); arrive = moveOf('enter', false); }
                else if (legacyKey) { arrive = moveOf('change', false); leave = arrive; }
                else arrive = moveOf('enter', false);
                if (leave) {
                  leaveGhost(canvas, leave);
                  if (!caption.classList.contains('oculto')) leaveGhost(caption, leave);
                }
              }
              legacyKey = key;
              if (key) legacyLayer = textLayer;

              // Sizes come over as points on the 1080-high canvas the
              // projector renders to, so they are turned into viewport
              // units and the stream can be any resolution.
              var size = u((s.fontSize / 1080 * 100).toFixed(2));
              canvas.style.fontSize = size;
              canvasSize = size;
              canvasUnits = s.fontSize / 1080 * 100;
              canvas.style.color = s.color || '#FFFFFF';
              canvas.style.fontFamily = "'" + (s.fontFamily || 'Segoe UI') + "', 'Segoe UI', sans-serif";
              canvas.style.fontWeight = s.bold ? '600' : '400';
              canvas.style.fontStyle = s.italic ? 'italic' : 'normal';
              canvas.style.textAlign = s.alignH === 'left' ? 'left' : s.alignH === 'right' ? 'right' : 'center';
              canvas.className = s.alignV === 'top' ? 'arriba' : s.alignV === 'bottom' ? 'abajo' : 'centro';

              // The halo that keeps white text readable over a bright camera.
              var w = (s.outlineWidth || 0) / 1080 * 100;
              canvas.style.textShadow = w > 0
                ? [[-1,-1],[1,-1],[-1,1],[1,1],[0,-1.4],[0,1.4],[-1.4,0],[1.4,0]]
                    .map(function (d) {
                      return u((d[0]*w).toFixed(2)) + ' ' + u((d[1]*w).toFixed(2)) + ' 0 ' + (s.outlineColor || '#000');
                    }).join(',')
                : '0 0 ' + u(1.4) + ' rgba(0,0,0,.85)';

              setText(main, s.showText ? (s.mainText || '') : '', s.showText ? s.mainMarks : [], s.showText ? s.emphasis : null);
              show(secondary, s.showText && !!s.secondaryText);
              setText(secondary, s.secondaryText || '', s.secondaryMarks);
              show(caption, s.showText && !!s.caption);
              caption.textContent = s.caption || '';
              caption.style.color = s.color || '#FFFFFF';

              // The lower third owns the bottom of the screen while it is up,
              // so the caption steps out of its way instead of under it.
              caption.style.bottom = u(s.overlay ? 13 : 4);

              var ams = moveMs(arrive);
              if (key && ams > 0) {
                fadeIn(canvas, ams, offsetOf(arrive, false));
                if (s.caption) fadeIn(caption, ams, offsetOf(arrive, false));
              }
            }

            // Se pregunta tres veces por segundo mientras todo va bien. Si la
            // dirección quedó con un PIN viejo, insistir a ese ritmo hace que
            // la computadora bloquee a este equipo por golpear la puerta: ante
            // un rechazo se espera cada vez más, hasta diez segundos.
            var espera = 300;

            function poll() {
              fetch('/api/output?pin=' + encodeURIComponent(pin) + '&canal=' + encodeURIComponent(canal))
                .then(function (r) {
                  if (r.status === 403 || r.status === 429) {
                    espera = Math.min(espera * 2, 10000);
                    return null;
                  }
                  espera = 300;
                  return r.ok ? r.json() : null;
                })
                .then(function (s) { if (s) paint(s); })
                .catch(function () { /* la computadora se fue: dejamos lo último en pantalla */ })
                .then(function () { setTimeout(poll, espera); });
            }

            // The style editor's preview loads the page from a string (about:blank),
            // calls paint() itself and has no server to ask. Any page served over
            // http polls, also inside the app's own WebView2 (the TRANSMISIÓN tab
            // and the Multivista): window.chrome.webview exists there too, so it
            // cannot be what tells them apart.
            if (/^https?:$/.test(location.protocol)) poll();
          </script>
        </body>
        </html>
        """;
}
