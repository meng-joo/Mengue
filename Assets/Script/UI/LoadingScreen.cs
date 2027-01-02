using System.Threading;
using Cysharp.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 로딩창: 검은 화면에서 캐릭터가 통통 뛰고, 그 아래에 "로딩 중..." 과 칸이 차오르는 막대가 있다.
/// <see cref="RetroDesktop"/> 이 띄울 때마다 새로 만들고, 떠 있는 동안 게임은 멈춰 있다 (그래서 모든 움직임은 실제 시간으로 한다).
/// 다 차면 검은 화면이 위아래로 갈라지며 그 뒤에 준비해 둔 화면이 나타난다.
/// </summary>
public class LoadingScreen : MonoBehaviour
{
    private const int Cells = 16;
    private const float CellWidth = 30f;
    private const float HopFrame = 1f / 12f;
    private const int OpenSteps = 6;
    private const float OpenStepTime = 0.035f;
    private const float FaceBottom = 30f;

    private static readonly float[] _hop = { 0f, 18f, 30f, 36f, 30f, 18f, 0f, 0f };
    private static readonly Color Empty = new Color(0.16f, 0.16f, 0.19f, 1f);

    private Image _back;            // 로딩 중에는 클릭도 막는다
    private RectTransform _top;     // 갈라지는 검은 화면의 위쪽과 아래쪽
    private RectTransform _bottom;
    private RectTransform _root;
    private Image _face;
    private TextMeshProUGUI _text;
    private Image _barBorder;
    private readonly Image[] _cells = new Image[Cells];
    private Color _color = Color.white;
    private float _shownAt;
    private readonly TaskSlot _split = new TaskSlot();

    public GameObject Panel { get { return _back.gameObject; } }

    public static LoadingScreen Create(Transform parent)
    {
        Image back = UiKit.NewImage("LoadingScreen", parent, new Color(0f, 0f, 0f, 0f));
        LoadingScreen screen = back.gameObject.AddComponent<LoadingScreen>();
        screen._back = back;
        screen.Build();
        back.gameObject.SetActive(false);
        return screen;
    }

    private void Build()
    {
        _top = UiKit.NewImage("Top", transform, Color.black).rectTransform;
        _bottom = UiKit.NewImage("Bottom", transform, Color.black).rectTransform;
        SetGap(0f);

        // 1000x640 을 기준으로 놓고 게임 창의 크기에 맞춰 키운다 (시작 메뉴와 같다)
        _root = UiKit.NewRect("Root", transform);
        Place(_root, 0f, 0f, 1000f, 640f);

        _face = UiKit.NewImage("Face", _root, Color.white);
        Place(_face.rectTransform, 0f, FaceBottom + 72f, 144f, 144f);
        _text = UiKit.NewText("Text", _root, "", 32f, Color.white, TextAlignmentOptions.Left);
        Place(_text.rectTransform, 18f, -50f, 170f, 46f);       // 점이 늘어도 글자가 흔들리지 않게 왼쪽을 맞춘다

        RectTransform inside;
        _barBorder = UiKit.NewBox("Bar", _root, Color.white, Color.black, 3f, out inside);
        Place(_barBorder.rectTransform, 0f, -112f, Cells * CellWidth + 16f, 40f);
        for (int i = 0; i < Cells; i++)
        {
            _cells[i] = UiKit.NewImage("Cell", inside, Empty);
            Place(_cells[i].rectTransform, (i - (Cells - 1) * 0.5f) * CellWidth, 0f, CellWidth - 5f, 22f);
        }
    }

    private static void Place(RectTransform rect, float x, float y, float width, float height)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(x, y);
        rect.sizeDelta = new Vector2(width, height);
    }

    /// <summary>character 번 캐릭터로 로딩창을 띄운다. 막대는 비어 있다.</summary>
    public void Show(int character)
    {
        _split.Stop();
        _color = Characters.Color(character);
        _face.sprite = PixelArt.Face(character);
        _barBorder.color = _color;
        _shownAt = Time.unscaledTime;
        SetProgress(0f);
        SetGap(0f);
        _back.raycastTarget = true;
        _root.gameObject.SetActive(true);
        gameObject.SetActive(true);
        Animate();
    }

    public void SetProgress(float value)
    {
        int filled = Mathf.FloorToInt(Mathf.Clamp01(value) * Cells + 0.001f);
        for (int i = 0; i < Cells; i++) _cells[i].color = i < filled ? _color : Empty;
    }

    /// <summary>검은 화면을 위아래로 갈라 뒤의 화면을 보여 준다. 그동안 클릭은 뒤로 지나간다.</summary>
    public void Open()
    {
        if (!gameObject.activeInHierarchy) { Hide(); return; }
        _back.raycastTarget = false;
        _root.gameObject.SetActive(false);
        Split(_split.Begin(this)).Forget();
    }

    private async UniTaskVoid Split(CancellationToken stop)
    {
        for (int i = 1; i < OpenSteps; i++)
        {
            SetGap((float)i / OpenSteps);
            for (float t = 0f; t < OpenStepTime; t += Time.unscaledDeltaTime) await Waits.Frame(stop);
        }
        Hide();
    }

    /// <summary>로딩창을 없앤다.</summary>
    public void Hide()
    {
        _split.Stop();
        gameObject.SetActive(false);
        Destroy(gameObject);
    }

    // 가운데에서 벌어진 정도 (0 = 다 덮음, 1 = 다 열림)
    private void SetGap(float gap)
    {
        _top.anchorMin = new Vector2(0f, 0.5f + gap * 0.5f);
        _top.anchorMax = Vector2.one;
        _bottom.anchorMin = Vector2.zero;
        _bottom.anchorMax = new Vector2(1f, 0.5f - gap * 0.5f);
        // 가운데의 이음새와 가장자리가 비치지 않게 조금 넘치게 덮는다
        _top.offsetMin = _bottom.offsetMin = new Vector2(-2f, -2f);
        _top.offsetMax = _bottom.offsetMax = new Vector2(2f, 2f);
    }

    private void Update()
    {
        if (_root.gameObject.activeSelf) Animate();
    }

    private void Animate()
    {
        Vector2 room = ((RectTransform)transform).rect.size;
        float scale = Mathf.Min(room.x / 1000f, room.y / 640f);
        _root.localScale = new Vector3(scale, scale, 1f);

        int frame = Mathf.FloorToInt((Time.unscaledTime - _shownAt) / HopFrame);
        _face.rectTransform.anchoredPosition = new Vector2(0f, FaceBottom + 72f + _hop[frame % _hop.Length]);
        _text.text = "로딩 중" + new string('.', frame / 4 % 4);
    }
}
