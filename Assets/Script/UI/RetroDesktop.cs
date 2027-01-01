using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// 시작 화면. 옛날 PC 가 켜지고(글자만 나오는 부팅 화면) → 회색 창의 바탕화면 → MENGUE.exe 를 실행해 게임을 시작한다.
/// 씬 파일에는 없다. Start 씬이 열릴 때 GameSystem 이 만든다 (씬에 있던 2022년의 시작 화면은 끄고 그 자리에 그린다).
/// 그림은 전부 코드로 그린다: 단색 상자를 겹친 도드라진 테두리와 PixelArt 아이콘. 움직임은 계단처럼 끊어진다.
/// </summary>
public class RetroDesktop : MonoBehaviour
{
    public static RetroDesktop Instance { get; private set; }

    // 엔딩에서 돌아왔을 때는 부팅을 다시 보여 주지 않는다
    private static bool _bootedThisSession;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Instance = null;
        _bootedThisSession = false;
    }

    #region 모양
    private const float Edge = 3f;              // 도드라진 테두리 한 겹의 굵기
    private const float TaskbarHeight = 60f;
    private const float BarHeight = 42f;        // 창의 제목 줄
    private const float IconSize = 64f;         // 16x16 그림을 4배로
    private const float IconGap = 150f;
    private const float SecondClick = 0.45f;    // 버릇처럼 두 번 누른 것의 둘째 클릭으로 보는 시간과 거리(픽셀)
    private const float SecondClickRange = 20f;
    private const float Step = 0.045f;          // 계단 한 칸의 시간

    private static readonly Color Face = new Color(0.75f, 0.75f, 0.75f, 1f);
    private static readonly Color Light = Color.white;
    private static readonly Color Pale = new Color(0.87f, 0.87f, 0.87f, 1f);
    private static readonly Color Shade = new Color(0.5f, 0.5f, 0.5f, 1f);
    private static readonly Color Dark = new Color(0.04f, 0.04f, 0.04f, 1f);
    private static readonly Color Navy = new Color(0.03f, 0.05f, 0.48f, 1f);
    private static readonly Color Ink = new Color(0.05f, 0.05f, 0.05f, 1f);
    private static readonly Color TealA = new Color(0f, 0.43f, 0.43f, 1f);
    private static readonly Color TealB = new Color(0f, 0.39f, 0.4f, 1f);
    private static readonly Color BootGrey = new Color(0.78f, 0.78f, 0.78f, 1f);
    #endregion

    private class Window
    {
        public string id;
        public RectTransform root;
        public RectTransform body;
        public Image bar;
        public RectTransform task;
        public Image taskFace;
    }

    private class DesktopIcon
    {
        public RectTransform root;
        public Image labelBack;
        public Action open;
    }

    private class MenuRow
    {
        public string name;
        public Image back;
        public TextMeshProUGUI label;
        public TextMeshProUGUI detail;
        public Action run;
        public bool usable;
    }

    private Canvas _canvas;
    private RectTransform _desktop, _windowLayer, _taskbar, _startMenu, _boot, _splash, _cover;
    private TextMeshProUGUI _clock, _bootText;
    private readonly List<GameObject> _splashBlocks = new List<GameObject>();
    private AudioSource _tick, _thud;
    private float _tickVolume, _thudVolume;     // 씬에서 정해 둔 크기. 낼 때마다 설정한 크기를 곱한다
    private Action _hover;      // 마우스가 올라가 있는 줄을 고르는 일
    private int _shownMinute = -1;

    private readonly List<Window> _windows = new List<Window>();
    private Window _focused;
    private readonly List<DesktopIcon> _icons = new List<DesktopIcon>();
    private int _selectedIcon;
    private float _openedAt = -1f;      // 아이콘이나 시작 메뉴의 줄을 눌러 무엇을 연 때와 그 자리
    private Vector3 _openedFrom;
    private readonly List<Image> _startRows = new List<Image>();                    // 시작 메뉴의 줄과 글자 (강조를 되돌리려고)
    private readonly List<TextMeshProUGUI> _startLabels = new List<TextMeshProUGUI>();

    private VolumeProfile _profile;     // 이 화면에서만 쓰는 후처리 값 (에셋의 복사본)

    private bool _booting, _launching;
    private Coroutine _bootRoutine;

    // MENGUE.exe 창
    private Window _game;
    private TextMeshProUGUI _gameTitle;
    private readonly List<MenuRow> _menu = new List<MenuRow>();
    private int _menuIndex;
    private bool _menuReady;
    private Coroutine _typing;

    // "처음부터 다시 시작할까요?" 창
    private Window _dialog;
    private readonly List<MenuRow> _dialogRows = new List<MenuRow>();
    private int _dialogIndex;

    public bool IsBooting { get { return _booting; } }
    public bool IsGameOpen { get { return _game != null; } }
    public bool IsMenuReady { get { return _menuReady; } }

    #region 만들기
    /// <summary>Start 씬이 열렸을 때 부른다.</summary>
    public static void Create(Scene scene)
    {
        if (Instance != null) return;

        GameObject go = new GameObject("__RetroDesktop", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        go.layer = 5;
        Instance = go.AddComponent<RetroDesktop>();
        Instance.Build(scene);
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
        if (_profile != null)
        {
            for (int i = 0; i < _profile.components.Count; i++) Destroy(_profile.components[i]);
            Destroy(_profile);
        }
    }

    // 화면 가장자리의 색 번짐과 어둠을 이 화면에서만 줄인다 (구석에 있는 아이콘 이름과 시계를 읽을 수 있게)
    private void SoftenEdges()
    {
        Volume volume = FindAnyObjectByType<Volume>();
        if (volume == null) return;

        _profile = volume.profile;      // 에셋이 아니라 이 씬만의 복사본을 준다
        ChromaticAberration aberration;
        MengueVignette vignette;
        if (_profile.TryGet(out aberration)) aberration.intensity.value *= 0.3f;
        if (_profile.TryGet(out vignette)) vignette.intensity.value *= 0.7f;
    }

    private void Build(Scene scene)
    {
        // 씬의 소리는 그대로 쓴다 (글자 찍는 소리, 쿵 소리)
        StartMengueTitle oldTitle = FindAnyObjectByType<StartMengueTitle>(FindObjectsInactive.Include);
        GameClient oldClient = FindAnyObjectByType<GameClient>(FindObjectsInactive.Include);
        if (oldTitle != null) _thud = oldTitle._audio;
        if (oldClient != null) _tick = oldClient._audio;

        // 설정 창이 열리면 모든 소리가 멈춘다. 그 창을 여는 딸깍 소리와 크기를 바꿀 때의 소리는 들려야 해서 이 둘은 멈추지 않는다
        if (_thud != null) { _thudVolume = _thud.volume; _thud.ignoreListenerPause = true; }
        if (_tick != null) { _tickVolume = _tick.volume; _tick.ignoreListenerPause = true; }

        // 2022년의 시작 화면(작업 표시줄, 제목 글자, 게임 창, 배경 그림)은 끈다
        Canvas reference = null;
        GameObject[] roots = scene.GetRootGameObjects();
        for (int i = 0; i < roots.Length; i++)
        {
            if (roots[i] == gameObject) continue;       // 이 화면 자신
            Canvas old = roots[i].GetComponent<Canvas>();
            if (old != null)
            {
                if (reference == null) reference = old;
                roots[i].SetActive(false);
            }
            else if (roots[i].GetComponent<SpriteRenderer>() != null)
            {
                roots[i].SetActive(false);
            }
        }

        // 씬의 캔버스와 같은 방식(카메라 앞)으로 그려서 후처리(번짐·화면 굴곡)가 그대로 걸리게 한다
        _canvas = GetComponent<Canvas>();
        Camera view = Camera.main;
        if (view != null)
        {
            _canvas.renderMode = RenderMode.ScreenSpaceCamera;
            _canvas.worldCamera = view;
            _canvas.planeDistance = reference != null ? reference.planeDistance : 10f;
            if (reference != null) _canvas.sortingLayerID = reference.sortingLayerID;
        }
        else
        {
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        }
        _canvas.sortingOrder = 50;
        SoftenEdges();

        CanvasScaler scaler = GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        BuildDesktop();
        _windowLayer = UiKit.NewRect("Windows", transform);
        UiKit.Stretch(_windowLayer);
        BuildTaskbar();
        BuildStartMenu();
        BuildBoot();

        Image cover = UiKit.NewImage("Cover", transform, Color.black);
        _cover = cover.rectTransform;
        _cover.gameObject.SetActive(false);

        if (_bootedThisSession)
        {
            // 한 번 켠 PC 는 다시 부팅하지 않는다. 게임 창을 연 채로 돌아온다
            _boot.gameObject.SetActive(false);
            OpenGame();
        }
        else
        {
            _bootRoutine = StartCoroutine(Boot(GamePrefs.GetInt(GamePrefs.BootSeen, 0) == 1));
        }
    }

    private void BuildDesktop()
    {
        // 두 가지 청록을 한 칸 걸러 찍은 바탕 (굵은 픽셀)
        Texture2D pattern = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        pattern.filterMode = FilterMode.Point;
        pattern.wrapMode = TextureWrapMode.Repeat;
        pattern.SetPixels(new[] { TealA, TealB, TealB, TealA });
        pattern.Apply(false, true);
        Sprite tile = Sprite.Create(pattern, new Rect(0f, 0f, 2f, 2f), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);

        Image back = UiKit.NewImage("Desktop", transform, Color.white, tile);
        back.type = Image.Type.Tiled;
        back.pixelsPerUnitMultiplier = 0.25f;       // 그림 한 점 = 화면 4칸
        back.raycastTarget = true;
        _desktop = back.rectTransform;
        UiKit.Stretch(_desktop);
        On(back.gameObject, EventTriggerType.PointerDown, data => { if (!IsSecondClick) Focus(null); });

        AddIcon("내 컴퓨터", ComputerIcon, OpenSystem);
        AddIcon("읽어보기.txt", NoteIcon, OpenReadme);
        AddIcon("MENGUE.exe", PixelArt.Face(GameBalance.CharMeng), OpenGame);
        AddIcon("설정", GearIcon, OpenSettings);
        AddIcon("휴지통", TrashIcon, OpenTrash);
        _selectedIcon = 2;
        SelectIcon(_selectedIcon);
    }

    private void AddIcon(string label, Sprite sprite, Action open)
    {
        int index = _icons.Count;
        DesktopIcon icon = new DesktopIcon { open = open };

        Image hit = UiKit.NewImage("Icon_" + index, _desktop, new Color(0f, 0f, 0f, 0f));
        hit.raycastTarget = true;
        icon.root = hit.rectTransform;
        UiKit.PlaceTopLeft(icon.root, 54f, 40f + IconGap * index, 160f, 128f);

        Image picture = UiKit.NewImage("Picture", icon.root, Color.white, sprite);
        picture.rectTransform.anchorMin = picture.rectTransform.anchorMax = new Vector2(0.5f, 1f);
        picture.rectTransform.pivot = new Vector2(0.5f, 1f);
        picture.rectTransform.anchoredPosition = new Vector2(0f, -6f);
        picture.rectTransform.sizeDelta = new Vector2(IconSize, IconSize);

        icon.labelBack = UiKit.NewImage("LabelBack", icon.root, Navy);
        TextMeshProUGUI text = UiKit.NewText("Label", icon.labelBack.transform, label, 22f, Color.white, TextAlignmentOptions.Center);
        UiKit.Stretch(text.rectTransform);
        RectTransform back = icon.labelBack.rectTransform;
        back.anchorMin = back.anchorMax = new Vector2(0.5f, 1f);
        back.pivot = new Vector2(0.5f, 1f);
        back.anchoredPosition = new Vector2(0f, -(IconSize + 14f));
        back.sizeDelta = new Vector2(Mathf.Min(160f, text.GetPreferredValues(label).x + 14f), 32f);

        Button button = hit.gameObject.AddComponent<Button>();
        button.transition = Selectable.Transition.None;
        button.onClick.AddListener(() => ClickIcon(index));
        UiJuice.Attach(button);
        KeepClick(button);

        _icons.Add(icon);
    }

    private void BuildTaskbar()
    {
        RectTransform inside;
        _taskbar = Bevel("Taskbar", transform, true, Face, out inside, true);
        _taskbar.anchorMin = new Vector2(0f, 0f);
        _taskbar.anchorMax = new Vector2(1f, 0f);
        _taskbar.pivot = new Vector2(0.5f, 0f);
        _taskbar.offsetMin = Vector2.zero;
        _taskbar.offsetMax = new Vector2(0f, TaskbarHeight);

        RectTransform start;
        TextMeshProUGUI startText;
        Push("StartButton", _taskbar, "시작", 24f, () => ShowStartMenu(!_startMenu.gameObject.activeSelf), out start, out startText);
        UiKit.PlaceTopLeft(start, 8f, 8f, 150f, TaskbarHeight - 14f);
        startText.alignment = TextAlignmentOptions.Left;
        startText.margin = new Vector4(52f, 0f, 0f, 0f);
        Image face = UiKit.NewImage("Face", start, Color.white, PixelArt.Face(GameBalance.CharMeng));
        UiKit.PlaceTopLeft(face.rectTransform, 12f, 7f, 32f, 32f);

        // 오른쪽 끝의 시계
        RectTransform trayInside;
        RectTransform tray = Bevel("Tray", _taskbar, false, Face, out trayInside);
        tray.anchorMin = tray.anchorMax = new Vector2(1f, 1f);
        tray.pivot = new Vector2(1f, 1f);
        tray.anchoredPosition = new Vector2(-8f, -8f);
        tray.sizeDelta = new Vector2(170f, TaskbarHeight - 14f);
        _clock = UiKit.NewText("Clock", trayInside, "", 20f, Ink, TextAlignmentOptions.Center);
        UiKit.Stretch(_clock.rectTransform);
        UpdateClock();

        // 빈 곳이나 시계를 누르면 열려 있던 시작 메뉴가 닫힌다 (단추들은 자기가 먼저 받는다)
        On(_taskbar.gameObject, EventTriggerType.PointerDown, data => ShowStartMenu(false));
    }

    private void BuildStartMenu()
    {
        const float RowHeight = 54f, Stripe = 50f, Width = 340f;
        string[] labels = { "MENGUE 실행", "읽어보기", "시스템 정보", "설정", "시스템 종료" };
        Sprite[] pictures = { PixelArt.Face(GameBalance.CharMeng), NoteIcon, ComputerIcon, GearIcon, PowerIcon };
        Action[] actions = { OpenGame, OpenReadme, OpenSystem, OpenSettings, Quit };

        RectTransform inside;
        _startMenu = Bevel("StartMenu", transform, true, Face, out inside, true);
        _startMenu.anchorMin = _startMenu.anchorMax = Vector2.zero;
        _startMenu.pivot = Vector2.zero;
        _startMenu.anchoredPosition = new Vector2(4f, TaskbarHeight - 2f);
        _startMenu.sizeDelta = new Vector2(Width, RowHeight * labels.Length + Edge * 4f + 8f);

        Image stripe = UiKit.NewImage("Stripe", inside, Navy);
        stripe.rectTransform.anchorMin = new Vector2(0f, 0f);
        stripe.rectTransform.anchorMax = new Vector2(0f, 1f);
        stripe.rectTransform.pivot = new Vector2(0f, 0.5f);
        stripe.rectTransform.offsetMin = Vector2.zero;
        stripe.rectTransform.offsetMax = new Vector2(Stripe, 0f);
        TextMeshProUGUI brand = UiKit.NewText("Brand", stripe.transform, "MENG OS 98", 24f, Color.white, TextAlignmentOptions.Left);
        brand.rectTransform.anchorMin = brand.rectTransform.anchorMax = new Vector2(0.5f, 0f);
        brand.rectTransform.pivot = new Vector2(0f, 0.5f);
        brand.rectTransform.anchoredPosition = new Vector2(0f, 12f);
        brand.rectTransform.sizeDelta = new Vector2(200f, Stripe);
        brand.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 90f);

        for (int i = 0; i < labels.Length; i++)
        {
            Action action = actions[i];
            Image row = UiKit.NewImage("Item_" + i, inside, new Color(0f, 0f, 0f, 0f));
            row.raycastTarget = true;
            row.rectTransform.anchorMin = new Vector2(0f, 1f);
            row.rectTransform.anchorMax = new Vector2(1f, 1f);
            row.rectTransform.pivot = new Vector2(0.5f, 1f);
            row.rectTransform.offsetMin = new Vector2(Stripe + 2f, -(4f + RowHeight * (i + 1)));
            row.rectTransform.offsetMax = new Vector2(-2f, -(4f + RowHeight * i));

            Image picture = UiKit.NewImage("Picture", row.transform, Color.white, pictures[i]);
            UiKit.PlaceTopLeft(picture.rectTransform, 12f, 7f, 40f, 40f);
            TextMeshProUGUI text = UiKit.NewText("Label", row.transform, labels[i], 22f, Ink);
            UiKit.Stretch(text.rectTransform);
            text.margin = new Vector4(66f, 0f, 0f, 0f);

            Button button = row.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(() => { ShowStartMenu(false); Tick(); MarkOpened(); action(); });
            On(row.gameObject, EventTriggerType.PointerEnter, data => { row.color = Navy; text.color = Color.white; });
            On(row.gameObject, EventTriggerType.PointerExit, data => { row.color = new Color(0f, 0f, 0f, 0f); text.color = Ink; });
            _startRows.Add(row);
            _startLabels.Add(text);
        }

        _startMenu.gameObject.SetActive(false);
    }

    private void BuildBoot()
    {
        Image black = UiKit.NewImage("Boot", transform, Color.black);
        black.raycastTarget = true;
        _boot = black.rectTransform;
        UiKit.Stretch(_boot);

        _bootText = UiKit.NewText("Text", _boot, "", 27f, BootGrey, TextAlignmentOptions.TopLeft);
        UiKit.Stretch(_bootText.rectTransform);
        _bootText.margin = new Vector4(90f, 100f, 90f, 60f);
        _bootText.lineSpacing = 18f;

        Image logo = UiKit.NewImage("Logo", _boot, Color.white, PixelArt.Face(GameBalance.CharMeng));
        logo.rectTransform.anchorMin = logo.rectTransform.anchorMax = new Vector2(1f, 1f);
        logo.rectTransform.pivot = new Vector2(1f, 1f);
        logo.rectTransform.anchoredPosition = new Vector2(-110f, -110f);
        logo.rectTransform.sizeDelta = new Vector2(128f, 128f);

        // 운영체제가 뜨는 화면: 얼굴, 이름, 한 칸씩 차는 막대
        _splash = UiKit.NewRect("Splash", _boot);
        UiKit.Stretch(_splash);
        Image splashBack = UiKit.NewImage("Back", _splash, Color.black);
        UiKit.Stretch(splashBack.rectTransform);
        Image face = UiKit.NewImage("Face", _splash, Color.white, PixelArt.Face(GameBalance.CharMeng));
        Center(face.rectTransform, 0f, 150f, 192f, 192f);
        TextMeshProUGUI name = UiKit.NewText("Name", _splash, "MENG OS <color=#FFC826>98</color>", 76f, Color.white, TextAlignmentOptions.Center);
        Center(name.rectTransform, 0f, -20f, 900f, 100f);
        TextMeshProUGUI sub = UiKit.NewText("Sub", _splash, "시작하는 중...", 24f, BootGrey, TextAlignmentOptions.Center);
        Center(sub.rectTransform, 0f, -190f, 600f, 40f);

        const int Blocks = 14;
        const float BlockSize = 22f, BlockGap = 8f;
        RectTransform barInside;
        RectTransform bar = Bevel("Bar", _splash, false, Color.black, out barInside);
        Center(bar, 0f, -120f, Blocks * (BlockSize + BlockGap) + BlockGap + Edge * 4f, BlockSize + BlockGap * 2f + Edge * 4f);
        for (int i = 0; i < Blocks; i++)
        {
            Image block = UiKit.NewImage("Block_" + i, barInside, Characters.Color(GameBalance.CharMeng));
            UiKit.PlaceTopLeft(block.rectTransform, BlockGap + i * (BlockSize + BlockGap), BlockGap, BlockSize, BlockSize);
            block.gameObject.SetActive(false);
            _splashBlocks.Add(block.gameObject);
        }
        _splash.gameObject.SetActive(false);
    }
    #endregion

    #region 부팅
    private IEnumerator Boot(bool quick)
    {
        _booting = true;
        _boot.gameObject.SetActive(true);
        _splash.gameObject.SetActive(false);
        float pace = quick ? 0.3f : 1f;      // 한 번 본 뒤에는 빠르게 지나간다

        StringBuilder text = new StringBuilder();
        yield return BootLine(text, "<color=#FFFFFF>MENG BIOS v2.02</color>", 0.12f * pace);
        yield return BootLine(text, "Copyright (C) 2022, MENG SOFT", 0.5f * pace);
        yield return BootLine(text, "", 0.1f * pace);
        yield return BootLine(text, "MENG-586 CPU at 133MHz", 0.3f * pace);

        // 메모리를 세는 숫자가 올라간다
        const int Memory = 65536, Chunk = 4096;
        string before = text.ToString();
        for (int counted = Chunk; counted <= Memory; counted += Chunk)
        {
            _bootText.text = before + "Memory Test :  " + counted + "K";
            if (counted % (Chunk * 4) == 0) Tick();
            yield return Waits.Seconds(Step * pace);
        }
        yield return BootLine(text, "Memory Test :  " + Memory + "K OK", 0.25f * pace);
        yield return BootLine(text, "", 0.1f * pace);
        yield return BootLine(text, "Detecting IDE Primary Master ... MENG-HDD 1.2GB", 0.35f * pace);
        yield return BootLine(text, "Detecting IDE Primary Slave  ... CD-ROM 8X", 0.3f * pace);
        yield return BootLine(text, "Detecting Sound Card         ... BEEP-16", 0.45f * pace);
        yield return BootLine(text, "", 0.1f * pace);
        yield return BootLine(text, "Starting MENG-DOS...", 0.6f * pace);
        yield return BootLine(text, "", 0.1f * pace);
        yield return BootLine(text, "C:\\>cd MENGUE", 0.3f * pace);
        yield return BootLine(text, "C:\\MENGUE>desktop.exe_", 0.55f * pace);

        // 운영체제가 뜬다
        _splash.gameObject.SetActive(true);
        Thud();
        for (int i = 0; i < _splashBlocks.Count; i++)
        {
            _splashBlocks[i].SetActive(true);
            yield return Waits.Seconds(quick ? Step : Step * 2.5f);
        }
        yield return Waits.Seconds(0.35f);

        _bootRoutine = null;
        EndBoot();
    }

    private IEnumerator BootLine(StringBuilder text, string line, float wait)
    {
        text.Append(line).Append('\n');
        _bootText.text = text.ToString();
        if (line.Length > 0) Tick();
        yield return Waits.Seconds(wait);
    }

    /// <summary>부팅 화면을 끝까지 본 것과 같은 상태로 바로 넘긴다.</summary>
    public void SkipBoot()
    {
        if (!_booting) return;
        if (_bootRoutine != null) StopCoroutine(_bootRoutine);
        _bootRoutine = null;
        EndBoot();
    }

    private void EndBoot()
    {
        _booting = false;
        _bootedThisSession = true;
        if (GamePrefs.GetInt(GamePrefs.BootSeen, 0) != 1)
        {
            GamePrefs.SetInt(GamePrefs.BootSeen, 1);
            GamePrefs.Save();
        }
        _boot.gameObject.SetActive(false);
        StartCoroutine(Arrive());
    }

    // 바탕화면이 나타난다: 아이콘이 하나씩 톡톡 놓인다
    private IEnumerator Arrive()
    {
        Thud();
        for (int i = 0; i < _icons.Count; i++) _icons[i].root.gameObject.SetActive(false);
        for (int i = 0; i < _icons.Count; i++)
        {
            yield return Waits.Seconds(Step * 2f);
            _icons[i].root.gameObject.SetActive(true);
            Tick();
        }
    }
    #endregion

    #region 매 프레임
    private void Update()
    {
        if (PauseMenu.IsOpen) return;

        UpdateClock();
        if (_launching) return;

        if (_booting)
        {
            // 아무 키나 누르면 넘어간다 (Esc 는 여기서 쓰고, 일시정지로 넘기지 않는다)
            bool escape = GameInput.TakeEscape();
            if (escape || Input.anyKeyDown) SkipBoot();
            return;
        }

        if (_hover != null && Input.mousePositionDelta.sqrMagnitude > 0f) _hover();

        bool up = Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow);
        bool down = Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.DownArrow);
        bool side = Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.RightArrow);
        bool confirm = Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Space);

        if (_startMenu.gameObject.activeSelf)
        {
            if (GameInput.TakeEscape()) ShowStartMenu(false);
            return;
        }

        if (_dialog != null)
        {
            if (up || down || side) SelectRow(_dialogRows, ref _dialogIndex, 1 - _dialogIndex);
            else if (Input.GetKeyDown(KeyCode.Y)) AnswerDialog(true);
            else if (Input.GetKeyDown(KeyCode.N) || GameInput.TakeEscape()) AnswerDialog(false);
            else if (confirm) AnswerDialog(_dialogIndex == 0);
            return;
        }

        if (_focused != null && _focused == _game)
        {
            if (!_menuReady)
            {
                // 제목이 찍히는 중: 아무 키나 누르면 바로 끝낸다. 버릇처럼 두 번 누른 둘째 클릭은 빼고
                bool escape = GameInput.TakeEscape();
                bool secondClick = Input.GetMouseButtonDown(0) && IsSecondClick;
                if (escape || (Input.anyKeyDown && !secondClick)) FinishTyping();
                return;
            }
            if (up) MoveMenu(-1);
            else if (down) MoveMenu(1);
            else if (confirm) RunMenu(_menuIndex);
            else if (GameInput.TakeEscape()) Close(_game);
            return;
        }

        if (_focused != null)
        {
            if (confirm || GameInput.TakeEscape()) Close(_focused);
            return;
        }

        // 바탕화면
        if (up) SelectIcon((_selectedIcon + _icons.Count - 1) % _icons.Count);
        else if (down) SelectIcon((_selectedIcon + 1) % _icons.Count);
        else if (confirm) { Tick(); _icons[_selectedIcon].open(); }
    }

    private void UpdateClock()
    {
        DateTime now = DateTime.Now;
        if (now.Minute == _shownMinute) return;
        _shownMinute = now.Minute;
        int hour = now.Hour % 12;
        if (hour == 0) hour = 12;
        _clock.text = (now.Hour < 12 ? "오전 " : "오후 ") + hour + ":" + now.Minute.ToString("00");
    }
    #endregion

    #region 바탕화면의 아이콘, 시작 메뉴
    // 한 번 누르면 바로 연다
    private void ClickIcon(int index)
    {
        if (IsSecondClick) return;
        Focus(null);        // 키보드도 바탕화면으로 온다 (안 그러면 Enter 가 열려 있던 창에 먹는다)
        SelectIcon(index);
        Tick();
        MarkOpened();
        _icons[index].open();
    }

    private void MarkOpened()
    {
        _openedAt = Time.unscaledTime;
        _openedFrom = Input.mousePosition;
    }

    // 방금 눌러서 연 자리를 곧바로 또 누른 것. 버릇처럼 두 번 누른 둘째 클릭이므로 아무 일도 하지 않는다
    // (시작 메뉴의 줄을 두 번 누르면, 둘째 클릭은 메뉴가 닫힌 자리에 있던 아이콘이나 바탕에 떨어진다)
    private bool IsSecondClick
    {
        get { return Time.unscaledTime - _openedAt < SecondClick && (Input.mousePosition - _openedFrom).magnitude < SecondClickRange; }
    }

    private void SelectIcon(int index)
    {
        _selectedIcon = index;
        for (int i = 0; i < _icons.Count; i++)
        {
            _icons[i].labelBack.color = i == index ? Navy : new Color(0f, 0f, 0f, 0f);
        }
    }

    private void ShowStartMenu(bool show)
    {
        if (_startMenu.gameObject.activeSelf == show) return;
        _startMenu.gameObject.SetActive(show);
        if (show)
        {
            // 지난번에 누른 줄은 꺼질 때 강조가 풀리지 않는다 (꺼진 오브젝트에는 PointerExit 가 오지 않는다)
            for (int i = 0; i < _startRows.Count; i++)
            {
                _startRows[i].color = new Color(0f, 0f, 0f, 0f);
                _startLabels[i].color = Ink;
            }
            _startMenu.SetAsLastSibling();
            _boot.SetAsLastSibling();
            _cover.SetAsLastSibling();
            Tick();
        }
    }

    // Esc 로 여는 것과 같은 창 (소리, 화면)
    private void OpenSettings()
    {
        if (_booting || _launching || GameSystem.Instance == null) return;
        GameSystem.Instance.OpenSettings();
        Focus(_dialog != null ? _dialog : TopWindow());     // 닫은 뒤의 키보드는 보고 있던 창으로 돌아간다
    }

    private void Quit()
    {
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }
    #endregion

    #region 창
    // 창 하나를 만든다. 이미 열려 있으면 앞으로 가져오고 false
    private bool Open(string id, string title, Sprite picture, float width, float height, Vector2 center, out Window window)
    {
        ShowStartMenu(false);
        for (int i = 0; i < _windows.Count; i++)
        {
            if (_windows[i].id != id) continue;
            window = _windows[i];
            Focus(window);
            return false;
        }

        window = new Window { id = id };
        Window made = window;

        RectTransform inside;
        window.root = Bevel("Window_" + id, _windowLayer, true, Face, out inside, true);
        Center(window.root, center.x, center.y, width, height);
        On(window.root.gameObject, EventTriggerType.PointerDown, data => Focus(made));

        // 제목 줄: 잡고 끌면 창이 움직인다
        window.bar = UiKit.NewImage("Bar", inside, Navy);
        window.bar.raycastTarget = true;
        RectTransform bar = window.bar.rectTransform;
        bar.anchorMin = new Vector2(0f, 1f);
        bar.anchorMax = new Vector2(1f, 1f);
        bar.pivot = new Vector2(0.5f, 1f);
        bar.offsetMin = new Vector2(3f, -(3f + BarHeight));
        bar.offsetMax = new Vector2(-3f, -3f);
        On(window.bar.gameObject, EventTriggerType.PointerDown, data => Focus(made));
        On(window.bar.gameObject, EventTriggerType.Drag, data => Drag(made, data.delta));

        Image icon = UiKit.NewImage("Icon", bar, Color.white, picture);
        UiKit.PlaceTopLeft(icon.rectTransform, 7f, 5f, 32f, 32f);
        TextMeshProUGUI barText = UiKit.NewText("Title", bar, title, 22f, Color.white);
        UiKit.Stretch(barText.rectTransform);
        barText.margin = new Vector4(48f, 0f, 50f, 0f);

        RectTransform close;
        TextMeshProUGUI closeText;
        Push("Close", bar, "X", 20f, () => Close(made), out close, out closeText);
        close.anchorMin = close.anchorMax = new Vector2(1f, 0.5f);
        close.pivot = new Vector2(1f, 0.5f);
        close.anchoredPosition = new Vector2(-5f, 0f);
        close.sizeDelta = new Vector2(38f, 32f);

        window.body = UiKit.NewRect("Body", inside);
        window.body.anchorMin = Vector2.zero;
        window.body.anchorMax = Vector2.one;
        window.body.offsetMin = new Vector2(8f, 8f);
        window.body.offsetMax = new Vector2(-8f, -(BarHeight + 11f));

        // 작업 표시줄의 단추
        RectTransform taskInside;
        window.task = Bevel("Task_" + id, _taskbar, true, Face, out taskInside, true);
        window.taskFace = taskInside.GetComponent<Image>();
        Image taskIcon = UiKit.NewImage("Icon", taskInside, Color.white, picture);
        UiKit.PlaceTopLeft(taskIcon.rectTransform, 8f, 4f, 28f, 28f);
        TextMeshProUGUI taskText = UiKit.NewText("Label", taskInside, title, 19f, Ink);
        UiKit.Stretch(taskText.rectTransform);
        taskText.margin = new Vector4(44f, 0f, 6f, 0f);
        taskText.overflowMode = TextOverflowModes.Ellipsis;
        Button taskButton = window.task.gameObject.AddComponent<Button>();
        taskButton.transition = Selectable.Transition.None;
        taskButton.onClick.AddListener(() => { Tick(); Focus(made); });
        UiJuice.Attach(taskButton);
        KeepClick(taskButton);

        _windows.Add(window);
        LayoutTasks();
        Focus(window);
        StartCoroutine(Pop(window.root));
        Thud();
        return true;
    }

    // 창이 열릴 때: 작게 → 조금 작게 → 제 크기 (부드럽게 커지지 않는다)
    private IEnumerator Pop(RectTransform root)
    {
        float[] steps = { 0.55f, 0.8f, 1f };
        for (int i = 0; i < steps.Length; i++)
        {
            if (root == null) yield break;
            root.localScale = new Vector3(steps[i], steps[i], 1f);
            yield return Waits.Seconds(Step);
        }
    }

    // 창을 맨 앞으로 가져오고 키보드를 준다. null 이면 바탕화면으로
    private void Focus(Window window)
    {
        ShowStartMenu(false);
        if (window != null) window.root.SetAsLastSibling();

        // 물음 창이 열려 있는 동안에는 그 창이 늘 맨 위에 있고 키도 그 창이 받는다 (가려진 채로 답하지 않게)
        if (_dialog != null && window != _dialog)
        {
            _dialog.root.SetAsLastSibling();
            window = _dialog;
        }

        _focused = window;
        for (int i = 0; i < _windows.Count; i++)
        {
            bool front = _windows[i] == window;
            _windows[i].bar.color = front ? Navy : Shade;
            _windows[i].taskFace.color = front ? Pale : Face;
        }
    }

    private void Drag(Window window, Vector2 delta)
    {
        if (_launching) return;
        Vector2 position = window.root.anchoredPosition + delta / _canvas.scaleFactor;
        float halfWidth = window.root.sizeDelta.x * 0.5f, halfHeight = window.root.sizeDelta.y * 0.5f;
        Vector2 screen = ScreenSize * 0.5f;
        position.x = Mathf.Clamp(position.x, -screen.x - halfWidth + 120f, screen.x + halfWidth - 120f);
        position.y = Mathf.Clamp(position.y, -screen.y + TaskbarHeight - halfHeight + BarHeight, screen.y - halfHeight);
        window.root.anchoredPosition = position;
    }

    /// <summary>이 화면의 크기 (캔버스 단위). 화면 비율이 16:9 가 아니면 1920x1080 과 다르다.</summary>
    private Vector2 ScreenSize
    {
        get { return ((RectTransform)transform).rect.size; }
    }

    // 지금 맨 위에 보이는 창
    private Window TopWindow()
    {
        Window top = null;
        for (int i = 0; i < _windows.Count; i++)
        {
            if (top == null || _windows[i].root.GetSiblingIndex() > top.root.GetSiblingIndex()) top = _windows[i];
        }
        return top;
    }

    private void Close(Window window)
    {
        if (window == null || _launching) return;
        Tick();
        _hover = null;      // 사라지는 창의 줄에는 PointerExit 가 오지 않는다
        _windows.Remove(window);
        Destroy(window.root.gameObject);
        Destroy(window.task.gameObject);

        if (window == _game)
        {
            if (_typing != null) StopCoroutine(_typing);
            _typing = null;
            _game = null;
            _menu.Clear();
            _menuReady = false;
            if (_dialog != null) Close(_dialog);
        }
        if (window == _dialog)
        {
            _dialog = null;
            _dialogRows.Clear();
        }

        LayoutTasks();
        Focus(_dialog != null ? _dialog : TopWindow());
    }

    private void LayoutTasks()
    {
        const float Width = 250f;
        for (int i = 0; i < _windows.Count; i++)
        {
            UiKit.PlaceTopLeft(_windows[i].task, 170f + i * (Width + 6f), 8f, Width, TaskbarHeight - 14f);
        }
    }
    #endregion

    #region MENGUE.exe
    /// <summary>게임 창을 연다 (바탕화면의 MENGUE.exe).</summary>
    public void OpenGame()
    {
        if (_booting || _launching) return;

        Window window;
        if (!Open("game", "MENGUE.exe", PixelArt.Face(GameBalance.CharMeng), 900f, 640f, new Vector2(60f, 40f), out window)) return;
        _game = window;
        _menu.Clear();
        _menuReady = false;

        // 검은 화면 (게임이 도는 곳)
        RectTransform screen;
        RectTransform frame = Bevel("Screen", window.body, false, Color.black, out screen);
        UiKit.Stretch(frame);

        Color mine = Characters.Color(GameBalance.CharMeng);
        _gameTitle = UiKit.NewText("Title", screen, "", 132f, mine, TextAlignmentOptions.Center);
        Center(_gameTitle.rectTransform, 0f, 150f, 840f, 170f);
        _gameTitle.characterSpacing = 14f;

        TextMeshProUGUI goal = UiKit.NewText("Goal", screen, $"> ${GameBalance.GoalMoney:N0} 을 모아 던전을 탈출하자!", 24f, BootGrey, TextAlignmentOptions.Center);
        Center(goal.rectTransform, 0f, 50f, 840f, 36f);

        RunData saved = SaveGame.Load();
        AddMenuRow(_menu, screen, "새 게임", "", -40f, true, () => AskNewGame(saved != null));
        string detail = saved != null ? $"${saved.money:N0} · {Characters.Name(saved.character)}" : "저장 없음";
        AddMenuRow(_menu, screen, "이어하기", detail, -106f, saved != null, () => StartCoroutine(Launch(true)));
        AddMenuRow(_menu, screen, "끝내기", "", -172f, true, () => Close(_game));

        ProfileData record = Profile.Data;
        TextMeshProUGUI left = UiKit.NewText("Record", screen, $"캐릭터 {Profile.UnlockedCount}/{Characters.Count} · 클리어 {record.clears}회{NewCharacters()}", 19f, Shade);
        left.richText = true;
        left.rectTransform.anchorMin = left.rectTransform.anchorMax = new Vector2(0f, 0f);
        left.rectTransform.pivot = new Vector2(0f, 0f);
        left.rectTransform.anchoredPosition = new Vector2(22f, 14f);
        left.rectTransform.sizeDelta = new Vector2(580f, 28f);
        TextMeshProUGUI right = UiKit.NewText("Keys", screen, "W·S 고르기    E 실행", 19f, Shade, TextAlignmentOptions.Right);
        right.rectTransform.anchorMin = right.rectTransform.anchorMax = new Vector2(1f, 0f);
        right.rectTransform.pivot = new Vector2(1f, 0f);
        right.rectTransform.anchoredPosition = new Vector2(-22f, 14f);
        right.rectTransform.sizeDelta = new Vector2(420f, 28f);

        for (int i = 0; i < _menu.Count; i++) _menu[i].back.gameObject.SetActive(false);
        _menuIndex = saved != null ? 1 : 0;
        _typing = StartCoroutine(TypeTitle());
    }

    // 풀린 뒤 아직 선택 화면에서 보지 않은 캐릭터. 클리어로 풀린 것은 엔딩으로 바로 넘어가서 게임 안의 안내를 볼 수 없다
    private static string NewCharacters()
    {
        int count = 0, last = 0;
        for (int i = 0; i < Characters.Count; i++)
        {
            if (!Profile.IsUnlocked(i) || !Profile.IsFresh(i)) continue;
            count++;
            last = i;
        }
        if (count == 0) return "";

        string who = count == 1 ? Characters.Name(last) : count + "명";
        return $" · <color=#{ColorUtility.ToHtmlStringRGB(Characters.Color(GameBalance.CharMeng))}>NEW {who}</color>";
    }

    private const string GameName = "MENGUE";

    // 제목이 한 글자씩 찍히고, 메뉴가 한 줄씩 나온다
    private IEnumerator TypeTitle()
    {
        yield return Waits.Seconds(0.2f);
        for (int i = 1; i <= GameName.Length; i++)
        {
            _gameTitle.text = GameName.Substring(0, i);
            Thud();
            yield return Waits.Seconds(0.13f);
        }
        yield return Waits.Seconds(0.15f);
        for (int i = 0; i < _menu.Count; i++)
        {
            _menu[i].back.gameObject.SetActive(true);
            Tick();
            yield return Waits.Seconds(Step * 2f);
        }
        _typing = null;
        ShowMenu();
    }

    private void FinishTyping()
    {
        if (_game == null || _menuReady) return;
        if (_typing != null) StopCoroutine(_typing);
        _typing = null;
        ShowMenu();
    }

    private void ShowMenu()
    {
        _gameTitle.text = GameName;
        for (int i = 0; i < _menu.Count; i++) _menu[i].back.gameObject.SetActive(true);
        _menuReady = true;
        SelectRow(_menu, ref _menuIndex, _menuIndex);
    }

    private void AddMenuRow(List<MenuRow> rows, RectTransform parent, string label, string detail, float y, bool usable, Action run)
    {
        int index = rows.Count;
        MenuRow row = new MenuRow { name = label, run = run, usable = usable };

        row.back = UiKit.NewImage("Row_" + index, parent, new Color(0f, 0f, 0f, 0f));
        row.back.raycastTarget = true;
        Center(row.back.rectTransform, 0f, y, 520f, 56f);
        row.label = UiKit.NewText("Label", row.back.transform, label, 32f, Color.white);
        UiKit.Stretch(row.label.rectTransform);
        row.label.margin = new Vector4(64f, 0f, 0f, 0f);
        row.detail = UiKit.NewText("Detail", row.back.transform, detail, 20f, Shade, TextAlignmentOptions.Right);
        UiKit.Stretch(row.detail.rectTransform);
        row.detail.margin = new Vector4(0f, 0f, 20f, 0f);

        Button button = row.back.gameObject.AddComponent<Button>();
        button.transition = Selectable.Transition.None;
        bool inDialog = rows == _dialogRows;
        Action pick = () =>
        {
            if (inDialog) SelectRow(_dialogRows, ref _dialogIndex, index);
            else if (_menuReady && _dialog == null && row.usable) SelectRow(_menu, ref _menuIndex, index);
        };
        button.onClick.AddListener(() =>
        {
            if (inDialog) AnswerDialog(index == 0);
            else if (_menuReady && _dialog == null) RunMenu(index);
        });
        // 마우스가 움직일 때만 그 줄을 고른다 (Update). 멈춰 있는 마우스 밑으로 줄이 지나가거나 나타난 것까지 고르면
        // 물음 창이 튀어나오는 동안 "예"가, 제목이 다 나온 순간 마우스 밑의 줄이 저절로 골라진다
        On(row.back.gameObject, EventTriggerType.PointerEnter, data => _hover = pick);
        On(row.back.gameObject, EventTriggerType.PointerExit, data => { if (_hover == pick) _hover = null; });
        // 줄이 누름을 받아서 창까지 올라가지 않는다. 줄을 눌러도 그 창이 앞으로 오게 한다
        On(row.back.gameObject, EventTriggerType.PointerDown, data => Focus(inDialog ? _dialog : _game));
        UiJuice.Attach(button);

        rows.Add(row);
    }

    // 고른 줄은 색을 뒤집는다 (밝은 바탕에 검은 글자)
    private void SelectRow(List<MenuRow> rows, ref int current, int index)
    {
        if (index != current) Tick();
        current = index;
        bool dark = rows == _menu;        // 게임 창은 검은 화면, 물음 창은 회색 바탕
        Color mine = Characters.Color(GameBalance.CharMeng);
        for (int i = 0; i < rows.Count; i++)
        {
            MenuRow row = rows[i];
            bool on = i == index;
            if (dark)
            {
                row.back.color = on ? mine : new Color(0f, 0f, 0f, 0f);
                row.label.color = on ? Ink : row.usable ? mine : new Color(0.35f, 0.35f, 0.35f, 1f);
                row.detail.color = on ? Ink : Shade;
                row.label.text = (on ? "> " : "  ") + row.name;
            }
            else
            {
                row.back.color = on ? Navy : new Color(0f, 0f, 0f, 0f);
                row.label.color = on ? Color.white : Ink;
            }
        }
    }

    private void MoveMenu(int direction)
    {
        int index = _menuIndex;
        for (int i = 0; i < _menu.Count; i++)
        {
            index = (index + direction + _menu.Count) % _menu.Count;
            if (_menu[index].usable) break;
        }
        SelectRow(_menu, ref _menuIndex, index);
    }

    private void RunMenu(int index)
    {
        if (_launching || index < 0 || index >= _menu.Count) return;
        if (!_menu[index].usable) { Tick(); return; }
        SelectRow(_menu, ref _menuIndex, index);
        _menu[index].run();
    }

    // 저장된 진행이 있는데 새 게임을 고르면 한 번 묻는다
    private void AskNewGame(bool hasSave)
    {
        if (!hasSave) { StartCoroutine(Launch(false)); return; }

        Window window;
        if (!Open("ask", "MENGUE", PixelArt.Question, 560f, 250f, new Vector2(60f, 20f), out window)) return;
        _dialog = window;
        _dialogRows.Clear();

        TextMeshProUGUI text = UiKit.NewText("Text", window.body, "저장된 진행이 있습니다.\n처음부터 다시 시작할까요?", 23f, Ink, TextAlignmentOptions.Center);
        text.rectTransform.anchorMin = new Vector2(0f, 1f);
        text.rectTransform.anchorMax = new Vector2(1f, 1f);
        text.rectTransform.pivot = new Vector2(0.5f, 1f);
        text.rectTransform.anchoredPosition = new Vector2(0f, -14f);
        text.rectTransform.sizeDelta = new Vector2(0f, 84f);
        text.lineSpacing = 12f;

        for (int i = 0; i < 2; i++)
        {
            RectTransform inside;
            RectTransform button = Bevel("Button_" + i, window.body, true, Face, out inside);
            Center(button, i == 0 ? -110f : 110f, -58f, 180f, 50f);
            AddMenuRow(_dialogRows, inside, i == 0 ? "예 (Y)" : "아니오 (N)", "", 0f, true, null);
            MenuRow row = _dialogRows[i];
            UiKit.Stretch(row.back.rectTransform);
            row.label.fontSize = 22f;
            row.label.alignment = TextAlignmentOptions.Center;
            row.label.margin = Vector4.zero;
        }
        _dialogIndex = 1;       // 기본은 "아니오"
        SelectRow(_dialogRows, ref _dialogIndex, _dialogIndex);
    }

    private void AnswerDialog(bool yes)
    {
        if (_dialog == null || _launching) return;
        Close(_dialog);
        if (yes) StartCoroutine(Launch(false));
    }

    // 게임 창이 화면을 가득 채운 뒤(계단처럼) 메인 게임으로 넘어간다
    private IEnumerator Launch(bool resume)
    {
        if (_launching) yield break;
        _launching = true;
        ShowStartMenu(false);
        Thud();

        _cover.gameObject.SetActive(true);
        _cover.SetAsLastSibling();
        _cover.anchorMin = _cover.anchorMax = _cover.pivot = new Vector2(0.5f, 0.5f);
        Vector2 fromPosition = _game != null ? _game.root.anchoredPosition : Vector2.zero;
        Vector2 fromSize = _game != null ? _game.root.sizeDelta : new Vector2(900f, 640f);
        Vector2 fullSize = ScreenSize + new Vector2(80f, 80f);      // 화면 비율이 달라도 다 덮는다
        const int Steps = 4;
        for (int i = 1; i <= Steps; i++)
        {
            float t = i / (float)Steps;
            _cover.anchoredPosition = Vector2.Lerp(fromPosition, Vector2.zero, t);
            _cover.sizeDelta = Vector2.Lerp(fromSize, fullSize, t);
            yield return Waits.Seconds(Step * 1.5f);
        }

        // 다 덮은 뒤에는 네 변에 붙인다 (그 사이에 창 크기가 바뀌어도 바탕화면이 드러나지 않게)
        UiKit.Stretch(_cover, -40f);
        yield return Waits.Seconds(0.2f);

        if (resume && GameSystem.Instance != null)
        {
            GameSystem.Instance.ContinueGame();
        }
        else
        {
            SaveGame.Suspended = false;
            SceneManager.LoadScene("MainGame");
        }
    }

    /// <summary>게임 창의 메뉴를 고른 것처럼 게임을 시작한다 (0 새 게임, 1 이어하기).</summary>
    public void Choose(int index)
    {
        if (_game == null) return;
        FinishTyping();
        RunMenu(index);
    }
    #endregion

    #region 그 밖의 창
    private void OpenReadme()
    {
        Window window;
        if (!Open("readme", "읽어보기.txt - 메모장", NoteIcon, 760f, 560f, new Vector2(-250f, 70f), out window)) return;

        RectTransform paper;
        RectTransform frame = Bevel("Paper", window.body, false, Color.white, out paper);
        UiKit.Stretch(frame);

        string goal = $"${GameBalance.GoalMoney:N0}";
        TextMeshProUGUI text = UiKit.NewText("Text", paper,
            "MENGUE 읽어보기\n" +
            "----------------------------------------\n" +
            "이동<pos=30%>W A S D / 방향키\n" +
            "쓰기<pos=30%>E  (상점, 계단, 상자, 게시판)\n" +
            "상태창<pos=30%>Tab\n" +
            "막기<pos=30%>적의 차례에 고리에 맞춰 클릭 / Space\n" +
            "커맨드<pos=30%>전투 중 1, 2  (콤보를 쓴다)\n" +
            "설정<pos=30%>Esc  (일시정지, 소리, 화면)\n" +
            "----------------------------------------\n" +
            "동굴에서 적을 잡아 돈을 모으고,\n" +
            "집의 상점에서 강해지세요.\n" +
            $"{goal} 을 모으면 탈출합니다.",
            22f, Ink, TextAlignmentOptions.TopLeft);
        UiKit.Stretch(text.rectTransform);
        text.margin = new Vector4(20f, 16f, 16f, 12f);
        text.lineSpacing = 14f;
    }

    private void OpenSystem()
    {
        Window window;
        if (!Open("system", "시스템 정보", ComputerIcon, 620f, 470f, new Vector2(260f, -10f), out window)) return;

        Image face = UiKit.NewImage("Face", window.body, Color.white, PixelArt.Face(Profile.Data.lastCharacter));
        UiKit.PlaceTopLeft(face.rectTransform, 22f, 20f, 96f, 96f);

        ProfileData record = Profile.Data;
        TextMeshProUGUI head = UiKit.NewText("Head", window.body, "MENG OS 98\n<size=20>MENG-586 · 65536K RAM</size>", 30f, Ink, TextAlignmentOptions.TopLeft);
        UiKit.PlaceTopLeft(head.rectTransform, 140f, 24f, 430f, 90f);
        head.lineSpacing = 10f;

        RectTransform inside;
        RectTransform box = Bevel("Record", window.body, false, Color.white, out inside);
        box.anchorMin = Vector2.zero;
        box.anchorMax = Vector2.one;
        box.offsetMin = new Vector2(16f, 16f);
        box.offsetMax = new Vector2(-16f, -136f);
        TextMeshProUGUI text = UiKit.NewText("Text", inside,
            $"캐릭터 해금<pos=52%>{Profile.UnlockedCount} / {Characters.Count}\n" +
            $"클리어<pos=52%>{record.clears} 회\n" +
            $"가장 많이 모은 돈<pos=52%>${record.bestMoney:N0}\n" +
            $"완벽한 패링<pos=52%>{record.parries} 번\n" +
            $"기습<pos=52%>{record.ambushes} 번\n" +
            $"행운 칸의 대박<pos=52%>{record.luckJackpots} 번",
            22f, Ink, TextAlignmentOptions.TopLeft);
        UiKit.Stretch(text.rectTransform);
        text.margin = new Vector4(20f, 14f, 14f, 10f);
        text.lineSpacing = 12f;
    }

    private void OpenTrash()
    {
        Window window;
        if (!Open("trash", "휴지통", TrashIcon, 560f, 300f, new Vector2(-80f, -150f), out window)) return;

        RectTransform paper;
        RectTransform frame = Bevel("List", window.body, false, Color.white, out paper);
        UiKit.Stretch(frame);
        TextMeshProUGUI text = UiKit.NewText("Text", paper,
            "<color=#808080>이름<pos=58%>버린 날</color>\n" +
            "MoonSword.obj<pos=58%>2022-08\n" +
            "\n<color=#808080>칼은 이제 쓰지 않습니다. 몸으로 부딪칩니다.</color>",
            21f, Ink, TextAlignmentOptions.TopLeft);
        UiKit.Stretch(text.rectTransform);
        text.margin = new Vector4(18f, 14f, 14f, 10f);
        text.lineSpacing = 12f;
    }
    #endregion

    #region 도구
    // 도드라진(raised) 또는 움푹한 상자. 돌려주는 것은 바깥이고, 안쪽(내용을 놓는 곳)은 inside
    private static RectTransform Bevel(string objectName, Transform parent, bool raised, Color fill, out RectTransform inside, bool blockClicks = false)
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

    private static void Inset(RectTransform rect, float left, float bottom, float right, float top)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.offsetMin = new Vector2(left, bottom);
        rect.offsetMax = new Vector2(-right, -top);
    }

    private static void Center(RectTransform rect, float x, float y, float width, float height)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(x, y);
        rect.sizeDelta = new Vector2(width, height);
    }

    // 회색 단추
    private Button Push(string objectName, Transform parent, string label, float size, Action onClick, out RectTransform rect, out TextMeshProUGUI text)
    {
        RectTransform inside;
        rect = Bevel(objectName, parent, true, Face, out inside, true);
        text = UiKit.NewText("Label", inside, label, size, Ink, TextAlignmentOptions.Center);
        UiKit.Stretch(text.rectTransform);

        Button button = rect.gameObject.AddComponent<Button>();
        button.transition = Selectable.Transition.None;
        button.onClick.AddListener(() => { Tick(); onClick(); });
        UiJuice.Attach(button);
        KeepClick(button);
        return button;
    }

    // 누른 채 마우스가 조금(10픽셀) 움직여도 클릭으로 받는다: 끌기를 단추가 스스로 받게 한다.
    // EventTrigger 는 끌기도 받는 부품이라, 부모(바탕화면·작업 표시줄·제목 줄)의 것이 대신 받으면 uGUI 가 클릭을 취소한다
    private static void KeepClick(Button button)
    {
        button.gameObject.AddComponent<EventTrigger>();
    }

    private static void On(GameObject target, EventTriggerType type, Action<PointerEventData> action)
    {
        EventTrigger trigger = target.GetComponent<EventTrigger>();
        if (trigger == null) trigger = target.AddComponent<EventTrigger>();
        EventTrigger.Entry entry = new EventTrigger.Entry { eventID = type };
        entry.callback.AddListener(data => action((PointerEventData)data));
        trigger.triggers.Add(entry);
    }

    private void Tick()
    {
        Play(_tick, _tickVolume, SoundSettings.Effect);
    }

    private void Thud()
    {
        Play(_thud, _thudVolume, SoundSettings.Effect);
    }

    /// <summary>설정에서 바꾼 크기로 한 번 들려준다. 이 화면에는 음악이 없어서 배경음도 딸깍 소리로 들려준다.</summary>
    public void PlaySample(int kind)
    {
        Play(_tick, _tickVolume, kind);
    }

    // 이 씬의 소리는 믹서를 거치지 않는다. 설정한 크기를 직접 곱한다
    private static void Play(AudioSource source, float volume, int kind)
    {
        if (source == null || !source.isActiveAndEnabled) return;
        source.volume = volume * SoundSettings.Gain(kind);
        source.Play();
    }
    #endregion

    #region 아이콘 그림 (16x16)
    private static Sprite _computerIcon, _noteIcon, _gearIcon, _trashIcon, _powerIcon;

    private static Sprite ComputerIcon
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

    private static Sprite NoteIcon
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

    private static Sprite GearIcon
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

    private static Sprite TrashIcon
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

    private static Sprite PowerIcon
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
    #endregion
}
