using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Tab 으로 여는 자세한 상태창(캐릭터의 얼굴·이름·특성, 능력치, 콤보, 전용 커맨드, 장착한 아이템)과 오른쪽 위 알림창.
/// 씬에는 작은 창(StateBackGround)으로 놓여 있고, 시작할 때 코드가 크기와 자리를 다시 짠다 (<see cref="BuildPanel"/>).
/// 열려 있는 동안에는 늘 보이는 작은 표시(<see cref="PlayerHud"/>, <see cref="QuestTracker"/>)가 숨는다.
/// 그 둘과 미니맵(<see cref="Minimap"/>), 전투 중 적의 체력(<see cref="EnemyHpBox"/>), 이벤트·게시판 창(<see cref="ChoicePanel"/>),
/// 캐릭터 선택 화면(<see cref="CharacterSelect"/>)도 여기서 만든다.
/// </summary>
public class StateUI : MonoBehaviour
{
    public Button[] passiveSkillButton;
    public Image settingBackGround;

    #region 상태창의 자리 (캔버스 1920x1080 기준)
    private const float Width = 640f;
    private const float Height = 930f;
    private const float OpenX = -500f;          // 창의 가운데. 화면 끝은 어둡고 번져서 안쪽으로 들여놓는다 (가운데의 플레이어는 가리지 않는다)
    private const float ClosedX = -1330f;       // 화면 밖
    private const float CenterY = -22f;         // 창 제목 줄과 화면 아래 사이
    private const float Pad = 36f;
    private const float Inner = Width - Pad * 2f;
    private const float TileHeight = 70f;
    private const float TileGap = 10f;

    /// <summary>펼친 창의 오른쪽 끝 (화면 가운데에서 잰 거리). 전투 중 적의 체력 상자가 이만큼 비켜난다.</summary>
    public const float PanelRight = OpenX + Width * 0.5f;
    #endregion

    #region 상태창의 내용
    private static readonly Color Pale = new Color(0.84f, 0.84f, 0.88f, 1f);
    private static readonly Color Label = new Color(0.72f, 0.72f, 0.78f, 1f);
    private static readonly Color Dim = new Color(0.6f, 0.6f, 0.66f, 1f);
    private static readonly Color Gold = new Color(1f, 0.82f, 0.32f, 1f);

    private Image _portrait;
    private TextMeshProUGUI _nameText;
    private TextMeshProUGUI _titleText;
    private TextMeshProUGUI _diffText;
    private TextMeshProUGUI _traitText;
    // 체력, 공격력, 방어력, 돈가치
    private readonly TextMeshProUGUI[] _tileValues = new TextMeshProUGUI[4];
    private readonly TextMeshProUGUI[] _tileLevels = new TextMeshProUGUI[4];
    private TextMeshProUGUI _stateText;         // 돈, 스킬, 콤보, 처치 (씬에 있던 글자)
    private TextMeshProUGUI _masteryText;
    private readonly TextMeshProUGUI[] _commandNames = new TextMeshProUGUI[GameBalance.CommandCount];
    private readonly TextMeshProUGUI[] _commandCosts = new TextMeshProUGUI[GameBalance.CommandCount];
    private readonly TextMeshProUGUI[] _commandNotes = new TextMeshProUGUI[GameBalance.CommandCount];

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
    private const float InfoShownX = 742f;
    /// <summary>알림창의 윗변이 화면 위에서 얼마나 내려와 있는지 (미니맵 바로 아래).</summary>
    private const float InfoTop = Minimap.Bottom + 12f;
    #endregion

    /// <summary>상태창이 펼쳐져 있는지. (<see cref="PlayerHud"/>, <see cref="QuestTracker"/> 가 읽는다)</summary>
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

            // 오른쪽 위는 미니맵 자리다. 알림창은 그 바로 아래에서 나온다 (화면 위쪽 끝을 기준으로 놓는다)
            RectTransform infoRect = _info as RectTransform;
            if (infoRect != null)
            {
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

        PlayerHud.Create(transform.parent, gacha);
        QuestTracker.Create(transform.parent);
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
        if (SoundClips.instance != null) SoundClips.instance.PlayEffect(0, 1f, 1.5f);
    }

    private void Start()
    {
        SetPassiveButton();
        UpdateStateText();
    }

