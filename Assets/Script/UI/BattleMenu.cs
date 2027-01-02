using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 전투 화면 아래의 메뉴. 오른쪽의 네 가지 — 스킬, 적 정보, 아이템, 도망치기! — 중 하나를 고르면 가운데 상자가 그 내용으로 바뀐다.
///  - 스킬: 공격·회복 스킬과 이 캐릭터의 전용기 둘이 한곳에 있다 (클릭 또는 숫자 키 1~4). 내 차례가 열릴 때마다 여기서 시작한다.
///    이름과 남은 수(필살기는 드는 콤보)만 보이고, 우클릭하면 무엇을 하는 스킬인지 왼쪽의 대사 칸에 나온다 (정확한 수치는 알려 주지 않는다)
///  - 적 정보: 적의 세 능력치와 이기면 받는 돈
///  - 아이템: 지금 장착한 아이템과 효과 (보기만 한다)
/// 맨 위의 줄은 내 체력과 콤보다. 내 차례가 아니면 메뉴는 어두워지고 마우스를 받지 않는다.
/// 오른쪽 단추 셋은 씬에 있던 것을 옮겨 쓴다. 나머지는 씬에 없고 <see cref="SkillUI"/> 가 자기 밑에 만든다.
/// </summary>
public class BattleMenu : MonoBehaviour
{
    public enum Page { Skills, Enemy, Items }

    #region 배치 (SkillBackground 의 가운데가 0, 위가 +)
    private const float Left = -282f;
    private const float Right = 931f;
    private const float Top = 148f;
    private const float StripHeight = 54f;
    private const float Gap = 10f;
    private const float PageHeight = 232f;
    private const float MenuWidth = 262f;
    private const float MenuGap = 8f;
    private const float PageWidth = Right - Left - MenuWidth - Gap;
    private const float Pad = 14f;
    private const float Inner = PageWidth - UiKit.Dot * 2f;
    private const float RowGap = 10f;
    private const float RowWidth = (Inner - Pad * 2f - RowGap) * 0.5f;
    private const float RowHeight = 86f;
    private const float RowTop = 38f;
    #endregion

    private static readonly Color Border = new Color(0.8f, 0.8f, 0.85f, 1f);
    private static readonly Color Dim = new Color(0.45f, 0.45f, 0.5f, 1f);
    private static readonly Color Pale = new Color(0.75f, 0.75f, 0.78f, 1f);
    private static readonly Color RowFill = new Color(0.09f, 0.09f, 0.12f, 1f);
    private static readonly Color Short = new Color(1f, 0.45f, 0.4f, 1f);
    private static readonly Color Frenzy = new Color(1f, 0.4f, 0.2f, 1f);
    private static readonly Color Gold = new Color(1f, 0.82f, 0.32f, 1f);
    private static readonly Color AttackColor = new Color(1f, 0.38f, 0.2f, 1f);     // 상점의 공격력·체력 그림과 같은 색
    private static readonly Color HealColor = new Color(0.55f, 1f, 0.3f, 1f);

    private const int BasicCount = 2;       // 공격, 회복
    private const int RowCount = BasicCount + GameBalance.CommandCount;

    private SkillUI _owner;
    private RandomGacha _gacha;
    private CanvasGroup _turnGroup;         // 내 차례에만 밝고 마우스를 받는 부분 (가운데 상자와 단추들)
    private RectTransform _turnRoot;
    private Page _page;
    private bool _turn;

    // 맨 위의 줄
    private Image _face;
    private TextMeshProUGUI _name;
    private HpBar _hp;
    private TextMeshProUGUI _hpText;
    private TextMeshProUGUI _combo;
    private TextMeshProUGUI _frenzy;

    // 오른쪽 단추: 스킬, 적 정보, 아이템, 도망치기
    private readonly Image[] _entries = new Image[4];
    private readonly TextMeshProUGUI[] _entryTexts = new TextMeshProUGUI[4];

    private readonly GameObject[] _pages = new GameObject[3];

    // 스킬
    private TextMeshProUGUI _commandLabel;
    private readonly Image[] _rowBorders = new Image[RowCount];
    private readonly Image[] _rowIcons = new Image[RowCount];
    private readonly TextMeshProUGUI[] _rowKeys = new TextMeshProUGUI[RowCount];
    private readonly TextMeshProUGUI[] _rowNames = new TextMeshProUGUI[RowCount];
    private readonly TextMeshProUGUI[] _rowCosts = new TextMeshProUGUI[RowCount];

