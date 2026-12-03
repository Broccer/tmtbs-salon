using System;
using System.Runtime.InteropServices;
using UnityEngine;

/// <summary>
/// Müteşebbis uygulamasını (Flutter web derlemesi, mutesebbis.tr/uygulama/) oyunun içinde açar.
/// Oyuncunun oturum anahtarı adrese eklenir; uygulama yeniden giriş istemez ve istenen ekranla açılır.
/// Android: sistemin WebView'ı (ek kütüphane yok), iOS: WKWebView (Plugins/iOS/AppView.mm),
/// WebGL: aynı sitedeysek sayfa üstünde iframe, değilse yeni sekme (mutesebbis.tr çerçeveye yalnız kendi sitesinde izin verir).
/// Pencerenin üstünde oyunun "Oyuna dön" şeridi kalır (<see cref="TopFrac"/>).
/// </summary>
public static class AppView
{
    public const string BaseUrl = "https://mutesebbis.tr/uygulama/";
    public static bool IsOpen { get; private set; }
    /// <summary>Ekranın üstünde oyuna ayrılan şerit (ekran yüksekliğinin oranı).</summary>
    public static float TopFrac = 0.09f;
    public static event Action Closed;

    static string loadedToken;   // WebView bu anahtarla yüklendi mi (aynıysa yalnız ekran değişir)

    public static bool Supported =>
        Application.platform == RuntimePlatform.Android || Application.platform == RuntimePlatform.IPhonePlayer ||
        Application.platform == RuntimePlatform.WebGLPlayer;

    static string Url(string token, string ekran) =>
        BaseUrl + "?" + (string.IsNullOrEmpty(token) ? "" : "t=" + Uri.EscapeDataString(token) + "&") +
        "ekran=" + Uri.EscapeDataString(string.IsNullOrEmpty(ekran) ? "/dashboard" : ekran);

    static volatile string failedUrl;   // Android UI iş parçacığında pencere kurulamadı: oyun bu adresi tarayıcıda açar

    /// <summary>Pencere kurulamadıysa açılacak adres (bir kez döner).</summary>
    public static string TakeFailure()
    {
        var u = failedUrl;
        if (u == null) return null;
        failedUrl = null;
        IsOpen = false;
        loadedToken = null;
        return u;
    }

    /// <summary>Pencere boş kalırsa: aynı ekranı telefonun tarayıcısında aç.</summary>
    public static void OpenInBrowser()
    {
        if (string.IsNullOrEmpty(lastUrl)) return;
        Close();
        Application.OpenURL(lastUrl);
    }
    static string lastUrl;

    /// <summary>Uygulamayı <paramref name="ekran"/> (ör. "/marka", "/hayat/seyahat") ile açar.</summary>
    public static void Open(string token, string ekran)
    {
        if (string.IsNullOrEmpty(ekran)) ekran = "/dashboard";
        bool reuse = loadedToken == token;
        IsOpen = true;
        lastUrl = Url(token, ekran);
#if UNITY_ANDROID && !UNITY_EDITOR
        try { AndroidOpen(reuse ? null : Url(token, ekran), reuse ? ekran : null, Url(token, ekran)); }
        catch (Exception e) { Debug.LogWarning("AppView: " + e); failedUrl = Url(token, ekran); }
#elif UNITY_IOS && !UNITY_EDITOR
        if (reuse) _AppViewRoute(ekran); else _AppViewOpen(Url(token, ekran), TopFrac);
        _AppViewShow(1);
#elif UNITY_WEBGL && !UNITY_EDITOR
        if (AppViewOpenWeb(Url(token, ekran), TopFrac, Loc.T("Oyuna dön"), Loc.T("Hızlı menü")) == 0) { IsOpen = false; loadedToken = null; return; }   // yeni sekmede açıldı
#else
        Application.OpenURL(Url(token, ekran));   // editör: tarayıcıda dene
        IsOpen = false;
        return;
#endif
        loadedToken = token;
    }

    public static void Close()
    {
        if (!IsOpen) return;
        IsOpen = false;
#if UNITY_ANDROID && !UNITY_EDITOR
        AndroidHide();
#elif UNITY_IOS && !UNITY_EDITOR
        _AppViewShow(0);
#elif UNITY_WEBGL && !UNITY_EDITOR
        AppViewCloseWeb();
        loadedToken = null;   // iframe kaldırılır; sonraki açılış yeniden yükler
#endif
        Closed?.Invoke();
    }

