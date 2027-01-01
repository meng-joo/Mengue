using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 옛날 PC 의 창을 그리는 도구: 회색·남색, 도드라진 테두리, 16x16 아이콘.
/// 바탕화면의 창(RetroDesktop)과 설정 창(PauseMenu)이 함께 쓴다. 크기는 캔버스 기준(1920x1080)이다.
/// </summary>
public static class RetroKit
{
    public const float Edge = 3f;              // 도드라진 테두리 한 겹의 굵기

    public static readonly Color Face = new Color(0.75f, 0.75f, 0.75f, 1f);
    public static readonly Color Light = Color.white;
    public static readonly Color Pale = new Color(0.87f, 0.87f, 0.87f, 1f);
    public static readonly Color Shade = new Color(0.5f, 0.5f, 0.5f, 1f);
    public static readonly Color Dark = new Color(0.04f, 0.04f, 0.04f, 1f);
    public static readonly Color Navy = new Color(0.03f, 0.05f, 0.48f, 1f);
    public static readonly Color Ink = new Color(0.05f, 0.05f, 0.05f, 1f);
    public static readonly Color TealA = new Color(0f, 0.43f, 0.43f, 1f);
    public static readonly Color TealB = new Color(0f, 0.39f, 0.4f, 1f);
    public static readonly Color BootGrey = new Color(0.78f, 0.78f, 0.78f, 1f);

    #region 상자
    /// <summary>도드라진(raised) 또는 움푹한 상자. 돌려주는 것은 바깥이고, 안쪽(내용을 놓는 곳)은 inside</summary>
    public static RectTransform Bevel(string objectName, Transform parent, bool raised, Color fill, out RectTransform inside, bool blockClicks = false)
    {
        Image outer = UiKit.NewImage(objectName, parent, raised ? Dark : Light);
        outer.raycastTarget = blockClicks;
        Inset(UiKit.NewImage("EdgeA", outer.transform, raised ? Light : Shade).rectTransform, 0f, Edge, Edge, 0f);
        Inset(UiKit.NewImage("EdgeB", outer.transform, raised ? Shade : Pale).rectTransform, Edge, Edge, Edge, Edge);
        Inset(UiKit.NewImage("EdgeC", outer.transform, raised ? Pale : Dark).rectTransform, Edge, Edge * 2f, Edge * 2f, Edge);
        Image face = UiKit.NewImage("Fill", outer.transform, fill);
        Inset(face.rectTransform, Edge * 2f, Edge * 2f, Edge * 2f, Edge * 2f);
        inside = face.rectTransform;
        return outer.rectTransform;
    }

