using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Meydanın güneyindeki şehir: doğu-batı caddesi, dolaşan otobüs, duraklar ve yanlarındaki büfeler (aylık bilet + yemek),
/// karşı kaldırımda İş Bulma Merkezi, Emlak Ofisi, Araba Galerisi, Müzayede Salonu &amp; Galeri ve markaların dükkânları.
/// Bütün işlemler Müteşebbis sunucusundaki gerçek uçlarla yapılır (SalonDirector.World).
/// </summary>
public static partial class City
{
    public const float AvenueZ = -100f;          // cadde ortası
    const float RoadHalf = 5f;                   // cadde yarı genişliği
    const float WalkW = 3.6f;                    // kaldırım genişliği
    public static float NorthWalkZ => AvenueZ + RoadHalf + WalkW / 2f;
    static float SouthFrontZ => AvenueZ - RoadHalf - WalkW;   // binaların ön yüzü
    public const float HalfLen = 82f;

    public struct Stop { public string name; public float x; }
    public static readonly Stop[] Stops =
    {
        new Stop { name = "Evler · İş Bulma Merkezi", x = -46f },
        new Stop { name = "Borsa Meydanı · Galeri · Müzayede", x = -2f },
        new Stop { name = "MTBS Bankası · Çarşı", x = 30f },
        new Stop { name = "Çarşı sonu · Dükkânlar", x = 64f },
    };
    public static Vector3 StopPoint(int i) => new Vector3(Stops[i].x - 1.8f, 0, NorthWalkZ);

    public const int ShopCount = 20;              // caddede karşılıklı 10 + arkadaki adada 10
    public static readonly Transform[] ShopRoots = new Transform[ShopCount];
    public static readonly int[] ShopCap = new int[ShopCount];
    public static readonly TextMesh[] ShopSigns = new TextMesh[ShopCount];
    public static readonly long[] ShopIds = new long[ShopCount];
    public static readonly string[] ShopNames = new string[ShopCount];
    public static readonly List<TextMesh> ArtLabels = new List<TextMesh>();

    static readonly Color Gold = new Color(1f, 0.80f, 0.30f);
    static readonly Color Panel = new Color(0.03f, 0.04f, 0.06f);

    public static void Build(Transform root)
    {
        var t = new GameObject("Sehir").transform;
        t.SetParent(root, false);
        BuildStreet(t);
        for (int i = 0; i < Stops.Length; i++) BuildStop(t, i);

        var bus = new GameObject("Otobus").AddComponent<Bus>();
        bus.transform.SetParent(t, false);

        BuildJobCenter(t, -62f);
        BuildEstate(t, -38f);
        BuildCarDealer(t, -14f);
        BuildAuction(t, 14f);
        BuildDistricts(t);   // çarşı (20 dükkân), turizm ofisi, fabrika bölgesi, ev mahallesi
        BuildRing(t);
    }

    // ================================================================ cadde

    static void BuildStreet(Transform t)
    {
        var asphalt = Gfx.Lit(new Color(0.16f, 0.17f, 0.19f), 0.25f);
        var walk = Gfx.Lit(new Color(0.66f, 0.63f, 0.58f), 0.12f);
        var curb = Gfx.Lit(new Color(0.42f, 0.41f, 0.40f), 0.1f);
        var line = Gfx.Lit(new Color(0.95f, 0.85f, 0.35f), 0.1f);
        float L = HalfLen * 2f;
        Gfx.Box("Cadde", t, new Vector3(0, 0.005f, AvenueZ), new Vector3(L, 0.01f, RoadHalf * 2f), asphalt);
        for (float x = -HalfLen + 2f; x < HalfLen; x += 6f)
            Gfx.Box("Serit", t, new Vector3(x, 0.012f, AvenueZ), new Vector3(3f, 0.005f, 0.18f), line);
        foreach (int s in new[] { -1, 1 })
        {
            float z = AvenueZ + s * (RoadHalf + WalkW / 2f);
            Gfx.Box("Kaldirim", t, new Vector3(0, 0.07f, z), new Vector3(L, 0.14f, WalkW), walk, true);   // çarpışmalı: karakter üstüne basar
            Gfx.Box("Bordur", t, new Vector3(0, 0.08f, AvenueZ + s * (RoadHalf + 0.1f)), new Vector3(L, 0.16f, 0.22f), curb, true);
        }
        // Meydandan caddeye taş yol
        float z0 = SeljukBuilding.CrossZ - 3f, z1 = AvenueZ + RoadHalf + WalkW;
        Gfx.Box("Yol_Cadde", t, new Vector3(0, 0.004f, (z0 + z1) / 2f), new Vector3(3f, 0.01f, z0 - z1), Gfx.Lit(new Color(0.62f, 0.58f, 0.52f), 0.15f));
        // Yaya geçidi
        for (int i = -4; i <= 4; i++)
            Gfx.Box("Gecit", t, new Vector3(i * 0.7f, 0.013f, AvenueZ), new Vector3(0.4f, 0.005f, RoadHalf * 2f - 0.6f), Gfx.Lit(Color.white, 0.1f));
        // Sokak lambaları ve ağaçlar
        var pole = Gfx.Lit(new Color(0.15f, 0.16f, 0.2f), 0.6f);
        var leaf = Gfx.Lit(new Color(0.20f, 0.45f, 0.22f), 0.1f);
        var bark = Gfx.Lit(new Color(0.35f, 0.24f, 0.15f), 0.1f);
        for (float x = -HalfLen + 6f; x < HalfLen; x += 16f)
            foreach (int s in new[] { -1, 1 })
            {
                float z = AvenueZ + s * (RoadHalf + 0.6f);
                if (s > 0 && NearStop(x, 6f)) continue;
                Gfx.Prim(PrimitiveType.Cylinder, "Lamba_Direk", t, new Vector3(x, 2.2f, z), new Vector3(0.16f, 2.2f, 0.16f), pole, true);
                Gfx.Prim(PrimitiveType.Sphere, "Lamba", t, new Vector3(x, 4.5f, z), Vector3.one * 0.5f, Gfx.Glow(new Color(1f, 0.92f, 0.7f)), false);
                float tx = x + 8f;
                if (s > 0 && NearStop(tx, 7f)) continue;
                Gfx.Prim(PrimitiveType.Cylinder, "Agac_Govde", t, new Vector3(tx, 1.2f, z), new Vector3(0.3f, 1.2f, 0.3f), bark, true);
                Gfx.Prim(PrimitiveType.Sphere, "Agac_Yaprak", t, new Vector3(tx, 3.2f, z), new Vector3(2.4f, 2.2f, 2.4f), leaf, false);
            }
    }

