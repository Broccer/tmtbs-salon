// Müteşebbis uygulamasını (mutesebbis.tr/uygulama/) oyunun üstünde açar. mutesebbis.tr çerçeveye yalnız kendi
// sitesinde izin verir (X-Frame-Options: SAMEORIGIN): oyun mutesebbis.tr'de çalışıyorsa iframe (1 döner),
// başka yerde (GitHub Pages) yeni sekme açılır (0 döner). Tuval tam ekrandaysa (yalnız tuval görünür) tam ekrandan
// çıkılır, yoksa çerçeve görünmez. Üstte oyunun "Oyuna dön" şeridi görünür kalır.
mergeInto(LibraryManager.library, {
  AppViewOpenWeb: function (urlPtr, topFrac) {
    var url = UTF8ToString(urlPtr);
    if (location.origin !== "https://mutesebbis.tr") {
      try { window.open(url, "mutesebbis_app"); } catch (e) { location.href = url; }
      return 0;
    }
    var f = document.getElementById("mt-app-frame");
    if (!f) {
      f = document.createElement("iframe");
      f.id = "mt-app-frame";
      f.setAttribute("allow", "clipboard-write; fullscreen");
      f.style.cssText = "position:fixed;left:0;right:0;bottom:0;width:100%;border:0;z-index:2147483000;background:#0f1220";
      document.body.appendChild(f);
    }
    // Oyun tarayıcıda tam ekrandaysa yalnız tam ekran öğesi görünür: çerçeveyi onun içine taşı
    var host = document.fullscreenElement || document.webkitFullscreenElement || document.body;
    if (host.tagName === "CANVAS") host = host.parentNode || document.body;
    if (f.parentNode !== host) host.appendChild(f);
    if ((document.fullscreenElement || document.webkitFullscreenElement || {}).tagName === "CANVAS") {
      try { (document.exitFullscreen || document.webkitExitFullscreen).call(document); } catch (e) { }
    }
    f.style.top = Math.round(window.innerHeight * topFrac) + "px";
    f.style.height = "calc(100% - " + Math.round(window.innerHeight * topFrac) + "px)";
    f.src = url;
    f.style.display = "block";
    return 1;
  },
  AppViewCloseWeb: function () {
    var f = document.getElementById("mt-app-frame");
    if (f && f.parentNode) f.parentNode.removeChild(f);
    var c = document.querySelector("canvas");
    if (c) c.focus();
  }
});
