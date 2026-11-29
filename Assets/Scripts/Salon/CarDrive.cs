using UnityEngine;

/// <summary>
/// Galerideki arabalar (Kenney Car Kit, CC0): vitrinde duran model + test sürüşü için sürülebilir kopya.
/// Sürüş arcade tarzıdır: W/S (ya da dokunmatik çubuk) gaz/fren-geri, A/D direksiyon. Tekerlekler döner,
/// ön tekerlekler direksiyonla yön alır. Rigidbody duvara/ağaca çarpınca durur.
/// </summary>
public class CarDrive : MonoBehaviour
{
    public static readonly (string id, string name, Color tint)[] Models =
    {
        ("sedan-sports", "Spor Sedan", Color.white),
        ("suv-luxury", "Lüks SUV", Color.white),
        ("hatchback-sports", "Spor Hatchback", Color.white),
        ("sedan", "Aile Sedanı", Color.white),
    };
    public const float Length = 4.4f;          // modeller bu boya ölçeklenir (metre)

    public float maxSpeed = 24f;               // ~86 km/s
    public float maxReverse = 6f;
    public float accel = 7f, brake = 16f, coast = 2.2f;
    public float maxSteer = 32f;               // ön tekerlek açısı (derece)
    public float wheelBase = 2.6f;

    public float Speed { get; private set; }   // ileri +, geri −  (m/s)
    public float Kmh => Mathf.Abs(Speed) * 3.6f;
#if UNITY_EDITOR
    public static Vector2 TestInput;
    public static float TestUntil;
#endif

    Rigidbody rb;
    Transform[] front = new Transform[0], back = new Transform[0];
    Quaternion[] frontRest, backRest;
    float spin, steer;

    /// <summary>Modeli yükler ve yerleştirir (taban yere, ortası köke, boyu <see cref="Length"/>). Yoksa null.</summary>
    public static Transform Spawn(string id, Transform parent, Vector3 pos, Quaternion rot)
    {
        var prefab = Resources.Load<GameObject>("Arac/" + id);
        if (prefab == null) return null;
        var root = new GameObject("Araba_" + id).transform;
        if (parent != null) root.SetParent(parent, false);
        root.SetPositionAndRotation(pos, rot);
        var m = Object.Instantiate(prefab, root, false);
        m.name = "Model";
        var b = Bounds(root);
        float len = Mathf.Max(b.size.z, 0.01f);
        m.transform.localScale *= Length / len;
        b = Bounds(root);
        m.transform.localPosition -= new Vector3(b.center.x, b.min.y, b.center.z);
        foreach (var r in m.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
        return root;
    }

    /// <summary>Kök uzayında (ölçek dahil) model sınırları.</summary>
    public static Bounds Bounds(Transform root)
    {
        bool any = false;
        var b = new Bounds();
        foreach (var mf in root.GetComponentsInChildren<MeshFilter>())
        {
            if (mf.sharedMesh == null) continue;
            var mb = mf.sharedMesh.bounds;
            for (int i = 0; i < 8; i++)
            {
                var c = mb.center + Vector3.Scale(mb.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                var p = root.InverseTransformPoint(mf.transform.TransformPoint(c));
                if (!any) { b = new Bounds(p, Vector3.zero); any = true; } else b.Encapsulate(p);
            }
        }
        return b;
    }

    /// <summary>Vitrin/sürüş arabasına katı gövde ekler.</summary>
    public static BoxCollider AddBody(Transform car)
    {
        var b = Bounds(car);
        var bc = car.gameObject.AddComponent<BoxCollider>();
        bc.center = b.center + new Vector3(0, 0.08f, 0);
        bc.size = b.size - new Vector3(0.05f, 0.16f, 0.05f);
        return bc;
    }

    public void Init()
    {
        AddBody(transform);
        rb = gameObject.AddComponent<Rigidbody>();
        rb.mass = 1300f;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ | RigidbodyConstraints.FreezePositionY;
        rb.useGravity = false;
        var f = new System.Collections.Generic.List<Transform>();
        var bk = new System.Collections.Generic.List<Transform>();
        foreach (var t in GetComponentsInChildren<Transform>())
        {
            string n = t.name.ToLowerInvariant();
            if (!n.StartsWith("wheel")) continue;
            if (n.Contains("front")) f.Add(t); else if (n.Contains("back") || n.Contains("rear")) bk.Add(t);
        }
        front = f.ToArray();
        back = bk.ToArray();
        frontRest = new Quaternion[front.Length];
        backRest = new Quaternion[back.Length];
        for (int i = 0; i < front.Length; i++) frontRest[i] = front[i].localRotation;
        for (int i = 0; i < back.Length; i++) backRest[i] = back[i].localRotation;
        var b = Bounds(transform);
        wheelBase = Mathf.Max(2f, b.size.z * 0.6f);
    }

    void FixedUpdate()
    {
        if (rb == null) return;
        float dt = Time.fixedDeltaTime;
        Vector2 m = InputReader.Move();
#if UNITY_EDITOR
        if (Time.time < TestUntil) m = TestInput;   // editör önizlemesi: Salon menüsünden sürüş denemesi
#endif
        Vector3 fwd = transform.forward;
        // çarpışmadan sonra gerçek hızı al (duvara çarpınca durur)
        Speed = Vector3.Dot(rb.GetVelocity(), fwd);
        float thr = m.y;
        if (thr > 0.05f) Speed += (Speed < 0f ? brake : accel) * thr * dt;
        else if (thr < -0.05f) Speed += (Speed > 0.3f ? -brake : -accel * 0.6f) * -thr * dt;
        else Speed = Mathf.MoveTowards(Speed, 0f, coast * dt);
        Speed = Mathf.Clamp(Speed, -maxReverse, maxSpeed);

        // hız arttıkça direksiyon yumuşar (yüksek hızda savrulmasın)
        float steerMax = Mathf.Lerp(maxSteer, maxSteer * 0.35f, Mathf.Abs(Speed) / maxSpeed);
        steer = Mathf.MoveTowards(steer, m.x * steerMax, 140f * dt);
        float yawRate = Speed / wheelBase * Mathf.Tan(steer * Mathf.Deg2Rad) * Mathf.Rad2Deg;
        rb.MoveRotation(Quaternion.Euler(0, rb.rotation.eulerAngles.y + yawRate * dt, 0));
        rb.SetVelocity(transform.forward * Speed);
        rb.angularVelocity = Vector3.zero;
    }

    void Update()
    {
        spin += Speed / 0.36f * Mathf.Rad2Deg * Time.deltaTime;
        for (int i = 0; i < front.Length; i++) front[i].localRotation = Quaternion.Euler(0, steer, 0) * frontRest[i] * Quaternion.Euler(spin, 0, 0);
        for (int i = 0; i < back.Length; i++) back[i].localRotation = backRest[i] * Quaternion.Euler(spin, 0, 0);
    }
}
