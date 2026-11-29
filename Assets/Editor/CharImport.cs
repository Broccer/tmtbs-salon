using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

/// <summary>
/// Mixamo karakterleri ve animasyonları:
///  - Resources/Characters/*.fbx ve Resources/Anims/*.fbx Humanoid olarak içe alınır.
///  - Animasyonlar döngülü, kök hareketi gövdeye gömülü (yerinde) olur.
///  - Karakter dokuları CharTex/ altına çıkarılır ve 512 px'e küçültülür (WebGL boyutu için).
///  - Resources/Borsaci.controller: Durum (0 bekle, 1 yürü, 2 otur, 3 konuş) parametreli animatör.
/// </summary>
public class CharImport : AssetPostprocessor
{
    const string CharDir = "Assets/Resources/Characters";
    const string AnimDir = "Assets/Resources/Anims";
    const string TexDir = "Assets/CharTex";
    public const string ControllerPath = "Assets/Resources/Borsaci.controller";

    void OnPreprocessModel()
    {
        if (!assetPath.StartsWith(CharDir) && !assetPath.StartsWith(AnimDir)) return;
        var mi = (ModelImporter)assetImporter;
        mi.animationType = ModelImporterAnimationType.Human;
        mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        mi.importCameras = false;
        mi.importLights = false;
        mi.importBlendShapes = false;
        mi.meshCompression = ModelImporterMeshCompression.Medium;
        mi.optimizeGameObjects = false;
        bool anim = assetPath.StartsWith(AnimDir);
        mi.importAnimation = anim;
        mi.materialImportMode = anim ? ModelImporterMaterialImportMode.None : ModelImporterMaterialImportMode.ImportViaMaterialDescription;
    }

    void OnPreprocessAnimation()
    {
        if (!assetPath.StartsWith(AnimDir)) return;
        var mi = (ModelImporter)assetImporter;
        var clips = mi.defaultClipAnimations;
        if (clips == null || clips.Length == 0) return;
        string name = Path.GetFileNameWithoutExtension(assetPath);
        foreach (var c in clips)
        {
            c.name = name;
            bool once = name == "Waking" || name == "StandUp";   // uyanış klipleri tek sefer, gövde yerinde
            c.loopTime = !once;
            c.loopPose = !once;
            c.lockRootRotation = true;
            c.keepOriginalOrientation = true;
            c.lockRootHeightY = true;
            c.keepOriginalPositionY = true;
            c.heightFromFeet = false;
            c.lockRootPositionXZ = !once;
            c.keepOriginalPositionXZ = true;
        }
        mi.clipAnimations = clips.Take(1).ToArray();
    }

    /// <summary>
    /// Mixamo FBX malzemeleri dokusuz geliyordu (karakterler beyaz heykel gibiydi). Çıkarılmış dokuları bağla:
    /// "Ch33_body" → CharTex/&lt;ad&gt;/Ch33_1001_Diffuse.png, "Ch33_hair" → Ch33_1002_Diffuse.png (+ normal).
    /// </summary>
    public override int GetPostprocessOrder() => 1000;   // Unity'nin malzeme tanımı adımından SONRA çalış

    void OnPreprocessMaterialDescription(UnityEditor.AssetImporters.MaterialDescription d, Material m, AnimationClip[] a) => BindCharTextures(m);
    void OnPostprocessMaterial(Material m) => BindCharTextures(m);