    static bool NearStop(float x, float d)
    {
        foreach (var s in Stops) if (Mathf.Abs(s.x - x) < d) return true;
        return false;
    }

    // ================================================================ durak + büfe

    static void BuildStop(Transform root, int i)
    {
        var st = Stops[i];
        var t = new GameObject("Durak_" + i).transform;
        t.SetParent(root, false);
        t.position = new Vector3(st.x, 0.14f, NorthWalkZ);
        var frame = Gfx.Lit(new Color(0.12f, 0.35f, 0.55f), 0.5f);
        var glass = Gfx.Glow(new Color(0.55f, 0.75f, 0.85f) * 0.25f);
        // Sundurma: arka cam, çatı, iki direk, bank
        Gfx.Box("Durak_Cati", t, new Vector3(0, 2.7f, 0.4f), new Vector3(4.6f, 0.12f, 1.8f), frame);
        Gfx.Box("Durak_Arka", t, new Vector3(0, 1.4f, 1.2f), new Vector3(4.4f, 2.4f, 0.05f), glass, true);
        foreach (int s in new[] { -1, 1 })
            Gfx.Box("Durak_Direk", t, new Vector3(s * 2.2f, 1.35f, 1.2f), new Vector3(0.1f, 2.7f, 0.1f), frame);
        Gfx.Box("Durak_Bank", t, new Vector3(0, 0.45f, 0.85f), new Vector3(3f, 0.08f, 0.45f), Gfx.Lit(new Color(0.45f, 0.3f, 0.18f), 0.3f), true);
        // Durak tabelası (caddeden okunur: cadde güneyde, okuyan kuzeye bakar)
        Gfx.Prim(PrimitiveType.Cylinder, "Tabela_Direk", t, new Vector3(-2.8f, 1.5f, -0.6f), new Vector3(0.08f, 1.5f, 0.08f), frame, false);
        Gfx.Box("Tabela", t, new Vector3(-2.8f, 3.1f, -0.6f), new Vector3(0.9f, 0.9f, 0.06f), Gfx.Lit(new Color(0.95f, 0.75f, 0.1f), 0.3f));
        Gfx.Text("Tabela_H", t, new Vector3(-2.8f, 3.1f, -0.64f), Quaternion.identity, "<b>H</b>", 0.6f, new Color(0.1f, 0.25f, 0.1f));
        Gfx.Text("Tabela_H2", t, new Vector3(-2.8f, 3.1f, -0.56f), Quaternion.Euler(0, 180f, 0), "<b>H</b>", 0.6f, new Color(0.1f, 0.25f, 0.1f));
        Gfx.Box("Isim_Pano", t, new Vector3(0, 3.1f, 0.4f), new Vector3(4.4f, 0.5f, 0.05f), Gfx.Lit(Panel, 0.8f));
        Gfx.Text("Isim", t, new Vector3(0, 3.1f, 0.36f), Quaternion.identity, Loc.T("DURAK · ") + st.name, 0.18f, Gold);
        Gfx.Text("Isim2", t, new Vector3(0, 3.1f, 0.44f), Quaternion.Euler(0, 180f, 0), Loc.T("DURAK · ") + st.name, 0.18f, Gold);

        var stopGo = new GameObject("Durak_Nokta");
        stopGo.transform.SetParent(t, false);
        stopGo.transform.localPosition = new Vector3(0, 0, 0.3f);
        stopGo.transform.localRotation = Quaternion.LookRotation(Vector3.back);
        Interactable.Make(stopGo, Interactable.Kind.BusStop, new Vector3(0, 0, 0.5f), Loc.T("Otobüse bin · ") + st.name, Loc.T("BİN"), 2.6f).arg = i;

        // Büfe (durağın doğusunda): küçük kulübe, tezgâh, görevli
        var b = new GameObject("Bufe").transform;
        b.SetParent(t, false);
        b.localPosition = new Vector3(5.2f, 0, 0.6f);
        var red = Gfx.Lit(new Color(0.75f, 0.18f, 0.15f), 0.3f);
        var white = Gfx.Lit(new Color(0.95f, 0.94f, 0.9f), 0.2f);
        Gfx.Box("Bufe_Arka", b, new Vector3(0, 1.3f, 1.4f), new Vector3(2.6f, 2.6f, 0.12f), white, true);
        foreach (int s in new[] { -1, 1 })
            Gfx.Box("Bufe_Yan", b, new Vector3(s * 1.3f, 1.3f, 0.6f), new Vector3(0.12f, 2.6f, 1.7f), white, true);
        Gfx.Box("Bufe_Alt", b, new Vector3(0, 0.45f, -0.2f), new Vector3(2.6f, 0.9f, 0.12f), white, true);
        Gfx.Box("Bufe_Tezgah", b, new Vector3(0, 1.0f, -0.3f), new Vector3(2.6f, 0.1f, 0.6f), red);
        Gfx.Box("Bufe_Cati", b, new Vector3(0, 2.75f, 0.2f), new Vector3(3.0f, 0.3f, 2.6f), red);
        Gfx.Text("Bufe_Yazi", b, new Vector3(0, 2.75f, -1.12f), Quaternion.identity, Loc.T("BÜFE · bilet · yemek"), 0.2f, Color.white);
        var clerk = Person(b, new Vector3(0, 0, 0.55f), Quaternion.LookRotation(Vector3.back), i % 2 == 0, 3, Loc.T("Bilet, yemek? Buyur!"));
        var desk = new GameObject("Bufe_Nokta");
        desk.transform.SetParent(b, false);
        desk.transform.localPosition = new Vector3(0, 0, -0.3f);
        desk.transform.localRotation = Quaternion.LookRotation(Vector3.back);
        Interactable.Make(desk, Interactable.Kind.Buffet, new Vector3(0, 0, 0.9f), Loc.T("Büfe: aylık otobüs bileti ve yemek"), Loc.T("BÜFE"), 2.2f).arg = i;
        clerk.name = "Bufeci";
    }

