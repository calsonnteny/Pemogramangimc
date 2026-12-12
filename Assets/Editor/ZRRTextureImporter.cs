#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

/// Otomatis mengatur import setting semua gambar di Assets/Resources/ZRR
/// (tanpa kompresi, tanpa resize NPOT, pixel art memakai Point filter).
public class ZRRTextureImporter : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if (!assetPath.Contains("/Resources/ZRR/")) return;
        var ti = (TextureImporter)assetImporter;
        ti.textureType = TextureImporterType.Sprite;
        ti.spriteImportMode = SpriteImportMode.Single;
        ti.spritePixelsPerUnit = 100f;
        ti.mipmapEnabled = false;
        ti.alphaIsTransparency = true;
        ti.textureCompression = TextureImporterCompression.Uncompressed;
        ti.maxTextureSize = 4096;
        ti.wrapMode = TextureWrapMode.Clamp;
        ti.filterMode = assetPath.Contains("/Cars/") ? FilterMode.Point : FilterMode.Bilinear;
        ti.isReadable = false;
    }
}
#endif
