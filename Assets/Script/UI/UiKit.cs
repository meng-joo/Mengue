using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 코드로 UI 를 만들 때 쓰는 도우미. (씬을 고치지 않고 화면을 만드는 곳들이 함께 쓴다)
/// 크기와 위치는 캔버스 기준(1920x1080)이다.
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
}
