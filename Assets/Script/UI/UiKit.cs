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
}
