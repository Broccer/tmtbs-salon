using UnityEditor;
using UnityEngine;

/// <summary>
/// Kenney (CC0) modelleri: Resources/Arac (galerideki sürülebilir arabalar, colormap dokulu) ve
/// Resources/Doga (orman: ağaç, çalı, kaya; malzeme renkleri FBX'ten). Animasyon/kamera/ışık alınmaz.
/// Doğa modelleri çalışma anında statik birleştirme için okunabilir tutulur.
/// </summary>
public class VehicleImport : AssetPostprocessor
{
    const string Cars = "Assets/Resources/Arac/";
    const string Nature = "Assets/Resources/Doga/";

    void OnPreprocessModel()
    {
        bool car = assetPath.StartsWith(Cars), nat = assetPath.StartsWith(Nature);
        if (!car && !nat) return;
        var mi = (ModelImporter)assetImporter;
        mi.animationType = ModelImporterAnimationType.None;
        mi.importAnimation = false;
        mi.importCameras = false;
        mi.importLights = false;
        mi.importBlendShapes = false;
        mi.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
        mi.materialSearch = ModelImporterMaterialSearch.Local;
        mi.meshCompression = ModelImporterMeshCompression.Low;
        mi.isReadable = nat;
    }

    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith(Cars)) return;
        var ti = (TextureImporter)assetImporter;
        // renk paleti dokusu: kenarlarda renk taşmasın
        ti.filterMode = FilterMode.Point;
        ti.mipmapEnabled = false;
        ti.textureCompression = TextureImporterCompression.Uncompressed;
    }
}