    /// <summary>Web şeridinde basılan düğme: 0 yok, 1 oyuna dön, 2 hızlı menü (bir kez döner).</summary>
    public static int TakeResult()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        return AppViewResultWeb();
#else
        return 0;
#endif
    }

    /// <summary>Çıkış yapınca: anahtarlı sayfa bellekte kalmasın.</summary>
    public static void Forget()
    {
        Close();
        loadedToken = null;
#if UNITY_ANDROID && !UNITY_EDITOR
        AndroidDestroy();
#elif UNITY_IOS && !UNITY_EDITOR
        _AppViewDestroy();
#endif
    }

#if UNITY_IOS && !UNITY_EDITOR
    [DllImport("__Internal")] static extern void _AppViewOpen(string url, float topFrac);
    [DllImport("__Internal")] static extern void _AppViewRoute(string route);
    [DllImport("__Internal")] static extern void _AppViewShow(int show);
    [DllImport("__Internal")] static extern void _AppViewDestroy();
#endif
#if UNITY_WEBGL && !UNITY_EDITOR
    [DllImport("__Internal")] static extern int AppViewOpenWeb(string url, float topFrac, string back, string quick);
    [DllImport("__Internal")] static extern int AppViewResultWeb();
    [DllImport("__Internal")] static extern void AppViewCloseWeb();
#endif

#if UNITY_ANDROID && !UNITY_EDITOR
    static AndroidJavaObject web;

    static AndroidJavaObject Activity => new AndroidJavaClass("com.unity3d.player.UnityPlayer").GetStatic<AndroidJavaObject>("currentActivity");

    static void Ui(Action a)
    {
        var act = Activity;
        act.Call("runOnUiThread", new AndroidJavaRunnable(() =>
        {
            try { a(); } catch (Exception e) { Debug.LogWarning("AppView: " + e.Message); }
        }));
    }

    /// <summary>url doluysa (yeniden) yükler; route doluysa yüklü uygulamada yalnız ekranı değiştirir.</summary>
    static void AndroidOpen(string url, string route, string fallback)
    {
        int top = Mathf.RoundToInt(Screen.height * TopFrac);
        Ui(() =>
        {
          try
          {
            var act = Activity;
            if (web == null)
            {
                web = new AndroidJavaObject("android.webkit.WebView", act);
                var s = web.Call<AndroidJavaObject>("getSettings");
                s.Call("setJavaScriptEnabled", true);
                s.Call("setDomStorageEnabled", true);
                s.Call("setDatabaseEnabled", true);
                s.Call("setMediaPlaybackRequiresUserGesture", false);
                web.Call("setWebViewClient", new AndroidJavaObject("android.webkit.WebViewClient"));
                web.Call("setWebChromeClient", new AndroidJavaObject("android.webkit.WebChromeClient"));
                web.Call("setBackgroundColor", unchecked((int)0xFF0F1220));
                var lp = new AndroidJavaObject("android.widget.FrameLayout$LayoutParams", -1, -1);
                lp.Call("setMargins", 0, top, 0, 0);
                act.Call("addContentView", web, lp);
            }
            web.Call("setVisibility", 0);
            web.Call("requestFocus");
            if (!string.IsNullOrEmpty(url)) web.Call("loadUrl", url);
            else if (!string.IsNullOrEmpty(route))
                web.Call("loadUrl", "javascript:window.location.hash='#" + route.Replace("'", "") + "';void(0);");
          }
          catch (Exception e)
          {
            Debug.LogWarning("AppView Android: " + e);
            try { if (web != null) web.Call("setVisibility", 8); } catch { }
            failedUrl = fallback;
          }
        });
    }

    static void AndroidHide() => Ui(() => { if (web != null) web.Call("setVisibility", 8); });

    static void AndroidDestroy() => Ui(() =>
    {
        if (web == null) return;
        var parent = web.Call<AndroidJavaObject>("getParent");
        if (parent != null) parent.Call("removeView", web);
        web.Call("destroy");
        web = null;
    });
#endif
}
