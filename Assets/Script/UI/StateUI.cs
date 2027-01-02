using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Tab 으로 여는 정보창과 오른쪽 위 알림창.
/// 정보창에는 꼭 필요한 것만 있다: 얼굴·이름·돈, 체력·공격력·방어력, 스킬의 수, 끼고 있는 아이템. (2027-01 사용자의 요청. 퀘스트는 따로 뜨는 창이다: <see cref="QuestPanel"/>)
/// Tab 을 누르기 전에는 화면 왼쪽에 아무것도 나오지 않고, 누르면 왼쪽 끝에 딱 붙어서 나온다. 열려 있는 동안 미니맵이 커진다.
/// 아래의 단추 둘은 가방(<see cref="InventoryUI"/>)과 퀘스트 창(Q)을 연다.
/// 씬에는 작은 창(StateBackGround)으로 놓여 있고, 시작할 때 코드가 크기와 자리를 다시 짠다 (<see cref="BuildPanel"/>).
/// 미니맵(<see cref="Minimap"/>), 전투 중 적의 체력(<see cref="EnemyHpBox"/>), 이벤트 창(<see cref="ChoicePanel"/>),
/// 캐릭터 선택 화면(<see cref="CharacterSelect"/>)도 여기서 만든다.
/// </summary>
public class StateUI : MonoBehaviour
{
    public Button[] passiveSkillButton;
    public Image settingBackGround;

    #region 상태창의 자리 (캔버스 1920x1080 기준)
    private const float HiddenTop = 71f;        // 화면의 맨 위에서 이만큼은 게임 창에 보이지 않는다 (2022년의 제목 줄 자리)
    private const float Width = 600f;
    private const float Height = 1080f - HiddenTop;
    // 창의 가운데. 왼쪽 끝에 붙는다 (테두리 그림은 바깥 한 점이 비어 있어서, 그만큼 더 밀어야 선이 끝에 닿는다)
    private const float OpenX = -960f + Width * 0.5f - UiKit.Dot;
    private const float ClosedX = OpenX - Width - 20f;      // 화면 밖
    private const float CenterY = -HiddenTop * 0.5f;
    private const float Pad = 34f;
    private const float Inner = Width - Pad * 2f;
    private const float TileGap = 9f;
    private const float ButtonHeight = 72f;
    private const float ButtonTop = Height - Pad - ButtonHeight;

    /// <summary>펼친 창의 오른쪽 끝 (화면 가운데에서 잰 거리). 전투 중 적의 체력 상자가 이만큼 비켜난다.</summary>
    public const float PanelRight = OpenX + Width * 0.5f;
    #endregion

    #region 상태창의 내용
    private static readonly Color Pale = new Color(0.84f, 0.84f, 0.88f, 1f);
    private static readonly Color Label = new Color(0.72f, 0.72f, 0.78f, 1f);
    private static readonly Color Gold = new Color(1f, 0.82f, 0.32f, 1f);
    private static readonly Color TileFill = new Color(0.11f, 0.11f, 0.14f, 1f);

    private Image _portrait;
    private TextMeshProUGUI _nameText;
    private TextMeshProUGUI _moneyText;
    private TextMeshProUGUI _explain, _explainHint;   // 아이템의 설명과, 설명이 없을 때의 안내
    private Image _bag, _questIcon;             // 아래의 단추 둘에 든 그림 (싸우는 중에는 흐려진다)
    // 체력, 공격력, 방어력, 이속, 공격 스킬, 회복 스킬
    private const int StatCount = 4;
    private const float StatHeight = 54f;
    private const int TileCount = StatCount + 2;
    private readonly TextMeshProUGUI[] _tileValues = new TextMeshProUGUI[TileCount];
    private HpBar _hp;

    private int _shownCharacter = -1;
    private int _shownKey;
    private PlayerBehave.PlayerState _lastState;
    #endregion

