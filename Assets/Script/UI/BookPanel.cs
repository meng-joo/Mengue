using System.Text;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 도감 창 (집의 도감 칸에서 연다). 쪽이 둘이다.
///  - 적: 만나 본 적의 얼굴. 고르면 어떤 적인지, 몇 마리 잡았는지 나온다. 아직 못 만난 적은 물음표다
///  - 아이템: 재질과 자리마다 몇 가지를 주워 보았는지. 고르면 주운 것들의 이름이 나온다
/// 기록은 판이 끝나도 남는다 (<see cref="Profile"/>). 열려 있는 동안 플레이어와 적은 멈춘다 (PlayerState.INEVENT).
/// 씬에는 없고 StateUI 가 실행 중에 만든다 (안의 칸들은 처음 열 때).
/// </summary>
public class BookPanel : MonoBehaviour
{
    public static BookPanel Instance { get; private set; }

    public static bool IsShown
    {
        get { return Instance != null && Instance.gameObject.activeSelf; }
    }

    /// <summary>창이 닫힌 프레임. 창을 닫은 E 가 같은 프레임에 도감을 다시 열지 않게 한다.</summary>
    public static int ClosedFrame { get; private set; }

    #region 크기
    private const float Width = 1240f;
    private const float Height = 744f;
    private const float Pad = 40f;
    private const float Inner = Width - Pad * 2f;
    private const float TabWidth = 270f;
    private const float TabHeight = 58f;
    private const float GridTop = 116f;
    private const float Gap = 9f;
    private const int FoeColumns = 10;
    private const int FoeRows = 3;
    private const float FoeIcon = 16 * UiKit.BigDot;
    private const float CellHeight = FoeIcon + 12f;
    private const float TierHeight = 30f;           // 아이템 쪽: 재질의 이름이 놓이는 줄
    private const float DetailTop = GridTop + TierHeight + FoeRows * (CellHeight + Gap) + 6f;
    #endregion

    private const int PageFoes = 0;
    private const int PageItems = 1;

