using UnityEditor;
using UnityEngine;

// Apply to every future generated material import, not only manual repair runs.
public sealed class GeneratedTextureImportPolicy : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith("Assets/Resources/Textures/Generated/") || !assetPath.EndsWith(".png")) return;
        var importer = (TextureImporter)assetImporter;
        bool normal = assetPath.EndsWith("_normal.png");
        bool data = normal || assetPath.EndsWith("_relief.png") || assetPath.EndsWith("_roughness.png") || assetPath.EndsWith("_ao.png") || assetPath.EndsWith("_height.png");
        importer.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
        importer.sRGBTexture = !data;
        // Unity treats this as a ceiling, not a target. Keep larger originals intact.
        importer.maxTextureSize = 16384;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.mipmapEnabled = true;
        importer.filterMode = FilterMode.Trilinear;
        importer.anisoLevel = 8;
        importer.wrapMode = TextureWrapMode.Repeat;
        importer.textureCompression = TextureImporterCompression.CompressedHQ;
        importer.ClearPlatformTextureSettings("Standalone");
    }
}
