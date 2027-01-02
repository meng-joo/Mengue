using System;
using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 여러 줄에서 하나를 고르는 창: 제목, 글 한두 줄, 줄마다 (그림,) 이름과 오른쪽 글. 집의 계단에서 층을 고를 때와 훈련장·대장간·오락실이 쓴다.
/// 고를 수 없는 줄은 점선이 되고, 그래도 고르면 왜 안 되는지 알려 줄 수 있다.
/// 고르기: W/S·방향키로 옮기고 E·Enter·Space 로 결정, 숫자 키, 마우스 클릭. Esc 나 닫기 단추로 나간다.
/// 열려 있는 동안 플레이어와 적은 멈춘다 (PlayerState.INEVENT). 씬에는 없고 StateUI 가 실행 중에 만든다.
/// </summary>
public class ListPanel : MonoBehaviour
{
    /// <summary>줄 하나.</summary>
    public class Row
    {
        public Sprite icon;
        public Color tint = Color.white;
        public string text = "";
        public string right = "";
        public bool off;
    }

    /// <summary>고르기 함수가 이것을 돌려주면 안 된다는 소리만 나고 창은 그대로다.</summary>
    public const string Denied = "";

    public static ListPanel Instance { get; private set; }

    public static bool IsShown
    {
        get { return Instance != null && Instance.gameObject.activeSelf; }
    }

    /// <summary>창이 닫힌 프레임. 창을 닫은 E 가 같은 프레임에 그 칸을 다시 쓰지 않게 한다.</summary>
    public static int ClosedFrame { get; private set; }

    #region 크기
    private const int MaxRows = 8;
    private const float Width = 860f;
    private const float Pad = 36f;
    private const float Inner = Width - Pad * 2f;
    private const float RowTop = 104f;
    private const float RowHeight = 58f;
    private const float RowGap = 9f;
    private const float BodyHeight = 64f;
    private const float HintHeight = 54f;
    #endregion

    private class View
    {
        public InkButton frame;
        public Image icon;
        public TextMeshProUGUI text, right;
    }

