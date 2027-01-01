using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 새 판을 시작할 때 뜨는 캐릭터 선택 화면 ("> SELECT CHARACTER"). 옛날 터미널처럼 검은 바탕에 글자만 있다.
/// 왼쪽은 캐릭터 7명의 목록(잠긴 캐릭터는 해금 조건과 진행), 오른쪽은 고른 캐릭터의 능력치·특성·전용 커맨드와 숙련.
/// 고르기: W/S·방향키, 결정: E·Enter·Space, 마우스는 줄을 눌러 고르고 "시작" 을 누른다.
/// 씬에는 없고 StateUI 가 실행 중에 만든다. 집이 깔린 뒤 <see cref="Setting"/> 이 열고, 닫힐 때까지 기다린다.
/// 이어하기로 들어온 판에서는 뜨지 않는다 (캐릭터는 판이 끝날 때까지 바뀌지 않는다).
/// </summary>
public class CharacterSelect : MonoBehaviour
{
    public static CharacterSelect Instance { get; private set; }

    private const float ListLeft = 90f;
    private const float ListTop = 212f;
    private const float ListWidth = 700f;
    private const float RowHeight = 84f;
    private const float RowGap = 8f;
    private const float DetailLeft = 830f;
    private const float DetailWidth = 1000f;
    private const float DetailHeight = Characters.Count * (RowHeight + RowGap) - RowGap;

    private static readonly Color Gold = new Color(1f, 0.82f, 0.32f, 1f);
    private static readonly Color Border = new Color(0.8f, 0.8f, 0.85f, 1f);
    private static readonly Color Dim = new Color(0.45f, 0.45f, 0.5f, 1f);
    private static readonly Color Grey = new Color(0.6f, 0.6f, 0.64f, 1f);
    private static readonly Color Pale = new Color(0.78f, 0.78f, 0.82f, 1f);
    private static readonly Color RowFill = new Color(0.07f, 0.07f, 0.09f, 1f);
    private static readonly Color Locked = new Color(1f, 0.45f, 0.4f, 1f);

    private TextMeshProUGUI _title;
    private TextMeshProUGUI _count;
    private TextMeshProUGUI _hint;

    private readonly Image[] _rowBorders = new Image[Characters.Count];
    private readonly Image[] _rowFills = new Image[Characters.Count];
    private readonly Image[] _rowFaces = new Image[Characters.Count];
    private readonly TextMeshProUGUI[] _rowNames = new TextMeshProUGUI[Characters.Count];
    private readonly TextMeshProUGUI[] _rowNotes = new TextMeshProUGUI[Characters.Count];
    private readonly TextMeshProUGUI[] _rowMarks = new TextMeshProUGUI[Characters.Count];

    private RectTransform _detail;
    private Image _faceBorder;
    private Image _face;
    private TextMeshProUGUI _name;
    private TextMeshProUGUI _subtitle;
    private TextMeshProUGUI _status;
    private Image _progressBack;
    private Image _progressFill;
    private TextMeshProUGUI _body;
    private readonly TextMeshProUGUI[] _commandNames = new TextMeshProUGUI[GameBalance.CommandCount];
    private readonly TextMeshProUGUI[] _commandCosts = new TextMeshProUGUI[GameBalance.CommandCount];
    private readonly TextMeshProUGUI[] _commandStates = new TextMeshProUGUI[GameBalance.CommandCount];
    private readonly TextMeshProUGUI[] _commandNotes = new TextMeshProUGUI[GameBalance.CommandCount];
    private Image _startBorder;
    private TextMeshProUGUI _startText;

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

