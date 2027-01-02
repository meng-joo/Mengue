using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 코드로 UI 를 만들 때 쓰는 도우미. (씬을 고치지 않고 화면을 만드는 곳들이 함께 쓴다)
/// 크기와 위치는 캔버스 기준(1920x1080)이다.
/// 게임 안의 UI 는 흰색과 검은색 둘만 쓴다 (2027-01 사용자의 요청. 색이 있는 것은 아이콘과 얼굴뿐이다). 회색도 반투명도 쓰지 않는다:
///  - 고른 것과 마우스를 올린 것: 흰 바탕에 검은 글자 (<see cref="InkButton"/>)
///  - 지금 쓸 수 없는 것: 점선 테두리 (<see cref="Dash"/>)
///  - 방금 잃은 체력, 곧 찰 체력: 줄무늬 (<see cref="Stripe"/>)
/// </summary>
public static class UiKit
{
    private const int UiLayer = 5;

    #region 점의 크기
    // UI 그림은 모두 Pixels Per Unit 이 64 다 (Mengue 메뉴의 "UI 그림의 픽셀 크기 맞추기"가 맞춘다).
    // 캔버스의 기준을 그 세 배로 두어서, 테두리 그림의 점 하나가 어느 화면에서나 정확히 Dot 만큼이 된다.
    // 아이콘은 점의 수에 Dot(작은 것)이나 BigDot(큰 것)을 곱한 크기로 놓는다 → 화면의 모든 점이 같은 크기거나 정확히 두 배다
    public const float SpritePixelsPerUnit = 64f;
    /// <summary>점 하나의 크기. 코드로 만드는 상자의 테두리 굵기이기도 하다.</summary>
    public const float Dot = 3f;
    /// <summary>크게 보여 주는 그림(초상화, 상점의 강화 그림)의 점 하나의 크기.</summary>
    public const float BigDot = 6f;

    /// <summary>지금 씬의 모든 캔버스에서 그림의 점 하나가 <see cref="Dot"/> 만큼이 되게 한다. (씬이 열릴 때)</summary>
    public static void UnifyDots()
    {
        CanvasScaler[] scalers = Object.FindObjectsByType<CanvasScaler>(FindObjectsInactive.Include);
        for (int i = 0; i < scalers.Length; i++) scalers[i].referencePixelsPerUnit = SpritePixelsPerUnit * Dot;
    }

    /// <summary>그림을 점의 수에 맞는 크기로 만든다.</summary>
    public static void SizeByDots(Image image, float dot)
    {
        if (image == null || image.sprite == null) return;
        image.rectTransform.sizeDelta = image.sprite.rect.size * dot;
    }
    #endregion

    #region 흑백 무늬
    private static Sprite _dash, _stripe;
    private static Material _outlined;

    /// <summary>점선 테두리 (지금 쓸 수 없는 단추). Image.Type.Tiled 로 쓴다.</summary>
    public static Sprite Dash
    {
        get
        {
            if (_dash == null)
            {
                _dash = NewPattern("Dash", 4, new[]
                {
                    "................",
                    ".##..##..##..##.",
                    ".#............#.",
                    "................",
                    "................",
                    ".#............#.",
                    ".#............#.",
                    "................",
                    "................",
                    ".#............#.",
                    ".#............#.",
                    "................",
                    "................",
                    ".#............#.",
                    ".##..##..##..##.",
                    "................",
                });
            }
            return _dash;
        }
    }

    /// <summary>세로 줄무늬. Image.Type.Tiled 로 쓴다.</summary>
    public static Sprite Stripe
    {
        get
        {
            if (_stripe == null) _stripe = NewPattern("Stripe", 0, new[] { "##..", "##..", "##..", "##.." });
            return _stripe;
        }
    }

