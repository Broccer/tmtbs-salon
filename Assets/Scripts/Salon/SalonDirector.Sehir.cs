using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;

/// <summary>
/// Şehrin canlı verisi: markaların dükkânları (vitrinde öne çıkan / indirimli ürünler, içeride dükkânın hacmi kadar ürün),
/// fabrika bölgesindeki arsalar (seviye 1-5, yapım sürüyorsa iskele), ev mahallesi (sahibi, satılık), turizm ofisi posterleri.
/// İş Kurumu'nda marka kurma süreci, Turizm Ofisi'nde tatil alma, arsada fabrika kurma panelleri.
/// </summary>
public partial class SalonDirector
{
    readonly List<Dictionary<string, object>> stores = new List<Dictionary<string, object>>();
    Dictionary<string, object> myStore;          // /marka → magaza (yoksa null)
    readonly List<Dictionary<string, object>> houses = new List<Dictionary<string, object>>();
    readonly string[] plotBrand = new string[City.PlotCount];
    readonly bool[] plotMine = new bool[City.PlotCount];
    readonly bool[] shopLoaded = new bool[City.ShopCount];
    float districtTick;
    string brandName = "", capitalText = "";

    static readonly Dictionary<string, Texture2D> imgCache = new Dictionary<string, Texture2D>();

    void LoadDistricts()
    {
        var m = Market.I;
        stores.Clear();
        for (int i = 0; i < City.ShopCount; i++) shopLoaded[i] = false;
        int pending = 2;
        System.Action done = () => { if (--pending == 0) ApplyStores(); };
        for (int page = 1; page <= 2; page++)
            m.Get("/pazar?sayfa=" + page, (r, err) =>
            {
                if (r != null)
                    foreach (var o in J.A(r, "magazalar"))
                        if (o is Dictionary<string, object> d && !stores.Exists(s => J.L(s, "id") == J.L(d, "id"))) stores.Add(d);
                done();
            });
        m.Get("/marka", (r, err) =>
        {
            myStore = null;
            if (r != null && r.TryGetValue("magaza", out var mg) && mg is Dictionary<string, object> d) myStore = d;
            ApplyFactories();
        });
        m.Get("/dunya/mahalle", (r, err) =>
        {
            houses.Clear();
            if (r != null) foreach (var o in J.A(r, "evler")) if (o is Dictionary<string, object> d) houses.Add(d);
            ApplyHouses();
        });
        m.Get("/hayat/seyahat", (r, err) =>
        {
            if (r == null) return;
            var all = J.A(J.O(r, "status"), "tum_destinasyonlar");
            for (int i = 0; i < City.TourPosterCount; i++)
            {
                var p = City.TourPosters[i];
                if (p == null) continue;
                if (i >= all.Count) { p.text = T("TATİL\nyakında"); continue; }
                var o = all[i] as Dictionary<string, object>;
                string where = J.S(o, "sehir") != "" ? J.S(o, "sehir") : J.S(o, "ulke");
                p.text = $"<b>{Cut(J.S(o, "isim"), 20)}</b>\n<size=80>{Cut(where, 22)}</size>\n<size=90>{Fmt.Mls(J.D(o, "fiyat"))}</size>";
            }
        });
    }

    /// <summary>İlk 20 marka dükkânı (önce caddedeki 10, sonra adadakiler). Sıra sunucunun ürün sayısı sırası.</summary>
    void ApplyStores()
    {
        for (int i = 0; i < City.ShopCount; i++)
        {
            if (i >= stores.Count) { City.ShopIds[i] = 0; City.ShopNames[i] = ""; continue; }
            City.ShopIds[i] = J.L(stores[i], "id");
            City.ShopNames[i] = J.S(stores[i], "isim");
            if (City.ShopSigns[i] != null)
            {
                string n = City.ShopNames[i];
                City.ShopSigns[i].text = (n.Length > 18 ? n.Substring(0, 17) + "…" : n).ToUpper(new System.Globalization.CultureInfo("tr-TR"));
            }
            var sub = City.ShopRoots[i] != null ? City.ShopRoots[i].Find("Tabela_Alt") : null;
            if (sub != null) sub.GetComponent<TextMesh>().text = T("markanın dükkânı · {0} ürün", Fmt.N(J.D(stores[i], "urun_sayisi")));
        }
        ApplyFactories();
    }

