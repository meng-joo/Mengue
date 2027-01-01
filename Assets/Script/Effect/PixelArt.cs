using UnityEngine;

/// <summary>
/// 글자로 그린 작은 픽셀 그림을 스프라이트로 만든다. (그림 파일 없이 아이콘을 만들 때)
/// 줄 하나가 가로 한 줄이고, '.' 은 빈칸, '1'~'9' 는 팔레트의 색 번호다.
/// </summary>
public static class PixelArt
{
    private static Sprite _heart;
    private static Sprite _coin;

    public static Sprite Make(string[] rows, params Color[] palette)
    {
        int height = rows.Length;
        int width = rows[0].Length;

        Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
        texture.filterMode = FilterMode.Point;
        texture.wrapMode = TextureWrapMode.Clamp;

        Color32[] pixels = new Color32[width * height];
        for (int y = 0; y < height; y++)
        {
            string row = rows[height - 1 - y];      // 텍스처는 아래에서 위로
            for (int x = 0; x < width; x++)
            {
                char c = x < row.Length ? row[x] : '.';
                int index = c - '1';
                pixels[y * width + x] = index >= 0 && index < palette.Length ? (Color32)palette[index] : new Color32(0, 0, 0, 0);
            }
        }

        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        return Sprite.Create(texture, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), height, 0, SpriteMeshType.FullRect);
    }

    /// <summary>체력 표시의 하트.</summary>
    public static Sprite Heart
    {
        get
        {
            if (_heart == null)
            {
                _heart = Make(new[]
                {
                    ".22...22.",
                    "2112.2112",
                    "211121112",
                    "211111112",
                    ".2111112.",
                    "..21112..",
                    "...212...",
                    "....2....",
                }, new Color(0.95f, 0.3f, 0.38f, 1f), new Color(0.55f, 0.1f, 0.18f, 1f));
            }
            return _heart;
        }
    }

    /// <summary>돈 표시의 동전.</summary>
    public static Sprite Coin
    {
        get
        {
            if (_coin == null)
            {
                _coin = Make(new[]
                {
                    "..2222..",
                    ".211112.",
                    "21133112",
                    "21311112",
                    "21311112",
                    "21133112",
                    ".211112.",
                    "..2222..",
                }, new Color(1f, 0.78f, 0.15f, 1f), new Color(0.6f, 0.4f, 0.05f, 1f), new Color(1f, 0.93f, 0.6f, 1f));
            }
            return _coin;
        }
    }
}
