using UnityEditor;
using UnityEngine;

/// <summary>
/// Assets/Resources/PixelFx 의 그림은 픽셀 이펙트의 프레임 띠다 (Fx.Play 가 읽는다).
/// 들여올 때 흐려지거나, 압축으로 뭉개지거나, 크기가 2의 거듭제곱으로 바뀌지 않게 설정을 맞춘다.
/// 그 폴더에 새 띠를 넣으면 저절로 적용된다.
/// Assets/Resources/GearArt 에 넣는 아이템 그림과 EnemyArt 에 넣는 적의 얼굴도 여기서 맞춘다 (스프라이트, Pixels Per Unit 64).
/// </summary>
public class PixelFxImport : AssetPostprocessor
{
    private const string Folder = "Assets/Resources/PixelFx/";
    private const string GearFolder = "Assets/Resources/" + GearArt.Folder;
    private const string EnemyFolder = "Assets/Resources/" + EnemyArt.Folder;

    private void OnPreprocessTexture()
    {
        bool sprite = assetPath.StartsWith(GearFolder) || assetPath.StartsWith(EnemyFolder);
        if (!sprite && !assetPath.StartsWith(Folder)) return;

        TextureImporter importer = (TextureImporter)assetImporter;
        importer.textureType = sprite ? TextureImporterType.Sprite : TextureImporterType.Default;
        if (sprite)
        {
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = UiKit.SpritePixelsPerUnit;
        }
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.mipmapEnabled = false;
        importer.filterMode = FilterMode.Point;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.alphaIsTransparency = true;
        importer.sRGBTexture = true;
    }
}
