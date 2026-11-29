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
