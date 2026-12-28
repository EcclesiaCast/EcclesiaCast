namespace EcclesiaCast.App.Remote;

public static class MusicianPage
{
    public const string Html = """
<!doctype html>
<html lang="es">
<head>
  <meta charset="utf-8">
  <meta name="viewport" content="width=device-width,initial-scale=1">
  <title>Vista de músicos</title>
  <style>
    :root { color-scheme: dark; --accent:#ffb347; --panel:#1d212b; --line:#343b49; }
    * { box-sizing:border-box; }
    body { margin:0; background:#11141b; color:#f7f7f7; font-family:Segoe UI,system-ui,sans-serif; }
    header { position:sticky; top:0; z-index:5; padding:14px 18px; background:#171b24; border-bottom:1px solid var(--line); }
    h1 { margin:0; font-size:22px; }
    .meta { display:flex; flex-wrap:wrap; gap:8px 16px; margin-top:8px; color:#c8ceda; }
    .meta strong { color:var(--accent); }
    #directorLayout { display:block; }
    #directorLayout.director { display:grid; grid-template-columns:270px minmax(0,1fr); gap:18px; max-width:1280px; margin:auto; padding:18px; }
    #setlistPanel { display:none; }
    #directorLayout.director #setlistPanel { display:block; position:sticky; top:110px; align-self:start; max-height:calc(100vh - 130px); overflow:auto; padding:14px; background:var(--panel); border:1px solid var(--line); border-radius:10px; }
    #setlistPanel h2 { margin:0 0 12px; color:var(--accent); font-size:18px; }
    .setlist-item { display:grid; grid-template-columns:24px minmax(0,1fr) auto auto; gap:8px; align-items:center; padding:9px; margin-bottom:7px; border:1px solid var(--line); border-radius:7px; background:#171b24; }
    .setlist-item.active { border-color:var(--accent); background:#2a2518; }
    .setlist-number { color:#9ea7b7; font-size:12px; }
    .setlist-title { overflow:hidden; text-overflow:ellipsis; white-space:nowrap; font-size:13px; }
    .setlist-key { color:var(--accent); font-size:16px; font-weight:700; }
    .setlist-transpose { color:#9ea7b7; font-size:11px; text-align:right; }
    main { max-width:1100px; margin:auto; padding:18px; }
    #directorLayout.director main { max-width:none; margin:0; padding:0; }
    .section { margin:0 0 18px; padding:16px; background:var(--panel); border:1px solid var(--line); border-left:4px solid var(--section-color,var(--accent)); border-radius:10px; }
    .section.active { border-color:var(--section-color,var(--accent)); box-shadow:0 0 0 1px var(--section-color,var(--accent)); }
    .section-title { color:var(--section-color,var(--accent)); font-size:18px; font-weight:700; margin-bottom:12px; }
    .chart-line { margin:5px 0 12px; }
    .chords, .lyrics { font-family:Consolas,"Courier New",monospace; white-space:pre; overflow-x:auto; }
    .chords { min-height:1.35em; color:var(--accent); font-weight:700; font-size:18px; }
    .lyrics { color:#fff; font-size:18px; line-height:1.35; }
    .detail { color:#70d4ff; font-size:.72em; font-weight:600; }
    .chord-link { appearance:none; border:0; padding:0; background:transparent; color:var(--accent); font:inherit; font-weight:700; cursor:pointer; }
    .chord-link:hover { color:#ffe0a3; }
    .suggestion { position:absolute; z-index:9; margin-top:-35px; padding:5px 8px; border-radius:5px; background:#70d4ff; color:#10131a; font-size:12px; font-weight:700; white-space:nowrap; }
    .tools { display:flex; flex-wrap:wrap; gap:10px; align-items:center; margin-left:auto; }
    .tools label { display:flex; align-items:center; gap:6px; color:#c8ceda; font-size:12px; }
    .tools select { padding:6px 8px; border:1px solid var(--line); border-radius:5px; background:#252b36; color:#fff; }
    #clock { margin-left:16px; color:#fff; font-family:Consolas,"Courier New",monospace; font-size:24px; font-weight:700; white-space:nowrap; }
    #stageNotes { display:none; margin-top:10px; padding:10px 12px; border:1px solid var(--accent); border-radius:7px; background:#30291b; color:#fff; white-space:pre-wrap; overflow-wrap:anywhere; }
    #stageNotes.visible { display:block; }
    #stageNotes strong { color:var(--accent); }
    #modalOverlay { display:none; position:fixed; inset:0; z-index:1000; align-items:center; justify-content:center; background:rgba(0,0,0,.72); }
    #modalOverlay.open { display:flex; }
    #modalContent { max-width:min(92vw,560px); padding:18px; border:1px solid var(--accent); border-radius:10px; background:#1d212b; text-align:center; }
    #modalTitle { margin:0 0 12px; color:var(--accent); }
    #modalImage { display:block; max-width:100%; max-height:70vh; margin:auto; background:#fff; border-radius:6px; }
    #modalFallback { display:none; color:#c8ceda; margin-top:10px; }
    .empty { padding:35px; text-align:center; color:#9ea7b7; }
    #metro { display:none; align-items:center; gap:10px; margin-left:auto; }
    #metro.visible { display:flex; }
    #leds { display:flex; gap:5px; }
    .led { width:11px; height:11px; border-radius:50%; background:#3a404d; }
    .led.active { background:var(--accent); box-shadow:0 0 8px var(--accent); }
    button { border:1px solid var(--line); border-radius:6px; padding:7px 12px; background:#252b36; color:#fff; cursor:pointer; }
    button:hover { border-color:var(--accent); }
    .error { color:#ff8f8f; }
    @media (max-width:650px) {
      header { padding:10px 12px; }
      main { padding:10px; }
      .section { padding:12px; }
      .chords,.lyrics { font-size:16px; }
      #directorLayout.director { grid-template-columns:1fr; }
      #directorLayout.director #setlistPanel { position:static; max-height:none; }
    }
  </style>
</head>
<body>
  <header>
    <div style="display:flex;align-items:center;gap:12px">
      <div>
        <h1 id="title">Vista de músicos</h1>
        <div id="artist" class="meta"></div>
      </div>
      <div class="tools">
        <label>Instrumento
          <select id="instrumentSelect">
            <option value="guitar">Guitarra</option>
            <option value="piano">Piano</option>
            <option value="cuatro">Cuatro</option>
          </select>
        </label>
        <label><input id="suggestionsToggle" type="checkbox"> Sugerencias</label>
      </div>
      <div id="metro">
        <div id="leds"></div>
        <button id="metroButton" type="button">▶ Metrónomo</button>
      </div>
      <div id="clock">--:-- --</div>
    </div>
    <div id="meta" class="meta"></div>
    <div id="stageNotes"><strong>Notas:</strong> <span id="stageNotesText"></span></div>
  </header>
  <div id="directorLayout">
    <aside id="setlistPanel">
      <h2>Setlist</h2>
      <div id="setlistRows"></div>
    </aside>
    <main id="main"><div class="empty">Cargando canción...</div></main>
  </div>
  <div id="modalOverlay">
    <div id="modalContent">
      <h3 id="modalTitle">Acorde</h3>
      <img id="modalImage" alt="Diagrama del acorde">
      <div id="modalFallback">No hay diagrama disponible para este acorde.</div>
    </div>
  </div>
  <script>
    const params = new URLSearchParams(location.search);
    const pin = params.get('pin') || '';
    const director = params.get('director') === '1';
    const main = document.getElementById('main');
    const directorLayout = document.getElementById('directorLayout');
    let chart = null;
    let metroTimer = null;
    let metroBeat = 0;
    let audioContext = null;
    let metroSignature = '';
    let chordClickTimer = null;
    let suggestionsEnabled = params.get('sugerencias') === '1';

    const modeNames = {
      Ionian:'Jónico', Dorian:'Dórico', Mixolydian:'Mixolidio',
      Aeolian:'Eólico', Pentatonic:'Pentatónico'
    };

    const sectionColors = [
      ['intro', '#4caf50'],
      ['pre-coro', '#00bcd4'],
      ['pre coro', '#00bcd4'],
      ['coro', '#ff9800'],
      ['estribillo', '#ff9800'],
      ['puente', '#9c27b0'],
      ['interludio', '#607d8b'],
      ['solo', '#ffeb3b'],
      ['vamp', '#607d8b'],
      ['coda', '#e91e63'],
      ['outro', '#f44336'],
      ['final', '#e91e63'],
      ['estrofa', '#2196f3'],
      ['verso', '#2196f3']
    ];

    function sectionColor(label) {
      const normalized = (label || '').toLowerCase()
        .normalize('NFD').replace(/[\u0300-\u036f]/g, '');
      return sectionColors.find(([word]) => normalized.includes(word))?.[1] || '#ffb347';
    }

    function chordRoot(chord) {
      return (chord || '').match(/^([A-G][#b]?)/i)?.[1] || '';
    }

    function suggestionFor(actual, next) {
      if (!next) return 'Fin';
      const scale = ['C','C#','D','D#','E','F','F#','G','G#','A','A#','B'];
      const flats = {'Db':'C#','Eb':'D#','Fb':'E','Gb':'F#','Ab':'G#','Bb':'A#','Cb':'B'};
      const first = flats[chordRoot(actual)] || chordRoot(actual);
      const second = flats[chordRoot(next)] || chordRoot(next);
      const a = scale.indexOf(first);
      const b = scale.indexOf(second);
      if (a < 0 || b < 0) return '—';
      const distance = (b - a + 12) % 12;
      const quality = (next || '').slice(chordRoot(next).length);
      const minor = /m/i.test(quality) && !/maj/i.test(quality);
      if (distance === 2) return `Paso: ${scale[(a + 1) % 12]}dim`;
      if (distance === 1 || distance === 11) return 'Paso cromático';
      if (distance === 5 || distance === 7) return 'Salto natural (4ª/5ª)';
      if (distance === 4) return `Paso de unión: ${scale[(a + 2) % 12]}${minor ? 'm' : ''}`;
      if (distance === 3) return `Paso de paso: ${scale[(a + 2) % 12]}7`;
      return `Salto de ${distance} tonos`;
    }

    function showSuggestion(element, chord) {
      const links = [...document.querySelectorAll('.chord-link')];
      const index = links.indexOf(element);
      const next = index >= 0 ? links[index + 1]?.dataset.chord : null;
      element.querySelector('.suggestion')?.remove();
      const tip = document.createElement('span');
      tip.className = 'suggestion';
      tip.textContent = '💡 ' + suggestionFor(chord, next);
      element.append(tip);
      setTimeout(() => tip.remove(), 4000);
    }

    function pianoSvg(chord) {
      const root = chordRoot(chord);
      const scale = ['C','C#','D','D#','E','F','F#','G','G#','A','A#','B'];
      const flats = {'Db':'C#','Eb':'D#','Fb':'E','Gb':'F#','Ab':'G#','Bb':'A#','Cb':'B'};
      const start = scale.indexOf(flats[root] || root);
      const quality = chord.slice(root.length);
      const minor = /m/i.test(quality) && !/maj/i.test(quality);
      const tones = start < 0 ? [] : [0, minor ? 3 : 4, 7].map(i => (start + i) % 12);
      let white = -1;
      const rectangles = scale.map((note,index) => {
        const black = note.includes('#');
        if (!black) {
          white++;
          return `<rect x="${white*34}" y="4" width="32" height="150" rx="3" fill="${tones.includes(index) ? '#ffb347' : '#fff'}" stroke="#111"/>`;
        }
        const before = scale.slice(0,index).filter(n => !n.includes('#')).length;
        return `<rect x="${before*34-10}" y="4" width="20" height="92" rx="2" fill="${tones.includes(index) ? '#ffb347' : '#222'}" stroke="#111"/>`;
      }).join('');
      return 'data:image/svg+xml;charset=utf-8,' + encodeURIComponent(
        `<svg xmlns="http://www.w3.org/2000/svg" width="260" height="160" viewBox="0 0 260 160">${rectangles}<text x="130" y="152" text-anchor="middle" fill="#111" font-family="sans-serif" font-size="18">${chord}</text></svg>`
      );
    }

    function cuatroSvg(chord) {
      const strings = [0,1,2,3].map(i =>
        `<line x1="${28+i*42}" y1="25" x2="${28+i*42}" y2="135" stroke="#333" stroke-width="2"/>`
      ).join('');
      const frets = [0,1,2,3,4].map(i =>
        `<line x1="20" y1="${25+i*27}" x2="154" y2="${25+i*27}" stroke="#777" stroke-width="2"/>`
      ).join('');
      return 'data:image/svg+xml;charset=utf-8,' + encodeURIComponent(
        `<svg xmlns="http://www.w3.org/2000/svg" width="180" height="180" viewBox="0 0 180 180"><rect width="180" height="180" rx="10" fill="#fff"/>${strings}${frets}<circle cx="91" cy="79" r="10" fill="#ffb347"/><text x="90" y="167" text-anchor="middle" fill="#111" font-family="sans-serif" font-size="18">${chord}</text></svg>`
      );
    }

    function showChordModal(chord) {
      const instrument = document.getElementById('instrumentSelect').value;
      const modal = document.getElementById('modalOverlay');
      const image = document.getElementById('modalImage');
      const fallback = document.getElementById('modalFallback');
      document.getElementById('modalTitle').textContent = chord;
      fallback.style.display = 'none';
      image.style.display = 'block';
      image.onerror = () => {
        image.style.display = 'none';
        fallback.style.display = 'block';
      };
      image.src = instrument === 'guitar'
        ? '/api/acorde?pin=' + encodeURIComponent(pin) + '&chord=' + encodeURIComponent(chord)
        : instrument === 'piano' ? pianoSvg(chord) : cuatroSvg(chord);
      modal.classList.add('open');
    }

    function handleChordClick(event, chord, element) {
      event.stopPropagation();
      if (!suggestionsEnabled) {
        showChordModal(chord);
        return;
      }
      if (chordClickTimer) {
        clearTimeout(chordClickTimer);
        chordClickTimer = null;
        showChordModal(chord);
      } else {
        chordClickTimer = setTimeout(() => {
          chordClickTimer = null;
          showSuggestion(element, chord);
        }, 300);
      }
    }

    function renderChordLine(line) {
      const wrap = document.createElement('div');
      wrap.className = 'chart-line';
      const chords = document.createElement('div');
      chords.className = 'chords';
      let cursor = 0;
      for (const chord of line.chords || []) {
        if (chord.position > cursor)
          chords.append(document.createTextNode(' '.repeat(chord.position - cursor)));
        else if (chord.position === cursor && cursor > 0)
          chords.append(document.createTextNode(' '));

        if (chord.detail && chord.detailBefore) {
          const detail = document.createElement('span');
          detail.className = 'detail';
          detail.textContent = '(' + chord.detail + ')';
          chords.append(detail);
        }

        const mark = document.createElement('button');
        mark.type = 'button';
        mark.className = 'chord-link';
        mark.dataset.chord = chord.chord;
        mark.textContent = chord.chord;
        mark.onclick = event => handleChordClick(event, chord.chord, mark);
        chords.append(mark);

        if (chord.detail && !chord.detailBefore) {
          const detail = document.createElement('span');
          detail.className = 'detail';
          detail.textContent = '(' + chord.detail + ')';
          chords.append(detail);
        }
        cursor = chord.position;
      }

      const lyrics = document.createElement('div');
      lyrics.className = 'lyrics';
      lyrics.textContent = line.text;
      wrap.append(chords, lyrics);
      return wrap;
    }

    function renderChart(value) {
      chart = value;
      document.getElementById('title').textContent = value.title || 'Vista de músicos';
      document.getElementById('artist').textContent = value.artist || '';
      const key = value.transposedKey || value.key || '';
      const transpose = value.transpose ? (value.transpose > 0 ? '+' + value.transpose : value.transpose) : '0';
      const meta = [
        key ? ['Tonalidad', key] : null,
        value.timeSignature ? ['Compás', value.timeSignature] : null,
        value.bpm ? ['BPM', value.bpm] : null,
        value.mode ? ['Modo', modeNames[value.mode] || value.mode] : null,
        value.beatsPerChord ? ['Beats/acorde', value.beatsPerChord] : null,
        ['Transposición', transpose]
      ].filter(Boolean);
      const metaBox = document.getElementById('meta');
      metaBox.innerHTML = '';
      for (const item of meta) {
        const span = document.createElement('span');
        const label = document.createElement('strong');
        label.textContent = item[0] + ':';
        span.append(label, ' ' + item[1]);
        metaBox.append(span);
      }

      const notes = document.getElementById('stageNotes');
      const notesText = document.getElementById('stageNotesText');
      const hasNotes = typeof value.notes === 'string' && value.notes.trim().length > 0;
      notes.classList.toggle('visible', hasNotes);
      notesText.textContent = hasNotes ? value.notes.trim() : '';

      main.innerHTML = '';
      renderSetlist(value.setlist || []);
      if (!value.songId || !value.sections.length) {
        main.innerHTML = '<div class="empty">No hay una canción abierta.</div>';
        document.getElementById('metro').classList.remove('visible');
        stopMetro();
        return;
      }

      value.sections.forEach((section, index) => {
        const card = document.createElement('section');
        card.className = 'section' + (index === value.slideIndex ? ' active' : '');
        card.style.setProperty('--section-color', sectionColor(section.label));
        card.dataset.index = index;
        const title = document.createElement('div');
        title.className = 'section-title';
        title.textContent = section.label;
        card.append(title);
        for (const line of section.lines)
          card.append(renderChordLine(line));
        main.append(card);
      });

      const active = main.querySelector('.section.active');
      if (active)
        active.scrollIntoView({behavior:'smooth', block:'center'});

      setupMetro(value);
    }

    function renderSetlist(items) {
      const rows = document.getElementById('setlistRows');
      rows.innerHTML = '';
      directorLayout.classList.toggle('director', director);
      if (!director)
        return;

      if (!items.length) {
        const empty = document.createElement('div');
        empty.className = 'empty';
        empty.textContent = 'El setlist está vacío.';
        rows.append(empty);
        return;
      }

      items.forEach(item => {
        const row = document.createElement('div');
        row.className = 'setlist-item' + (item.active ? ' active' : '');
        const number = document.createElement('span');
        number.className = 'setlist-number';
        number.textContent = String(item.index + 1).padStart(2, '0');
        const title = document.createElement('span');
        title.className = 'setlist-title';
        title.textContent = item.title;
        title.title = item.originalKey
          ? `Tonalidad original: ${item.originalKey}`
          : 'Sin tonalidad original';
        const key = document.createElement('span');
        key.className = 'setlist-key';
        key.textContent = item.key || '—';
        const transpose = document.createElement('span');
        transpose.className = 'setlist-transpose';
        transpose.textContent = item.transpose === 0
          ? 'sin cambio'
          : (item.transpose > 0 ? '+' : '') + item.transpose;
        row.append(number, title, key, transpose);
        rows.append(row);
      });
    }

    function setupMetro(value) {
      const metro = document.getElementById('metro');
      if (!director || !value.bpm) {
        metro.classList.remove('visible');
        stopMetro();
        return;
      }
      const signature = value.bpm + '|' + value.timeSignature;
      if (metroSignature !== signature) {
        stopMetro();
        metroSignature = signature;
      }
      metro.classList.add('visible');
      const beats = parseInt((value.timeSignature || '4/4').split('/')[0], 10) || 4;
      const leds = document.getElementById('leds');
      leds.innerHTML = '';
      for (let i=0; i<beats; i++) {
        const led = document.createElement('span');
        led.className = 'led';
        leds.append(led);
      }
      document.getElementById('metroButton').onclick = toggleMetro;
    }

    function tickMetro() {
      if (!chart || !chart.bpm) return;
      const leds = [...document.querySelectorAll('.led')];
      leds.forEach((led,index) => led.classList.toggle('active', index === metroBeat));
      if (!audioContext)
        audioContext = new (window.AudioContext || window.webkitAudioContext)();
      const oscillator = audioContext.createOscillator();
      const gain = audioContext.createGain();
      oscillator.frequency.value = metroBeat === 0 ? 1200 : 800;
      gain.gain.value = .35;
      oscillator.connect(gain);
      gain.connect(audioContext.destination);
      oscillator.start();
      oscillator.stop(audioContext.currentTime + .035);
      metroBeat = (metroBeat + 1) % leds.length;
    }

    function startMetro() {
      if (!chart || !chart.bpm || metroTimer) return;
      metroBeat = 0;
      tickMetro();
      metroTimer = setInterval(tickMetro, 60000 / chart.bpm);
      document.getElementById('metroButton').textContent = '■ Detener';
    }

    function stopMetro() {
      if (metroTimer) clearInterval(metroTimer);
      metroTimer = null;
      document.querySelectorAll('.led').forEach(led => led.classList.remove('active'));
      document.getElementById('metroButton').textContent = '▶ Metrónomo';
    }

    function toggleMetro() {
      if (metroTimer) stopMetro();
      else startMetro();
    }

    function updateClock() {
      const now = new Date();
      let hours = now.getHours();
      const minutes = String(now.getMinutes()).padStart(2, '0');
      const suffix = hours >= 12 ? 'PM' : 'AM';
      hours %= 12;
      hours = hours || 12;
      document.getElementById('clock').textContent =
        String(hours).padStart(2, '0') + ':' + minutes + ' ' + suffix;
    }

    updateClock();
    setInterval(updateClock, 1000);

    document.getElementById('suggestionsToggle').checked = suggestionsEnabled;
    document.getElementById('suggestionsToggle').onchange = event => {
      suggestionsEnabled = event.target.checked;
      localStorage.setItem('musicianSuggestions', suggestionsEnabled ? '1' : '0');
    };
    if (localStorage.getItem('musicianSuggestions') === '1')
      document.getElementById('suggestionsToggle').checked = suggestionsEnabled = true;

    document.getElementById('modalOverlay').onclick = event => {
      if (event.target.id === 'modalOverlay')
        event.currentTarget.classList.remove('open');
    };
    document.addEventListener('keydown', event => {
      if (event.key === 'Escape')
        document.getElementById('modalOverlay').classList.remove('open');
    });

    async function poll() {
      try {
        const response = await fetch('/api/musicos?pin=' + encodeURIComponent(pin), {cache:'no-store'});
        if (!response.ok) throw new Error('PIN inválido');
        renderChart(await response.json());
      } catch (error) {
        main.innerHTML = '';
        const message = document.createElement('div');
        message.className = 'empty error';
        message.textContent = error.message;
        main.append(message);
      }
    }

    poll();
    setInterval(poll, 1500);
  </script>
</body>
</html>
""";
}