    #region 알림창 (StateCanvas/InfomationImage)
    private Transform _info;
    private TextMeshProUGUI _infoText;
    private float _infoHiddenX;
    private Sequence _infoSequence;
    private readonly Queue<string> _infoQueue = new Queue<string>();      // 먼저 온 안내가 끝나기를 기다리는 것들
    private const float InfoWidth = Minimap.Width;
    private const float InfoHeight = 104f;
    private const float InfoShownX = 960f - 22f - InfoWidth * 0.5f;     // 미니맵과 오른쪽 끝을 맞춘다
    private const float InfoGap = 12f;                                  // 미니맵의 아랫변에서 떨어진 거리
    private RectTransform _infoRect;
    #endregion

    /// <summary>정보창이 펼쳐져 있는지.</summary>
    public static bool IsPanelOpen { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        IsPanelOpen = false;
    }

    private void Awake()
    {
        _info = transform.parent.Find("InfomationImage");
        if (_info != null)
        {
            _infoText = _info.GetComponentInChildren<TextMeshProUGUI>(true);
            UiKit.UseGameFont(_infoText);
            _infoText.enableAutoSizing = false;
            _infoText.fontSize = 21f;

            // 오른쪽 위는 미니맵 자리다. 알림창은 그 바로 아래에서 나온다 (화면 위쪽 끝을 기준으로 놓는다)
            _infoRect = _info as RectTransform;
            if (_infoRect != null)
            {
                _infoRect.sizeDelta = new Vector2(InfoWidth, InfoHeight);
                _infoText.rectTransform.sizeDelta = new Vector2(InfoWidth - 24f, InfoHeight - 20f);
                _infoRect.anchorMin = new Vector2(_infoRect.anchorMin.x, 1f);
                _infoRect.anchorMax = new Vector2(_infoRect.anchorMax.x, 1f);
            }
            _infoHiddenX = _info.localPosition.x;
        }

        if (settingBackGround == null)
        {
            SettingUI setting = FindAnyObjectByType<SettingUI>(FindObjectsInactive.Include);
            if (setting != null) settingBackGround = setting.GetComponent<Image>();
        }

        // 전투 중에 연 상태창은 전투 창과 겹친다. 두 캔버스의 순서가 같으면 누가 마우스를 받을지가 계산 오차로 정해져서
        // 장착 칸의 설명이 깜빡인다 → 이쪽이 늘 위에 오게 한다 (다음으로 높은 것은 VS 화면의 2)
        Canvas canvas = transform.parent.GetComponent<Canvas>();
        if (canvas != null) canvas.sortingOrder = 1;

        RandomGacha gacha = GetComponentInChildren<RandomGacha>(true);
        BuildPanel(gacha);

        Minimap.Create(transform.parent);
        EnemyHpBox.Create(transform.parent);
        ChoicePanel.Create(transform.parent);
        QuestPanel.Create(transform.parent);
        CharacterSelect.Create(transform.parent);
        PlaceInfo();

        Profile.Notify = OnCharacterUnlocked;
    }

    private void OnDestroy()
    {
        IsPanelOpen = false;
        if (Profile.Notify == OnCharacterUnlocked) Profile.Notify = null;
    }

    // 새 캐릭터가 풀렸다: 오른쪽 위 알림창으로 알린다 (다음 판의 선택 화면에 NEW 로 나온다)
    private void OnCharacterUnlocked(int character)
    {
        ShowInfo($"새 캐릭터가 열렸다!\n<color=#{ColorUtility.ToHtmlStringRGB(Characters.Color(character))}>{Characters.Name(character)}</color>");
        SoundClips.Play(Sfx.Unlock);
    }

    private void Start()
    {
        SetPassiveButton();
        UpdateStateText();
    }

