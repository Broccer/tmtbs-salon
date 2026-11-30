using UnityEngine;

/// <summary>
/// Meydandaki diğer binalar: oyuncunun evi (solda) ve MTBS Bankası (sağda). Taş yollar turkuaz halıdan kapılara gider.
/// Oyuncu evde başlar; evdeki bilgisayardan hesabına bakar, bankada kredi çeker / borç öder.
/// </summary>
public static class Town
{
    public const float HouseX = -32f;
    public const float BankX = 34f;
    public static float Z => SeljukBuilding.CrossZ;

    /// <summary>Ev ölçüleri (yerel: ev merkezi). Odalar x &lt; PartitionX tarafında.</summary>
    public const float HouseH = 2.8f, HouseHalfX = 6.5f, HouseHalfZ = 4.5f;
    public const float PartitionX = HouseX - 2.5f;
    static Vector3 W(float x, float z) => new Vector3(HouseX + x, 0, Z + z);
    /// <summary>Odada, yatağın yanında ayakta (eve dönüşte buraya gelinir).</summary>
    public static Vector3 HomeSpawn => W(-4.3f, -2.4f);
    public static Quaternion HomeFacing => Quaternion.LookRotation(new Vector3(0.35f, 0, 1f));
    /// <summary>Yatakta yatış: ayaklar yatağın ayak ucunda, baş yastıkta (kök +x'e bakar, model sırtüstü yatırılır).</summary>
    public static Vector3 BedLiePos => W(-4.45f, -3.85f) + Vector3.up * 0.6f;
    public static Quaternion BedLieRot => Quaternion.LookRotation(Vector3.right);
    /// <summary>Müteşebbis giriş ekranı: kamera odanın kapı köşesinden yatağa bakar, karakter halının üstünde durur.</summary>
    public static Vector3 LoginCam => W(-3.15f, -0.55f) + Vector3.up * 1.7f;
    public static Vector3 LoginLook => W(-4.6f, -2.9f) + Vector3.up * 1.0f;
    public static Vector3 LoginStand => W(-3.75f, -2.85f);
    public static Transform Father, Mother, Friend, WakeFocus, PhonePoint;
    public static Hinge FrontDoor;
    /// <summary>Ev yerel (x, z) → dünya konumu.</summary>
    public static Vector3 HouseW(float x, float z) => W(x, z);
    public static Duvet Bedding;
    public static TextMesh LevelSign;
    /// <summary>Bankanın kapısının önü (dışarıda).</summary>
    public static Vector3 BankDoorOutside => new Vector3(BankX - 12f, 0, Z);
    public static Vector3 HouseDoorOutside => new Vector3(HouseX + HouseHalfX + 2f, 0, Z);

    /// <summary>Konum etiketi için: evin içi mi, hangi oda?</summary>
    public static string RoomAt(Vector3 p)
    {
        float x = p.x - HouseX, z = p.z - Z;
        if (Mathf.Abs(x) > HouseHalfX || Mathf.Abs(z) > HouseHalfZ) return null;
        if (p.x < PartitionX) return z < 0 ? "Odan" : "Annenle babanın odası";
        return z > 1.2f ? "Evin · mutfak" : "Evin · salon";
    }

    static readonly Color Gold = new Color(1f, 0.80f, 0.30f);
    static readonly Color Panel = new Color(0.03f, 0.04f, 0.06f);

    public static void Build(Transform root)
    {
        var t = new GameObject("Kasaba").transform;
        t.SetParent(root, false);
        BuildPaths(t);
        BuildHouse(t);
        BuildBank(t);
    }

    // ================================================================ yollar

    static void BuildPaths(Transform t)
    {
        var stone = Gfx.Lit(new Color(0.62f, 0.58f, 0.52f), 0.15f);
        var edge = Gfx.Lit(new Color(0.36f, 0.33f, 0.30f), 0.1f);
        float hx = HouseX + HouseHalfX + 1f, bx = BankX - 10f;
        // Halıdan eve
        float l1 = -2.6f - hx;
        Gfx.Box("Yol_Ev", t, new Vector3(hx + l1 / 2f, 0.004f, Z), new Vector3(l1, 0.01f, 3f), stone);
        Gfx.Box("Yol_Kenar", t, new Vector3(hx + l1 / 2f, 0.006f, Z + 1.55f), new Vector3(l1, 0.012f, 0.12f), edge);
        Gfx.Box("Yol_Kenar", t, new Vector3(hx + l1 / 2f, 0.006f, Z - 1.55f), new Vector3(l1, 0.012f, 0.12f), edge);
        // Halıdan bankaya
        float l2 = bx - 2.6f;
        Gfx.Box("Yol_Banka", t, new Vector3(2.6f + l2 / 2f, 0.004f, Z), new Vector3(l2, 0.01f, 3f), stone);
        Gfx.Box("Yol_Kenar", t, new Vector3(2.6f + l2 / 2f, 0.006f, Z + 1.55f), new Vector3(l2, 0.012f, 0.12f), edge);
        Gfx.Box("Yol_Kenar", t, new Vector3(2.6f + l2 / 2f, 0.006f, Z - 1.55f), new Vector3(l2, 0.012f, 0.12f), edge);

        // Kavşakta yön tabelası (iki yüzlü)
        var post = new GameObject("Yon_Tabelasi").transform;
        post.SetParent(t, false);
        post.position = new Vector3(3.6f, 0, Z + 2.6f);
        Gfx.Box("Direk", post, new Vector3(0, 1.3f, 0), new Vector3(0.12f, 2.6f, 0.12f), Gfx.Lit(new Color(0.2f, 0.18f, 0.16f), 0.3f));
        Gfx.Box("Levha", post, new Vector3(0, 2.25f, 0), new Vector3(2.6f, 0.9f, 0.06f), Gfx.Lit(Panel, 0.8f));
        string txt = "<color=#FFD54A>↑ BORSA MTBS</color>\n← EV      BANKA →\n↓ ŞEHİR · OTOBÜS";
        Gfx.Text("Yazi_On", post, new Vector3(0, 2.25f, -0.04f), Quaternion.identity, txt, 0.22f, Color.white);
        Gfx.Text("Yazi_Arka", post, new Vector3(0, 2.25f, 0.04f), Quaternion.Euler(0, 180f, 0), Loc.T("<color=#FFD54A>↓ BORSA MTBS</color>\n← BANKA      EV →"), 0.22f, Color.white);

        // Yol fenerleri
        foreach (float x in new[] { HouseX + 15f, HouseX + 21f, BankX - 14f, BankX - 22f })
            foreach (int s in new[] { -1, 1 })
            {
                Gfx.Prim(PrimitiveType.Cylinder, "Direk", t, new Vector3(x, 1.4f, Z + s * 2.4f), new Vector3(0.14f, 1.4f, 0.14f), Gfx.Lit(new Color(0.15f, 0.16f, 0.2f), 0.6f), false);
                Gfx.Prim(PrimitiveType.Sphere, "Fener", t, new Vector3(x, 3.0f, Z + s * 2.4f), Vector3.one * 0.4f, Gfx.Glow(new Color(1f, 0.9f, 0.6f)), false);
            }
    }

    /// <summary>Dört duvarlı oda; doorSide = +1 ise kapı +x duvarında, -1 ise -x duvarında.</summary>
    static void Room(Transform t, string name, Vector3 c, float sx, float sz, float h, int doorSide, float doorW, float doorH, Material wall, Material floor, Material ceiling)
    {
        float th = 0.4f;
        Gfx.Box(name + "_Zemin", t, new Vector3(c.x, 0.01f, c.z), new Vector3(sx, 0.02f, sz), floor);
        Gfx.Box(name + "_Tavan", t, new Vector3(c.x, h + th / 2f, c.z), new Vector3(sx + th * 2f, th, sz + th * 2f), ceiling, true);
        // Kapısız uzun duvarlar (±z)
        foreach (int s in new[] { -1, 1 })
            Gfx.Box(name + "_Duvar", t, new Vector3(c.x, h / 2f, c.z + s * (sz / 2f + th / 2f)), new Vector3(sx + th * 2f, h, th), wall, true);
        // Kapısız kısa duvar
        Gfx.Box(name + "_Duvar", t, new Vector3(c.x - doorSide * (sx / 2f + th / 2f), h / 2f, c.z), new Vector3(th, h, sz), wall, true);
        // Kapılı duvar: iki yan + üst
        float dx = c.x + doorSide * (sx / 2f + th / 2f);
        float side = (sz - doorW) / 2f;
        Gfx.Box(name + "_Duvar", t, new Vector3(dx, h / 2f, c.z - doorW / 2f - side / 2f), new Vector3(th, h, side), wall, true);
        Gfx.Box(name + "_Duvar", t, new Vector3(dx, h / 2f, c.z + doorW / 2f + side / 2f), new Vector3(th, h, side), wall, true);
        Gfx.Box(name + "_Lento", t, new Vector3(dx, doorH + (h - doorH) / 2f, c.z), new Vector3(th, h - doorH, doorW), wall, true);
    }

    static void PointLight(Transform t, Vector3 p, float range, float intensity, Color c)
    {
        var lg = new GameObject("Lamba");
        lg.transform.SetParent(t, false);
        lg.transform.position = p;
        var l = lg.AddComponent<Light>();
        l.type = LightType.Point;
        l.range = range;
        l.intensity = intensity;
        l.color = c;
    }

