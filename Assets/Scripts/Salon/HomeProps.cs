using UnityEngine;

/// <summary>
/// Menteşeli kapak: oda kapısı, gardrop kapakları. Kendi ekseni (menteşe) etrafında açılıp kapanır.
/// Etkileşim noktası ayrı bir Interactable'dadır (kapak dönerken nokta yerinde kalsın).
/// </summary>
public class Hinge : MonoBehaviour
{
    public float openAngle = 95f;
    public float speed = 190f;           // derece/sn
    public Transform handle;             // elin uzanacağı kol
    public Interactable interact;
    public string openPrompt = "Kapıyı aç", closePrompt = "Kapıyı kapat";
    public Hinge pair;                   // gardrobun öbür kapağı birlikte açılır
    public bool IsOpen { get; private set; }

    Quaternion closed;
    float angle, target, toggleAt = -1f;

    void Awake() { closed = transform.localRotation; }

    /// <summary>delay saniye sonra aç/kapat (el kola değdiğinde).</summary>
    public void ToggleAfter(float delay)
    {
        toggleAt = Time.time + delay;
    }

    public void Set(bool open)
    {
        IsOpen = open;
        target = open ? openAngle : 0f;
        if (interact != null)
        {
            interact.prompt = Loc.T(open ? closePrompt : openPrompt);
            interact.buttonLabel = Loc.T(open ? "KAPAT" : "AÇ");
        }
        if (pair != null && pair.IsOpen != open) pair.Set(open);
    }

    void Update()
    {
        if (toggleAt > 0f && Time.time >= toggleAt) { toggleAt = -1f; Set(!IsOpen); }
        if (Mathf.Approximately(angle, target)) return;
        angle = Mathf.MoveTowards(angle, target, speed * Time.deltaTime);
        transform.localRotation = closed * Quaternion.Euler(0, angle, 0);
    }

    /// <summary>Kapak + menteşe: pivot menteşe kenarında; kapak pivotun yerel +x yönünde (width) uzanır.</summary>
    public static Hinge Make(Transform parent, string name, Vector3 pivotLocal, Quaternion rot, float width, float height,
        float thick, Material mat, float openAngle, bool collider, Material handleMat, float y0 = 0f)
    {
        var p = new GameObject(name).transform;
        p.SetParent(parent, false);
        p.localPosition = pivotLocal;
        p.localRotation = rot;
        Gfx.Box(name + "_Kapak", p, new Vector3(width / 2f, y0 + height / 2f, 0), new Vector3(width, height, thick), mat, collider);
        var h = Gfx.Box(name + "_Kol", p, new Vector3(width - 0.09f, y0 + Mathf.Min(1.02f, height * 0.55f), thick / 2f + 0.025f), new Vector3(0.03f, 0.16f, 0.03f), handleMat);
        Gfx.Box(name + "_Kol2", p, new Vector3(width - 0.09f, y0 + Mathf.Min(1.02f, height * 0.55f), -thick / 2f - 0.025f), new Vector3(0.03f, 0.16f, 0.03f), handleMat);
        if (collider)
        {
            var rb = p.gameObject.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;
        }
        var hg = p.gameObject.AddComponent<Hinge>();
        hg.openAngle = openAngle;
        hg.handle = h.transform;
        return hg;
    }
}

/// <summary>
/// Karakterin sağ elini bir noktaya uzatması (kapı kolu, gardrop, telefon). Animator'ün IK geçişiyle çalışır;
/// bileşen Animator'ün bulunduğu nesneye eklenir.
/// </summary>
public class HandReach : MonoBehaviour
{
    Animator anim;
    Vector3 target;
    float start = -10f;
    const float Dur = 0.9f;

    public static void Play(Transform owner, Vector3 point)
    {
        var ca = owner != null ? owner.GetComponent<CharAnim>() : null;
        if (ca == null || ca.anim == null) return;
        var hr = ca.anim.GetComponent<HandReach>();
        if (hr == null) hr = ca.anim.gameObject.AddComponent<HandReach>();
        hr.anim = ca.anim;
        hr.target = point;
        hr.start = Time.time;
    }