    // ================================================================ yardımcılar

    /// <summary>Kuzeye (caddeye) bakan dikdörtgen bina: yerel +z ön yüz, ortada kapı. Kökü döndürür.</summary>
    static Transform Building(Transform root, string name, float x, float w, float d, float h, Color wallColor, Color floorColor, string title, string sub, float frontZ = float.NaN, bool facesSouth = false)
    {
        var t = new GameObject(name).transform;
        t.SetParent(root, false);
        if (float.IsNaN(frontZ)) frontZ = SouthFrontZ;
        t.position = new Vector3(x, 0, facesSouth ? frontZ + d / 2f + 0.3f : frontZ - d / 2f - 0.3f);
        t.rotation = facesSouth ? Quaternion.identity : Quaternion.Euler(0, 180f, 0); // yerel -z caddeye bakar: kapı ve tabela orada
        var wall = Gfx.Lit(wallColor, 0.15f);
        float th = 0.35f, doorW = 3.2f, doorH = 3.4f;
        Gfx.Box("Zemin", t, new Vector3(0, 0.02f, 0), new Vector3(w, 0.04f, d), Gfx.Lit(floorColor, 0.5f), true);
        Gfx.Box("Tavan", t, new Vector3(0, h + th / 2f, 0), new Vector3(w + th * 2f, th, d + th * 2f), Gfx.Lit(wallColor * 0.85f, 0.1f), true);
        Gfx.Box("Arka", t, new Vector3(0, h / 2f, d / 2f + th / 2f), new Vector3(w + th * 2f, h, th), wall, true);
        foreach (int s in new[] { -1, 1 })
            Gfx.Box("Yan", t, new Vector3(s * (w / 2f + th / 2f), h / 2f, 0), new Vector3(th, h, d), wall, true);
        float side = (w - doorW) / 2f, fz = -d / 2f - th / 2f;
        foreach (int s in new[] { -1, 1 })
            Gfx.Box("On", t, new Vector3(s * (doorW / 2f + side / 2f), h / 2f, fz), new Vector3(side, h, th), wall, true);
        Gfx.Box("Lento", t, new Vector3(0, doorH + (h - doorH) / 2f, fz), new Vector3(doorW, h - doorH, th), wall, true);
        // Vitrin camları
        foreach (int s in new[] { -1, 1 })
            Gfx.Box("Vitrin", t, new Vector3(s * (doorW / 2f + side / 2f), 1.9f, fz - th / 2f - 0.01f), new Vector3(side * 0.7f, 2f, 0.03f), Gfx.Glow(new Color(1f, 0.9f, 0.7f) * 0.45f));
        // Tabela (caddeden okunur: okuyan güneye, yani yerel +z'ye bakar → metin dönüşü yerel identity)
        float sy = Mathf.Min(h - 0.6f, doorH + 1.1f);
        Gfx.Box("Tabela", t, new Vector3(0, sy, fz - th / 2f - 0.05f), new Vector3(Mathf.Min(w - 1f, 12f), 1.3f, 0.08f), Gfx.Lit(Panel, 0.85f));
        Gfx.Text("Tabela_Yazi", t, new Vector3(0, sy + 0.15f, fz - th / 2f - 0.1f), Quaternion.identity, title, 0.5f, Gold);
        if (!string.IsNullOrEmpty(sub))
            Gfx.Text("Tabela_Alt", t, new Vector3(0, sy - 0.38f, fz - th / 2f - 0.1f), Quaternion.identity, sub, 0.2f, Color.white);
        Light(t, new Vector3(0, h - 0.8f, 0), Mathf.Max(w, d) * 0.9f, 1.25f);
        return t;
    }

    static void Light(Transform t, Vector3 local, float range, float intensity)
    {
        var lg = new GameObject("Lamba");
        lg.transform.SetParent(t, false);
        lg.transform.localPosition = local;
        var l = lg.AddComponent<Light>();
        l.type = LightType.Point;
        l.range = range;
        l.intensity = intensity;
        l.color = new Color(1f, 0.94f, 0.84f);
    }

    /// <summary>Görevli/yaşayan karakter (yakına gelince konuşma balonu).</summary>
    public static GameObject Person(Transform parent, Vector3 local, Quaternion rot, bool female, int idleState, string says, int model = -1)
    {
        var g = new GameObject("Kisi");
        g.transform.SetParent(parent, false);
        g.transform.localPosition = local;
        g.transform.localRotation = rot;
        var lc = g.AddComponent<LazyChar>();
        lc.model = model >= 0 ? model : (female ? 0 : 1);
        lc.look = new Look { female = female, skin = 1 + Mathf.Abs(says.Length) % 3, hairStyle = 1, hairColor = 1 + says.Length % 2, uniform = model < 0 };
        lc.idleState = idleState;
        if (!string.IsNullOrEmpty(says))
        {
            var bubble = Gfx.Text("Soz", g.transform, new Vector3(0, 2.2f, 0), Quaternion.identity, says, 0.2f, Gfx.Hex("#FFD54A"));
            bubble.gameObject.AddComponent<Billboard>();
            bubble.gameObject.SetActive(false);
            g.AddComponent<Greeter>().bubble = bubble;
        }
        return g;
    }