    void BindCharTextures(Material m)
    {
        if (!assetPath.StartsWith(CharDir)) return;
        string dir = TexDir + "/" + Path.GetFileNameWithoutExtension(assetPath);
        int us = m.name.IndexOf('_');
        if (us <= 0 || !Directory.Exists(dir)) return;
        string prefix = m.name.Substring(0, us);
        string part = m.name.ToLowerInvariant().Contains("hair") ? "1002" : "1001";
        var diff = AssetDatabase.LoadAssetAtPath<Texture2D>($"{dir}/{prefix}_{part}_Diffuse.png");
        if (diff == null) return;
        m.mainTexture = diff;
        m.color = Color.white;
        var nor = AssetDatabase.LoadAssetAtPath<Texture2D>($"{dir}/{prefix}_{part}_Normal.png");
        if (nor != null && m.HasProperty("_BumpMap")) { m.SetTexture("_BumpMap", nor); m.EnableKeyword("_NORMALMAP"); }
        if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", 0.25f);
        if (part == "1002" && m.HasProperty("_Mode"))
        {
            // saç: kesme saydamlık (Standard "Cutout")
            m.SetFloat("_Mode", 1f);
            m.SetFloat("_Cutoff", 0.45f);
            m.EnableKeyword("_ALPHATEST_ON");
            m.renderQueue = 2450;
        }
    }

    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith(TexDir)) return;
        var ti = (TextureImporter)assetImporter;
        ti.maxTextureSize = 512;
        ti.textureCompression = TextureImporterCompression.Compressed;
        ti.mipmapEnabled = true;
        if (assetPath.ToLowerInvariant().Contains("normal")) ti.textureType = TextureImporterType.NormalMap;
    }

    /// <summary>Derlemeden önce: dokuları dışarı çıkar, animatörü kur.</summary>
    public static void Prepare()
    {
        if (!Directory.Exists(CharDir)) return;
        foreach (var f in Directory.GetFiles(CharDir, "*.fbx"))
        {
            string p = f.Replace('\\', '/');
            string dir = TexDir + "/" + Path.GetFileNameWithoutExtension(p);
            if (Directory.Exists(dir) && Directory.GetFiles(dir).Length > 0) continue;
            Directory.CreateDirectory(dir);
            var mi = AssetImporter.GetAtPath(p) as ModelImporter;
            if (mi == null) continue;
            try
            {
                mi.ExtractTextures(dir);
                AssetDatabase.Refresh();
                AssetDatabase.ImportAsset(p, ImportAssetOptions.ForceUpdate);
                Debug.Log("Karakter dokuları çıkarıldı: " + p);
            }
            catch (System.Exception e) { Debug.LogWarning("Doku çıkarılamadı " + p + ": " + e.Message); }
        }
        BuildController();
    }

    static AnimationClip Clip(string name)
    {
        return AssetDatabase.LoadAllAssetsAtPath(AnimDir + "/" + name + ".fbx")
            .OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__preview__"));
    }

    static void BuildController()
    {
        var idle = Clip("Idle");
        var walk = Clip("Walking");
        var sit = Clip("Sitting");
        var talk = Clip("Talking");
        if (idle == null) { Debug.LogWarning("Idle animasyonu yok; animatör kurulmadı."); return; }
        if (File.Exists(ControllerPath)) AssetDatabase.DeleteAsset(ControllerPath);
        var ac = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
        ac.AddParameter("Durum", AnimatorControllerParameterType.Int);
        ac.AddParameter("Hiz", AnimatorControllerParameterType.Float);
        var sm = ac.layers[0].stateMachine;
        AnimationClip[] clips = { idle, walk ?? idle, sit ?? idle, talk ?? idle };
        string[] names = { "Bekle", "Yuru", "Otur", "Konus" };
        for (int i = 0; i < clips.Length; i++)
        {
            var st = sm.AddState(names[i], new Vector3(300, 60 * i, 0));
            st.motion = clips[i];
            if (i == 1) { st.speedParameter = "Hiz"; st.speedParameterActive = true; }
            if (i == 0) sm.defaultState = st;
            var tr = sm.AddAnyStateTransition(st);
            tr.AddCondition(AnimatorConditionMode.Equals, i, "Durum");
            tr.duration = 0.18f;
            tr.hasExitTime = false;
            tr.canTransitionToSelf = false;
        }
        // Evde uyanış: 6 Yat = Laying Sleeping (döngülü), 4 Uyan = Waking, 5 Kalk = oturuştan kalkma (tek sefer)
        var wake = Clip("Waking");
        var stand = Clip("StandUp");
        void Once(string n, AnimationClip c, int durum, float speed, int row)
        {
            if (c == null) return;
            var st = sm.AddState(n, new Vector3(300, 60 * row, 0));
            st.motion = c;
            st.speed = speed;
            var tr = sm.AddAnyStateTransition(st);
            tr.AddCondition(AnimatorConditionMode.Equals, durum, "Durum");
            tr.duration = durum == 6 ? 0f : durum == 4 ? 0.6f : 0.2f;   // uyurken doğrulmaya yumuşak geçiş
            tr.hasExitTime = false;
            tr.canTransitionToSelf = false;
        }
        Once("Uyan", wake, 4, 1f, 4);
        Once("Kalk", stand, 5, 1.25f, 5);
        var sleep = Clip("Sleeping");
        Once("Yat", sleep ?? wake, 6, sleep != null ? 1f : 0f, 6);   // yatakta uyur (Laying Sleeping, döngülü)
        // IK geçişi: karakter kapı/gardrop koluna elini uzatır (HandReach, OnAnimatorIK).
        var layers = ac.layers;
        layers[0].iKPass = true;
        ac.layers = layers;
        AssetDatabase.SaveAssets();
        Debug.Log("Animatör kuruldu: " + ControllerPath);
    }
}
