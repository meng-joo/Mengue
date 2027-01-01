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
using static RetroKit;

/// <summary>
/// 바탕화면. 옛날 PC 가 켜지고(글자만 나오는 부팅 화면) → 회색 창의 바탕화면 → MENGUE.exe 를 실행하면 그 창 안에서 게임이 돌아간다.
/// 씬 파일에는 없고 씬이 바뀌어도 사라지지 않는다. Start · MainGame · END 씬이 차례로 열리고 닫히는 동안 이 화면은 그대로 있고,
/// 게임의 카메라가 그린 그림(GameView)을 게임 창이 보여 준다. 창의 □ 를 누르면 게임이 화면을 가득 채운다 (그때는 이 화면을 그리지 않는다).
/// 그림은 전부 코드로 그린다: 단색 상자를 겹친 도드라진 테두리와 PixelArt 아이콘. 움직임은 계단처럼 끊어진다.
/// </summary>
public class RetroDesktop : MonoBehaviour
{
    public static RetroDesktop Instance { get; private set; }

    /// <summary>게임이 돌고 있는데 게임 창이 아닌 곳(바탕화면, 다른 창, 설정)을 보고 있어서 게임을 멈춰 둔 상태인지.</summary>
    public static bool GameHeld { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Instance = null;
        GameHeld = false;
    }

    #region 모양
    private const float TaskbarHeight = 60f;
    private const float BarHeight = 42f;        // 창의 제목 줄
    private const float IconSize = 64f;         // 16x16 그림을 4배로
    private const float IconGap = 150f;
    private const float SecondClick = 0.45f;    // 버릇처럼 두 번 누른 것의 둘째 클릭으로 보는 시간과 거리(픽셀)
    private const float SecondClickRange = 20f;
    private const float DoubleClick = 0.5f;     // 아이콘을 두 번 눌러 여는 두 클릭의 간격
    private const float Step = 0.045f;          // 계단 한 칸의 시간

    // 게임 창: 아이콘이 늘어선 왼쪽을 비우고 남은 곳을 채운다. 테두리와 제목 줄이 차지하는 만큼(ChromeX, ChromeY)을 뺀 칸에 게임이 나온다
    private const float GameLeft = 232f;
    private const float GameMargin = 14f;
    private const float ChromeX = 30f;
    private const float ChromeY = 75f;
    // MainGame 화면의 위쪽에는 2022년의 창 제목 줄("명령 프롬프트")이 그려져 있다 (1080칸 중 71칸). 창 안에서는 잘라 내고 진짜 창의 제목 줄이 대신한다
    private const float GameBar = 71f / 1080f;
    private const float LoadHalfTime = 0.7f;    // 로딩 막대의 절반이 차는 데 걸리는 가장 짧은 시간
    private const float LoadFullHold = 0.15f;   // 다 찬 막대를 보여 주는 시간

    private const int UiLayer = 5;
    private const int PostLayer = 13;           // 바탕화면의 후처리만 있는 층. 게임의 후처리(12번 Post)와 섞이지 않는다
    private const float CameraHeight = -3000f;  // 바탕화면의 카메라는 게임의 맵이 보이지 않는 먼 곳에 둔다
    private const int BlackFrames = 3;          // 게임을 그리는 곳이 바뀐 뒤 캔버스의 크기가 자리 잡을 때까지 가려 두는 프레임
    #endregion

    /// <summary>바탕화면의 창 하나.</summary>
    public class Window
    {
        public string id;
        public RectTransform root;
        public RectTransform body;
        public Image bar;
        public RectTransform task;
        public Image taskFace;
        public TextMeshProUGUI title;
        public TextMeshProUGUI taskTitle;
        public bool overGame;       // 게임이 화면을 가득 채웠을 때도 그 위에 보이는 창 (설정, 물음)
        public Action closed;       // 창이 사라질 때 할 일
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
    private RectTransform _desktop, _dim, _windowLayer, _taskbar, _startMenu, _boot, _splash, _cover;
    private TextMeshProUGUI _clock, _bootText;
    private readonly List<GameObject> _splashBlocks = new List<GameObject>();
    private AudioSource _tick, _thud;
    private float _tickVolume = 1f, _thudVolume = 1f;       // 씬에서 정해 둔 크기. 낼 때마다 설정한 크기를 곱한다
    private Action _hover;      // 마우스가 올라가 있는 줄을 고르는 일
    private int _shownMinute = -1;

    private readonly List<Window> _windows = new List<Window>();
    private Window _focused;
    private readonly List<DesktopIcon> _icons = new List<DesktopIcon>();
    private int _selectedIcon;          // -1 이면 고른 아이콘이 없다
    private int _clickedIcon = -1;      // 방금 한 번 누른 아이콘 (한 번 더 누르면 열린다)
    private float _clickedAt;
    private Vector3 _clickedFrom;
    private float _openedAt = -1f;      // 아이콘이나 시작 메뉴의 줄을 눌러 무엇을 연 때와 그 자리
    private Vector3 _openedFrom;
    private readonly List<Image> _startRows = new List<Image>();                    // 시작 메뉴의 줄과 글자 (강조를 되돌리려고)
    private readonly List<TextMeshProUGUI> _startLabels = new List<TextMeshProUGUI>();

    private Camera _camera;
    private VolumeProfile _profile;     // 이 화면에서만 쓰는 후처리 값 (에셋의 복사본)
    private LensDistortion _curve;      // 화면의 굴곡
    private Vector2 _lastSize;

    private bool _booting, _launching;
    private Coroutine _bootRoutine;

