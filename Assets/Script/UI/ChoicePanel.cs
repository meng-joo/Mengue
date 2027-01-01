using System;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 화면 가운데에 뜨는 창: 제목, 글, 선택지(최대 3개). 이벤트 칸과 의뢰 게시판이 쓴다.
/// 열려 있는 동안 플레이어는 움직이지 못하고(PlayerState.INEVENT) 적도 멈춘다.
/// 고르기: W/S·방향키로 옮기고 E·Enter·Space 로 결정, 숫자 키 1~3, 마우스 클릭. Esc 는 맨 아래 선택지(지나치기·닫기).
/// 씬에는 없고 StateUI 가 실행 중에 만든다.
/// </summary>
public class ChoicePanel : MonoBehaviour
{
    public static ChoicePanel Instance { get; private set; }

    /// <summary>창이 닫힌 프레임. 창을 닫은 E 가 같은 프레임에 그 칸을 다시 쓰지 않게 한다.</summary>
    public static int ClosedFrame { get; private set; }

    private const int MaxChoices = 3;
    private const float Width = 860f;
    private const float Height = 500f;
    private const float RowHeight = 56f;
    private const float RowGap = 10f;
    private const float Pad = 34f;

    private static readonly Color Gold = new Color(1f, 0.82f, 0.32f, 1f);
    private static readonly Color Border = new Color(0.8f, 0.8f, 0.85f, 1f);
    private static readonly Color RowFill = new Color(0.09f, 0.09f, 0.12f, 1f);
    private static readonly Color RowPicked = new Color(0.2f, 0.17f, 0.08f, 1f);

    private RectTransform _box;
    private TextMeshProUGUI _title;
    private TextMeshProUGUI _body;
    private TextMeshProUGUI _hint;
    private readonly Button[] _rows = new Button[MaxChoices];
    private readonly Image[] _rowBorders = new Image[MaxChoices];
    private readonly Image[] _rowFills = new Image[MaxChoices];
    private readonly TextMeshProUGUI[] _rowTexts = new TextMeshProUGUI[MaxChoices];