    /// <summary>Tezgâh + arkasında görevli + önünde kullanılabilir nokta (yerel koordinatta, kapıya bakan).</summary>
    static void Desk(Transform t, Vector3 local, Interactable.Kind kind, string prompt, string button, bool female, string says, int arg = 0)
    {
        var navy = Gfx.Lit(new Color(0.08f, 0.14f, 0.3f), 0.4f);
        Gfx.Box("Tezgah", t, local + new Vector3(0, 0.55f, 0), new Vector3(3f, 1.1f, 0.8f), navy, true);
        Gfx.Box("Tezgah_Ust", t, local + new Vector3(0, 1.13f, 0), new Vector3(3.1f, 0.06f, 0.9f), Gfx.Lit(new Color(0.88f, 0.87f, 0.84f), 0.6f));
        // Kapı yerel -z'de: görevli tezgâhın arkasında (+z), kapıya (-z) bakar
        Person(t, local + new Vector3(0, 0, 0.9f), Quaternion.LookRotation(Vector3.back), female, 3, says);
        var p = new GameObject("Tezgah_Nokta");
        p.transform.SetParent(t, false);
        p.transform.localPosition = local;
        p.transform.localRotation = Quaternion.LookRotation(Vector3.back);
        Interactable.Make(p, kind, new Vector3(0, 0, 1.2f), prompt, button, 2.4f).arg = arg;
    }

    // ================================================================ binalar
    // Building() kökü 180° döndürür: yerel -z kapı (kuzey, cadde), yerel +z arka duvar.

    static void BuildJobCenter(Transform root, float x)
    {
        var t = Building(root, "Is_Bulma_Merkezi", x, 16f, 16f, 5f, new Color(0.80f, 0.84f, 0.88f), new Color(0.35f, 0.38f, 0.42f),
            Loc.T("İŞ KURUMU"), Loc.T("iş ilanları · marka kurma · kariyer"));
        Desk(t, new Vector3(-3.5f, 0, 3.5f), Interactable.Kind.JobCenter, Loc.T("İş ilanlarına bak, başvur"), Loc.T("İLAN"), true, Loc.T("Hoş geldin! İş mi arıyorsun?"));
        Desk(t, new Vector3(3.5f, 0, 3.5f), Interactable.Kind.Brand, Loc.T("Marka danışmanı: markanı kur, dükkân, sermaye, fabrika"), Loc.T("MARKA"), false, Loc.T("Kendi markanı kurmaya ne dersin?"));
        // İlan panosu (arka duvar)
        Gfx.Box("Ilan_Panosu", t, new Vector3(0, 2.6f, 7.8f), new Vector3(8f, 2.2f, 0.08f), Gfx.Lit(new Color(0.55f, 0.4f, 0.25f), 0.2f));
        var rnd = new System.Random(7);
        for (int i = 0; i < 14; i++)
            Gfx.Box("Ilan", t, new Vector3(-3.4f + (i % 7) * 1.13f, 2.1f + (i / 7) * 1.0f, 7.74f), new Vector3(0.8f, 0.7f, 0.02f),
                Gfx.Lit(new Color(0.9f + (float)rnd.NextDouble() * 0.1f, 0.9f, 0.75f + (float)rnd.NextDouble() * 0.2f), 0.1f));
        Gfx.Text("Pano_Yazi", t, new Vector3(0, 3.95f, 7.72f), Quaternion.identity, Loc.T("GÜNCEL İLANLAR"), 0.3f, Gold);
        // Bekleme sandalyeleri
        for (int i = -2; i <= 2; i++)
            Gfx.Box("Bekleme", t, new Vector3(i * 1.2f, 0.25f, -4f), new Vector3(0.6f, 0.5f, 0.6f), Gfx.Lit(new Color(0.2f, 0.4f, 0.6f), 0.3f), true);
    }

    static void BuildEstate(Transform root, float x)
    {
        var t = Building(root, "Emlak_Ofisi", x, 14f, 14f, 4.5f, new Color(0.93f, 0.88f, 0.78f), new Color(0.48f, 0.34f, 0.22f),
            Loc.T("EMLAK OFİSİ"), Loc.T("satılık · kiralık konut"));
        Desk(t, new Vector3(0, 0, 3.2f), Interactable.Kind.Estate, Loc.T("Emlakçı: ev al, sat ya da kiralık konuta taşın"), Loc.T("EMLAK"), true, Loc.T("Hayalindeki ev burada!"));
        // Duvarda ev maketleri / ilan resimleri
        var roofs = new[] { new Color(0.7f, 0.2f, 0.15f), new Color(0.2f, 0.35f, 0.6f), new Color(0.3f, 0.5f, 0.25f) };
        for (int i = 0; i < 3; i++)
        {
            float lx = -4f + i * 4f;
            Gfx.Box("Maket_Kaide", t, new Vector3(lx, 0.45f, -3.2f), new Vector3(1.6f, 0.9f, 1.2f), Gfx.Lit(new Color(0.25f, 0.25f, 0.28f), 0.4f), true);
            Gfx.Box("Maket_Ev", t, new Vector3(lx, 1.2f, -3.2f), new Vector3(1.0f, 0.6f, 0.8f), Gfx.Lit(new Color(0.95f, 0.92f, 0.85f), 0.2f));
            var r = Gfx.Box("Maket_Cati", t, new Vector3(lx, 1.62f, -3.2f), new Vector3(1.15f, 0.12f, 0.95f), Gfx.Lit(roofs[i], 0.2f));
            r.transform.localRotation = Quaternion.Euler(0, 0, 0);
            Gfx.Box("Ilan_Resim", t, new Vector3(lx, 2.6f, 6.8f), new Vector3(2.4f, 1.6f, 0.05f), Gfx.Lit(roofs[i] * 0.8f + Color.white * 0.2f, 0.1f));
        }
    }