    void OnAnimatorIK(int layer)
    {
        if (anim == null) return;
        float t = (Time.time - start) / Dur;
        float w = t <= 0f || t >= 1f ? 0f : Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI); // uzan, dokun, geri çek
        anim.SetIKPositionWeight(AvatarIKGoal.RightHand, w);
        anim.SetIKRotationWeight(AvatarIKGoal.RightHand, 0f);
        if (w > 0f)
        {
            anim.SetIKPosition(AvatarIKGoal.RightHand, target);
            anim.SetLookAtWeight(w * 0.6f);
            anim.SetLookAtPosition(target);
        }
        else anim.SetLookAtWeight(0f);
    }
}

/// <summary>Televizyon ekranı: renk yavaşça değişir (yayın akıyormuş gibi).</summary>
public class TvFlicker : MonoBehaviour
{
    Material mat;
    Color from, to;
    float t0, dur = 1f;
    static readonly Color[] Palette =
    {
        new Color(0.25f, 0.45f, 0.75f), new Color(0.65f, 0.35f, 0.25f), new Color(0.3f, 0.6f, 0.35f),
        new Color(0.7f, 0.65f, 0.45f), new Color(0.45f, 0.3f, 0.6f), new Color(0.2f, 0.25f, 0.35f),
    };

    void Start()
    {
        var r = GetComponent<Renderer>();
        mat = new Material(r.sharedMaterial);
        r.sharedMaterial = mat;
        from = to = mat.color;
        Next();
    }

    void Next()
    {
        from = mat.color;
        to = Palette[Random.Range(0, Palette.Length)] * Random.Range(0.55f, 0.9f);
        t0 = Time.time;
        dur = Random.Range(0.6f, 2.2f);
    }

    void Update()
    {
        float k = (Time.time - t0) / dur;
        mat.color = Color.Lerp(from, to, Mathf.SmoothStep(0, 1, k));
        if (k >= 1f) Next();
    }
}

/// <summary>
/// Yatağın yorganı: tek parça yumuşak örtü ağı (kenarları yuvarlanıp yanlardan ve ayak ucundan sarkar,
/// altında uyuyan varsa bacak/gövde hizasında kabarır, üstünde hafif kırışıklar) + baş ucunda beyaz çarşaf kıvrımı.
/// Kök yatağın AYAK ucunda, şilte üstü hizasında; yorgan -x yönüne (yastığa doğru) uzanır.
/// <see cref="Set"/>: cover 1 = serili, 0 = ayak ucuna katlanmış.
/// </summary>
public class Duvet : MonoBehaviour
{
    const int NA = 30, NB = 22;                       // uzunluk / en boyunca köşe sayısı
    const float Drape = 0.25f, FullLen = 1.3f, FoldLen = 0.45f, R = 0.07f;
    float width;
    Mesh mesh;
    Vector3[] verts;
    Transform fold;

    public static Duvet Make(Transform parent, Vector3 footTopLocal, float width, Material cloth, Material sheet)
    {
        var root = new GameObject("Yorgan").transform;
        root.SetParent(parent, false);
        root.localPosition = footTopLocal;
        var d = root.gameObject.AddComponent<Duvet>();
        d.width = width;
        d.mesh = new Mesh { name = "Yorgan" };
        d.mesh.MarkDynamic();
        d.verts = new Vector3[NA * NB * 2];   // ikinci yarı: arka yüz (ayrı köşeler, normaller birbirini silmesin)
        var uv = new Vector2[NA * NB * 2];
        for (int i = 0; i < NA; i++)
            for (int j = 0; j < NB; j++) uv[i * NB + j] = uv[NA * NB + i * NB + j] = new Vector2(i / (NA - 1f), j / (NB - 1f));
        // çift yüzlü: alttan bakınca da görünsün
        var tris = new int[(NA - 1) * (NB - 1) * 12];
        int k = 0;
        for (int i = 0; i < NA - 1; i++)
            for (int j = 0; j < NB - 1; j++)
            {
                int a = i * NB + j, b = a + 1, c = a + NB, e = c + 1;
                tris[k++] = a; tris[k++] = b; tris[k++] = c;
                tris[k++] = b; tris[k++] = e; tris[k++] = c;
                int o = NA * NB;
                tris[k++] = a + o; tris[k++] = c + o; tris[k++] = b + o;
                tris[k++] = b + o; tris[k++] = c + o; tris[k++] = e + o;
            }
        d.mesh.vertices = d.verts;
        d.mesh.uv = uv;
        d.mesh.triangles = tris;
        var go = new GameObject("Yorgan_Ortu");
        go.transform.SetParent(root, false);
        go.AddComponent<MeshFilter>().sharedMesh = d.mesh;
        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = cloth;
        d.fold = Gfx.Box("Carsaf_Kivrim", root, Vector3.zero, Vector3.one, sheet).transform;
        d.Set(1f, false);
        return d;
    }

