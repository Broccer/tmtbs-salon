using UnityEngine;

/// <summary>
/// Şehrin yeni bölgeleri:
/// <list type="bullet">
/// <item>Çarşı: ana caddede karşılıklı 10 marka dükkânı (güneyde 5, kuzeyde 5) + caddenin arkasındaki adada 10 dükkân daha.
/// Her markanın dükkânı ayrıdır; tabela, vitrin ve raflar markanın verisiyle dolar (SalonDirector.Sehir).</item>
/// <item>Turizm Ofisi (caddenin kuzeyi): tatil destinasyonları duvarda sergilenir, danışmandan tatil alınır.</item>
/// <item>Fabrika Bölgesi (batı, çevre yolunun içi): 8 arsa; her arsa 5 seviyeye kadar büyüyen fabrika + bahçe alır.
/// Bir marka fabrika yapımına başlayınca arsasında iskele/vinç belirir, seviye arttıkça bina büyür.</item>
/// <item>Ev Mahallesi (meydanın iki yanı): ev pazarındaki evler; sahibinin adı kapıda, satılıklar tabelalı.
/// Başka oyuncunun evine girilemez.</item>
/// </list>
/// </summary>
public static partial class City
{
    public const int TourPosterCount = 8;
    public static readonly TextMesh[] TourPosters = new TextMesh[TourPosterCount];

    public const int PlotCount = 8;
    public static readonly Transform[] Plots = new Transform[PlotCount];
    public static readonly Interactable[] PlotGates = new Interactable[PlotCount];
    static readonly TextMesh[] plotSigns = new TextMesh[PlotCount];

    public const int HouseCount = 32;
    public static readonly Transform[] Houses = new Transform[HouseCount];
    public static readonly Interactable[] HouseDoors = new Interactable[HouseCount];
    static readonly TextMesh[] houseSigns = new TextMesh[HouseCount];
    static readonly Renderer[] houseRoofs = new Renderer[HouseCount];

    const float NorthFrontZ = AvenueZ + RoadHalf + WalkW + 0.6f;   // caddenin kuzey yüzü (durak sundurmalarının arkası)
    const float IslandStreetZ = -142f;

    static void BuildDistricts(Transform t)
    {
        // ---- Çarşı: caddede karşılıklı 10 dükkân, arkada adada 10 dükkân
        for (int i = 0; i < 5; i++) BuildShop(t, i, 34f + i * 10f, SouthFrontZ, false, 12f, 16);
        for (int i = 0; i < 5; i++) BuildShop(t, 5 + i, 34f + i * 10f, NorthFrontZ, true, 10f, 14);
        for (int i = 0; i < 5; i++) BuildShop(t, 10 + i, 34f + i * 10f, IslandStreetZ + 3.5f, true, 10f, 10);
        for (int i = 0; i < 5; i++) BuildShop(t, 15 + i, 34f + i * 10f, IslandStreetZ - 3.5f, false, 10f, 10);
        var pave = Gfx.Lit(new Color(0.62f, 0.58f, 0.52f), 0.15f);
        Gfx.Box("Ada_Sokak", t, new Vector3(54f, 0.004f, IslandStreetZ), new Vector3(58f, 0.01f, 7f), pave);
        Gfx.Box("Ada_Gecit", t, new Vector3(26.8f, 0.004f, (IslandStreetZ + SouthFrontZ) / 2f), new Vector3(3f, 0.01f, SouthFrontZ - IslandStreetZ), pave);
        Gfx.Text("Ada_Yazi", t, new Vector3(26.8f, 3.2f, SouthFrontZ - 1.2f), Quaternion.identity, Loc.T("ÇARŞI ADASI"), 0.3f, Gold);
        Gfx.Prim(PrimitiveType.Cylinder, "Ada_Direk", t, new Vector3(26.8f, 1.4f, SouthFrontZ - 1.0f), new Vector3(0.1f, 1.4f, 0.1f), Gfx.Lit(new Color(0.15f, 0.16f, 0.2f), 0.6f), true);

        BuildTourism(t, -24f);
        BuildFactoryZone(t);
        BuildNeighborhood(t);
    }