    #region 상태창 만들기 (씬의 오브젝트를 다시 놓고, 모자란 것을 더한다)
    private void BuildPanel(RandomGacha gacha)
    {
        // 접힌 채로 시작한다. 평소에는 왼쪽 위의 작은 표시를 보고, 자세히 볼 때만 Tab 으로 연다
        IsPanelOpen = false;
        RectTransform panel = (RectTransform)transform;
        panel.sizeDelta = new Vector2(Width, Height);
        panel.anchoredPosition = new Vector2(ClosedX, CenterY);

        // 위: 얼굴, 이름, 한 줄 소개, 맹그와 다른 점
        Transform profile = transform.Find("PlayerProfile");
        if (profile != null)
        {
            _portrait = profile.GetComponent<Image>();
            UiKit.PlaceTopLeft(_portrait.rectTransform, Pad, 36f, 136f, 136f);
        }

        _nameText = NewText("CharacterName", 44f, Color.white, 196f, 30f, 332f, 54f);
        FitWidth(_nameText, 26f);
        _titleText = NewText("CharacterTitle", 24f, Pale, 198f, 86f, Width - 198f - Pad, 30f);
        _diffText = NewText("CharacterDiff", 24f, Color.white, 198f, 120f, Width - 198f - Pad, 30f);
        FitWidth(_diffText, 16f);

        Transform setting = transform.Find("SettingButton");
        if (setting != null) PlaceCenter((RectTransform)setting, Width - Pad - 32f, 66f, 64f, 64f);

        NewText("TraitLabel", 22f, Label, Pad, 186f, 70f, 30f).text = "특성";
        _traitText = NewText("CharacterTrait", 22f, Color.white, Pad + 66f, 186f, Inner - 66f, 30f);
        FitWidth(_traitText, 15f);

        NewLine(228f);

        // 가운데: 네 능력치는 큰 칸으로, 나머지는 줄로
        NewTile(0, "체력", PixelArt.Heart);
        NewTile(1, "공격력", PixelArt.Sword);
        NewTile(2, "방어력", PixelArt.Shield);
        NewTile(3, "돈가치", PixelArt.Coin);

        _stateText = transform.Find("PlayerCurrentState").GetComponent<TextMeshProUGUI>();
        _stateText.richText = true;
        _stateText.enableAutoSizing = false;
        _stateText.fontSize = 24f;
        _stateText.lineSpacing = 24f;
        _stateText.alignment = TextAlignmentOptions.TopLeft;
        _stateText.textWrappingMode = TextWrappingModes.NoWrap;
        _stateText.overflowMode = TextOverflowModes.Overflow;
        UiKit.PlaceTopLeft(_stateText.rectTransform, Pad, 408f, Inner, 136f);

        NewLine(552f);

        // 아래: 전용 커맨드
        NewText("CommandLabel", 21f, Label, Pad, 562f, 200f, 28f).text = "전용 커맨드";
        _masteryText = NewText("Mastery", 20f, Label, Pad + 200f, 562f, Inner - 200f, 28f);
        _masteryText.alignment = TextAlignmentOptions.Right;
        for (int slot = 0; slot < GameBalance.CommandCount; slot++)
        {
            float top = 594f + slot * 66f;
            _commandNames[slot] = NewText("CommandName" + slot, 28f, Color.white, Pad, top, 380f, 34f);
            _commandCosts[slot] = NewText("CommandCost" + slot, 23f, Pale, Pad + 380f, top, Inner - 380f, 34f);
            _commandCosts[slot].alignment = TextAlignmentOptions.Right;
            _commandNotes[slot] = NewText("CommandNote" + slot, 22f, Color.white, Pad, top + 34f, Inner, 28f);
            FitWidth(_commandNotes[slot], 15f);
        }

        // 맨 아래: 장착한 아이템 다섯 칸과, 마우스를 올린 아이템의 설명
        RectTransform slots = transform.Find("PassiveBackground") as RectTransform;
        if (slots != null) UiKit.PlaceTopLeft(slots, Pad, 734f, Inner, 98f);

        if (gacha != null && gacha.skillExplanText != null && gacha.skillExplanText.transform.IsChildOf(transform))
        {
            TextMeshProUGUI explain = gacha.skillExplanText;
            explain.enableAutoSizing = false;
            explain.fontSize = 21f;
            explain.alignment = TextAlignmentOptions.Top;
            explain.textWrappingMode = TextWrappingModes.Normal;
            UiKit.PlaceTopLeft(explain.rectTransform, Pad, 838f, Inner, 78f);
        }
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
        UiKit.PlaceTopLeft(line.rectTransform, Pad, y, Inner, 2f);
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
        float width = (Inner - TileGap) * 0.5f;
        float x = Pad + (index % 2) * (width + TileGap);
        float y = 242f + (index / 2) * (TileHeight + TileGap);

        Image tile = UiKit.NewImage("Tile" + index, transform, new Color(0.11f, 0.11f, 0.14f, 1f));
        UiKit.PlaceTopLeft(tile.rectTransform, x, y, width, TileHeight);

        Image image = UiKit.NewImage("Icon", tile.transform, Color.white, icon);
        image.preserveAspect = true;
        UiKit.PlaceTopLeft(image.rectTransform, 12f, 15f, 40f, 40f);

        TextMeshProUGUI name = UiKit.NewText("Label", tile.transform, label, 20f, Pale);
        UiKit.PlaceTopLeft(name.rectTransform, 66f, 5f, 110f, 26f);

        _tileLevels[index] = UiKit.NewText("Level", tile.transform, "", 18f, Gold, TextAlignmentOptions.Right);
        UiKit.PlaceTopLeft(_tileLevels[index].rectTransform, width - 130f, 5f, 118f, 26f);

        _tileValues[index] = UiKit.NewText("Value", tile.transform, "", 33f, Color.white);
        _tileValues[index].richText = true;
        UiKit.PlaceTopLeft(_tileValues[index].rectTransform, 66f, 29f, width - 78f, 38f);
        FitWidth(_tileValues[index], 20f);
    }
    #endregion