    static void BuildCarDealer(Transform root, float x)
    {
        var t = Building(root, "Araba_Galerisi", x, 20f, 18f, 5.5f, new Color(0.25f, 0.27f, 0.32f), new Color(0.75f, 0.76f, 0.78f),
            Loc.T("ARABA GALERİSİ"), Loc.T("sıfır · ikinci el · ulaşım"));
        Desk(t, new Vector3(6f, 0, 5.5f), Interactable.Kind.CarDealer, Loc.T("Satış danışmanı: araba al ya da sat"), Loc.T("GALERİ"), false, Loc.T("Test sürüşü ister misin?"));
        var colors = new[] { new Color(0.75f, 0.1f, 0.1f), new Color(0.1f, 0.25f, 0.6f), new Color(0.9f, 0.9f, 0.92f), new Color(0.1f, 0.1f, 0.12f) };
        var podium = Gfx.Lit(new Color(0.15f, 0.15f, 0.17f), 0.8f);
        var ring = Gfx.Glow(Gold * 0.7f);
        for (int i = 0; i < 4; i++)
        {
            var c = new GameObject("Araba").transform;
            c.SetParent(t, false);
            c.localPosition = new Vector3(-6f + (i % 2) * 7f, 0, -3.5f + (i / 2) * 6f);
            c.localRotation = Quaternion.Euler(0, 30f + i * 25f, 0);
            Gfx.Prim(PrimitiveType.Cylinder, "Podyum", c, new Vector3(0, 0.05f, 0), new Vector3(5.4f, 0.05f, 5.4f), podium, false);
            Gfx.Prim(PrimitiveType.Cylinder, "Podyum_Isik", c, new Vector3(0, 0.03f, 0), new Vector3(5.6f, 0.03f, 5.6f), ring, false);
            // Kenney Car Kit (CC0) modeli; bulunamazsa eski kutu araba
            var m = i < CarDrive.Models.Length ? CarDrive.Spawn(CarDrive.Models[i].id, c, c.TransformPoint(0, 0.1f, 0), c.rotation) : null;
            if (m != null) CarDrive.AddBody(m);
            else { Car(c, colors[i]); continue; }
            var p = new GameObject("Surus_Nokta");
            p.transform.SetParent(c, false);
            p.transform.localPosition = new Vector3(1.7f, 0, 0.3f);
            p.transform.localRotation = Quaternion.LookRotation(Vector3.left);
            Interactable.Make(p, Interactable.Kind.TestDrive, Vector3.zero,
                string.Format(Loc.T("Test sürüşü: {0}"), Loc.T(CarDrive.Models[i].name)), Loc.T("SÜR"), 2.4f).arg = i;
        }
    }

    // ================================================================ test sürüşü: çevre yolu + orman

    /// <summary>Test sürüşünün başladığı yer: galerinin önü, caddenin doğuya giden (güney) şeridi.</summary>
    public static Vector3 DriveStart => new Vector3(-14f, 0.02f, AvenueZ - 2.5f);
    /// <summary>Sürüş bitince oyuncunun döndüğü yer: galeri kapısının önündeki kaldırım.</summary>
    public static Vector3 DriveReturn => new Vector3(-14f, 0.15f, SouthFrontZ + 1.4f);

    public const float RingE = 118f;              // çevre yolunun doğu/batı ekseni (±)
    public const float RingS = -185f;             // güney ekseni
    const float RingR = 24f;                      // köşe yarıçapı
    public const float WorldHalfW = 140f;         // dünyanın doğu/batı sınırı (±)
    public const float WorldS = -208f;            // güney sınırı

    /// <summary>Caddenin doğu ucundan başlayıp ormanı dolaşan, batı ucundan caddeye dönen yolun orta çizgisi.</summary>
    static List<Vector3> RingPath()
    {
        var pts = new List<Vector3>();
        void Line(Vector3 a, Vector3 b) { int n = Mathf.Max(1, Mathf.CeilToInt((b - a).magnitude / 2f)); for (int i = 0; i < n; i++) pts.Add(Vector3.Lerp(a, b, i / (float)n)); }
        void Arc(Vector3 c, float a0, float a1) { for (int i = 0; i < 16; i++) { float a = Mathf.Lerp(a0, a1, i / 16f) * Mathf.Deg2Rad; pts.Add(c + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * RingR); } }
        float E = RingE, S = RingS, R = RingR, Z = AvenueZ;
        Line(new Vector3(HalfLen - 1f, 0, Z), new Vector3(E - R, 0, Z));
        Arc(new Vector3(E - R, 0, Z - R), 90f, 0f);
        Line(new Vector3(E, 0, Z - R), new Vector3(E, 0, S + R));
        Arc(new Vector3(E - R, 0, S + R), 0f, -90f);
        Line(new Vector3(E - R, 0, S), new Vector3(-E + R, 0, S));
        Arc(new Vector3(-E + R, 0, S + R), -90f, -180f);
        Line(new Vector3(-E, 0, S + R), new Vector3(-E, 0, Z - R));
        Arc(new Vector3(-E + R, 0, Z - R), 180f, 90f);
        Line(new Vector3(-E + R, 0, Z), new Vector3(-HalfLen + 1f, 0, Z));
        pts.Add(new Vector3(-HalfLen + 1f, 0, Z));
        return pts;
    }