    /// <summary>Orman bu bölgelere ağaç dikmez.</summary>
    static bool Reserved(Vector3 p)
    {
        if (p.x > 22f && p.x < 84f && p.z > -160f && p.z < -118f) return true;            // çarşı adası
        if (p.x > -90f && p.x < -4f && p.z > -180f && p.z < -130f) return true;            // fabrika bölgesi
        float ax = Mathf.Abs(p.x);
        if (ax > 90f && ax < 141f && p.z > -92f && p.z < -38f) return true;               // ev mahalleleri
        return false;
    }

    // ================================================================ turizm ofisi

    static void BuildTourism(Transform root, float x)
    {
        var t = Building(root, "Turizm_Ofisi", x, 14f, 10f, 4.6f, new Color(0.25f, 0.6f, 0.75f), new Color(0.85f, 0.8f, 0.7f),
            Loc.T("TURİZM OFİSİ"), Loc.T("tatil · seyahat · destinasyonlar"), NorthFrontZ, true);
        Desk(t, new Vector3(0, 0, 2.6f), Interactable.Kind.Tourism, Loc.T("Turizm danışmanı: tatil destinasyonları, tatil al"), Loc.T("TATİL"), true, Loc.T("Bu yıl nereye gidiyorsun?"));
        // Dünya küresi
        Gfx.Prim(PrimitiveType.Sphere, "Kure", t, new Vector3(-4.5f, 1.6f, 2.5f), Vector3.one * 1.3f, Gfx.Lit(new Color(0.2f, 0.45f, 0.8f), 0.6f), true);
        Gfx.Prim(PrimitiveType.Cylinder, "Kure_Ayak", t, new Vector3(-4.5f, 0.45f, 2.5f), new Vector3(0.3f, 0.45f, 0.3f), Gfx.Lit(Gold, 0.7f), false);
        // Destinasyon posterleri: 4'ü arka duvarda, 2'şer yan duvarlarda
        var frame = Gfx.Lit(Gold, 0.7f);
        var colors = new[] { new Color(0.15f, 0.5f, 0.7f), new Color(0.8f, 0.55f, 0.2f), new Color(0.25f, 0.6f, 0.35f), new Color(0.7f, 0.25f, 0.35f) };
        for (int i = 0; i < TourPosterCount; i++)
        {
            Vector3 pos; Quaternion rot;
            if (i < 4) { pos = new Vector3(-4.8f + i * 3.2f, 2.4f, 4.8f); rot = Quaternion.identity; }
            else
            {
                int s = i < 6 ? -1 : 1;
                pos = new Vector3(s * 6.8f, 2.4f, -2.2f + (i % 2) * 3.4f);
                rot = Quaternion.Euler(0, s < 0 ? -90f : 90f, 0);
            }
            var p = new GameObject("Poster").transform;
            p.SetParent(t, false);
            p.localPosition = pos;
            p.localRotation = rot;
            Gfx.Box("Cerceve", p, new Vector3(0, 0, 0.04f), new Vector3(2.8f, 2.0f, 0.06f), frame);
            Gfx.Box("Resim", p, new Vector3(0, 0, 0f), new Vector3(2.6f, 1.8f, 0.03f), Gfx.Lit(colors[i % colors.Length], 0.1f));
            TourPosters[i] = Gfx.Text("Poster_Yazi", p, new Vector3(0, 0, -0.04f), Quaternion.identity, Loc.T("TATİL\nyakında"), 0.16f, Color.white);
        }
    }

    // ================================================================ fabrika bölgesi