    // 적 정보
    private TextMeshProUGUI _enemyName;
    private readonly TextMeshProUGUI[] _enemyStats = new TextMeshProUGUI[4];
    private TextMeshProUGUI _enemyNote;

    // 아이템
    private readonly Image[] _itemIcons = new Image[GameBalance.EquipSlotCount];
    private readonly TextMeshProUGUI[] _itemNames = new TextMeshProUGUI[GameBalance.EquipSlotCount];
    private readonly TextMeshProUGUI[] _itemNotes = new TextMeshProUGUI[GameBalance.EquipSlotCount];

    private int _comboSerial = -1;

    /// <summary>지금 가운데에 보이는 것.</summary>
    public Page Current
    {
        get { return _page; }
    }

    #region 만들기
    public static BattleMenu Create(Transform parent, SkillUI owner, Button skills, Button enemy, Button run)
    {
        RectTransform root = UiKit.NewRect("BattleMenu", parent);
        root.anchorMin = root.anchorMax = root.pivot = new Vector2(0.5f, 0.5f);
        root.anchoredPosition = Vector2.zero;
        root.sizeDelta = Vector2.zero;

        BattleMenu menu = root.gameObject.AddComponent<BattleMenu>();
        menu._owner = owner;
        menu._gacha = FindAnyObjectByType<RandomGacha>(FindObjectsInactive.Include);
        menu.Build(root, skills, enemy, run);
        return menu;
    }

    private void Build(RectTransform root, Button skills, Button enemy, Button run)
    {
        BuildStrip(root);

        _turnRoot = UiKit.NewRect("Turn", root);
        _turnRoot.anchorMin = _turnRoot.anchorMax = _turnRoot.pivot = new Vector2(0.5f, 0.5f);
        _turnRoot.anchoredPosition = Vector2.zero;
        _turnRoot.sizeDelta = Vector2.zero;
        _turnGroup = _turnRoot.gameObject.AddComponent<CanvasGroup>();
        _turnGroup.alpha = 0f;

        RectTransform inside;
        Image frame = UiKit.NewFrame("Page", _turnRoot, UiArt.Instance.frame, Color.white, out inside);
        UiKit.Stretch(inside, UiKit.Dot);
        Place(frame.rectTransform, Left, Top - StripHeight - Gap, PageWidth, PageHeight);
        BuildSkills(NewPage(Page.Skills, inside));
        BuildEnemy(NewPage(Page.Enemy, inside));
        BuildItems(NewPage(Page.Items, inside));

        // 아이템 단추는 씬에 없다. 적 정보 단추를 베껴 만들고 하는 일만 바꾼다
        Button items = Instantiate(enemy, enemy.transform.parent);
        items.name = "ItemButton";
        items.onClick = new Button.ButtonClickedEvent();
        items.onClick.AddListener(() =>
        {
            SoundClips.Play(Sfx.Click);
            Show(Page.Items);
        });

        NewEntry(0, skills, "스킬");
        NewEntry(1, enemy, "적 정보");
        NewEntry(2, items, "아이템");
        NewEntry(3, run, "도망치기!");
        Show(Page.Skills);
    }

    // 내 얼굴, 이름, 체력 막대, 콤보
    private void BuildStrip(RectTransform root)
    {
        RectTransform inside;
        Image frame = UiKit.NewFrame("Strip", root, UiArt.Instance.frame, Color.white, out inside);
        UiKit.Stretch(inside, UiKit.Dot);
        Place(frame.rectTransform, Left, Top, Right - Left, StripHeight);

        _face = UiKit.NewImage("Face", inside, Color.white);
        UiKit.PlaceTopLeft(_face.rectTransform, 9f, 0f, 48f, 48f);

        _name = UiKit.NewText("Name", inside, "", 22f, Color.white);
        UiKit.PlaceTopLeft(_name.rectTransform, 69f, 7f, 170f, 34f);

        _hp = HpBar.Create("Hp", inside, Gold, Border, 10, UiKit.Dot);
        UiKit.PlaceTopLeft((RectTransform)_hp.transform, 238f, 11f, 400f, 26f);
        _hpText = UiKit.NewText("HpText", inside, "", 22f, Color.white);
        UiKit.PlaceTopLeft(_hpText.rectTransform, 652f, 7f, 150f, 34f);

        // 오른쪽 끝을 축으로 커졌다 작아지게
        float width = Right - Left - UiKit.Dot * 2f;
        _combo = UiKit.NewText("Combo", inside, "", 26f, Color.white, TextAlignmentOptions.Right);
        RectTransform rect = _combo.rectTransform;
        rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(1f, 0.5f);
        rect.anchoredPosition = new Vector2(width - Pad, -24f);
        rect.sizeDelta = new Vector2(300f, 40f);

        _frenzy = UiKit.NewText("Frenzy", inside, "", 20f, Frenzy);
        UiKit.PlaceTopLeft(_frenzy.rectTransform, 800f, 7f, 120f, 34f);
    }

