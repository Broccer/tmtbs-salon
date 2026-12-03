using UnityEngine;

/// <summary>
/// Müteşebbis uygulaması oyunun içinde: Menü (M), komodindeki telefon, bilgisayar ve sol üstteki kart uygulamayı
/// açar (telefonda / tarayıcıda). Giriş yapılmışsa oturum anahtarı geçer; misafirde uygulama kendi giriş ekranıyla
/// açılır. Bina panellerinde "Uygulamada aç" uygulamayı ilgili ekranda açar. Üstte "Oyuna dön" / "Hızlı menü" şeridi;
/// "Hızlı menü" oyunun eski cep menüsünü açar. Trade of MTBS'de eski cep menüsü kalır.
/// </summary>
public partial class SalonDirector
{
    bool AppUsable => Market.I != null && !Market.I.Tm && AppView.Supported;

    /// <summary>Giriş yapılmışsa oturum anahtarı; misafirde boş (uygulama giriş ister).</summary>
    string AppToken => Market.I != null && Market.I.Live ? Api.I.Token : "";

    /// <summary>Menü düğmesi / M tuşu / telefon / bilgisayar.</summary>
    void OpenMenu(bool computer = false)
    {
        if (AppView.IsOpen || Time.unscaledTime - appClosedAt < 0.5f) return;   // kapatan dokunuş yeniden açmasın
        if (AppUsable) OpenApp("/dashboard");
        else OpenPhone(computer);
    }

    float appOpenedAt = -99f, appClosedAt = -99f;

    void OpenApp(string route)
    {
        if (panel != Panel.None) ClosePanel();
        AppView.Open(AppToken, route);
        if (AppView.IsOpen) { InputReader.Blocked = true; appOpenedAt = Time.time; }
        else if (Application.platform == RuntimePlatform.WebGLPlayer) Hint(T("Müteşebbis uygulaması yeni sekmede açıldı."), 4f);
    }

    void CloseApp(bool phone = false)
    {
        AppView.Close();
        appClosedAt = Time.unscaledTime;
        InputReader.Blocked = false;
        if (Market.I.Live) { Market.I.RefreshStatus(); LoadWorldData(); }   // uygulamada yapılanlar şehre yansısın
        if (phone) OpenPhone(false);
    }

    /// <summary>Oyun içi sekme → uygulamadaki ekran.</summary>
    string AppRoute(string tab)
    {
        switch (tab)
        {
            case "Hayat": return "/hayat";
            case "İş": return "/kariyer/is";
            case "Alışveriş": return "/pazar";
            case "Dükkân": return shopId > 0 ? "/pazar/" + shopId : "/pazar";
            case "Emlak": return "/hayat/ev-pazari";
            case "Galeri": return "/hayat/arac-pazari";
            case "Müzayede": return auctionSel > 0 ? "/muzayede/" + auctionSel : "/muzayede";
            case "Ulaşım": case "Otobüs": return "/hayat/ulasim";
            case "Büfe": return "/hayat/yemek";
            case "Fatura": return "/hayat/ev";
            case "Piyasa": case "Portföy": return "/borsa";
            case "Haberler": return "/haber";
            case "Görevler": return "/yol-haritasi";
            case "Profil": return "/profil";
            case "Marka": case "Fabrika": return "/marka";
            case "Seyahat": return "/hayat/seyahat";
            case "Haklar": return "/varlik";
            default: return "/dashboard";
        }
    }

    /// <summary>Panel başlığının altında: uygulamada aç.</summary>
    void AppButton()
    {
        if (!AppUsable) return;
        GUI.backgroundColor = new Color(0.35f, 0.85f, 0.5f);
        if (GUILayout.Button("<b>" + T("Uygulamada aç") + "</b>  ·  " + T("tüm işlemler"), btn, GUILayout.Height(40)))
            OpenApp(AppRoute(CurrentTab));
        GUI.backgroundColor = BtnBase;
    }

    /// <summary>Uygulama açıkken: girdiyi oyuna bırakma, Esc/geri ile kapat.</summary>
    bool AppTick()
    {
        // Android: pencere kurulamadıysa uygulamayı telefonun tarayıcısında aç (oyun boş şeritle kalmasın)
        string failed = AppView.TakeFailure();
        if (failed != null)
        {
            InputReader.Blocked = false;
            Application.OpenURL(failed);
            Hint(T("Uygulama tarayıcıda açıldı."), 4f);
            return false;
        }
        if (!AppView.IsOpen) return false;
        if (view != View.Game) { AppView.Forget(); InputReader.Blocked = false; return false; }
        int r = AppView.TakeResult();
        if (r != 0) { CloseApp(r == 2); return true; }
        if (InputReader.BackPressed()) CloseApp();
        return true;
    }

    void DrawAppBar()
    {
        float bh = Mathf.Max(36f, H * AppView.TopFrac);
        PanelBox(new Rect(0, 0, W, bh));
        float bw = Mathf.Min(200, W * 0.32f);
        if (GUI.Button(new Rect(6, 4, bw, bh - 8), "<b>" + T("Oyuna dön") + "</b>", btn)) { CloseApp(); return; }
        string mid = "<b>" + T("Müteşebbis") + "</b>" + (Time.time - appOpenedAt < 12f ? "  <size=12>" + T("yükleniyor…") + "</size>" : "");
        // Sayfa boş kaldıysa çıkış yolu: telefonun tarayıcısı
        if (Application.platform == RuntimePlatform.Android && Time.time - appOpenedAt >= 12f)
        {
            if (GUI.Button(new Rect(bw + 14, 4, W - 2 * bw - 28, bh - 8), T("Tarayıcıda aç"), btn)) { CloseApp(); AppView.OpenInBrowser(); return; }
        }
        else GUI.Label(new Rect(bw + 14, 4, W - 2 * bw - 28, bh - 8), mid, new GUIStyle(label) { alignment = TextAnchor.MiddleCenter });
        if (GUI.Button(new Rect(W - bw - 6, 4, bw, bh - 8), T("Hızlı menü"), btn)) CloseApp(true);
    }
}