    static void BuildFactoryZone(Transform root)
    {
        var t = new GameObject("Fabrika_Bolgesi").transform;
        t.SetParent(root, false);
        Gfx.Box("Bolge_Zemin", t, new Vector3(-46f, 0.003f, -156f), new Vector3(82f, 0.01f, 46f), Gfx.Lit(new Color(0.5f, 0.48f, 0.44f), 0.1f));
        Gfx.Box("Bolge_Yol", t, new Vector3(-46f, 0.006f, -133.5f), new Vector3(82f, 0.01f, 4f), Gfx.Lit(new Color(0.2f, 0.2f, 0.22f), 0.2f));
        var pole = Gfx.Lit(new Color(0.15f, 0.16f, 0.2f), 0.6f);
        Gfx.Box("Bolge_Tabela", t, new Vector3(-4f, 3.2f, -132f), new Vector3(6f, 1.2f, 0.12f), Gfx.Lit(Panel, 0.85f));
        Gfx.Text("Bolge_Yazi", t, new Vector3(-4f, 3.2f, -132.1f), Quaternion.Euler(0, 180f, 0), Loc.T("FABRİKA BÖLGESİ"), 0.4f, Gold);
        Gfx.Text("Bolge_Yazi2", t, new Vector3(-4f, 3.2f, -131.9f), Quaternion.identity, Loc.T("FABRİKA BÖLGESİ"), 0.4f, Gold);
        Gfx.Prim(PrimitiveType.Cylinder, "Bolge_Direk", t, new Vector3(-4f, 1.3f, -132f), new Vector3(0.12f, 1.3f, 0.12f), pole, true);
        var fence = Gfx.Lit(new Color(0.75f, 0.75f, 0.72f), 0.4f);
        for (int i = 0; i < PlotCount; i++)
        {
            var p = new GameObject("Arsa_" + i).transform;
            p.SetParent(t, false);
            p.localPosition = new Vector3(-76f + (i % 4) * 20f, 0, i < 4 ? -146f : -167f);
            Plots[i] = p;
            Gfx.Box("Arsa_Zemin", p, new Vector3(0, 0.008f, 0), new Vector3(18f, 0.01f, 18f), Gfx.Lit(new Color(0.42f, 0.36f, 0.28f), 0.05f));
            // Çit (kuzeyde kapı boşluğu)
            Gfx.Box("Cit", p, new Vector3(0, 0.6f, -9f), new Vector3(18f, 1.2f, 0.1f), fence, true);
            Gfx.Box("Cit", p, new Vector3(-9f, 0.6f, 0), new Vector3(0.1f, 1.2f, 18f), fence, true);
            Gfx.Box("Cit", p, new Vector3(9f, 0.6f, 0), new Vector3(0.1f, 1.2f, 18f), fence, true);
            Gfx.Box("Cit", p, new Vector3(-5.5f, 0.6f, 9f), new Vector3(7f, 1.2f, 0.1f), fence, true);
            Gfx.Box("Cit", p, new Vector3(5.5f, 0.6f, 9f), new Vector3(7f, 1.2f, 0.1f), fence, true);
            Gfx.Box("Tabela", p, new Vector3(-3.4f, 2.3f, 9.1f), new Vector3(3.2f, 1.0f, 0.08f), Gfx.Lit(Panel, 0.85f));
            Gfx.Prim(PrimitiveType.Cylinder, "Tabela_Direk", p, new Vector3(-3.4f, 0.9f, 9.1f), new Vector3(0.08f, 0.9f, 0.08f), pole, false);
            plotSigns[i] = Gfx.Text("Tabela_Yazi", p, new Vector3(-3.4f, 2.3f, 9.16f), Quaternion.Euler(0, 180f, 0), Loc.T("BOŞ ARSA"), 0.16f, Gold);
            var g = new GameObject("Kapi");
            g.transform.SetParent(p, false);
            g.transform.localPosition = new Vector3(0, 0, 9.6f);
            g.transform.localRotation = Quaternion.LookRotation(Vector3.back);
            PlotGates[i] = Interactable.Make(g, Interactable.Kind.Factory, Vector3.zero, Loc.T("Boş arsa · fabrika kurmak için bak"), Loc.T("BAK"), 2.6f);
            PlotGates[i].arg = i;
            SetFactory(i, "", 0, 0, false);
        }
    }