    /// <summary>e0..e1 arasında 0→1 yumuşak geçiş (GLSL smoothstep; Unity'nin Mathf.SmoothStep'i farklıdır).</summary>
    static float Ramp(float e0, float e1, float x) { float t = Mathf.Clamp01((x - e0) / (e1 - e0)); return t * t * (3f - 2f * t); }

    /// <summary>Kenardan taşma mesafesi d → (yatay çıkıntı, düşüş): önce R yarıçaplı yuvarlak kenar, sonra dik sarkma.</summary>
    static Vector2 Edge(float d)
    {
        if (d <= 0f) return new Vector2(d, 0f);
        float arc = Mathf.PI * R / 2f;
        if (d <= arc) { float t = d / R; return new Vector2(R * Mathf.Sin(t), R * (1f - Mathf.Cos(t))); }
        return new Vector2(R + (d - arc) * 0.08f, R + (d - arc));   // sarkan kısım hafif dışa açılır
    }

    /// <param name="cover">1 serili, 0 ayak ucuna katlı.</param>
    /// <param name="sleeper">Altında biri yatıyor: yorgan bacak ve gövdenin üstünde kabarır.</param>
    public void Set(float cover, bool sleeper)
    {
        cover = Mathf.Clamp01(cover);
        float len = Mathf.Lerp(FoldLen, FullLen, cover);
        float baseH = Mathf.Lerp(0.16f, 0.035f, cover);               // katlanınca kat kat kalınlaşır
        float hw = width / 2f;
        float maxDrop = baseH + Drape;
        float over = Mathf.PI * R / 2f + (maxDrop - R);                // kenardan sarkan kumaş boyu
        for (int i = 0; i < NA; i++)
        {
            float a = Mathf.Lerp(-over, len, i / (NA - 1f));           // <0: ayak ucundan sarkan kısım
            Vector2 ea = Edge(-a);
            float aa = Mathf.Max(a, 0f);
            for (int j = 0; j < NB; j++)
            {
                float b = Mathf.Lerp(-(hw + over), hw + over, j / (NB - 1f));
                Vector2 eb = Edge(Mathf.Abs(b) - hw);
                float bb = Mathf.Clamp(b, -hw, hw);
                // üst yüz yüksekliği: taban + (uyuyan varsa) gövde kabarıklığı + hafif kırışık
                float h = baseH;
                if (sleeper)
                {
                    float along = Mathf.Lerp(0.2f, 0.29f, Ramp(0.3f, 0.95f, aa)) * Ramp(0f, 0.25f, aa);
                    float across = Mathf.Exp(-(bb * bb) / (0.34f * 0.34f));
                    h += along * across * cover;
                }
                h += 0.008f * Mathf.Sin(aa * 9f + bb * 4f) * Mathf.Sin(bb * 13f + 1.3f);
                if (cover < 1f) h += (1f - cover) * 0.03f * Mathf.Sin(aa * 25f);   // katlanırken dalgalanır
                float drop = Mathf.Max(ea.y, eb.y);
                float y = Mathf.Max(h - drop, -Drape);
                float x = a >= 0f ? -a : ea.x;                            // kök ayak ucunda, yorgan -x'e uzanır
                float z = Mathf.Sign(b) * (Mathf.Abs(b) <= hw ? Mathf.Abs(b) : hw + eb.x);
                verts[i * NB + j] = verts[NA * NB + i * NB + j] = new Vector3(x, y, z);
            }
        }
        mesh.vertices = verts;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        // çarşaf kıvrımı yalnız serili yorganın baş ucunda görünür
        fold.gameObject.SetActive(cover > 0.35f);
        fold.localPosition = new Vector3(-len + 0.09f, baseH + 0.012f, 0);
        fold.localScale = new Vector3(0.18f, 0.02f, width - 0.04f);
    }
}