    public static CharacterSelect Create(Transform canvas)
    {
        // 화면 전체를 검게 덮는다 (뒤의 버튼이 눌리지 않게 클릭도 막는다)
        Image back = UiKit.NewImage("CharacterSelect", canvas, new Color(0.01f, 0.01f, 0.02f, 0.98f));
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

        _title = UiKit.NewText("Title", root, "> SELECT CHARACTER", 56f, Color.white);
        UiKit.PlaceTopLeft(_title.rectTransform, ListLeft, 106f, 1100f, 70f);

        _count = UiKit.NewText("Count", root, "", 28f, Pale, TextAlignmentOptions.Right);
        UiKit.PlaceTopLeft(_count.rectTransform, DetailLeft + DetailWidth - 500f, 128f, 500f, 40f);

        Image line = UiKit.NewImage("Line", root, new Color(1f, 1f, 1f, 0.25f));
        UiKit.PlaceTopLeft(line.rectTransform, ListLeft, 188f, DetailLeft + DetailWidth - ListLeft, 3f);

        for (int i = 0; i < Characters.Count; i++) BuildRow(root, i);
        BuildDetail(root);

        _hint = UiKit.NewText("Hint", root, "", 27f, Color.white);
        _hint.richText = true;
        UiKit.PlaceTopLeft(_hint.rectTransform, ListLeft + 20f, ListTop + DetailHeight + 24f, 1100f, 40f);

        // 시작 버튼 (마우스로 고르는 사람을 위해)
        RectTransform startInside;
        _startBorder = UiKit.NewBox("Start", root, Gold, RowFill, 3f, out startInside);
        _startBorder.raycastTarget = true;
        UiKit.PlaceTopLeft(_startBorder.rectTransform, DetailLeft + DetailWidth - 330f, ListTop + DetailHeight + 16f, 330f, 58f);
        Button start = _startBorder.gameObject.AddComponent<Button>();
        start.transition = Selectable.Transition.None;
        NoNavigation(start);
        start.onClick.AddListener(Confirm);
        UiJuice.Attach(start);

        _startText = UiKit.NewText("Text", startInside, "", 26f, Color.white, TextAlignmentOptions.Center);
        UiKit.Stretch(_startText.rectTransform);
    }

    private void BuildRow(RectTransform root, int index)
    {
        RectTransform inside;
        Image border = UiKit.NewBox("Row" + index, root, Dim, RowFill, 3f, out inside);
        border.raycastTarget = true;
        UiKit.PlaceTopLeft(border.rectTransform, ListLeft, ListTop + index * (RowHeight + RowGap), ListWidth, RowHeight);

        Button button = border.gameObject.AddComponent<Button>();
        button.transition = Selectable.Transition.None;
        NoNavigation(button);
        button.onClick.AddListener(() => Click(index));
        UiJuice.Attach(button);

        Image face = UiKit.NewImage("Face", inside, Color.white);
        UiKit.PlaceTopLeft(face.rectTransform, 10f, 7f, 64f, 64f);

        _rowNames[index] = UiKit.NewText("Name", inside, "", 32f, Color.white);
        UiKit.PlaceTopLeft(_rowNames[index].rectTransform, 92f, 5f, 420f, 40f);

        _rowNotes[index] = UiKit.NewText("Note", inside, "", 21f, Pale);
        UiKit.PlaceTopLeft(_rowNotes[index].rectTransform, 92f, 44f, 590f, 30f);

        _rowMarks[index] = UiKit.NewText("Mark", inside, "", 22f, Gold, TextAlignmentOptions.Right);
        UiKit.PlaceTopLeft(_rowMarks[index].rectTransform, ListWidth - 6f - 176f, 10f, 160f, 30f);

        _rowBorders[index] = border;
        _rowFills[index] = inside.GetComponent<Image>();
        _rowFaces[index] = face;
    }