    /// <summary>Arsadaki yapıyı veriye göre yeniden kurar: seviye 1-5 fabrika + bahçe, yapım sürüyorsa iskele ve vinç.</summary>
    public static void SetFactory(int i, string brand, int level, int target, bool mine)
    {
        var p = Plots[i];
        if (p == null) return;
        var old = p.Find("Yapi");
        if (old != null) Object.Destroy(old.gameObject);
        var y = new GameObject("Yapi").transform;
        y.SetParent(p, false);
        level = Mathf.Clamp(level, 0, 5);
        target = Mathf.Clamp(target, level, 5);
        string up(string s) => s.ToUpper(new System.Globalization.CultureInfo("tr-TR"));
        if (string.IsNullOrEmpty(brand))
        {
            plotSigns[i].text = Loc.T("BOŞ ARSA");
            PlotGates[i].prompt = Loc.T("Boş arsa · fabrika kurmak için bak");
            return;
        }
        string name = brand.Length > 16 ? brand.Substring(0, 15) + "…" : brand;
        plotSigns[i].text = $"{up(name)}\n<size=70>" + (level > 0 ? string.Format(Loc.T("FABRİKA · SEVİYE {0}"), level) : Loc.T("FABRİKA YOK")) +
                            (target > level ? "\n" + string.Format(Loc.T("YAPIMDA: SEVİYE {0}"), target) : "") + "</size>";
        PlotGates[i].prompt = mine ? string.Format(Loc.T("Fabrikan: {0} · seviye {1}/5"), name, level) : string.Format(Loc.T("{0} fabrikası · seviye {1}/5"), name, level);
        var grass = Gfx.Lit(new Color(0.3f, 0.55f, 0.25f), 0.05f);
        var leaf = Gfx.Lit(new Color(0.2f, 0.45f, 0.22f), 0.1f);
        var bark = Gfx.Lit(new Color(0.35f, 0.24f, 0.15f), 0.1f);
        // Bahçe: kapıdan girişte çimen + seviyeye göre ağaç ve çiçek tarhı
        Gfx.Box("Bahce", y, new Vector3(0, 0.015f, 6.2f), new Vector3(17f, 0.01f, 5f), grass);
        Gfx.Box("Yol", y, new Vector3(0, 0.02f, 6.2f), new Vector3(2f, 0.01f, 5.2f), Gfx.Lit(new Color(0.7f, 0.66f, 0.6f), 0.1f));
        int trees = 2 + level * 2;
        for (int k = 0; k < trees; k++)
        {
            float tx = (k % 2 == 0 ? -1 : 1) * (2.2f + (k / 2) * 1.6f);
            Gfx.Prim(PrimitiveType.Cylinder, "Agac_Govde", y, new Vector3(tx, 0.6f, 7.4f), new Vector3(0.15f, 0.6f, 0.15f), bark, false);
            Gfx.Prim(PrimitiveType.Sphere, "Agac_Yaprak", y, new Vector3(tx, 1.6f, 7.4f), new Vector3(1.1f, 1.2f, 1.1f), leaf, false);
        }
        if (level > 0)
        {
            Gfx.Box("Cicek", y, new Vector3(0, 0.12f, 4.4f), new Vector3(1.6f + level * 1.2f, 0.2f, 0.6f), Gfx.Lit(new Color(0.85f, 0.3f, 0.45f), 0.2f));
            Hall(y, level, Gfx.Lit(mine ? new Color(0.92f, 0.78f, 0.45f) : new Color(0.78f, 0.8f, 0.84f), 0.3f), true);
        }
        if (target > level)
        {
            // Yapım: sıradaki seviyenin ölçüsünde iskele + vinç
            var scaf = Gfx.Lit(new Color(0.95f, 0.65f, 0.1f), 0.3f);
            Vector3 s = HallSize(target);
            Vector3 c = new Vector3(0, 0, -1.8f);
            for (int a = -1; a <= 1; a += 2)
                for (int b = -1; b <= 1; b += 2)
                    Gfx.Box("Iskele", y, c + new Vector3(a * s.x / 2f, s.y / 2f, b * s.z / 2f), new Vector3(0.12f, s.y, 0.12f), scaf, true);
            for (float hy = 1.2f; hy < s.y; hy += 1.4f)
            {
                Gfx.Box("Iskele_Kat", y, c + new Vector3(0, hy, -s.z / 2f), new Vector3(s.x, 0.08f, 0.5f), scaf);
                Gfx.Box("Iskele_Kat", y, c + new Vector3(0, hy, s.z / 2f), new Vector3(s.x, 0.08f, 0.5f), scaf);
            }
            Gfx.Box("Vinc_Kule", y, new Vector3(7.2f, 5f, -7.2f), new Vector3(0.5f, 10f, 0.5f), scaf, true);
            Gfx.Box("Vinc_Kol", y, new Vector3(3.8f, 9.8f, -7.2f), new Vector3(7.5f, 0.35f, 0.35f), scaf);
            Gfx.Box("Vinc_Ip", y, new Vector3(0.8f, 7.4f, -7.2f), new Vector3(0.04f, 4.6f, 0.04f), Gfx.Lit(Color.black, 0.1f));
            Gfx.Box("Vinc_Yuk", y, new Vector3(0.8f, 5f, -7.2f), new Vector3(1.2f, 0.4f, 0.6f), Gfx.Lit(new Color(0.5f, 0.5f, 0.55f), 0.3f));
        }
        if (mine)
            Gfx.Box("Bayrak", y, new Vector3(8.2f, 3.2f, 8.2f), new Vector3(0.9f, 0.55f, 0.04f), Gfx.Glow(Gold));
    }

