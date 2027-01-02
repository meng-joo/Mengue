using System;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 화면 가운데에 뜨는 창: 제목, 글, 선택지(최대 3개). 이벤트 칸과 퀘스트 게시판이 쓴다.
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

    private RectTransform _box;
    private TextMeshProUGUI _title;
    private TextMeshProUGUI _body;
    private TextMeshProUGUI _hint;
    private readonly InkButton[] _rows = new InkButton[MaxChoices];
    private readonly TextMeshProUGUI[] _rowTexts = new TextMeshProUGUI[MaxChoices];

    private string[] _choices;
    private int _count;
    private int _selected;
    private bool _showingResult;
    private float _openedAt;
    private Vector3 _mouse;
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
        // 화면 전체를 덮는 보이지 않는 판 (뒤의 버튼이 눌리지 않게 클릭을 막는다)
        Image dim = UiKit.NewImage("ChoicePanel", canvas, Color.clear);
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
        _box = UiKit.NewWindow("Box", transform, Width, Height, out inside);
        _box.anchoredPosition = new Vector2(0f, 20f);

        _title = UiKit.NewText("Title", inside, "", 29f, Color.white);
        UiKit.PlaceTopLeft(_title.rectTransform, Pad, 26f, Width - Pad * 2f, 42f);

        Image line = UiKit.NewImage("Line", inside, Color.white);
        UiKit.PlaceTopLeft(line.rectTransform, Pad, 76f, Width - Pad * 2f, UiKit.Dot);

        _body = UiKit.NewText("Body", inside, "", 23f, Color.white, TextAlignmentOptions.TopLeft);
        _body.textWrappingMode = TextWrappingModes.Normal;
        _body.lineSpacing = 12f;
        UiKit.PlaceTopLeft(_body.rectTransform, Pad, 94f, Width - Pad * 2f, 170f);

        for (int i = 0; i < MaxChoices; i++)
        {
            int index = i;
            RectTransform rowInside;
            _rows[i] = UiKit.NewButton("Choice" + i, inside, UiArt.Instance.button, () => Pick(index), out rowInside, 1.02f);
            _rows[i].PickedOnly = true;
            TextMeshProUGUI text = UiKit.NewText("Text", rowInside, "", 22f, Color.white);
            UiKit.Stretch(text.rectTransform);
            text.rectTransform.offsetMin = new Vector2(16f, 0f);
            text.rectTransform.offsetMax = new Vector2(-10f, 0f);
            _rowTexts[i] = text;
            _rows[i].Collect();
        }

        _hint = UiKit.NewText("Hint", inside, "W·S 고르기    E 결정", 17f, Color.white, TextAlignmentOptions.Right);
        UiKit.PlaceTopLeft(_hint.rectTransform, Pad, Height - 50f, Width - Pad * 2f, 28f);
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
        _mouse = Input.mousePosition;

        _title.text = title;
        Show(body, choices);

        PlayerBehave._playerState = PlayerBehave.PlayerState.INEVENT;
        transform.SetAsLastSibling();
        gameObject.SetActive(true);

        _box.DOKill();
        _box.localScale = Vector3.one * 0.86f;
        _box.DOScale(1f, 0.22f).SetEase(Ease.OutBack).SetLink(gameObject);
        SoundClips.Play(Sfx.EventOpen);
    }

    private void Show(string body, string[] choices)
    {
        _body.text = body;
        _choices = choices;
        _count = Mathf.Min(MaxChoices, choices.Length);
        _selected = 0;

        // 선택지는 창의 아래쪽에 붙여 쌓는다
        float bottom = Height - 54f;
        for (int i = 0; i < MaxChoices; i++)
        {
            bool used = i < _count;
            _rows[i].gameObject.SetActive(used);
            if (!used) continue;

            float y = bottom - (_count - i) * (RowHeight + RowGap);
            UiKit.PlaceTopLeft((RectTransform)_rows[i].transform, Pad, y, Width - Pad * 2f, RowHeight);
        }

        _hint.text = _count > 1 ? "W·S 고르기    E 결정" : "E 닫기";
        Highlight();
    }

    private void Highlight()
    {
        for (int i = 0; i < _count; i++)
        {
            bool picked = i == _selected;
            _rows[i].Picked = picked;
            _rowTexts[i].text = (picked ? "> " : "   ") + _choices[i];
        }
    }

    private void Update()
    {
        if (PauseMenu.IsOpen) return;
        if (Time.unscaledTime - _openedAt < 0.15f) return;     // 창을 연 E 가 그대로 결정이 되지 않게

        // 마우스가 움직였을 때만 그 아래의 줄을 고른다 (멈춰 있는 마우스 밑에 창이 나타난 것만으로 고른 줄이 바뀌지 않게)
        if (Input.mousePosition != _mouse)
        {
            _mouse = Input.mousePosition;
            for (int i = 0; i < _count; i++)
            {
                if (!_rows[i].Hovering || i == _selected) continue;
                _selected = i;
                Highlight();
            }
        }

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
        SoundClips.Play(Sfx.Hover);
    }

    /// <summary>선택지를 고른다 (버튼 클릭, 키).</summary>
    public void Pick(int index)
    {
        if (!IsOpen || index < 0 || index >= _count) return;

        SoundClips.Play(Sfx.Click);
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
