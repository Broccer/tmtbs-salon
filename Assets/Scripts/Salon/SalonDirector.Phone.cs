using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// Cep menüsü (ve evdeki bilgisayar): TMTBS'nin bütün bölümleri — ana sayfa ve bekleyen emirler, piyasa
/// (bankoya git), portföy, haberler, sıralama, yol haritası, düello, sermaye artırımı hakları, profil, yolculuk.
/// </summary>
public partial class SalonDirector
{
    static readonly string[] MtTabs = { "Hayat", "İş", "Alışveriş", "Emlak", "Galeri", "Müzayede", "Ulaşım", "Büfe", "Fatura", "Ana", "Piyasa", "Portföy", "Haberler", "Sıralama", "Görevler", "Haklar", "Profil" };
    static string[] PhoneTabs => Market.I != null && Market.I.Tm ? TmTabs : MtTabs;
    int phoneTab;
    bool atComputer;
    readonly Dictionary<string, Dictionary<string, object>> pdata = new Dictionary<string, Dictionary<string, object>>();
    readonly Dictionary<string, string> perr = new Dictionary<string, string>();
    readonly HashSet<string> ploading = new HashSet<string>();
    string phoneMsg;
    bool phoneOk;
    string rankPeriod = "hafta";
    bool favOnly;

    void OpenPhone(bool computer)
    {
        OpenPanelCommon(Panel.Phone);
        placeTab = null;
        atComputer = computer;
        profileId = 0;
        duelSel = 0;
        confirmDelete = false;
        portfolioMarked = false;
        phoneMsg = null;
        pdata.Clear();
        perr.Clear();
        if (phoneTab >= PhoneTabs.Length) phoneTab = 0;
        LoadTab(phoneTab);
    }

    void Fetch(string key, string path)
    {
        if (ploading.Contains(key)) return;
        ploading.Add(key);
        Market.I.Get(path, (r, err) =>
        {
            ploading.Remove(key);
            if (r != null) { pdata[key] = r; perr.Remove(key); } else perr[key] = err;
        });
    }

    void LoadTab(int t) { LoadTabName(PhoneTabs[t]); }

    /// <summary>Yükleniyor / hata / veri. Veri yoksa false döner.</summary>
    bool Data(string key, out Dictionary<string, object> d)
    {
        if (pdata.TryGetValue(key, out d)) return true;
        if (perr.TryGetValue(key, out var e)) { Msg(e, false); return false; }
        GUILayout.Label(T("yükleniyor…"), small);
        return false;
    }

    GUIStyle phoneTitle;
    GUIStyle PhoneTitleStyle()
    {
        if (phoneTitle == null || phoneTitle.fontSize != h2.fontSize) phoneTitle = new GUIStyle(h2) { wordWrap = true };
        return phoneTitle;
    }

    void DrawPhone()
    {
        var r = PanelRect(520);
        float iw = BeginPanel(r);
        GUILayout.BeginHorizontal();
        GUILayout.Label(placeTab != null ? "<b>" + placeTitle + "</b>" : atComputer ? T("<b>Ev bilgisayarı</b>") : (Market.I.Tm ? T("<b>Telefon · Trade of MTBS</b>") : T("<b>Telefon · Müteşebbis</b>")), PhoneTitleStyle(), GUILayout.MaxWidth(iw - 56));
        GUILayout.FlexibleSpace();
        if (GUILayout.Button("×", btn, GUILayout.Width(44), GUILayout.Height(36))) { EndPanel(); ClosePanel(); return; }
        GUILayout.EndHorizontal();

        int perRow = iw < 380 ? 4 : 5;
        if (placeTab == null)
        for (int i = 0; i < PhoneTabs.Length; i += perRow)
        {
            GUILayout.BeginHorizontal();
            for (int j = i; j < i + perRow && j < PhoneTabs.Length; j++)
                if (TabBtn(T(PhoneTabs[j]), j == phoneTab, 34, (iw - 6 * perRow) / perRow))
                {
                    phoneTab = j;
                    phoneMsg = null;
                    scroll = Vector2.zero;
                    LoadTab(j);
                }
            GUILayout.EndHorizontal();
        }
        GUILayout.Space(6);
        AppButton();
        Msg(phoneMsg, phoneOk);

        DrawTabName(CurrentTab);
        GUILayout.Space(10);
        if (GUILayout.Button(T("Kapat (Esc)"), GUILayout.Height(36))) { EndPanel(); ClosePanel(); return; }
        EndPanel();
    }