    public static void Inset(RectTransform rect, float left, float bottom, float right, float top)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.offsetMin = new Vector2(left, bottom);
        rect.offsetMax = new Vector2(-right, -top);
    }

    public static void Center(RectTransform rect, float x, float y, float width, float height)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(x, y);
        rect.sizeDelta = new Vector2(width, height);
    }

    /// <summary>점선 네모. 키보드가 가 있는 단추의 안쪽에 두른다.</summary>
    public static RectTransform FocusFrame(Transform parent)
    {
        if (_dots == null)
        {
            Texture2D pattern = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            pattern.filterMode = FilterMode.Point;
            pattern.wrapMode = TextureWrapMode.Repeat;
            Color none = new Color(0f, 0f, 0f, 0f);
            pattern.SetPixels(new[] { Ink, none, none, Ink });
            pattern.Apply(false, true);
            _dots = Sprite.Create(pattern, new Rect(0f, 0f, 2f, 2f), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
        }

        RectTransform frame = UiKit.NewRect("FocusFrame", parent);
        UiKit.Stretch(frame);
        for (int i = 0; i < 4; i++)
        {
            Image side = UiKit.NewImage("Side_" + i, frame, Color.white, _dots);
            side.type = Image.Type.Tiled;
            side.pixelsPerUnitMultiplier = 1f / Edge;      // 그림 한 점 = 화면 3칸
            RectTransform rect = side.rectTransform;
            bool flat = i < 2;
            bool far = i % 2 == 1;
            rect.anchorMin = new Vector2(!flat && far ? 1f : 0f, flat && far ? 1f : 0f);
            rect.anchorMax = new Vector2(!flat && !far ? 0f : 1f, flat && !far ? 0f : 1f);
            rect.pivot = new Vector2(!flat && far ? 1f : 0f, flat && far ? 1f : 0f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = flat ? new Vector2(0f, Edge) : new Vector2(Edge, 0f);
        }
        return frame;
    }

    private static Sprite _dots;
    #endregion

    #region 누르기
    // 누른 채 마우스가 조금(10픽셀) 움직여도 클릭으로 받는다: 끌기를 단추가 스스로 받게 한다.
    // EventTrigger 는 끌기도 받는 부품이라, 부모(바탕화면·작업 표시줄·제목 줄)의 것이 대신 받으면 uGUI 가 클릭을 취소한다
    public static void KeepClick(Button button)
    {
        button.gameObject.AddComponent<EventTrigger>();
    }

    public static void On(GameObject target, EventTriggerType type, Action<PointerEventData> action)
    {
        EventTrigger trigger = target.GetComponent<EventTrigger>();
        if (trigger == null) trigger = target.AddComponent<EventTrigger>();
        EventTrigger.Entry entry = new EventTrigger.Entry { eventID = type };
        entry.callback.AddListener(data => action((PointerEventData)data));
        trigger.triggers.Add(entry);
    }

    /// <summary>키보드가 그 단추로 오거나(Select) 떠날 때(Deselect) 부른다.</summary>
    public static void OnSelect(GameObject target, EventTriggerType type, Action action)
    {
        EventTrigger trigger = target.GetComponent<EventTrigger>();
        if (trigger == null) trigger = target.AddComponent<EventTrigger>();
        EventTrigger.Entry entry = new EventTrigger.Entry { eventID = type };
        entry.callback.AddListener(data => action());
        trigger.triggers.Add(entry);
    }
    #endregion

    #region 아이콘 그림 (16x16)
    private static Sprite _computerIcon, _noteIcon, _gearIcon, _trashIcon, _powerIcon, _maxIcon, _restoreIcon, _checkIcon;

    public static Sprite ComputerIcon
    {
        get
        {
            if (_computerIcon == null)
            {
                _computerIcon = PixelArt.Make(new[]
                {
                    "................",
                    ".11111111111111.",
                    ".12222222222221.",
                    ".12333333333321.",
                    ".12334433333321.",
                    ".12343333333321.",
                    ".12333333333321.",
                    ".12333333333321.",
                    ".12222222222221.",
                    ".11111111111111.",
                    ".....111111.....",
                    "..111111111111..",
                    "..122222222221..",
                    "..122222225521..",
                    "..111111111111..",
                    "................",
                }, Dark, Face, new Color(0f, 0.5f, 0.55f, 1f), Color.white, new Color(0.2f, 0.9f, 0.3f, 1f));
            }
            return _computerIcon;
        }
    }

    public static Sprite NoteIcon
    {
        get
        {
            if (_noteIcon == null)
            {
                _noteIcon = PixelArt.Make(new[]
                {
                    "................",
                    "..1111111111....",
                    "..12222222211...",
                    "..122222222121..",
                    "..122222222111..",
                    "..123333322221..",
                    "..122222222221..",
                    "..123333333321..",
                    "..122222222221..",
                    "..123333333321..",
                    "..122222222221..",
                    "..123333332221..",
                    "..122222222221..",
                    "..122222222221..",
                    "..111111111111..",
                    "................",
                }, Dark, Color.white, new Color(0.35f, 0.4f, 0.6f, 1f));
            }
            return _noteIcon;
        }
    }

    public static Sprite GearIcon
    {
        get
        {
            if (_gearIcon == null)
            {
                _gearIcon = PixelArt.Make(new[]
                {
                    "......1111......",
                    "..11..1221..11..",
                    ".12211122111221.",
                    ".12222222222221.",
                    "..122222222221..",
                    "..122211112221..",
                    "1112213333122111",
                    "1222213333122221",
                    "1222213333122221",
                    "1112213333122111",
                    "..122211112221..",
                    "..122222222221..",
                    ".12222222222221.",
                    ".12211122111221.",
                    "..11..1221..11..",
                    "......1111......",
                }, Dark, Face, Shade);
            }
            return _gearIcon;
        }
    }

    public static Sprite TrashIcon
    {
        get
        {
            if (_trashIcon == null)
            {
                _trashIcon = PixelArt.Make(new[]
                {
                    "................",
                    "......1111......",
                    "...1111111111...",
                    "...1222222221...",
                    "...1111111111...",
                    "....12222221....",
                    "....12121221....",
                    "....12121221....",
                    "....12121221....",
                    "....12121221....",
                    "....12121221....",
                    "....12121221....",
                    "....12222221....",
                    "....11111111....",
                    "................",
                    "................",
                }, Dark, Face);
            }
            return _trashIcon;
        }
    }

    public static Sprite PowerIcon
    {
        get
        {
            if (_powerIcon == null)
            {
                _powerIcon = PixelArt.Make(new[]
                {
                    "................",
                    ".......22.......",
                    ".......22.......",
                    "...11..22..11...",
                    "..11...22...11..",
                    ".11....22....11.",
                    ".11....22....11.",
                    ".11..........11.",
                    ".11..........11.",
                    ".11..........11.",
                    "..11........11..",
                    "...11......11...",
                    "....11111111....",
                    "......1111......",
                    "................",
                    "................",
                }, Dark, new Color(0.8f, 0.1f, 0.1f, 1f));
            }
            return _powerIcon;
        }
    }

    /// <summary>창을 화면 가득 키우는 단추 (9x9).</summary>
    public static Sprite MaxIcon
    {
        get
        {
            if (_maxIcon == null)
            {
                _maxIcon = PixelArt.Make(new[]
                {
                    "111111111",
                    "111111111",
                    "1.......1",
                    "1.......1",
                    "1.......1",
                    "1.......1",
                    "1.......1",
                    "1.......1",
                    "111111111",
                }, Dark);
            }
            return _maxIcon;
        }
    }

    /// <summary>화면 가득한 창을 다시 줄이는 단추 (9x9).</summary>
    public static Sprite RestoreIcon
    {
        get
        {
            if (_restoreIcon == null)
            {
                _restoreIcon = PixelArt.Make(new[]
                {
                    "..1111111",
                    "..1111111",
                    "..1.....1",
                    "1111111.1",
                    "1111111.1",
                    "1.....1.1",
                    "1.....111",
                    "1.....1..",
                    "1111111..",
                }, Dark);
            }
            return _restoreIcon;
        }
    }

    /// <summary>네모 칸에 들어가는 체크 표시 (9x9).</summary>
    public static Sprite CheckIcon
    {
        get
        {
            if (_checkIcon == null)
            {
                _checkIcon = PixelArt.Make(new[]
                {
                    "........1",
                    ".......11",
                    "1.....111",
                    "11...111.",
                    "111.111..",
                    ".11111...",
                    "..111....",
                    "...1.....",
                    ".........",
                }, Dark);
            }
            return _checkIcon;
        }
    }
    #endregion
}
