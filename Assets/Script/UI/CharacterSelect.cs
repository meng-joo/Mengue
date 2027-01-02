using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 새 판을 시작할 때 뜨는 캐릭터 선택 화면 ("> SELECT CHARACTER"). 가운데에 카드 한 장이 있고 좌우의 화살표로 넘긴다.
/// 카드에는 얼굴·이름·한 줄 설명(<see cref="Characters.Title"/>)·시작 능력치·특성·전용 커맨드의 숙련이 있다.
/// 잠긴 캐릭터는 특성 자리에 해금 조건과 진행이 나온다. 카드 아래의 점은 몇 번째인지 보여 주고, 눌러서 바로 갈 수도 있다.
/// 고르기: A/D·좌우 (W/S·위아래도 된다), 결정: E·Enter·Space 나 Play, Back 은 게임 창의 시작 메뉴로.
/// 씬에는 없고 StateUI 가 실행 중에 만든다. 로딩창 뒤에서 <see cref="Setting"/> 이 열고, 닫힐 때까지 기다린다.
/// 떠 있는 동안 게임은 아직 시작되지 않았다 (집도 음악도 없고, 게임의 시간도 멈춰 있다). 그래서 이 화면의 움직임은 실제 시간으로 한다.
/// 이어하기로 들어온 판에서는 뜨지 않는다 (캐릭터는 판이 끝날 때까지 바뀌지 않는다).
/// </summary>
public class CharacterSelect : MonoBehaviour
{
    public static CharacterSelect Instance { get; private set; }

    private const float CardWidth = 614f;
    private const float CardHeight = 594f;
    private const float CardTop = 283f;
    /// <summary>창으로 볼 때 잘려 나가는 2022년 제목 줄의 높이. 테두리를 그 아래에 그린다.</summary>
    private const float TitleBar = 71f;

    private static readonly Color Gold = new Color(1f, 0.82f, 0.32f, 1f);
    private static readonly Color Border = new Color(0.8f, 0.8f, 0.85f, 1f);
    private static readonly Color Dim = new Color(0.3f, 0.3f, 0.34f, 1f);
    private static readonly Color Grey = new Color(0.55f, 0.55f, 0.6f, 1f);
    private static readonly Color Pale = new Color(0.78f, 0.78f, 0.82f, 1f);
    private static readonly Color Locked = new Color(1f, 0.45f, 0.4f, 1f);

    private TextMeshProUGUI _count;
    private RectTransform _card;
    private Image _cardBorder;
    private Image _face;
    private TextMeshProUGUI _new;
    private TextMeshProUGUI _name;
    private TextMeshProUGUI _subtitle;
    private readonly TextMeshProUGUI[] _stats = new TextMeshProUGUI[5];
    private Image _traitBorder;
    private Image _traitFill;
    private Image _traitStar;
    private TextMeshProUGUI _trait;
    private TextMeshProUGUI _commands;
    private readonly Image[] _dots = new Image[Characters.Count];
    private Image _playBorder;
    private Image _playInner;
    private TextMeshProUGUI _playText;