    bool NeedLive()
    {
        if (Market.I.Live) return true;
        GUILayout.Label(T("Bu bölüm hesabınla giriş yapınca açılır. Demo kipinde yalnız piyasa, portföy (sanal)") + (Market.I.Tm ? "" : T(", otobüs ve evdekiler")) + T(" var."), label);
        return false;
    }

    // ---------------------------------------------------------------- Ana

    void TabHome()
    {
        var m = Market.I;
        Row(T("Nakit"), Fmt.Mls(m.cash));
        Row(T("Hisseler"), Fmt.Mls(m.stockValue));
        Row(T("Net değer"), $"<b><color=#FFD54A>{Fmt.Mls(m.net)}</color></b>");
        if (!NeedLive()) return;
        if (!Data("ana", out var d)) return;
        var oz = J.O(d, "ozet");
        Title(T("Piyasa"));
        Row(T("Piyasa değeri"), Fmt.Mls(J.D(oz, "piyasa_degeri")));
        Row(T("Değişim"), $"<color={Fmt.ChangeColor(J.D(oz, "degisim"))}>{Fmt.Pct(J.D(oz, "degisim"))}</color>");
        Row(T("Hacim"), Fmt.N(J.D(oz, "hacim")));
        Row(T("Yükselen / düşen"), $"<color=#5BE38A>{Fmt.N(J.D(oz, "yukselen"))}</color> / <color=#FF7A7A>{Fmt.N(J.D(oz, "dusen"))}</color>");
        if (J.D(oz, "seri") > 0) Row(T("Giriş serisi"), Fmt.N(J.D(oz, "seri")) + T(" gün"));

        var orders = J.A(d, "emirler");
        Title(T("Bekleyen emirlerim ({0})", orders.Count));
        if (orders.Count == 0) GUILayout.Label(T("Bekleyen emrin yok."), small);
        foreach (var o in orders)
        {
            bool buy = J.S(o, "yon") == "al";
            long id = J.L(o, "id");
            GUILayout.BeginHorizontal();
            GUILayout.Label(T("<color={0}>{1}</color> <b>{2}</b> {3} × {4}  <size=12>(son {5})</size>", (buy ? "#5BE38A" : "#FF7A7A"), (buy ? T("AL") : T("SAT")), J.S(o, "isim"), Fmt.N(J.D(o, "kalan")), Fmt.N2(J.D(o, "fiyat")), Fmt.N2(J.D(o, "son_fiyat"))), label);
            GUILayout.FlexibleSpace();
            if (GUILayout.Button(T("İptal"), GUILayout.Width(64), GUILayout.Height(30)))
                m.CancelOrder(id, 0, (msg, ok) => { phoneMsg = msg; phoneOk = ok; pdata.Remove("ana"); Fetch("ana", m.Tm ? "/tmtbs/ana" : "/dunya/piyasa"); });
            GUILayout.EndHorizontal();
        }

        var news = J.A(d, "haberler");
        if (news.Count > 0)
        {
            Title(T("Son haberler"));
            for (int i = 0; i < news.Count && i < 5; i++) GUILayout.Label("• " + NewsLine(news[i]), small);
        }
    }

    // ---------------------------------------------------------------- Piyasa