    // ================================================================ ev

    /// <summary>Kalınlığı th, ekseni x boyunca uzanan duvar parçası (z sabit); boşluklar soldan sağa sıralı verilir.</summary>
    struct Gap
    {
        public float c, w, y0, y1;
        public Gap(float c, float w, float y0, float y1) { this.c = c; this.w = w; this.y0 = y0; this.y1 = y1; }
    }

    static void Wall(Transform t, bool alongX, float fixedPos, float a0, float a1, float h, float th, Material m, params Gap[] gaps)
    {
        void Seg(float a, float b, float y0, float y1)
        {
            if (b - a < 0.01f || y1 - y0 < 0.01f) return;
            Vector3 p = alongX ? new Vector3((a + b) / 2f, (y0 + y1) / 2f, fixedPos) : new Vector3(fixedPos, (y0 + y1) / 2f, (a + b) / 2f);
            Vector3 s = alongX ? new Vector3(b - a, y1 - y0, th) : new Vector3(th, y1 - y0, b - a);
            Gfx.Box("Duvar", t, p, s, m, true);
        }
        float cur = a0;
        foreach (var g in gaps)
        {
            float a = g.c - g.w / 2f, b = g.c + g.w / 2f;
            Seg(cur, a, 0, h);
            Seg(a, b, 0, g.y0);
            Seg(a, b, g.y1, h);
            cur = b;
        }
        Seg(cur, a1, 0, h);
    }

    /// <summary>Pencere camı + denizlik (duvar boşluğunun içine).</summary>
    static void Window(Transform t, bool alongX, float fixedPos, Gap g, Material frame)
    {
        var glass = Gfx.Glow(new Color(0.62f, 0.78f, 0.92f) * 0.55f);
        float cy = (g.y0 + g.y1) / 2f, hh = g.y1 - g.y0;
        Vector3 c = alongX ? new Vector3(g.c, cy, fixedPos) : new Vector3(fixedPos, cy, g.c);
        Gfx.Box("Cam", t, c, alongX ? new Vector3(g.w, hh, 0.03f) : new Vector3(0.03f, hh, g.w), glass);
        Gfx.Box("Kayit", t, c, alongX ? new Vector3(0.05f, hh, 0.06f) : new Vector3(0.06f, hh, 0.05f), frame);
        Gfx.Box("Kayit", t, c, alongX ? new Vector3(g.w, 0.05f, 0.06f) : new Vector3(0.06f, 0.05f, g.w), frame);
        Vector3 sill = c + new Vector3(0, -hh / 2f - 0.03f, 0);
        Gfx.Box("Denizlik", t, sill, alongX ? new Vector3(g.w + 0.16f, 0.05f, 0.34f) : new Vector3(0.34f, 0.05f, g.w + 0.16f), frame);
    }

    /// <summary>Kapı boşluğundaki etkileşim noktası (kapağın kendisi döner, nokta yerinde kalır).</summary>
    static void DoorPoint(Transform t, Hinge h, Vector3 local, string open, string close, float range = 1.5f)
    {
        var g = new GameObject("Kapi_Nokta");
        g.transform.SetParent(t, false);
        g.transform.localPosition = local;
        var it = Interactable.Make(g, Interactable.Kind.Hinge, Vector3.zero, Loc.T(open), Loc.T("AÇ"), range);
        it.hinge = h;
        h.interact = it;
        h.openPrompt = open;
        h.closePrompt = close;
    }

    static void Books(Transform t, Vector3 start, int n, float dirX, float dirZ)
    {
        Color[] cols = { new Color(0.6f, 0.15f, 0.15f), new Color(0.15f, 0.3f, 0.6f), new Color(0.85f, 0.7f, 0.2f), new Color(0.2f, 0.5f, 0.3f), new Color(0.9f, 0.9f, 0.85f), new Color(0.35f, 0.2f, 0.4f) };
        for (int i = 0; i < n; i++)
        {
            float hgt = 0.2f + (i * 37 % 7) * 0.012f;
            Gfx.Box("Kitap", t, start + new Vector3(dirX * i * 0.06f, hgt / 2f, dirZ * i * 0.06f), new Vector3(dirX != 0 ? 0.045f : 0.17f, hgt, dirZ != 0 ? 0.045f : 0.17f), Gfx.Lit(cols[(i * 5 + n) % cols.Length], 0.2f));
        }
    }

    static void Plant(Transform t, Vector3 p, float s)
    {
        Gfx.Prim(PrimitiveType.Cylinder, "Saksi", t, p + new Vector3(0, 0.18f * s, 0), new Vector3(0.36f, 0.18f, 0.36f) * s, Gfx.Lit(new Color(0.62f, 0.32f, 0.2f), 0.2f), true);
        var leaf = Gfx.Lit(new Color(0.18f, 0.45f, 0.2f), 0.15f);
        Gfx.Prim(PrimitiveType.Sphere, "Yaprak", t, p + new Vector3(0, 0.62f * s, 0), new Vector3(0.6f, 0.62f, 0.6f) * s, leaf, false);
        Gfx.Prim(PrimitiveType.Sphere, "Yaprak", t, p + new Vector3(0.12f, 0.95f * s, 0.05f), new Vector3(0.42f, 0.48f, 0.42f) * s, leaf, false);
    }

    static void Chair(Transform t, Vector3 p, float yaw, Material m)
    {
        var c = new GameObject("Sandalye").transform;
        c.SetParent(t, false);
        c.localPosition = p;
        c.localRotation = Quaternion.Euler(0, yaw, 0);
        Gfx.Box("Oturak", c, new Vector3(0, 0.46f, 0), new Vector3(0.44f, 0.05f, 0.42f), m, true);
        Gfx.Box("Sirt", c, new Vector3(0, 0.78f, -0.2f), new Vector3(0.44f, 0.6f, 0.04f), m);
        foreach (int sx in new[] { -1, 1 })
            foreach (int sz in new[] { -1, 1 })
                Gfx.Box("Ayak", c, new Vector3(sx * 0.19f, 0.22f, sz * 0.18f), new Vector3(0.04f, 0.44f, 0.04f), m);
    }

