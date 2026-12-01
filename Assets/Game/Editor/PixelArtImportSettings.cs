// Assets/Game/Art 안의 그림은 자동으로 "도트 그림" 설정(Point 필터, 압축 없음)으로 가져옵니다.
using UnityEditor;
using UnityEngine;

public class PixelArtImportSettings : AssetPostprocessor
{
    public const string ArtFolder = "Assets/Game/Art";
    public const string HowToFolder = "Assets/Game/Resources/HowTo";

    // HD 리마스터 그림: 2배 해상도라 PPU 8 (화면에 보이는 크기는 예전과 같음)
    // fx_ 효과 그림과 ui_white 는 원래 크기 그대로(PPU 4)
    public static bool IsHD(string path)
    {
        string f = System.IO.Path.GetFileNameWithoutExtension(path);
        return !(f.StartsWith("fx_") || f == "ui_white");
    }

    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith(ArtFolder) && !assetPath.StartsWith(HowToFolder)) return;
        Apply((TextureImporter)assetImporter, assetPath);
    }

    void OnPreprocessAsset()
    {
        if (assetPath.StartsWith("Assets/Game/Fonts") && assetImporter is TrueTypeFontImporter f)
        {
            f.fontTextureCase = FontTextureCase.Dynamic;
            f.fontRenderingMode = FontRenderingMode.HintedRaster;
        }
    }

    public static bool Apply(TextureImporter ti, string path)
    {
        bool noise = path.Contains("fx_noise");
        bool changed = ti.textureType != TextureImporterType.Sprite
                       || ti.filterMode != FilterMode.Point
                       || ti.textureCompression != TextureImporterCompression.Uncompressed
                       || ti.mipmapEnabled
                       || (noise && ti.wrapMode != TextureWrapMode.Repeat)
                       || ti.spritePixelsPerUnit != (IsHD(path) ? 8 : 4);
        ti.textureType = TextureImporterType.Sprite;
        ti.spriteImportMode = SpriteImportMode.Single;
        ti.filterMode = FilterMode.Point;
        ti.textureCompression = TextureImporterCompression.Uncompressed;
        ti.mipmapEnabled = false;
        ti.alphaIsTransparency = true;
        ti.spritePixelsPerUnit = IsHD(path) ? 8 : 4;
        ti.wrapMode = noise ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
        return changed;
    }
}