    private void Update()
    {
        // 전투·이벤트·상점이 시작되면 접는다 (화면 가운데의 연출과 글을 가리지 않게). 전투 중에도 Tab 으로 다시 열 수 있다
        PlayerBehave.PlayerState state = PlayerBehave._playerState, before = _lastState;
        if (state != _lastState)
        {
            _lastState = state;
            bool busy = state == PlayerBehave.PlayerState.BATTLE || state == PlayerBehave.PlayerState.INEVENT || state == PlayerBehave.PlayerState.INSTORE;
            if (IsPanelOpen && busy) TogglePanel();
        }

        if (PauseMenu.IsOpen) return;

        // 설정 창도 Tab 으로 닫힌다. 그쪽이 먼저 닫혀서 상태가 이미 바뀌었어도, 그 Tab 으로 이 창까지 여닫지는 않는다
        if (Input.GetKeyDown(KeyCode.Tab) && CanOpen(state) && CanOpen(before)) TogglePanel();

        // 열려 있는 동안 값이 바뀌면 바로 반영한다
        if (IsPanelOpen && _shownKey != PanelKey()) UpdateStateText();
    }

    private static bool CanOpen(PlayerBehave.PlayerState state)
    {
        if (state == PlayerBehave.PlayerState.INSTORE || state == PlayerBehave.PlayerState.INEVENT || state == PlayerBehave.PlayerState.INSETTING) return false;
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

    /// <summary>설정 창을 연다. (상태창의 톱니 버튼, 집의 설정 블록)</summary>
    public void OnClickSettingButton()
    {
        if (PlayerBehave._playerState != PlayerBehave.PlayerState.IDLE) return;

        PlayerBehave._playerState = PlayerBehave.PlayerState.INSETTING;
        SettingUI setting = settingBackGround.GetComponent<SettingUI>();
        if (setting != null) setting.ShowVolume();
        settingBackGround.transform.DOLocalMoveX(0, 0.2f).SetLink(gameObject);
        if (PlayerBehave.instance != null) PlayerBehave.instance._setting.StopCoinSpawn();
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
        key = key * 31 + GameManager.MoneyValue;
        key = key * 31 + run.skillCount[GameBalance.SkillAttack];
        key = key * 31 + run.skillCount[GameBalance.SkillHeal];
        key = key * 31 + Combo.Count;
        key = key * 31 + run.kills;
        key = key * 31 + run.bossKills;
        key = key * 31 + Profile.Kills(Characters.Current);
        return key;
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

        // 네 능력치. 체력이 낮아 공격력이 올라 있으면(파괴하는 자) 오른 값도 보여 준다
        string tint = "#" + ColorUtility.ToHtmlStringRGB(mine);
        int attackNow = GameManager.AttackNow;
        _tileValues[0].text = $"{run.health} <size=72%><color=#B9B9C4>/ {GameManager.MaxHealth}</color></size>";
        _tileValues[1].text = attackNow != GameManager.Attack ? $"{GameManager.Attack} <color={tint}>→ {attackNow}</color>" : GameManager.Attack.ToString();
        _tileValues[2].text = GameManager.Defence.ToString();
        _tileValues[3].text = GameManager.MoneyValue.ToString();
        ShowLevel(0, run.upgradeLevel[GameBalance.UpgradeHealth]);
        ShowLevel(1, run.upgradeLevel[GameBalance.UpgradeAttack]);
        ShowLevel(2, run.upgradeLevel[GameBalance.UpgradeDefence]);
        ShowLevel(3, run.upgradeLevel[GameBalance.UpgradeMoney]);

        // 나머지는 한 줄씩
        const string Head = "<color=#B8B8C7>";
        const string Small = "<size=84%><color=#C4C4D0>";
        const string SmallEnd = "</color></size>";
        float goal = Mathf.Min(100f, run.money * 100f / GameBalance.GoalMoney);
        int comboPercent = Mathf.RoundToInt((Combo.Scale - 1f) * 100f);
        _stateText.text =
            $"{Head}돈</color><pos=15%>${run.money:N0}  {Small}목표의 {goal:0.#}%{SmallEnd}\n" +
            $"{Head}스킬</color><pos=15%>공격 {run.skillCount[GameBalance.SkillAttack]} · 회복 {run.skillCount[GameBalance.SkillHeal]}  {Small}최대 {GameManager.SkillLimit}개{SmallEnd}\n" +
            $"{Head}콤보</color><pos=15%><color={tint}>x{Combo.Count}</color>  {Small}피해 +{comboPercent}% · 최대 x{Combo.Max}{SmallEnd}\n" +
            $"{Head}처치</color><pos=15%>적 {run.kills} · 보스 {run.bossKills}";

        // 전용 커맨드: 익혔으면 하는 일, 아니면 남은 수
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