    private void BuildDetail(RectTransform root)
    {
        RectTransform inside;
        Image frame = UiKit.NewBox("Detail", root, Border, new Color(0.03f, 0.03f, 0.05f, 1f), 3f, out inside);
        UiKit.PlaceTopLeft(frame.rectTransform, DetailLeft, ListTop, DetailWidth, DetailHeight);
        _detail = frame.rectTransform;

        RectTransform faceInside;
        _faceBorder = UiKit.NewBox("Face", inside, Border, Color.black, 4f, out faceInside);
        UiKit.PlaceTopLeft(_faceBorder.rectTransform, 30f, 28f, 208f, 208f);
        _face = UiKit.NewImage("Image", faceInside, Color.white);
        UiKit.Stretch(_face.rectTransform);

        _name = UiKit.NewText("Name", inside, "", 54f, Color.white);
        UiKit.PlaceTopLeft(_name.rectTransform, 270f, 24f, 690f, 66f);

        _subtitle = UiKit.NewText("Subtitle", inside, "", 27f, Pale);
        UiKit.PlaceTopLeft(_subtitle.rectTransform, 272f, 94f, 690f, 36f);

        _status = UiKit.NewText("Status", inside, "", 24f, Pale);
        _status.richText = true;
        UiKit.PlaceTopLeft(_status.rectTransform, 272f, 150f, 690f, 34f);

        _progressBack = UiKit.NewImage("ProgressBack", inside, new Color(1f, 1f, 1f, 0.14f));
        UiKit.PlaceTopLeft(_progressBack.rectTransform, 272f, 196f, 480f, 14f);
        _progressFill = UiKit.NewImage("ProgressFill", _progressBack.transform, Locked);
        _progressFill.rectTransform.anchorMin = Vector2.zero;
        _progressFill.rectTransform.anchorMax = new Vector2(0f, 1f);
        _progressFill.rectTransform.pivot = new Vector2(0f, 0.5f);
        _progressFill.rectTransform.offsetMin = Vector2.zero;
        _progressFill.rectTransform.offsetMax = Vector2.zero;

        Image line = UiKit.NewImage("Line", inside, new Color(1f, 1f, 1f, 0.2f));
        UiKit.PlaceTopLeft(line.rectTransform, 30f, 256f, DetailWidth - 66f, 2f);

        // 시작할 때의 능력치, 맹그와의 차이, 특성
        _body = UiKit.NewText("Body", inside, "", 29f, Color.white, TextAlignmentOptions.TopLeft);
        _body.richText = true;
        _body.lineSpacing = 34f;
        UiKit.PlaceTopLeft(_body.rectTransform, 34f, 274f, DetailWidth - 74f, 140f);

        Image line2 = UiKit.NewImage("Line2", inside, new Color(1f, 1f, 1f, 0.2f));
        UiKit.PlaceTopLeft(line2.rectTransform, 30f, 420f, DetailWidth - 66f, 2f);

        // 전용 커맨드: 이름·콤보·습득 한 줄, 하는 일 한 줄
        TextMeshProUGUI label = UiKit.NewText("CommandLabel", inside, "전용 커맨드   <size=84%>콤보를 써서 쓴다. 이 캐릭터로 적을 잡으면 열린다</size>", 24f, Grey);
        label.richText = true;
        UiKit.PlaceTopLeft(label.rectTransform, 34f, 430f, DetailWidth - 74f, 32f);

        for (int slot = 0; slot < GameBalance.CommandCount; slot++)
        {
            float top = 470f + slot * 78f;
            _commandNames[slot] = UiKit.NewText("CommandName" + slot, inside, "", 31f, Color.white);
            UiKit.PlaceTopLeft(_commandNames[slot].rectTransform, 34f, top, 330f, 40f);
            _commandCosts[slot] = UiKit.NewText("CommandCost" + slot, inside, "", 26f, Gold);
            UiKit.PlaceTopLeft(_commandCosts[slot].rectTransform, 370f, top, 200f, 40f);
            _commandStates[slot] = UiKit.NewText("CommandState" + slot, inside, "", 26f, Color.white);
            UiKit.PlaceTopLeft(_commandStates[slot].rectTransform, 560f, top, 320f, 40f);
            _commandNotes[slot] = UiKit.NewText("CommandNote" + slot, inside, "", 26f, Pale);
            UiKit.PlaceTopLeft(_commandNotes[slot].rectTransform, 34f, top + 38f, DetailWidth - 74f, 34f);
        }
    }

