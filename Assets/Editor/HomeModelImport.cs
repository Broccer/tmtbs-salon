using UnityEditor;

/// <summary>
/// Evdeki hazır eşyalar (Poly Haven, CC0): Resources/Ev/&lt;ad&gt;/&lt;ad&gt;.fbx + textures/*_diff_1k.jpg.
/// Animasyon/malzeme/kamera alınmaz; malzemeyi HomeModels çalışma anında renk dokusundan kurar.
/// Dokular telefon için 512 px'e indirilir.
/// </summary>
public class HomeModelImport : AssetPostprocessor
{
    const string Dir = "Assets/Resources/Ev/";

    void OnPreprocessModel()
    {
        if (!assetPath.StartsWith(Dir)) return;
        var mi = (ModelImporter)assetImporter;
        mi.animationType = ModelImporterAnimationType.None;
        mi.importAnimation = false;
        mi.importCameras = false;
        mi.importLights = false;
        mi.importBlendShapes = false;
        mi.materialImportMode = ModelImporterMaterialImportMode.None;
        mi.meshCompression = ModelImporterMeshCompression.Medium;
        mi.isReadable = false;
    }

    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith(Dir)) return;
        var ti = (TextureImporter)assetImporter;
        ti.maxTextureSize = 512;
        ti.mipmapEnabled = true;
        ti.alphaIsTransparency = assetPath.EndsWith(".png");
    }
}