    /// <summary>Yolun orta çizgisi boyunca şerit (ribbon) ağı.</summary>
    static void Ribbon(string name, Transform t, List<Vector3> pts, float half, float y, Material mat, float dash = 0f)
    {
        var v = new List<Vector3>();
        var tri = new List<int>();
        var nrm = new List<Vector3>();
        float run = 0f;
        for (int i = 0; i < pts.Count; i++)
        {
            Vector3 d = (pts[Mathf.Min(i + 1, pts.Count - 1)] - pts[Mathf.Max(i - 1, 0)]).normalized;
            Vector3 side = Vector3.Cross(Vector3.up, d) * half;
            if (i > 0) run += (pts[i] - pts[i - 1]).magnitude;
            if (dash > 0f)
            {
                // kesik orta çizgi: her parçayı ayrı dörtgen olarak ekle
                if (i == pts.Count - 1 || Mathf.Repeat(run, dash * 2f) >= dash) continue;
                Vector3 n = pts[i + 1];
                int b0 = v.Count;
                Vector3 s2 = Vector3.Cross(Vector3.up, (n - pts[i]).normalized) * half;
                v.Add(pts[i] - side + Vector3.up * y); v.Add(pts[i] + side + Vector3.up * y);
                v.Add(n - s2 + Vector3.up * y); v.Add(n + s2 + Vector3.up * y);
                for (int k = 0; k < 4; k++) nrm.Add(Vector3.up);
                tri.AddRange(new[] { b0, b0 + 2, b0 + 1, b0 + 1, b0 + 2, b0 + 3 });
                continue;
            }
            v.Add(pts[i] - side + Vector3.up * y);
            v.Add(pts[i] + side + Vector3.up * y);
            nrm.Add(Vector3.up); nrm.Add(Vector3.up);
            if (i > 0) { int b = v.Count - 4; tri.AddRange(new[] { b, b + 2, b + 1, b + 1, b + 2, b + 3 }); }
        }
        var mesh = new Mesh { name = name };
        mesh.SetVertices(v);
        mesh.SetNormals(nrm);
        mesh.SetTriangles(tri, 0);
        mesh.RecalculateBounds();
        var g = new GameObject(name);
        g.transform.SetParent(t, false);
        g.AddComponent<MeshFilter>().sharedMesh = mesh;
        var r = g.AddComponent<MeshRenderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    /// <summary>Caddenin iki ucunu birleştiren çevre yolu, çimen zemin ve Kenney Nature Kit (CC0) ormanı.</summary>
    public static void BuildRing(Transform root)
    {
        var t = new GameObject("Cevre_Yolu").transform;
        t.SetParent(root, false);
        var pts = RingPath();
        // Çimen: meydanın altından dünyanın sınırına (meydan zemini üstte kalır)
        float zN = SeljukBuilding.ZF, zS = WorldS - 6f;
        Gfx.Box("Cimen", t, new Vector3(0, -0.52f, (zN + zS) / 2f), new Vector3(WorldHalfW * 2f + 12f, 1f, zN - zS), Gfx.Lit(new Color(0.28f, 0.42f, 0.20f), 0.05f), true);
        Ribbon("Yol_Kenar", t, pts, 5.6f, 0.003f, Gfx.Lit(new Color(0.55f, 0.53f, 0.50f), 0.1f));
        Ribbon("Yol", t, pts, 5f, 0.006f, Gfx.Lit(new Color(0.16f, 0.17f, 0.19f), 0.25f));
        Ribbon("Yol_Serit", t, pts, 0.09f, 0.011f, Gfx.Lit(new Color(0.95f, 0.85f, 0.35f), 0.1f), 3f);
        // Görünmez dünya sınırları (oyuncu ve araba ormanın dışına taşmasın)
        Wall(t, new Vector3(-WorldHalfW, 5f, (zN + WorldS) / 2f), new Vector3(1f, 10f, zN - WorldS + 2f));
        Wall(t, new Vector3(WorldHalfW, 5f, (zN + WorldS) / 2f), new Vector3(1f, 10f, zN - WorldS + 2f));
        Wall(t, new Vector3(0, 5f, WorldS), new Vector3(WorldHalfW * 2f, 10f, 1f));
        float hw = SalonBuilder.HalfW + 0.5f;
        Wall(t, new Vector3(-(hw + WorldHalfW) / 2f, 5f, zN + 0.5f), new Vector3(WorldHalfW - hw, 10f, 1f));
        Wall(t, new Vector3((hw + WorldHalfW) / 2f, 5f, zN + 0.5f), new Vector3(WorldHalfW - hw, 10f, 1f));
        Forest(t, pts);
    }

    static void Wall(Transform t, Vector3 center, Vector3 size)
    {
        var g = new GameObject("Sinir");
        g.transform.SetParent(t, false);
        g.transform.localPosition = center;
        g.AddComponent<BoxCollider>().size = size;
    }

    static readonly (string id, float h0, float h1, float w, bool trunk)[] Flora =
    {
        ("tree_pineDefaultA", 7f, 11f, 3f, true), ("tree_pineDefaultB", 7f, 11f, 3f, true), ("tree_pineRoundA", 6f, 9f, 3f, true),
        ("tree_pineRoundC", 6f, 9f, 3f, true), ("tree_pineTallA", 9f, 13f, 3f, true), ("tree_oak", 6f, 9f, 2f, true),
        ("tree_default", 5f, 8f, 2f, true), ("tree_detailed", 6f, 9f, 2f, true), ("tree_fat", 5f, 7f, 2f, true),
        ("plant_bushLarge", 1.2f, 2f, 1.5f, false), ("plant_bushDetailed", 0.9f, 1.6f, 1.5f, false),
        ("rock_largeA", 1.2f, 2.6f, 0.6f, true), ("rock_largeC", 1.2f, 2.4f, 0.6f, true),
    };

    static void Forest(Transform t, List<Vector3> road)
    {
        var protos = new GameObject[Flora.Length];
        var heights = new float[Flora.Length];
        float wsum = 0f;
        for (int i = 0; i < Flora.Length; i++)
        {
            protos[i] = Resources.Load<GameObject>("Doga/" + Flora[i].id);
            if (protos[i] == null) continue;
            var tmp = Object.Instantiate(protos[i]);
            var b = new Bounds(); bool any = false;
            foreach (var r in tmp.GetComponentsInChildren<Renderer>()) { if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds); }
            heights[i] = any ? Mathf.Max(b.size.y, 0.01f) : 1f;
            Object.DestroyImmediate(tmp);
            wsum += Flora[i].w;
        }
        if (wsum <= 0f) return;
        var f = new GameObject("Orman").transform;
        f.SetParent(t, false);
        var rnd = new System.Random(1903);
        float R() => (float)rnd.NextDouble();
        const float step = 6.5f;
        for (float x = -WorldHalfW + 3f; x < WorldHalfW - 3f; x += step)
            for (float z = SeljukBuilding.ZF - 3f; z > WorldS + 3f; z -= step)
            {
                var p = new Vector3(x + (R() - 0.5f) * step * 0.9f, 0, z + (R() - 0.5f) * step * 0.9f);
                if (R() < 0.12f) continue;
                if (Mathf.Abs(p.x) < SeljukBuilding.SquareHalfW && p.z > -133f) continue;        // meydan, cadde, binalar
                if (Mathf.Abs(p.x) < HalfLen + 14f && Mathf.Abs(p.z - AvenueZ) < 10f) continue;   // cadde uzantısı
                if (Reserved(p)) continue;                                                       // çarşı adası, fabrikalar, mahalle
                float best = 1e9f;
                foreach (var q in road) best = Mathf.Min(best, (q - p).sqrMagnitude);
                if (best < 9.5f * 9.5f) continue;                                                 // yol kenarı açık kalsın
                float pick = R() * wsum; int k = 0;
                for (; k < Flora.Length - 1; k++) { if (protos[k] == null) continue; pick -= Flora[k].w; if (pick <= 0f) break; }
                if (protos[k] == null) continue;
                var g = Object.Instantiate(protos[k], f, false);
                g.name = Flora[k].id;
                float h = Mathf.Lerp(Flora[k].h0, Flora[k].h1, R());
                g.transform.localPosition = p;
                g.transform.localRotation = Quaternion.Euler(0, R() * 360f, 0);
                g.transform.localScale = Vector3.one * (h / heights[k]);
                bool bush = !Flora[k].trunk;
                foreach (var r in g.GetComponentsInChildren<Renderer>())
                    if (bush) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                if (Flora[k].trunk)
                {
                    // gövde çarpışması: dünya ölçüsünde sabit kalınlık (araba ağaca çarpınca durur)
                    var c = new GameObject("Govde");
                    c.transform.SetParent(f, false);
                    c.transform.localPosition = p + Vector3.up * 2f;
                    var cc = c.AddComponent<CapsuleCollider>();
                    cc.radius = Flora[k].id.StartsWith("rock") ? h * 0.45f : 0.4f;
                    cc.height = 4f;
                }
            }
        StaticBatchingUtility.Combine(f.gameObject);
    }