    static Vector3 HallSize(int level) => new Vector3(6f + level * 2f, 3f + level * 0.8f, 4.5f + level * 1.4f);

    static void Hall(Transform y, int level, Material wall, bool solid)
    {
        Vector3 s = HallSize(level);
        Vector3 c = new Vector3(0, 0, -1.8f);
        Gfx.Box("Fabrika", y, c + new Vector3(0, s.y / 2f, 0), s, wall, solid);
        // Testere çatı (sanayi çatısı): seviye kadar diş
        var roof = Gfx.Lit(new Color(0.35f, 0.38f, 0.45f), 0.3f);
        for (int k = 0; k < level + 1; k++)
        {
            float zx = -s.x / 2f + (k + 0.5f) * s.x / (level + 1);
            var r = Gfx.Box("Cati_Disi", y, c + new Vector3(zx, s.y + 0.45f, 0), new Vector3(s.x / (level + 1) * 0.95f, 0.9f, s.z), roof);
            r.transform.localRotation = Quaternion.Euler(0, 0, 18f);
        }
        // Bacalar
        for (int k = 0; k < level; k++)
            Gfx.Prim(PrimitiveType.Cylinder, "Baca", y, c + new Vector3(-s.x / 2f + 0.8f + k * 1.2f, s.y + 1.6f, s.z / 2f - 0.8f), new Vector3(0.5f, 1.6f, 0.5f), Gfx.Lit(new Color(0.55f, 0.25f, 0.2f), 0.2f), false);
        // Kapı ve camlar (kuzey yüzü, bahçeye bakar)
        Gfx.Box("Kapi", y, c + new Vector3(0, 1.3f, s.z / 2f + 0.02f), new Vector3(2.4f, 2.6f, 0.05f), Gfx.Lit(new Color(0.2f, 0.22f, 0.26f), 0.4f));
        for (int k = 0; k < level + 1; k++)
            Gfx.Box("Cam", y, c + new Vector3(-s.x / 2f + 1f + k * (s.x - 2f) / Mathf.Max(1, level), s.y - 0.9f, s.z / 2f + 0.03f), new Vector3(0.9f, 0.7f, 0.03f), Gfx.Glow(new Color(1f, 0.9f, 0.6f) * 0.5f));
    }

    // ================================================================ ev mahallesi

