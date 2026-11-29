using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Evdeki hazır gerçekçi eşyalar (Poly Haven, CC0): Resources/Ev/&lt;ad&gt;/&lt;ad&gt;.fbx.
/// Model, verilen noktaya tabanı yere, ortası noktaya gelecek şekilde konur; istenirse en geniş yatay ölçüsü
/// <c>fit</c> metreye ölçeklenir. Malzeme renk dokusundan (…_diff_1k) kurulur. Model yoksa null döner
/// (çağıran kutu çizime geri düşebilir).
/// </summary>
public static class HomeModels
{
    static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();

    public static Transform Place(string id, Transform parent, Vector3 localPos, float yaw, float fit = 0f, bool collider = true)
    {
        var prefab = Resources.Load<GameObject>("Ev/" + id + "/" + id);
        if (prefab == null) return null;
        var holder = new GameObject(id).transform;
        holder.SetParent(parent, false);
        holder.localPosition = localPos;
        holder.localRotation = Quaternion.Euler(0, yaw, 0);
        var go = Object.Instantiate(prefab, holder, false);
        go.name = "Model";

        var m = Mat(id);
        foreach (var r in go.GetComponentsInChildren<Renderer>())
        {
            var arr = new Material[Mathf.Max(1, r.sharedMaterials.Length)];
            for (int i = 0; i < arr.Length; i++) arr[i] = m;
            r.sharedMaterials = arr;
        }

        var b = LocalBounds(holder);
        if (fit > 0f)
        {
            float w = Mathf.Max(b.size.x, b.size.z);
            if (w > 0.001f) go.transform.localScale *= fit / w;
            b = LocalBounds(holder);
        }
        go.transform.localPosition -= new Vector3(b.center.x, b.min.y, b.center.z);
        if (collider)
        {
            b = LocalBounds(holder);
            var bc = holder.gameObject.AddComponent<BoxCollider>();
            bc.center = b.center;
            bc.size = b.size;
        }
        return holder;
    }

    /// <summary>Modelin tutucu (holder) uzayındaki boyutu.</summary>
    public static Vector3 Size(Transform holder) => holder != null ? LocalBounds(holder).size : Vector3.zero;

    static Material Mat(string id)
    {
        if (mats.TryGetValue(id, out var m)) return m;
        m = new Material(Gfx.Lit(Color.white, 0.25f));
        foreach (var t in Resources.LoadAll<Texture2D>("Ev/" + id))
            if (t.name.ToLowerInvariant().Contains("_diff")) { m.mainTexture = t; break; }
        mats[id] = m;
        return m;
    }

    static Bounds LocalBounds(Transform holder)
    {
        bool any = false;
        var b = new Bounds();
        foreach (var mf in holder.GetComponentsInChildren<MeshFilter>())
        {
            if (mf.sharedMesh == null) continue;
            var mb = mf.sharedMesh.bounds;
            var c = mb.center; var e = mb.extents;
            for (int i = 0; i < 8; i++)
            {
                var corner = c + Vector3.Scale(e, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                var p = holder.InverseTransformPoint(mf.transform.TransformPoint(corner));
                if (!any) { b = new Bounds(p, Vector3.zero); any = true; }
                else b.Encapsulate(p);
            }
        }
        return b;
    }
}