    public static void Car(Transform c, Color paint)
    {
        var body = Gfx.Lit(paint, 0.85f);
        var dark = Gfx.Lit(new Color(0.08f, 0.08f, 0.1f), 0.3f);
        Gfx.Box("Govde", c, new Vector3(0, 0.6f, 0), new Vector3(1.8f, 0.6f, 4.2f), body, true);
        Gfx.Box("Kabin", c, new Vector3(0, 1.1f, -0.2f), new Vector3(1.6f, 0.5f, 2.2f), body);
        Gfx.Box("Cam", c, new Vector3(0, 1.1f, -0.2f), new Vector3(1.62f, 0.4f, 2.0f), Gfx.Glow(new Color(0.4f, 0.55f, 0.65f) * 0.4f));
        foreach (int sx in new[] { -1, 1 })
            foreach (int sz in new[] { -1, 1 })
                Gfx.Prim(PrimitiveType.Cylinder, "Teker", c, new Vector3(sx * 0.85f, 0.35f, sz * 1.35f), new Vector3(0.7f, 0.12f, 0.7f), dark, false)
                    .transform.localRotation = Quaternion.Euler(0, 0, 90f);
        foreach (int sx in new[] { -1, 1 })
            Gfx.Box("Far", c, new Vector3(sx * 0.6f, 0.65f, 2.11f), new Vector3(0.35f, 0.15f, 0.02f), Gfx.Glow(new Color(1f, 0.95f, 0.8f)));
    }

    static void BuildAuction(Transform root, float x)
    {
        var t = Building(root, "Muzayede_Salonu", x, 20f, 18f, 6f, new Color(0.45f, 0.12f, 0.14f), new Color(0.22f, 0.12f, 0.08f),
            Loc.T("MÜZAYEDE SALONU & GALERİ"), Loc.T("eserler · açık artırma"));
        Desk(t, new Vector3(0, 0, 6.2f), Interactable.Kind.Auction, Loc.T("Müzayede: eserleri gör, teklif ver"), Loc.T("TEKLİF"), true, Loc.T("Açık artırma sürüyor!"));
        // Kürsü
        Gfx.Box("Kursu", t, new Vector3(-4f, 0.6f, 5.6f), new Vector3(1f, 1.2f, 0.7f), Gfx.Lit(new Color(0.35f, 0.22f, 0.12f), 0.5f), true);
        // Duvarlarda eser çerçeveleri (adı ve güncel fiyatı sunucudan gelir)
        ArtLabels.Clear();
        var gold = Gfx.Lit(Gold, 0.7f);
        var canvases = new[] { new Color(0.2f, 0.35f, 0.55f), new Color(0.65f, 0.45f, 0.2f), new Color(0.3f, 0.5f, 0.35f), new Color(0.55f, 0.25f, 0.4f), new Color(0.8f, 0.7f, 0.45f), new Color(0.25f, 0.25f, 0.3f) };
        for (int i = 0; i < 6; i++)
        {
            int side = i < 3 ? -1 : 1;
            float z = -4.5f + (i % 3) * 4.5f;
            float wx = side * 9.85f;
            var face = Quaternion.Euler(0, side < 0 ? -90f : 90f, 0); // metnin +z'si duvara doğru
            Gfx.Box("Cerceve", t, new Vector3(wx, 2.5f, z), new Vector3(0.08f, 2.0f, 2.8f), gold);
            Gfx.Box("Tuval", t, new Vector3(wx - side * 0.05f, 2.5f, z), new Vector3(0.02f, 1.7f, 2.5f), Gfx.Lit(canvases[i], 0.05f));
            Gfx.Box("Tuval_Desen", t, new Vector3(wx - side * 0.06f, 2.4f + (i % 2) * 0.3f, z + 0.3f), new Vector3(0.01f, 0.7f, 0.9f), Gfx.Lit(canvases[(i + 2) % 6] * 1.2f, 0.05f));
            var lbl = Gfx.Text("Eser_Etiket", t, new Vector3(wx - side * 0.07f, 1.15f, z), face, Loc.T("Eser"), 0.13f, Color.white);
            ArtLabels.Add(lbl);
            Light(t, new Vector3(wx - side * 1.5f, 4.6f, z), 4f, 0.6f);
        }
        // Seyirci sandalyeleri
        for (int r = 0; r < 3; r++)
            for (int c = -3; c <= 3; c++)
                Gfx.Box("Sandalye", t, new Vector3(c * 1.1f, 0.25f, 1.5f - r * 1.6f), new Vector3(0.55f, 0.5f, 0.55f), Gfx.Lit(new Color(0.55f, 0.1f, 0.12f), 0.3f), true);
    }