    static void BuildNeighborhood(Transform root)
    {
        var t = new GameObject("Ev_Mahallesi").transform;
        t.SetParent(root, false);
        var walls = new[] { new Color(0.93f, 0.88f, 0.78f), new Color(0.85f, 0.9f, 0.93f), new Color(0.95f, 0.82f, 0.72f), new Color(0.86f, 0.92f, 0.8f) };
        var street = Gfx.Lit(new Color(0.62f, 0.58f, 0.52f), 0.15f);
        foreach (int side in new[] { 1, -1 })
        {
            float cx = side * 116f;
            Gfx.Box("Mahalle_Yol", t, new Vector3(cx, 0.004f, -66f), new Vector3(3f, 0.01f, 48f), street);
            for (int r = 0; r < 4; r++)
                Gfx.Box("Mahalle_Sokak", t, new Vector3(cx, 0.004f, -53.5f - r * 12f), new Vector3(46f, 0.01f, 2.5f), street);
            Gfx.Text("Mahalle_Yazi", t, new Vector3(side * 94f, 3f, -66f), Quaternion.Euler(0, side > 0 ? -90f : 90f, 0), Loc.T("EV MAHALLESİ"), 0.35f, Gold);
        }
        for (int i = 0; i < HouseCount; i++)
        {
            int side = i < 16 ? 1 : -1;
            int k = i % 16;
            var h = new GameObject("Ev_" + i).transform;
            h.SetParent(t, false);
            h.localPosition = new Vector3(side * (98f + (k % 4) * 12f), 0, -48f - (k / 4) * 12f);
            Houses[i] = h;
            var wall = Gfx.Lit(walls[i % walls.Length], 0.15f);
            Gfx.Box("Govde", h, new Vector3(0, 1.6f, 0), new Vector3(7f, 3.2f, 6f), wall, true);
            var roof = Gfx.Box("Cati", h, new Vector3(0, 3.55f, 0), new Vector3(7.6f, 0.7f, 6.6f), Gfx.Lit(new Color(0.65f, 0.22f, 0.16f), 0.2f));
            houseRoofs[i] = roof.GetComponent<Renderer>();
            Gfx.Box("Cati_Ust", h, new Vector3(0, 4.15f, 0), new Vector3(5.2f, 0.5f, 4.4f), roof.GetComponent<Renderer>().sharedMaterial);
            // Kapı güneye (sokağa) bakar
            Gfx.Box("Kapi", h, new Vector3(0, 1.1f, -3.02f), new Vector3(1.2f, 2.2f, 0.05f), Gfx.Lit(new Color(0.35f, 0.22f, 0.12f), 0.3f));
            Gfx.Box("Basamak", h, new Vector3(0, 0.08f, -3.5f), new Vector3(1.8f, 0.16f, 0.9f), Gfx.Lit(new Color(0.6f, 0.6f, 0.6f), 0.2f), true);
            foreach (int s in new[] { -1, 1 })
                Gfx.Box("Pencere", h, new Vector3(s * 2.2f, 1.8f, -3.02f), new Vector3(1.2f, 1.0f, 0.04f), Gfx.Glow(new Color(1f, 0.92f, 0.7f) * 0.35f));
            Gfx.Box("Levha", h, new Vector3(0, 2.75f, -3.06f), new Vector3(3.4f, 0.55f, 0.04f), Gfx.Lit(Panel, 0.85f));
            houseSigns[i] = Gfx.Text("Levha_Yazi", h, new Vector3(0, 2.75f, -3.1f), Quaternion.identity, Loc.T("SATILIK"), 0.15f, Gold);
            var g = new GameObject("Kapi_Nokta");
            g.transform.SetParent(h, false);
            g.transform.localPosition = new Vector3(0, 0, -3.6f);
            g.transform.localRotation = Quaternion.LookRotation(Vector3.forward);
            HouseDoors[i] = Interactable.Make(g, Interactable.Kind.House, new Vector3(0, 0, -0.6f), Loc.T("Ev · emlak pazarı"), Loc.T("KAPI"), 2.4f);
            HouseDoors[i].arg = i;
        }
    }

    /// <summary>Evin tabelası/çatısı: sahibi varsa adı, satılıksa fiyatı; kendi evin altın çatılı.</summary>
    public static void SetHouse(int i, bool exists, string name, string owner, bool sale, double price, bool mine)
    {
        if (i < 0 || i >= HouseCount || Houses[i] == null) return;
        string n = name.Length > 18 ? name.Substring(0, 17) + "…" : name;
        if (!exists) { houseSigns[i].text = Loc.T("ARSA · yakında yeni ev"); HouseDoors[i].prompt = Loc.T("Yakında yeni evler"); return; }
        if (mine) houseSigns[i].text = string.Format(Loc.T("SENİN EVİN\n<size=70>{0}</size>"), n);
        else if (sale) houseSigns[i].text = string.Format(Loc.T("SATILIK · {0}\n<size=70>{1}</size>"), Fmt.Mls(price), n);
        else if (!string.IsNullOrEmpty(owner)) houseSigns[i].text = string.Format(Loc.T("{0} EVİ\n<size=70>{1}</size>"), owner.ToUpper(new System.Globalization.CultureInfo("tr-TR")), n);
        else houseSigns[i].text = string.Format(Loc.T("BOŞ EV\n<size=70>{0}</size>"), n);
        HouseDoors[i].prompt = mine ? Loc.T("Evine gir") : sale ? string.Format(Loc.T("Satılık ev: {0}"), n) : !string.IsNullOrEmpty(owner) ? string.Format(Loc.T("{0} adlı oyuncunun evi"), owner) : Loc.T("Boş ev · emlak");
        if (houseRoofs[i] != null)
            houseRoofs[i].sharedMaterial = Gfx.Lit(mine ? Gold : sale ? new Color(0.2f, 0.45f, 0.7f) : new Color(0.65f, 0.22f, 0.16f), 0.2f);
    }
}