    #region 상태창 만들기 (씬의 오브젝트를 다시 놓고, 모자란 것을 더한다)
    private void BuildPanel(RandomGacha gacha)
    {
        IsPanelOpen = false;
        RectTransform panel = (RectTransform)transform;
        panel.sizeDelta = new Vector2(Width, Height);
        panel.anchoredPosition = new Vector2(ClosedX, CenterY);

        // 위: 얼굴, 이름, 가진 돈
        Transform profile = transform.Find("PlayerProfile");
        if (profile != null)
        {
            _portrait = profile.GetComponent<Image>();
            UiKit.PlaceTopLeft(_portrait.rectTransform, Pad, 30f, 96f, 96f);
        }

        const float HeadX = Pad + 116f;
        _nameText = NewText("CharacterName", 32f, Color.white, HeadX, 32f, Width - HeadX - Pad, 42f);
        Image coin = UiKit.NewImage("Coin", transform, Color.white, PixelArt.Coin);
        UiKit.SizeByDots(coin, UiKit.Dot);
        coin.rectTransform.anchorMin = coin.rectTransform.anchorMax = new Vector2(0f, 1f);
        coin.rectTransform.anchoredPosition = new Vector2(HeadX + 17f, -101f);
        _moneyText = NewText("Money", 27f, Gold, HeadX + 44f, 82f, Width - HeadX - 44f - Pad, 38f);

        // 씬에 있던 것들 중 쓰지 않는 것: 톱니바퀴(옛 설정창. 설정은 Esc 나 바탕화면에서 연다), 글로 적던 능력치
        Transform gear = transform.Find("SettingButton");
        if (gear != null) gear.gameObject.SetActive(false);
        Transform oldText = transform.Find("PlayerCurrentState");
        if (oldText != null) oldText.gameObject.SetActive(false);

        // 능력치는 넷이다: 체력, 공격력, 방어력, 이속
        NewLine(148f);
        NewText("StatLabel", 19f, Label, Pad, 162f, 300f, 28f).text = "내 능력치";
        NewStat(0, "체력", PixelArt.Heart, 0, 196f);
        NewStat(1, "공격력", PixelArt.Sword, 1, 196f);
        NewStat(2, "방어력", PixelArt.Shield, 0, 196f + StatHeight + TileGap);
        NewStat(3, "이속", PixelArt.Boot, 1, 196f + StatHeight + TileGap);
        _hp = HpBar.Create("Hp", transform, Gold, new Color(0.8f, 0.8f, 0.85f, 1f), 10, UiKit.Dot);
        UiKit.PlaceTopLeft((RectTransform)_hp.transform, Pad, 325f, Inner, 24f);

        // 스킬은 몇 개 남았는지만
        NewLine(370f);
        NewText("SkillLabel", 19f, Label, Pad, 384f, 300f, 28f).text = "남은 스킬";
        NewTile(StatCount, "공격 스킬", PixelArt.Sword, 0, 2, 418f, 92f);
        NewTile(StatCount + 1, "회복 스킬", PixelArt.Plus, 1, 2, 418f, 92f);

        // 끼고 있는 아이템 다섯 칸과, 마우스를 올린 아이템의 설명
        NewLine(532f);
        NewText("EquipLabel", 19f, Label, Pad, 546f, 300f, 28f).text = "끼고 있는 아이템";
        RectTransform slots = transform.Find("PassiveBackground") as RectTransform;
        if (slots != null)
        {
            UiKit.PlaceTopLeft(slots, Pad, 580f, Inner, 114f);
            for (int i = 0; i < slots.childCount; i++) ((RectTransform)slots.GetChild(i)).sizeDelta = new Vector2(96f, 96f);
        }

        if (gacha != null && gacha.skillExplanText != null && gacha.skillExplanText.transform.IsChildOf(transform))
        {
            TextMeshProUGUI explain = _explain = gacha.skillExplanText;
            UiKit.UseGameFont(explain);
            explain.enableAutoSizing = false;
            explain.fontSize = 20f;
            explain.alignment = TextAlignmentOptions.Top;
            explain.textWrappingMode = TextWrappingModes.Normal;
            UiKit.PlaceTopLeft(explain.rectTransform, Pad, 710f, Inner, 130f);

            // 마우스를 올린 아이템이 없을 때 그 자리에 나오는 안내
            _explainHint = NewText("ExplainHint", 19f, Pale, Pad, 710f, Inner, 90f);
            _explainHint.alignment = TextAlignmentOptions.Top;
        }

        // 아래: 다른 창을 여는 단추
        NewLine(ButtonTop - 24f);
        _bag = NewButton("InventoryButton", "가방", UiArt.Instance.bag, 0, OpenInventory);
        _questIcon = NewButton("QuestButton", "퀘스트 (Q)", UiArt.Instance.quest, 1, OpenQuests);
    }