    /// <summary>Marka dükkânı: <paramref name="cap"/> ürünlük raf (dükkânın hacmi), vitrinde öne çıkan / indirimdeki ürünler.
    /// Ürün kartları markanın verisi gelince SalonDirector.Sehir tarafından <see cref="ShopRoots"/> altına dizilir.</summary>
    static void BuildShop(Transform root, int i, float x, float frontZ, bool facesSouth, float d, int cap)
    {
        var tints = new[] { new Color(0.95f, 0.85f, 0.6f), new Color(0.7f, 0.85f, 0.95f), new Color(0.85f, 0.95f, 0.75f), new Color(0.95f, 0.75f, 0.8f), new Color(0.85f, 0.8f, 0.95f) };
        var t = Building(root, "Dukkan_" + i, x, 9f, d, 4.2f, tints[i % tints.Length], new Color(0.6f, 0.55f, 0.5f), Loc.T("MAĞAZA"), Loc.T("boş dükkân · kiralık"), frontZ, facesSouth);
        ShopSigns[i] = t.Find("Tabela_Yazi").GetComponent<TextMesh>();
        ShopSigns[i].characterSize *= 0.6f;
        ShopRoots[i] = t;
        ShopCap[i] = cap;
        // Raflar (iki yan duvar boyunca, iki kat)
        var shelf = Gfx.Lit(new Color(0.4f, 0.3f, 0.2f), 0.3f);
        float len = d - 4.4f;
        foreach (int s in new[] { -1, 1 })
        {
            Gfx.Box("Raf", t, new Vector3(s * 4.2f, 1.25f, 0.2f), new Vector3(0.5f, 2.5f, len), shelf, true);
            foreach (float y in new[] { 0.55f, 1.45f })
                Gfx.Box("Raf_Kat", t, new Vector3(s * 3.9f, y, 0.2f), new Vector3(0.3f, 0.05f, len), shelf);
        }
        // Vitrin kaidesi (cam arkası)
        foreach (int s in new[] { -1, 1 })
            Gfx.Box("Vitrin_Kaide", t, new Vector3(s * 3.1f, 0.35f, -d / 2f + 0.55f), new Vector3(2.6f, 0.7f, 0.6f), Gfx.Lit(new Color(0.15f, 0.15f, 0.17f), 0.7f), true);
        Desk(t, new Vector3(0, 0, d / 2f - 1.8f), Interactable.Kind.Shop, Loc.T("Dükkân: ürünlere bak, satın al"), Loc.T("AL"), i % 2 == 1, Loc.T("Hoş geldiniz!"), i);
    }
}

/// <summary>Caddede dolaşan otobüs: kuzey şeritte doğuya giderken her durakta bekler, güney şeritten döner.</summary>
public class Bus : MonoBehaviour
{
    readonly List<Vector3> path = new List<Vector3>();
    readonly List<bool> stopAt = new List<bool>();
    int target;
    float waitUntil;
    const float Speed = 9f;

    void Start()
    {
        BuildModel();
        float zN = City.AvenueZ + 2.3f, zS = City.AvenueZ - 2.3f;
        float L = City.HalfLen - 4f;
        path.Add(new Vector3(-L, 0, zN)); stopAt.Add(false);
        foreach (var s in City.Stops) { path.Add(new Vector3(s.x + 1.2f, 0, zN)); stopAt.Add(true); }
        path.Add(new Vector3(L, 0, zN)); stopAt.Add(false);
        path.Add(new Vector3(L, 0, zS)); stopAt.Add(false);
        path.Add(new Vector3(-L, 0, zS)); stopAt.Add(false);
        transform.position = path[0];
        target = 1;
    }

    void BuildModel()
    {
        var paint = Gfx.Lit(new Color(0.1f, 0.55f, 0.6f), 0.6f);
        var dark = Gfx.Lit(new Color(0.06f, 0.06f, 0.08f), 0.3f);
        var t = transform;
        Gfx.Box("Govde", t, new Vector3(0, 1.75f, 0), new Vector3(2.5f, 2.7f, 11f), paint);
        Gfx.Box("Serit", t, new Vector3(0, 1.0f, 0), new Vector3(2.52f, 0.25f, 11.02f), Gfx.Lit(new Color(1f, 0.8f, 0.3f), 0.4f));
        foreach (int s in new[] { -1, 1 })
            Gfx.Box("Camlar", t, new Vector3(s * 1.26f, 2.2f, 0), new Vector3(0.02f, 1.1f, 10f), Gfx.Glow(new Color(0.6f, 0.8f, 0.9f) * 0.4f));
        Gfx.Box("On_Cam", t, new Vector3(0, 2.1f, 5.51f), new Vector3(2.2f, 1.5f, 0.02f), Gfx.Glow(new Color(0.6f, 0.8f, 0.9f) * 0.4f));
        Gfx.Box("Hat_Pano", t, new Vector3(0, 2.95f, 5.52f), new Vector3(1.8f, 0.35f, 0.02f), dark);
        Gfx.Text("Hat_Yazi", t, new Vector3(0, 2.95f, 5.54f), Quaternion.Euler(0, 180f, 0), Loc.T("1 · ŞEHİR HATTI"), 0.16f, new Color(1f, 0.6f, 0.1f));
        foreach (int sx in new[] { -1, 1 })
            foreach (float sz in new[] { -3.6f, 3.6f })
                Gfx.Prim(PrimitiveType.Cylinder, "Teker", t, new Vector3(sx * 1.15f, 0.5f, sz), new Vector3(1f, 0.18f, 1f), dark, false)
                    .transform.localRotation = Quaternion.Euler(0, 0, 90f);
        foreach (int sx in new[] { -1, 1 })
            Gfx.Box("Far", t, new Vector3(sx * 0.9f, 0.8f, 5.51f), new Vector3(0.4f, 0.2f, 0.02f), Gfx.Glow(new Color(1f, 0.95f, 0.8f)));
    }

    void Update()
    {
        if (path.Count == 0 || Time.time < waitUntil) return;
        Vector3 to = path[target];
        Vector3 d = to - transform.position;
        float step = Speed * Time.deltaTime;
        if (d.magnitude <= step)
        {
            transform.position = to;
            if (stopAt[target]) waitUntil = Time.time + 4f;
            target = (target + 1) % path.Count;
            return;
        }
        Vector3 dir = d.normalized;
        transform.position += dir * step;
        var want = Quaternion.LookRotation(dir);
        transform.rotation = Quaternion.RotateTowards(transform.rotation, want, 140f * Time.deltaTime);
    }
}