    private static void NoNavigation(Button button)
    {
        Navigation navigation = button.navigation;
        navigation.mode = Navigation.Mode.None;
        button.navigation = navigation;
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
        RefreshRows();
        Show(_selected);

        _detail.DOKill();
        _detail.localScale = Vector3.one * 0.94f;
        _detail.DOScale(1f, 0.2f).SetEase(Ease.OutBack).SetUpdate(true).SetLink(gameObject);
    }

    private void Update()
    {
        // 제목 끝의 깜빡이는 밑줄
        _title.text = Mathf.FloorToInt(Time.unscaledTime * 2f) % 2 == 0 ? "> SELECT CHARACTER_" : "> SELECT CHARACTER";

        if (PauseMenu.IsOpen) return;
        if (Time.unscaledTime - _openedAt < 0.15f) return;

        if (Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow)) Move(-1);
        else if (Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.DownArrow)) Move(1);
        else if (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space)) Confirm();
    }

    private void Move(int step)
    {
        Select((_selected + step + Characters.Count) % Characters.Count);
    }

    // 줄을 눌렀다: 고른다. 이미 골라 둔 줄을 다시 누르면 그 캐릭터로 시작한다
    private void Click(int index)
    {
        if (index == _selected) Confirm();
        else Select(index);
    }

    /// <summary>index 번 캐릭터를 가리킨다.</summary>
    public void Select(int index)
    {
        if (!Characters.IsValid(index)) return;

        _selected = index;
        Show(index);
        if (SoundClips.instance != null) SoundClips.instance.HoverSound();
    }

    /// <summary>가리키고 있는 캐릭터로 시작한다. 잠긴 캐릭터면 흔들리기만 한다.</summary>
    public void Confirm()
    {
        if (!IsOpen) return;

        if (!Profile.IsUnlocked(_selected))
        {
            _detail.DOKill(true);
            _detail.DOShakeAnchorPos(0.25f, new Vector2(14f, 0f), 30, 0f).SetUpdate(true).SetLink(gameObject);
            _hint.text = $"<color=#{ColorUtility.ToHtmlStringRGB(Locked)}>아직 잠겨 있습니다</color>  ·  {Characters.UnlockText(_selected)}";
            if (SoundClips.instance != null) SoundClips.instance.PlayEffect(6, 0.5f, 1.3f);
            return;
        }

        GameManager.SetCharacter(_selected);
        if (SoundClips.instance != null) SoundClips.instance.EffectSound(1);
        gameObject.SetActive(false);
    }
    #endregion

    #region 내용 채우기
    private void RefreshRows()
    {
        _count.text = $"해금 {Profile.UnlockedCount}/{Characters.Count}";

        for (int i = 0; i < Characters.Count; i++)
        {
            bool unlocked = Profile.IsUnlocked(i);
            _rowFaces[i].sprite = unlocked ? PixelArt.Face(i) : PixelArt.LockedFace;
            _rowNames[i].text = Characters.Name(i);

            if (unlocked)
            {
                _rowNotes[i].text = Characters.Title(i);
            }
            else
            {
                int now, target;
                Profile.Progress(i, out now, out target);
                _rowNotes[i].text = target > 1 ? $"{Characters.UnlockText(i)} ({now:N0}/{target:N0})" : Characters.UnlockText(i);
            }
        }
    }

    private void Show(int index)
    {
        bool unlocked = Profile.IsUnlocked(index);
        Color mine = Characters.Color(index);
        string tint = "#" + ColorUtility.ToHtmlStringRGB(mine);

        // 풀린 뒤 처음 본 캐릭터의 "NEW" 는 한 번 보면 사라진다
        bool fresh = Profile.IsFresh(index);

        for (int i = 0; i < Characters.Count; i++)
        {
            bool picked = i == index;
            bool open = Profile.IsUnlocked(i);
            _rowBorders[i].color = picked ? (open ? Characters.Color(i) : Locked) : Dim;
            _rowFills[i].color = picked ? Color.Lerp(RowFill, open ? Characters.Color(i) : Locked, 0.14f) : RowFill;
            _rowNames[i].color = open ? (picked ? Color.white : Pale) : Dim;
            _rowNames[i].text = (picked ? "> " : "") + Characters.Name(i);
            _rowNotes[i].color = open ? Pale : Dim;

            if (!open) { _rowMarks[i].text = "잠김"; _rowMarks[i].color = Dim; }
            else if (Profile.IsFresh(i)) { _rowMarks[i].text = "NEW"; _rowMarks[i].color = Gold; }
            else { _rowMarks[i].text = ""; }
        }
        if (fresh) Profile.MarkSeen(index);

        // 오른쪽: 얼굴, 이름, 해금 상태
        _face.sprite = PixelArt.Face(index);
        _face.color = unlocked ? Color.white : new Color(0.35f, 0.35f, 0.38f, 1f);
        _faceBorder.color = unlocked ? mine : Dim;
        _name.text = Characters.Name(index);
        _name.color = unlocked ? mine : Pale;
        _subtitle.text = Characters.Title(index);

        int kills = Profile.Kills(index);
        if (unlocked)
        {
            _status.text = $"숙련  <color=#FFFFFF>적 {kills:N0}마리 처치</color>";
            _progressBack.enabled = false;
            _progressFill.enabled = false;
        }
        else
        {
            int now, target;
            Profile.Progress(index, out now, out target);
            string progress = target > 1 ? $"  ({now:N0}/{target:N0})" : "";
            _status.text = $"<color=#{ColorUtility.ToHtmlStringRGB(Locked)}>잠김</color>  {Characters.UnlockText(index)}{progress}";
            _progressBack.enabled = true;
            _progressFill.enabled = true;
            _progressFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(now / (float)Mathf.Max(1, target)), 1f);
        }

        // 아래: 시작할 때의 능력치, 맹그와의 차이, 특성
        PlayerDataSO start = GameManager.instance != null ? GameManager.instance.playerData : null;
        string stats = "";
        if (start != null)
        {
            int health = Mathf.Max(1, Mathf.RoundToInt(start.playerHealth * GameBalance.CharHealth(index)));
            int attack = Mathf.Max(1, Mathf.RoundToInt(start.playerAttack * GameBalance.CharAttack(index)));
            int defence = Mathf.Max(0, start.playerDefence + GameBalance.CharDefence(index));
            int moneyValue = start.moneyValue + GameBalance.CharMoneyValue(index);
            stats = $"체력 <color=#FFFFFF>{health}</color>   공격 <color=#FFFFFF>{attack}</color>   방어 <color=#FFFFFF>{defence}</color>   돈가치 <color=#FFFFFF>{moneyValue}</color>";
        }

        const string Label = "<color=#9A9AA2>";
        _body.text =
            $"{Label}시작</color><pos=14%>{Label}{stats}</color>\n" +
            $"{Label}능력치</color><pos=14%><color={tint}>{Characters.StatText(index)}</color>\n" +
            $"{Label}특성</color><pos=14%>{Characters.TraitText(index)}";

        // 전용 커맨드
        for (int slot = 0; slot < GameBalance.CommandCount; slot++)
        {
            int need = GameBalance.CommandKills(slot);
            bool learned = kills >= need;
            _commandNames[slot].text = Characters.CommandName(index, slot);
            _commandNames[slot].color = learned ? mine : Color.white;
            _commandCosts[slot].text = "콤보 " + GameBalance.CommandCost(index, slot);
            _commandStates[slot].text = learned ? "습득" : $"적 {kills}/{need}마리";
            _commandStates[slot].color = learned ? mine : Grey;
            _commandNotes[slot].text = Characters.CommandText(index, slot);
        }

        _hint.text = "W·S 고르기    E 시작";
        _startText.text = unlocked ? "이 캐릭터로 시작  [E]" : "잠김";
        _startText.color = unlocked ? Color.white : Dim;
        _startBorder.color = unlocked ? Gold : Dim;
    }
    #endregion
}