    private RectTransform NewPage(Page page, RectTransform inside)
    {
        RectTransform rect = UiKit.NewRect(page.ToString(), inside);
        UiKit.Stretch(rect);
        _pages[(int)page] = rect.gameObject;
        return rect;
    }

    // 왼쪽 줄은 스킬(공격, 회복), 오른쪽 줄은 전용기 둘
    private void BuildSkills(RectTransform root)
    {
        UiKit.PlaceTopLeft(UiKit.NewText("SkillLabel", root, "스킬", 18f, Pale).rectTransform, Pad + 2f, 8f, 300f, 26f);
        _commandLabel = UiKit.NewText("CommandLabel", root, "", 18f, Pale);
        UiKit.PlaceTopLeft(_commandLabel.rectTransform, Pad + RowWidth + RowGap + 2f, 8f, RowWidth, 26f);

        for (int i = 0; i < RowCount; i++)
        {
            RectTransform inside;
            Image border = UiKit.NewFrame("Skill" + (i + 1), root, UiArt.Instance.skill, Dim, out inside);
            UiKit.PlaceTopLeft(border.rectTransform, Pad + i / 2 * (RowWidth + RowGap), RowTop + i % 2 * (RowHeight + RowGap), RowWidth, RowHeight);
            border.raycastTarget = true;

            Button button = border.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            Navigation navigation = button.navigation;
            navigation.mode = Navigation.Mode.None;
            button.navigation = navigation;
            int row = i;
            button.onClick.AddListener(() => Use(row));
            RightClick.Attach(border.gameObject, () => Explain(row));
            UiJuice.Attach(button, 1.02f);

            _rowKeys[i] = UiKit.NewText("Key", inside, (i + 1).ToString(), 18f, Dim, TextAlignmentOptions.Center);
            UiKit.PlaceTopLeft(_rowKeys[i].rectTransform, 2f, 0f, 24f, 28f);

            _rowIcons[i] = UiKit.NewImage("Icon", inside, Color.white, i == 0 ? UiArt.Instance.attack : (i == 1 ? UiArt.Instance.heal : UiArt.Instance.special));
            UiKit.SizeByDots(_rowIcons[i], UiKit.Dot);
            RectTransform icon = _rowIcons[i].rectTransform;
            icon.anchorMin = icon.anchorMax = new Vector2(0f, 0.5f);
            icon.pivot = new Vector2(0.5f, 0.5f);
            icon.anchoredPosition = new Vector2(54f, 0f);

            _rowNames[i] = UiKit.NewText("Name", inside, "", 27f, Color.white);
            UiKit.Stretch(_rowNames[i].rectTransform);
            _rowNames[i].margin = new Vector4(94f, 0f, 0f, 0f);
            _rowCosts[i] = UiKit.NewText("Cost", inside, "", 21f, Pale, TextAlignmentOptions.Right);
            UiKit.Stretch(_rowCosts[i].rectTransform);
            _rowCosts[i].margin = new Vector4(0f, 0f, 12f, 0f);

            _rowBorders[i] = border;
        }
    }

