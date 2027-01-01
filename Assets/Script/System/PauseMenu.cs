using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Esc 일시정지 메뉴이자 설정 창 (소리, 화면, 전투 속도). 시작 화면에서는 "설정" 아이콘으로도 열린다.
/// 씬 파일을 건드리지 않도록 화면은 처음 열 때 코드로 만든다. 열려 있는 동안 게임 시간(Time.timeScale)과 소리를 멈춘다.
/// </summary>
public class PauseMenu : MonoBehaviour
{
    public static bool IsOpen { get; private set; }

    private const int UiLayer = 5;

    // 줄의 간격과 높이. 판을 더 키우면 가로로 넓은 화면(21:9. 세로가 935칸뿐이다)에서 위아래가 잘린다
    private const float RowGap = 74f;
    private const float RowHeight = 62f;
    private const float SlotWidth = 33f;        // 소리 크기 한 칸의 간격

    private static readonly Color FilledBlock = new Color(1f, 0.78f, 0.15f, 1f);
    private static readonly Color EmptyBlock = new Color(1f, 1f, 1f, 0.15f);

    private GameObject _root;
    private TMP_FontAsset _font;
    private TextMeshProUGUI _title;
    private Button _resumeButton;
    private TextMeshProUGUI _resumeLabel;
    private readonly Slider[] _soundSliders = new Slider[SoundSettings.Count];
    private readonly Image[] _soundIcons = new Image[SoundSettings.Count];
    private readonly Image[][] _soundBlocks = new Image[SoundSettings.Count][];
    private TextMeshProUGUI _fullScreenValue;
    private TextMeshProUGUI _resolutionValue;
    private TextMeshProUGUI _vSyncValue;
    private TextMeshProUGUI _battleSpeedValue;

