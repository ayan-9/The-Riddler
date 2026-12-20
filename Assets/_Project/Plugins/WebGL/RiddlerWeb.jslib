// Browser helpers for the web build: file downloads, the real clipboard, picking answer files,
// and flushing save files to IndexedDB so a run survives closing the tab.
mergeInto(LibraryManager.library, {
  RiddlerDownload: function (namePtr, dataPtr, length, mimePtr) {
    var name = UTF8ToString(namePtr), mime = UTF8ToString(mimePtr);
    var bytes = new Uint8Array(HEAPU8.buffer, dataPtr, length).slice();
    var blob = new Blob([bytes], { type: mime });
    var url = URL.createObjectURL(blob);
    var a = document.createElement('a');
    a.href = url; a.download = name; a.style.display = 'none';
    document.body.appendChild(a); a.click();
    setTimeout(function () { document.body.removeChild(a); URL.revokeObjectURL(url); }, 4000);
  },

  RiddlerCopyText: function (textPtr) {
    var text = UTF8ToString(textPtr);
    try {
      if (navigator.clipboard && window.isSecureContext) { navigator.clipboard.writeText(text).catch(function () {}); return; }
    } catch (e) {}
    var ta = document.createElement('textarea');
    ta.value = text; ta.style.position = 'fixed'; ta.style.opacity = '0';
    document.body.appendChild(ta); ta.select();
    try { document.execCommand('copy'); } catch (e) {}
    document.body.removeChild(ta);
  },

  // Opens a file picker for .json answer files. The texts come back to <go>.<method> joined by
  // a record separator (0x1E); "" means nothing was chosen. Files over 4 KB are skipped as invalid.
  RiddlerPickFiles: function (goPtr, methodPtr) {
    var go = UTF8ToString(goPtr), method = UTF8ToString(methodPtr);
    var input = document.createElement('input');
    input.type = 'file'; input.accept = '.json,application/json'; input.multiple = true; input.style.display = 'none';
    document.body.appendChild(input);
    input.onchange = function () {
      var files = Array.prototype.slice.call(input.files || [], 0, 40);
      var out = new Array(files.length), left = files.length;
      if (left === 0) { SendMessage(go, method, ''); document.body.removeChild(input); return; }
      files.forEach(function (f, i) {
        if (f.size > 4096) { out[i] = '\u0001invalid'; if (--left === 0) done(); return; }
        var r = new FileReader();
        r.onload = function () { out[i] = String(r.result); if (--left === 0) done(); };
        r.onerror = function () { out[i] = '\u0001invalid'; if (--left === 0) done(); };
        r.readAsText(f);
      });
      function done() { SendMessage(go, method, out.join('\u001e')); document.body.removeChild(input); }
    };
    input.click();
  },

  RiddlerSyncFS: function () {
    try { FS.syncfs(false, function (err) { if (err) console.warn('[Riddler] save sync failed', err); }); } catch (e) {}
  }
});