    private int _selected;
    private float _openedAt;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Instance = null;
    }

    public bool IsOpen
    {
        get { return gameObject.activeSelf; }
    }

    /// <summary>캐릭터를 고르는 중인지. 게임은 고른 뒤에 시작된다.</summary>
    public static bool IsPicking
    {
        get { return Instance != null && Instance.IsOpen; }
    }

    public static CharacterSelect Create(Transform canvas)
    {
        // 화면 전체를 검게 덮는다 (뒤의 버튼이 눌리지 않게 클릭도 막는다)
        Image back = UiKit.NewImage("CharacterSelect", canvas, Color.black);
        UiKit.Stretch(back.rectTransform);
        back.raycastTarget = true;

        CharacterSelect select = back.gameObject.AddComponent<CharacterSelect>();
        select.Build();
        back.gameObject.SetActive(false);
        Instance = select;
        return select;
    }

    #region 화면 만들기
    private void Build()
    {
        // 1920x1080 을 기준으로 놓고, 화면의 가운데에 맞춘다 (화면 비율이 달라도 한가운데에 온다)
        RectTransform root = UiKit.NewRect("Root", transform);
        root.anchorMin = root.anchorMax = root.pivot = new Vector2(0.5f, 0.5f);
        root.sizeDelta = new Vector2(1920f, 1080f);

        BuildFrame(root);

        TextMeshProUGUI title = UiKit.NewText("Title", root, "> SELECT CHARACTER", 46f, Color.white, TextAlignmentOptions.Center);
        Place(title.rectTransform, 0f, 146f, 1000f, 60f);
        _count = UiKit.NewText("Count", root, "", 24f, Grey, TextAlignmentOptions.Center);
        Place(_count.rectTransform, 0f, 208f, 600f, 34f);

        BuildCard(root);

        NewButton("Prev", root, "<", 54f, -422f, 536f, 110f, 110f, Border, () => Move(-1));
        NewButton("Next", root, ">", 54f, 422f, 536f, 110f, 110f, Border, () => Move(1));

        for (int i = 0; i < Characters.Count; i++)
        {
            int index = i;
            // 점은 작아서 누르는 자리를 넉넉하게 잡는다
            Image hit = UiKit.NewImage("Dot" + i, root, new Color(0f, 0f, 0f, 0f));
            hit.raycastTarget = true;
            Place(hit.rectTransform, (i - (Characters.Count - 1) * 0.5f) * 36f, 892f, 36f, 36f);
            AddClick(hit, () => Select(index));
            _dots[i] = UiKit.NewImage("Dot", hit.transform, Dim);
            _dots[i].rectTransform.sizeDelta = new Vector2(21f, 21f);
        }

        NewButton("Back", root, "Back", 32f, -179f, 934f, 298f, 80f, Border, Back);
        _playBorder = NewButton("Play", root, "Play", 32f, 179f, 934f, 316f, 84f, Gold, Confirm);
        _playText = _playBorder.GetComponentInChildren<TextMeshProUGUI>();
        // Play 는 테두리가 두 겹이다
        RectTransform inner;
        _playInner = UiKit.NewFrame("Inner", _playText.transform.parent, UiArt.Instance.frame, Gold, out inner);
        UiKit.Stretch(_playInner.rectTransform, 0f);
        _playText.transform.SetAsLastSibling();
    }

    // 화면 둘레의 흰 선과 네 귀퉁이의 꺾인 조각
    private static void BuildFrame(RectTransform root)
    {
        const float Left = 12f, Top = TitleBar + 12f, Width = 1920f - 24f, Height = 1080f - TitleBar - 24f, Thick = 9f, Corner = 21f;
        NewBar(root, Left + Corner + 10f, Top + 6f, Width - (Corner + 10f) * 2f, Thick);
        NewBar(root, Left + Corner + 10f, Top + Height - 6f - Thick, Width - (Corner + 10f) * 2f, Thick);
        NewBar(root, Left + 6f, Top + Corner + 10f, Thick, Height - (Corner + 10f) * 2f);
        NewBar(root, Left + Width - 6f - Thick, Top + Corner + 10f, Thick, Height - (Corner + 10f) * 2f);
        for (int i = 0; i < 4; i++)
        {
            bool right = i % 2 == 1, low = i >= 2;
            float x = right ? Left + Width - Corner : Left, y = low ? Top + Height - Corner : Top;
            NewBar(root, x, low ? y : y + Corner - Thick, Corner, Thick);
            NewBar(root, right ? x : x + Corner - Thick, y, Thick, Corner);
        }
    }

    private static void NewBar(RectTransform root, float x, float y, float width, float height)
    {
        Image bar = UiKit.NewImage("Frame", root, Border);
        UiKit.PlaceTopLeft(bar.rectTransform, x, y, width, height);
    }

    private void BuildCard(RectTransform root)
    {
        RectTransform inside;
        _cardBorder = UiKit.NewBox("Card", root, Gold, Color.black, UiKit.Dot, out inside);
        _card = _cardBorder.rectTransform;
        Place(_card, 0f, CardTop, CardWidth, CardHeight);
        // 흔들고 부풀릴 때 가운데를 기준으로
        _card.pivot = new Vector2(0.5f, 0.5f);
        _card.anchoredPosition = new Vector2(0f, -(CardTop + CardHeight * 0.5f));

        _face = UiKit.NewImage("Face", inside, Color.white);
        Place(_face.rectTransform, 0f, 44f, 144f, 144f);
        _new = UiKit.NewText("New", inside, "NEW", 26f, Gold, TextAlignmentOptions.Center);
        Place(_new.rectTransform, 130f, 44f, 90f, 34f);

        _name = UiKit.NewText("Name", inside, "", 56f, Color.white, TextAlignmentOptions.Center);
        Place(_name.rectTransform, 0f, 200f, CardWidth - 40f, 70f);

        _subtitle = UiKit.NewText("Subtitle", inside, "", 24f, Pale, TextAlignmentOptions.Center);
        Fit(_subtitle, 16f);
        Place(_subtitle.rectTransform, 0f, 274f, CardWidth - 40f, 34f);

        string[] labels = { "공격", "방어", "체력", "이속", "시작 돈" };
        float[] at = { -210f, -130f, -44f, 42f, 168f };
        float[] widths = { 76f, 76f, 90f, 76f, 160f };
        for (int i = 0; i < labels.Length; i++)
        {
            TextMeshProUGUI label = UiKit.NewText("Label" + i, inside, labels[i], 20f, Grey, TextAlignmentOptions.Center);
            Place(label.rectTransform, at[i], 324f, widths[i], 28f);
            _stats[i] = UiKit.NewText("Stat" + i, inside, "", 40f, Color.white, TextAlignmentOptions.Center);
            Place(_stats[i].rectTransform, at[i], 352f, widths[i], 48f);
        }

        // 특성 (잠긴 캐릭터는 해금 조건)
        RectTransform traitInside;
        _traitBorder = UiKit.NewBox("Trait", inside, Gold, Color.black, UiKit.Dot, out traitInside);
        _traitFill = traitInside.GetComponent<Image>();
        Place(_traitBorder.rectTransform, 0f, 418f, CardWidth - 36f, 62f);
        _traitStar = UiKit.NewImage("Star", traitInside, Color.white, PixelArt.Star);
        UiKit.PlaceTopLeft(_traitStar.rectTransform, 14f, 18f, 21f, 21f);
        _trait = UiKit.NewText("Text", traitInside, "", 23f, Color.white, TextAlignmentOptions.Center);
        Fit(_trait, 15f);
        UiKit.Stretch(_trait.rectTransform);
        _trait.margin = new Vector4(42f, 0f, 42f, 0f);

        _commands = UiKit.NewText("Commands", inside, "", 22f, Pale, TextAlignmentOptions.Center);
        _commands.richText = true;
        Fit(_commands, 15f);
        Place(_commands.rectTransform, 0f, 502f, CardWidth - 40f, 36f);
    }

    // 긴 글은 칸에 맞게 줄인다
    private static void Fit(TextMeshProUGUI text, float smallest)
    {
        text.fontSizeMax = text.fontSize;
        text.fontSizeMin = smallest;
        text.enableAutoSizing = true;
    }

    // 부모의 위쪽 가운데에서 (x, y) 만큼 떨어진 곳에 가로 가운데를 맞춘다
    private static void Place(RectTransform rect, float x, float y, float width, float height)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = new Vector2(x, -y);
        rect.sizeDelta = new Vector2(width, height);
    }

    private static Image NewButton(string objectName, RectTransform root, string label, float size, float x, float y, float width, float height, Color color, UnityEngine.Events.UnityAction action)
    {
        RectTransform inside;
        Image border = UiKit.NewFrame(objectName, root, UiArt.Instance.frame, color, out inside);
        border.raycastTarget = true;
        Place(border.rectTransform, x, y, width, height);
        AddClick(border, action);
        TextMeshProUGUI text = UiKit.NewText("Text", inside, label, size, color, TextAlignmentOptions.Center);
        UiKit.Stretch(text.rectTransform);
        return border;
    }

    private static void AddClick(Image target, UnityEngine.Events.UnityAction action)
    {
        Button button = target.gameObject.AddComponent<Button>();
        button.transition = Selectable.Transition.None;
        Navigation navigation = button.navigation;
        navigation.mode = Navigation.Mode.None;
        button.navigation = navigation;
        button.onClick.AddListener(action);
        UiJuice.Attach(button);
    }
    #endregion

    #region 열고 닫기
    /// <summary>화면을 연다. 마지막으로 고른 캐릭터에서 시작한다. 닫히면 <see cref="IsOpen"/> 이 false 가 된다.</summary>
    public void Open()
    {
        if (IsOpen) return;

        _openedAt = Time.unscaledTime;
        _selected = Profile.Data.lastCharacter;

        transform.SetAsLastSibling();
        gameObject.SetActive(true);
        Show(_selected);
        Pop(0.94f);
    }

    private void OnEnable()
    {
        BattleSpeed.Refresh();
    }

    private void OnDisable()
    {
        BattleSpeed.Refresh();
    }

    private void Pop(float from)
    {
        _card.DOKill(true);
        _card.localScale = Vector3.one * from;
        _card.DOScale(1f, 0.16f).SetEase(Ease.OutBack).SetUpdate(true).SetLink(gameObject);
    }

    private void Update()
    {
        if (PauseMenu.IsOpen) return;
        if (Time.unscaledTime - _openedAt < 0.15f) return;

        if (Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow)) Move(-1);
        else if (Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.DownArrow)) Move(1);
        else if (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space)) Confirm();
    }

    private void Move(int step)
    {
        Select((_selected + step + Characters.Count) % Characters.Count);
    }

    /// <summary>index 번 캐릭터의 카드를 보여 준다.</summary>
    public void Select(int index)
    {
        if (!Characters.IsValid(index)) return;

        _selected = index;
        Show(index);
        Pop(0.97f);
        SoundClips.Play(Sfx.Card);
    }

    /// <summary>가리키고 있는 캐릭터로 시작한다. 잠긴 캐릭터면 흔들리기만 한다.</summary>
    public void Confirm()
    {
        if (!IsOpen || RetroDesktop.IsLoading) return;

        if (!Profile.IsUnlocked(_selected))
        {
            _card.DOKill(true);
            _card.DOShakeAnchorPos(0.25f, new Vector2(14f, 0f), 30, 0f).SetUpdate(true).SetLink(gameObject);
            SoundClips.Play(Sfx.Denied);
            return;
        }

        GameManager.SetCharacter(_selected);
        // 선택 화면이 사라지기 전에 로딩창으로 덮는다. 걷히면 집이다
        if (RetroDesktop.Instance != null)
        {
            RetroDesktop.Instance.PlaySound(Sfx.Confirm);
            RetroDesktop.Instance.ShowLoading(_selected);
        }
        gameObject.SetActive(false);
    }

    private void Back()
    {
        if (RetroDesktop.Instance != null) RetroDesktop.Instance.BackToMenu();
    }
    #endregion

    #region 내용 채우기
    private void Show(int index)
    {
        bool unlocked = Profile.IsUnlocked(index);
        Color mine = Characters.Color(index);

        _count.text = $"모은 캐릭터 {Profile.UnlockedCount} / {Characters.Count}";

        // 풀린 뒤 처음 본 캐릭터의 "NEW" 는 한 번 보면 사라진다
        bool fresh = unlocked && Profile.IsFresh(index);
        _new.enabled = fresh;
        if (fresh) Profile.MarkSeen(index);

        for (int i = 0; i < Characters.Count; i++)
        {
            bool open = Profile.IsUnlocked(i);
            _dots[i].color = i == index ? (open ? Characters.Color(i) : Locked) : open ? Profile.IsFresh(i) ? Gold : Pale : Dim;
        }

        _cardBorder.color = unlocked ? mine : Dim;
        _face.sprite = PixelArt.Face(index);
        _face.color = unlocked ? Color.white : new Color(0.35f, 0.35f, 0.38f, 1f);
        _name.text = Characters.Name(index);
        _name.color = unlocked ? mine : Grey;
        _subtitle.text = Characters.Title(index);

        // 시작할 때의 능력치
        PlayerDataSO start = GameManager.instance != null ? GameManager.instance.playerData : null;
        if (start != null)
        {
            _stats[0].text = Mathf.Max(1, Mathf.RoundToInt(start.playerAttack * GameBalance.CharAttack(index))).ToString();
            _stats[1].text = Mathf.Max(0, start.playerDefence + GameBalance.CharDefence(index)).ToString();
            _stats[2].text = Mathf.Max(1, Mathf.RoundToInt(start.playerHealth * GameBalance.CharHealth(index))).ToString();
            _stats[3].text = Mathf.Max(1, start.playerSpeed + GameBalance.CharSpeed(index)).ToString();
            _stats[4].text = "$" + start.currentMoney.ToString("N0");
        }
        for (int i = 0; i < _stats.Length; i++) _stats[i].color = unlocked ? Color.white : Grey;

        Color accent = unlocked ? mine : Locked;
        _traitBorder.color = accent;
        _traitFill.color = Color.Lerp(Color.black, accent, 0.1f);
        _traitStar.enabled = unlocked;
        _trait.color = Color.Lerp(accent, Color.white, 0.35f);
        if (unlocked)
        {
            _trait.text = index == GameBalance.CharMeng ? "모든 것이 보통인 기본 캐릭터" : Characters.TraitText(index);
        }
        else
        {
            int now, target;
            Profile.Progress(index, out now, out target);
            _trait.text = "여는 방법 · " + Characters.UnlockText(index) + (target > 1 ? $" ({now:N0}/{target:N0})" : "");
        }

        // 필살기 (열린 것은 그 캐릭터의 색. 아직이면 그 캐릭터로 적을 몇 마리 잡았는지)
        string text = "필살기   ";
        for (int slot = 0; slot < GameBalance.CommandCount; slot++)
        {
            int kills = Profile.Kills(index), need = GameBalance.CommandKills(slot);
            if (slot > 0) text += "  ›  ";
            text += Characters.CommandName(index, slot);
            text += kills >= need ? $" <color=#{ColorUtility.ToHtmlStringRGB(mine)}>열림</color>" : $" (적 {kills}/{need})";
        }
        _commands.text = text;
        _commands.color = unlocked ? Pale : Grey;

        _playText.text = unlocked ? "Play" : "잠김";
        _playText.color = _playBorder.color = _playInner.color = unlocked ? Gold : Dim;
    }
    #endregion
}