    // MENGUE.exe 창
    private Window _game;
    private RectTransform _client;          // 창에서 게임이 보이는 칸
    private RectTransform _menuRoot;        // 시작 메뉴 (제목, 새 게임 ...)
    private LoadingScreen _loading;
    private Coroutine _loadRoutine;
    private RawImage _picture;              // 게임의 그림
    private GameObject _heldNote;
    private Image _sizeIcon;
    private readonly GameView _view = new GameView();
    private readonly Vector3[] _corners = new Vector3[4];
    private bool _running;                  // MainGame 이나 END 씬이 열려 있다
    private bool _full;                     // 게임 창이 화면을 가득 채운다
    private bool _pressed;                  // 게임 화면이 아닌 곳을 누르고 있다
    private bool _menuAfter;                // 게임을 끝낸 뒤 게임 창의 시작 메뉴로 (false 면 창을 닫고 바탕화면으로)
    private Vector2? _gameAt;               // 끌어다 놓은 자리
    private int _blackFrames;

    private TextMeshProUGUI _gameTitle;
    private readonly List<MenuRow> _menu = new List<MenuRow>();
    private int _menuIndex;
    private bool _menuReady;
    private Coroutine _typing;

    // 물음 창 ("처음부터 다시 시작할까요?", "게임을 끝낼까요?")
    private Window _dialog;
    private Action _dialogYes;
    private readonly List<MenuRow> _dialogRows = new List<MenuRow>();
    private int _dialogIndex;

    public bool IsBooting { get { return _booting; } }
    public bool IsGameOpen { get { return _game != null; } }
    public bool IsMenuReady { get { return _menuReady; } }
    /// <summary>게임(MainGame·END 씬)이 돌고 있는지.</summary>
    public bool IsRunning { get { return _running; } }
    /// <summary>게임 창이 화면을 가득 채우도록 해 두었는지.</summary>
    public bool IsFull { get { return _full; } }
    /// <summary>지금 게임이 화면을 가득 채우고 있어서 바탕화면이 보이지 않는지.</summary>
    public bool IsCovered { get { return _running && _full; } }
    /// <summary>부팅 중이거나 씬을 여는 중이라 아무것도 누를 수 없는지.</summary>
    public bool IsBusy { get { return _booting || _launching; } }
    /// <summary>로딩창이 떠 있는지 (게임은 그 뒤에서 멈춘 채로 준비한다).</summary>
    public static bool IsLoading { get { return Instance != null && Instance._loadRoutine != null; } }
    /// <summary>게임이 키보드와 마우스를 받고 있는지.</summary>
    public bool IsPlaying { get { return _running && _focused != null && _focused == _game; } }
    /// <summary>게임 위에 뜨는 창(설정, 물음)의 자리: 게임 창의 가운데.</summary>
    public Vector2 Middle { get { return _full || _game == null ? Vector2.zero : _game.root.anchoredPosition; } }
    /// <summary>키보드를 받고 있는 창. 바탕화면이면 null.</summary>
    public Window Focused { get { return _focused; } }

    #region 만들기
    /// <summary>씬이 열렸을 때 부른다 (GameSystem). 처음이면 바탕화면을 만들고, 그 뒤로는 그 바탕화면이 새 씬을 맞이한다.</summary>
    public static void OnSceneLoaded(Scene scene)
    {
        bool start = scene.name == "Start";
        if (!start && scene.name != "MainGame" && scene.name != "END") return;

        bool first = Instance == null;
        if (first)
        {
            GameObject go = new GameObject("__RetroDesktop", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(DesktopRaycaster));
            go.layer = UiLayer;
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<RetroDesktop>();
            Instance.Build();
        }

        Instance.CurveMouse(scene);
        if (!IsLoading) Instance._launching = false;     // 로딩창이 떠 있으면 다 찰 때까지 멈춰 둔다
        if (start) Instance.EnterStart(scene, first);
        else Instance.EnterGame(scene, first);
    }

    private void OnDestroy()
    {
        if (Instance == this) { Instance = null; GameHeld = false; }
        _view.Release();
        GameView.DestroyProfile(_profile);
        if (_camera != null) Destroy(_camera.gameObject);
    }

    private void Build()
    {
        _full = GamePrefs.GetInt(GamePrefs.GameFull, 0) == 1;
        BuildMonitor();

        CanvasScaler scaler = GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        BuildDesktop();

        Image cover = UiKit.NewImage("Cover", transform, Color.black);
        _cover = cover.rectTransform;
        UiKit.Stretch(_cover, -40f);
        _cover.gameObject.SetActive(false);

        // 게임이 화면을 가득 채운 채로 설정이나 물음 창이 뜨면 뒤의 게임을 어둡게 가리고 클릭도 막는다
        Image dim = UiKit.NewImage("Dim", transform, new Color(0f, 0f, 0f, 0.6f));
        dim.raycastTarget = true;
        _dim = dim.rectTransform;
        UiKit.Stretch(_dim);
        _dim.gameObject.SetActive(false);

        _windowLayer = UiKit.NewRect("Windows", transform);
        UiKit.Stretch(_windowLayer);
        BuildTaskbar();
        BuildStartMenu();
        BuildBoot();
        _boot.gameObject.SetActive(false);
    }

    // 이 화면의 카메라와 후처리. 씬에 있는 것을 쓰면 씬이 바뀔 때 함께 사라지므로 따로 만든다 (값은 Start 씬의 카메라와 같다)
    private void BuildMonitor()
    {
        GameObject eye = new GameObject("__DesktopCamera");
        DontDestroyOnLoad(eye);
        eye.transform.position = new Vector3(0f, CameraHeight, 0f);
        _camera = eye.AddComponent<Camera>();
        _camera.orthographic = true;
        _camera.orthographicSize = 5f;
        _camera.nearClipPlane = 0.3f;
        _camera.farClipPlane = 1000f;
        _camera.clearFlags = CameraClearFlags.SolidColor;
        _camera.backgroundColor = Color.black;
        _camera.cullingMask = 1 << UiLayer;
        _camera.depth = 50f;        // 게임의 카메라들이 그린 뒤에 그린다
        UniversalAdditionalCameraData data = _camera.GetUniversalAdditionalCameraData();
        data.renderPostProcessing = true;
        data.stopNaN = true;
        data.volumeLayerMask = 1 << PostLayer;

        Volume scene = FindAnyObjectByType<Volume>();
        if (scene != null && scene.sharedProfile != null)
        {
            GameObject post = new GameObject("Post");
            post.layer = PostLayer;
            post.transform.SetParent(eye.transform, false);
            Volume volume = post.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = scene.sharedProfile;
            _profile = volume.profile;      // 에셋이 아니라 복사본을 준다

            // 화면 가장자리의 색 번짐과 어둠을 줄인다 (구석에 있는 아이콘 이름과 시계를 읽을 수 있게)
            ChromaticAberration aberration;
            MengueVignette vignette;
            if (_profile.TryGet(out aberration)) aberration.intensity.value *= 0.3f;
            if (_profile.TryGet(out vignette)) vignette.intensity.value *= 0.7f;
            _profile.TryGet(out _curve);
        }

        // 씬의 캔버스와 같은 방식(카메라 앞)으로 그려서 후처리(번짐·화면 굴곡)가 그대로 걸리게 한다
        _canvas = GetComponent<Canvas>();
        _canvas.renderMode = RenderMode.ScreenSpaceCamera;
        _canvas.worldCamera = _camera;
        _canvas.planeDistance = 100f;
        _canvas.sortingOrder = 50;
    }

