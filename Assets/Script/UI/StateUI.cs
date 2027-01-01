using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Tab 으로 여는 정보창(캐릭터의 얼굴·이름·특성, 체력·공격력·방어력, 돈과 콤보, 전용기, 의뢰, 장착한 아이템)과 오른쪽 위 알림창.
/// 내 정보는 이 창에만 있다: Tab 을 누르기 전에는 화면 왼쪽에 아무것도 나오지 않고, 누르면 왼쪽 끝에 딱 붙어서 나온다.
/// 오른쪽 위의 가방 단추는 인벤토리(<see cref="InventoryUI"/>)를 연다.
/// 씬에는 작은 창(StateBackGround)으로 놓여 있고, 시작할 때 코드가 크기와 자리를 다시 짠다 (<see cref="BuildPanel"/>).
/// 미니맵(<see cref="Minimap"/>), 전투 중 적의 체력(<see cref="EnemyHpBox"/>), 이벤트·게시판 창(<see cref="ChoicePanel"/>),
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
    private const float TileHeight = 66f;
    private const float TileGap = 9f;

    /// <summary>펼친 창의 오른쪽 끝 (화면 가운데에서 잰 거리). 전투 중 적의 체력 상자가 이만큼 비켜난다.</summary>
    public const float PanelRight = OpenX + Width * 0.5f;
    #endregion

    #region 상태창의 내용
    private static readonly Color Pale = new Color(0.84f, 0.84f, 0.88f, 1f);
    private static readonly Color Label = new Color(0.72f, 0.72f, 0.78f, 1f);
    private static readonly Color Dim = new Color(0.6f, 0.6f, 0.66f, 1f);
    private static readonly Color Gold = new Color(1f, 0.82f, 0.32f, 1f);
    private static readonly Color TileFill = new Color(0.11f, 0.11f, 0.14f, 1f);

    private Image _portrait;
    private TextMeshProUGUI _nameText;
    private TextMeshProUGUI _titleText;
    private TextMeshProUGUI _diffText;
    private TextMeshProUGUI _traitText;
    private Image _bag;                         // 인벤토리를 여는 가방
    // 체력, 공격력, 방어력
    private const int StatCount = 3;
    private readonly TextMeshProUGUI[] _tileValues = new TextMeshProUGUI[StatCount];
    private readonly TextMeshProUGUI[] _tileLevels = new TextMeshProUGUI[StatCount];
    private HpBar _hp;
    private TextMeshProUGUI _stateText;         // 돈, 스킬, 콤보, 처치, 있는 곳 (씬에 있던 글자)
    private TextMeshProUGUI _masteryText;
    private readonly TextMeshProUGUI[] _commandNames = new TextMeshProUGUI[GameBalance.CommandCount];
    private readonly TextMeshProUGUI[] _commandCosts = new TextMeshProUGUI[GameBalance.CommandCount];
    private readonly TextMeshProUGUI[] _commandNotes = new TextMeshProUGUI[GameBalance.CommandCount];
    private readonly TextMeshProUGUI[] _quests = new TextMeshProUGUI[GameBalance.QuestBoardSize];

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
    /// <summary>알림창의 윗변이 화면 위에서 얼마나 내려와 있는지 (미니맵 바로 아래).</summary>
    private const float InfoTop = Minimap.Bottom + 12f;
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
            RectTransform infoRect = _info as RectTransform;
            if (infoRect != null)
            {
                infoRect.sizeDelta = new Vector2(InfoWidth, InfoHeight);
                _infoText.rectTransform.sizeDelta = new Vector2(InfoWidth - 24f, InfoHeight - 20f);
                infoRect.anchorMin = new Vector2(infoRect.anchorMin.x, 1f);
                infoRect.anchorMax = new Vector2(infoRect.anchorMax.x, 1f);
                infoRect.anchoredPosition = new Vector2(infoRect.anchoredPosition.x, -(InfoTop + infoRect.rect.height * (1f - infoRect.pivot.y)));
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
        CharacterSelect.Create(transform.parent);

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
        ShowInfo($"새 캐릭터 해금!\n<color=#{ColorUtility.ToHtmlStringRGB(Characters.Color(character))}>{Characters.Name(character)}</color>");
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

        // 위: 얼굴, 이름, 한 줄 소개, 맹그와 다른 점, 가방
        Transform profile = transform.Find("PlayerProfile");
        if (profile != null)
        {
            _portrait = profile.GetComponent<Image>();
            UiKit.PlaceTopLeft(_portrait.rectTransform, Pad, 28f, 96f, 96f);
        }

        const float HeadX = Pad + 112f;
        const float HeadWidth = Width - HeadX - Pad - 84f;
        _nameText = NewText("CharacterName", 30f, Color.white, HeadX, 26f, HeadWidth, 40f);
        FitWidth(_nameText, 20f);
        _titleText = NewText("CharacterTitle", 18f, Pale, HeadX + 1f, 67f, HeadWidth, 26f);
        FitWidth(_titleText, 13f);
        _diffText = NewText("CharacterDiff", 18f, Color.white, HeadX + 1f, 95f, HeadWidth, 26f);
        FitWidth(_diffText, 13f);

        // 2022년의 톱니바퀴(옛 설정창·도움말)는 쓰지 않는다. 설정은 Esc 나 바탕화면에서 연다
        Transform gear = transform.Find("SettingButton");
        if (gear != null) gear.gameObject.SetActive(false);
        BuildBag();

        NewText("TraitLabel", 18f, Label, Pad, 134f, 60f, 26f).text = "특성";
        _traitText = NewText("CharacterTrait", 18f, Color.white, Pad + 54f, 134f, Inner - 54f, 26f);
        FitWidth(_traitText, 13f);

        NewLine(168f);

        // 능력치는 셋뿐이다: 체력, 공격력, 방어력
        NewTile(0, "체력", PixelArt.Heart);
        NewTile(1, "공격력", PixelArt.Sword);
        NewTile(2, "방어력", PixelArt.Shield);
        _hp = HpBar.Create("Hp", transform, Gold, new Color(0.8f, 0.8f, 0.85f, 1f), 10, UiKit.Dot);
        UiKit.PlaceTopLeft((RectTransform)_hp.transform, Pad, 256f, Inner, 20f);

        NewLine(290f);

        _stateText = transform.Find("PlayerCurrentState").GetComponent<TextMeshProUGUI>();
        UiKit.UseGameFont(_stateText);
        _stateText.richText = true;
        _stateText.enableAutoSizing = false;
        _stateText.fontSize = 20f;
        _stateText.lineSpacing = 20f;
        _stateText.alignment = TextAlignmentOptions.TopLeft;
        _stateText.textWrappingMode = TextWrappingModes.NoWrap;
        _stateText.overflowMode = TextOverflowModes.Overflow;
        UiKit.PlaceTopLeft(_stateText.rectTransform, Pad, 302f, Inner, 144f);

        NewLine(456f);

        // 전용기
        NewText("CommandLabel", 18f, Label, Pad, 465f, 200f, 26f).text = "전용기";
        _masteryText = NewText("Mastery", 17f, Label, Pad + 200f, 465f, Inner - 200f, 26f);
        _masteryText.alignment = TextAlignmentOptions.Right;
        for (int slot = 0; slot < GameBalance.CommandCount; slot++)
        {
            float top = 493f + slot * 51f;
            _commandNames[slot] = NewText("CommandName" + slot, 21f, Color.white, Pad, top, 340f, 28f);
            _commandCosts[slot] = NewText("CommandCost" + slot, 18f, Pale, Pad + 340f, top, Inner - 340f, 28f);
            _commandCosts[slot].alignment = TextAlignmentOptions.Right;
            _commandNotes[slot] = NewText("CommandNote" + slot, 17f, Color.white, Pad, top + 26f, Inner, 22f);
            FitWidth(_commandNotes[slot], 13f);
        }

        NewLine(601f);

        // 의뢰
        NewText("QuestLabel", 18f, Label, Pad, 610f, 200f, 26f).text = "의뢰";
        for (int i = 0; i < _quests.Length; i++)
        {
            _quests[i] = NewText("Quest" + i, 19f, Pale, Pad, 638f + i * 27f, Inner, 26f);
            FitWidth(_quests[i], 13f);
        }

        NewLine(728f);

        // 장착한 아이템 다섯 칸과, 마우스를 올린 아이템의 설명
        NewText("EquipLabel", 18f, Label, Pad, 737f, 300f, 26f).text = "장착한 아이템";
        RectTransform slots = transform.Find("PassiveBackground") as RectTransform;
        if (slots != null)
        {
            UiKit.PlaceTopLeft(slots, Pad, 766f, Inner, 114f);
            for (int i = 0; i < slots.childCount; i++) ((RectTransform)slots.GetChild(i)).sizeDelta = new Vector2(96f, 96f);
        }

        if (gacha != null && gacha.skillExplanText != null && gacha.skillExplanText.transform.IsChildOf(transform))
        {
            TextMeshProUGUI explain = gacha.skillExplanText;
            UiKit.UseGameFont(explain);
            explain.enableAutoSizing = false;
            explain.fontSize = 18f;
            explain.alignment = TextAlignmentOptions.Top;
            explain.textWrappingMode = TextWrappingModes.Normal;
            UiKit.PlaceTopLeft(explain.rectTransform, Pad, 888f, Inner, 96f);
        }
    }

    // 오른쪽 위의 가방. 상점의 인벤토리 단추와 같은 그림을 쓴다
    private void BuildBag()
    {
        StoreUI store = FindAnyObjectByType<StoreUI>(FindObjectsInactive.Include);
        Sprite picture = store != null && store.inventory != null ? store.inventory.image.sprite : PixelArt.Chest;

        Image area = UiKit.NewImage("InventoryButton", transform, Color.clear);
        area.raycastTarget = true;
        PlaceCenter(area.rectTransform, Width - Pad - 38f, 66f, 84f, 80f);

        _bag = UiKit.NewImage("Icon", area.transform, Color.white, picture);
        UiKit.SizeByDots(_bag, UiKit.Dot);
        _bag.rectTransform.anchoredPosition = new Vector2(0f, 12f);

        TextMeshProUGUI label = UiKit.NewText("Label", area.transform, "인벤토리", 16f, Pale, TextAlignmentOptions.Center);
        label.rectTransform.anchoredPosition = new Vector2(0f, -26f);
        label.rectTransform.sizeDelta = new Vector2(84f, 24f);

        Button button = area.gameObject.AddComponent<Button>();
        button.transition = Selectable.Transition.None;
        button.onClick.AddListener(OpenInventory);
        UiJuice.Attach(button);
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

    // 능력치 한 칸: 아이콘, 이름, 상점 강화 단계, 큰 숫자
    private void NewTile(int index, string label, Sprite icon)
    {
        float width = (Inner - TileGap * (StatCount - 1)) / StatCount;

        Image tile = UiKit.NewImage("Tile" + index, transform, TileFill);
        UiKit.PlaceTopLeft(tile.rectTransform, Pad + index * (width + TileGap), 180f, width, TileHeight);

        Image image = UiKit.NewImage("Icon", tile.transform, Color.white, icon);
        UiKit.SizeByDots(image, UiKit.Dot);
        image.rectTransform.anchorMin = image.rectTransform.anchorMax = new Vector2(0f, 0.5f);
        image.rectTransform.anchoredPosition = new Vector2(27f, 0f);

        TextMeshProUGUI name = UiKit.NewText("Label", tile.transform, label, 16f, Pale);
        UiKit.PlaceTopLeft(name.rectTransform, 52f, 5f, 70f, 24f);

        _tileLevels[index] = UiKit.NewText("Level", tile.transform, "", 15f, Gold, TextAlignmentOptions.Right);
        UiKit.PlaceTopLeft(_tileLevels[index].rectTransform, width - 78f, 5f, 70f, 24f);

        _tileValues[index] = UiKit.NewText("Value", tile.transform, "", 25f, Color.white);
        _tileValues[index].richText = true;
        UiKit.PlaceTopLeft(_tileValues[index].rectTransform, 52f, 28f, width - 60f, 34f);
        FitWidth(_tileValues[index], 15f);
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
                || (state == PlayerBehave.PlayerState.INEVENT && !InventoryUI.IsShown);      // 여기서 연 인벤토리를 닫으면 이 창으로 돌아온다
            if (IsPanelOpen && busy) TogglePanel();
        }

        if (PauseMenu.IsOpen) return;

        // 인벤토리도 Tab 으로 닫힌다. 그쪽이 먼저 닫혀서 상태가 이미 바뀌었어도, 그 Tab 으로 이 창까지 여닫지는 않는다
        if (Input.GetKeyDown(KeyCode.Tab) && CanOpen(state) && CanOpen(before))
        {
            TogglePanel();
            SoundClips.Play(IsPanelOpen ? Sfx.Open : Sfx.Close);
        }

        // 열려 있는 동안 값이 바뀌면 바로 반영한다
        if (IsPanelOpen && _shownKey != PanelKey()) UpdateStateText();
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
            ShowInfo("전투 중에는 아이템을\n바꿔 낄 수 없다");
            SoundClips.Play(Sfx.Denied);
            return;
        }
        if (PlayerBehave._playerState != PlayerBehave.PlayerState.IDLE || player._setting.IsTransitioning) return;

        InventoryUI inventory = player._storeUI.Inventory;
        if (inventory == null) return;

        PlayerBehave._playerState = PlayerBehave.PlayerState.INEVENT;
        inventory.Open(() => PlayerBehave._playerState = PlayerBehave.PlayerState.IDLE);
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
        key = key * 31 + run.skillCount[GameBalance.SkillAttack];
        key = key * 31 + run.skillCount[GameBalance.SkillHeal];
        key = key * 31 + Combo.Count;
        key = key * 31 + Mathf.CeilToInt(Combo.TimeLeft);
        key = key * 31 + Mathf.FloorToInt(run.playTime);
        key = key * 31 + PlaceKey();
        for (int i = 0; i < run.quests.Count; i++) key = key * 31 + run.quests[i].type * 100 + run.quests[i].progress;
        key = key * 31 + run.kills;
        key = key * 31 + run.bossKills;
        key = key * 31 + Profile.Kills(Characters.Current);
        return key;
    }

    // 있는 곳: 집이면 -1, 동굴이면 위험도
    private static int PlaceKey()
    {
        PlayerBehave player = PlayerBehave.instance;
        return player != null && player._isCave && player._setting != null ? player._setting.Danger : -1;
    }

    public void UpdateStateText()
    {
        RunData run = GameManager.Run;
        if (run == null || _stateText == null) return;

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
            _titleText.text = Characters.Title(who);
            _diffText.text = Characters.StatText(who);
            _diffText.color = mine;
            _traitText.text = Characters.TraitText(who);
        }

        // 세 능력치. 체력이 낮아 공격력이 올라 있으면(파괴하는 자) 오른 값도 보여 준다
        string tint = "#" + ColorUtility.ToHtmlStringRGB(mine);
        int attackNow = GameManager.AttackNow;
        _tileValues[0].text = $"{run.health} <size=72%><color=#B9B9C4>/ {GameManager.MaxHealth}</color></size>";
        _tileValues[1].text = attackNow != GameManager.Attack ? $"{GameManager.Attack} <color={tint}>→ {attackNow}</color>" : GameManager.Attack.ToString();
        _tileValues[2].text = GameManager.Defence.ToString();
        ShowLevel(0, run.upgradeLevel[GameBalance.UpgradeHealth]);
        ShowLevel(1, run.upgradeLevel[GameBalance.UpgradeAttack]);
        ShowLevel(2, run.upgradeLevel[GameBalance.UpgradeDefence]);
        _hp.Set(run.health, GameManager.MaxHealth);
        _bag.color = PlayerBehave._playerState == PlayerBehave.PlayerState.BATTLE ? new Color(1f, 1f, 1f, 0.35f) : Color.white;

        // 나머지는 한 줄씩
        const string Head = "<color=#B8B8C7>";
        const string Small = "<size=84%><color=#C4C4D0>";
        const string SmallEnd = "</color></size>";
        float goal = Mathf.Min(100f, run.money * 100f / GameBalance.GoalMoney);
        int comboPercent = Mathf.RoundToInt((Combo.Scale - 1f) * 100f);
        bool walking = PlayerBehave._playerState == PlayerBehave.PlayerState.IDLE || PlayerBehave._playerState == PlayerBehave.PlayerState.MOVING;
        string comboLeft = Combo.Count > 0 && walking ? $" · {Mathf.CeilToInt(Combo.TimeLeft)}초 남음" : "";
        int danger = PlaceKey();
        string place = danger < 0 ? "집" : $"동굴 · 위험도 <color={(danger >= 4 ? "#FF5A5A" : (danger >= 2 ? "#FFB347" : "#FFFFFF"))}>{danger}</color>";
        int seconds = Mathf.FloorToInt(run.playTime);
        _stateText.text =
            $"{Head}돈</color><pos=15%>${run.money:N0}  {Small}목표의 {goal:0.#}%{SmallEnd}\n" +
            $"{Head}스킬</color><pos=15%>공격 {run.skillCount[GameBalance.SkillAttack]} · 회복 {run.skillCount[GameBalance.SkillHeal]}  {Small}최대 {GameManager.SkillLimit}개{SmallEnd}\n" +
            $"{Head}콤보</color><pos=15%><color={tint}>x{Combo.Count}</color>  {Small}피해 +{comboPercent}% · 최대 x{Combo.Max}{comboLeft}{SmallEnd}\n" +
            $"{Head}처치</color><pos=15%>적 {run.kills} · 보스 {run.bossKills}\n" +
            $"{Head}장소</color><pos=15%>{place}  {Small}{seconds / 60:00}:{seconds % 60:00}{SmallEnd}";

        // 전용기: 익혔으면 하는 일, 아니면 남은 수
        int kills = Profile.Kills(who);
        _masteryText.text = $"이 캐릭터로 적 {kills:N0}마리";
        for (int slot = 0; slot < GameBalance.CommandCount; slot++)
        {
            int need = GameBalance.CommandKills(slot);
            bool learned = kills >= need;
            _commandNames[slot].text = Characters.CommandName(who, slot);
            _commandNames[slot].color = learned ? mine : Dim;
            _commandCosts[slot].text = learned ? "콤보 " + GameBalance.CommandCost(who, slot) : $"적 {kills}/{need}마리";
            _commandCosts[slot].color = learned ? Pale : Dim;
            _commandNotes[slot].text = Characters.CommandText(who, slot);
            _commandNotes[slot].color = learned ? Color.white : Dim;
        }

        // 의뢰: 다 채운 것은 금색 (보상은 집의 게시판에서)
        for (int i = 0; i < _quests.Length; i++)
        {
            QuestState quest = i < run.quests.Count ? run.quests[i] : null;
            bool done = quest != null && Quests.IsDone(quest);
            _quests[i].color = done ? Gold : Pale;
            _quests[i].text = quest == null ? "" : (done ? $"{Quests.Title(quest)}  완료! <size=84%>게시판에서 받기</size>" : $"{Quests.Title(quest)}  <color=#FFFFFF>{quest.progress}/{quest.target}</color>");
        }
    }

    private void ShowLevel(int tile, int level)
    {
        _tileLevels[tile].text = level > 0 ? "강화 " + level : "";
    }
    #endregion

    /// <summary>
    /// 오른쪽 위 알림창을 잠깐 보여 준다. 이미 떠 있으면 그 다음에 이어서 보여 준다.
    /// (적 하나를 잡는 순간에 의뢰가 끝나고, 캐릭터가 풀리고, 위험도가 오를 수 있다. 나중 것이 앞의 것을 지우지 않게)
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
