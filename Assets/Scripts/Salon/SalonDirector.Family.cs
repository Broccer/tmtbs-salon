using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Evdeki aile sahneleri (Müteşebbis):
///  - Baba kahvaltı masasında oturur; ilk girişte 10.000 MLS harçlık verir, sonraki günlerde ödül yoluna göre
///    tavsiye eder (işe gir, markanı kur, sermayeni artır…).
///  - Anne günlük işleri hatırlatır; ev gideri ve ulaşım gideri tek tuşla ödenir.
///  - Kahvaltıda kapı çalar: anne kapıyı açar, arkadaşın gelir ve ödül yolundaki sıradaki görevleri anlatır.
/// </summary>
public partial class SalonDirector
{
    const int WhoFather = 0, WhoMother = 1, WhoFriend = 2;

    // ---------------------------------------------------------------- ödül yolu görevleri (mobil uygulamayla aynı anahtarlar)
    static readonly (string key, string title, string desc)[] MtRoad =
    {
        ("is", "İşe gir", "İş Bulma Merkezi'nden ya da telefonundaki \"İş\" bölümünden bir ilana başvur. İlk işin için eğitim şartı yok."),
        ("ev_gider", "Ev giderini öde", "Bu ayın ev giderini öde; annene söylemen yeter."),
        ("ulasim_bilet", "Ulaşım biletini al", "Bu ayın ulaşım giderini öde; annen hatırlatır, ya da durak büfesinden al."),
        ("yemek", "Yemek ye", "Durak büfesinden bu ay için bir öğün seç."),
        ("alisveris", "İlk alışverişini yap", "Şehirdeki dükkânlardan başka bir markanın ürününü satın al."),
        ("marka", "Markanı oluştur", "Kendi markana bir isim ver."),
        ("logo", "Marka logonu ekle", "Markana bir logo yükle."),
        ("kasa", "Marka kasana para koy", "Markanın kasasına sermaye ekle; ürün stoğu bu kasadan karşılanır."),
        ("urun", "İlk ürününü ekle", "Ad, fotoğraf, fiyat ve stok girerek ilk ürününü ekle."),
        ("satis", "İlk satışını yap", "Uygun fiyat ver, stoğunu dolu tut; ilk satış gelince görev tamamlanır."),
        ("topluluk", "Topluluğa katıl", "Bir topluluğa katıl ya da kendininkini kur."),
        ("hisse", "Borsadan hisse al", "Borsada bir marka seç, fiyat ve adet girerek alış emri ver."),
        ("tatil", "Tatile çık", "Seyahat bölümünden bir tatil seç."),
        ("ev_seviye", "Ev seviyeni geliştir", "Evinin seviyesini yükselt."),
        ("ulasim_seviye", "Ulaşım seviyeni geliştir", "Ulaşım seviyeni yükselt; araba galerisine de bir bak."),
        ("indirim", "İndirim yap", "Bir ürününü indirimli fiyata koy."),
        ("one_cikar", "Ürününü öne çıkar", "Bir ürününü öne çıkar, daha çok kişi görsün."),
        ("egitim", "Eğitim seviyeni geliştir", "Bir sonraki eğitime başla; daha iyi işlere girersin."),
        ("halka_arz", "Halka açıl", "Markanın en fazla %49'unu halka arz et."),
    };