    // 창의 맨 아래에 나란히 놓인 단추 둘 중 하나. 돌려주는 것은 아이콘이다
    private Image NewButton(string objectName, string label, Sprite picture, int column, UnityEngine.Events.UnityAction onClick)
    {
        float width = (Inner - TileGap) * 0.5f;
        RectTransform inside;
        Image area = UiKit.NewFrame(objectName, transform, UiArt.Instance.frame, Color.white, out inside);
        area.raycastTarget = true;
        PlaceCenter(area.rectTransform, Pad + width * 0.5f + column * (width + TileGap), ButtonTop + ButtonHeight * 0.5f, width, ButtonHeight);

        Image icon = UiKit.NewImage("Icon", inside, Color.white, picture);
        UiKit.SizeByDots(icon, UiKit.Dot);
        icon.rectTransform.anchorMin = icon.rectTransform.anchorMax = new Vector2(0f, 0.5f);
        icon.rectTransform.anchoredPosition = new Vector2(38f, 0f);

        TextMeshProUGUI text = UiKit.NewText("Label", inside, label, 22f, Color.white);
        UiKit.Stretch(text.rectTransform);
        text.rectTransform.offsetMin = new Vector2(76f, 0f);

        Button button = area.gameObject.AddComponent<Button>();
        button.transition = Selectable.Transition.None;
        Navigation navigation = button.navigation;
        navigation.mode = Navigation.Mode.None;
        button.navigation = navigation;
        button.onClick.AddListener(onClick);
        UiJuice.Attach(button);
        return icon;
    }

    // 상태창의 왼쪽 위에서 (x, y) 만큼 떨어진 글자
    private TextMeshProUGUI NewText(string objectName, float size, Color color, float x, float y, float width, float height)
    {
        TextMeshProUGUI text = UiKit.NewText(objectName, transform, "", size, color);
        text.richText = true;
        UiKit.PlaceTopLeft(text.rectTransform, x, y, width, height);
        return text;
    }

    // 글이 길면 한 줄에 들어갈 만큼 작게 쓴다
    private static void FitWidth(TextMeshProUGUI text, float smallest)
    {
        text.fontSizeMax = text.fontSize;
        text.fontSizeMin = smallest;
        text.enableAutoSizing = true;
    }

    private void NewLine(float y)
    {
        Image line = UiKit.NewImage("Line", transform, new Color(1f, 1f, 1f, 0.22f));
        UiKit.PlaceTopLeft(line.rectTransform, Pad, y, Inner, UiKit.Dot);
    }

    private static void PlaceCenter(RectTransform rect, float x, float y, float width, float height)
    {
        rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(x, -y);
        rect.sizeDelta = new Vector2(width, height);
    }

    // 능력치 하나: 아이콘과 이름은 왼쪽, 숫자는 오른쪽. 한 줄에 둘이 나란히 놓인다
    private void NewStat(int index, string label, Sprite icon, int column, float top)
    {
        float width = (Inner - TileGap) * 0.5f;

        Image tile = UiKit.NewImage("Tile" + index, transform, TileFill);
        UiKit.PlaceTopLeft(tile.rectTransform, Pad + column * (width + TileGap), top, width, StatHeight);

        Image image = UiKit.NewImage("Icon", tile.transform, Color.white, icon);
        UiKit.SizeByDots(image, UiKit.Dot);
        image.rectTransform.anchorMin = image.rectTransform.anchorMax = new Vector2(0f, 0.5f);
        image.rectTransform.anchoredPosition = new Vector2(30f, 0f);

        TextMeshProUGUI name = UiKit.NewText("Label", tile.transform, label, 19f, Pale);
        UiKit.PlaceTopLeft(name.rectTransform, 56f, 12f, 70f, 30f);

        _tileValues[index] = UiKit.NewText("Value", tile.transform, "", 29f, Color.white, TextAlignmentOptions.Right);
        _tileValues[index].richText = true;
        UiKit.PlaceTopLeft(_tileValues[index].rectTransform, 116f, 7f, width - 130f, 40f);
        FitWidth(_tileValues[index], 17f);
    }

