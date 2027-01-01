using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 설정 창 (소리, 화면, 전투 속도)이자 게임 중에 Esc 로 여는 일시정지 메뉴. 바탕화면의 다른 창과 같은 창이라 끌어 옮기고 X 로 닫는다.
/// 게임이 화면을 가득 채웠을 때도 그 위에 같은 창이 뜬다. 창이 열려 있는 동안 게임은 멈춘다 (RetroDesktop.GameHeld).
/// </summary>
public class PauseMenu : MonoBehaviour
{
    public const string WindowId = "settings";

    private static RetroDesktop.Window _window;

    /// <summary>게임이 멈춰 있는지: 이 창이 열려 있거나, 게임 창이 아닌 곳을 보고 있다. 키를 읽는 게임의 Update 는 이때 아무것도 하지 않는다.</summary>
    public static bool IsOpen
    {
        get { return IsShown || RetroDesktop.GameHeld; }
    }

    /// <summary>설정 창이 떠 있는지.</summary>
    public static bool IsShown
    {
        get { return _window != null; }
    }

    /// <summary>설정 창이 키보드를 받고 있는지 (떠 있어도 뒤에 있으면 false).</summary>
    public static bool HasFocus
    {
        get { return _window != null && RetroDesktop.Instance != null && RetroDesktop.Instance.Focused == _window; }
    }

    // 창의 배치. 더 높이면 가로로 넓은 화면(21:9. 세로가 935칸뿐이다)에서 작업 표시줄에 가린다
    private const float Width = 760f;
    private const float Height = 740f;
    private const float GroupWidth = 712f;
    private const float RowGap = 56f;
    private const float RowHeight = 44f;
    private const float LabelX = 36f;
    private const float ControlX = 306f;
    private const float ControlWidth = 392f;
    private const float SlotWidth = 40f;        // 소리 크기 한 칸의 간격
    private const float TextSize = 25f;

    private TextMeshProUGUI _title;
    private Button _resumeButton;
    private TextMeshProUGUI _resumeLabel;
    private readonly Slider[] _soundSliders = new Slider[SoundSettings.Count];
    private readonly Image[] _soundIcons = new Image[SoundSettings.Count];
    private readonly Image[][] _soundBlocks = new Image[SoundSettings.Count][];
    private GameObject _gameFullCheck, _fullScreenCheck, _vSyncCheck;
    private TextMeshProUGUI _resolutionValue;
    private TextMeshProUGUI _battleSpeedValue;