    private RectTransform _box, _content;
    private readonly InkButton[] _tabs = new InkButton[2];
    private readonly TextMeshProUGUI[] _tabTexts = new TextMeshProUGUI[2];
    private readonly GameObject[] _pages = new GameObject[2];
    private InkButton[] _foes, _items;
    private Image[] _foeIcons, _itemIcons;
    private Image _cursor;                          // 고른 적의 둘레 (얼굴 그림이 칸을 채우고 있어서 칸을 뒤집는 것만으로는 보이지 않는다)
    private TextMeshProUGUI[] _itemCounts;
    private TextMeshProUGUI _name, _detail;
    private int _page, _selected;
    private float _openedAt;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Instance = null;
        ClosedFrame = -1;
    }

    public static BookPanel Create(Transform canvas)
    {
        // 화면 전체를 덮는 보이지 않는 판 (뒤의 단추가 눌리지 않게 클릭을 막는다)
        Image dim = UiKit.NewImage("BookPanel", canvas, Color.clear);
        UiKit.Stretch(dim.rectTransform);
        dim.raycastTarget = true;

        BookPanel panel = dim.gameObject.AddComponent<BookPanel>();
        dim.gameObject.SetActive(false);
        Instance = panel;
        return panel;
    }

    #region 만들기
    private void Build()
    {
        _box = UiKit.NewWindow("Box", transform, Width, Height, out _content);

        TextMeshProUGUI title = UiKit.NewText("Title", _content, "도감", 32f, Color.white);
        UiKit.PlaceTopLeft(title.rectTransform, Pad, 34f, 200f, 48f);
        NewTab(PageFoes, Width * 0.5f - TabWidth - 6f);
        NewTab(PageItems, Width * 0.5f + 6f);
        UiKit.PlaceTopLeft((RectTransform)UiKit.NewCloseButton(_content, Close).transform, Width - Pad - 48f, 32f, 48f, 48f);

        BuildFoes();
        BuildItems();

        _name = UiKit.NewText("Name", _content, "", 26f, Color.white);
        UiKit.PlaceTopLeft(_name.rectTransform, Pad, DetailTop, Inner, 40f);
        _detail = UiKit.NewText("Detail", _content, "", 20f, Color.white, TextAlignmentOptions.TopLeft);
        _detail.textWrappingMode = TextWrappingModes.Normal;
        _detail.lineSpacing = 14f;
        UiKit.PlaceTopLeft(_detail.rectTransform, Pad, DetailTop + 44f, Inner, Height - DetailTop - 44f - 46f);

        TextMeshProUGUI hint = UiKit.NewText("Hint", _content, "1·2 쪽 넘기기    WASD 고르기    E 닫기", 17f, Color.white, TextAlignmentOptions.Right);
        UiKit.PlaceTopLeft(hint.rectTransform, Pad, Height - 48f, Inner, 30f);
    }

    private void NewTab(int page, float x)
    {
        RectTransform inside;
        InkButton tab = UiKit.NewButton("Tab" + page, _content, UiArt.Instance.button, () =>
        {
            SoundClips.Play(Sfx.Click);
            ShowPage(page);
        }, out inside);
        UiKit.PlaceTopLeft((RectTransform)tab.transform, x, 28f, TabWidth, TabHeight);
        _tabTexts[page] = UiKit.NewText("Label", inside, "", 23f, Color.white, TextAlignmentOptions.Center);
        UiKit.Stretch(_tabTexts[page].rectTransform);
        _tabs[page] = tab.Collect();
    }

    private void BuildFoes()
    {
        RectTransform root = UiKit.NewRect("Foes", _content);
        UiKit.Stretch(root);
        _pages[PageFoes] = root.gameObject;

        int count = EnemyKinds.Count;
        _foes = new InkButton[count];
        _foeIcons = new Image[count];
        float width = (Inner - Gap * (FoeColumns - 1)) / FoeColumns;
        _cursor = UiKit.NewImage("Cursor", root, Color.white);
        for (int i = 0; i < count; i++)
        {
            RectTransform inside;
            _foes[i] = NewCell("Foe" + i, root, i, out inside);
            UiKit.PlaceTopLeft((RectTransform)_foes[i].transform, Pad + i % FoeColumns * (width + Gap), GridTop + TierHeight * 0.5f + i / FoeColumns * (CellHeight + Gap), width, CellHeight);
            _foeIcons[i] = UiKit.NewImage("Icon", inside, Color.white);
            _foeIcons[i].rectTransform.sizeDelta = new Vector2(FoeIcon, FoeIcon);
        }
    }

    private void BuildItems()
    {
        RectTransform root = UiKit.NewRect("Items", _content);
        UiKit.Stretch(root);
        _pages[PageItems] = root.gameObject;

        int count = Gear.SlotCount * Gear.TierCount;
        _items = new InkButton[count];
        _itemIcons = new Image[count];
        _itemCounts = new TextMeshProUGUI[count];
        float width = (Inner - Gap * (Gear.TierCount - 1)) / Gear.TierCount;
        for (int i = 0; i < count; i++)
        {
            int tier = i % Gear.TierCount;
            float x = Pad + tier * (width + Gap);
            if (i < Gear.TierCount)
            {
                TextMeshProUGUI name = UiKit.NewText("Tier" + tier, root, Gear.TierName(tier + 1), 19f, Color.white, TextAlignmentOptions.Center);
                UiKit.PlaceTopLeft(name.rectTransform, x, GridTop, width, TierHeight - 4f);
            }

            RectTransform inside;
            _items[i] = NewCell("Item" + i, root, i, out inside);
            UiKit.PlaceTopLeft((RectTransform)_items[i].transform, x, GridTop + TierHeight + i / Gear.TierCount * (CellHeight + Gap), width, CellHeight);
            _itemIcons[i] = UiKit.NewImage("Icon", inside, Color.white);
            _itemIcons[i].rectTransform.sizeDelta = Vector2.one * (16 * UiKit.Dot);
            _itemIcons[i].rectTransform.anchoredPosition = new Vector2(0f, 15f);
            _itemCounts[i] = UiKit.NewText("Count", inside, "", 19f, Color.white, TextAlignmentOptions.Bottom);
            UiKit.Stretch(_itemCounts[i].rectTransform);
            _itemCounts[i].margin = new Vector4(0f, 0f, 0f, 3f);
            _items[i].Collect();
        }
    }

    private InkButton NewCell(string objectName, Transform parent, int index, out RectTransform inside)
    {
        InkButton cell = UiKit.NewButton(objectName, parent, UiArt.Instance.frame, null, out inside);
        cell.PickedOnly = true;
        HoverAction.Attach(cell.gameObject, () => Select(index), () => { });       // 마우스를 올리는 것만으로 골라진다
        return cell;
    }
    #endregion

    #region 열기, 닫기
    public void Open()
    {
        if (gameObject.activeSelf) return;
        if (_box == null) Build();

        _openedAt = Time.unscaledTime;
        Fill();
        ShowPage(_page);

        PlayerBehave._playerState = PlayerBehave.PlayerState.INEVENT;
        transform.SetAsLastSibling();
        gameObject.SetActive(true);

        _box.DOKill();
        _box.localScale = Vector3.one * 0.9f;
        _box.DOScale(1f, 0.2f).SetEase(Ease.OutBack).SetLink(gameObject);
        SoundClips.Play(Sfx.Open);
    }

    public void Close()
    {
        if (!gameObject.activeSelf) return;

        SoundClips.Play(Sfx.Close);
        _box.DOKill();
        gameObject.SetActive(false);
        ClosedFrame = Time.frameCount;
        if (PlayerBehave._playerState == PlayerBehave.PlayerState.INEVENT) PlayerBehave._playerState = PlayerBehave.PlayerState.IDLE;
    }

    private void Fill()
    {
        for (int i = 0; i < _foes.Length; i++)
        {
            EnemyKind kind = EnemyKinds.All[i];
            bool met = Profile.Data.foeSeen[i];
            _foeIcons[i].sprite = met ? EnemyArt.Face(kind) : EnemyArt.Unknown;
            _foeIcons[i].color = met ? EnemyArt.Tint(kind) : Color.white;
        }
        _tabTexts[PageFoes].text = $"적 {Profile.FoesMet}/{EnemyKinds.Count}";

        int found = 0;
        for (int i = 0; i < _items.Length; i++)
        {
            int slot = i / Gear.TierCount, tier = i % Gear.TierCount + 1;
            int have = 0;
            GearInfo shown = null;
            foreach (GearInfo info in Gear.All(slot, tier))
            {
                if (!Profile.HasFound(info.id)) continue;
                have++;
                if (shown == null) shown = info;
            }
            found += have;
            _itemIcons[i].sprite = shown != null ? GearArt.Icon(shown.shape) : EnemyArt.Unknown;
            _itemIcons[i].color = shown != null ? Gear.Tint(Gear.Code(shown.id, 0)) : Color.white;
            _itemCounts[i].text = $"{have}/{Gear.All(slot, tier).Count}";
        }
        _tabTexts[PageItems].text = $"아이템 {found}/{Gear.Count}";
    }

    private void ShowPage(int page)
    {
        _page = page;
        for (int i = 0; i < _pages.Length; i++)
        {
            _pages[i].SetActive(i == page);
            _tabs[i].Picked = i == page;
        }
        _selected = -1;
        Select(0);
    }
    #endregion

    #region 고르기
    private void Select(int index)
    {
        if (index == _selected) return;

        InkButton[] cells = _page == PageFoes ? _foes : _items;
        for (int i = 0; i < cells.Length; i++) cells[i].Picked = i == index;
        _selected = index;
        if (_page == PageFoes) DescribeFoe(index);
        else DescribeItems(index);
    }

    private void DescribeFoe(int index)
    {
        EnemyKind kind = EnemyKinds.All[index];
        bool met = Profile.Data.foeSeen[index];
        string place = kind.boss ? $"지하 {kind.floor}층의 보스" : kind.weight == 0 ? $"지하 {kind.floor}층부터, 상자 속" : $"지하 {kind.floor}층부터";

        RectTransform cell = (RectTransform)_foes[index].transform;
        float edge = UiKit.Dot * 2f;
        UiKit.PlaceTopLeft(_cursor.rectTransform, cell.anchoredPosition.x - edge, -cell.anchoredPosition.y - edge, cell.sizeDelta.x + edge * 2f, cell.sizeDelta.y + edge * 2f);
        _name.text = met ? kind.name : "???";
        _detail.text = met ? $"{kind.hint}\n{place}     잡은 수 {Profile.Data.foeKills[index]}" : $"아직 만나지 못했다.\n{place}";
    }

    private void DescribeItems(int index)
    {
        int slot = index / Gear.TierCount, tier = index % Gear.TierCount + 1, have = 0;
        StringBuilder names = new StringBuilder();
        foreach (GearInfo info in Gear.All(slot, tier))
        {
            if (!Profile.HasFound(info.id)) continue;
            if (have++ > 0) names.Append(", ");
            names.Append("<nobr>").Append(info.name).Append("</nobr>");       // 이름이 줄 끝에서 쪼개지지 않게
        }
        _name.text = $"{Gear.TierName(tier)} {Gear.SlotName(slot)}  {have}/{Gear.All(slot, tier).Count}";
        _detail.text = have > 0 ? names.ToString() : "아직 하나도 줍지 못했다.";
    }

    private void Update()
    {
        if (PauseMenu.IsOpen) return;
        if (Time.unscaledTime - _openedAt < 0.15f) return;     // 창을 연 E 가 그대로 창을 닫지 않게

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            GameInput.MarkEscapeUsed();
            Close();
            return;
        }
        if (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Tab) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space))
        {
            Close();
            return;
        }

        for (int page = 0; page < _pages.Length; page++)
        {
            if (page == _page || (!Input.GetKeyDown(KeyCode.Alpha1 + page) && !Input.GetKeyDown(KeyCode.Keypad1 + page))) continue;
            SoundClips.Play(Sfx.Click);
            ShowPage(page);
            return;
        }

        int columns = _page == PageFoes ? FoeColumns : Gear.TierCount, count = _page == PageFoes ? _foes.Length : _items.Length, to = _selected;
        if (Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.LeftArrow)) to--;
        else if (Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.RightArrow)) to++;
        else if (Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow)) to -= columns;
        else if (Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.DownArrow)) to = Mathf.Min(to + columns, to / columns == (count - 1) / columns ? to : count - 1);
        else return;

        if (to < 0 || to >= count || to == _selected) return;
        Select(to);
        SoundClips.Play(Sfx.Hover);
    }
    #endregion
}