    // 값 하나가 든 칸: 아이콘, 이름, 큰 숫자. 한 줄에 columns 개가 나란히 놓인다
    private void NewTile(int index, string label, Sprite icon, int column, int columns, float top, float height)
    {
        float width = (Inner - TileGap * (columns - 1)) / columns;

        Image tile = UiKit.NewImage("Tile" + index, transform, TileFill);
        UiKit.PlaceTopLeft(tile.rectTransform, Pad + column * (width + TileGap), top, width, height);

        Image image = UiKit.NewImage("Icon", tile.transform, Color.white, icon);
        UiKit.SizeByDots(image, UiKit.Dot);
        image.rectTransform.anchorMin = image.rectTransform.anchorMax = new Vector2(0f, 1f);
        image.rectTransform.anchoredPosition = new Vector2(30f, -30f);

        TextMeshProUGUI name = UiKit.NewText("Label", tile.transform, label, 19f, Pale);
        UiKit.PlaceTopLeft(name.rectTransform, 56f, 15f, width - 62f, 30f);

        _tileValues[index] = UiKit.NewText("Value", tile.transform, "", 31f, Color.white);
        _tileValues[index].richText = true;
        UiKit.PlaceTopLeft(_tileValues[index].rectTransform, 16f, height - 48f, width - 24f, 42f);
        FitWidth(_tileValues[index], 17f);
    }
    #endregion

    private void Update()
    {
        // 전투·이벤트·상점이 시작되면 접는다 (화면 가운데의 연출과 글을 가리지 않게). 전투 중에도 Tab 으로 다시 열 수 있다
        PlayerBehave.PlayerState state = PlayerBehave._playerState, before = _lastState;
        if (state != _lastState)
        {
            _lastState = state;
            bool busy = state == PlayerBehave.PlayerState.BATTLE || state == PlayerBehave.PlayerState.INSTORE
                || (state == PlayerBehave.PlayerState.INEVENT && !InventoryUI.IsShown && !QuestPanel.IsShown);      // 여기서 연 가방이나 퀘스트 창을 닫으면 이 창으로 돌아온다
            if (IsPanelOpen && busy) TogglePanel();
        }

        if (PauseMenu.IsOpen) return;

        // 인벤토리도 Tab 으로 닫힌다. 그쪽이 먼저 닫혀서 상태가 이미 바뀌었어도, 그 Tab 으로 이 창까지 여닫지는 않는다
        if (Input.GetKeyDown(KeyCode.Tab) && CanOpen(state) && CanOpen(before))
        {
            TogglePanel();
            SoundClips.Play(IsPanelOpen ? Sfx.Open : Sfx.Close);
        }

        // 창을 닫은 Q 가 같은 프레임에 다시 열지 않게, 방금까지 걸어 다니고 있었을 때만
        if (Input.GetKeyDown(KeyCode.Q) && before == PlayerBehave.PlayerState.IDLE) OpenQuests();

        // 열려 있는 동안 값이 바뀌면 바로 반영한다
        if (IsPanelOpen && _shownKey != PanelKey()) UpdateStateText();
        if (_explainHint != null) _explainHint.enabled = !_explain.gameObject.activeSelf;
    }

    private void LateUpdate()
    {
        PlaceInfo();
    }

    // 알림창은 늘 미니맵 바로 아래에서 나온다 (미니맵은 Tab 창이 열리면 커진다)
    private void PlaceInfo()
    {
        if (_infoRect == null) return;

        float y = -(Minimap.Bottom + InfoGap + InfoHeight * (1f - _infoRect.pivot.y));
        Vector2 position = _infoRect.anchoredPosition;
        if (Mathf.Approximately(position.y, y)) return;
        position.y = y;
        _infoRect.anchoredPosition = position;
    }