    /// <summary>
    /// Aile evi (13×9 m, tavan 2,8 m): batıda oyuncunun odası (yatak, komodin+telefon, çalışma masası+bilgisayar, açılır gardırop)
    /// ve anne-babanın odası; doğuda salon (babanın TV koltuğu, kanepe, sehpa) ve Amerikan mutfak (ada, buzdolabı, ocak, davlumbaz,
    /// evye, bulaşık makinesi, mikrodalga) ile yemek masası. Oda kapıları ve dış kapı açılıp kapanır. Yerel koordinat: ev merkezi.
    /// </summary>
    static void BuildHouse(Transform root)
    {
        var t = new GameObject("Ev").transform;
        t.SetParent(root, false);
        t.localPosition = new Vector3(HouseX, 0, Z);
        const float H = HouseH, HX = HouseHalfX, HZ = HouseHalfZ, OT = 0.2f, IT = 0.12f;

        var wall = Gfx.Lit(new Color(0.93f, 0.89f, 0.82f), 0.1f);
        var outer = Gfx.Lit(new Color(0.86f, 0.78f, 0.66f), 0.1f);
        var floorWood = Gfx.Lit(new Color(0.56f, 0.39f, 0.25f), 0.35f);
        var tile = Gfx.Lit(new Color(0.84f, 0.84f, 0.81f), 0.5f);
        var ceiling = Gfx.Lit(new Color(0.96f, 0.95f, 0.93f), 0.1f);
        var wood = Gfx.Lit(new Color(0.42f, 0.28f, 0.17f), 0.4f);
        var lightWood = Gfx.Lit(new Color(0.74f, 0.58f, 0.40f), 0.35f);
        var white = Gfx.Lit(new Color(0.95f, 0.95f, 0.93f), 0.45f);
        var black = Gfx.Lit(new Color(0.07f, 0.07f, 0.08f), 0.6f);
        var steel = Gfx.Lit(new Color(0.74f, 0.76f, 0.79f), 0.85f);
        var marble = Gfx.Lit(new Color(0.9f, 0.89f, 0.86f), 0.7f);
        var frame = Gfx.Lit(new Color(0.97f, 0.97f, 0.95f), 0.3f);
        var roof = Gfx.Lit(new Color(0.55f, 0.22f, 0.16f), 0.2f);
        var fabric = Gfx.Lit(new Color(0.42f, 0.44f, 0.48f), 0.1f);
        var armFabric = Gfx.Lit(new Color(0.45f, 0.26f, 0.16f), 0.15f);
        var lampGlow = Gfx.Glow(new Color(1f, 0.88f, 0.62f));

        // ---- zemin, tavan, çatı
        Gfx.Box("Zemin", t, new Vector3(0, 0.01f, 0), new Vector3(HX * 2f, 0.02f, HZ * 2f), floorWood, true);
        Gfx.Box("Mutfak_Fayans", t, new Vector3(0.6f, 0.022f, 2.85f), new Vector3(6.1f, 0.006f, 3.1f), tile);
        Gfx.Box("Tavan", t, new Vector3(0, H + 0.075f, 0), new Vector3(HX * 2f + 0.4f, 0.15f, HZ * 2f + 0.4f), ceiling, true);
        float rise = 1.6f, half = HZ + 0.55f, slope = Mathf.Sqrt(half * half + rise * rise), ang = Mathf.Atan2(rise, half) * Mathf.Rad2Deg;
        foreach (int s in new[] { -1, 1 })
        {
            var r = Gfx.Box("Cati", t, new Vector3(0, H + 0.15f + rise / 2f, s * half / 2f), new Vector3(HX * 2f + 0.8f, 0.14f, slope), roof);
            r.transform.localRotation = Quaternion.Euler(s * ang, 0, 0);
        }
        foreach (int s in new[] { -1, 1 })            // üçgen alınlıklar (basamaklı dolgu)
            for (int i = 0; i < 6; i++)
            {
                float y = H + 0.15f + (i + 0.5f) * rise / 6f, w = (HZ * 2f) * (1f - (i + 0.5f) / 6f);
                Gfx.Box("Alinlik", t, new Vector3(s * HX, y, 0), new Vector3(OT, rise / 6f, w), outer);
            }

        // ---- dış duvarlar (pencere ve dış kapı boşluklarıyla)
        var wS1 = new Gap(-5.2f, 1.1f, 0.9f, 2.05f); var wS2 = new Gap(4.0f, 1.6f, 0.85f, 2.1f);
        var wN1 = new Gap(-4.6f, 1.1f, 0.9f, 2.05f); var wN2 = new Gap(0.9f, 1.3f, 1.15f, 2.05f);
        var wW1 = new Gap(1.0f, 1.0f, 0.9f, 2.0f);
        var wE1 = new Gap(-3.0f, 1.2f, 0.9f, 2.05f); var dE = new Gap(0f, 1.0f, 0f, 2.15f); var wE2 = new Gap(3.0f, 1.2f, 0.9f, 2.05f);
        Wall(t, true, -HZ, -HX - OT / 2f, HX + OT / 2f, H, OT, outer, wS1, wS2);
        Wall(t, true, HZ, -HX - OT / 2f, HX + OT / 2f, H, OT, outer, wN1, wN2);
        Wall(t, false, -HX, -HZ, HZ, H, OT, outer, wW1);
        Wall(t, false, HX, -HZ, HZ, H, OT, outer, wE1, dE, wE2);
        Window(t, true, -HZ, wS1, frame); Window(t, true, -HZ, wS2, frame);
        Window(t, true, HZ, wN1, frame); Window(t, true, HZ, wN2, frame);
        Window(t, false, -HX, wW1, frame);
        Window(t, false, HX, wE1, frame); Window(t, false, HX, wE2, frame);

        // ---- iç duvarlar: odalar | salon (x = -2.5), oyuncunun odası | anne-baba odası (z = 0)
        const float PX = -2.5f;
        var dRoom = new Gap(-1.0f, 0.9f, 0f, 2.1f);
        var dParents = new Gap(1.0f, 0.9f, 0f, 2.1f);
        Wall(t, false, PX, -HZ + OT / 2f, HZ - OT / 2f, H, IT, wall, dRoom, dParents);
        Wall(t, true, 0f, -HX + OT / 2f, PX - IT / 2f, H, IT, wall);

        // ---- kapılar (menteşeli; oyuncu kolu tutup açar)
        var doorMat = Gfx.Lit(new Color(0.96f, 0.95f, 0.92f), 0.35f);
        var roomDoor = Hinge.Make(t, "Oda_Kapisi", new Vector3(PX, 0, -1.45f), Quaternion.Euler(0, -90f, 0), 0.88f, 2.08f, 0.05f, doorMat, 95f, true, steel);
        DoorPoint(t, roomDoor, new Vector3(PX, 0, -1.0f), "Odanın kapısını aç", "Odanın kapısını kapat");
        var parentDoor = Hinge.Make(t, "AnneBaba_Kapisi", new Vector3(PX, 0, 0.55f), Quaternion.Euler(0, -90f, 0), 0.88f, 2.08f, 0.05f, doorMat, 95f, true, steel);
        DoorPoint(t, parentDoor, new Vector3(PX, 0, 1.0f), "Annenle babanın odasının kapısını aç", "Kapıyı kapat");
        var frontDoor = Hinge.Make(t, "Dis_Kapi", new Vector3(HX, 0, -0.5f), Quaternion.Euler(0, -90f, 0), 0.98f, 2.13f, 0.07f, Gfx.Lit(new Color(0.35f, 0.2f, 0.12f), 0.4f), -95f, true, Gfx.Lit(new Color(0.85f, 0.7f, 0.3f), 0.9f));
        DoorPoint(t, frontDoor, new Vector3(HX, 0, 0f), "Dış kapıyı aç", "Dış kapıyı kapat", 1.7f);
        FrontDoor = frontDoor;

        // Hazır gerçekçi eşya (Poly Haven); yüklenemezse null → kutu çizimine düşülür
        Transform M(string id, Vector3 p, float yaw, float fit, bool col = true) => HomeModels.Place(id, t, p, yaw, fit, col);

        // ================================================================ oyuncunun odası (x -6.4..-2.56, z -4.4..-0.06)
        // Yatak: başı batı duvarında
        Gfx.Box("Yatak_Govde", t, new Vector3(-5.35f, 0.2f, -3.85f), new Vector3(2.05f, 0.3f, 1.05f), wood, true);
        Gfx.Box("Yatak_Silte", t, new Vector3(-5.33f, 0.42f, -3.85f), new Vector3(1.95f, 0.14f, 0.98f), white);
        Gfx.Box("Yatak_Basi", t, new Vector3(-6.33f, 0.6f, -3.85f), new Vector3(0.07f, 1.0f, 1.1f), wood, true);
        Gfx.Box("Yastik", t, new Vector3(-6.05f, 0.52f, -3.85f), new Vector3(0.34f, 0.06f, 0.7f), Gfx.Lit(Color.white, 0.2f));
        Bedding = Duvet.Make(t, new Vector3(-4.33f, 0.49f, -3.85f), 1.1f, Gfx.Lit(new Color(0.2f, 0.42f, 0.72f), 0.1f), Gfx.Lit(new Color(0.96f, 0.96f, 0.94f), 0.15f));
        // Komodin: abajur + telefon (telefon = cep menüsü)
        float ns = 0.5f;   // komodin üstü yüksekliği
        var nightstand = M("ClassicNightstand_01", new Vector3(-6.1f, 0, -3.0f), 90f, 0.5f);
        if (nightstand != null) ns = HomeModels.Size(nightstand).y;
        else
        {
            Gfx.Box("Komodin", t, new Vector3(-6.12f, 0.25f, -3.0f), new Vector3(0.45f, 0.5f, 0.42f), wood, true);
            Gfx.Box("Komodin_Cekmece", t, new Vector3(-5.895f, 0.36f, -3.0f), new Vector3(0.01f, 0.14f, 0.34f), lightWood);
        }
        Gfx.Prim(PrimitiveType.Cylinder, "Abajur_Ayak", t, new Vector3(-6.2f, ns + 0.12f, -2.9f), new Vector3(0.05f, 0.12f, 0.05f), black, false);
        Gfx.Prim(PrimitiveType.Cylinder, "Abajur", t, new Vector3(-6.2f, ns + 0.32f, -2.9f), new Vector3(0.26f, 0.1f, 0.26f), lampGlow, false);
        Gfx.Box("Telefon", t, new Vector3(-6.0f, ns + 0.008f, -3.1f), new Vector3(0.08f, 0.012f, 0.16f), black);
        Gfx.Box("Telefon_Ekran", t, new Vector3(-6.0f, ns + 0.015f, -3.1f), new Vector3(0.068f, 0.002f, 0.14f), Gfx.Glow(new Color(0.3f, 0.65f, 0.95f)));
        var phone = new GameObject("Telefon_Nokta");
        phone.transform.SetParent(t, false);
        phone.transform.localPosition = new Vector3(-6.0f, 0, -3.1f);
        Interactable.Make(phone, Interactable.Kind.Phone, new Vector3(0.6f, 0, 0.2f), Loc.T("Telefonunu al · tüm işler"), Loc.T("TELEFON"), 1.4f);
        PhonePoint = phone.transform;
        // Çalışma masası (güney duvarı) + bilgisayar
        Gfx.Box("Masa_Ust", t, new Vector3(-3.35f, 0.74f, -4.08f), new Vector3(1.2f, 0.04f, 0.6f), lightWood, true);
        Gfx.Box("Masa_Cekmece", t, new Vector3(-2.95f, 0.36f, -4.08f), new Vector3(0.4f, 0.72f, 0.56f), lightWood, true);
        Gfx.Box("Masa_Ayak", t, new Vector3(-3.92f, 0.36f, -4.08f), new Vector3(0.05f, 0.72f, 0.56f), lightWood, true);
        Gfx.Box("Kasa", t, new Vector3(-3.6f, 0.24f, -4.12f), new Vector3(0.2f, 0.45f, 0.42f), black);
        Gfx.Box("Monitor_Ayak", t, new Vector3(-3.35f, 0.82f, -4.25f), new Vector3(0.05f, 0.14f, 0.05f), black);
        Gfx.Box("Monitor", t, new Vector3(-3.35f, 1.06f, -4.25f), new Vector3(0.64f, 0.38f, 0.03f), black);
        Gfx.Box("Monitor_Ekran", t, new Vector3(-3.35f, 1.06f, -4.233f), new Vector3(0.6f, 0.34f, 0.004f), Gfx.Glow(new Color(0.2f, 0.55f, 0.85f)));
        Gfx.Text("Monitor_Yazi", t, new Vector3(-3.35f, 1.06f, -4.228f), Quaternion.LookRotation(Vector3.back), Loc.T("MÜTEŞEBBİS\n<size=40>hesabım · işler</size>"), 0.06f, Color.white);
        Gfx.Box("Klavye", t, new Vector3(-3.35f, 0.768f, -3.92f), new Vector3(0.45f, 0.018f, 0.15f), black);
        Gfx.Box("Fare", t, new Vector3(-3.0f, 0.768f, -3.92f), new Vector3(0.06f, 0.02f, 0.1f), black);
        Gfx.Prim(PrimitiveType.Cylinder, "Kupa", t, new Vector3(-3.8f, 0.81f, -3.95f), new Vector3(0.08f, 0.05f, 0.08f), Gfx.Lit(new Color(0.85f, 0.2f, 0.2f), 0.4f), false);
        if (M("dining_chair_02", new Vector3(-3.35f, 0, -3.45f), 180f, 0.48f) == null) Chair(t, new Vector3(-3.35f, 0, -3.5f), 180f, black);
        M("desk_lamp_arm_01", new Vector3(-3.82f, 0.76f, -4.18f), 150f, 0.32f, false);
        var pc = new GameObject("Bilgisayar");
        pc.transform.SetParent(t, false);
        pc.transform.localPosition = new Vector3(-3.35f, 0, -4.08f);
        Interactable.Make(pc, Interactable.Kind.Computer, new Vector3(0, 0, 0.95f), Loc.T("Bilgisayarı aç · tüm işler"), Loc.T("BİLGİSAYAR"), 1.6f);
        // Gardırop (kuzey duvarı, iki kapaklı; açılınca içinde elbiseler)
        float wx0 = -6.35f, wx1 = -4.55f, wz0 = -0.66f, wz1 = -0.08f, wh = 2.15f, wcx = (wx0 + wx1) / 2f;
        Gfx.Box("Gardirop_Arka", t, new Vector3(wcx, wh / 2f, wz1 - 0.02f), new Vector3(wx1 - wx0, wh, 0.04f), wood, true);
        foreach (float x in new[] { wx0 + 0.02f, wx1 - 0.02f })
            Gfx.Box("Gardirop_Yan", t, new Vector3(x, wh / 2f, (wz0 + wz1) / 2f), new Vector3(0.04f, wh, wz1 - wz0), wood, true);
        Gfx.Box("Gardirop_Ust", t, new Vector3(wcx, wh - 0.02f, (wz0 + wz1) / 2f), new Vector3(wx1 - wx0, 0.04f, wz1 - wz0), wood);
        Gfx.Box("Gardirop_Alt", t, new Vector3(wcx, 0.04f, (wz0 + wz1) / 2f), new Vector3(wx1 - wx0, 0.08f, wz1 - wz0), wood, true);
        Gfx.Box("Gardirop_Raf", t, new Vector3(wcx, 1.72f, (wz0 + wz1) / 2f), new Vector3(wx1 - wx0 - 0.08f, 0.03f, wz1 - wz0 - 0.04f), lightWood);
        Gfx.Prim(PrimitiveType.Cylinder, "Gardirop_Cubuk", t, new Vector3(wcx, 1.6f, (wz0 + wz1) / 2f), new Vector3(0.025f, (wx1 - wx0) / 2f - 0.05f, 0.025f), steel, false)
            .transform.localRotation = Quaternion.Euler(0, 0, 90f);
        Color[] clothes = { new Color(0.15f, 0.2f, 0.35f), new Color(0.85f, 0.85f, 0.82f), new Color(0.55f, 0.15f, 0.15f), new Color(0.2f, 0.2f, 0.22f), new Color(0.3f, 0.5f, 0.7f), new Color(0.6f, 0.55f, 0.4f), new Color(0.12f, 0.12f, 0.14f) };
        for (int i = 0; i < clothes.Length; i++)
        {
            float x = wx0 + 0.18f + i * 0.21f;
            float len = i % 3 == 0 ? 1.0f : 0.7f;
            Gfx.Box("Elbise", t, new Vector3(x, 1.58f - len / 2f, (wz0 + wz1) / 2f), new Vector3(0.05f, len, 0.42f), Gfx.Lit(clothes[i], 0.1f));
        }
        Gfx.Box("Katli_Kazak", t, new Vector3(wcx - 0.4f, 1.8f, (wz0 + wz1) / 2f), new Vector3(0.36f, 0.12f, 0.3f), Gfx.Lit(new Color(0.75f, 0.6f, 0.2f), 0.1f));
        Gfx.Box("Katli_Kazak", t, new Vector3(wcx + 0.3f, 1.8f, (wz0 + wz1) / 2f), new Vector3(0.36f, 0.14f, 0.3f), Gfx.Lit(new Color(0.3f, 0.35f, 0.4f), 0.1f));
        Gfx.Box("Ayakkabi", t, new Vector3(wcx - 0.3f, 0.14f, wz0 + 0.2f), new Vector3(0.24f, 0.1f, 0.1f), black);
        Gfx.Box("Ayakkabi", t, new Vector3(wcx + 0.2f, 0.14f, wz0 + 0.2f), new Vector3(0.24f, 0.1f, 0.1f), Gfx.Lit(Color.white, 0.2f));
        float half2 = (wx1 - wx0) / 2f;
        var wl = Hinge.Make(t, "Gardirop_Sol", new Vector3(wx0, 0, wz0 - 0.02f), Quaternion.identity, half2, wh - 0.1f, 0.03f, lightWood, 100f, false, steel, 0.05f);
        var wr = Hinge.Make(t, "Gardirop_Sag", new Vector3(wx1, 0, wz0 - 0.02f), Quaternion.Euler(0, 180f, 0), half2, wh - 0.1f, 0.03f, lightWood, -100f, false, steel, 0.05f);
        wl.pair = wr; wr.pair = wl;
        // Kapaklar çarpışmasız; gövdenin tamamı katı, oyuncu ve kamera dolabın içine girmez.
        var wBody = new GameObject("Gardirop_Govde");
        wBody.transform.SetParent(t, false);
        var wbc = wBody.AddComponent<BoxCollider>();
        wbc.center = new Vector3(wcx, wh / 2f, (wz0 + wz1) / 2f - 0.02f);
        wbc.size = new Vector3(wx1 - wx0, wh, wz1 - wz0 + 0.04f);
        DoorPoint(t, wl, new Vector3(wcx, 0, -1.05f), "Gardırobu aç", "Gardırobu kapat", 1.3f);
        // Kitaplık, halı, çamaşır sepeti, oda seviyesi levhası
        if (M("Shelf_01", new Vector3(-6.18f, 0, -1.55f), 90f, 0.85f) == null)
        {
            Gfx.Box("Kitaplik", t, new Vector3(-6.22f, 0.9f, -1.55f), new Vector3(0.32f, 1.8f, 0.9f), wood, true);
            for (int r = 0; r < 3; r++) Books(t, new Vector3(-6.08f, 0.42f + r * 0.48f, -1.9f), 8 - r, 0, 1);
        }
        Gfx.Box("Hali", t, new Vector3(-4.3f, 0.025f, -2.15f), new Vector3(1.9f, 0.01f, 1.3f), Gfx.Lit(new Color(0.62f, 0.18f, 0.16f), 0.05f));
        Gfx.Box("Hali_Kenar", t, new Vector3(-4.3f, 0.027f, -2.15f), new Vector3(1.6f, 0.01f, 1.0f), Gfx.Lit(new Color(0.85f, 0.72f, 0.45f), 0.05f));
        Gfx.Prim(PrimitiveType.Cylinder, "Sepet", t, new Vector3(-2.88f, 0.22f, -0.42f), new Vector3(0.38f, 0.22f, 0.38f), Gfx.Lit(new Color(0.72f, 0.6f, 0.4f), 0.1f), true);
        Gfx.Box("Seviye_Levha", t, new Vector3(-2.61f, 1.95f, -3.2f), new Vector3(0.03f, 0.55f, 1.35f), Gfx.Lit(Panel, 0.8f));
        LevelSign = Gfx.Text("Seviye_Yazi", t, new Vector3(-2.63f, 1.95f, -3.2f), Quaternion.LookRotation(Vector3.right), Loc.T("EV SEVİYESİ 1\n<size=60>Odan</size>"), 0.085f, Gold);
        if (M("wall_clock", new Vector3(-4.3f, 2.0f, -0.12f), 180f, 0.34f, false) == null)
        {
            Gfx.Box("Duvar_Saati", t, new Vector3(-4.3f, 2.2f, -0.13f), new Vector3(0.36f, 0.36f, 0.03f), white);
            Gfx.Text("Saat_Yazi", t, new Vector3(-4.3f, 2.2f, -0.15f), Quaternion.LookRotation(Vector3.forward), "<b>7:00</b>", 0.08f, new Color(0.1f, 0.1f, 0.1f));
        }

        // ================================================================ anne-babanın odası (x -6.4..-2.56, z 0.06..4.4)
        Gfx.Box("Cift_Yatak", t, new Vector3(-5.35f, 0.2f, 2.75f), new Vector3(2.05f, 0.3f, 1.6f), wood, true);
        Gfx.Box("Cift_Silte", t, new Vector3(-5.33f, 0.42f, 2.75f), new Vector3(1.95f, 0.14f, 1.52f), white);
        Gfx.Box("Cift_Yorgan", t, new Vector3(-5.0f, 0.505f, 2.75f), new Vector3(1.32f, 0.04f, 1.56f), Gfx.Lit(new Color(0.55f, 0.2f, 0.25f), 0.1f));
        Gfx.Box("Cift_Basi", t, new Vector3(-6.33f, 0.65f, 2.75f), new Vector3(0.07f, 1.1f, 1.7f), wood, true);
        foreach (float z in new[] { 2.4f, 3.1f }) Gfx.Box("Yastik", t, new Vector3(-6.02f, 0.54f, z), new Vector3(0.36f, 0.12f, 0.6f), Gfx.Lit(Color.white, 0.2f));
        foreach (float z in new[] { 1.65f, 3.85f })
        {
            Gfx.Box("Komodin", t, new Vector3(-6.12f, 0.25f, z), new Vector3(0.45f, 0.5f, 0.42f), wood, true);
            Gfx.Prim(PrimitiveType.Cylinder, "Abajur", t, new Vector3(-6.15f, 0.7f, z), new Vector3(0.22f, 0.1f, 0.22f), lampGlow, false);
        }
        if (M("drawer_cabinet", new Vector3(-3.7f, 0, 0.36f), 0f, 1.1f) == null) Gfx.Box("Sifonyer", t, new Vector3(-3.7f, 0.4f, 0.33f), new Vector3(1.2f, 0.8f, 0.45f), wood, true);
        Gfx.Box("Ayna", t, new Vector3(-3.7f, 1.45f, 0.1f), new Vector3(0.8f, 0.85f, 0.02f), Gfx.Glow(new Color(0.78f, 0.84f, 0.88f) * 0.8f));
        Plant(t, new Vector3(-3.0f, 0, 3.9f), 0.9f);
        Gfx.Box("Hali", t, new Vector3(-4.0f, 0.025f, 2.75f), new Vector3(1.2f, 0.01f, 2.2f), Gfx.Lit(new Color(0.85f, 0.8f, 0.7f), 0.05f));

        // ================================================================ Amerikan mutfak (kuzey) + yemek masası
        Gfx.Box("Buzdolabi", t, new Vector3(-2.0f, 0.95f, 4.05f), new Vector3(0.75f, 1.9f, 0.68f), steel, true);
        Gfx.Box("Buzdolabi_Cizgi", t, new Vector3(-2.0f, 1.25f, 3.707f), new Vector3(0.73f, 0.012f, 0.005f), black);
        Gfx.Box("Buzdolabi_Kol", t, new Vector3(-1.72f, 1.55f, 3.69f), new Vector3(0.03f, 0.5f, 0.03f), black);
        Gfx.Box("Buzdolabi_Kol", t, new Vector3(-1.72f, 0.85f, 3.69f), new Vector3(0.03f, 0.5f, 0.03f), black);
        Gfx.Box("Ust_Dolap", t, new Vector3(-2.0f, 2.3f, 4.1f), new Vector3(0.75f, 0.4f, 0.6f), white);
        // Ocak (hazır model, tezgâhın arasında yerde durur) + davlumbaz; model yoksa tezgâh üstü ocak + fırın kapağı
        var stove = M("electric_stove", new Vector3(-0.7f, 0, 4.07f), 180f, 0.62f);
        var cabinetLine = Gfx.Lit(new Color(0.7f, 0.7f, 0.68f), 0.3f);
        if (stove != null)
        {
            Gfx.Box("Tezgah_Alt", t, new Vector3(-1.31f, 0.43f, 4.08f), new Vector3(0.58f, 0.86f, 0.62f), white, true);
            Gfx.Box("Tezgah", t, new Vector3(-1.31f, 0.885f, 4.06f), new Vector3(0.6f, 0.05f, 0.66f), marble);
            Gfx.Box("Tezgah_Alt", t, new Vector3(1.46f, 0.43f, 4.08f), new Vector3(3.68f, 0.86f, 0.62f), white, true);
            Gfx.Box("Tezgah", t, new Vector3(1.46f, 0.885f, 4.06f), new Vector3(3.7f, 0.05f, 0.66f), marble);
            for (float x = 0.2f; x < 3.3f; x += 0.6f)
                Gfx.Box("Dolap_Cizgi", t, new Vector3(x, 0.45f, 3.765f), new Vector3(0.008f, 0.78f, 0.005f), cabinetLine);
        }
        else
        {
            Gfx.Box("Tezgah_Alt", t, new Vector3(0.85f, 0.43f, 4.08f), new Vector3(4.9f, 0.86f, 0.62f), white, true);
            Gfx.Box("Tezgah", t, new Vector3(0.85f, 0.885f, 4.06f), new Vector3(4.95f, 0.05f, 0.66f), marble);
            for (float x = -1.3f; x < 3.3f; x += 0.6f)
                Gfx.Box("Dolap_Cizgi", t, new Vector3(x, 0.45f, 3.765f), new Vector3(0.008f, 0.78f, 0.005f), cabinetLine);
            Gfx.Box("Ocak", t, new Vector3(-0.7f, 0.913f, 4.06f), new Vector3(0.6f, 0.01f, 0.55f), black);
            foreach (int sx in new[] { -1, 1 })
                foreach (int sz in new[] { -1, 1 })
                    Gfx.Prim(PrimitiveType.Cylinder, "Goz", t, new Vector3(-0.7f + sx * 0.14f, 0.92f, 4.06f + sz * 0.13f), new Vector3(0.16f, 0.004f, 0.16f), Gfx.Lit(new Color(0.25f, 0.25f, 0.27f), 0.6f), false);
            Gfx.Box("Firin_Kapak", t, new Vector3(-0.7f, 0.45f, 3.765f), new Vector3(0.58f, 0.55f, 0.01f), Gfx.Lit(new Color(0.1f, 0.1f, 0.12f), 0.9f));
            Gfx.Box("Firin_Kol", t, new Vector3(-0.7f, 0.78f, 3.74f), new Vector3(0.5f, 0.025f, 0.025f), steel);
            Gfx.Prim(PrimitiveType.Cylinder, "Tencere", t, new Vector3(-0.84f, 0.99f, 3.94f), new Vector3(0.24f, 0.07f, 0.24f), steel, false);
        }
        Gfx.Box("Davlumbaz", t, new Vector3(-0.7f, 1.75f, 4.15f), new Vector3(0.66f, 0.22f, 0.5f), steel);
        Gfx.Box("Davlumbaz_Baca", t, new Vector3(-0.7f, 2.28f, 4.28f), new Vector3(0.3f, 0.86f, 0.22f), steel);
        // Evye + batarya (pencere altında), bulaşık makinesi, mikrodalga, su ısıtıcı
        Gfx.Box("Evye", t, new Vector3(0.9f, 0.9f, 4.05f), new Vector3(0.72f, 0.012f, 0.46f), Gfx.Lit(new Color(0.55f, 0.57f, 0.6f), 0.9f));
        Gfx.Prim(PrimitiveType.Cylinder, "Batarya", t, new Vector3(0.9f, 1.03f, 4.3f), new Vector3(0.04f, 0.13f, 0.04f), steel, false);
        Gfx.Box("Batarya_Agiz", t, new Vector3(0.9f, 1.15f, 4.2f), new Vector3(0.03f, 0.03f, 0.2f), steel);
        Gfx.Box("Bulasik_Makinesi", t, new Vector3(2.0f, 0.45f, 3.765f), new Vector3(0.58f, 0.8f, 0.01f), steel);
        if (M("vintage_microwave", new Vector3(2.85f, 0.91f, 4.12f), 180f, 0.5f) == null)
        {
            Gfx.Box("Mikrodalga", t, new Vector3(2.85f, 1.06f, 4.15f), new Vector3(0.5f, 0.3f, 0.36f), black);
            Gfx.Box("Mikrodalga_Cam", t, new Vector3(2.8f, 1.06f, 3.968f), new Vector3(0.32f, 0.2f, 0.005f), Gfx.Glow(new Color(0.25f, 0.22f, 0.15f)));
        }
        if (M("vintage_electric_kettle", new Vector3(-1.3f, 0.91f, 4.12f), 200f, 0.24f, false) == null)
            Gfx.Prim(PrimitiveType.Cylinder, "Su_Isitici", t, new Vector3(-1.3f, 1.0f, 4.15f), new Vector3(0.16f, 0.11f, 0.16f), white, false);
        Gfx.Box("Ust_Dolap", t, new Vector3(2.52f, 1.85f, 4.22f), new Vector3(1.55f, 0.7f, 0.35f), white);
        Gfx.Box("Ust_Dolap", t, new Vector3(-1.32f, 1.85f, 4.22f), new Vector3(0.56f, 0.7f, 0.35f), white);
        // Ada (bar tabureli)
        Gfx.Box("Ada", t, new Vector3(0.6f, 0.46f, 2.3f), new Vector3(2.3f, 0.92f, 0.8f), lightWood, true);
        Gfx.Box("Ada_Ust", t, new Vector3(0.6f, 0.94f, 2.22f), new Vector3(2.45f, 0.04f, 1.0f), marble);
        foreach (float x in new[] { -0.2f, 0.6f, 1.4f })
        {
            if (M("bar_chair_round_01", new Vector3(x, 0, 1.45f), 0f, 0.42f) != null) continue;
            Gfx.Prim(PrimitiveType.Cylinder, "Tabure", t, new Vector3(x, 0.72f, 1.5f), new Vector3(0.38f, 0.03f, 0.38f), black, false);
            Gfx.Prim(PrimitiveType.Cylinder, "Tabure_Ayak", t, new Vector3(x, 0.36f, 1.5f), new Vector3(0.05f, 0.36f, 0.05f), steel, false);
            Gfx.Prim(PrimitiveType.Cylinder, "Tabure_Taban", t, new Vector3(x, 0.02f, 1.5f), new Vector3(0.3f, 0.01f, 0.3f), steel, false);
        }
        Gfx.Prim(PrimitiveType.Cylinder, "Meyve_Kase", t, new Vector3(0.1f, 0.98f, 2.25f), new Vector3(0.36f, 0.04f, 0.36f), white, false);
        Color[] fruit = { new Color(0.85f, 0.15f, 0.1f), new Color(0.95f, 0.7f, 0.1f), new Color(0.4f, 0.7f, 0.2f) };
        for (int i = 0; i < 5; i++)
            Gfx.Prim(PrimitiveType.Sphere, "Meyve", t, new Vector3(0.1f + Mathf.Cos(i * 1.3f) * 0.09f, 1.04f, 2.25f + Mathf.Sin(i * 1.3f) * 0.09f), Vector3.one * 0.08f, Gfx.Lit(fruit[i % 3], 0.4f), false);
        Gfx.Box("Kahvalti_Tabagi", t, new Vector3(1.2f, 0.965f, 2.05f), new Vector3(0.26f, 0.01f, 0.26f), white);
        Gfx.Prim(PrimitiveType.Cylinder, "Cay_Bardagi", t, new Vector3(1.45f, 1.0f, 2.05f), new Vector3(0.06f, 0.05f, 0.06f), Gfx.Lit(new Color(0.6f, 0.2f, 0.08f), 0.6f), false);
        foreach (float x in new[] { 0.1f, 1.1f })
        {
            Gfx.Box("Sarkit_Kablo", t, new Vector3(x, 2.5f, 2.25f), new Vector3(0.01f, 0.6f, 0.01f), black);
            Gfx.Prim(PrimitiveType.Sphere, "Sarkit_Lamba", t, new Vector3(x, 2.15f, 2.25f), Vector3.one * 0.24f, lampGlow, false);
        }
        // Yemek masası
        Gfx.Box("Yemek_Masasi", t, new Vector3(4.7f, 0.74f, 3.0f), new Vector3(1.5f, 0.05f, 0.9f), wood, true);
        foreach (int sx in new[] { -1, 1 })
            foreach (int sz in new[] { -1, 1 })
                Gfx.Box("Masa_Ayak", t, new Vector3(4.7f + sx * 0.68f, 0.36f, 3.0f + sz * 0.38f), new Vector3(0.05f, 0.72f, 0.05f), wood, true);
        foreach (float x in new[] { 4.35f, 5.05f })
        {
            if (M("dining_chair_02", new Vector3(x, 0, 2.38f), 0f, 0.48f) == null) Chair(t, new Vector3(x, 0, 2.35f), 0f, wood);
            if (M("dining_chair_02", new Vector3(x, 0, 3.62f), 180f, 0.48f) == null) Chair(t, new Vector3(x, 0, 3.65f), 180f, wood);
        }
        Gfx.Prim(PrimitiveType.Cylinder, "Vazo", t, new Vector3(4.7f, 0.88f, 3.0f), new Vector3(0.12f, 0.12f, 0.12f), Gfx.Lit(new Color(0.2f, 0.45f, 0.6f), 0.6f), false);
        Gfx.Prim(PrimitiveType.Sphere, "Cicek", t, new Vector3(4.7f, 1.05f, 3.0f), new Vector3(0.2f, 0.16f, 0.2f), Gfx.Lit(new Color(0.9f, 0.35f, 0.45f), 0.2f), false);

        // ================================================================ salon (güney): TV, babanın koltuğu, kanepe, sehpa
        Gfx.Box("TV_Unitesi", t, new Vector3(1.0f, 0.25f, -4.15f), new Vector3(2.0f, 0.5f, 0.45f), wood, true);
        Gfx.Box("TV", t, new Vector3(1.0f, 0.98f, -4.3f), new Vector3(1.5f, 0.86f, 0.05f), black);
        var screen = Gfx.Box("TV_Ekran", t, new Vector3(1.0f, 0.98f, -4.272f), new Vector3(1.42f, 0.8f, 0.004f), Gfx.Glow(new Color(0.25f, 0.45f, 0.75f)));
        screen.AddComponent<TvFlicker>();
        Gfx.Text("TV_Yazi", t, new Vector3(1.0f, 0.68f, -4.266f), Quaternion.LookRotation(Vector3.back), Loc.T("<b>MTBS TV</b> · borsa haberleri"), 0.05f, Color.white);
        Gfx.Box("Ses_Cubugu", t, new Vector3(1.0f, 0.53f, -4.05f), new Vector3(0.9f, 0.07f, 0.1f), black);
        Plant(t, new Vector3(-0.3f, 0, -4.05f), 0.6f);
        // Babanın koltuğu (TV'ye bakar)
        if (M("ArmChair_01", new Vector3(1.0f, 0, -1.75f), 180f, 0.85f) == null)
        {
            Gfx.Box("Koltuk", t, new Vector3(1.0f, 0.25f, -1.85f), new Vector3(0.85f, 0.5f, 0.75f), armFabric, true);
            Gfx.Box("Koltuk_Sirt", t, new Vector3(1.0f, 0.78f, -1.47f), new Vector3(0.85f, 0.75f, 0.18f), armFabric, true);
            foreach (int s in new[] { -1, 1 })
                Gfx.Box("Koltuk_Kol", t, new Vector3(1.0f + s * 0.38f, 0.62f, -1.85f), new Vector3(0.12f, 0.26f, 0.75f), armFabric);
        }
        M("side_table_01", new Vector3(1.75f, 0, -1.8f), 0f, 0.45f);
        // Kanepe (oda duvarına dayalı, doğuya bakar) + yastıklar
        if (M("sofa_02", new Vector3(-1.98f, 0, -2.9f), 90f, 2.1f) == null)
        {
            Gfx.Box("Kanepe", t, new Vector3(-2.0f, 0.25f, -2.9f), new Vector3(0.85f, 0.5f, 2.1f), fabric, true);
            Gfx.Box("Kanepe_Sirt", t, new Vector3(-2.33f, 0.72f, -2.9f), new Vector3(0.18f, 0.6f, 2.1f), fabric, true);
            foreach (float z in new[] { -3.88f, -1.92f })
                Gfx.Box("Kanepe_Kol", t, new Vector3(-2.0f, 0.6f, z), new Vector3(0.85f, 0.24f, 0.14f), fabric);
            Gfx.Box("Kirlent", t, new Vector3(-2.15f, 0.65f, -3.55f), new Vector3(0.14f, 0.36f, 0.36f), Gfx.Lit(new Color(0.85f, 0.65f, 0.2f), 0.1f));
            Gfx.Box("Kirlent", t, new Vector3(-2.15f, 0.65f, -2.25f), new Vector3(0.14f, 0.36f, 0.36f), Gfx.Lit(new Color(0.2f, 0.5f, 0.55f), 0.1f));
        }
        Gfx.Box("Tablo", t, new Vector3(-2.43f, 1.7f, -2.9f), new Vector3(0.03f, 0.65f, 1.1f), Gfx.Lit(new Color(0.25f, 0.4f, 0.55f), 0.2f));
        Gfx.Box("Tablo_Gunes", t, new Vector3(-2.41f, 1.82f, -2.7f), new Vector3(0.01f, 0.2f, 0.2f), Gfx.Lit(new Color(0.95f, 0.75f, 0.3f), 0.2f));
        // Sehpa + çay bardakları, kumanda; halı
        float ct = 0.42f;   // sehpa üstü
        var coffee = M("modern_coffee_table_01", new Vector3(-0.15f, 0, -2.95f), 0f, 1.05f);
        if (coffee != null) ct = HomeModels.Size(coffee).y;
        else
        {
            Gfx.Box("Sehpa", t, new Vector3(-0.15f, 0.4f, -2.95f), new Vector3(1.0f, 0.04f, 0.55f), lightWood, true);
            foreach (int sx in new[] { -1, 1 })
                foreach (int sz in new[] { -1, 1 })
                    Gfx.Box("Sehpa_Ayak", t, new Vector3(-0.15f + sx * 0.45f, 0.19f, -2.95f + sz * 0.22f), new Vector3(0.04f, 0.38f, 0.04f), lightWood);
        }
        foreach (float x in new[] { -0.4f, -0.25f })
            Gfx.Prim(PrimitiveType.Cylinder, "Cay_Bardagi", t, new Vector3(x, ct + 0.04f, -2.85f), new Vector3(0.06f, 0.04f, 0.06f), Gfx.Lit(new Color(0.6f, 0.2f, 0.08f), 0.6f), false);
        Gfx.Box("Kumanda", t, new Vector3(0.15f, ct + 0.01f, -3.0f), new Vector3(0.05f, 0.02f, 0.16f), black);
        Gfx.Box("Hali", t, new Vector3(-0.3f, 0.024f, -2.85f), new Vector3(3.0f, 0.01f, 2.2f), Gfx.Lit(new Color(0.55f, 0.16f, 0.18f), 0.05f));
        Gfx.Box("Hali_Ic", t, new Vector3(-0.3f, 0.026f, -2.85f), new Vector3(2.6f, 0.01f, 1.8f), Gfx.Lit(new Color(0.8f, 0.68f, 0.5f), 0.05f));
        Gfx.Box("Hali_Gobek", t, new Vector3(-0.3f, 0.028f, -2.85f), new Vector3(1.2f, 0.01f, 0.8f), Gfx.Lit(new Color(0.2f, 0.3f, 0.5f), 0.05f));
        // Lambader, konsol, büyük saksı
        Gfx.Prim(PrimitiveType.Cylinder, "Lambader_Ayak", t, new Vector3(-2.1f, 0.8f, -4.15f), new Vector3(0.04f, 0.8f, 0.04f), black, true);
        Gfx.Prim(PrimitiveType.Cylinder, "Lambader", t, new Vector3(-2.1f, 1.65f, -4.15f), new Vector3(0.36f, 0.14f, 0.36f), lampGlow, false);
        Gfx.Box("Konsol", t, new Vector3(4.0f, 0.4f, -4.18f), new Vector3(1.6f, 0.8f, 0.42f), wood, true);
        Books(t, new Vector3(3.4f, 0.8f, -4.18f), 5, 1, 0);
        Gfx.Prim(PrimitiveType.Cylinder, "Vazo", t, new Vector3(4.5f, 0.95f, -4.18f), new Vector3(0.14f, 0.15f, 0.14f), Gfx.Lit(new Color(0.85f, 0.85f, 0.8f), 0.6f), false);
        Plant(t, new Vector3(6.0f, 0, -4.0f), 1.1f);
        // Giriş: ayakkabılık, askılık, paspas
        Gfx.Box("Ayakkabilik", t, new Vector3(6.18f, 0.45f, -1.3f), new Vector3(0.38f, 0.9f, 0.9f), lightWood, true);
        Gfx.Prim(PrimitiveType.Cylinder, "Askilik", t, new Vector3(6.1f, 0.9f, 1.0f), new Vector3(0.05f, 0.9f, 0.05f), wood, true);
        Gfx.Box("Palto", t, new Vector3(6.1f, 1.35f, 1.12f), new Vector3(0.12f, 0.7f, 0.3f), Gfx.Lit(new Color(0.25f, 0.2f, 0.18f), 0.1f));
        Gfx.Box("Paspas", t, new Vector3(5.95f, 0.024f, 0f), new Vector3(0.6f, 0.01f, 0.95f), Gfx.Lit(new Color(0.35f, 0.25f, 0.15f), 0.05f));

        // ---- dış: basamak, kapı tabelası, kapı lambası, çiçek kutuları
        Gfx.Box("Basamak", t, new Vector3(HX + 0.55f, 0.07f, 0f), new Vector3(0.9f, 0.14f, 1.8f), Gfx.Lit(new Color(0.62f, 0.6f, 0.56f), 0.2f), true);
        Gfx.Box("Tabela", t, new Vector3(HX + 0.13f, 2.45f, 0f), new Vector3(0.05f, 0.4f, 1.6f), Gfx.Lit(Panel, 0.8f));
        Gfx.Text("Tabela_Yazi", t, new Vector3(HX + 0.17f, 2.45f, 0f), Quaternion.LookRotation(Vector3.left), Loc.T("AİLE EVİ"), 0.22f, Gold);
        foreach (float z in new[] { -0.85f, 0.85f })
            Gfx.Prim(PrimitiveType.Sphere, "Kapi_Lambasi", t, new Vector3(HX + 0.18f, 2.0f, z), Vector3.one * 0.2f, lampGlow, false);
        foreach (float z in new[] { -3.0f, 3.0f })
        {
            Gfx.Box("Cicek_Kutusu", t, new Vector3(HX + 0.25f, 0.8f, z), new Vector3(0.3f, 0.2f, 1.2f), wood);
            Gfx.Box("Cicekler", t, new Vector3(HX + 0.25f, 0.95f, z), new Vector3(0.26f, 0.12f, 1.1f), Gfx.Lit(new Color(0.85f, 0.3f, 0.35f), 0.1f));
        }

        // ---- tavan lambaları + ışıklar
        foreach (var p in new[] { new Vector3(-4.4f, 0, -2.2f), new Vector3(-4.4f, 0, 2.2f), new Vector3(1.5f, 0, -2.4f), new Vector3(4.7f, 0, 3.0f) })
            Gfx.Prim(PrimitiveType.Cylinder, "Tavan_Lambasi", t, p + new Vector3(0, H - 0.04f, 0), new Vector3(0.5f, 0.03f, 0.5f), lampGlow, false);
        PointLight(t, W(-4.4f, -2.2f) + Vector3.up * 2.45f, 5.5f, 1.05f, new Color(1f, 0.9f, 0.75f));
        PointLight(t, W(-4.4f, 2.2f) + Vector3.up * 2.45f, 5f, 0.7f, new Color(1f, 0.88f, 0.72f));
        PointLight(t, W(1.5f, -2.4f) + Vector3.up * 2.45f, 7f, 1.05f, new Color(1f, 0.9f, 0.75f));
        PointLight(t, W(1.2f, 2.6f) + Vector3.up * 2.45f, 6.5f, 1.05f, new Color(1f, 0.93f, 0.82f));

        // ---- yatağın başı: uyanma kamerası odağı
        var wake = new GameObject("Uyanma_Odak").transform;
        wake.SetParent(t, false);
        wake.localPosition = new Vector3(-5.5f, 0.7f, -3.85f);
        WakeFocus = wake;

        // ---- baba: yemek masasında kahvaltı eder (konuşması günde bir kez kendiliğinden açılır)
        var father = City.Person(t, Vector3.zero, Quaternion.identity, false, 2, "", 1);
        father.name = "Baba";
        father.GetComponent<LazyChar>().outfit = Outfit.Father;
        father.transform.localPosition = new Vector3(5.05f, 0, 3.52f);
        father.transform.localRotation = Quaternion.LookRotation(Vector3.back);
        Interactable.Make(father, Interactable.Kind.Parent, new Vector3(-0.85f, 0, 0.25f), Loc.T("Babanla konuş"), Loc.T("KONUŞ"), 2.2f).arg = 0;
        Father = father.transform;
        // kahvaltı sofrası
        var plate = Gfx.Lit(Color.white, 0.5f);
        var tea = Gfx.Lit(new Color(0.6f, 0.2f, 0.08f), 0.6f);
        foreach (var p in new[] { new Vector3(5.05f, 0, 3.22f), new Vector3(4.35f, 0, 3.22f), new Vector3(4.35f, 0, 2.78f) })
        {
            Gfx.Prim(PrimitiveType.Cylinder, "Tabak", t, p + new Vector3(0, 0.772f, 0), new Vector3(0.24f, 0.006f, 0.24f), plate, false);
            Gfx.Prim(PrimitiveType.Cylinder, "Cay_Bardagi", t, p + new Vector3(0.17f, 0.81f, 0), new Vector3(0.055f, 0.045f, 0.055f), tea, false);
        }
        Gfx.Box("Peynir", t, new Vector3(4.55f, 0.79f, 3.05f), new Vector3(0.12f, 0.03f, 0.08f), Gfx.Lit(new Color(0.98f, 0.96f, 0.86f), 0.3f));
        Gfx.Prim(PrimitiveType.Sphere, "Domates", t, new Vector3(4.85f, 0.8f, 2.95f), Vector3.one * 0.06f, Gfx.Lit(new Color(0.85f, 0.15f, 0.1f), 0.5f), false);
        Gfx.Prim(PrimitiveType.Sphere, "Zeytin", t, new Vector3(4.9f, 0.785f, 3.08f), Vector3.one * 0.03f, Gfx.Lit(new Color(0.1f, 0.1f, 0.08f), 0.7f), false);
        Gfx.Box("Ekmek", t, new Vector3(4.4f, 0.8f, 3.0f), new Vector3(0.22f, 0.07f, 0.1f), Gfx.Lit(new Color(0.8f, 0.55f, 0.25f), 0.1f));
        Gfx.Prim(PrimitiveType.Cylinder, "Caydanlik", t, new Vector3(5.25f, 0.86f, 2.9f), new Vector3(0.14f, 0.1f, 0.14f), Gfx.Lit(new Color(0.8f, 0.8f, 0.82f), 0.9f), false);

        // ---- anne: mutfakta, adanın arkasında (kapı çalınca açmaya gider)
        var mother = City.Person(t, Vector3.zero, Quaternion.identity, true, 0, "", 0);
        mother.name = "Anne";
        mother.GetComponent<LazyChar>().outfit = Outfit.Mother;
        mother.transform.localPosition = new Vector3(0.2f, 0, 3.2f);
        mother.transform.localRotation = Quaternion.LookRotation(Vector3.back);
        Interactable.Make(mother, Interactable.Kind.Parent, new Vector3(0, 0, 1.9f), Loc.T("Annenle konuş"), Loc.T("KONUŞ"), 2.2f).arg = 1;
        Mother = mother.transform;

        // ---- arkadaş: kahvaltıda kapıyı çalar (başta kapının dışında, gizli)
        // oyuncu çoğunlukla takım elbiseli modeli (1) seçer: arkadaş öbür erkek modelle gelir (oyuncunun aynısı olmasın)
        var friend = City.Person(t, Vector3.zero, Quaternion.identity, false, 0, "", Characters.SavedModel == 2 ? 1 : 2);
        friend.name = "Arkadas";
        friend.GetComponent<LazyChar>().outfit = Outfit.Friend;
        friend.transform.localPosition = new Vector3(HX + 1.2f, 0, 0f);
        friend.transform.localRotation = Quaternion.LookRotation(Vector3.left);
        Interactable.Make(friend, Interactable.Kind.Parent, new Vector3(0, 0, 1.2f), Loc.T("Arkadaşınla konuş"), Loc.T("KONUŞ"), 2.2f).arg = 2;
        friend.SetActive(false);
        Friend = friend.transform;
    }

