using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Tab 으로 여는 정보창과 오른쪽 위 알림창.
/// 정보창에는 꼭 필요한 것만 있다: 얼굴·이름·돈, 네 능력치, 스킬의 수, 끼고 있는 아이템과 맹파워. (2027-01 사용자의 요청. 퀘스트는 따로 뜨는 창이다: <see cref="QuestPanel"/>)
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
    private Image _portrait;
    private TextMeshProUGUI _nameText;
    private TextMeshProUGUI _moneyText;
    private TextMeshProUGUI _explain, _explainHint;   // 마우스를 올린 것의 설명과, 설명이 없을 때의 안내
    private InkButton _bag, _questButton;       // 아래의 단추 둘 (싸우는 중에는 점선이 된다)
    // 체력, 공격력, 방어력, 이속, 공격 스킬, 회복 스킬
    private const int StatCount = 4;
    private const float StatHeight = 50f;
    private const float StatStep = 56f;
    private const float GearTop = 398f;         // 아이템(무기, 투구, 갑옷)이 시작하는 높이
    private const float GearSize = 108f;
    private const float GearStep = Inner / Gear.SlotCount;
    private const float PowerTop = 554f;        // 맹파워가 시작하는 높이
    private const float ExplainTop = 714f;
    private readonly Image[] _gearIcons = new Image[Gear.SlotCount];
    private readonly Image[] _gearStats = new Image[Gear.SlotCount];
    private readonly TextMeshProUGUI[] _gearValues = new TextMeshProUGUI[Gear.SlotCount];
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
        ListPanel.Create(transform.parent);
        BookPanel.Create(transform.parent);
        ResultPanel.Create(transform.parent);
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
        ShowInfo("새 캐릭터가 열렸다!\n" + Characters.Name(character));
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
        _nameText = NewText("CharacterName", 32f, HeadX, 32f, Width - HeadX - Pad, 42f);
        Image coin = UiKit.NewImage("Coin", transform, Color.white, PixelArt.Coin);
        UiKit.SizeByDots(coin, UiKit.Dot);
        coin.rectTransform.anchorMin = coin.rectTransform.anchorMax = new Vector2(0f, 1f);
        coin.rectTransform.anchoredPosition = new Vector2(HeadX + 13f, -101f);
        _moneyText = NewText("Money", 27f, HeadX + 36f, 82f, Width - HeadX - 36f - Pad, 38f);

        // 씬에 있던 것들 중 쓰지 않는 것: 톱니바퀴(옛 설정창. 설정은 Esc 나 바탕화면에서 연다), 글로 적던 능력치
        Transform gear = transform.Find("SettingButton");
        if (gear != null) gear.gameObject.SetActive(false);
        Transform oldText = transform.Find("PlayerCurrentState");
        if (oldText != null) oldText.gameObject.SetActive(false);

        // 능력치는 넷이다: 체력(막대와 함께), 공격력, 방어력, 이속. 그 아래에 스킬이 몇 개 남았는지
        _hp = HpBar.Create("Hp", transform);
        UiKit.PlaceTopLeft((RectTransform)_hp.transform, Pad, 142f, Inner, 42f);
        NewLine(200f);
        UiArt art = UiArt.Instance;
        NewStat(0, "체력", art.heal, UiArt.HealTint, 0, 212f);
        NewStat(1, "공격력", art.attack, UiArt.AttackTint, 1, 212f);
        NewStat(2, "방어력", art.defence, UiArt.DefenceTint, 0, 212f + StatStep);
        NewStat(3, "이속", art.Speed, UiArt.SpeedTint, 1, 212f + StatStep);
        NewStat(StatCount, "공격 스킬", art.attack, UiArt.AttackTint, 0, 212f + StatStep * 2f);
        NewStat(StatCount + 1, "회복 스킬", art.heal, UiArt.HealTint, 1, 212f + StatStep * 2f);

        // 낀 아이템 셋과 맹파워 다섯, 그 아래에 마우스를 올린 것의 설명
        NewLine(212f + StatStep * 3f + 4f);
        NewText("GearLabel", 20f, Pad, GearTop, 300f, 28f).text = "아이템";
        NewGear(Gear.Weapon, art.attack, UiArt.AttackTint);
        NewGear(Gear.Helmet, art.heal, UiArt.HealTint);
        NewGear(Gear.Armor, art.defence, UiArt.DefenceTint);
        NewText("EquipLabel", 20f, Pad, PowerTop, 300f, 28f).text = "맹파워";
        RectTransform slots = transform.Find("PassiveBackground") as RectTransform;
        if (slots != null)
        {
            UiKit.PlaceTopLeft(slots, Pad, PowerTop + 32f, Inner, 114f);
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
            explain.color = Color.white;
            UiKit.PlaceTopLeft(explain.rectTransform, Pad, ExplainTop, Inner, 150f);

            // 마우스를 올린 것이 없을 때 그 자리에 나오는 안내
            _explainHint = NewText("ExplainHint", 20f, Pad, ExplainTop, Inner, 90f);
            _explainHint.alignment = TextAlignmentOptions.Top;
        }

        // 아래: 다른 창을 여는 단추
        NewLine(ButtonTop - 24f);
        _bag = NewButton("InventoryButton", "가방", UiArt.Instance.bag, 0, OpenInventory);
        _questButton = NewButton("QuestButton", "퀘스트 (Q)", UiArt.Instance.quest, 1, OpenQuests);
    }

    // 낀 아이템 하나: 그림 칸과, 그 옆에 올려 주는 능력치(무기 공격력, 투구 체력, 갑옷 방어력). 비어 있으면 무슨 자리인지 쓴다
    private void NewGear(int slot, Sprite stat, Color tint)
    {
        float x = Pad + slot * GearStep, top = GearTop + 34f;
        RectTransform inside;
        Image frame = UiKit.NewFrame("Gear" + slot, transform, UiArt.Instance.frame, Color.white, out inside);
        frame.raycastTarget = true;
        UiKit.PlaceTopLeft(frame.rectTransform, x, top, GearSize, GearSize);
        HoverAction.Attach(frame.gameObject, () => ExplainGear(slot), () => _explain.gameObject.SetActive(false));

        _gearIcons[slot] = UiKit.NewImage("Icon", inside, Color.white);
        _gearIcons[slot].rectTransform.sizeDelta = new Vector2(96f, 96f);

        float beside = x + GearSize + (GearStep - GearSize) * 0.5f;
        Image icon = _gearStats[slot] = UiKit.NewImage("GearStat" + slot, transform, tint, stat);
        UiKit.SizeByDots(icon, UiKit.Dot);
        PlaceCenter(icon.rectTransform, beside, top + 36f, icon.rectTransform.sizeDelta.x, icon.rectTransform.sizeDelta.y);
        TextMeshProUGUI value = _gearValues[slot] = UiKit.NewText("GearValue" + slot, transform, "", 22f, Color.white, TextAlignmentOptions.Center);
        PlaceCenter(value.rectTransform, beside, top + 80f, GearStep - GearSize, 30f);
    }

    private void ExplainGear(int slot)
    {
        int code = GameManager.Run.gearWorn[slot];
        if (code == 0) return;
        _explain.text = $"[{Gear.Name(code)}]\n{Gear.StatText(code)}\n{Gear.PowerText(code)}";
        _explain.gameObject.SetActive(true);
    }

    private void DrawGear(int slot)
    {
        int code = GameManager.Run.gearWorn[slot];
        bool worn = code != 0;
        _gearIcons[slot].sprite = worn ? GearArt.Icon(Gear.Info(code).shape) : UiArt.Instance.empty;
        _gearIcons[slot].color = worn ? Gear.Tint(code) : Color.white;
        _gearStats[slot].enabled = worn;
        int value = slot == Gear.Weapon ? Gear.Attack(code) : (slot == Gear.Helmet ? Gear.Health(code) : Gear.Defence(code));
        _gearValues[slot].text = worn ? "+" + value : Gear.SlotName(slot);
    }

    // 창의 맨 아래에 나란히 놓인 단추 둘 중 하나
    private InkButton NewButton(string objectName, string label, Sprite picture, int column, UnityEngine.Events.UnityAction onClick)
    {
        float width = (Inner - TileGap) * 0.5f;
        RectTransform inside;
        InkButton button = UiKit.NewButton(objectName, transform, UiArt.Instance.button, onClick, out inside);
        PlaceCenter((RectTransform)button.transform, Pad + width * 0.5f + column * (width + TileGap), ButtonTop + ButtonHeight * 0.5f, width, ButtonHeight);

        Image icon = UiKit.NewImage("Icon", inside, Color.white, picture);
        UiKit.SizeByDots(icon, UiKit.Dot);
        icon.rectTransform.anchorMin = icon.rectTransform.anchorMax = new Vector2(0f, 0.5f);
        icon.rectTransform.anchoredPosition = new Vector2(38f, 0f);
        if (picture == UiArt.Instance.quest) button.Add(icon);      // 바탕이 비어 있는 그림이라 함께 뒤집는다

        TextMeshProUGUI text = UiKit.NewText("Label", inside, label, 22f, Color.white);
        UiKit.Stretch(text.rectTransform);
        text.rectTransform.offsetMin = new Vector2(76f, 0f);
        return button.Collect();
    }

    // 상태창의 왼쪽 위에서 (x, y) 만큼 떨어진 글자
    private TextMeshProUGUI NewText(string objectName, float size, float x, float y, float width, float height)
    {
        TextMeshProUGUI text = UiKit.NewText(objectName, transform, "", size, Color.white);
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
        Image line = UiKit.NewImage("Line", transform, Color.white);
        UiKit.PlaceTopLeft(line.rectTransform, Pad, y, Inner, UiKit.Dot);
    }

    private static void PlaceCenter(RectTransform rect, float x, float y, float width, float height)
    {
        rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(x, -y);
        rect.sizeDelta = new Vector2(width, height);
    }

    // 능력치 하나: 그림과 이름은 왼쪽, 숫자는 오른쪽. 한 줄에 둘이 나란히 놓인다
    private void NewStat(int index, string label, Sprite icon, Color tint, int column, float top)
    {
        float width = (Inner - TileGap * 2f) * 0.5f;
        RectTransform tile = UiKit.NewRect("Tile" + index, transform);
        UiKit.PlaceTopLeft(tile, Pad + column * (width + TileGap * 2f), top, width, StatHeight);

        Image image = UiKit.NewImage("Icon", tile, tint, icon);
        UiKit.SizeByDots(image, UiKit.Dot);
        image.rectTransform.anchorMin = image.rectTransform.anchorMax = new Vector2(0f, 0.5f);
        image.rectTransform.anchoredPosition = new Vector2(24f, 0f);

        TextMeshProUGUI name = UiKit.NewText("Label", tile, label, 20f, Color.white);
        UiKit.PlaceTopLeft(name.rectTransform, 58f, 9f, 90f, 32f);

        _tileValues[index] = UiKit.NewText("Value", tile, "", 29f, Color.white, TextAlignmentOptions.Right);
        _tileValues[index].richText = true;
        UiKit.PlaceTopLeft(_tileValues[index].rectTransform, 124f, 5f, width - 124f, 40f);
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
            ShowInfo("싸우는 중에는\n바꿔 낄 수 없다");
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
        if (!Buildings.IsOpen(Buildings.Board))
        {
            ShowInfo($"대자보는 아직 잠겨 있다\n{Buildings.Condition(Buildings.Board)}");
            SoundClips.Play(Sfx.Denied);
            return;
        }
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
        for (int i = 0; i < run.gearWorn.Length; i++) key = key * 31 + run.gearWorn[i];
        return key;
    }

    public void UpdateStateText()
    {
        RunData run = GameManager.Run;
        if (run == null || _nameText == null) return;

        _shownKey = PanelKey();
        int who = Characters.Current;

        // 위: 캐릭터
        if (_shownCharacter != who)
        {
            _shownCharacter = who;
            if (_portrait != null) _portrait.sprite = PixelArt.Face(who);
            _nameText.text = Characters.Name(who);
        }

        // 네 능력치. 체력이 낮아 공격력이 올라 있으면(파괴하는 자) 오른 값도 보여 준다
        int attackNow = GameManager.AttackNow;
        _tileValues[0].text = $"{run.health}<size=70%> / {GameManager.MaxHealth}</size>";
        _tileValues[1].text = attackNow != GameManager.Attack ? $"{GameManager.Attack} → {attackNow}" : GameManager.Attack.ToString();
        _tileValues[2].text = GameManager.Defence.ToString();
        _tileValues[3].text = GameManager.Speed.ToString();
        for (int i = 0; i < 2; i++)
        {
            int skill = i == 0 ? GameBalance.SkillAttack : GameBalance.SkillHeal;
            _tileValues[StatCount + i].text = $"{run.skillCount[skill]}<size=70%> / {GameManager.SkillLimit(skill)}</size>";
        }
        _moneyText.text = $"${run.money:N0}";
        bool any = run.EquippedCount() > 0;
        for (int i = 0; i < Gear.SlotCount; i++)
        {
            DrawGear(i);
            any |= run.gearWorn[i] != 0;
        }
        if (_explainHint != null) _explainHint.text = any ? "마우스를 올리면\n무엇인지 볼 수 있다" : "아직 낀 것이 없다\n적을 잡거나 상자를 열면 아이템이 나온다";
        _hp.Set(run.health, GameManager.MaxHealth);
        _bag.Off = PlayerBehave._playerState == PlayerBehave.PlayerState.BATTLE;
        _questButton.Off = _bag.Off || !Buildings.IsOpen(Buildings.Board);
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

    private string _placeText;      // 마지막으로 도착한 곳의 안내

    /// <summary>새 곳에 도착했다는 안내. 지난 곳의 안내가 아직 남아 있으면 그것을 지우고 이것만 보여 준다 (층을 빨리 옮겨 다녀도 밀리지 않게).</summary>
    public void ShowPlace(string text)
    {
        if (_info == null || _infoText == null) return;

        string last = _placeText;
        _placeText = text;
        if (last != null && _infoSequence != null && _infoSequence.IsActive())
        {
            if (_infoText.text == last)
            {
                _infoSequence.Kill();
                PlayInfo(text);
                return;
            }

            for (int i = _infoQueue.Count; i > 0; i--)
            {
                string waiting = _infoQueue.Dequeue();
                if (waiting != last) _infoQueue.Enqueue(waiting);
            }
        }
        ShowInfo(text);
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
