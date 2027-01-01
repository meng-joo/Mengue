using UnityEditor;
using UnityEngine;

/// <summary>
/// Assets/Resources/PixelFx 의 그림은 픽셀 이펙트의 프레임 띠다 (Fx.Play 가 읽는다).
/// 들여올 때 흐려지거나, 압축으로 뭉개지거나, 크기가 2의 거듭제곱으로 바뀌지 않게 설정을 맞춘다.
/// 그 폴더에 새 띠를 넣으면 저절로 적용된다.
/// </summary>
public class PixelFxImport : AssetPostprocessor
{
    private const string Folder = "Assets/Resources/PixelFx/";

    private void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith(Folder)) return;

        TextureImporter importer = (TextureImporter)assetImporter;
        importer.textureType = TextureImporterType.Default;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.mipmapEnabled = false;
        importer.filterMode = FilterMode.Point;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.alphaIsTransparency = true;
        importer.sRGBTexture = true;
    }
}
