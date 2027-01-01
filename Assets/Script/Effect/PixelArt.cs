using UnityEngine;

/// <summary>
/// 글자로 그린 작은 픽셀 그림을 스프라이트로 만든다. (그림 파일 없이 아이콘을 만들 때)
/// 줄 하나가 가로 한 줄이고, '.' 은 빈칸, '1'~'9' 는 팔레트의 색 번호다.
/// </summary>
public static class PixelArt
{
    private static Sprite _heart;
    private static Sprite _coin;
    private static Sprite _chest;
    private static Sprite _clover;
    private static Sprite _question;
    private static Sprite _skull;
    private static Sprite _scroll;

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

    #region 특수 칸의 아이콘 (SpecialTiles)
    /// <summary>상자 칸.</summary>
    public static Sprite Chest
    {
        get
        {
            if (_chest == null)
            {
                _chest = Make(new[]
                {
                    ".11111111.",
                    "1222222221",
                    "1222332221",
                    "1111331111",
                    "1222332221",
                    "1222222221",
                    "1222222221",
                    ".11111111.",
                }, new Color(0.38f, 0.22f, 0.05f, 1f), new Color(1f, 0.75f, 0.2f, 1f), new Color(1f, 0.96f, 0.65f, 1f));
            }
            return _chest;
        }
    }

    /// <summary>행운 칸 (네 잎 클로버).</summary>
    public static Sprite Clover
    {
        get
        {
            if (_clover == null)
            {
                _clover = Make(new[]
                {
                    ".11...11.",
                    "1221.1221",
                    "12221222.",
                    ".1222221.",
                    "...121...",
                    ".1222221.",
                    "12221222.",
                    "1221.1221",
                    ".11...11.",
                }, new Color(0.08f, 0.4f, 0.15f, 1f), new Color(0.4f, 1f, 0.5f, 1f));
            }
            return _clover;
        }
    }

    /// <summary>이벤트 칸 (물음표).</summary>
    public static Sprite Question
    {
        get
        {
            if (_question == null)
            {
                _question = Make(new[]
                {
                    ".11111.",
                    "11...11",
                    ".....11",
                    "....11.",
                    "...11..",
                    "...11..",
                    ".......",
                    "...11..",
                    "...11..",
                }, new Color(0.55f, 0.9f, 1f, 1f));
            }
            return _question;
        }
    }

    /// <summary>보스 칸 (해골).</summary>
    public static Sprite Skull
    {
        get
        {
            if (_skull == null)
            {
                _skull = Make(new[]
                {
                    ".1111111.",
                    "111111111",
                    "112211221",
                    "112211221",
                    "111111111",
                    "1111.1111",
                    ".1111111.",
                    ".1.1.1.1.",
                    ".1.1.1.1.",
                }, new Color(0.93f, 0.85f, 1f, 1f), new Color(0.3f, 0.08f, 0.45f, 1f));
            }
            return _skull;
        }
    }

    /// <summary>의뢰 게시판 (글이 적힌 종이).</summary>
    public static Sprite Scroll
    {
        get
        {
            if (_scroll == null)
            {
                _scroll = Make(new[]
                {
                    "111111111",
                    "122222221",
                    "121111121",
                    "122222221",
                    "121111121",
                    "122222221",
                    "121112221",
                    "122222221",
                    "111111111",
                }, new Color(0.55f, 0.25f, 0.38f, 1f), new Color(1f, 0.9f, 0.93f, 1f));
            }
            return _scroll;
        }
    }
    #endregion
}
