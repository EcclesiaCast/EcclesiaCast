// EcclesiaCast: los botones de descargar eligen según la computadora. En
// Windows (y en Linux) bajan el instalador; en una Mac, el .dmg; siempre con un
// enlace al otro sistema. En el celular no se instala nada: abren un cartel para
// mandarse el enlace y bajarlo en la compu. Cada opción se cuenta aparte en
// GoatCounter, para separar las descargas reales de los que se lo mandan para
// después.
(function () {
  'use strict';

  // La versión de Mac más nueva. Lo completa .github/scripts/datos-del-sitio.py
  // al publicar la web. Mientras no haya ninguna queda vacío y la web no la
  // menciona.
  var MAC = { url: '', version: '', size: '' };

  var hayMac = /\.dmg$/.test(MAC.url);

  // En GoatCounter las descargas se cuentan por sistema («descargar-windows»,
  // que ya viene en el HTML, y ésta): el total es la suma de las dos.
  var cuentaMac = 'data-goatcounter-click="descargar-mac-chip-apple" data-goatcounter-title="Descargar para Mac (chip Apple)"';
  var contarMac = function (a) {
    a.setAttribute('data-goatcounter-click', 'descargar-mac-chip-apple');
    a.setAttribute('data-goatcounter-title', 'Descargar para Mac (chip Apple)');
  };

  var todos = function (selector, hacer) {
    Array.prototype.forEach.call(document.querySelectorAll(selector), hacer);
  };

  // Lo que cambia según haya o no versión de Mac, y el botón de la guía.
  if (hayMac) {
    todos('[data-con-mac]', function (el) { el.hidden = false; });
    todos('[data-sin-mac]', function (el) { el.hidden = true; });
    todos('a[data-mac-descarga]', function (a) { a.href = MAC.url; contarMac(a); });
  }

  var ua = navigator.userAgent;
  var esCelular = /Android|iPhone|iPad|iPod/i.test(ua) ||
    (navigator.platform === 'MacIntel' && navigator.maxTouchPoints > 1);
  var esMac = !esCelular && /Mac/.test(navigator.platform);

  var botones = document.querySelectorAll('a[data-release="url"]');
  if (!botones.length) return;
  var windows = botones[0].getAttribute('href');
  var datos = document.querySelector('.descarga-datos');

  if (!esCelular) {
    if (hayMac) {
      (esMac ? paraMac : ofrecerMac)();
      // Si GoatCounter ya había cargado, que también cuente los enlaces nuevos.
      if (window.goatcounter && window.goatcounter.bind_events) window.goatcounter.bind_events();
    }
    return;
  }
  if (typeof HTMLDialogElement !== 'function') return;

  // ---------- Computadoras ----------

  // Cambia el texto de un botón sin tocar su dibujo.
  function rotular(boton, texto) {
    var nodos = boton.childNodes;
    for (var i = nodos.length - 1; i >= 0; i--) {
      if (nodos[i].nodeType === 3 && nodos[i].textContent.trim()) {
        nodos[i].textContent = ' ' + texto + ' ';
        return;
      }
    }
  }

  // Debajo de cada botón grande, el enlace al otro sistema.
  function enlaceAlOtro(html) {
    todos('a.boton-grande[data-release="url"]', function (b) {
      var linea = document.createElement('p');
      linea.className = 'otro-sistema';
      linea.innerHTML = html;
      b.parentNode.appendChild(linea);
    });
  }

  function ofrecerMac() {
    enlaceAlOtro('¿Tenés una Mac? <a href="' + MAC.url + '" ' + cuentaMac + '>Descargar para Mac (beta)</a>');
  }

  function paraMac() {
    Array.prototype.forEach.call(botones, function (b) {
      b.href = MAC.url;
      contarMac(b);
      if (b.classList.contains('boton-grande')) rotular(b, 'Descargar para Mac (beta)');
    });
    if (datos) {
      datos.textContent = 'Versión ' + MAC.version + ' · ' + MAC.size + ' · Mac con chip Apple · macOS 15 o más nuevo';
    }
    enlaceAlOtro('<a href="mac.html" data-goatcounter-click="guia-abrir-en-mac" data-goatcounter-title="Guía para abrirlo en Mac">Cómo abrirlo la primera vez</a> · ' +
      '<a href="' + windows + '" data-goatcounter-click="descargar-windows" data-goatcounter-title="Descargar para Windows">Descargar para Windows</a>');
    var ayuda = document.querySelector('.beta a[href="#instalar"]');
    if (ayuda) {
      ayuda.href = 'mac.html';
      ayuda.textContent = '¿La Mac no te deja abrirlo? Te mostramos cómo →';
      ayuda.setAttribute('data-goatcounter-click', 'guia-abrir-en-mac');
      ayuda.setAttribute('data-goatcounter-title', 'Guía para abrirlo en Mac');
    }
  }

  // ---------- Celular ----------

  // ?ref=celular: cuando lo abra en la compu, el contador muestra que llegó así.
  var enlace = 'https://ecclesiacast.org/?ref=celular';
  var datoTamano = document.querySelector('[data-release="size"]');
  var tamano = datoTamano ? datoTamano.textContent.trim() : '';
  var sistemas = hayMac ? 'Windows o Mac' : 'Windows';
  var mensaje ='EcclesiaCast, el programa gratis para proyectar en la iglesia. Bajalo en la compu (' + sistemas + '): ' + enlace;

  function contar(ruta, titulo) {
    if (window.goatcounter && window.goatcounter.count)
      window.goatcounter.count({ path: ruta, title: titulo, event: true });
  }

  // Lo que se puede bajar en el celular para pasarlo con un cable o un pendrive.
  var bajarAca = hayMac
    ? '<a class="cartel-bajar-aca" href="' + windows + '">El instalador de Windows' + (tamano ? ' (' + tamano + ')' : '') + '</a> · ' +
      '<a class="cartel-bajar-mac" href="' + MAC.url + '">El de Mac (' + MAC.size + ')</a>'
    : '<a class="cartel-bajar-aca" href="' + windows + '">Bajar el instalador acá' + (tamano ? ' (' + tamano + ')' : '') + '</a>';

  var cartel = document.createElement('dialog');
  cartel.className = 'cartel-celular';
  cartel.setAttribute('aria-labelledby', 'cartel-celular-titulo');
  cartel.innerHTML =
    '<form method="dialog" class="cartel-cerrar"><button aria-label="Cerrar">' +
      '<svg viewBox="0 0 24 24" width="22" height="22" aria-hidden="true"><path d="M6 6l12 12M18 6 6 18" stroke="currentColor" stroke-width="2.2" stroke-linecap="round"/></svg>' +
    '</button></form>' +
    '<h2 id="cartel-celular-titulo">Bajalo en la compu</h2>' +
    '<p>EcclesiaCast es un programa para ' + (hayMac ? 'la compu (Windows o Mac)' : 'Windows') + ': en el celular no se instala. Mandate el enlace y abrilo en la compu de la iglesia.</p>' +
    '<a class="boton boton-grande cartel-whatsapp" target="_blank" rel="noopener" href="https://wa.me/?text=' + encodeURIComponent(mensaje) + '">' +
      '<svg viewBox="0 0 24 24" width="22" height="22" aria-hidden="true"><path d="M12 3.5a8.5 8.5 0 0 0-7.3 12.8L3.5 20.5l4.3-1.1A8.5 8.5 0 1 0 12 3.5Z" stroke="currentColor" stroke-width="2" stroke-linejoin="round" fill="none"/></svg>' +
      'Mandar por WhatsApp</a>' +
    '<p class="cartel-nota">Para mandártelo a vos, buscá tu propio nombre en la lista.</p>' +
    '<div class="cartel-otras">' +
      (navigator.share
        ? '<button type="button" class="boton boton-hueco cartel-compartir">Otras opciones</button>'
        : '<a class="boton boton-hueco cartel-correo" href="mailto:?subject=' + encodeURIComponent('EcclesiaCast para la compu') + '&body=' + encodeURIComponent(mensaje) + '">Por correo</a>') +
      '<button type="button" class="boton boton-hueco cartel-copiar">Copiar enlace</button>' +
    '</div>' +
    '<input class="cartel-enlace" type="text" readonly value="' + enlace + '" aria-label="Enlace para abrir en la compu">' +
    '<p class="cartel-aca">¿Preferís bajarlo en el celular y pasarlo a la compu con un cable o un pendrive? ' + bajarAca + '</p>';
  document.body.appendChild(cartel);

  cartel.querySelector('.cartel-bajar-aca').addEventListener('click', function () {
    contar('descargar-en-celular', 'Bajó el instalador en el celular');
  });
  var bajarMac = cartel.querySelector('.cartel-bajar-mac');
  if (bajarMac) bajarMac.addEventListener('click', function () {
    contar('descargar-en-celular-mac', 'Bajó el .dmg de Mac en el celular');
  });

  cartel.querySelector('.cartel-whatsapp').addEventListener('click', function () {
    contar('mandar-whatsapp', 'Se lo mandó por WhatsApp');
  });
  var correo = cartel.querySelector('.cartel-correo');
  if (correo) correo.addEventListener('click', function () {
    contar('mandar-correo', 'Se lo mandó por correo');
  });
  var compartir = cartel.querySelector('.cartel-compartir');
  if (compartir) compartir.addEventListener('click', function () {
    navigator.share({ title: 'EcclesiaCast', text: mensaje.replace(' ' + enlace, ''), url: enlace })
      .then(function () { contar('mandar-compartir', 'Se lo mandó con Compartir'); })
      .catch(function () { /* cerró el menú sin elegir */ });
  });

  var copiar = cartel.querySelector('.cartel-copiar');
  var campo = cartel.querySelector('.cartel-enlace');
  copiar.addEventListener('click', function () {
    var listo = function () {
      copiar.textContent = 'Copiado';
      setTimeout(function () { copiar.textContent = 'Copiar enlace'; }, 2500);
      contar('mandar-copiar', 'Copió el enlace');
    };
    var aMano = function () {
      campo.focus();
      campo.select();
      try { if (document.execCommand('copy')) listo(); } catch (e) { /* queda seleccionado */ }
    };
    if (navigator.clipboard && navigator.clipboard.writeText)
      navigator.clipboard.writeText(enlace).then(listo, aMano);
    else aMano();
  });

  // Tocar fuera del cartel lo cierra.
  cartel.addEventListener('click', function (e) {
    if (e.target === cartel) cartel.close();
  });

  Array.prototype.forEach.call(botones, function (b) {
    b.setAttribute('data-goatcounter-click', 'mandar-a-la-compu');
    b.setAttribute('data-goatcounter-title', 'Abrió «Mandármelo a la compu» en el celular');
    if (b.classList.contains('boton-grande')) {
      // La flecha de bajar pasa a ser el avión de enviar.
      var dibujo = b.querySelector('svg');
      if (dibujo) dibujo.innerHTML = '<path d="M20.5 3.5 10 14M20.5 3.5 14 20.5l-4-6.5-6.5-4 17-6.5Z" stroke="currentColor" stroke-width="2.1" stroke-linecap="round" stroke-linejoin="round" fill="none"/>';
      rotular(b, 'Mandármelo a la compu');
    }
    b.addEventListener('click', function (e) {
      e.preventDefault();
      cartel.showModal();
    });
  });

  if (datos) datos.textContent = 'Es para ' + (hayMac ? 'Windows y Mac' : 'Windows 10 y 11') + ': te mandás el enlace y lo bajás en la compu.';
})();