    /// <summary>
    /// 휘어 보이는 화면에서 마우스가 가리키는 실제 자리 (화면의 픽셀). 바탕화면이 보이지 않을 때는 그대로 돌려준다.
    /// 식은 URP 의 렌즈 왜곡(UberPost 의 DistortUV)과 같다.
    /// </summary>
    public Vector2 Straighten(Vector2 seen)
    {
        if (!_camera.enabled || _curve == null || !_curve.IsActive()) return seen;

        float intensity = _curve.intensity.value * 100f;
        float theta = Mathf.Deg2Rad * Mathf.Min(160f, 1.6f * Mathf.Max(Mathf.Abs(intensity), 1f));
        float sigma = 2f * Mathf.Tan(theta * 0.5f);
        Vector2 middle = _curve.center.value - new Vector2(0.5f, 0.5f);

        Vector2 uv = new Vector2(seen.x / Screen.width - 0.5f, seen.y / Screen.height - 0.5f) / _curve.scale.value;
        Vector2 arm = Vector2.Scale(new Vector2(_curve.xMultiplier.value, _curve.yMultiplier.value), uv - middle * 2f);
        float r = arm.magnitude;
        if (r > 1e-5f)
        {
            float bend = intensity > 0f ? Mathf.Tan(r * theta) / (r * sigma) : theta * Mathf.Atan(r * sigma) / r;
            uv += arm * (bend - 1f);
        }
        return new Vector2((uv.x + 0.5f) * Screen.width, (uv.y + 0.5f) * Screen.height);
    }

    // 씬마다 EventSystem 이 따로 있다
    private void CurveMouse(Scene scene)
    {
        GameObject[] roots = scene.GetRootGameObjects();
        for (int i = 0; i < roots.Length; i++)
        {
            BaseInputModule module = roots[i].GetComponentInChildren<BaseInputModule>(true);
            if (module != null && module.inputOverride == null) module.inputOverride = module.gameObject.AddComponent<CurvedInput>();
        }
    }

    #region 씬을 맞이하기
    // Start 씬: 처음이면 PC 를 켠다. 게임에서 돌아왔으면 켜져 있던 바탕화면이 그대로 이어진다
    private void EnterStart(Scene scene, bool first)
    {
        QuietOldStart(scene);
        _running = false;
        _pressed = false;
        _view.Release();
        CloseOverGame();

        if (first)
        {
            _bootRoutine = StartCoroutine(Boot(GamePrefs.GetInt(GamePrefs.BootSeen, 0) == 1));
        }
        else if (_menuAfter && _game != null)
        {
            BuildMenu();
            Focus(_game);
        }
        else
        {
            Remove(_game);
            Focus(TopWindow());
        }
        _menuAfter = false;
        ApplyView();
        RefreshSystem();
    }

    // MainGame·END 씬: 게임 창이 그 씬의 그림을 보여 준다. 죽어서 MainGame 이 다시 열릴 때도 온다
    private void EnterGame(Scene scene, bool first)
    {
        _running = true;
        if (_game == null)
        {
            // 에디터에서 이 씬을 바로 플레이했다: 바탕화면을 거치지 않은 것이므로 화면 가득으로 시작한다
            _full = true;
            OpenGameWindow();
        }
        ClearMenu();
        _view.Adopt(scene, scene.name == "MainGame" ? GameBar : 0f);
        if (scene.name == "MainGame") AddRestoreButton(scene);
        CloseOverGame();
        // 에디터에서 MainGame 을 바로 플레이했을 때도 집이 깔리는 동안은 로딩창으로 가린다
        if (scene.name == "MainGame" && !IsLoading) ShowLoading(Profile.Data.lastCharacter);
        ApplyView();
        Focus(_game);
    }

    // 게임 위에 뜨는 창(설정, 물음)은 씬이 바뀌면 닫는다
    private void CloseOverGame()
    {
        for (int i = _windows.Count - 1; i >= 0; i--) if (_windows[i].overGame) Remove(_windows[i]);
    }

    // 2022년의 시작 화면(작업 표시줄, 제목 글자, 게임 창, 배경 그림)은 끈다. 소리 둘(글자 찍는 소리, 쿵 소리)만 빌려 쓴다
    private void QuietOldStart(Scene scene)
    {
        StartMengueTitle oldTitle = FindAnyObjectByType<StartMengueTitle>(FindObjectsInactive.Include);
        GameClient oldClient = FindAnyObjectByType<GameClient>(FindObjectsInactive.Include);
        if (_thud == null && oldTitle != null) _thud = Borrow(oldTitle._audio, out _thudVolume);
        if (_tick == null && oldClient != null) _tick = Borrow(oldClient._audio, out _tickVolume);

        GameObject[] roots = scene.GetRootGameObjects();
        for (int i = 0; i < roots.Length; i++)
        {
            if (roots[i].GetComponent<Canvas>() != null || roots[i].GetComponent<SpriteRenderer>() != null) roots[i].SetActive(false);
            // 카메라는 이 화면의 것을 쓴다. 소리를 듣는 귀(AudioListener)가 붙어 있어서 오브젝트는 켜 둔다
            Camera view = roots[i].GetComponent<Camera>();
            if (view != null) view.enabled = false;
        }
    }