    /// <summary>Arsalar: önce senin markan, sonra fabrikası olan / yapımı süren markalar (seviyeye göre).</summary>
    void ApplyFactories()
    {
        var list = new List<Dictionary<string, object>>();
        long myId = myStore != null ? J.L(myStore, "id") : 0;
        if (myStore != null) list.Add(myStore);
        var others = stores.FindAll(s => J.L(s, "id") != myId && (J.D(s, "fabrika_seviye") > 0 || J.D(s, "fabrika_hedef") > 0));
        others.Sort((a, b) => J.D(b, "fabrika_seviye").CompareTo(J.D(a, "fabrika_seviye")));
        list.AddRange(others);
        for (int i = 0; i < City.PlotCount; i++)
        {
            if (i >= list.Count) { plotBrand[i] = ""; plotMine[i] = false; City.SetFactory(i, "", 0, 0, false); continue; }
            var s = list[i];
            plotBrand[i] = J.S(s, "isim");
            plotMine[i] = J.L(s, "id") == myId && myId > 0;
            City.SetFactory(i, plotBrand[i], (int)J.D(s, "fabrika_seviye"), (int)J.D(s, "fabrika_hedef"), plotMine[i]);
        }
    }


    /// <summary>Demo (misafir): fabrika bölgesi ve mahalle boş görünmesin diye örnek yapılar.</summary>
    void DemoDistricts()
    {
        var lv = new[] { (1, 1), (2, 3), (3, 3), (5, 5) };
        for (int i = 0; i < City.PlotCount; i++)
        {
            if (i >= lv.Length) { plotBrand[i] = ""; City.SetFactory(i, "", 0, 0, false); continue; }
            plotBrand[i] = T("Örnek Marka {0}", i + 1);
            City.SetFactory(i, plotBrand[i], lv[i].Item1, lv[i].Item2, false);
        }
    }
    void ApplyHouses()
    {
        for (int i = 0; i < City.HouseCount; i++)
        {
            if (i >= houses.Count) { City.SetHouse(i, false, "", "", false, 0, false); continue; }
            var h = houses[i];
            City.SetHouse(i, true, J.S(h, "isim"), J.S(h, "sahip"), J.B(h, "satista"), J.D(h, "fiyat"), J.B(h, "benim"));
        }
    }

    /// <summary>WorldUpdate'ten: yaklaşılan dükkânın ürünlerini bir kez çek ve raflara diz.</summary>
    void DistrictTick()
    {
        if (Time.time < districtTick) return;
        districtTick = Time.time + 0.5f;
        if (!Market.I.Live || player == null) return;
        Vector3 pp = player.transform.position;
        for (int i = 0; i < City.ShopCount; i++)
        {
            if (shopLoaded[i] || City.ShopIds[i] <= 0 || City.ShopRoots[i] == null) continue;
            if ((City.ShopRoots[i].position - pp).Flat().sqrMagnitude > 26f * 26f) continue;
            shopLoaded[i] = true;
            int idx = i;
            long id = City.ShopIds[i];
            Market.I.Get("/pazar/" + id, (r, err) => { if (r != null && City.ShopIds[idx] == id) FillShop(idx, J.A(r, "urunler")); });
        }
    }

    static int ShopRank(Dictionary<string, object> o) => J.B(o, "is_featured_active") ? 0 : J.B(o, "is_discounted") ? 1 : 2;

    /// <summary>Vitrin: öne çıkan ve indirimdeki ürünler (en çok 4). İçeride: dükkânın hacmi kadar ürün, öne çıkan/indirimli önce.</summary>
    void FillShop(int i, List<object> raw)
    {
        var t = City.ShopRoots[i];
        var old = t.Find("Urunler");
        if (old != null) Destroy(old.gameObject);
        var root = new GameObject("Urunler").transform;
        root.SetParent(t, false);
        var items = new List<Dictionary<string, object>>();
        foreach (var o in raw) if (o is Dictionary<string, object> d && J.D(d, "stok") > 0) items.Add(d);
        items.Sort((a, b) => { int c = ShopRank(a).CompareTo(ShopRank(b)); return c != 0 ? c : J.L(b, "id").CompareTo(J.L(a, "id")); });
        // Building() ölçüleri: zemin kutusu boyu = dükkân derinliği
        float d0 = t.Find("Zemin") != null ? t.Find("Zemin").localScale.z : 10f;
        // Vitrin (cam arkası kaidelerde, dışarı bakar)
        int v = 0;
        foreach (var o in items)
        {
            if (ShopRank(o) > 1 || v >= 4) break;
            float x = (v < 2 ? -1 : 1) * 3.1f + (v % 2 == 0 ? -0.65f : 0.65f);
            Card(root, o, new Vector3(x, 1.25f, -d0 / 2f + 0.55f), Quaternion.identity, J.B(o, "is_featured_active") ? T("ÖNE ÇIKAN") : T("İNDİRİM"));
            v++;
        }
        // Raflar: iki yan duvar × iki kat
        float len = d0 - 4.4f;
        int perRow = Mathf.Max(1, Mathf.FloorToInt(len / 1.15f));
        int cap = Mathf.Min(City.ShopCap[i], perRow * 4, items.Count);
        for (int k = 0; k < cap; k++)
        {
            int side = k % 2 == 0 ? -1 : 1;
            int slot = k / 2;
            int row = slot / perRow;
            int col = slot % perRow;
            if (row > 1) break;
            float z = -len / 2f + 0.2f + (col + 0.5f) * (len / perRow);
            var o = items[k];
            Card(root, o, new Vector3(side * 3.75f, row == 0 ? 0.98f : 1.88f, z), Quaternion.Euler(0, side < 0 ? -90f : 90f, 0),
                ShopRank(o) == 0 ? T("ÖNE ÇIKAN") : ShopRank(o) == 1 ? T("İNDİRİM") : null);
        }
    }