    /// <summary>Babanın, ödül yolundaki sıradaki göreve göre tavsiyesi.</summary>
    static string FatherAdvice(string next, bool working, string job)
    {
        switch (next)
        {
            case "is": return T("Böyle oturmakla olmaz evladım. Önce bir işe gir: odandaki bilgisayardan ya da telefonundan \"İş\" bölümüne bak; İş Bulma Merkezi de caddenin batısında.");
            case "ev_gider": case "ulasim_bilet": case "yemek": return T("Evin giderlerini aksatma evladım. Annen sana hatırlatır; ev ve ulaşım giderini ona söyle, hemen öder.");
            case "alisveris": return T("Para kazanmak kadar harcamayı bilmek de önemli. Şehirdeki dükkânları gez, başka markaların ürünlerine bak; rakiplerini tanırsın.");
            case "marka": case "logo": return T("Maaşla bir yere kadar evladım. Artık kendi markanı kur; ismini ver, logosunu yap. Patron olmanın ilk adımı bu.");
            case "kasa": return T("Markanı kurdun, aferin! Şimdi sermayeni artır: markanın kasasına para koy ki stok alabilesin.");
            case "urun": case "satis": return T("Kasada para var ama raf boş! İlk ürününü ekle, fiyatını makul tut; ilk satışın geldi mi gerisi kolay.");
            case "hisse": return T("Birikimini boş bırakma. Borsada sağlam bir marka seç, az az hisse al; zamanla büyür.");
            case "topluluk": return T("Tek başına iş büyümez evladım. Bir topluluğa katıl, insanlarla tanış.");
            case "egitim": return T("Okumanın yaşı yok! Eğitimini ilerlet, daha iyi işlere girersin, maaşın artar.");
            case "ev_seviye": case "ulasim_seviye": return T("İşler yolunda. Evini ve ulaşımını geliştirmeyi düşün; galerideki arabalara bir göz at, test sürüşü bedava!");
            case "halka_arz": return T("Markan büyüdü maşallah! Halka açılmayı düşün; sermayen katlanır.");
        }
        int v = System.DateTime.Now.DayOfYear % 4;
        if (!working) return T("Günaydın. Hâlâ bir işe başlamadın! Bugün kendine bir iş bul evladım.");
        return v == 0 ? T("Günaydın evladım! {0} olarak çalışıyorsun, maşallah. İşine geç kalma, maaşını almayı da unutma.", job)
             : v == 1 ? T("Haberlerde yine borsayı konuşuyorlar. Birikimini değerlendir, sermayeni artır.")
             : v == 2 ? T("Markanı büyütmek için yeni ürünler ekle, indirim yap, ürününü öne çıkar.")
             : T("Akşam işten gelince bana anlatırsın, hadi kolay gelsin!");
    }

    // ---------------------------------------------------------------- anne: günlük işler + gider ödeme
    bool demoHomePaid, demoTransportPaid;
    const double DemoHomeCost = 1000, DemoTransportCost = 500;

    void PayExpense(bool home)
    {
        var m = Market.I;
        double cost = home ? DemoHomeCost : DemoTransportCost;
        if (!m.Live)
        {
            if (m.cash < cost) { dialogMsg = T("Nakdin yetmiyor."); dialogOk = false; return; }
            m.DemoGift(-cost);
            if (home) demoHomePaid = true; else demoTransportPaid = true;
            dialogMsg = home ? T("Ev gideri ödendi.") : T("Ulaşım gideri ödendi.");
            dialogOk = true;
            if (Bell.I) Bell.I.Money();
            return;
        }
        if (worldBusy) return;
        worldBusy = true;
        m.Post(home ? "/hayat/ev/gider" : "/hayat/ulasim/bilet", null, (r, err) =>
        {
            worldBusy = false;
            dialogMsg = err ?? (home ? T("Ev gideri ödendi. Annen teşekkür ediyor!") : T("Ulaşım gideri ödendi, bu ay otobüse binebilirsin."));
            dialogOk = err == null;
            if (err != null) return;
            if (Bell.I) Bell.I.Money();
            m.RefreshStatus();
        });
    }

    bool HomePaid(out double cost)
    {
        var m = Market.I;
        var ev = J.O(m.dash, "ev");
        cost = m.Live ? J.D(ev, "gider_tutari") : DemoHomeCost;
        return m.Live ? J.B(ev, "gider_odendi") : demoHomePaid;
    }

    bool TransportPaid(out double cost)
    {
        var m = Market.I;
        var ul = J.O(m.dash, "ulasim");
        cost = m.Live ? J.D(ul, "bilet_ucreti") : DemoTransportCost;
        return m.Live ? J.B(ul, "bilet_odendi") : demoTransportPaid;
    }