    private string[] _choices;
    private int _count;
    private int _selected;
    private bool _showingResult;
    private float _openedAt;
    private Func<int, string> _onPick;
    private Action _onClosed;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Instance = null;
        ClosedFrame = -1;
    }

    public bool IsOpen
    {
        get { return gameObject.activeSelf; }
    }

    public static ChoicePanel Create(Transform canvas)
    {
        // 화면 전체를 살짝 어둡게 덮는다 (뒤의 버튼이 눌리지 않게 클릭도 막는다)
        Image dim = UiKit.NewImage("ChoicePanel", canvas, new Color(0f, 0f, 0f, 0.6f));
        UiKit.Stretch(dim.rectTransform);
        dim.raycastTarget = true;

        ChoicePanel panel = dim.gameObject.AddComponent<ChoicePanel>();
        panel.Build();
        dim.gameObject.SetActive(false);
        Instance = panel;
        return panel;
    }

    private void Build()
    {
        RectTransform inside;
        Image frame = UiKit.NewBox("Box", transform, Border, new Color(0.03f, 0.03f, 0.05f, 0.98f), UiKit.Dot, out inside);
        _box = frame.rectTransform;
        _box.anchorMin = _box.anchorMax = _box.pivot = new Vector2(0.5f, 0.5f);
        _box.sizeDelta = new Vector2(Width, Height);
        _box.anchoredPosition = new Vector2(0f, 20f);

        _title = UiKit.NewText("Title", inside, "", 29f, Gold);
        UiKit.PlaceTopLeft(_title.rectTransform, Pad, 20f, Width - Pad * 2f, 42f);

        Image line = UiKit.NewImage("Line", inside, new Color(1f, 1f, 1f, 0.2f));
        UiKit.PlaceTopLeft(line.rectTransform, Pad, 70f, Width - Pad * 2f, UiKit.Dot);

        _body = UiKit.NewText("Body", inside, "", 23f, Color.white, TextAlignmentOptions.TopLeft);
        _body.textWrappingMode = TextWrappingModes.Normal;
        _body.lineSpacing = 12f;
        UiKit.PlaceTopLeft(_body.rectTransform, Pad, 86f, Width - Pad * 2f, 170f);

        for (int i = 0; i < MaxChoices; i++)
        {
            RectTransform rowInside;
            Image border = UiKit.NewBox("Choice" + i, inside, Border, RowFill, UiKit.Dot, out rowInside);
            border.raycastTarget = true;

            Button button = border.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            Navigation navigation = button.navigation;
            navigation.mode = Navigation.Mode.None;
            button.navigation = navigation;
            int index = i;
            button.onClick.AddListener(() => Pick(index));
            UiJuice.Attach(button);

            TextMeshProUGUI text = UiKit.NewText("Text", rowInside, "", 22f, Color.white);
            UiKit.Stretch(text.rectTransform);
            text.rectTransform.offsetMin = new Vector2(22f, 0f);
            text.rectTransform.offsetMax = new Vector2(-16f, 0f);

            _rows[i] = button;
            _rowBorders[i] = border;
            _rowFills[i] = rowInside.GetComponent<Image>();
            _rowTexts[i] = text;
        }

        _hint = UiKit.NewText("Hint", inside, "W·S 고르기    E 결정", 17f, new Color(0.6f, 0.6f, 0.65f, 1f), TextAlignmentOptions.Right);
        UiKit.PlaceTopLeft(_hint.rectTransform, Pad, Height - 44f, Width - Pad * 2f, 28f);
    }

    /// <summary>
    /// 창을 연다. 선택지를 고르면 onPick(번호)을 부르고, 돌려준 글이 있으면 결과로 보여 준 뒤 "확인"을 기다린다 (null 이면 바로 닫는다).
    /// onPick 이 없으면 무엇을 고르든 닫는다. 창이 닫힌 뒤에 onClosed 를 부른다.
    /// </summary>
    public void Open(string title, string body, string[] choices, Func<int, string> onPick, Action onClosed = null)
    {
        if (IsOpen) return;

        _onPick = onPick;
        _onClosed = onClosed;
        _showingResult = false;
        _openedAt = Time.unscaledTime;

        _title.text = title;
        Show(body, choices);

        PlayerBehave._playerState = PlayerBehave.PlayerState.INEVENT;
        transform.SetAsLastSibling();
        gameObject.SetActive(true);

        _box.DOKill();
        _box.localScale = Vector3.one * 0.86f;
        _box.DOScale(1f, 0.22f).SetEase(Ease.OutBack).SetLink(gameObject);
        if (SoundClips.instance != null) SoundClips.instance.HoverSound();
    }

    private void Show(string body, string[] choices)
    {
        _body.text = body;
        _choices = choices;
        _count = Mathf.Min(MaxChoices, choices.Length);
        _selected = 0;

        // 선택지는 창의 아래쪽에 붙여 쌓는다
        float bottom = Height - 52f;
        for (int i = 0; i < MaxChoices; i++)
        {
            bool used = i < _count;
            _rows[i].gameObject.SetActive(used);
            if (!used) continue;

            float y = bottom - (_count - i) * (RowHeight + RowGap);
            UiKit.PlaceTopLeft(_rowBorders[i].rectTransform, Pad, y, Width - Pad * 2f, RowHeight);
        }

        _hint.text = _count > 1 ? "W·S 고르기    E 결정" : "E 닫기";
        Highlight();
    }

    private void Highlight()
    {
        for (int i = 0; i < _count; i++)
        {
            bool picked = i == _selected;
            _rowBorders[i].color = picked ? Gold : new Color(0.45f, 0.45f, 0.5f, 1f);
            _rowFills[i].color = picked ? RowPicked : RowFill;
            _rowTexts[i].color = picked ? Color.white : new Color(0.75f, 0.75f, 0.78f, 1f);
            _rowTexts[i].text = (picked ? "> " : "   ") + _choices[i];
        }
    }

    private void Update()
    {
        if (PauseMenu.IsOpen) return;
        if (Time.unscaledTime - _openedAt < 0.15f) return;     // 창을 연 E 가 그대로 결정이 되지 않게

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            GameInput.MarkEscapeUsed();
            Pick(_count - 1);
            return;
        }

        if (Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow)) Move(-1);
        else if (Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.DownArrow)) Move(1);

        if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1)) Pick(0);
        else if (Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2)) Pick(1);
        else if (Input.GetKeyDown(KeyCode.Alpha3) || Input.GetKeyDown(KeyCode.Keypad3)) Pick(2);
        else if (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space)) Pick(_selected);
    }

    private void Move(int step)
    {
        if (_count < 2) return;

        _selected = (_selected + step + _count) % _count;
        Highlight();
        if (SoundClips.instance != null) SoundClips.instance.HoverSound();
    }

    /// <summary>선택지를 고른다 (버튼 클릭, 키).</summary>
    public void Pick(int index)
    {
        if (!IsOpen || index < 0 || index >= _count) return;

        if (_showingResult || _onPick == null)
        {
            Close();
            return;
        }

        string result = _onPick(index);
        if (string.IsNullOrEmpty(result))
        {
            Close();
            return;
        }

        // 결과를 보여 주고 확인을 기다린다
        _showingResult = true;
        _openedAt = Time.unscaledTime;
        Show(result, new[] { "확인" });

        _box.DOKill();
        _box.localScale = Vector3.one;
        _box.DOPunchScale(Vector3.one * 0.04f, 0.2f, 6, 0.5f).SetLink(gameObject);
    }

    private void Close()
    {
        _box.DOKill();
        gameObject.SetActive(false);
        ClosedFrame = Time.frameCount;

        if (PlayerBehave._playerState == PlayerBehave.PlayerState.INEVENT) PlayerBehave._playerState = PlayerBehave.PlayerState.IDLE;

        Action closed = _onClosed;
        _onPick = null;
        _onClosed = null;
        if (closed != null) closed();
    }
}