    void Card(Transform root, Dictionary<string, object> o, Vector3 pos, Quaternion rot, string badge)
    {
        var c = new GameObject("Urun").transform;
        c.SetParent(root, false);
        c.localPosition = pos;
        c.localRotation = rot;
        var pic = Gfx.Prim(PrimitiveType.Quad, "Resim", c, new Vector3(0, 0.12f, 0), new Vector3(0.62f, 0.62f, 1f), Gfx.Lit(new Color(0.9f, 0.9f, 0.92f), 0.1f), false);
        string url = J.S(o, "resim_url");
        if (url != "")
        {
            if (url.StartsWith("/")) url = "https://mutesebbis.tr" + url;
            var r = pic.GetComponent<Renderer>();
            if (imgCache.TryGetValue(url, out var tex)) { if (tex != null) r.material = Gfx.Texture(tex); }
            else StartCoroutine(LoadImg(url, r));
        }
        double px = ProductPrice(o);
        bool disc = px < J.D(o, "fiyat");
        string price = disc ? $"<color=#5BE38A>{Fmt.Mls(px)}</color> <size=70><color=#C8C8C8>{Fmt.Mls(J.D(o, "fiyat"))}</color></size>" : Fmt.Mls(px);
        Gfx.Text("Ad", c, new Vector3(0, -0.28f, -0.01f), Quaternion.identity, $"{Cut(J.S(o, "isim"), 16)}\n{price}", 0.055f, Color.white);
        if (badge != null)
            Gfx.Text("Rozet", c, new Vector3(0, 0.5f, -0.01f), Quaternion.identity, $"<b>{badge}</b>", 0.06f, badge == T("İNDİRİM") ? new Color(1f, 0.4f, 0.35f) : Gfx.Hex("#FFD54A"));
    }