    private bool _closeRequested;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        _window = null;
    }

    // 다른 스크립트들의 Update(설정 닫기, 상점 나가기, 연출 건너뛰기)가 Esc를 먼저 쓸 수 있도록 LateUpdate에서 본다
    private void LateUpdate()
    {
        if (_closeRequested)
        {
            Close();
            if (RetroDesktop.Instance != null) RetroDesktop.Instance.FocusGame();
            return;
        }

        if (GameInput.TakeEscape())
        {
            if (HasFocus) Close();
            else if (CanOpen()) Open();
            return;
        }

        if (HasFocus) KeepSelectionInside();
    }

    /// <summary>지금 Esc로 열 수 있는지. 상점·설정 창과 이벤트·게시판 창에서는 Esc가 "닫기"라서 열지 않는다.</summary>
    public static bool CanOpen()
    {
        RetroDesktop desktop = RetroDesktop.Instance;
        if (desktop == null || desktop.IsBusy) return false;
        if (!desktop.IsPlaying || PlayerBehave.instance == null) return true;   // 바탕화면, 엔딩 화면, 맵을 까는 중

        PlayerBehave.PlayerState state = PlayerBehave._playerState;
        return state != PlayerBehave.PlayerState.INSTORE && state != PlayerBehave.PlayerState.INSETTING && state != PlayerBehave.PlayerState.INEVENT;
    }

    public void Open()
    {
        RetroDesktop desktop = RetroDesktop.Instance;
        if (desktop == null || desktop.IsBusy) return;

        RetroDesktop.Window window;
        if (!desktop.Open(WindowId, "설정", RetroKit.GearIcon, Width, Height, desktop.Middle, out window, true)) return;
        _window = window;
        window.closed = OnClosed;
        Build(desktop, window);
        Refresh();
        KeepSelectionInside();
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
        if (_window != null && RetroDesktop.Instance != null) RetroDesktop.Instance.Close(_window);
    }

    // 창이 사라질 때 (여기서 닫았든, 창의 X 나 게임 창을 눌러서든, 씬이 바뀌어서든)
    private void OnClosed()
    {
        _window = null;
        _closeRequested = false;
        if (SoundClips.instance != null) SoundClips.instance.StopSample();
    }

    // 키보드로 고르는 단추가 늘 이 창 안에 있게 한다. 처음에는 "계속하기"
    private void KeepSelectionInside()
    {
        EventSystem eventSystem = EventSystem.current;
        if (eventSystem == null) return;

        GameObject selected = eventSystem.currentSelectedGameObject;
        if (selected == null || !selected.transform.IsChildOf(_window.root))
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
        if (SoundClips.instance != null) SoundClips.instance.PlaySample(kind);
        else if (RetroDesktop.Instance != null) RetroDesktop.Instance.PlaySample(kind);
    }

    /// <summary>창의 내용을 지금 값에 맞춘다 (F11 이나 창의 □ 단추로 바뀌었을 때도 부른다).</summary>
    public void Refresh()
    {
        if (_window == null) return;

        // 바탕화면에는 멈출 게임이 없다
        bool running = RetroDesktop.Instance.IsRunning;
        _title.text = running ? "일시정지" : "설정";
        _window.taskTitle.text = _title.text;
        _resumeLabel.text = running ? "계속하기" : "닫기";

        for (int kind = 0; kind < SoundSettings.Count; kind++)
        {
            int level = SoundSettings.Level(kind);
            _soundSliders[kind].SetValueWithoutNotify(level);
            _soundIcons[kind].sprite = level > 0 ? PixelArt.Speaker : PixelArt.SpeakerOff;
            for (int i = 0; i < _soundBlocks[kind].Length; i++) _soundBlocks[kind][i].enabled = i < level;
        }

        Vector2Int resolution = DisplaySettings.Resolution;
        _gameFullCheck.SetActive(RetroDesktop.Instance.IsFull);
        _fullScreenCheck.SetActive(DisplaySettings.FullScreen);
        _resolutionValue.text = resolution.x + " x " + resolution.y;
        _vSyncCheck.SetActive(DisplaySettings.VSync);
        _battleSpeedValue.text = BattleSpeed.Label;
    }

    #region 창의 내용 만들기
    private void Build(RetroDesktop desktop, RetroDesktop.Window window)
    {
        Transform parent = window.body;
        _title = window.title;

        float y = NewGroup(parent, "소리", 16f, 2);
        Slider bgm = NewSoundRow(parent, "배경음", SoundSettings.Bgm, y);
        Slider effect = NewSoundRow(parent, "효과음", SoundSettings.Effect, y + RowGap);

        y = NewGroup(parent, "화면", 176f, 4);
        Button gameFull = NewCheckRow(parent, "GameFullButton", "게임 창", "화면 가득 (F11)", y, () => desktop.SetFull(!desktop.IsFull), out _gameFullCheck);
        y += RowGap;
        Button fullScreen = NewCheckRow(parent, "FullScreenButton", "모니터", "전체화면", y, () =>
        {
            DisplaySettings.SetFullScreen(!DisplaySettings.FullScreen);
            Refresh();
        }, out _fullScreenCheck);

        y += RowGap;
        NewRowLabel(parent, "해상도", y);
        Button resolutionDown = NewButton("ResolutionDownButton", parent, "◀", ControlX, y, 52f, RowHeight, () =>
        {
            DisplaySettings.StepResolution(-1);
            Refresh();
        }, out _);
        RectTransform field;
        RectTransform fieldFrame = RetroKit.Bevel("ResolutionField", parent, false, RetroKit.Light, out field);
        UiKit.PlaceTopLeft(fieldFrame, ControlX + 60f, y, ControlWidth - 120f, RowHeight);
        _resolutionValue = UiKit.NewText("ResolutionValue", field, "", TextSize, RetroKit.Ink, TextAlignmentOptions.Center);
        UiKit.Stretch(_resolutionValue.rectTransform);
        Button resolutionUp = NewButton("ResolutionUpButton", parent, "▶", ControlX + ControlWidth - 52f, y, 52f, RowHeight, () =>
        {
            DisplaySettings.StepResolution(1);
            Refresh();
        }, out _);

        y += RowGap;
        Button vSync = NewCheckRow(parent, "VSyncButton", "수직동기화", "사용", y, () =>
        {
            DisplaySettings.SetVSync(!DisplaySettings.VSync);
            Refresh();
        }, out _vSyncCheck);

        y = NewGroup(parent, "게임", 448f, 1);
        NewRowLabel(parent, "전투 속도", y);
        Button battleSpeed = NewButton("BattleSpeedButton", parent, "", ControlX, y, 150f, RowHeight, () =>
        {
            // 전투 중에 바꿨으면 창을 닫을 때 새 속도로 돌아간다 (시간 배율은 BattleSpeed 가 정한다)
            BattleSpeed.Step();
            Refresh();
        }, out _battleSpeedValue);

        TextMeshProUGUI hint = UiKit.NewText("Hint", parent,
            "Esc : 닫기 / 연출 건너뛰기     클릭 : 대사 바로 보기\nTab : 상태창     Shift+클릭 : 스킬 가득 채우기", 19f, new Color(0.3f, 0.3f, 0.3f, 1f), TextAlignmentOptions.Center);
        UiKit.PlaceTopLeft(hint.rectTransform, 10f, 542f, GroupWidth, 54f);

        _resumeButton = NewButton("ResumeButton", parent, "", 142f, 606f, 216f, 56f, RequestClose, out _resumeLabel);
        Button quit = NewButton("QuitButton", parent, "게임 종료", 374f, 606f, 216f, 56f, QuitGame, out _);

        // 방향키로는 이 창의 단추 사이에서만 움직인다. 소리 줄은 좌우가 비어 있어서, 좌우 키가 크기를 바꾼다
        Link(bgm, _resumeButton, effect, null, null);
        Link(effect, bgm, gameFull, null, null);
        Link(gameFull, effect, fullScreen, null, null);
        Link(fullScreen, gameFull, resolutionDown, null, null);
        Link(resolutionDown, fullScreen, vSync, null, resolutionUp);
        Link(resolutionUp, fullScreen, vSync, resolutionDown, null);
        Link(vSync, resolutionDown, battleSpeed, null, null);
        Link(battleSpeed, vSync, _resumeButton, null, null);
        Link(_resumeButton, battleSpeed, bgm, null, quit);
        Link(quit, battleSpeed, bgm, _resumeButton, null);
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

    // 줄 몇 개를 묶는 홈이 팬 네모와 그 이름. 돌려주는 것은 첫 줄의 y
    private static float NewGroup(Transform parent, string label, float y, int rows)
    {
        float height = RowGap * rows + 28f;
        for (int i = 0; i < 2; i++)
        {
            // 어두운 네모와 밝은 네모를 어긋나게 겹치면 선이 패어 보인다
            RectTransform line = UiKit.NewRect("Group_" + label + i, parent);
            UiKit.PlaceTopLeft(line, 10f + i * 2f, y + i * 2f, GroupWidth, height);
            NewFrame(line, i == 0 ? RetroKit.Shade : RetroKit.Light);
        }

        Image back = UiKit.NewImage("GroupName_" + label, parent, RetroKit.Face);
        UiKit.PlaceTopLeft(back.rectTransform, 26f, y - 12f, 68f, 26f);
        TextMeshProUGUI name = UiKit.NewText("Text", back.transform, label, 21f, RetroKit.Ink, TextAlignmentOptions.Center);
        UiKit.Stretch(name.rectTransform);
        return y + 22f;
    }

    private static void NewFrame(RectTransform parent, Color color)
    {
        for (int i = 0; i < 4; i++)
        {
            RectTransform side = UiKit.NewImage("Line_" + i, parent, color).rectTransform;
            bool flat = i < 2;
            float far = i % 2;
            side.anchorMin = flat ? new Vector2(0f, far) : new Vector2(far, 0f);
            side.anchorMax = flat ? new Vector2(1f, far) : new Vector2(far, 1f);
            side.pivot = flat ? new Vector2(0.5f, far) : new Vector2(far, 0.5f);
            side.anchoredPosition = Vector2.zero;
            side.sizeDelta = flat ? new Vector2(0f, 2f) : new Vector2(2f, 0f);
        }
    }

    private static void NewRowLabel(Transform parent, string content, float y)
    {
        TextMeshProUGUI label = UiKit.NewText(content, parent, content, TextSize, RetroKit.Ink);
        UiKit.PlaceTopLeft(label.rectTransform, LabelX, y, ControlX - LabelX, RowHeight);
    }

    // 소리 크기 한 줄: 스피커(누르면 꺼진다)와 움푹한 통에 든 8칸. 그 자리를 누르거나 끌고, 골라 둔 채 좌우 키를 눌러도 바뀐다
    private Slider NewSoundRow(Transform parent, string label, int kind, float y)
    {
        NewRowLabel(parent, label, y);

        Image box = UiKit.NewImage(label + "Slider", parent, Color.clear);
        UiKit.PlaceTopLeft(box.rectTransform, ControlX, y, ControlWidth, RowHeight);
        box.raycastTarget = true;

        const float speaker = 22f;                                  // 스피커의 가운데
        const float zero = speaker + 12f;                           // 0칸의 자리. 통의 테두리가 들어갈 만큼 스피커에서 떨어진다
        const float length = SlotWidth * SoundSettings.MaxLevel;
        Image icon = UiKit.NewImage("Icon", box.transform, RetroKit.Ink);
        PlaceMiddle(icon.rectTransform, speaker, 33f, 33f);

        RectTransform inside;
        RectTransform trough = RetroKit.Bevel("Trough", box.transform, false, RetroKit.Light, out inside);
        PlaceMiddle(trough, zero + (SlotWidth + length) * 0.5f, length + 14f, RowHeight);

        Image[] blocks = new Image[SoundSettings.MaxLevel];
        for (int i = 0; i < blocks.Length; i++)
        {
            blocks[i] = UiKit.NewImage("Block_" + (i + 1), box.transform, RetroKit.Navy);
            PlaceMiddle(blocks[i].rectTransform, zero + SlotWidth * (i + 1), 34f, 26f);
        }

        // 누른 자리에서 가장 가까운 칸이 되도록, Slider 가 재는 자의 양 끝을 0칸의 자리와 마지막 칸의 가운데에 맞춘다
        RectTransform ruler = UiKit.NewRect("Ruler", box.transform);
        PlaceMiddle(ruler, zero + length * 0.5f, length, RowHeight);

        Slider slider = box.gameObject.AddComponent<Slider>();
        slider.transition = Selectable.Transition.None;
        slider.minValue = 0f;
        slider.maxValue = SoundSettings.MaxLevel;
        slider.wholeNumbers = true;
        slider.fillRect = UiKit.NewRect("Fill", ruler);     // 보이지 않는다. 칸은 Refresh 가 켜고 끈다
        slider.onValueChanged.AddListener(value => SetSound(kind, Mathf.RoundToInt(value)));
        ShowFocus(slider, box.transform, -5f);

        _soundSliders[kind] = slider;
        _soundIcons[kind] = icon;
        _soundBlocks[kind] = blocks;
        return slider;
    }

    // 네모 칸에 체크를 넣고 빼는 줄
    private Button NewCheckRow(Transform parent, string objectName, string label, string content, float y, UnityAction onClick, out GameObject check)
    {
        NewRowLabel(parent, label, y);

        Image area = UiKit.NewImage(objectName, parent, Color.clear);
        UiKit.PlaceTopLeft(area.rectTransform, ControlX, y, 260f, RowHeight);
        area.raycastTarget = true;

        RectTransform inside;
        RectTransform box = RetroKit.Bevel("Box", area.transform, false, RetroKit.Light, out inside);
        PlaceMiddle(box, 22f, 34f, 34f);
        Image mark = UiKit.NewImage("Check", inside, Color.white, RetroKit.CheckIcon);
        RetroKit.Center(mark.rectTransform, 0f, 0f, 18f, 18f);
        check = mark.gameObject;

        TextMeshProUGUI text = UiKit.NewText("Label", area.transform, content, TextSize, RetroKit.Ink);
        UiKit.Stretch(text.rectTransform);
        text.margin = new Vector4(52f, 0f, 0f, 0f);

        Button button = area.gameObject.AddComponent<Button>();
        button.transition = Selectable.Transition.None;
        button.onClick.AddListener(() => { RetroDesktop.Instance.Tick(); onClick(); });
        UiJuice.Attach(button);
        ShowFocus(button, area.transform, -3f);
        return button;
    }

    private Button NewButton(string objectName, Transform parent, string label, float x, float y, float width, float height, UnityAction onClick, out TextMeshProUGUI text)
    {
        RectTransform rect;
        Button button = RetroDesktop.Instance.Push(objectName, parent, label, TextSize, () => onClick(), out rect, out text);
        UiKit.PlaceTopLeft(rect, x, y, width, height);
        rect.pivot = new Vector2(0.5f, 0.5f);       // 마우스를 올리면 가운데에서 커지게
        rect.anchoredPosition += new Vector2(width * 0.5f, -height * 0.5f);
        ShowFocus(button, rect, 8f);
        return button;
    }

    // 키보드가 가 있는 곳에 점선을 두른다. 뒤에 있던 창의 단추를 누르면 창도 앞으로 나온다
    private static void ShowFocus(Selectable target, Transform area, float inset)
    {
        RectTransform frame = RetroKit.FocusFrame(area);
        UiKit.Stretch(frame, inset);
        frame.gameObject.SetActive(false);
        RetroKit.OnSelect(target.gameObject, EventTriggerType.Select, () =>
        {
            frame.gameObject.SetActive(true);
            if (!HasFocus && _window != null) RetroDesktop.Instance.Focus(_window);
        });
        RetroKit.OnSelect(target.gameObject, EventTriggerType.Deselect, () => frame.gameObject.SetActive(false));
    }

    // 부모의 왼쪽 끝에서 x 만큼 떨어진 곳에 가운데를 둔다 (세로는 부모의 한가운데)
    private static void PlaceMiddle(RectTransform rect, float x, float width, float height)
    {
        rect.anchorMin = rect.anchorMax = new Vector2(0f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(x, 0f);
        rect.sizeDelta = new Vector2(width, height);
    }
    #endregion
}
