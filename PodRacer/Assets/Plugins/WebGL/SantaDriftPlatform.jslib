mergeInto(LibraryManager.library, {
  // Text input on phones: the browser's own dialog opens the native keyboard reliably.
  SantaDriftPrompt: function (titlePtr, valuePtr) {
    var current = UTF8ToString(valuePtr);
    var answer = null;
    try { answer = window.prompt(UTF8ToString(titlePtr), current); } catch (e) {}
    if (answer === null || answer === undefined) answer = current;
    var size = lengthBytesUTF8(answer) + 1;
    var buffer = _malloc(size);
    stringToUTF8(answer, buffer, size);
    return buffer;
  },
  // 1 = native share sheet, 2 = copied to the clipboard, 0 = not available.
  SantaDriftShare: function (textPtr) {
    var text = UTF8ToString(textPtr);
    try {
      if (navigator.share) { navigator.share({ title: 'Santa Drift', text: text }).catch(function () {}); return 1; }
      if (navigator.clipboard && navigator.clipboard.writeText) { navigator.clipboard.writeText(text).catch(function () {}); return 2; }
    } catch (e) {}
    return 0;
  },
  SantaDriftIsTouch: function () {
    try {
      var coarse = window.matchMedia && window.matchMedia('(pointer: coarse)').matches;
      return (coarse && (navigator.maxTouchPoints > 0 || 'ontouchstart' in window)) ? 1 : 0;
    } catch (e) { return 0; }
  },
  // Mòbil: pantalla completa automàtica i inclinació del telèfon com a volant.
  // Tant la pantalla completa com el permís del giroscopi a l'iPhone necessiten un toc de l'usuari,
  // per això es demanen dins dels esdeveniments del document.
  SantaDriftMobileInit: function () {
    if (window.__santaMobile) return;
    var m = window.__santaMobile = { roll: 0, has: false, state: 0, asked: false, listening: false };
    m.auto = !!(window.matchMedia && window.matchMedia('(pointer: coarse)').matches);
    m.lock = function () { try { if (screen.orientation && screen.orientation.lock) screen.orientation.lock('landscape').catch(function () {}); } catch (e) {} };
    m.enter = function () {
      var root = document.documentElement;
      if (document.fullscreenElement || document.webkitFullscreenElement) return;
      var request = root.requestFullscreen || root.webkitRequestFullscreen;
      if (!request) return;
      try { var r = request.call(root, { navigationUI: 'hide' }); if (r && r.then) r.then(m.lock).catch(function () {}); else m.lock(); } catch (e) {}
    };
    var orient = function (e) {
      if (e.beta === null || e.gamma === null || e.beta === undefined || e.gamma === undefined) return;
      var b = e.beta * Math.PI / 180, g = e.gamma * Math.PI / 180;
      var angle = (screen.orientation && typeof screen.orientation.angle === 'number') ? screen.orientation.angle : (window.orientation || 0);
      var a = angle * Math.PI / 180;
      // Vector "amunt" en coordenades del telèfon, projectat sobre l'eix horitzontal de la pantalla.
      var ux = -Math.cos(b) * Math.sin(g), uy = Math.sin(b);
      var d = Math.max(-1, Math.min(1, ux * Math.cos(a) - uy * Math.sin(a)));
      m.roll = -Math.asin(d) * 180 / Math.PI;
      m.has = true; m.state = 1;
    };
    var listen = function () { if (m.listening) return; m.listening = true; window.addEventListener('deviceorientation', orient); };
    var needsPermission = !!(window.DeviceOrientationEvent && typeof DeviceOrientationEvent.requestPermission === 'function');
    // Sense permís (iPhone) els esdeveniments simplement no arriben fins que l'usuari l'accepta.
    if (!window.DeviceOrientationEvent) m.state = 2; else listen();
    var gesture = function () {
      if (m.auto) m.enter();
      if (needsPermission && !m.asked) {
        m.asked = true;
        DeviceOrientationEvent.requestPermission().then(function (s) { if (s !== 'granted') m.state = 2; }).catch(function () { m.asked = false; });
      }
    };
    document.addEventListener('touchend', gesture, { passive: true });
    document.addEventListener('click', gesture);
  },
  // Graus d'inclinació (positiu = cap a la dreta) o -999 si encara no n'hi ha.
  SantaDriftTilt: function () { var m = window.__santaMobile; return m && m.has ? m.roll : -999; },
  // 0 = pendent, 1 = funciona, 2 = no disponible o permís denegat.
  SantaDriftTiltState: function () { var m = window.__santaMobile; return m ? m.state : 0; },
  SantaDriftIsStandalone: function () {
    try { return (navigator.standalone || (window.matchMedia && window.matchMedia('(display-mode: fullscreen), (display-mode: standalone)').matches)) ? 1 : 0; } catch (e) { return 0; }
  },
  SantaDriftFullscreen: function () {
    try {
      var m = window.__santaMobile;
      var active = document.fullscreenElement || document.webkitFullscreenElement;
      if (active) {
        if (m) m.auto = false;
        (document.exitFullscreen || document.webkitExitFullscreen).call(document);
        return;
      }
      if (m) { m.auto = true; m.enter(); return; }
      var root = document.documentElement;
      var request = root.requestFullscreen || root.webkitRequestFullscreen;
      if (request) request.call(root, { navigationUI: 'hide' });
    } catch (e) {}
  },
  SantaDriftCanFullscreen: function () {
    var root = document.documentElement;
    return (root.requestFullscreen || root.webkitRequestFullscreen) ? 1 : 0;
  }
});