    // # 은 흰 점, 나머지는 검은 점
    private static Sprite NewPattern(string patternName, int border, string[] rows)
    {
        int height = rows.Length, width = rows[0].Length;
        Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
        texture.filterMode = FilterMode.Point;
        texture.wrapMode = TextureWrapMode.Repeat;
        Color32[] pixels = new Color32[width * height];
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++) pixels[y * width + x] = rows[height - 1 - y][x] == '#' ? (Color32)Color.white : (Color32)Color.black;
        }
        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        Sprite sprite = Sprite.Create(texture, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), SpritePixelsPerUnit, 0, SpriteMeshType.FullRect, Vector4.one * border);
        sprite.name = patternName;
        return sprite;
    }

    /// <summary>검은 테두리를 두른 글자의 재질. 게임 화면 위에 바로 놓는 흰 글자(떠오르는 숫자, 칸의 이름)가 밝은 바닥에서도 읽히게 한다.</summary>
    public static Material OutlinedFont
    {
        get
        {
            if (_outlined == null && Font != null)
            {
                _outlined = new Material(Font.material);
                _outlined.name = "OutlinedFont";
                _outlined.hideFlags = HideFlags.DontSave;
                _outlined.SetColor(ShaderUtilities.ID_OutlineColor, Color.black);
                _outlined.SetFloat(ShaderUtilities.ID_OutlineWidth, 0.3f);
                _outlined.SetFloat(ShaderUtilities.ID_FaceDilate, 0.3f);
            }
            return _outlined;
        }
    }
    #endregion

    private static TMP_FontAsset _font;

    /// <summary>게임이 쓰는 한글 폰트.</summary>
    public static TMP_FontAsset Font
    {
        get
        {
            if (_font == null) _font = PauseMenu.FindFont();
            return _font;
        }
    }

    /// <summary>
    /// 씬에 있던 글자의 글꼴을 게임의 본 글꼴로 바꾼다. 씬의 몇몇 글자는 글자를 80여 개만 담는 글꼴(Sam3KRFont SDF 1)을 쓴다.
    /// 거기에 실행 중에 새 글을 넣으면 없는 글자가 컴퓨터의 기본 글꼴로 나와서 한 줄에 두 글꼴이 섞이고 줄 높이도 달라진다
    /// </summary>
    public static void UseGameFont(TMP_Text text)
    {
        if (text != null && Font != null) text.font = Font;
    }

    /// <summary>그 씬의 글자를 모두 본 글꼴의 흰 글자로 만든다.</summary>
    public static void WhitenTexts(UnityEngine.SceneManagement.Scene scene)
    {
        TMP_Text[] texts = Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include);
        for (int i = 0; i < texts.Length; i++)
        {
            if (texts[i].gameObject.scene != scene) continue;
            UseGameFont(texts[i]);
            texts[i].enableVertexGradient = false;
            texts[i].color = Color.white;
        }

        // 2022년의 엔딩은 글자를 가리개(Mask)로 쓰고 그 위에 색 그림을 덧씌워서 "100" 과 "홈" 에만 색을 입혔다. 그림을 끄면 흰 글자가 나온다
        Mask[] masks = Object.FindObjectsByType<Mask>(FindObjectsInactive.Include);
        for (int i = 0; i < masks.Length; i++)
        {
            if (masks[i].gameObject.scene != scene || masks[i].GetComponent<TMP_Text>() == null) continue;
            Image[] paints = masks[i].GetComponentsInChildren<Image>(true);
            for (int j = 0; j < paints.Length; j++) paints[j].enabled = false;
        }
    }

    public static RectTransform NewRect(string objectName, Transform parent)
    {
        GameObject go = new GameObject(objectName, typeof(RectTransform));
        go.layer = UiLayer;
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    public static Image NewImage(string objectName, Transform parent, Color color, Sprite sprite = null)
    {
        RectTransform rect = NewRect(objectName, parent);
        Image image = rect.gameObject.AddComponent<Image>();
        image.sprite = sprite;
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    public static TextMeshProUGUI NewText(string objectName, Transform parent, string content, float size, Color color,
        TextAlignmentOptions alignment = TextAlignmentOptions.Left)
    {
        RectTransform rect = NewRect(objectName, parent);
        TextMeshProUGUI text = rect.gameObject.AddComponent<TextMeshProUGUI>();
        if (Font != null) text.font = Font;
        text.fontSize = size;
        text.alignment = alignment;
        text.color = color;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.overflowMode = TextOverflowModes.Overflow;
        text.raycastTarget = false;
        text.text = content;
        return text;
    }

    /// <summary>부모의 왼쪽 위에서 (x, y) 만큼 떨어진 곳에 놓는다. y 는 아래로 갈수록 커진다.</summary>
    public static void PlaceTopLeft(RectTransform rect, float x, float y, float width, float height)
    {
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(x, -y);
        rect.sizeDelta = new Vector2(width, height);
    }

    /// <summary>부모를 가득 채운다 (inset 만큼 안쪽으로).</summary>
    public static void Stretch(RectTransform rect, float inset = 0f)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.offsetMin = new Vector2(inset, inset);
        rect.offsetMax = new Vector2(-inset, -inset);
    }

    /// <summary>테두리가 있는 상자. 돌려주는 것은 테두리(바깥)이고, 안쪽은 그 아래의 "Fill" 이다.</summary>
    public static Image NewBox(string objectName, Transform parent, Color border, Color fill, float thickness, out RectTransform inside)
    {
        Image outer = NewImage(objectName, parent, border);
        Image inner = NewImage("Fill", outer.transform, fill);
        Stretch(inner.rectTransform, thickness);
        inside = inner.rectTransform;
        return outer;
    }

    /// <summary>직접 그린 테두리 그림(<see cref="UiArt"/>)으로 만든 상자. 누르는 것은 모두 이것으로 만든다. inside 는 테두리 안쪽이다.</summary>
    public static Image NewFrame(string objectName, Transform parent, Sprite frame, Color color, out RectTransform inside)
    {
        Image outer = NewImage(objectName, parent, color, frame);
        outer.type = Image.Type.Sliced;
        inside = NewRect("Inside", outer.transform);
        Stretch(inside, Dot * 3f);
        return outer;
    }

    /// <summary>
    /// 화면 한가운데의 창: 직접 그린 테두리에, 뒤의 게임 화면과 떨어져 보이게 바깥으로 검은 띠를 두른다 (뒤를 어둡게 덮지 않는다).
    /// 돌려주는 것은 통째로 움직일 때 쓰는 바깥이고, 내용은 content(width x height)에 놓는다.
    /// </summary>
    public static RectTransform NewWindow(string objectName, Transform parent, float width, float height, out RectTransform content)
    {
        RectTransform root = NewImage(objectName, parent, Color.black).rectTransform;
        root.anchorMin = root.anchorMax = root.pivot = new Vector2(0.5f, 0.5f);
        root.sizeDelta = new Vector2(width + WindowBand * 2f, height + WindowBand * 2f);
        Image frame = NewImage("Frame", root, Color.white, UiArt.Instance.frame);
        frame.type = Image.Type.Sliced;
        content = frame.rectTransform;
        Stretch(content, WindowBand);
        return root;
    }

    /// <summary>누르면 창을 닫는 그림 단추.</summary>
    public static Button NewCloseButton(Transform parent, UnityEngine.Events.UnityAction onClick)
    {
        Image close = NewImage("Close", parent, Color.white, UiArt.Instance.close);
        close.raycastTarget = true;
        Button button = close.gameObject.AddComponent<Button>();
        button.transition = Selectable.Transition.None;
        Navigation navigation = button.navigation;
        navigation.mode = Navigation.Mode.None;
        button.navigation = navigation;
        button.onClick.AddListener(onClick);
        UiJuice.Attach(button);
        return button;
    }

    /// <summary>창의 바깥에 두르는 검은 띠의 굵기.</summary>
    public const float WindowBand = Dot * 6f;

    /// <summary>
    /// 누르는 것 하나: 직접 그린 단추 그림 + Button + 흑백 반응(<see cref="InkButton"/>). 글자와 그림은 inside 에 넣고 <see cref="InkButton.Collect"/> 를 부른다.
    /// </summary>
    public static InkButton NewButton(string objectName, Transform parent, Sprite picture, UnityEngine.Events.UnityAction onClick, out RectTransform inside, float hoverScale = 1.03f)
    {
        Image frame = NewFrame(objectName, parent, picture, Color.white, out inside);
        frame.raycastTarget = true;
        Button button = frame.gameObject.AddComponent<Button>();
        button.transition = Selectable.Transition.None;
        Navigation navigation = button.navigation;
        navigation.mode = Navigation.Mode.None;
        button.navigation = navigation;
        if (onClick != null) button.onClick.AddListener(onClick);
        UiJuice.Attach(button, hoverScale);
        return InkButton.Attach(frame);
    }
}