    // 씬의 소리는 씬과 함께 사라지므로 한 벌 옮겨 둔다.
    // 게임을 멈추면 모든 소리가 멈춘다. 이 둘은 그동안에도 들려야 한다 (창을 여닫는 소리, 크기를 바꿀 때의 소리)
    private AudioSource Borrow(AudioSource from, out float volume)
    {
        volume = 1f;
        if (from == null) return null;

        AudioSource own = gameObject.AddComponent<AudioSource>();
        own.playOnAwake = false;
        own.clip = from.clip;
        own.pitch = from.pitch;
        own.priority = from.priority;
        own.spatialBlend = 0f;
        own.ignoreListenerPause = true;
        volume = from.volume;
        return own;
    }

    // 게임이 화면을 가득 채웠을 때 보이는 2022년의 제목 줄에 "창으로 줄이기" 단추를 더한다 (X 단추를 복사해서 같은 모양이다)
    private void AddRestoreButton(Scene scene)
    {
        Transform exit = null;
        GameObject[] roots = scene.GetRootGameObjects();
        for (int i = 0; i < roots.Length && exit == null; i++)
        {
            if (roots[i].name == "ConsoleWindowCanvas") exit = roots[i].transform.Find("Exit");
        }
        if (exit == null) return;

        RectTransform restore = (RectTransform)Instantiate(exit.gameObject, exit.parent).transform;
        restore.name = "Restore";
        restore.anchoredPosition = ((RectTransform)exit).anchoredPosition - new Vector2(restore.sizeDelta.x, 0f);

        Button button = restore.GetComponentInChildren<Button>(true);
        button.onClick = new Button.ButtonClickedEvent();
        button.onClick.AddListener(() => SetFull(false));
        ColorBlock colors = button.colors;
        colors.highlightedColor = new Color(0.55f, 0.7f, 1f, 1f);       // X 는 빨개진다
        button.colors = colors;

        for (int i = 0; i < button.transform.childCount; i++) button.transform.GetChild(i).gameObject.SetActive(false);
        Image icon = UiKit.NewImage("Icon", button.transform, Color.white, RestoreIcon);
        Center(icon.rectTransform, 0f, 0f, 36f, 36f);
    }
    #endregion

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
        On(back.gameObject, EventTriggerType.PointerDown, data => { if (IsSecondClick) return; SelectIcon(-1); Focus(null); });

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
        UpdateClock();
        if (_launching) return;

        if (_booting)
        {
            // 아무 키나 누르면 넘어간다 (Esc 는 여기서 쓰고, 설정을 여는 데로 넘기지 않는다)
            bool escape = GameInput.TakeEscape();
            if (escape || Input.anyKeyDown) SkipBoot();
            return;
        }

        if (Input.GetKeyDown(KeyCode.F11))
        {
            if (_game != null) SetFull(!_full);
            return;
        }
        if (PauseMenu.HasFocus) return;     // 설정 창의 키는 그 창이 받는다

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
            if (_running) return;       // 게임이 받는다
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
        if (up) SelectIcon(_selectedIcon <= 0 ? _icons.Count - 1 : _selectedIcon - 1);
        else if (down) SelectIcon((_selectedIcon + 1) % _icons.Count);
        else if (confirm && _selectedIcon >= 0) { Tick(); _icons[_selectedIcon].open(); }
    }

    // 창이 움직이거나 화면 크기가 바뀐 뒤에 맞춘다
    private void LateUpdate()
    {
        if (_pressed && !Input.GetMouseButton(0)) _pressed = false;

        // 멈추는 것은 그 자리에서(Hold), 다시 돌리는 것은 여기서 한다. 창을 닫은 Enter 나 게임 창을 누른 클릭을 같은 프레임에 게임이 또 받지 않게
        if (GameHeld != ShouldHold) SetHeld(!GameHeld);
        else ShowHeldNote();

        if (_lastSize != ScreenSize)
        {
            _lastSize = ScreenSize;
            LayoutGame();
        }
        PlacePicture();
        if (_blackFrames > 0 && --_blackFrames == 0) ShowPicture();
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
    // 한 번 누르면 골라지기만 하고, 이어서 한 번 더 누르면 연다
    private void ClickIcon(int index)
    {
        if (IsSecondClick) return;      // 세 번 누른 마지막 클릭, 시작 메뉴를 두 번 누른 둘째 클릭
        bool twice = index == _clickedIcon && Time.unscaledTime - _clickedAt < DoubleClick
            && (Input.mousePosition - _clickedFrom).magnitude < SecondClickRange;
        _clickedIcon = twice ? -1 : index;
        _clickedAt = Time.unscaledTime;
        _clickedFrom = Input.mousePosition;

        Focus(null);        // 키보드도 바탕화면으로 온다 (안 그러면 Enter 가 열려 있던 창에 먹는다). 돌고 있던 게임은 멈춘다
        SelectIcon(index);
        Tick();
        if (!twice) return;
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
        if (index < 0) _clickedIcon = -1;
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
            Tick();
            Hold();
        }
    }

    // Esc 로 여는 것과 같은 창 (소리, 화면)
    private void OpenSettings()
    {
        if (_booting || _launching || GameSystem.Instance == null) return;
        ShowStartMenu(false);
        GameSystem.Instance.OpenSettings();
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
    /// <summary>창 하나를 만든다. 이미 열려 있으면 앞으로 가져오고 false. 내용은 window.body 에 놓는다.</summary>
    public bool Open(string id, string title, Sprite picture, float width, float height, Vector2 center, out Window window, bool overGame = false)
    {
        ShowStartMenu(false);
        for (int i = 0; i < _windows.Count; i++)
        {
            if (_windows[i].id != id) continue;
            window = _windows[i];
            Focus(window);
            return false;
        }

        window = new Window { id = id, overGame = overGame };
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
        window.title = barText;

        RectTransform close;
        TextMeshProUGUI closeText;
        Push("Close", bar, "X", 20f, () => { if (made == _game && _running) LeaveGame(); else Close(made); }, out close, out closeText);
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
        window.taskTitle = taskText;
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
        ShowDim();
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
            for (float t = 0f; t < Step; t += Time.unscaledDeltaTime) yield return null;       // 게임을 멈춰 둔 동안에도 열린다
        }
    }