    private RectTransform _box, _shelf;
    private TextMeshProUGUI _title, _money, _body, _hint;
    private readonly View[] _views = new View[MaxRows];
    private List<Row> _rows;
    private Func<List<Row>> _build;
    private Func<int, string> _pick, _describe;
    private Action _onClosed;
    private int _selected;
    private bool _hasBody, _showMoney;
    private float _openedAt, _shelfHeight;
    private Vector3 _mouse;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Instance = null;
        ClosedFrame = -1;
    }

    public static ListPanel Create(Transform canvas)
    {
        // 화면 전체를 덮는 보이지 않는 판 (뒤의 단추가 눌리지 않게 클릭을 막는다)
        Image dim = UiKit.NewImage("ListPanel", canvas, Color.clear);
        UiKit.Stretch(dim.rectTransform);
        dim.raycastTarget = true;

        ListPanel panel = dim.gameObject.AddComponent<ListPanel>();
        panel.Build();
        dim.gameObject.SetActive(false);
        Instance = panel;
        return panel;
    }

    #region 만들기
    private void Build()
    {
        RectTransform content;
        _box = UiKit.NewWindow("Box", transform, Width, 500f, out content);
        _box.anchoredPosition = new Vector2(0f, 10f);

        _title = UiKit.NewText("Title", content, "", 30f, Color.white);
        UiKit.PlaceTopLeft(_title.rectTransform, Pad, 30f, Inner, 48f);
        _money = UiKit.NewText("Money", content, "", 24f, Color.white, TextAlignmentOptions.Right);
        UiKit.PlaceTopLeft(_money.rectTransform, Pad, 32f, Inner - 64f, 44f);
        _shelf = UiKit.NewRect("Shelf", content);
        _body = UiKit.NewText("Body", content, "", 22f, Color.white);
        _body.textWrappingMode = TextWrappingModes.Normal;
        _body.lineSpacing = 10f;

        for (int i = 0; i < MaxRows; i++)
        {
            int index = i;
            View view = new View();
            RectTransform inside;
            view.frame = UiKit.NewButton("Row" + i, content, UiArt.Instance.button, () => Pick(index), out inside, 1.015f);
            view.frame.PickedOnly = true;
            view.icon = UiKit.NewImage("Icon", inside, Color.white);
            view.text = UiKit.NewText("Text", inside, "", 23f, Color.white);
            UiKit.Stretch(view.text.rectTransform);
            view.right = UiKit.NewText("Right", inside, "", 21f, Color.white, TextAlignmentOptions.Right);
            UiKit.Stretch(view.right.rectTransform);
            view.right.margin = new Vector4(0f, 0f, 18f, 0f);
            view.frame.Collect();
            _views[i] = view;
        }

        _hint = UiKit.NewText("Hint", content, "W·S 고르기    E 결정", 17f, Color.white, TextAlignmentOptions.Right);
        UiKit.PlaceTopLeft((RectTransform)UiKit.NewCloseButton(content, Close).transform, Width - Pad - 48f, 30f, 48f, 48f);
    }
    #endregion

    /// <summary>
    /// 창을 연다. rows 는 줄을 만드는 함수다 (고를 때마다 다시 불러서 바뀐 것을 보여 준다).
    /// pick(번호)이 null 을 돌려주면 창을 닫고, <see cref="Denied"/> 면 안 된다는 소리를 내고, 글을 돌려주면 위에 보여 주고 창은 그대로 둔다.
    /// body: 처음에 보여 줄 글 (null 이면 글 자리를 두지 않는다). describe(번호)가 있으면 다른 줄로 옮길 때마다 그 줄의 설명으로 바뀐다. 닫힌 뒤에 onClosed 를 부른다.
    /// shelf: 제목 아래에 비워 둘 높이. 거기에 그 창만의 그림을 놓는다 (<see cref="Shelf"/>. 오락실의 카드).
    /// </summary>
    public void Open(string title, Func<List<Row>> rows, Func<int, string> pick, int selected = 0, string body = null, Action onClosed = null, bool money = false, Func<int, string> describe = null, float shelf = 0f)
    {
        if (gameObject.activeSelf) return;

        _build = rows;
        _pick = pick;
        _describe = describe;
        _onClosed = onClosed;
        _selected = selected;
        _openedAt = Time.unscaledTime;
        _mouse = Input.mousePosition;
        _hasBody = body != null;
        _showMoney = money;
        _shelfHeight = shelf;
        _shelf.gameObject.SetActive(shelf > 0f);
        _title.text = title;
        _body.text = body ?? "";
        Refresh();
        Layout();

        PlayerBehave._playerState = PlayerBehave.PlayerState.INEVENT;
        transform.SetAsLastSibling();
        gameObject.SetActive(true);

        _box.DOKill();
        _box.localScale = Vector3.one * 0.86f;
        _box.DOScale(1f, 0.22f).SetEase(Ease.OutBack).SetLink(gameObject);
        SoundClips.Play(Sfx.EventOpen);
    }

    /// <summary>제목 아래의 빈 자리. 여는 쪽이 그림을 놓는다.</summary>
    public RectTransform Shelf
    {
        get { return _shelf; }
    }

    /// <summary>그 줄의 그림을 톡 튀게 한다 (무언가 바뀌었을 때).</summary>
    public void Bump(int index)
    {
        Transform icon = _views[index].icon.transform;
        icon.DOKill();
        icon.localScale = Vector3.one;
        icon.DOPunchScale(Vector3.one * 0.6f, 0.35f, 8, 0.7f).SetLink(icon.gameObject);
    }

    // 줄의 수에 맞춰 창의 높이를 정한다
    private void Layout()
    {
        float head = RowTop + _shelfHeight, top = head + (_hasBody ? BodyHeight : 0f);
        UiKit.PlaceTopLeft(_shelf, Pad, RowTop - 8f, Inner, _shelfHeight);
        UiKit.PlaceTopLeft(_body.rectTransform, Pad, head - 8f, Inner, BodyHeight);
        for (int i = 0; i < MaxRows; i++) UiKit.PlaceTopLeft((RectTransform)_views[i].frame.transform, Pad, top + i * (RowHeight + RowGap), Inner, RowHeight);

        float bottom = top + _rows.Count * (RowHeight + RowGap);
        UiKit.PlaceTopLeft(_hint.rectTransform, Pad, bottom + 4f, Inner, 30f);
        _box.sizeDelta = new Vector2(Width + UiKit.WindowBand * 2f, bottom + HintHeight + UiKit.WindowBand * 2f);
    }

    private void Refresh()
    {
        _rows = _build();
        _money.text = _showMoney ? $"${GameManager.Run.money:N0}" : "";
        for (int i = 0; i < MaxRows; i++)
        {
            View view = _views[i];
            bool used = i < _rows.Count;
            view.frame.gameObject.SetActive(used);
            if (!used) continue;

            Row row = _rows[i];
            view.icon.gameObject.SetActive(row.icon != null);
            if (row.icon != null)
            {
                view.icon.sprite = row.icon;
                view.icon.color = row.tint;
                UiKit.SizeByDots(view.icon, UiKit.Dot);
                RectTransform at = view.icon.rectTransform;
                at.anchorMin = at.anchorMax = new Vector2(0f, 0.5f);
                at.pivot = new Vector2(0.5f, 0.5f);
                at.anchoredPosition = new Vector2(38f, 0f);
            }
            view.text.margin = new Vector4(row.icon != null ? 76f : 20f, 0f, 20f, 0f);
            view.text.text = row.text;
            view.right.text = row.right;
            view.frame.Off = row.off;
        }
        _selected = Mathf.Clamp(_selected, 0, Mathf.Max(0, _rows.Count - 1));
        Highlight();
    }

    private void Highlight()
    {
        for (int i = 0; i < _rows.Count; i++) _views[i].frame.Picked = i == _selected;
    }

    private void Update()
    {
        if (PauseMenu.IsOpen) return;
        if (Time.unscaledTime - _openedAt < 0.15f) return;     // 창을 연 E 가 그대로 결정이 되지 않게

        // 마우스가 움직였을 때만 그 아래의 줄을 고른다
        if (Input.mousePosition != _mouse)
        {
            _mouse = Input.mousePosition;
            for (int i = 0; i < _rows.Count; i++)
            {
                if (!_views[i].frame.Hovering || i == _selected) continue;
                _selected = i;
                OnMoved();
            }
        }

        if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Tab))
        {
            GameInput.MarkEscapeUsed();
            Close();
            return;
        }

        if (Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow)) Move(-1);
        else if (Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.DownArrow)) Move(1);

        for (int i = 0; i < _rows.Count; i++)
        {
            if (!Input.GetKeyDown(KeyCode.Alpha1 + i) && !Input.GetKeyDown(KeyCode.Keypad1 + i)) continue;
            Pick(i);
            return;
        }
        if (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space)) Pick(_selected);
    }

    private void Move(int step)
    {
        if (_rows.Count < 2) return;

        _selected = (_selected + step + _rows.Count) % _rows.Count;
        OnMoved();
        SoundClips.Play(Sfx.Hover);
    }

    private void OnMoved()
    {
        Highlight();
        if (_describe != null) _body.text = _describe(_selected);
    }

    /// <summary>그 줄을 고른다 (클릭, 키).</summary>
    public void Pick(int index)
    {
        if (!gameObject.activeSelf || index < 0 || index >= _rows.Count) return;

        _selected = index;
        string result = _pick(index);
        if (result == null)
        {
            SoundClips.Play(Sfx.Click);
            Close(false);
            return;
        }

        if (result.Length == 0) SoundClips.Play(Sfx.Denied);
        else _body.text = result;
        int count = _rows.Count;
        Refresh();
        if (_rows.Count != count) Layout();
    }

    public void Close()
    {
        Close(true);
    }

    private void Close(bool sound)
    {
        if (!gameObject.activeSelf) return;

        if (sound) SoundClips.Play(Sfx.Close);
        _box.DOKill();
        gameObject.SetActive(false);
        ClosedFrame = Time.frameCount;

        if (PlayerBehave._playerState == PlayerBehave.PlayerState.INEVENT) PlayerBehave._playerState = PlayerBehave.PlayerState.IDLE;

        Action closed = _onClosed;
        _build = null;
        _pick = _describe = null;
        _onClosed = null;
        if (closed != null) closed();
    }
}
