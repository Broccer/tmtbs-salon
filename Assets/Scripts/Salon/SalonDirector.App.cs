using UnityEngine;

/// <summary>
/// Müteşebbis uygulaması oyunun içinde: Menü (M) uygulamayı açar (giriş yapılmış Müteşebbis hesabında, telefon /
/// tarayıcıda). Bina panellerinde "Uygulamada aç" düğmesi uygulamayı ilgili ekranda açar. Üstte "Oyuna dön" şeridi.
/// Demo kipinde ve Trade of MTBS'de eski cep menüsü kalır.
/// </summary>
public partial class SalonDirector
{
    bool AppUsable => Market.I != null && Market.I.Live && !Market.I.Tm && AppView.Supported && !string.IsNullOrEmpty(Api.I.Token);

    /// <summary>Menü düğmesi / M tuşu.</summary>
    void OpenMenu()
    {
        if (AppUsable) OpenApp("/dashboard");
        else OpenPhone(false);
    }

    void OpenApp(string route)
    {
        if (panel != Panel.None) ClosePanel();
        AppView.Open(Api.I.Token, route);
        if (AppView.IsOpen) InputReader.Blocked = true;
    }

    void CloseApp(bool phone = false)
    {
        AppView.Close();
        InputReader.Blocked = false;
        Market.I.RefreshStatus();
        LoadWorldData();   // uygulamada yapılanlar (marka, ev, fabrika) şehre yansısın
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
        if (GUILayout.Button(T("Uygulamada aç") + "  ·  " + T("tüm işlemler"), btn, GUILayout.Height(38)))
            OpenApp(AppRoute(CurrentTab));
    }

    /// <summary>Uygulama açıkken: girdiyi oyuna bırakma, Esc/geri ile kapat.</summary>
    bool AppTick()
    {
        if (!AppView.IsOpen) return false;
        if (view != View.Game || !Market.I.Live) { AppView.Forget(); InputReader.Blocked = false; return false; }
        if (InputReader.BackPressed()) CloseApp();
        return true;
    }

    void DrawAppBar()
    {
        float bh = H * AppView.TopFrac;
        GUI.Box(new Rect(0, 0, W, bh), GUIContent.none);
        PanelBox(new Rect(0, 0, W, bh));
        float bw = Mathf.Min(200, W * 0.42f);
        if (GUI.Button(new Rect(6, 4, bw, bh - 8), "<b>" + T("Oyuna dön") + "</b>", btn)) { CloseApp(); return; }
        GUI.Label(new Rect(bw + 14, 4, W - 2 * bw - 28, bh - 8), "<b>" + T("Müteşebbis") + "</b>", new GUIStyle(label) { alignment = TextAnchor.MiddleCenter });
        if (GUI.Button(new Rect(W - bw - 6, 4, bw, bh - 8), T("Hızlı menü"), btn)) CloseApp(true);
    }
}
