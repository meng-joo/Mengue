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
    private static Sprite _sword;
    private static Sprite _shield;
    private static Sprite _plus;
    private static Sprite _drop;
    private static Sprite _poison;
    private static Sprite _spike;
    private static Sprite _bubble;
    private static Sprite _dash;
    private static Sprite _crown;
    private static Sprite _star;
    private static Sprite _up;
    private static Sprite _zap;
    private static Sprite _boot, _bootUp;
    private static Sprite _lock;
    private static Sprite _sleep, _snow, _flame;
    private static Sprite _speaker, _speakerOff;
    private static Sprite _hammer, _target, _book, _stick, _dummy;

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

    /// <summary>집의 대자보 (글이 적힌 종이).</summary>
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

    /// <summary>집의 대장간 (망치).</summary>
    public static Sprite Hammer
    {
        get
        {
            if (_hammer == null)
            {
                _hammer = Make(new[]
                {
                    ".111111111.",
                    "12222222221",
                    "12222222221",
                    "12222222221",
                    ".111131111.",
                    "....131....",
                    "....131....",
                    "....131....",
                    "....131....",
                    "....131....",
                    "....111....",
                }, new Color(0.35f, 0.16f, 0.06f, 1f), new Color(1f, 0.6f, 0.24f, 1f), new Color(1f, 0.89f, 0.69f, 1f));
            }
            return _hammer;
        }
    }

    /// <summary>집의 훈련장 (과녁. 막기 고리처럼 생겼다).</summary>
    public static Sprite Target
    {
        get
        {
            if (_target == null)
            {
                _target = Make(new[]
                {
                    "...11111...",
                    ".112222211.",
                    ".123333321.",
                    "12331113321",
                    "12313331321",
                    "12313231321",
                    "12313331321",
                    "12331113321",
                    ".123333321.",
                    ".112222211.",
                    "...11111...",
                }, new Color(0.05f, 0.29f, 0.27f, 1f), new Color(0.36f, 0.94f, 0.86f, 1f), Color.white);
            }
            return _target;
        }
    }

    /// <summary>집의 도감 (펼친 책).</summary>
    public static Sprite Book
    {
        get
        {
            if (_book == null)
            {
                _book = Make(new[]
                {
                    ".1111.1111.",
                    "12222122221",
                    "12332123321",
                    "12222122221",
                    "12332123321",
                    "12222122221",
                    "12332123321",
                    "12222122221",
                    "11111211111",
                    "....111....",
                }, new Color(0.17f, 0.18f, 0.48f, 1f), new Color(0.9f, 0.91f, 1f, 1f), new Color(0.56f, 0.59f, 1f, 1f));
            }
            return _book;
        }
    }

    /// <summary>집의 오락실 (조이스틱).</summary>
    public static Sprite Stick
    {
        get
        {
            if (_stick == null)
            {
                _stick = Make(new[]
                {
                    "...1111....",
                    "..133331...",
                    "..133331...",
                    "...1111....",
                    "....11.....",
                    "....11.....",
                    ".111111111.",
                    "12222222221",
                    "12222232321",
                    "12222222221",
                    ".111111111.",
                }, new Color(0.27f, 0.13f, 0.43f, 1f), new Color(0.84f, 0.55f, 1f, 1f), new Color(1f, 0.42f, 0.54f, 1f));
            }
            return _stick;
        }
    }

    /// <summary>훈련장의 허수아비.</summary>
    public static Sprite Dummy
    {
        get
        {
            if (_dummy == null)
            {
                _dummy = Make(new[]
                {
                    "....11111....",
                    "...1222221...",
                    "..123222321..",
                    "..122222221..",
                    "..122333221..",
                    "...1222221...",
                    "....11211....",
                    ".11111211111.",
                    "1222222222221",
                    ".11111211111.",
                    ".....121.....",
                    ".....121.....",
                    "....12221....",
                    "...1222221...",
                    "...1111111...",
                }, new Color(0.35f, 0.23f, 0.06f, 1f), new Color(0.91f, 0.75f, 0.44f, 1f), new Color(0.35f, 0.23f, 0.06f, 1f));
            }
            return _dummy;
        }
    }
    #endregion

    #region 캐릭터의 얼굴 (16x16. 몸에 입히는 그림이자 선택 화면의 초상. 바탕은 검정, 1 = 그 캐릭터의 색, 2 = 포인트 색)
    private static readonly string[][] _faceRows =
    {
        new[]     // 맹그 (2022년의 얼굴 그대로)
        {
            "................",
            "..111111111111..",
            ".11..........11.",
            ".1............1.",
            ".1............1.",
            ".1............1.",
            ".1............1.",
            ".1............1.",
            ".1...11..11...1.",
            ".1...1...1....1.",
            ".1...11..11...1.",
            ".1.1........1.1.",
            ".1..11111111..1.",
            ".11..........11.",
            "..111111111111..",
            "................",
        },
        new[]     // 돌맹 (직접 그린 Assets/Image/Mengue_Player_DolMeng.png 을 그대로 옮긴 것)
        {
            "................",
            "..111111111111..",
            ".11111111111111.",
            ".111........111.",
            ".11..........11.",
            ".11..........11.",
            ".11.11....11.11.",
            ".11.11....11.11.",
            ".11..........11.",
            ".11..........11.",
            ".11....11....11.",
            ".11..........11.",
            ".111........111.",
            ".11111111111111.",
            "..111111111111..",
            "................",
        },
        new[]     // 날쌩이: 치켜뜬 눈, 비죽 웃는 입
        {
            "................",
            "..111111111111..",
            ".11..........11.",
            ".1............1.",
            ".1............1.",
            ".1..1......1..1.",
            ".1...1....1...1.",
            ".1....1..1....1.",
            ".1............1.",
            ".1............1.",
            ".1.....111....1.",
            ".1....1.......1.",
            ".1............1.",
            ".11..........11.",
            "..111111111111..",
            "................",
        },
        new[]     // 부자맨: 금빛 눈, 이를 드러낸 웃음
        {
            "................",
            "..111111111111..",
            ".11..........11.",
            ".1............1.",
            ".1............1.",
            ".1............1.",
            ".1...22..22...1.",
            ".1...22..22...1.",
            ".1............1.",
            ".1.1........1.1.",
            ".1.1111111111.1.",
            ".1..1.1..1.1..1.",
            ".1...111111...1.",
            ".11..........11.",
            "..111111111111..",
            "................",
        },
        new[]     // 레이첼 모건: 리본, 속눈썹
        {
            "................",
            "..111122.22111..",
            ".11...22222..11.",
            ".1....22.22...1.",
            ".1............1.",
            ".1............1.",
            ".1..1.1..1.1..1.",
            ".1...11..11...1.",
            ".1...11..11...1.",
            ".1............1.",
            ".1............1.",
            ".1....1..1....1.",
            ".1.....11.....1.",
            ".11..........11.",
            "..111111111111..",
            "................",
        },
        new[]     // 파괴하는 자: 뿔, 붉은 눈, 톱니 입
        {
            ".2............2.",
            ".22..........22.",
            "..111111111111..",
            ".11..........11.",
            ".1............1.",
            ".1..11....11..1.",
            ".1...11..11...1.",
            ".1...22..22...1.",
            ".1...22..22...1.",
            ".1............1.",
            ".1............1.",
            ".1..1.1..1.1..1.",
            ".1...1.11.1...1.",
            ".11..........11.",
            "..111111111111..",
            "................",
        },
        new[]     // 검은 맹그: 붉은 눈
        {
            "................",
            "..111111111111..",
            ".11..........11.",
            ".1............1.",
            ".1............1.",
            ".1............1.",
            ".1...1....1...1.",
            ".1...22..22...1.",
            ".1...22..22...1.",
            ".1............1.",
            ".1..1......1..1.",
            ".1..11111111..1.",
            ".1............1.",
            ".11..........11.",
            "..111111111111..",
            "................",
        },
    };

    private static readonly Color[] _faceAccents =
    {
        Color.white,
        Color.white,
        Color.white,
        new Color(1f, 0.85f, 0.2f, 1f),
        new Color(1f, 0.9f, 0.3f, 1f),
        new Color(1f, 0.22f, 0.15f, 1f),
        new Color(1f, 0.15f, 0.2f, 1f),
    };

    private static readonly Sprite[] _faces = new Sprite[Characters.Count];
    private static readonly Sprite[] _paleFaces = new Sprite[Characters.Count];

    /// <summary>캐릭터의 얼굴. 바탕이 검게 칠해져 있어서 플레이어 재질의 그림(_MainTex)으로 그대로 쓸 수 있다.</summary>
    public static Sprite Face(int character)
    {
        if (_faces[character] == null)
        {
            _faces[character] = Make(Filled(_faceRows[character]), Characters.Color(character), _faceAccents[character], Color.black);
        }
        return _faces[character];
    }

    /// <summary>아직 열리지 않은 캐릭터의 얼굴: 같은 그림에서 색이 빠져 흰 선만 남는다.</summary>
    public static Sprite PaleFace(int character)
    {
        if (_paleFaces[character] == null) _paleFaces[character] = Make(Filled(_faceRows[character]), Color.white, Color.white, Color.black);
        return _paleFaces[character];
    }

    // 빈칸('.')을 검정('3')으로 채운다
    public static string[] Filled(string[] rows)
    {
        string[] filled = new string[rows.Length];
        for (int i = 0; i < rows.Length; i++) filled[i] = rows[i].Replace('.', '3');
        return filled;
    }
    #endregion

    #region 이펙트의 아이콘 (BattleFx 가 Fx.Icon 으로 띄운다)
    /// <summary>반격 (칼).</summary>
    public static Sprite Sword
    {
        get
        {
            if (_sword == null)
            {
                _sword = Make(new[]
                {
                    "......11",
                    ".....112",
                    "....112.",
                    "...112..",
                    "3.112...",
                    "3312....",
                    ".433....",
                    "4..3....",
                }, new Color(0.95f, 0.97f, 1f, 1f), new Color(0.55f, 0.65f, 0.8f, 1f), new Color(1f, 0.8f, 0.2f, 1f), new Color(0.5f, 0.3f, 0.12f, 1f));
            }
            return _sword;
        }
    }

    /// <summary>완벽한 패링 (방패).</summary>
    public static Sprite Shield
    {
        get
        {
            if (_shield == null)
            {
                _shield = Make(new[]
                {
                    "1111111",
                    "1223221",
                    "1223221",
                    "1333331",
                    "1223221",
                    ".12321.",
                    "..121..",
                    "...1...",
                }, new Color(0.75f, 0.9f, 1f, 1f), new Color(0.25f, 0.5f, 0.95f, 1f), new Color(1f, 1f, 1f, 1f));
            }
            return _shield;
        }
    }

    /// <summary>회복 (초록 십자).</summary>
    public static Sprite Plus
    {
        get
        {
            if (_plus == null)
            {
                _plus = Make(new[]
                {
                    "..111..",
                    "..121..",
                    "1112111",
                    "1222221",
                    "1112111",
                    "..121..",
                    "..111..",
                }, new Color(0.1f, 0.45f, 0.2f, 1f), new Color(0.45f, 1f, 0.55f, 1f));
            }
            return _plus;
        }
    }

    /// <summary>피의 갈망 (핏방울).</summary>
    public static Sprite Drop
    {
        get
        {
            if (_drop == null)
            {
                _drop = Make(new[]
                {
                    "...1...",
                    "..121..",
                    "..121..",
                    ".12221.",
                    "1232221",
                    "1322221",
                    ".12221.",
                    "..111..",
                }, new Color(0.5f, 0.05f, 0.1f, 1f), new Color(1f, 0.25f, 0.3f, 1f), new Color(1f, 0.7f, 0.7f, 1f));
            }
            return _drop;
        }
    }

    /// <summary>독 (보라색 방울과 거품).</summary>
    public static Sprite Poison
    {
        get
        {
            if (_poison == null)
            {
                _poison = Make(new[]
                {
                    "...1....3",
                    "..121....",
                    "..121..3.",
                    ".12221...",
                    "1232221..",
                    "1322221.3",
                    ".12221...",
                    "..111....",
                }, new Color(0.3f, 0.1f, 0.45f, 1f), new Color(0.75f, 0.4f, 1f, 1f), new Color(0.9f, 0.75f, 1f, 1f));
            }
            return _poison;
        }
    }

    /// <summary>가시 갑옷 (가시).</summary>
    public static Sprite Spike
    {
        get
        {
            if (_spike == null)
            {
                _spike = Make(new[]
                {
                    "...1...",
                    ".1.1.1.",
                    "..121..",
                    "1122211",
                    "..121..",
                    ".1.1.1.",
                    "...1...",
                }, new Color(0.55f, 1f, 0.6f, 1f), new Color(0.1f, 0.5f, 0.2f, 1f));
            }
            return _spike;
        }
    }

    /// <summary>비눗방울.</summary>
    public static Sprite Bubble
    {
        get
        {
            if (_bubble == null)
            {
                _bubble = Make(new[]
                {
                    "..1111..",
                    ".1....1.",
                    "1..22..1",
                    "1.2....1",
                    "1......1",
                    "1......1",
                    ".1....1.",
                    "..1111..",
                }, new Color(0.55f, 0.92f, 1f, 1f), new Color(1f, 1f, 1f, 1f));
            }
            return _bubble;
        }
    }

    /// <summary>뺀질이 (바람 줄).</summary>
    public static Sprite Dash
    {
        get
        {
            if (_dash == null)
            {
                _dash = Make(new[]
                {
                    "..1111111",
                    ".........",
                    "111111...",
                    ".........",
                    "...111111",
                }, new Color(0.8f, 0.95f, 1f, 1f));
            }
            return _dash;
        }
    }

    /// <summary>데미갓 (왕관).</summary>
    public static Sprite Crown
    {
        get
        {
            if (_crown == null)
            {
                _crown = Make(new[]
                {
                    "1...1...1",
                    "1..121..1",
                    "12.121.21",
                    "121222121",
                    "122222221",
                    "123232321",
                    "111111111",
                }, new Color(0.6f, 0.4f, 0.05f, 1f), new Color(1f, 0.8f, 0.2f, 1f), new Color(1f, 0.3f, 0.3f, 1f));
            }
            return _crown;
        }
    }

    /// <summary>치명타 (반짝이는 별).</summary>
    public static Sprite Star
    {
        get
        {
            if (_star == null)
            {
                _star = Make(new[]
                {
                    "...1...",
                    "...1...",
                    "..121..",
                    "1122211",
                    "..121..",
                    "...1...",
                    "...1...",
                }, new Color(1f, 0.8f, 0.2f, 1f), new Color(1f, 1f, 1f, 1f));
            }
            return _star;
        }
    }

    /// <summary>강강약약 (위로 솟는 화살).</summary>
    public static Sprite Up
    {
        get
        {
            if (_up == null)
            {
                _up = Make(new[]
                {
                    "...1...",
                    "..121..",
                    ".12.21.",
                    "12.1.21",
                    "..121..",
                    ".12.21.",
                    "12...21",
                }, new Color(0.45f, 0.65f, 1f, 1f), new Color(1f, 1f, 1f, 1f));
            }
            return _up;
        }
    }

    /// <summary>이속 (장화).</summary>
    public static Sprite Boot
    {
        get
        {
            if (_boot == null)
            {
                _boot = Make(new[]
                {
                    "1111....",
                    "1221....",
                    "1321....",
                    "1321....",
                    "132211..",
                    "13222211",
                    "12222221",
                    "11111111",
                }, new Color(0.25f, 0.4f, 0.75f, 1f), new Color(0.45f, 0.7f, 1f, 1f), new Color(0.85f, 0.95f, 1f, 1f));
            }
            return _boot;
        }
    }

    /// <summary>상점의 이속 칸. 직접 그린 다른 칸의 그림과 같은 꼴이다 (UiArt.speed 에 그림을 끼우면 그것을 쓴다).</summary>
    public static Sprite BootUp
    {
        get
        {
            if (_bootUp == null)
            {
                _bootUp = Make(new[]
                {
                    ".11111111111111.",
                    "1..............1",
                    "1...........1..1",
                    "1..........111.1",
                    "1.....1111..1..1",
                    "1.11..1..1.....1",
                    "1.....1..1.....1",
                    "1..11.1..1.....1",
                    "1.....1..11....1",
                    "1.11..1....11..1",
                    "1.....1......1.1",
                    "1.....11111111.1",
                    "1.....1......1.1",
                    "1.....11111111.1",
                    "1..............1",
                    ".11111111111111.",
                }, Color.white);
            }
            return _bootUp;
        }
    }

    /// <summary>보스의 전기 공격에 맞았다 (번개).</summary>
    public static Sprite Zap
    {
        get
        {
            if (_zap == null)
            {
                _zap = Make(new[]
                {
                    "....11",
                    "...121",
                    "..121.",
                    ".1221.",
                    "122211",
                    "112221",
                    ".1221.",
                    ".121..",
                    "121...",
                    "11....",
                }, new Color(1f, 0.7f, 0.1f, 1f), new Color(1f, 1f, 0.7f, 1f));
            }
            return _zap;
        }
    }
    #endregion

    /// <summary>아직 잠겨 있다 (자물쇠).</summary>
    public static Sprite Lock
    {
        get
        {
            if (_lock == null)
            {
                _lock = Make(new[]
                {
                    "...1111...",
                    "..111111..",
                    "..11..11..",
                    "..11..11..",
                    "..11..11..",
                    "1111111111",
                    "1111221111",
                    "1111221111",
                    "1111221111",
                    "1111111111",
                    "1111111111",
                }, new Color(0.92f, 0.92f, 0.95f, 1f), Color.black);
            }
            return _lock;
        }
    }

    /// <summary>졸고 있다 (Z z).</summary>
    public static Sprite Sleep
    {
        get
        {
            if (_sleep == null)
            {
                _sleep = Make(new[]
                {
                    "....111111",
                    "....111111",
                    "........11",
                    ".......11.",
                    "......11..",
                    ".....11...",
                    "....111111",
                    "1111111111",
                    "...1......",
                    "..1.......",
                    "1111......",
                }, new Color(0.7f, 0.76f, 1f, 1f));
            }
            return _sleep;
        }
    }

    /// <summary>얼었다 (눈송이).</summary>
    public static Sprite Snow
    {
        get
        {
            if (_snow == null)
            {
                _snow = Make(new[]
                {
                    "....111....",
                    "..1..1..1..",
                    ".1.1.1.1.1.",
                    "..1.111.1..",
                    "1..11211..1",
                    "11112221111",
                    "1..11211..1",
                    "..1.111.1..",
                    ".1.1.1.1.1.",
                    "..1..1..1..",
                    "....111....",
                }, new Color(0.62f, 0.92f, 1f, 1f), Color.white);
            }
            return _snow;
        }
    }

    /// <summary>심지가 타들어 간다, 화가 났다 (불꽃).</summary>
    public static Sprite Flame
    {
        get
        {
            if (_flame == null)
            {
                _flame = Make(new[]
                {
                    "....1.....",
                    "....11....",
                    "...111....",
                    "..1111.1..",
                    "..1111111.",
                    ".111211111",
                    ".112221111",
                    ".112222111",
                    ".112332211",
                    "..1233211.",
                    "...12211..",
                }, new Color(1f, 0.36f, 0.12f, 1f), new Color(1f, 0.72f, 0.2f, 1f), new Color(1f, 1f, 0.75f, 1f));
            }
            return _flame;
        }
    }

    /// <summary>소리 크기 (스피커).</summary>
    public static Sprite Speaker
    {
        get
        {
            if (_speaker == null)
            {
                _speaker = Make(new[]
                {
                    "....1......",
                    "...11...1..",
                    "..111....1.",
                    "11111.1..1.",
                    "11111..1..1",
                    "11111..1..1",
                    "11111..1..1",
                    "11111.1..1.",
                    "..111....1.",
                    "...11...1..",
                    "....1......",
                }, Color.white);
            }
            return _speaker;
        }
    }

    /// <summary>소리를 껐다 (X 표시가 붙은 스피커).</summary>
    public static Sprite SpeakerOff
    {
        get
        {
            if (_speakerOff == null)
            {
                _speakerOff = Make(new[]
                {
                    "....1......",
                    "...11......",
                    "..111......",
                    "11111.1...1",
                    "11111..1.1.",
                    "11111...1..",
                    "11111..1.1.",
                    "11111.1...1",
                    "..111......",
                    "...11......",
                    "....1......",
                }, Color.white);
            }
            return _speakerOff;
        }
    }
}