    private void BuildEnemy(RectTransform root)
    {
        _enemyName = UiKit.NewText("Name", root, "", 26f, Color.white);
        UiKit.PlaceTopLeft(_enemyName.rectTransform, Pad + 4f, 10f, Inner - Pad * 2f, 38f);

        string[] labels = { "체력", "공격력", "방어력", "이속" };
        Sprite[] icons = { PixelArt.Heart, PixelArt.Sword, PixelArt.Shield, PixelArt.Boot };
        const float HealthWidth = 262f;        // 체력은 "26/26" 처럼 길어서 넓게
        float left = Pad;
        for (int i = 0; i < labels.Length; i++)
        {
            float width = i == 0 ? HealthWidth : (Inner - Pad * 2f - RowGap * 3f - HealthWidth) / 3f;
            Image tile = UiKit.NewImage("Tile" + i, root, RowFill);
            UiKit.PlaceTopLeft(tile.rectTransform, left, 56f, width, 64f);
            left += width + RowGap;

            Image icon = UiKit.NewImage("Icon", tile.transform, Color.white, icons[i]);
            UiKit.SizeByDots(icon, UiKit.Dot);
            icon.rectTransform.anchorMin = icon.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            icon.rectTransform.anchoredPosition = new Vector2(34f, 0f);

            UiKit.PlaceTopLeft(UiKit.NewText("Label", tile.transform, labels[i], 18f, Pale).rectTransform, 66f, 16f, 80f, 32f);
            _enemyStats[i] = UiKit.NewText("Value", tile.transform, "", 27f, Color.white, TextAlignmentOptions.Right);
            UiKit.PlaceTopLeft(_enemyStats[i].rectTransform, width - 156f, 12f, 142f, 40f);
        }

        _enemyNote = UiKit.NewText("Note", root, "", 20f, Color.white, TextAlignmentOptions.TopLeft);
        _enemyNote.lineSpacing = 14f;
        UiKit.PlaceTopLeft(_enemyNote.rectTransform, Pad + 4f, 140f, Inner - Pad * 2f, 60f);
    }

    private void BuildItems(RectTransform root)
    {
        for (int i = 0; i < _itemIcons.Length; i++)
        {
            float y = 9f + i * 42f;
            // 아이템 그림은 32점이라 이 줄 높이에는 한 점이 1칸이다 (제 크기는 인벤토리와 Tab 창에서 본다)
            _itemIcons[i] = UiKit.NewImage("Icon" + i, root, Color.white);
            UiKit.PlaceTopLeft(_itemIcons[i].rectTransform, Pad, y + 3f, 32f, 32f);
            _itemNames[i] = UiKit.NewText("Name" + i, root, "", 20f, Color.white);
            UiKit.PlaceTopLeft(_itemNames[i].rectTransform, Pad + 46f, y + 2f, 200f, 34f);
            _itemNotes[i] = UiKit.NewText("Note" + i, root, "", 18f, Pale);
            _itemNotes[i].enableAutoSizing = true;
            _itemNotes[i].fontSizeMax = 18f;
            _itemNotes[i].fontSizeMin = 13f;
            UiKit.PlaceTopLeft(_itemNotes[i].rectTransform, Pad + 250f, y + 2f, Inner - Pad * 2f - 250f, 34f);
        }
    }