    IEnumerator LoadImg(string url, Renderer r)
    {
        imgCache[url] = null;
        using (var req = UnityWebRequest.Get(url))
        {
            req.timeout = 20;
            yield return req.SendWebRequest();
            if (req.result != UnityWebRequest.Result.Success || req.downloadHandler.data == null) yield break;
            // PNG/JPG çözülür; WebP gibi desteklenmeyen biçimlerde ürün kartı düz zeminli kalır
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, true);
            if (!tex.LoadImage(req.downloadHandler.data)) { Destroy(tex); yield break; }
            tex.wrapMode = TextureWrapMode.Clamp;
            imgCache[url] = tex;
            if (r != null) r.material = Gfx.Texture(tex);
        }
    }

    // ================================================================ dünya etkileşimleri

    bool UseDistrict(Interactable it)
    {
        switch (it.kind)
        {
            case Interactable.Kind.Brand: OpenPlace("Marka", T("İş Kurumu · Marka danışmanı"), 0); return true;
            case Interactable.Kind.Tourism: OpenPlace("Seyahat", T("Turizm Ofisi"), 0); return true;
            case Interactable.Kind.Factory: OpenPlace("Fabrika", string.IsNullOrEmpty(plotBrand[it.arg]) ? T("Fabrika Bölgesi · boş arsa") : T("Fabrika · {0}", plotBrand[it.arg]), it.arg); return true;
            case Interactable.Kind.House: UseHouse(it.arg); return true;
        }
        return false;
    }

    void UseHouse(int i)
    {
        if (!Market.I.Live || i >= houses.Count) { Show(T("Bu evler satışa açılınca Emlak Ofisi'nden alınabilecek."), 3f); return; }
        var h = houses[i];
        if (J.B(h, "benim"))
        {
            // Kendi evin: kapıdan girince evindesin
            fadeUntil = Time.time + 1.2f;
            player.Teleport(Town.HouseW(5.6f, 2.0f), Quaternion.LookRotation(Vector3.forward));
            chase.Snap();
            Show(T("Evine geldin"), 2f);
            return;
        }
        if (J.B(h, "satista")) { OpenPlace("Emlak", T("Emlak · satılık ev"), 0); return; }
        if (J.B(h, "sahipli"))
            Show(T("Bu ev {0} adlı oyuncunun. Başka bir oyuncunun evine giremezsin.", J.S(h, "sahip")), 3.5f);
        else Show(T("Boş ev · Emlak Ofisi'nden bakabilirsin."), 3f);
    }

    // ================================================================ paneller

    bool LoadDistrictTab(string tab)
    {
        switch (tab)
        {
            case "Marka": case "Fabrika": Fetch("marka", "/marka"); return true;
            case "Seyahat": Fetch("seyahat", "/hayat/seyahat"); return true;
        }
        return false;
    }

    bool DrawDistrictTab(string tab)
    {
        switch (tab)
        {
            case "Marka": TabBrand(); return true;
            case "Fabrika": TabFactory(placeArg); return true;
            case "Seyahat": TabTravel(); return true;
        }
        return false;
    }

    static string Step(bool done, string text) => (done ? "<color=#5BE38A>[x]</color> " : "<color=#7d879c>[ ]</color> ") + text;

    /// <summary>İş Kurumu: marka kurma süreci (ad → ürün → sermaye → dükkân → fabrika).</summary>
    void TabBrand()
    {
        if (!NeedLive()) return;
        if (!Data("marka", out var d)) return;
        var mg = J.O(d, "magaza");
        bool has = mg.Count > 0;
        int products = J.A(d, "urunler").Count;
        double kasa = J.D(mg, "kasa");
        int lvl = (int)J.D(mg, "fabrika_seviye");
        Title(T("Marka kurma süreci"));
        GUILayout.Label(Step(has, T("1. Markanın adını koy ve markanı kur")), label);
        GUILayout.Label(Step(products > 0, T("2. Ürün ekle (Müteşebbis uygulaması ya da mutesebbis.tr > Markam)")), label);
        GUILayout.Label(Step(kasa > 0, T("3. Marka kasasına sermaye yatır (stok ve ürün masrafı kasadan çıkar)")), label);
        GUILayout.Label(Step(has && System.Array.IndexOf(City.ShopIds, J.L(mg, "id")) >= 0, T("4. Dükkânın çarşıda açılır (ürün sayısına göre caddede ya da adada)")), label);
        GUILayout.Label(Step(lvl > 0, T("5. Fabrika Bölgesi'nde fabrikanı kur: üretim maliyetin düşer")), label);
        if (!has)
        {
            Title(T("Markanı kur"));
            GUILayout.Label(T("Markanın adı oyunda herkesin göreceği dükkân tabelasında yazar. Logoyu sonra uygulamadan ekleyebilirsin."), small);
            brandName = HtmlInput.Field("marka_adi", brandName, T("Marka adı"), field, false, false, 40, GUILayout.Height(40));
            if (ActButton(T("Markamı kur"), 40) && brandName.Trim().Length >= 2)
                Act("/marka", new Dictionary<string, object> { ["isim"] = brandName.Trim() }, T("Markan kuruldu: {0}", brandName.Trim()), "marka");
            return;
        }
        Title(J.S(mg, "isim"));
        Row(T("Ürün sayısı"), Fmt.N(products));
        Row(T("Marka kasası"), Fmt.Mls(kasa));
        Row(T("Fabrika"), lvl > 0 ? T("seviye {0}/5", lvl) : T("yok"));
        Title(T("Kasaya sermaye yatır"));
        GUILayout.BeginHorizontal();
        capitalText = HtmlInput.Field("sermaye", capitalText, T("Tutar (MLS)"), field, false, true, 12, GUILayout.Height(40), GUILayout.MinWidth(120));
        if (ActButton(T("Yatır"), 40, 100) && long.TryParse(capitalText, out long amt) && amt > 0)
            Act("/marka/sermaye", new Dictionary<string, object> { ["islem"] = "yatir", ["tutar"] = amt }, T("Kasaya {0} yatırıldı", Fmt.Mls(amt)), "marka");
        GUILayout.EndHorizontal();
        FactoryBlock(mg);
    }

    void FactoryBlock(Dictionary<string, object> mg)
    {
        int lvl = (int)J.D(mg, "fabrika_seviye"), hedef = (int)J.D(mg, "fabrika_hedef");
        Title(T("Fabrika"));
        GUILayout.Label(T("Fabrika birim maliyetini düşürür: fabrikasız %75, seviye 1-5: %60 / %50 / %45 / %40 / %30. Kurulum ücreti marka kasasından ödenir; yapım oyun ayı sürer."), small);
        if (hedef > lvl) { Row(T("Yapım"), T("seviye {0} yapılıyor", hedef)); return; }
        if (lvl >= 5) { GUILayout.Label(T("Fabrikan en üst seviyede (5)."), label); return; }
        int n = lvl + 1;
        Row(T("Sıradaki seviye"), T("{0} · {1} · {2} oyun ayı", n, Fmt.Mls(300000 + 200000 * (n - 1)), 12 + 3 * (n - 1)));
        if (ActButton(lvl == 0 ? T("Fabrikamı kur") : T("Seviye {0}'e büyüt", n), 40))
            Act("/marka/fabrika", null, T("Fabrika yapımı başladı"), "marka");
    }

    void TabFactory(int plot)
    {
        if (!NeedLive()) return;
        GUILayout.Label(T("Fabrika Bölgesi: her arsa 5 seviyeye kadar büyüyen bir fabrika ve bahçesi alır. Bir marka fabrika yapımına başlayınca arsasında iskele ve vinç kurulur."), small);
        if (plot >= 0 && plot < City.PlotCount && !string.IsNullOrEmpty(plotBrand[plot]) && !plotMine[plot])
        {
            Title(plotBrand[plot]);
            GUILayout.Label(T("Bu arsa başka bir markanın. Kendi fabrikanı kurmak için önce markanı kur (İş Kurumu)."), label);
            return;
        }
        if (!Data("marka", out var d)) return;
        var mg = J.O(d, "magaza");
        if (mg.Count == 0) { GUILayout.Label(T("Fabrika kurmak için önce İş Kurumu'ndaki marka danışmanından markanı kur."), label); return; }
        Title(J.S(mg, "isim"));
        Row(T("Marka kasası"), Fmt.Mls(J.D(mg, "kasa")));
        FactoryBlock(mg);
    }

    /// <summary>Turizm Ofisi: destinasyonlar ve tatil alma (her oyun yılı bir kez tatile çıkılmalı).</summary>
    void TabTravel()
    {
        if (!NeedLive()) return;
        if (!Data("seyahat", out var d)) return;
        var s = J.O(d, "status");
        bool taken = J.B(s, "bu_sezon_alindi");
        var sel = J.O(s, "secili_destinasyon");
        GUILayout.Label(T("Her oyun yılında (sezonda) bir kez tatile çıkmalısın. Çıkmazsan sezon sonunda ceza kesilir."), label);
        if (J.D(s, "ceza") > 0) Row(T("Tatile çıkmazsan ceza"), Fmt.Mls(J.D(s, "ceza")));
        Row(T("Bu yılın tatili"), taken ? Ok(true, T("alındı") + (sel.Count > 0 ? " · " + J.S(sel, "isim") : ""), "") : Ok(false, "", T("henüz yok")));
        Title(T("Destinasyonlar"));
        var all = J.A(s, "tum_destinasyonlar");
        if (all.Count == 0) { GUILayout.Label(T("Şu an destinasyon yok."), small); return; }
        foreach (var x in all)
        {
            var o = x as Dictionary<string, object>;
            if (o == null) continue;
            GUILayout.Space(3);
            GUILayout.BeginHorizontal();
            string where = string.Join(" · ", new[] { J.S(o, "sehir"), J.S(o, "ulke") }).Trim(' ', '·');
            GUILayout.Label($"<b>{J.S(o, "isim")}</b> · {Fmt.Mls(J.D(o, "fiyat"))}\n<size=12>{where}{(J.S(o, "tur") == "yurt_disi" ? T(" · yurt dışı") : T(" · yurt içi"))}</size>", label);
            GUILayout.FlexibleSpace();
            GUI.enabled = !taken;
            if (ActButton(T("Tatile çık"), 34, 110))
                Act("/hayat/seyahat/satin-al", new Dictionary<string, object> { ["seyahat_id"] = J.L(o, "id") }, T("İyi tatiller: {0}", J.S(o, "isim")), "seyahat");
            GUI.enabled = true;
            GUILayout.EndHorizontal();
        }
    }
}
