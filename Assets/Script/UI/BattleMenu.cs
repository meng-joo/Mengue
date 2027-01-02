using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 전투 화면 아래의 메뉴. 오른쪽의 세 가지 — 스킬, 적 정보, 도망치기! — 중 하나를 고르면 가운데 상자가 그 내용으로 바뀐다.
///  - 스킬: 공격·회복 스킬과 이 캐릭터의 전용기 둘이 한곳에 있다 (클릭 또는 숫자 키 1~4). 내 차례가 열릴 때마다 여기서 시작한다.
///    이름과 남은 수(필살기는 드는 콤보)만 보이고, 우클릭하면 무엇을 하는 스킬인지 왼쪽의 대사 칸에 나온다 (정확한 수치는 알려 주지 않는다)
///  - 적 정보: 적의 얼굴과 네 능력치, 이기면 받는 돈, 어떤 적인지 한마디
/// 맨 위의 줄은 내 체력과 콤보다. 내 차례가 아니면 단추들의 테두리가 점선이 되고 마우스를 받지 않는다.
/// 끼고 있는 아이템은 여기서 보여 주지 않는다 (2027-01 사용자의 요청. 싸우는 중에도 Tab 창에서 볼 수 있다)
/// 오른쪽 단추 셋은 씬에 있던 것을 옮겨 쓴다. 나머지는 씬에 없고 <see cref="SkillUI"/> 가 자기 밑에 만든다.
/// </summary>
public class BattleMenu : MonoBehaviour
{
    public enum Page { Skills, Enemy }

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

    private const int BasicCount = 2;       // 공격, 회복
    private const int RowCount = BasicCount + GameBalance.CommandCount;

    private SkillUI _owner;
    private CanvasGroup _turnGroup;         // 내 차례에만 마우스를 받는 부분 (가운데 상자와 단추들)
    private RectTransform _turnRoot;
    private Page _page;
    private bool _turn;

    // 맨 위의 줄
    private Image _face;
    private TextMeshProUGUI _name;
    private HpBar _hp;
    private TextMeshProUGUI _hpText;
    private TextMeshProUGUI _combo;
    private TextMeshProUGUI _status;        // 폭주, 독, 얼음

    // 오른쪽 단추: 스킬, 적 정보, 도망치기
    private const int EntryCount = 3;
    private readonly InkButton[] _entries = new InkButton[EntryCount];

    private readonly GameObject[] _pages = new GameObject[2];

    // 스킬
    private TextMeshProUGUI _commandLabel;
    private readonly InkButton[] _rows = new InkButton[RowCount];
    private readonly Image[] _rowIcons = new Image[RowCount];
    private readonly TextMeshProUGUI[] _rowNames = new TextMeshProUGUI[RowCount];
    private readonly TextMeshProUGUI[] _rowCosts = new TextMeshProUGUI[RowCount];

    // 적 정보
    private Image _enemyFace;
    private TextMeshProUGUI _enemyName;
    private readonly TextMeshProUGUI[] _enemyStats = new TextMeshProUGUI[4];
    private TextMeshProUGUI _enemyNote;
    private TextMeshProUGUI _enemyHint;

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

        RectTransform inside;
        Image frame = UiKit.NewFrame("Page", _turnRoot, UiArt.Instance.frame, Color.white, out inside);
        UiKit.Stretch(inside, UiKit.Dot);
        Place(frame.rectTransform, Left, Top - StripHeight - Gap, PageWidth, PageHeight);
        BuildSkills(NewPage(Page.Skills, inside));
        BuildEnemy(NewPage(Page.Enemy, inside));