    // ================================================================ banka

    static void BuildBank(Transform root)
    {
        var t = new GameObject("Banka").transform;
        t.SetParent(root, false);
        var c = new Vector3(BankX, 0, Z);
        float sx = 20f, sz = 16f, h = 7.5f;
        var marble = Gfx.Lit(new Color(0.88f, 0.87f, 0.84f), 0.6f);
        var stone = Gfx.Lit(new Color(0.78f, 0.76f, 0.72f), 0.2f);
        var floor = Gfx.Lit(new Color(0.20f, 0.22f, 0.26f), 0.75f);
        var navy = Gfx.Lit(new Color(0.06f, 0.12f, 0.28f), 0.4f);
        Room(t, "Banka", c, sx, sz, h, -1, 3.2f, 4.2f, stone, floor, Gfx.Lit(new Color(0.85f, 0.84f, 0.8f), 0.1f));

        // Cephe (batı, -x): basamaklar, sütunlar, alınlık, tabela
        float fx = c.x - sx / 2f - 0.4f;
        Gfx.Box("Basamak", t, new Vector3(fx - 1.1f, 0.06f, c.z), new Vector3(2.2f, 0.12f, sz + 1f), marble);
        for (int i = -3; i <= 3; i++)
        {
            if (i == 0) continue;
            float z = c.z + i * 2.3f;
            if (Mathf.Abs(i) == 1) z = c.z + Mathf.Sign(i) * 2.2f;
            Gfx.Prim(PrimitiveType.Cylinder, "Sutun", t, new Vector3(fx - 1.2f, h / 2f, z), new Vector3(0.7f, h / 2f, 0.7f), marble, true);
            Gfx.Box("Sutun_Baslik", t, new Vector3(fx - 1.2f, h - 0.15f, z), new Vector3(0.95f, 0.3f, 0.95f), marble);
        }
        Gfx.Box("Saçak", t, new Vector3(fx - 1.0f, h + 0.3f, c.z), new Vector3(2.6f, 0.6f, sz + 1.4f), marble);
        // Alınlık (üçgen yaklaşık: iki eğik kiriş + dolgu)
        foreach (int s in new[] { -1, 1 })
        {
            var r = Gfx.Box("Alinlik", t, new Vector3(fx - 1.0f, h + 1.65f, c.z + s * 4.3f), new Vector3(0.6f, 0.4f, 9.6f), marble);
            r.transform.localRotation = Quaternion.Euler(s * -22f, 0, 0);
        }
        Gfx.Box("Alinlik_Dolgu", t, new Vector3(fx - 0.85f, h + 1.25f, c.z), new Vector3(0.3f, 1.3f, 9f), stone);
        Gfx.Box("Tabela", t, new Vector3(fx - 0.72f, 5.6f, c.z), new Vector3(0.08f, 1.0f, 6.8f), Gfx.Lit(Panel, 0.85f));
        Gfx.Box("Tabela_Cerceve", t, new Vector3(fx - 0.74f, 6.14f, c.z), new Vector3(0.1f, 0.06f, 6.9f), Gfx.Glow(Gold));
        Gfx.Box("Tabela_Cerceve", t, new Vector3(fx - 0.74f, 5.06f, c.z), new Vector3(0.1f, 0.06f, 6.9f), Gfx.Glow(Gold));
        Gfx.Text("Tabela_Yazi", t, new Vector3(fx - 0.78f, 5.6f, c.z), Quaternion.LookRotation(Vector3.right), Loc.T("MTBS BANKASI"), 0.62f, Gold);
        Gfx.Text("Alt_Yazi", t, new Vector3(fx - 0.5f, 4.6f, c.z), Quaternion.LookRotation(Vector3.right), Loc.T("fatura · ödeme · varlık"), 0.26f, Color.white);

        // İç: vezne tezgahı (doğu tarafında, kuzey-güney boyunca), arkasında görevliler
        float vx = c.x + 3.5f;
        Gfx.Box("Vezne", t, new Vector3(vx, 0.55f, c.z), new Vector3(0.8f, 1.1f, 9f), navy, true);
        Gfx.Box("Vezne_Ust", t, new Vector3(vx, 1.13f, c.z), new Vector3(0.95f, 0.06f, 9.1f), marble);
        Gfx.Box("Vezne_Serit", t, new Vector3(vx - 0.41f, 0.98f, c.z), new Vector3(0.02f, 0.05f, 9f), Gfx.Glow(Gold * 0.85f));
        Gfx.Box("Vezne_Cam", t, new Vector3(vx + 0.2f, 1.8f, c.z), new Vector3(0.03f, 1.2f, 9f), Gfx.Glow(new Color(0.55f, 0.75f, 0.85f) * 0.35f));
        // Veznenin üstünde duvar tabelası
        float wx = c.x + sx / 2f - 0.05f;
        Gfx.Box("Vezne_Pano", t, new Vector3(wx, 4.6f, c.z), new Vector3(0.1f, 2.2f, 9f), Gfx.Lit(Panel, 0.85f));
        Gfx.Text("Vezne_Baslik", t, new Vector3(wx - 0.08f, 5.2f, c.z), Quaternion.LookRotation(Vector3.right), Loc.T("FATURA  ·  ÖDEME"), 0.5f, Gold);
        Gfx.Text("Vezne_Bilgi", t, new Vector3(wx - 0.08f, 4.2f, c.z), Quaternion.LookRotation(Vector3.right),
            Loc.T("Ev faturaları (aylık ev gideri) bu veznede ödenir\nGeciken faturaya ceza işler"), 0.2f, Color.white);

        int n = 0;
        foreach (float dz in new[] { -2.4f, 2.4f })
        {
            var teller = new GameObject("Vezne_Gorevlisi");
            teller.transform.SetParent(t, false);
            teller.transform.position = new Vector3(vx + 0.9f, 0, c.z + dz);
            teller.transform.rotation = Quaternion.LookRotation(Vector3.left);
            var lc = teller.AddComponent<LazyChar>();
            lc.model = n == 0 ? 0 : 1;
            lc.look = new Look { female = n == 0, skin = 1 + n, hairStyle = 1, hairColor = 1, uniform = true };
            lc.idleState = n == 0 ? 3 : 0;
            var bubble = Gfx.Text("Soz", teller.transform, new Vector3(0, 2.2f, 0), Quaternion.identity, n == 0 ? Loc.T("Faturalar buradan") : Loc.T("Ev giderini burada öde"), 0.22f, Gfx.Hex("#FFD54A"));
            bubble.gameObject.AddComponent<Billboard>();
            bubble.gameObject.SetActive(false);
            teller.AddComponent<Greeter>().bubble = bubble;

            var desk = new GameObject("Vezne_Nokta");
            desk.transform.SetParent(t, false);
            desk.transform.position = new Vector3(vx, 0, c.z + dz);
            desk.transform.rotation = Quaternion.LookRotation(Vector3.left);
            Interactable.Make(desk, Interactable.Kind.Teller, new Vector3(0, 0, 1.2f), Loc.T("Veznede ev faturalarını öde"), Loc.T("VEZNE"), 2.2f);
            n++;
        }

        // Bekleme koltukları
        for (int i = -2; i <= 2; i++)
            Gfx.Box("Bekleme_Koltugu", t, new Vector3(c.x - 6.5f, 0.25f, c.z + i * 1.4f + (i >= 0 ? 3.5f : -3.5f) * 0f + i * 0.2f), new Vector3(0.6f, 0.5f, 0.6f), navy, true);
        // Kasa dairesi kapısı (süs)
        Gfx.Prim(PrimitiveType.Cylinder, "Kasa_Kapi", t, new Vector3(c.x + 4f, 1.8f, c.z + sz / 2f - 0.05f), new Vector3(2.4f, 0.05f, 2.4f), Gfx.Lit(new Color(0.6f, 0.62f, 0.66f), 0.85f), false)
            .transform.localRotation = Quaternion.Euler(90f, 0, 0);
        Gfx.Text("Kasa_Yazi", t, new Vector3(c.x + 4f, 3.4f, c.z + sz / 2f - 0.12f), Quaternion.identity, Loc.T("KASA"), 0.3f, Gold);

        PointLight(t, new Vector3(c.x - 3f, h - 1f, c.z), 14f, 1.3f, new Color(1f, 0.95f, 0.85f));
        PointLight(t, new Vector3(c.x + 4f, h - 1f, c.z), 12f, 1.1f, new Color(1f, 0.95f, 0.85f));
        PointLight(t, new Vector3(fx - 4f, 5f, c.z), 14f, 1.2f, new Color(1f, 0.92f, 0.8f));
    }
}