    void TabMarket()
    {
        var m = Market.I;
        GUILayout.BeginHorizontal();
        if (GUILayout.Toggle(!favOnly, T(" Tümü"), GUILayout.Height(28))) favOnly = false;
        if (GUILayout.Toggle(favOnly, T(" * Favoriler"), GUILayout.Height(28))) favOnly = true;
        GUILayout.EndHorizontal();
        GUILayout.Label(T("Bir markaya dokun: bankosuna gidersin. * favoriye ekler."), small);
        foreach (var s in m.stocks)
        {
            if (favOnly && !s.favorite) continue;
            GUILayout.BeginHorizontal();
            if (GUILayout.Button(s.favorite ? "<color=#FFD54A>*</color>" : "+", GUILayout.Width(36), GUILayout.Height(32)))
                m.ToggleFavorite(s, null);
            if (GUILayout.Button($"<b>{s.name}</b>   {Fmt.N2(s.price)}  <color={Fmt.ChangeColor(s.change)}>{Fmt.Pct(s.change)}</color>",
                new GUIStyle(btn) { alignment = TextAnchor.MiddleLeft, fontStyle = FontStyle.Normal }, GUILayout.Height(32)))
                GoToCounter(s);
            GUILayout.EndHorizontal();
        }
    }

    // ---------------------------------------------------------------- Portföy

    void TabPortfolio()
    {
        var m = Market.I;
        Row(T("Hisse değeri"), Fmt.Mls(m.stockValue));
        if (m.summary.Count > 0) Dump(m.summary);
        if (m.portfolio.Count == 0) { GUILayout.Label(T("Portföyün boş. Bir bankoya gidip hisse al."), label); return; }
        foreach (var p in m.portfolio)
        {
            double kz = J.D(p, "kz");
            GUILayout.Space(4);
            GUILayout.BeginHorizontal();
            GUILayout.Label(T("<b>{0}</b>  {1} adet", J.S(p, "isim"), Fmt.N(J.D(p, "adet"))), label);
            GUILayout.FlexibleSpace();
            var st = m.Find(J.L(p, "id"));
            if (st != null && GUILayout.Button(T("Bankoya git"), GUILayout.Width(110), GUILayout.Height(30))) GoToCounter(st);
            GUILayout.EndHorizontal();
            GUILayout.Label(T("Fiyat {0} · maliyet {1} · değer {2} · ", Fmt.N2(J.D(p, "son_fiyat")), Fmt.N2(J.D(p, "ort_maliyet")), Fmt.Mls(J.D(p, "deger"))) +
                $"<color={Fmt.ChangeColor(kz)}>K/Z {Fmt.N(kz)} ({Fmt.Pct(J.D(p, "kz_yuzde"))})</color>", small);
        }
    }

    // ---------------------------------------------------------------- Haberler

    static readonly Dictionary<string, string> NewsKinds = new Dictionary<string, string>
    {
        { "arz", "Halka arz" }, { "artirim", "Sermaye artırımı" }, { "temettu", "Temettü" },
        { "bolunme", "Bölünme" }, { "fabrika", "Fabrika" }, { "esik", "Eşik" },
    };

    string NewsLine(object n)
    {
        if (!(n is Dictionary<string, object> d)) return Val(n);
        string tur = J.S(d, "tur");
        string kind = NewsKinds.TryGetValue(tur, out var k) ? T(k) : Pretty(tur);
        string text = J.S(d, "metin") != "" ? J.S(d, "metin") : J.S(d, "baslik");
        var extra = new List<string>();
        foreach (var kv in d)
        {
            if (kv.Key == "tur" || kv.Key == "isim" || kv.Key == "tarih" || kv.Key == "metin" || kv.Key == "baslik" || kv.Key == "id" || kv.Key == "magaza_id" || kv.Key == "logo_url") continue;
            if (kv.Value is double || kv.Value is string) extra.Add(Pretty(kv.Key) + " " + Val(kv.Value));
            if (extra.Count >= 3) break;
        }
        return $"<b>{kind}</b> · {J.S(d, "isim")} {(text != "" ? "· " + text : "")} {(extra.Count > 0 ? "· " + string.Join(", ", extra) : "")} <color=#7d879c>{ShortDate(J.S(d, "tarih"))}</color>";
    }

    void TabNews()
    {
        if (!NeedLive()) return;
        if (!Data("haber", out var d)) return;
        var list = J.A(d, "items");
        if (list.Count == 0) list = J.A(d, "haberler");
        if (list.Count == 0) list = J.A(d, "liste");
        if (list.Count == 0) { GUILayout.Label(T("Haber yok."), small); return; }
        for (int i = 0; i < list.Count && i < 40; i++) { GUILayout.Label(NewsLine(list[i]), label); GUILayout.Space(2); }
    }