        NewEntry(0, skills, "스킬");
        NewEntry(1, enemy, "적 정보");
        NewEntry(2, run, "도망치기!");
        Show(Page.Skills);
    }

    // 내 얼굴, 이름, 체력 막대, 콤보
    private void BuildStrip(RectTransform root)
    {
        RectTransform inside = UiKit.NewRect("Strip", root);
        Place(inside, Left, Top, Right - Left, StripHeight);

        _face = UiKit.NewImage("Face", inside, Color.white);
        UiKit.PlaceTopLeft(_face.rectTransform, 3f, 3f, 48f, 48f);

        _name = UiKit.NewText("Name", inside, "", 22f, Color.white);
        UiKit.PlaceTopLeft(_name.rectTransform, 66f, 10f, 170f, 34f);

        _hp = HpBar.Create("Hp", inside);
        UiKit.PlaceTopLeft((RectTransform)_hp.transform, 234f, 6f, 420f, 42f);
        _hpText = UiKit.NewText("HpText", inside, "", 22f, Color.white);
        UiKit.PlaceTopLeft(_hpText.rectTransform, 668f, 10f, 150f, 34f);

        // 오른쪽 끝을 축으로 커졌다 작아지게
        _combo = UiKit.NewText("Combo", inside, "", 26f, Color.white, TextAlignmentOptions.Right);
        RectTransform rect = _combo.rectTransform;
        rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(1f, 0.5f);
        rect.anchoredPosition = new Vector2(Right - Left - Pad, -27f);
        rect.sizeDelta = new Vector2(300f, 40f);

        _status = UiKit.NewText("Status", inside, "", 20f, Color.white);
        UiKit.PlaceTopLeft(_status.rectTransform, 816f, 10f, 250f, 34f);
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
        UiKit.PlaceTopLeft(UiKit.NewText("SkillLabel", root, "스킬", 18f, Color.white).rectTransform, Pad + 2f, 8f, 300f, 26f);
        _commandLabel = UiKit.NewText("CommandLabel", root, "", 18f, Color.white);
        UiKit.PlaceTopLeft(_commandLabel.rectTransform, Pad + RowWidth + RowGap + 2f, 8f, RowWidth, 26f);

        for (int i = 0; i < RowCount; i++)
        {
            int row = i;
            RectTransform inside;
            _rows[i] = UiKit.NewButton("Skill" + (i + 1), root, UiArt.Instance.skill, () => Use(row), out inside, 1.02f);
            UiKit.PlaceTopLeft((RectTransform)_rows[i].transform, Pad + i / 2 * (RowWidth + RowGap), RowTop + i % 2 * (RowHeight + RowGap), RowWidth, RowHeight);
            RightClick.Attach(_rows[i].gameObject, () => Explain(row));

            UiKit.PlaceTopLeft(UiKit.NewText("Key", inside, (i + 1).ToString(), 18f, Color.white, TextAlignmentOptions.Center).rectTransform, 2f, 0f, 24f, 28f);

            _rowIcons[i] = UiKit.NewImage("Icon", inside, Color.white, i == 0 ? UiArt.Instance.attack : (i == 1 ? UiArt.Instance.heal : UiArt.Instance.special));
            UiKit.SizeByDots(_rowIcons[i], UiKit.Dot);
            RectTransform icon = _rowIcons[i].rectTransform;
            icon.anchorMin = icon.anchorMax = new Vector2(0f, 0.5f);
            icon.pivot = new Vector2(0.5f, 0.5f);
            icon.anchoredPosition = new Vector2(54f, 0f);

            _rowNames[i] = UiKit.NewText("Name", inside, "", 27f, Color.white);
            UiKit.Stretch(_rowNames[i].rectTransform);
            _rowNames[i].margin = new Vector4(94f, 0f, 0f, 0f);
            _rowCosts[i] = UiKit.NewText("Cost", inside, "", 21f, Color.white, TextAlignmentOptions.Right);
            UiKit.Stretch(_rowCosts[i].rectTransform);
            _rowCosts[i].margin = new Vector4(0f, 0f, 12f, 0f);

            // 필살기의 그림은 바탕이 비어 있어서 뒤집힐 때 함께 검어져야 보인다
            if (i >= BasicCount) _rows[i].Add(_rowIcons[i]);
            _rows[i].Collect();
        }
    }

    private void BuildEnemy(RectTransform root)
    {
        _enemyFace = UiKit.NewImage("Face", root, Color.white);
        UiKit.PlaceTopLeft(_enemyFace.rectTransform, Pad, 6f, 48f, 48f);
        _enemyName = UiKit.NewText("Name", root, "", 26f, Color.white);
        UiKit.PlaceTopLeft(_enemyName.rectTransform, Pad + 60f, 10f, Inner - Pad * 2f - 60f, 38f);

        string[] labels = { "체력", "공격력", "방어력", "이속" };
        Sprite[] icons = { UiArt.Instance.heal, UiArt.Instance.attack, UiArt.Instance.defence, UiArt.Instance.Speed };
        Color[] tints = { UiArt.HealTint, UiArt.AttackTint, UiArt.DefenceTint, UiArt.SpeedTint };
        const float HealthWidth = 262f;        // 체력은 "26/26" 처럼 길어서 넓게
        float left = Pad;
        for (int i = 0; i < labels.Length; i++)
        {
            float width = i == 0 ? HealthWidth : (Inner - Pad * 2f - RowGap * 3f - HealthWidth) / 3f;
            RectTransform tile = UiKit.NewRect("Tile" + i, root);
            UiKit.PlaceTopLeft(tile, left, 60f, width, 64f);
            left += width + RowGap;

            Image icon = UiKit.NewImage("Icon", tile, tints[i], icons[i]);
            UiKit.SizeByDots(icon, UiKit.Dot);
            icon.rectTransform.anchorMin = icon.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            icon.rectTransform.anchoredPosition = new Vector2(28f, 0f);

            UiKit.PlaceTopLeft(UiKit.NewText("Label", tile, labels[i], 18f, Color.white).rectTransform, 62f, 16f, 80f, 32f);
            _enemyStats[i] = UiKit.NewText("Value", tile, "", 27f, Color.white, TextAlignmentOptions.Right);
            UiKit.PlaceTopLeft(_enemyStats[i].rectTransform, width - 156f, 12f, 142f, 40f);
        }

        _enemyNote = UiKit.NewText("Note", root, "", 20f, Color.white, TextAlignmentOptions.TopLeft);
        UiKit.PlaceTopLeft(_enemyNote.rectTransform, Pad + 4f, 132f, Inner - Pad * 2f, 30f);
        _enemyHint = UiKit.NewText("Hint", root, "", 20f, Color.white, TextAlignmentOptions.TopLeft);
        _enemyHint.lineSpacing = 10f;
        UiKit.PlaceTopLeft(_enemyHint.rectTransform, Pad + 4f, 164f, Inner - Pad * 2f, 58f);
    }

    // 씬에 있던 단추를 오른쪽 줄의 index 번째 자리에 놓는다
    private void NewEntry(int index, Button button, string label)
    {
        float height = (PageHeight - MenuGap * (EntryCount - 1)) / EntryCount;
        RectTransform rect = (RectTransform)button.transform;
        rect.SetParent(_turnRoot, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(MenuWidth, height);
        rect.anchoredPosition = new Vector2(Right - MenuWidth * 0.5f, Top - StripHeight - Gap - height * 0.5f - index * (height + MenuGap));

        Image image = button.GetComponent<Image>();
        image.sprite = UiArt.Instance.button;
        image.type = Image.Type.Sliced;
        TextMeshProUGUI text = button.GetComponentInChildren<TextMeshProUGUI>(true);
        UiKit.UseGameFont(text);
        text.enableAutoSizing = false;
        text.fontSize = 23f;
        text.alignment = TextAlignmentOptions.Left;
        text.margin = new Vector4(26f, 0f, 0f, 0f);
        text.text = label;
        _entries[index] = InkButton.Attach(image);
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

        _face.sprite = PixelArt.Face(who);
        Set(_name, Characters.Name(who));
        _hp.Set(run.health, GameManager.MaxHealth);
        Set(_hpText, $"{run.health}/{GameManager.MaxHealth}");

        int combo = Combo.Count;
        Set(_combo, $"콤보 x{combo}");
        Set(_status, _owner.StatusText);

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

        for (int i = 0; i < _entries.Length; i++)
        {
            _entries[i].Off = !_turn;
            _entries[i].Picked = _turn && i == (int)_page;      // 도망치기는 내용이 없어서 골라진 채로 있지 않는다
        }

        if (_page == Page.Skills) RefreshSkills();
        else RefreshEnemy();
    }

    private void RefreshSkills()
    {
        RunData run = GameManager.Run;
        int who = Characters.Current;

        int attacks = run.skillCount[GameBalance.SkillAttack];
        FillRow(0, "공격", $"{attacks}개", attacks > 0, UiArt.AttackTint);

        int heals = run.skillCount[GameBalance.SkillHeal];
        bool frozen = _owner.HandsFrozen;
        FillRow(1, "회복", frozen ? "얼었다" : $"{heals}개", heals > 0 && !frozen, UiArt.HealTint);

        Set(_commandLabel, $"{Characters.Name(who)}의 필살기");
        for (int slot = 0; slot < GameBalance.CommandCount; slot++)
        {
            string name = Characters.CommandName(who, slot);
            if (!Characters.CommandOpen(who, slot))
            {
                FillRow(BasicCount + slot, name, "잠김", false, Color.white);
                continue;
            }

            int cost = GameBalance.CommandCost(who, slot);
            int price = GameManager.CommandPrice(slot);
            bool enough = Combo.Count >= cost && run.money >= price;
            FillRow(BasicCount + slot, name, price > 0 ? $"콤보 {cost} · ${price:N0}" : "콤보 " + cost, enough, Color.white);
        }
    }

    // ready: 지금 쓸 수 있다 (남아 있고, 콤보와 돈이 된다). 내 차례가 아니면 모두 점선이다
    private void FillRow(int row, string name, string cost, bool ready, Color picture)
    {
        Set(_rowNames[row], name);
        Set(_rowCosts[row], cost);
        _rows[row].Off = !ready || !_turn;
        if (row < BasicCount) _rowIcons[row].color = ready ? picture : Color.white;
    }

    private void RefreshEnemy()
    {
        Enemy enemy = _owner._fightingEnemy;
        if (enemy == null) return;

        string danger = enemy.Danger > 0 ? $"   <size=72%>위험도 {enemy.Danger}</size>" : "";
        Set(_enemyName, $"{enemy.Name}  <size=72%>레벨 {enemy.Level}</size>{danger}");
        Set(_enemyStats[0], $"{Mathf.Max(0, enemy.Health)}/{enemy.MaxHealth}");
        Set(_enemyStats[1], enemy.Attack.ToString());
        Set(_enemyStats[2], enemy.Defence.ToString());
        Set(_enemyStats[3], enemy.Speed.ToString());

        Set(_enemyNote, $"이기면  ${GameManager.RewardOf(enemy):N0}");
        Set(_enemyHint, enemy.Kind.hint);
        _enemyFace.sprite = EnemyArt.Face(enemy.Kind);
        _enemyFace.color = EnemyArt.Tint(enemy.Kind);
    }

    // 글이 달라졌을 때만 다시 쓴다 (같은 글을 매 프레임 넣으면 글자를 매번 다시 만든다)
    private static void Set(TextMeshProUGUI text, string value)
    {
        if (text.text != value) text.text = value;
    }
    #endregion
}
