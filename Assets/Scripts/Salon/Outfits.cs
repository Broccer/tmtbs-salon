using UnityEngine;

public enum Outfit { None, Father, Mother, Friend }

/// <summary>
/// Evdeki aile karakterlerini oyuncudan ve birbirinden ayırır: elimizde üç Mixamo modeli var, baba / arkadaş /
/// oyuncu aynı modeli paylaşabiliyor. Kemiklere küçük aksesuarlar takılır ve boy-en oranı biraz değişir:
///  - Baba: kır saç, bıyık, gözlük, biraz daha iri.
///  - Anne: topuz, önlük, biraz daha kısa.
///  - Arkadaş: kırmızı şapka, sırt çantası, biraz daha ince.
/// Aksesuarlar modelin altında durur; model uzaklaşıp vekile dönünce birlikte silinir.
/// </summary>
public static class Outfits
{
    static Material grey, dark, black, red, apron, navy, lens;

    static void Mats()
    {
        if (grey != null) return;
        grey = Gfx.Lit(new Color(0.72f, 0.72f, 0.70f), 0.15f);
        dark = Gfx.Lit(new Color(0.22f, 0.16f, 0.12f), 0.15f);
        black = Gfx.Lit(new Color(0.05f, 0.05f, 0.06f), 0.6f);
        red = Gfx.Lit(new Color(0.80f, 0.12f, 0.12f), 0.25f);
        apron = Gfx.Lit(new Color(0.93f, 0.55f, 0.62f), 0.1f);
        navy = Gfx.Lit(new Color(0.12f, 0.20f, 0.38f), 0.2f);
        lens = Gfx.Lit(new Color(0.55f, 0.75f, 0.85f), 0.9f);
    }

    public static void Dress(Transform owner, Outfit o)
    {
        var root = owner.Find("Gorunum");
        if (root == null) return;
        Mats();
        var head = Bone(root, "Head");
        var chest = Bone(root, "Spine2") ?? Bone(root, "Spine1");
        var hips = Bone(root, "Hips");
        switch (o)
        {
            case Outfit.Father:
                root.localScale = new Vector3(1.08f, 1.03f, 1.08f);
                if (head)
                {
                    Add(owner, head, PrimitiveType.Sphere, new Vector3(0, 0.195f, -0.03f), new Vector3(0.2f, 0.1f, 0.21f), grey);      // kır saç
                    Add(owner, head, PrimitiveType.Cube, new Vector3(0, 0.05f, 0.128f), new Vector3(0.08f, 0.02f, 0.03f), grey);     // bıyık
                    foreach (float s in new[] { -1f, 1f })
                        Add(owner, head, PrimitiveType.Cube, new Vector3(s * 0.037f, 0.095f, 0.138f), new Vector3(0.048f, 0.034f, 0.008f), lens);
                    Add(owner, head, PrimitiveType.Cube, new Vector3(0, 0.112f, 0.14f), new Vector3(0.14f, 0.01f, 0.01f), black);     // gözlük çerçevesi
                }
                break;
            case Outfit.Mother:
                root.localScale = new Vector3(1f, 0.96f, 1f);
                if (head) Add(owner, head, PrimitiveType.Sphere, new Vector3(0, 0.17f, -0.12f), Vector3.one * 0.11f, dark);             // topuz
                if (hips) Add(owner, hips, PrimitiveType.Cube, new Vector3(0, 0.02f, 0.12f), new Vector3(0.32f, 0.5f, 0.015f), apron); // önlük
                if (chest) Add(owner, chest, PrimitiveType.Cube, new Vector3(0, 0.0f, 0.13f), new Vector3(0.2f, 0.18f, 0.012f), apron);
                break;
            case Outfit.Friend:
                root.localScale = new Vector3(0.94f, 0.97f, 0.94f);
                if (head)
                {
                    Add(owner, head, PrimitiveType.Sphere, new Vector3(0, 0.172f, -0.01f), new Vector3(0.21f, 0.11f, 0.22f), red);     // şapka
                    Add(owner, head, PrimitiveType.Cube, new Vector3(0, 0.15f, 0.125f), new Vector3(0.18f, 0.014f, 0.11f), red);     // siper
                }
                if (chest) Add(owner, chest, PrimitiveType.Cube, new Vector3(0, -0.06f, -0.17f), new Vector3(0.3f, 0.38f, 0.14f), navy); // çanta
                break;
        }
    }

    /// <summary>Aksesuarı kemiğin konumuna, karakterin yönünde (yerel ofset karakter eksenlerinde) takar.</summary>
    static void Add(Transform owner, Transform bone, PrimitiveType type, Vector3 offset, Vector3 size, Material mat)
    {
        var g = GameObject.CreatePrimitive(type);
        Object.Destroy(g.GetComponent<Collider>());
        g.name = "Aksesuar";
        g.layer = 2;
        var r = g.GetComponent<Renderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        float k = owner.lossyScale.y;
        g.transform.SetPositionAndRotation(bone.position + owner.rotation * (offset * k), owner.rotation);
        g.transform.localScale = size * k;
        g.transform.SetParent(bone, true);
    }

    static Transform Bone(Transform t, string suffix)
    {
        if (t.name.EndsWith(":" + suffix) || t.name == suffix) return t;
        for (int i = 0; i < t.childCount; i++)
        {
            var b = Bone(t.GetChild(i), suffix);
            if (b != null) return b;
        }
        return null;
    }
}