    private GameObject _previousSelected;
    private bool _closeRequested;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        IsOpen = false;
    }

    // 다른 스크립트들의 Update(설정 닫기, 상점 나가기, 연출 건너뛰기)가 Esc를 먼저 쓸 수 있도록 LateUpdate에서 본다
    private void LateUpdate()
    {
        if (_closeRequested)
        {
            Close();
            return;
        }

        if (GameInput.TakeEscape())
        {
            if (IsOpen) Close();
            else if (CanOpen()) Open();
            return;
        }

        if (IsOpen) KeepSelectionInside();
    }

    /// <summary>지금 Esc로 일시정지를 열 수 있는지. 상점·설정 창과 이벤트·게시판 창에서는 Esc가 "닫기"라서 열지 않는다.</summary>
    public static bool CanOpen()
    {
        if (PlayerBehave.instance == null) return true;   // 시작·엔딩 화면, 맵을 까는 중

        PlayerBehave.PlayerState state = PlayerBehave._playerState;
        return state != PlayerBehave.PlayerState.INSTORE && state != PlayerBehave.PlayerState.INSETTING && state != PlayerBehave.PlayerState.INEVENT;
    }

    public void Open()
    {
        if (IsOpen) return;
        IsOpen = true;

        BattleSpeed.Refresh();
        AudioListener.pause = true;

        if (_root == null) Build();
        Refresh();
        _root.SetActive(true);

        // 스페이스·엔터가 뒤에 있는 게임 버튼을 누르지 않도록 선택을 "계속하기"로 옮겨 둔다
        EventSystem eventSystem = EventSystem.current;
        if (eventSystem != null)
        {
            _previousSelected = eventSystem.currentSelectedGameObject;
            eventSystem.SetSelectedGameObject(_resumeButton.gameObject);
        }
    }

    // "계속하기"와 "게임 종료". 그 자리에서 닫으면 같은 프레임에 뒤이어 도는 Update 들이 방금 누른 Enter·Space 를 또 받는다
    // (캐릭터가 바로 확정되거나 패링이 눌린다). 그래서 모든 Update 가 끝난 뒤(LateUpdate)에 닫는다
    private void RequestClose()
    {
        _closeRequested = true;
    }

    public void Close()
    {
        _closeRequested = false;
        if (!IsOpen) return;
        IsOpen = false;

        BattleSpeed.Refresh();
        if (SoundClips.instance != null) SoundClips.instance.StopSample();
        AudioListener.pause = false;
        if (_root != null) _root.SetActive(false);

        // 열기 전에 선택돼 있던 것을 그대로 돌려놓는다
        EventSystem eventSystem = EventSystem.current;
        if (eventSystem != null) eventSystem.SetSelectedGameObject(_previousSelected);
        _previousSelected = null;
    }

    // 열려 있는 동안에는 키보드 선택이 메뉴 밖(뒤에 있는 게임 버튼)으로 나가지 않게 한다
    private void KeepSelectionInside()
    {
        EventSystem eventSystem = EventSystem.current;
        if (eventSystem == null) return;

        GameObject selected = eventSystem.currentSelectedGameObject;
        if (selected == null || !selected.transform.IsChildOf(_root.transform))
        {
            eventSystem.SetSelectedGameObject(_resumeButton.gameObject);
        }
    }

    private void QuitGame()
    {
        RequestClose();
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }

    // 소리 크기를 바꾸고 그 크기로 들려준다
    private void SetSound(int kind, int level)
    {
        SoundSettings.SetLevel(kind, level);
        Refresh();
        if (RetroDesktop.Instance != null) RetroDesktop.Instance.PlaySample(kind);
        else if (SoundClips.instance != null) SoundClips.instance.PlaySample(kind);
    }

    private void Refresh()
    {
        // 시작 화면에는 멈출 게임이 없다
        bool startScreen = RetroDesktop.Instance != null;
        _title.text = startScreen ? "설정" : "일시정지";
        _resumeLabel.text = startScreen ? "닫기" : "계속하기";

        for (int kind = 0; kind < SoundSettings.Count; kind++)
        {
            int level = SoundSettings.Level(kind);
            _soundSliders[kind].SetValueWithoutNotify(level);
            _soundIcons[kind].sprite = level > 0 ? PixelArt.Speaker : PixelArt.SpeakerOff;
            for (int i = 0; i < _soundBlocks[kind].Length; i++) _soundBlocks[kind][i].color = i < level ? FilledBlock : EmptyBlock;
        }

        Vector2Int resolution = DisplaySettings.Resolution;
        _fullScreenValue.text = DisplaySettings.FullScreen ? "켜짐" : "꺼짐";
        _resolutionValue.text = resolution.x + " x " + resolution.y;
        _vSyncValue.text = DisplaySettings.VSync ? "켜짐" : "꺼짐";
        _battleSpeedValue.text = BattleSpeed.Label;
    }

    #region 화면 만들기
    private void Build()
    {
        _font = FindFont();

        GameObject canvasObject = new GameObject("PauseCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasObject.layer = UiLayer;
        canvasObject.transform.SetParent(transform, false);
        _root = canvasObject;

        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 30000;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        // 뒤의 게임 화면을 어둡게 가리고 클릭도 막는다
        Image dim = NewImage("Dim", canvasObject.transform, new Color(0f, 0f, 0f, 0.8f));
        dim.rectTransform.anchorMin = Vector2.zero;
        dim.rectTransform.anchorMax = Vector2.one;
        dim.rectTransform.offsetMin = Vector2.zero;
        dim.rectTransform.offsetMax = Vector2.zero;
        dim.raycastTarget = true;

        Image frame = NewImage("Frame", canvasObject.transform, Color.white);
        Place(frame.rectTransform, Vector2.zero, new Vector2(868f, 888f));
        Image panel = NewImage("Panel", frame.transform, new Color(0.04f, 0.04f, 0.04f, 1f));
        Place(panel.rectTransform, Vector2.zero, new Vector2(860f, 880f));
        Transform parent = panel.transform;

        _title = NewText("Title", parent, "", 60f, TextAlignmentOptions.Center);
        Place(_title.rectTransform, new Vector2(0f, 370f), new Vector2(700f, 80f));

        _resumeButton = NewButton("ResumeButton", parent, "", new Vector2(0f, 278f), new Vector2(560f, 74f), RequestClose, out _resumeLabel);

        float y = 186f;
        Slider bgm = NewSoundRow(parent, "배경음", SoundSettings.Bgm, y);

        y -= RowGap;
        Slider effect = NewSoundRow(parent, "효과음", SoundSettings.Effect, y);

        y -= RowGap;
        NewRowLabel(parent, "전체화면", y);
        Button fullScreen = NewButton("FullScreenButton", parent, "", new Vector2(170f, y), new Vector2(320f, RowHeight), () =>
        {
            DisplaySettings.SetFullScreen(!DisplaySettings.FullScreen);
            Refresh();
        }, out _fullScreenValue);

        y -= RowGap;
        NewRowLabel(parent, "해상도", y);
        Button resolutionDown = NewButton("ResolutionDownButton", parent, "◀", new Vector2(45f, y), new Vector2(70f, RowHeight), () =>
        {
            DisplaySettings.StepResolution(-1);
            Refresh();
        }, out _);
        _resolutionValue = NewText("ResolutionValue", parent, "", 36f, TextAlignmentOptions.Center);
        Place(_resolutionValue.rectTransform, new Vector2(170f, y), new Vector2(180f, RowHeight));
        Button resolutionUp = NewButton("ResolutionUpButton", parent, "▶", new Vector2(295f, y), new Vector2(70f, RowHeight), () =>
        {
            DisplaySettings.StepResolution(1);
            Refresh();
        }, out _);

        y -= RowGap;
        NewRowLabel(parent, "수직동기화", y);
        Button vSync = NewButton("VSyncButton", parent, "", new Vector2(170f, y), new Vector2(320f, RowHeight), () =>
        {
            DisplaySettings.SetVSync(!DisplaySettings.VSync);
            Refresh();
        }, out _vSyncValue);

        y -= RowGap;
        NewRowLabel(parent, "전투 속도", y);
        Button battleSpeed = NewButton("BattleSpeedButton", parent, "", new Vector2(170f, y), new Vector2(320f, RowHeight), () =>
        {
            // 전투 중에 바꿨으면 메뉴를 닫을 때 새 속도로 돌아간다 (시간 배율은 BattleSpeed 가 정한다)
            BattleSpeed.Step();
            Refresh();
        }, out _battleSpeedValue);

        Button quit = NewButton("QuitButton", parent, "게임 종료", new Vector2(0f, -276f), new Vector2(560f, 74f), QuitGame, out _);

        TextMeshProUGUI hint = NewText("Hint", parent, "Esc : 닫기 / 연출 건너뛰기     클릭 : 대사 바로 보기\nTab : 상태창     Shift+클릭 : 스킬 가득 채우기", 26f, TextAlignmentOptions.Center);
        hint.color = new Color(1f, 1f, 1f, 0.6f);
        Place(hint.rectTransform, new Vector2(0f, -374f), new Vector2(820f, 84f));

        // 방향키로는 이 메뉴의 버튼 사이에서만 움직인다. 소리 줄은 좌우가 비어 있어서, 좌우 키가 크기를 바꾼다
        Link(_resumeButton, quit, bgm, null, null);
        Link(bgm, _resumeButton, effect, null, null);
        Link(effect, bgm, fullScreen, null, null);
        Link(fullScreen, effect, resolutionDown, null, null);
        Link(resolutionDown, fullScreen, vSync, null, resolutionUp);
        Link(resolutionUp, fullScreen, vSync, resolutionDown, null);
        Link(vSync, resolutionDown, battleSpeed, null, null);
        Link(battleSpeed, vSync, quit, null, null);
        Link(quit, battleSpeed, _resumeButton, null, null);
    }

    /// <summary>게임이 쓰는 한글 폰트를 찾아 쓴다 (씬을 수정하지 않으려고 이미 불러와진 에셋에서 찾는다). 코드로 글자를 만드는 다른 곳도 함께 쓴다.</summary>
    public static TMP_FontAsset FindFont()
    {
        TMP_FontAsset[] loaded = Resources.FindObjectsOfTypeAll<TMP_FontAsset>();
        TMP_FontAsset best = null;
        for (int i = 0; i < loaded.Length; i++)
        {
            if (loaded[i].name == "Sam3KRFont SDF") return loaded[i];
            if (best == null && loaded[i].HasCharacter('일')) best = loaded[i];
        }
        return best != null ? best : TMP_Settings.defaultFontAsset;
    }

    private static void Place(RectTransform rect, Vector2 position, Vector2 size)
    {
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }

    private static void Link(Selectable target, Selectable up, Selectable down, Selectable left, Selectable right)
    {
        Navigation navigation = new Navigation();
        navigation.mode = Navigation.Mode.Explicit;
        navigation.selectOnUp = up;
        navigation.selectOnDown = down;
        navigation.selectOnLeft = left;
        navigation.selectOnRight = right;
        target.navigation = navigation;
    }

    private static Image NewImage(string objectName, Transform parent, Color color)
    {
        GameObject go = new GameObject(objectName, typeof(RectTransform));
        go.layer = UiLayer;
        go.transform.SetParent(parent, false);
        Image image = go.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private TextMeshProUGUI NewText(string objectName, Transform parent, string content, float size, TextAlignmentOptions alignment)
    {
        GameObject go = new GameObject(objectName, typeof(RectTransform));
        go.layer = UiLayer;
        go.transform.SetParent(parent, false);
        TextMeshProUGUI text = go.AddComponent<TextMeshProUGUI>();
        if (_font != null) text.font = _font;
        text.fontSize = size;
        text.alignment = alignment;
        text.color = Color.white;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.raycastTarget = false;
        text.text = content;
        return text;
    }

    private void NewRowLabel(Transform parent, string content, float y)
    {
        TextMeshProUGUI label = NewText(content, parent, content, 40f, TextAlignmentOptions.Left);
        Place(label.rectTransform, new Vector2(-200f, y), new Vector2(300f, RowHeight));
    }

    // 소리 크기 한 줄: 스피커(누르면 꺼진다)와 8칸. 그 자리를 누르거나 끌고, 골라 둔 채 좌우 키를 눌러도 바뀐다
    private Slider NewSoundRow(Transform parent, string label, int kind, float y)
    {
        NewRowLabel(parent, label, y);

        Image box = NewImage(label + "Slider", parent, Color.white);
        Place(box.rectTransform, new Vector2(170f, y), new Vector2(320f, RowHeight));
        box.raycastTarget = true;

        float half = SlotWidth * SoundSettings.MaxLevel * 0.5f;
        const float shift = 4f;     // 스피커가 칸보다 넓다. 사이가 좁아지지 않게 칸은 조금 오른쪽에서 시작한다
        Image icon = NewImage("Icon", box.transform, Color.white);
        Place(icon.rectTransform, new Vector2(-half, 0f), new Vector2(33f, 33f));

        Image[] blocks = new Image[SoundSettings.MaxLevel];
        for (int i = 0; i < blocks.Length; i++)
        {
            blocks[i] = NewImage("Block_" + (i + 1), box.transform, Color.white);
            Place(blocks[i].rectTransform, new Vector2(SlotWidth * (i + 1) - half + shift, 0f), new Vector2(24f, 33f));
        }

        // 누른 자리에서 가장 가까운 칸이 되도록, Slider 가 재는 자의 양 끝을 스피커와 마지막 칸의 가운데에 맞춘다
        RectTransform ruler = UiKit.NewRect("Ruler", box.transform);
        Place(ruler, new Vector2(shift, 0f), new Vector2(half * 2f, RowHeight));

        Slider slider = box.gameObject.AddComponent<Slider>();
        Tint(slider, box);
        slider.minValue = 0f;
        slider.maxValue = SoundSettings.MaxLevel;
        slider.wholeNumbers = true;
        slider.fillRect = UiKit.NewRect("Fill", ruler);     // 보이지 않는다. 칸은 Refresh 가 칠한다
        slider.onValueChanged.AddListener(value => SetSound(kind, Mathf.RoundToInt(value)));

        _soundSliders[kind] = slider;
        _soundIcons[kind] = icon;
        _soundBlocks[kind] = blocks;
        return slider;
    }

    // 비치는 상자. 마우스를 올리거나 골라 두면 밝아진다
    private static void Tint(Selectable target, Image box)
    {
        ColorBlock colors = target.colors;
        colors.normalColor = new Color(1f, 1f, 1f, 0.12f);
        colors.highlightedColor = new Color(1f, 1f, 1f, 0.32f);
        colors.selectedColor = new Color(1f, 1f, 1f, 0.32f);
        colors.pressedColor = new Color(1f, 1f, 1f, 0.5f);
        colors.fadeDuration = 0.08f;
        target.colors = colors;
        target.targetGraphic = box;
    }

    private Button NewButton(string objectName, Transform parent, string label, Vector2 position, Vector2 size, UnityAction onClick, out TextMeshProUGUI labelText)
    {
        Image image = NewImage(objectName, parent, Color.white);
        Place(image.rectTransform, position, size);
        image.raycastTarget = true;

        Button button = image.gameObject.AddComponent<Button>();
        Tint(button, image);
        button.onClick.AddListener(onClick);
        UiJuice.Attach(button);

        labelText = NewText("Label", image.transform, label, 40f, TextAlignmentOptions.Center);
        labelText.rectTransform.anchorMin = Vector2.zero;
        labelText.rectTransform.anchorMax = Vector2.one;
        labelText.rectTransform.offsetMin = Vector2.zero;
        labelText.rectTransform.offsetMax = Vector2.zero;
        return button;
    }
    #endregion
}
