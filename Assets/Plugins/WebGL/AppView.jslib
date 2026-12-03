// Müteşebbis uygulamasını (mutesebbis.tr/uygulama/) oyunun üstünde açar. mutesebbis.tr çerçeveye yalnız kendi
// sitesinde izin verir (X-Frame-Options: SAMEORIGIN): oyun orada çalışıyorsa iframe (1 döner), başka yerde
// (GitHub Pages) yeni sekme, engellenirse aynı sekme (0 döner).
// "Oyuna dön" / "Hızlı menü" şeridi HTML'dir: odak çerçevedeyken Unity girdi almaz, tuval düğmeleri çalışmaz.
// Düğme pencereyi hemen kaldırır; oyun sonucu AppViewResultWeb ile okur (1 = kapat, 2 = kapat + hızlı menü).
mergeInto(LibraryManager.library, {
  AppViewOpenWeb: function (urlPtr, topFrac, backPtr, quickPtr) {
    var url = UTF8ToString(urlPtr), back = UTF8ToString(backPtr), quick = UTF8ToString(quickPtr);
    if (location.origin !== "https://mutesebbis.tr") {
      var w = null;
      try { w = window.open(url, "mutesebbis_app"); } catch (e) { }
      if (!w) location.href = url;
      return 0;
    }
    var old = document.getElementById("mt-app-box");
    if (old) old.remove();
    window.mtAppResult = 0;
    var box = document.createElement("div");
    box.id = "mt-app-box";
    box.style.cssText = "position:fixed;left:0;top:0;width:100%;height:100%;z-index:2147483000;background:#0f1220;display:flex;flex-direction:column";
    var bar = document.createElement("div");
    bar.style.cssText = "flex:none;display:flex;align-items:center;justify-content:space-between;gap:8px;padding:6px;background:#161b2e;color:#ffd54a;font:600 16px system-ui,-apple-system,'Segoe UI',Roboto,sans-serif";
    function button(text, result) {
      var b = document.createElement("button");
      b.textContent = text;
      b.style.cssText = "min-width:110px;padding:10px 14px;border:0;border-radius:10px;background:#3a4f8f;color:#fff;font:inherit;cursor:pointer";
      b.onclick = function () {
        window.mtAppResult = result;
        box.remove();
        var c = document.querySelector("canvas");
        if (c) c.focus();
      };
      return b;
    }
    var title = document.createElement("div");
    title.textContent = "Müteşebbis";
    bar.appendChild(button(back, 1));
    bar.appendChild(title);
    bar.appendChild(button(quick, 2));
    var f = document.createElement("iframe");
    f.id = "mt-app-frame";
    f.setAttribute("allow", "clipboard-write; fullscreen");
    f.style.cssText = "flex:1;width:100%;min-height:0;border:0;background:#0f1220";
    f.src = url;
    box.appendChild(bar);
    box.appendChild(f);
    // Tam ekranda yalnız tam ekran öğesi görünür: kutuyu onun içine koy; tuval tam ekrandaysa tam ekrandan çık
    var fs = document.fullscreenElement || document.webkitFullscreenElement;
    if (fs && fs.tagName === "CANVAS") {
      try { (document.exitFullscreen || document.webkitExitFullscreen).call(document); } catch (e) { }
      fs = null;
    }
    (fs || document.body).appendChild(box);
    return 1;
  },
  AppViewResultWeb: function () {
    var r = window.mtAppResult || 0;
    window.mtAppResult = 0;
    return r;
  },
  AppViewCloseWeb: function () {
    var box = document.getElementById("mt-app-box");
    if (box) box.remove();
    var c = document.querySelector("canvas");
    if (c) c.focus();
  }
});