    /// <summary>창을 맨 앞으로 가져오고 키보드를 준다. null 이면 바탕화면으로</summary>
    public void Focus(Window window)
    {
        ShowStartMenu(false);

        // 게임으로 돌아가면 설정 창은 닫는다 (게임 창이 커서 뒤로 숨는다)
        if (window != null && window == _game && _running && _dialog == null) Remove(Find(PauseMenu.WindowId));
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
        Hold();
    }

    private Window Find(string id)
    {
        for (int i = 0; i < _windows.Count; i++) if (_windows[i].id == id) return _windows[i];
        return null;
    }

    private void Drag(Window window, Vector2 delta)
    {
        if (_launching || (window == _game && _full)) return;
        Vector2 position = window.root.anchoredPosition + delta / _canvas.scaleFactor;
        if (window == _game)
        {
            // 게임의 그림은 화면 안에만 그릴 수 있어서 이 창은 화면 밖으로 나가지 않는다
            _gameAt = position;
            LayoutGame();
            return;
        }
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

    /// <summary>게임 창으로 돌아간다. 게임이 돌고 있지 않으면 지금 맨 위의 창.</summary>
    public void FocusGame()
    {
        Focus(_running ? _game : TopWindow());
    }

    // 지금 맨 위에 보이는 창
    private Window TopWindow()
    {
        Window top = null;
        for (int i = 0; i < _windows.Count; i++)
        {
            if (IsCovered && !_windows[i].overGame && _windows[i] != _game) continue;       // 게임 뒤에 가려진 창들
            if (top == null || _windows[i].root.GetSiblingIndex() > top.root.GetSiblingIndex()) top = _windows[i];
        }
        return top;
    }

    /// <summary>창을 닫고, 그 뒤에 있던 창으로 키보드를 넘긴다.</summary>
    public void Close(Window window)
    {
        if (window == null || _launching) return;
        Tick();
        Remove(window);
        Focus(_dialog != null ? _dialog : TopWindow());
    }

    private void Remove(Window window)
    {
        if (window == null || !_windows.Remove(window)) return;
        _hover = null;      // 사라지는 창의 줄에는 PointerExit 가 오지 않는다
        if (_focused == window) _focused = null;
        Destroy(window.root.gameObject);
        Destroy(window.task.gameObject);

        if (window == _game)
        {
            ClearMenu();
            _game = null;
            _client = null;
            _picture = null;
            _heldNote = null;
            Remove(_dialog);
            ApplyView();
        }
        if (window == _dialog)
        {
            _dialog = null;
            _dialogYes = null;
            _dialogRows.Clear();
        }

        LayoutTasks();
        ShowDim();
        if (window.closed != null) window.closed();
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
        if (OpenGameWindow()) BuildMenu();
    }

    private bool OpenGameWindow()
    {
        Vector2 size, center;
        GameWindowRect(out size, out center);
        Window window;
        if (!Open("game", "MENGUE.exe", PixelArt.Face(GameBalance.CharMeng), size.x, size.y, center, out window)) return false;
        _game = window;
        _gameAt = null;
        window.body.offsetMin = new Vector2(3f, 3f);        // 다른 창보다 테두리를 얇게 해서 화면을 넓게 쓴다
        window.body.offsetMax = new Vector2(-3f, -(BarHeight + 6f));

        // 제목 줄의 □ 단추: 화면 가득 ↔ 창
        RectTransform sizer;
        TextMeshProUGUI none;
        Push("Size", window.bar.rectTransform, "", 20f, () => SetFull(!_full), out sizer, out none);
        sizer.anchorMin = sizer.anchorMax = new Vector2(1f, 0.5f);
        sizer.pivot = new Vector2(1f, 0.5f);
        sizer.anchoredPosition = new Vector2(-47f, 0f);
        sizer.sizeDelta = new Vector2(38f, 32f);
        _sizeIcon = UiKit.NewImage("Icon", sizer, Color.white, MaxIcon);
        Center(_sizeIcon.rectTransform, 0f, 0f, 18f, 18f);

        // 검은 화면 (게임이 도는 곳)
        RectTransform frame = Bevel("Screen", window.body, false, Color.black, out _client);
        UiKit.Stretch(frame);

        _picture = UiKit.NewRect("Picture", _client).gameObject.AddComponent<RawImage>();
        UiKit.Stretch(_picture.rectTransform);
        _picture.raycastTarget = true;
        _picture.enabled = false;
        On(_picture.gameObject, EventTriggerType.PointerDown, data => Focus(_game));

        Image note = UiKit.NewImage("HeldNote", _client, new Color(0f, 0f, 0f, 0.55f));
        UiKit.Stretch(note.rectTransform);
        TextMeshProUGUI noteText = UiKit.NewText("Text", note.transform, "일시정지\n<size=24>여기를 누르면 이어집니다</size>", 52f, Color.white, TextAlignmentOptions.Center);
        UiKit.Stretch(noteText.rectTransform);
        noteText.lineSpacing = 20f;
        _heldNote = note.gameObject;
        _heldNote.SetActive(false);

        LayoutGame();
        ApplyView();
        return true;
    }

    // 창으로 볼 때의 크기와 처음 자리. 게임이 16:9 로 꽉 차도록 가로에 세로를 맞춘다
    private void GameWindowRect(out Vector2 size, out Vector2 center)
    {
        Vector2 screen = ScreenSize;
        float roomX = screen.x - GameLeft - GameMargin, roomY = screen.y - TaskbarHeight - GameMargin * 2f;
        const float Ratio = 9f / 16f * (1f - GameBar);
        float width = Mathf.Floor(Mathf.Min(roomX - ChromeX, (roomY - ChromeY) / Ratio));
        size = new Vector2(width + ChromeX, Mathf.Round(width * Ratio) + ChromeY);
        center = new Vector2(GameLeft + (roomX - size.x) * 0.5f + size.x * 0.5f - screen.x * 0.5f, TaskbarHeight * 0.5f);
    }

    // 게임 창의 크기와 자리를 지금의 화면에 맞춘다
    private void LayoutGame()
    {
        if (_game == null || _client == null) return;

        if (_full)
        {
            UiKit.Stretch(_game.root);
        }
        else
        {
            Vector2 size, center;
            GameWindowRect(out size, out center);
            if (_gameAt.HasValue)
            {
                Vector2 half = (ScreenSize - size) * 0.5f;
                center.x = Mathf.Clamp(_gameAt.Value.x, -half.x, half.x);
                center.y = Mathf.Clamp(_gameAt.Value.y, Mathf.Min(half.y, TaskbarHeight - half.y), half.y);
                _gameAt = center;
            }
            Center(_game.root, center.x, center.y, size.x, size.y);
        }

        if (_menuRoot != null)
        {
            Vector2 room = _client.rect.size;
            float scale = Mathf.Min(room.x / 1000f, room.y / 640f);
            _menuRoot.localScale = new Vector3(scale, scale, 1f);
        }
    }

    /// <summary>게임 창을 화면 가득 키우거나(true) 창으로 줄인다. 고른 것은 다음에 켤 때도 남는다.</summary>
    public void SetFull(bool full)
    {
        if (_launching || _booting || _full == full) return;
        _full = full;
        GamePrefs.SetInt(GamePrefs.GameFull, full ? 1 : 0);
        GamePrefs.Save();
        Thud();
        ApplyView();
        if (GameSystem.Instance != null) GameSystem.Instance.RefreshSettings();
    }

    // 지금 상태(게임이 도는지, 화면 가득인지)에 맞게 화면을 다시 짠다
    private void ApplyView()
    {
        bool covered = IsCovered;

        // 화면 가득: 게임의 카메라가 화면에 바로 그리고 바탕화면은 그리지 않는다. 설정과 물음 창만 그 위에 뜬다
        _camera.enabled = !covered;
        _canvas.renderMode = covered ? RenderMode.ScreenSpaceOverlay : RenderMode.ScreenSpaceCamera;
        if (!covered)
        {
            _canvas.worldCamera = _camera;
            _canvas.planeDistance = 100f;
        }
        _canvas.sortingOrder = covered ? 30000 : 50;

        _desktop.gameObject.SetActive(!covered);
        _taskbar.gameObject.SetActive(!covered && !(_full && _game != null));
        for (int i = 0; i < _windows.Count; i++) _windows[i].root.gameObject.SetActive(!covered || _windows[i].overGame);
        if (_sizeIcon != null) _sizeIcon.sprite = _full ? RestoreIcon : MaxIcon;
        LayoutGame();
        PlaceLoading();
        ShowDim();

        if (covered) _view.Fill();
        // 캔버스들의 크기는 다음 프레임에 맞춰진다. 그때까지 게임 화면을 검게 가려 둔다
        _blackFrames = _running ? BlackFrames : 0;
        ShowPicture();
        PlacePicture();

        // 다른 창을 보다가 화면을 가득 채웠다: 그 창은 이제 보이지 않으므로 게임으로 돌아간다
        if (covered && (_focused == null || (_focused != _game && !_focused.overGame))) Focus(_game);
        Hold();
    }

    // 게임의 카메라가 창의 자리에 그리게 하고, 창은 그 그림에서 자기 자리를 보여 준다
    private void PlacePicture()
    {
        if (!_running || _full || _game == null || _client == null) return;

        _client.GetWorldCorners(_corners);
        Vector2 min = RectTransformUtility.WorldToScreenPoint(_camera, _corners[0]);
        Vector2 max = RectTransformUtility.WorldToScreenPoint(_camera, _corners[2]);
        _view.Place(Rect.MinMaxRect(min.x, min.y, max.x, max.y));

        RenderTexture picture = _view.Picture;
        _picture.texture = picture;
        _picture.uvRect = new Rect(min.x / picture.width, min.y / picture.height, (max.x - min.x) / picture.width, (max.y - min.y) / picture.height);
    }

    private void ShowPicture()
    {
        bool ready = _running && _blackFrames == 0;
        if (_picture != null) _picture.enabled = ready && !_full;
        _cover.gameObject.SetActive(IsCovered && !ready);
    }

    private void ShowDim()
    {
        bool show = false;
        for (int i = 0; i < _windows.Count; i++) show |= _windows[i].overGame;
        _dim.gameObject.SetActive(show && IsCovered);
    }

    #region 게임 멈추기
    private bool ShouldHold
    {
        get { return _running && (_pressed || _launching || _focused == null || _focused != _game || _startMenu.gameObject.activeSelf); }
    }

    private void Hold()
    {
        if (!GameHeld && ShouldHold) SetHeld(true);
    }

    private void SetHeld(bool held)
    {
        GameHeld = held;
        BattleSpeed.Refresh();
        AudioListener.pause = held;
        ShowHeldNote();
    }

    // 창을 끌거나 제목 줄을 누르고 있는 동안에는 띄우지 않는다
    private void ShowHeldNote()
    {
        if (_heldNote == null) return;
        bool show = GameHeld && !_launching && (_focused != _game || _startMenu.gameObject.activeSelf);
        if (_heldNote.activeSelf != show) _heldNote.SetActive(show);
    }

    /// <summary>게임 화면이 아닌 곳을 눌렀다 (DesktopRaycaster). 뗄 때까지 게임을 멈춘다.</summary>
    public void HoldWhilePressed()
    {
        if (!_running) return;
        _pressed = true;
        Hold();
    }

    /// <summary>그 자리의 마우스를 게임에 넘길지: 돌고 있는 게임의 그림 위일 때만.</summary>
    public bool PassesToGame(GameObject hit)
    {
        return _running && !GameHeld && _picture != null && hit == _picture.gameObject;
    }
    #endregion

    #region 게임 끝내기
    /// <summary>게임 창의 X. 저장하고 바탕화면으로 돌아간다. 엔딩에서는 묻지 않고 게임 창의 시작 메뉴로 간다.</summary>
    public void LeaveGame()
    {
        if (!_running || _launching) return;
        if (GameManager.instance == null) { Leave(true); return; }

        bool battle = PlayerBehave._playerState == PlayerBehave.PlayerState.BATTLE;
        string what = SaveGame.Suspended || GameManager.PickPending ? "" : battle ? "\n이 전투는 저장되지 않습니다." : "\n진행은 저장됩니다.";
        Ask("게임을 끝낼까요?" + what, () => Leave(false));
    }

    /// <summary>캐릭터 선택의 Back. 아직 시작한 것이 없으므로 묻지 않고 게임 창의 시작 메뉴로 돌아간다.</summary>
    public void BackToMenu()
    {
        if (_running && !_launching) Leave(true);
    }

    private void Leave(bool toMenu)
    {
        SaveGame.Save();
        _menuAfter = toMenu;
        _launching = true;      // 씬이 바뀔 때까지 아무것도 눌리지 않는다
        Hold();
        SceneManager.LoadScene("Start");
    }
    #endregion

    private void ClearMenu()
    {
        if (_typing != null) StopCoroutine(_typing);
        _typing = null;
        _menu.Clear();
        _menuReady = false;
        _hover = null;
        if (_menuRoot != null) Destroy(_menuRoot.gameObject);
        _menuRoot = null;
    }

    private void BuildMenu()
    {
        ClearMenu();
        _menuRoot = UiKit.NewRect("Menu", _client);
        Center(_menuRoot, 0f, 0f, 1000f, 640f);
        RectTransform screen = _menuRoot;

        Color mine = Characters.Color(GameBalance.CharMeng);
        _gameTitle = UiKit.NewText("Title", screen, "", 132f, mine, TextAlignmentOptions.Center);
        Center(_gameTitle.rectTransform, 0f, 150f, 840f, 170f);
        _gameTitle.characterSpacing = 14f;

        TextMeshProUGUI goal = UiKit.NewText("Goal", screen, $"> ${GameBalance.GoalMoney:N0} 을 모아 던전을 탈출하자!", 24f, BootGrey, TextAlignmentOptions.Center);
        Center(goal.rectTransform, 0f, 50f, 840f, 36f);

        RunData saved = SaveGame.Load();
        AddMenuRow(_menu, screen, "새 게임", "", -40f, true, () => AskNewGame(saved != null));
        string detail = saved != null ? $"${saved.money:N0} · {Characters.Name(saved.character)}" : "저장 없음";
        AddMenuRow(_menu, screen, "이어하기", detail, -106f, saved != null, () => Launch(true));
        AddMenuRow(_menu, screen, "끝내기", "", -172f, true, () => Close(_game));

        ProfileData record = Profile.Data;
        TextMeshProUGUI left = UiKit.NewText("Record", screen, $"캐릭터 {Profile.UnlockedCount}/{Characters.Count} · 클리어 {record.clears}회{NewCharacters()}", 17f, Shade);
        left.richText = true;
        left.rectTransform.anchorMin = left.rectTransform.anchorMax = new Vector2(0f, 0f);
        left.rectTransform.pivot = new Vector2(0f, 0f);
        left.rectTransform.anchoredPosition = new Vector2(22f, 16f);
        left.rectTransform.sizeDelta = new Vector2(580f, 28f);
        TextMeshProUGUI right = UiKit.NewText("Keys", screen, "W·S 고르기    E 실행    F11 화면 가득", 17f, Shade, TextAlignmentOptions.Right);
        right.rectTransform.anchorMin = right.rectTransform.anchorMax = new Vector2(1f, 0f);
        right.rectTransform.pivot = new Vector2(1f, 0f);
        right.rectTransform.anchoredPosition = new Vector2(-22f, 16f);
        right.rectTransform.sizeDelta = new Vector2(420f, 28f);

        LayoutGame();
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
        if (!hasSave) { Launch(false); return; }
        Ask("저장된 진행이 있습니다.\n처음부터 다시 시작할까요?", () => Launch(false));
    }

    // 예 / 아니오를 묻는 창. 답할 때까지 다른 창 위에 있다
    private void Ask(string question, Action yes)
    {
        if (_dialog != null) { Focus(_dialog); return; }

        Window window;
        if (!Open("ask", "MENGUE", PixelArt.Question, 560f, 250f, Middle, out window, true)) return;
        _dialog = window;
        _dialogYes = yes;
        _dialogRows.Clear();

        TextMeshProUGUI text = UiKit.NewText("Text", window.body, question, 23f, Ink, TextAlignmentOptions.Center);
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
        Action run = yes ? _dialogYes : null;
        Close(_dialog);
        if (run != null) run();
    }

    // 시작 메뉴가 사라지고 로딩창이 뜬다. 메인 게임의 씬이 열리면 이 창이 그 씬의 그림을 보여 준다 (EnterGame)
    private void Launch(bool resume)
    {
        if (_launching || _game == null) return;
        ShowStartMenu(false);
        Thud();
        ClearMenu();

        RunData saved = resume ? SaveGame.Load() : null;
        LoadGame(saved, saved != null ? saved.character : Profile.Data.lastCharacter);
    }

    /// <summary>죽었을 때: 로딩창을 거쳐 새 판을 시작한다.</summary>
    public void Restart()
    {
        if (!_launching) LoadGame(null, GameManager.Run.character);
    }

    private void LoadGame(RunData saved, int character)
    {
        _launching = true;
        NewLoading(character);
        Hold();
        _loadRoutine = StartCoroutine(LoadScene(saved));
    }

    /// <summary>이미 열려 있는 게임을 로딩창으로 가린다 (캐릭터를 고른 뒤). 다 차면 저절로 걷힌다.</summary>
    public void ShowLoading(int character)
    {
        _launching = true;
        NewLoading(character);
        Hold();
        _loadRoutine = StartCoroutine(FillLoading(0f));
    }

    // 띄울 때마다 새로 만든다. 하나를 돌려쓰면, 닫힌 게임 창에서 빼내 새 창에 넣은 뒤로는 켜져 있어도 그려지지 않는다
    private void NewLoading(int character)
    {
        if (_loading != null) _loading.Hide();
        _loading = LoadingScreen.Create(transform);
        On(_loading.Panel, EventTriggerType.PointerDown, data => { if (_game != null) Focus(_game); });
        PlaceLoading();
        _loading.Show(character);
    }

    // 막대의 앞쪽 절반은 씬을 읽는 동안, 뒤쪽 절반은 열린 씬이 자리 잡는 동안 찬다
    private IEnumerator LoadScene(RunData saved)
    {
        AsyncOperation load = SceneManager.LoadSceneAsync("MainGame");
        load.allowSceneActivation = false;
        float shown = 0f;
        while (shown < 0.5f || load.progress < 0.9f)
        {
            shown = Mathf.MoveTowards(shown, Mathf.Min(0.5f, load.progress), LoadStep);
            _loading.SetProgress(shown);
            yield return null;
        }

        // 씬이 열리면 GameManager 가 이 값을 받아 이번 판으로 쓴다 (null 이면 새 판)
        GameManager.PendingRun = saved;
        SaveGame.Suspended = false;
        load.allowSceneActivation = true;
        while (!load.isDone) yield return null;
        yield return FillLoading(0.5f);
    }

    private IEnumerator FillLoading(float shown)
    {
        while (shown < 1f)
        {
            shown = Mathf.MoveTowards(shown, 1f, LoadStep);
            _loading.SetProgress(shown);
            yield return null;
        }
        for (float t = 0f; t < LoadFullHold; t += Time.unscaledDeltaTime) yield return null;

        _loadRoutine = null;
        _launching = false;
        yield return null;      // 그동안 집에 캐릭터와 상태 표시가 나타난다
        yield return null;
        // 그 사이에 캐릭터를 골라 로딩창이 다시 떴으면 그쪽이 걷는다
        if (_loadRoutine == null && _loading != null) _loading.Open();
    }

    // 씬이 열리는 순간의 긴 프레임에 막대가 한꺼번에 차지 않게 한다
    private static float LoadStep
    {
        get { return Mathf.Min(Time.unscaledDeltaTime, 0.05f) * 0.5f / LoadHalfTime; }
    }

    // 창일 때는 게임 창 안에, 화면 가득일 때는 게임 위에 (2022년의 제목 줄은 남겨 두고) 놓는다
    private void PlaceLoading()
    {
        if (_loading == null) return;
        RectTransform rect = (RectTransform)_loading.transform;
        bool covered = IsCovered || _client == null;
        rect.SetParent(covered ? transform : _client, false);
        if (covered) rect.SetSiblingIndex(_cover.GetSiblingIndex() + 1);
        else rect.SetAsLastSibling();
        UiKit.Stretch(rect);
        if (covered) rect.anchorMax = new Vector2(1f, 1f - GameBar);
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
        if (!Open("readme", "읽어보기.txt - 메모장", NoteIcon, 760f, 590f, new Vector2(-250f, 60f), out window)) return;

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
            "화면 가득<pos=30%>F11, 창의 □ 단추\n" +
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

        TextMeshProUGUI head = UiKit.NewText("Head", window.body, "MENG OS 98\n<size=20>MENG-586 · 65536K RAM</size>", 30f, Ink, TextAlignmentOptions.TopLeft);
        UiKit.PlaceTopLeft(head.rectTransform, 140f, 24f, 430f, 90f);
        head.lineSpacing = 10f;

        RectTransform inside;
        RectTransform box = Bevel("Record", window.body, false, Color.white, out inside);
        box.anchorMin = Vector2.zero;
        box.anchorMax = Vector2.one;
        box.offsetMin = new Vector2(16f, 16f);
        box.offsetMax = new Vector2(-16f, -136f);
        _systemText = UiKit.NewText("Text", inside, "", 22f, Ink, TextAlignmentOptions.TopLeft);
        UiKit.Stretch(_systemText.rectTransform);
        _systemText.margin = new Vector4(20f, 14f, 14f, 10f);
        _systemText.lineSpacing = 12f;
        RefreshSystem();
    }

    // 창을 열어 둔 채 게임을 하고 돌아오면 기록이 달라져 있다
    private TextMeshProUGUI _systemText;

    private void RefreshSystem()
    {
        if (_systemText == null) return;
        ProfileData record = Profile.Data;
        _systemText.text =
            $"캐릭터 해금<pos=52%>{Profile.UnlockedCount} / {Characters.Count}\n" +
            $"클리어<pos=52%>{record.clears} 회\n" +
            $"가장 많이 모은 돈<pos=52%>${record.bestMoney:N0}\n" +
            $"완벽한 패링<pos=52%>{record.parries} 번\n" +
            $"기습<pos=52%>{record.ambushes} 번\n" +
            $"행운 칸의 대박<pos=52%>{record.luckJackpots} 번";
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
    /// <summary>회색 단추.</summary>
    public Button Push(string objectName, Transform parent, string label, float size, Action onClick, out RectTransform rect, out TextMeshProUGUI text)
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

    /// <summary>딸깍 (단추를 눌렀다).</summary>
    public void Tick()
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

    // 바탕화면의 소리는 믹서를 거치지 않는다. 설정한 크기를 직접 곱한다
    private static void Play(AudioSource source, float volume, int kind)
    {
        if (source == null || !source.isActiveAndEnabled) return;
        source.volume = volume * SoundSettings.Gain(kind);
        source.Play();
    }
    #endregion
}