    // 씬에 있던 단추를 오른쪽 줄의 index 번째 자리에 놓는다
    private void NewEntry(int index, Button button, string label)
    {
        float height = (PageHeight - MenuGap * 3f) / 4f;
        RectTransform rect = (RectTransform)button.transform;
        rect.SetParent(_turnRoot, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(MenuWidth, height);
        rect.anchoredPosition = new Vector2(Right - MenuWidth * 0.5f, Top - StripHeight - Gap - height * 0.5f - index * (height + MenuGap));

        _entries[index] = button.GetComponent<Image>();
        TextMeshProUGUI text = button.GetComponentInChildren<TextMeshProUGUI>(true);
        UiKit.UseGameFont(text);
        text.enableAutoSizing = false;
        text.fontSize = 23f;
        text.alignment = TextAlignmentOptions.Left;
        text.margin = new Vector4(26f, 0f, 0f, 0f);
        text.text = label;
        _entryTexts[index] = text;
    }

    // 가운데를 기준으로 왼쪽 위 모서리의 자리와 크기를 준다
    private static void Place(RectTransform rect, float left, float top, float width, float height)
    {
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(left, top);
        rect.sizeDelta = new Vector2(width, height);
    }
    #endregion

    /// <summary>가운데 상자에 그것을 보여 준다.</summary>
    public void Show(Page page)
    {
        _page = page;
        for (int i = 0; i < _pages.Length; i++) _pages[i].SetActive(i == (int)page);
        Refresh();
    }

    /// <summary>내 차례가 열리거나 닫혔다. 닫혀 있는 동안에는 마우스를 받지 않는다 (패링이나 대사를 넘기는 클릭이 단추를 누르지 않게).</summary>
    public void SetTurn(bool mine)
    {
        bool opened = mine && !_turn;
        _turn = mine;
        _turnGroup.blocksRaycasts = mine;
        if (!opened) return;

        Show(Page.Skills);
        _turnRoot.DOKill();
        _turnRoot.anchoredPosition = new Vector2(30f, 0f);
        _turnRoot.DOAnchorPosX(0f, 0.18f).SetEase(Ease.OutCubic).SetLink(gameObject);
    }

    // 스킬 한 줄을 쓴다. 0: 공격, 1: 회복, 2·3: 전용기
    private void Use(int row)
    {
        if (row == GameBalance.SkillAttack) _owner.AttackButton();
        else if (row == GameBalance.SkillHeal) _owner.HealButton();
        else _owner.UseCommand(row - BasicCount);
    }

    // 우클릭한 스킬이 무엇을 하는지 대사 칸에 알려 준다
    private void Explain(int row)
    {
        if (!_owner.IsPlayerTurn) return;

        string text;
        if (row == GameBalance.SkillAttack) text = "공격: 뛰어올라 내려찍습니다.\n콤보가 쌓입니다. ";
        else if (row == GameBalance.SkillHeal) text = "회복: 체력을 조금 채웁니다.\n대신 이번 차례에는 때리지 못합니다. ";
        else
        {
            int who = Characters.Current, slot = row - BasicCount;
            string tail = Characters.CommandOpen(who, slot) ? "콤보를 씁니다. " : "적을 더 잡으면 쓸 수 있습니다. ";
            text = $"{Characters.CommandName(who, slot)}: {Characters.CommandText(who, slot)}\n{tail}";
        }
        SoundClips.Play(Sfx.Pick);
        _owner.OtherWriteText(text);
    }

    private void Update()
    {
        if (GameManager.Run == null) return;

        _turnGroup.alpha = Mathf.MoveTowards(_turnGroup.alpha, _turn ? 1f : 0.3f, Time.unscaledDeltaTime * 6f);
        UpdateStrip();
        Refresh();

        if (PauseMenu.IsOpen || !_owner.IsPlayerTurn) return;
        for (int row = 0; row < RowCount; row++)
        {
            if (!Input.GetKeyDown(KeyCode.Alpha1 + row) && !Input.GetKeyDown(KeyCode.Keypad1 + row)) continue;
            Use(row);
            break;
        }
    }

    #region 채우기
    private void UpdateStrip()
    {
        RunData run = GameManager.Run;
        int who = Characters.Current;
        Color mine = Characters.Color(who);

        _face.sprite = PixelArt.Face(who);
        Set(_name, Characters.Name(who), mine);
        _hp.Set(run.health, GameManager.MaxHealth);
        Set(_hpText, $"{run.health}/{GameManager.MaxHealth}", Color.white);

        int combo = Combo.Count;
        Set(_combo, $"콤보 x{combo}", combo > 0 ? mine : Dim);
        Set(_frenzy, _owner.FrenzyTurns > 0 ? $"폭주 {_owner.FrenzyTurns}번 남음" : "", Frenzy);

        if (_comboSerial == Combo.Serial) return;
        // 콤보가 바뀌면 숫자가 톡 튄다
        bool first = _comboSerial < 0;
        _comboSerial = Combo.Serial;
        if (first) return;
        _combo.rectTransform.DOKill();
        _combo.rectTransform.localScale = Vector3.one * (Combo.Rose ? 1.35f : 0.8f);
        _combo.rectTransform.DOScale(1f, 0.22f).SetEase(Ease.OutBack).SetLink(gameObject);
    }

    private void Refresh()
    {
        if (GameManager.Run == null) return;

        Color mine = Characters.Color(Characters.Current);
        for (int i = 0; i < _entries.Length; i++)
        {
            bool picked = i == (int)_page;      // 도망치기는 내용이 없어서 골라진 채로 있지 않는다
            _entries[i].color = picked ? mine : Color.white;
            _entryTexts[i].color = picked ? mine : Color.white;
        }

        if (_page == Page.Skills) RefreshSkills(mine);
        else if (_page == Page.Enemy) RefreshEnemy();
        else RefreshItems();
    }

    private void RefreshSkills(Color mine)
    {
        RunData run = GameManager.Run;
        int who = Characters.Current;

        int attacks = run.skillCount[GameBalance.SkillAttack];
        FillRow(0, "공격", $"{attacks}개", attacks > 0, attacks > 0, mine, AttackColor);

        int heals = run.skillCount[GameBalance.SkillHeal];
        FillRow(1, "회복", $"{heals}개", heals > 0, heals > 0, mine, HealColor);

        Set(_commandLabel, $"{Characters.Name(who)}의 필살기", Pale);
        for (int slot = 0; slot < GameBalance.CommandCount; slot++)
        {
            string name = Characters.CommandName(who, slot);
            if (!Characters.CommandOpen(who, slot))
            {
                FillRow(BasicCount + slot, name, "잠김", false, false, mine, mine);
                continue;
            }

            int cost = GameBalance.CommandCost(who, slot);
            int price = GameManager.CommandPrice(slot);
            bool enough = Combo.Count >= cost && run.money >= price;
            FillRow(BasicCount + slot, name, price > 0 ? $"콤보 {cost} · ${price:N0}" : "콤보 " + cost, true, enough, mine, mine);
        }
    }

    // usable: 익혔고 남아 있다, enough: 값(개수·콤보·돈)이 된다
    private void FillRow(int row, string name, string cost, bool usable, bool enough, Color mine, Color picture)
    {
        bool ready = usable && enough;
        Set(_rowNames[row], name, ready ? Color.white : (usable ? Pale : Dim));
        Set(_rowCosts[row], cost, ready ? mine : (usable || row < BasicCount ? Short : Dim));
        _rowKeys[row].color = ready ? Pale : Dim;
        _rowIcons[row].color = ready ? picture : Dim;
        _rowBorders[row].color = ready ? Color.white : Dim;
    }

    private void RefreshEnemy()
    {
        Enemy enemy = _owner._fightingEnemy;
        if (enemy == null) return;

        Color theme = Color.Lerp(enemy.ThemeColor, Color.white, 0.15f);
        theme.a = 1f;
        string danger = enemy.Danger > 0 ? $"   <size=72%><color=#FFB347>위험도 {enemy.Danger}</color></size>" : "";
        Set(_enemyName, $"{enemy.Name}  <size=72%>레벨 {enemy.Level}</size>{danger}", theme);
        Set(_enemyStats[0], $"{Mathf.Max(0, enemy.Health)}/{enemy.MaxHealth}", Color.white);
        Set(_enemyStats[1], enemy.Attack.ToString(), Color.white);
        Set(_enemyStats[2], enemy.Defence.ToString(), Color.white);
        Set(_enemyStats[3], enemy.Speed.ToString(), Color.white);

        Set(_enemyNote, $"이기면  <color=#FFD152>${(long)enemy.Money * GameManager.MoneyValue:N0}</color>", Pale);
    }

    private void RefreshItems()
    {
        RunData run = GameManager.Run;
        int row = 0;
        for (int i = 0; i < run.equipped.Length && row < _itemIcons.Length; i++)
        {
            int item = run.equipped[i];
            if (item < 0 || _gacha == null || item >= _gacha.items.Count) continue;

            RandomItemValue value = _gacha.items[item];
            _itemIcons[row].enabled = true;
            _itemIcons[row].sprite = value.passiveImage;
            Set(_itemNames[row], value.skillName, Color.white);
            Set(_itemNotes[row], _gacha.Describe(item).Replace("\n", " "), Pale);
            row++;
        }

        for (int i = row; i < _itemIcons.Length; i++)
        {
            _itemIcons[i].enabled = false;
            Set(_itemNames[i], row == 0 && i == 0 ? "끼고 있는 아이템이 없다" : "", Dim);
            Set(_itemNotes[i], "", Dim);
        }
    }

    // 글이 달라졌을 때만 다시 쓴다 (같은 글을 매 프레임 넣으면 글자를 매번 다시 만든다)
    private static void Set(TextMeshProUGUI text, string value, Color color)
    {
        if (text.text != value) text.text = value;
        if (text.color != color) text.color = color;
    }
    #endregion
}