    // ---------------------------------------------------------------- Haklar (sermaye artırımı)

    void TabRights()
    {
        if (!NeedLive()) return;
        var m = Market.I;
        GUILayout.Label(T("Sahip olduğun markalar sermaye artırımına gidince yeni hisse alma hakkın doğar. Katılırsan hakkın kadar hisseyi bu fiyattan alırsın."), small);
        if (m.rights.Count == 0) { GUILayout.Label(T("Bekleyen hakkın yok."), label); return; }
        foreach (var h in m.rights)
        {
            long id = J.L(h, "artirim_id");
            long hak = J.L(h, "hak");
            GUILayout.Space(4);
            GUILayout.Label(T("<b>{0}</b> · {1} hak × {2} = {3} · {4} ay kaldı", J.S(h, "isim"), Fmt.N(hak), Fmt.N2(J.D(h, "fiyat")), Fmt.Mls(J.D(h, "tutar")), Fmt.N(J.D(h, "kalan_ay"))), label);
            GUILayout.BeginHorizontal();
            GUI.backgroundColor = new Color(0.3f, 0.85f, 0.45f);
            if (GUILayout.Button(T("Katıl"), btn, GUILayout.Height(36)))
                m.AnswerRight(id, true, hak, (msg, ok) => { phoneMsg = msg; phoneOk = ok; });
            GUI.backgroundColor = SalonDirector.BtnBase;
            if (GUILayout.Button(T("Vazgeç"), GUILayout.Height(36)))
                m.AnswerRight(id, false, 0, (msg, ok) => { phoneMsg = msg; phoneOk = ok; });
            GUILayout.EndHorizontal();
        }
    }

    // ---------------------------------------------------------------- Profil

    void TabProfile()
    {
        var m = Market.I;
        GUILayout.Label($"<b>{m.userName}</b>  {(m.Live ? "<color=#5BE38A>CANLI</color>" : "<color=#FFB74D>DEMO</color>")}", h2);
        if (m.Live && Data("profil", out var d))
        {
            var p = J.O(d, "profil");
            Dump(p.Count > 0 ? p : d, "adsoyad", "email");
            foreach (var kv in (p.Count > 0 ? p : d))
                if (kv.Value is Dictionary<string, object> sub && sub.Count > 0) { Title(Pretty(kv.Key)); Dump(sub); }
        }
        GUILayout.Space(10);
        if (GUILayout.Button(m.Live ? T("Çıkış yap") : T("Hesabınla giriş yap"), btn, GUILayout.Height(42)))
        {
            ClosePanel();
            m.Logout();
            return;
        }
        if (!m.Live || m.Tm) return;
        // Mağaza zorunluluğu (App Store 5.1.1(v)): uygulama içinden hesap silme — Müteşebbis /account/delete.
        GUILayout.Space(6);
        if (!confirmDelete)
        {
            if (GUILayout.Button($"<color=#FF8A8A>{T("Hesabımı sil")}</color>", GUILayout.Height(36))) confirmDelete = true;
            return;
        }
        GUILayout.Label($"<color=#FF8A8A>{T("Müteşebbis hesabın, paran, şirketlerin, hisselerin ve sıralaman kalıcı olarak silinir. Bu işlem geri alınamaz.")}</color>", small);
        GUILayout.BeginHorizontal();
        GUI.backgroundColor = new Color(0.9f, 0.25f, 0.25f);
        if (ActButton(T("Evet, kalıcı olarak sil"), 40))
        {
            worldBusy = true;
            m.Post("/account/delete", null, (r, err) =>
            {
                worldBusy = false;
                if (err != null) { phoneMsg = err; phoneOk = false; return; }
                confirmDelete = false;
                ClosePanel();
                m.Logout();
                Show(T("Hesabın silindi."), 3f);
            });
        }
        GUI.backgroundColor = BtnBase;
        if (GUILayout.Button(T("Vazgeç"), GUILayout.Height(40))) confirmDelete = false;
        GUILayout.EndHorizontal();
    }

}
