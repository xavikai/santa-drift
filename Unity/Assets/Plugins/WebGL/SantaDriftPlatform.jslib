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
  SantaDriftFullscreen: function () {
    try {
      var root = document.documentElement;
      var active = document.fullscreenElement || document.webkitFullscreenElement;
      if (active) {
        (document.exitFullscreen || document.webkitExitFullscreen).call(document);
        return;
      }
      var request = root.requestFullscreen || root.webkitRequestFullscreen;
      if (!request) return;
      var result = request.call(root, { navigationUI: 'hide' });
      var lock = function () { if (screen.orientation && screen.orientation.lock) screen.orientation.lock('landscape').catch(function () {}); };
      if (result && result.then) result.then(lock).catch(function () {}); else lock();
    } catch (e) {}
  },
  SantaDriftCanFullscreen: function () {
    var root = document.documentElement;
    return (root.requestFullscreen || root.webkitRequestFullscreen) ? 1 : 0;
  }
});