    private static bool CanOpen(PlayerBehave.PlayerState state)
    {
        if (state == PlayerBehave.PlayerState.INSTORE || state == PlayerBehave.PlayerState.INEVENT) return false;
        return CharacterSelect.Instance == null || !CharacterSelect.Instance.IsOpen;
    }

    /// <summary>상태창을 여닫는다. (Tab)</summary>
    public void TogglePanel()
    {
        IsPanelOpen = !IsPanelOpen;
        RectTransform panel = (RectTransform)transform;
        panel.DOKill();
        panel.DOAnchorPosX(IsPanelOpen ? OpenX : ClosedX, 0.22f).SetEase(Ease.OutCubic).SetLink(gameObject);
        UpdateStateText();
    }

    /// <summary>인벤토리를 연다. (정보창의 가방) 걸어 다닐 때만 열리고, 떠 있는 동안 적과 나는 멈춘다.</summary>
    public void OpenInventory()
    {
        PlayerBehave player = PlayerBehave.instance;
        if (player == null || player._storeUI == null) return;

        if (PlayerBehave._playerState == PlayerBehave.PlayerState.BATTLE)
        {
            ShowInfo("싸우는 중에는 아이템을\n바꿀 수 없다");
            SoundClips.Play(Sfx.Denied);
            return;
        }
        if (PlayerBehave._playerState != PlayerBehave.PlayerState.IDLE || player._setting.IsTransitioning) return;

        InventoryUI inventory = player._storeUI.Inventory;
        if (inventory == null) return;

        PlayerBehave._playerState = PlayerBehave.PlayerState.INEVENT;
        inventory.Open(() => PlayerBehave._playerState = PlayerBehave.PlayerState.IDLE);
    }

    /// <summary>퀘스트 창을 연다. (Q, 정보창의 단추) 걸어 다닐 때만 열리고, 떠 있는 동안 적과 나는 멈춘다.</summary>
    public void OpenQuests()
    {
        if (PlayerBehave._playerState == PlayerBehave.PlayerState.BATTLE)
        {
            ShowInfo("퀘스트는 싸움이\n끝난 뒤에 볼 수 있다");
            SoundClips.Play(Sfx.Denied);
            return;
        }
        PlayerBehave player = PlayerBehave.instance;
        if (player == null || PlayerBehave._playerState != PlayerBehave.PlayerState.IDLE || player._setting.IsTransitioning) return;
        QuestPanel.Instance.Open();
    }

    /// <summary>설정 창을 연다. (집의 설정 블록) 바탕화면의 "설정" 과 같은 창이다.</summary>
    public void OnClickSettingButton()
    {
        if (PlayerBehave._playerState != PlayerBehave.PlayerState.IDLE || GameSystem.Instance == null) return;
        GameSystem.Instance.OpenSettings();
    }

    #region 상태창 채우기
    // 상태창에 보이는 값이 하나라도 달라지면 달라지는 값
    private static int PanelKey()
    {
        RunData run = GameManager.Run;
        if (run == null) return 0;

        int key = run.money;
        key = key * 31 + run.health;
        key = key * 31 + GameManager.MaxHealth;
        key = key * 31 + GameManager.AttackNow;
        key = key * 31 + GameManager.Defence;
        key = key * 31 + GameManager.Speed;
        key = key * 31 + run.skillCount[GameBalance.SkillAttack];
        key = key * 31 + run.skillCount[GameBalance.SkillHeal];
        key = key * 31 + GameManager.SkillLimit(GameBalance.SkillAttack);
        return key;
    }