    // ---------------------------------------------------------------- konuşma paneli (baba / anne / arkadaş)
    void DrawDialog()
    {
        // Metin kaydırılabilir alanda; düğmeler her zaman pencerenin altında sabit (büyük yazı tipli telefonlarda
        // uzun metin düğmeleri pencerenin dışına itiyordu, konuşma kapatılamıyordu). Sağ üstte × her zaman var.
        float w = Mathf.Min(580, W - 16);
        float h = Mathf.Min(dialogWho == WhoFather ? 330 : 420, H - 16);
        var r = new Rect((W - w) / 2, Mathf.Max(8, H - h - (HtmlInput.Touch ? 8 : 40)), w, h);
        DrawShadow(r);
        PanelBox(r);
        const float barH = 52;
        if (GUI.Button(new Rect(r.xMax - 50, r.y + 8, 42, 36), "×", btn)) { ClosePanel(); return; }

        var body = new Rect(r.x + 16, r.y + 10, w - 32, h - barH - 18);
        var e = Event.current;
        if (e.type == EventType.MouseDrag && body.Contains(e.mousePosition) && HtmlInput.Touch)
        {
            dialogScroll.y = Mathf.Max(0, dialogScroll.y - e.delta.y);
            e.Use();
        }
        GUILayout.BeginArea(body);
        dialogScroll = GUILayout.BeginScrollView(dialogScroll, false, false, GUIStyle.none, GUI.skin.verticalScrollbar);
        GUILayout.Label(dialogWho == WhoFather ? T("<b>Baban</b>") : dialogWho == WhoMother ? T("<b>Annen</b>") : T("<b>Arkadaşın</b>"), h2, GUILayout.MaxWidth(w - 100));
        bool give = false;
        if (dialogWho == WhoFather) give = DialogFather();
        else if (dialogWho == WhoMother) DialogMother();
        else DialogFriend();
        if (!string.IsNullOrEmpty(dialogMsg)) GUILayout.Label($"<color={(dialogOk ? "#9FE0B0" : "#FF7A7A")}>{dialogMsg}</color>", small);
        GUILayout.EndScrollView();
        GUILayout.EndArea();

        // alt düğme şeridi
        var bar = new Rect(r.x + 14, r.yMax - barH - 6, w - 28, barH);
        float closeW = Mathf.Min(120, bar.width * 0.3f);
        var closeR = new Rect(bar.xMax - closeW, bar.y + 4, closeW, barH - 8);
        var mainR = new Rect(bar.x, bar.y + 4, bar.width - closeW - 8, barH - 8);
        if (give)
        {
            GUI.enabled = !worldBusy;
            GUI.backgroundColor = new Color(0.35f, 0.85f, 0.5f);
            if (GUI.Button(mainR, T("Sağ ol baba! (10.000 MLS)"), btn)) TakeAllowance();
            GUI.backgroundColor = BtnBase;
            GUI.enabled = true;
        }
        else if (dialogWho == WhoFriend && !RoadComplete())
        {
            GUI.backgroundColor = new Color(0.35f, 0.85f, 0.5f);
            if (GUI.Button(mainR, T("Görevlere bak"), btn)) { OpenRoadTab(); return; }
            GUI.backgroundColor = BtnBase;
        }
        if (GUI.Button(closeR, give ? T("Sonra") : T("Tamam"), btn)) ClosePanel();
    }

    Vector2 dialogScroll;

    bool DialogFather()
    {
        var m = Market.I;
        var job = J.O(m.dash, "is");
        bool working = J.B(job, "ise_basladi");
        string mes = J.S(job, "meslek_goster");
        if (mes == "") mes = J.S(job, "aktif_meslek");
        bool give = !m.Live ? !allowanceTaken : allowanceKnown && !allowanceTaken;
        string text;
        if (give)
            text = T("Günaydın evladım! Artık büyüdün, kendi ayaklarının üzerinde durma zamanı. Al şu 10.000 MLS'yi; bu benden son harçlık!\n\n") +
                   T("Kendine bir iş bul: odandaki bilgisayardan ya da telefonundan \"İş\" bölümüne bakabilir, şehirdeki İş Bulma Merkezi'ne de gidebilirsin.");
        else
        {
            string next = J.S(J.O(m.dash, "yolHaritasi"), "sonraki");
            if (!m.Live) next = !demoHomePaid || !demoTransportPaid ? "ev_gider" : "";
            text = T("Günaydın evladım, otur bir çay iç. ") + FatherAdvice(next, working || !m.Live, mes);
        }
        GUILayout.Label(text, label);
        return give;
    }

    void DialogMother()
    {
        var m = Market.I;
        GUILayout.Label(T("Günaydın canım! Kahvaltı masada. Bugünün işlerini unutma:"), label);
        GUILayout.Space(6);
        bool homePaid = HomePaid(out double homeCost);
        bool trPaid = TransportPaid(out double trCost);
        ChoreRow(T("Ev gideri"), homePaid, homeCost, () => PayExpense(true));
        ChoreRow(T("Ulaşım gideri"), trPaid, trCost, () => PayExpense(false));
        var y = J.O(m.dash, "yemek");
        if (m.Live) GUILayout.Label("• " + T("Bu ayın yemeği") + ": " + Ok(J.B(y, "bu_ay_alindi"), T("alındı ✓"), T("alınmadı → durak büfesi")), label);
        var job = J.O(m.dash, "is");
        if (m.Live && !J.B(job, "ise_basladi")) GUILayout.Label("• " + T("İş") + ": " + Ok(false, "", T("henüz işin yok → İş Bulma Merkezi")), label);
        else if (m.Live) GUILayout.Label("• " + T("Maaşını almayı unutma (İş bölümü)."), label);
        if (homePaid && trPaid) GUILayout.Label(T("<color=#9FE0B0>Giderler tamam, aferin sana!</color>"), small);
    }

    void ChoreRow(string name, bool paid, double cost, System.Action pay)
    {
        GUILayout.BeginHorizontal();
        GUILayout.Label("• " + name + ": " + Ok(paid, T("ödendi ✓"), T("ödenmedi ({0})", Fmt.Mls(cost))), label);
        GUILayout.FlexibleSpace();
        if (!paid)
        {
            GUI.enabled = !worldBusy;
            GUI.backgroundColor = new Color(0.35f, 0.85f, 0.5f);
            if (GUILayout.Button(T("Öde"), btn, GUILayout.Width(90), GUILayout.Height(34))) pay();
            GUI.backgroundColor = BtnBase;
            GUI.enabled = true;
        }
        GUILayout.EndHorizontal();
    }

    // ---------------------------------------------------------------- arkadaş: ödül yolu görevleri
    Dictionary<string, object> friendRoad;

    void DialogFriend()
    {
        GUILayout.Label(T("Selam! Kahvaltıya denk geldim, kusura bakma :) Ödül yolunda neler var, bir bakalım. Görevleri yaptıkça MLS kazanırsın:"), label);
        GUILayout.Space(4);
        var done = new HashSet<string>();
        var reward = new Dictionary<string, double>();
        if (friendRoad != null)
            foreach (var g in J.A(J.O(friendRoad, "yol").Count > 0 ? J.O(friendRoad, "yol") : friendRoad, "gorevler"))
            {
                var o = g as Dictionary<string, object>;
                if (o == null) continue;
                if (J.B(o, "tamam")) done.Add(J.S(o, "key"));
                reward[J.S(o, "key")] = J.D(o, "odul");
            }
        else if (!Market.I.Live)
        {
            if (demoHomePaid) done.Add("ev_gider");
            if (demoTransportPaid) done.Add("ulasim_bilet");
        }
        int shown = 0;
        foreach (var t in MtRoad)
        {
            if (done.Contains(t.key)) continue;
            string pay = reward.TryGetValue(t.key, out var o2) && o2 > 0 ? $"  <color=#FFD54A>+{Fmt.N(o2)} MLS</color>" : "";
            GUILayout.Label($"<b>{shown + 1}. {T(t.title)}</b>{pay}\n<size=13>{T(t.desc)}</size>", label);
            if (++shown >= 3) break;
        }
        if (shown == 0) GUILayout.Label(T("Vay, bütün görevleri bitirmişsin! Sen artık gerçek bir müteşebbissin."), label);
        else GUILayout.Label(T("Hadi, ilkinden başla; ben de akşam uğrarım!"), small);
    }

    /// <summary>Ödül yolu bitti mi (sunucu, haritayı bitirip ödülleri alan oyuncuya yolHaritasi=null döner).</summary>
    bool RoadComplete()
    {
        var m = Market.I;
        if (!m.Live || m.dash == null || !m.dash.ContainsKey("user")) return false;
        if (!m.dash.TryGetValue("yolHaritasi", out var y) || !(y is Dictionary<string, object> yd)) return true;
        double top = J.D(yd, "toplam_gorev");
        return top > 0 && J.D(yd, "tamam_sayisi") >= top;
    }

    void OpenRoadTab()
    {
        ClosePanel();
        int i = System.Array.IndexOf(PhoneTabs, "Görevler");
        if (i >= 0) phoneTab = i;
        OpenPhone(false);
    }

    // ---------------------------------------------------------------- kahvaltıda kapı çalar
    enum Visit { None, Ringing, MotherToDoor, DoorOpen, FriendIn, Talk, MotherBack, Done }
    Visit visit = Visit.None;
    float visitT;
    bool motherAutoShown;
    Vector3 motherHome;
    Quaternion motherHomeRot;
    int motherWp, friendWp;

    string VisitKey => "dunya_arkadas_" + Market.I.userId;
    string MotherKey => "dunya_anne_" + Market.I.userId;
    bool DoneToday(string key) { try { return PlayerPrefs.GetString(key, "") == Today; } catch { return false; } }
    void MarkToday(string key) { try { PlayerPrefs.SetString(key, Today); PlayerPrefs.Save(); } catch { } }

    static readonly Vector2[] MotherPath = { new Vector2(2.6f, 3.3f), new Vector2(3.3f, 1.4f), new Vector2(5.4f, 0.85f) };
    static readonly Vector2[] FriendPath = { new Vector2(5.7f, 0f), new Vector2(4.6f, 1.2f), new Vector2(3.9f, 1.55f) };

    /// <summary>Oyuna her girişte: arkadaş kapının dışında gizli, anne mutfakta.</summary>
    void ResetFamily()
    {
        visit = Visit.None;
        motherAutoShown = false;
        if (Town.Friend)
        {
            Town.Friend.gameObject.SetActive(false);
            Town.Friend.position = Town.HouseW(Town.HouseHalfX + 1.2f, 0f);
        }
        if (Town.Mother)
        {
            if (motherHome == Vector3.zero) { motherHome = Town.Mother.position; motherHomeRot = Town.Mother.rotation; }
            Town.Mother.SetPositionAndRotation(motherHome, motherHomeRot);
        }
    }

    void FamilyUpdate()
    {
        var m = Market.I;
        if (m.Tm || Town.Mother == null || wakeStart >= 0f) return;
        if (motherHome == Vector3.zero) { motherHome = Town.Mother.position; motherHomeRot = Town.Mother.rotation; }

        // anne: babadan sonra yanına gelince günlük işleri bir kez hatırlatır
        if (!motherAutoShown && fatherAutoShown && panel == Panel.None && (visit == Visit.None || visit == Visit.Done)
            && (player.transform.position - Town.Mother.position).Flat().magnitude < 2.6f)
        {
            motherAutoShown = true;
            if (!DoneToday(MotherKey)) { MarkToday(MotherKey); OpenDialog(WhoMother); }
        }

        switch (visit)
        {
            case Visit.None:
                // kahvaltı: baba konuştuktan sonra oyuncu masanın yanındayken kapı çalar (günde bir kez)
                if (!fatherAutoShown || panel != Panel.None || Town.Friend == null || Town.FrontDoor == null) return;
                if ((player.transform.position - Town.HouseW(4.7f, 3.0f)).Flat().magnitude > 3.2f) return;
                if (DoneToday(VisitKey)) { visit = Visit.Done; return; }
                if (RoadComplete()) { visit = Visit.Done; return; }   // ödül yolu bitti: arkadaş görev anlatmaya gelmez
                MarkToday(VisitKey);
                visit = Visit.Ringing;
                visitT = Time.time + 2.5f;
                friendRoad = null;
                if (m.Live) m.Get("/yol-haritasi", (r, err) => { if (r != null) friendRoad = r; });
                return;
            case Visit.Ringing:
                if (Time.time < visitT) return;
                if (Bell.I) { Bell.I.Ring(); Bell.I.Ring(); }
                Show(T("Ding dong! Kapı çalıyor…"), 2.5f);
                Hint(T("Annen: \"Ben bakarım!\""), 3f);
                motherWp = 0;
                visit = Visit.MotherToDoor;
                return;
            case Visit.MotherToDoor:
                if (WalkPath(Town.Mother, MotherPath, ref motherWp, 1.5f))
                {
                    Face(Town.Mother, Town.HouseW(Town.HouseHalfX, 0f));
                    if (!Town.FrontDoor.IsOpen) Town.FrontDoor.Set(true);
                    Town.Friend.gameObject.SetActive(true);
                    friendWp = 0;
                    visitT = Time.time + 0.8f;
                    visit = Visit.DoorOpen;
                }
                return;
            case Visit.DoorOpen:
                if (Time.time < visitT) return;
                Hint(T("Annen: \"Hoş geldin evladım, gel içeri!\""), 3f);
                visit = Visit.FriendIn;
                return;
            case Visit.FriendIn:
                if (WalkPath(Town.Friend, FriendPath, ref friendWp, 1.3f))
                {
                    Face(Town.Friend, player.transform.position);
                    if (Town.FrontDoor.IsOpen) Town.FrontDoor.Set(false);
                    motherWp = MotherPath.Length - 1;
                    visit = Visit.Talk;
                }
                return;
            case Visit.Talk:
                WalkBack();
                if (panel != Panel.None) return;
                OpenDialog(WhoFriend);
                visit = Visit.MotherBack;
                return;
            case Visit.MotherBack:
                if (WalkBack()) visit = Visit.Done;
                return;
        }
    }

    /// <summary>Anne yolu tersine yürüyüp mutfaktaki yerine döner; varınca true.</summary>
    bool WalkBack()
    {
        if (Town.Mother == null) return true;
        if (motherWp >= 0)
        {
            var p = MotherPath[motherWp];
            if (WalkTo(Town.Mother, Town.HouseW(p.x, p.y), 1.5f)) motherWp--;
            return false;
        }
        if (!WalkTo(Town.Mother, motherHome, 1.5f)) return false;
        Town.Mother.rotation = motherHomeRot;
        return true;
    }

    bool WalkPath(Transform t, Vector2[] path, ref int i, float speed)
    {
        if (i >= path.Length) return true;
        if (WalkTo(t, Town.HouseW(path[i].x, path[i].y), speed)) i++;
        return i >= path.Length;
    }

    /// <summary>NPC'yi hedefe yürütür (CharAnim konum değişiminden yürüme animasyonunu kendisi seçer).</summary>
    static bool WalkTo(Transform t, Vector3 target, float speed)
    {
        target.y = t.position.y;
        var d = target - t.position;
        float step = speed * Time.deltaTime;
        if (d.magnitude <= step) { t.position = target; return true; }
        t.position += d.normalized * step;
        t.rotation = Quaternion.Slerp(t.rotation, Quaternion.LookRotation(d), Time.deltaTime * 8f);
        return false;
    }

    static void Face(Transform t, Vector3 p)
    {
        var d = (p - t.position).Flat();
        if (d.sqrMagnitude > 0.01f) t.rotation = Quaternion.LookRotation(d);
    }
}