    public void UpdateStateText()
    {
        RunData run = GameManager.Run;
        if (run == null || _nameText == null) return;

        _shownKey = PanelKey();
        int who = Characters.Current;
        Color mine = Characters.Color(who);

        // 위: 캐릭터
        if (_shownCharacter != who)
        {
            _shownCharacter = who;
            if (_portrait != null) _portrait.sprite = PixelArt.Face(who);
            _nameText.text = Characters.Name(who);
            _nameText.color = mine;
        }

        // 네 능력치. 체력이 낮아 공격력이 올라 있으면(파괴하는 자) 오른 값도 보여 준다
        string tint = "#" + ColorUtility.ToHtmlStringRGB(mine);
        int attackNow = GameManager.AttackNow;
        _tileValues[0].text = $"{run.health} <size=72%><color=#B9B9C4>/ {GameManager.MaxHealth}</color></size>";
        _tileValues[1].text = attackNow != GameManager.Attack ? $"{GameManager.Attack} <color={tint}>→ {attackNow}</color>" : GameManager.Attack.ToString();
        _tileValues[2].text = GameManager.Defence.ToString();
        _tileValues[3].text = GameManager.Speed.ToString();
        for (int i = 0; i < 2; i++)
        {
            int skill = i == 0 ? GameBalance.SkillAttack : GameBalance.SkillHeal;
            int count = run.skillCount[skill];
            _tileValues[StatCount + i].text = $"{(count == 0 ? "<color=#FF6B6B>0</color>" : count.ToString())} <size=66%><color=#B9B9C4>/ {GameManager.SkillLimit(skill)}개</color></size>";
        }
        _moneyText.text = $"${run.money:N0}";
        if (_explainHint != null) _explainHint.text = run.EquippedCount() == 0 ? "아직 없다\n상점에서 뽑을 수 있다" : "아이템에 마우스를 올리면\n효과를 볼 수 있다";
        _hp.Set(run.health, GameManager.MaxHealth);
        _bag.color = _questIcon.color = PlayerBehave._playerState == PlayerBehave.PlayerState.BATTLE ? new Color(1f, 1f, 1f, 0.35f) : Color.white;
    }
    #endregion

    /// <summary>
    /// 오른쪽 위 알림창을 잠깐 보여 준다. 이미 떠 있으면 그 다음에 이어서 보여 준다.
    /// (적 하나를 잡는 순간에 퀘스트가 끝나고, 캐릭터가 풀리고, 위험도가 오를 수 있다. 나중 것이 앞의 것을 지우지 않게)
    /// </summary>
    public void ShowInfo(string text)
    {
        if (_info == null || _infoText == null) return;

        if (_infoSequence != null && _infoSequence.IsActive())
        {
            if (_infoText.text == text || _infoQueue.Contains(text)) return;
            _infoQueue.Enqueue(text);
            _infoSequence.timeScale = 1.7f;     // 기다리는 것이 있으면 조금 서두른다
            return;
        }

        PlayInfo(text);
    }

    private void PlayInfo(string text)
    {
        _infoText.text = text;
        _infoSequence = DOTween.Sequence().SetLink(gameObject);
        _infoSequence.Append(_info.DOLocalMoveX(InfoShownX, 0.35f).SetEase(Ease.OutBack));
        _infoSequence.AppendInterval(2.6f);
        _infoSequence.Append(_info.DOLocalMoveX(_infoHiddenX, 0.3f).SetEase(Ease.InQuad));
        _infoSequence.OnComplete(NextInfo);
        if (_infoQueue.Count > 0) _infoSequence.timeScale = 1.7f;
    }

    private void NextInfo()
    {
        _infoSequence = null;
        if (_infoQueue.Count > 0) PlayInfo(_infoQueue.Dequeue());
    }

    public void SetPassiveButton()
    {
        Transform passiveBackground = transform.Find("PassiveBackground");
        if (passiveSkillButton == null || passiveSkillButton.Length != passiveBackground.childCount)
        {
            passiveSkillButton = new Button[passiveBackground.childCount];
        }

        for (int i = 0; i < passiveSkillButton.Length; i++)
        {
            passiveSkillButton[i] = passiveBackground.GetChild(i).GetComponent<Button>();
        }
    }
}
