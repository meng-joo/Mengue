using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 타이밍 맞춰 누르기 (막기). 큰 고리가 줄어들어 가운데 고리와 겹치는 순간에 클릭하거나 Space 를 누른다.
/// 누를 때가 가까워졌다고 미리 알려 주지 않는다. 색이 바뀌는 것을 보고 누르면 늘 딱 맞아서 너무 쉬웠다. 고리의 움직임은 <see cref="ParryRing"/>
///   - 겹치는 순간에 맞추면 Perfect, 조금 이르면 Good, 너무 이르거나 못 누르면 Miss
///   - 한 번만 누를 수 있다 (마구 누르면 실패)
/// 고리는 점으로 찍어 그린다: 크기가 달라져도 선의 굵기가 같고, 검은 테두리가 있어서 흰 바닥 위에서도 보인다.
/// 씬에는 없고 처음 쓸 때 화면 위에 만들어진다. 전투 진행(SkillUI)이 Begin 으로 시작하고 Finished 가 될 때까지 기다린다.
/// </summary>
public class ParryUI : MonoBehaviour
{
    public enum Result { None, Miss, Good, Perfect }

    private const float StartScale = 3.4f;
    /// <summary>시작하자마자 누른 것은 무시한다 (대사를 넘기려던 클릭이 실패로 이어지지 않게).</summary>
    private const float IgnoreTime = 0.22f;
    private const float TargetSize = 150f;

    private static ParryUI _instance;

    private Canvas _canvas;
    private RectTransform _group;
    private RawImage _rings;        // 가운데 고리와 줄어드는 고리
    private Image _core;
    private TextMeshProUGUI _label;
    private TextMeshProUGUI _hint;

    private Func<Vector3> _worldPoint;
    private ParryRing _shape;
    private float _time;
    private float _perfectBefore;
    private float _goodBefore;
    private float _late;
    private bool _pressed;
    private float _pressedAt;       // 눌렀을 때 남아 있던 시간
    private float _resultShown;     // 결과를 보여 준 뒤 지난 시간

    /// <summary>진행 중인지.</summary>
    public bool Running { get; private set; }
    public Result Outcome { get; private set; }

    /// <summary>고리가 겹칠 때까지 남은 시간. 지났으면 음수.</summary>
    public float Remaining
    {
        get { return _shape.duration - _time; }
    }

    /// <summary>이번 고리에서 눌렀는지. early: 고리가 겹치기 얼마 전에 눌렀는지 (초. 늦었으면 음수).</summary>
    public bool WasPressed(out float early)
    {
        early = _pressedAt;
        return _pressed;
    }

    /// <summary>결과가 정해졌는지. (눌렀으면 고리가 겹치는 순간, 안 눌렀으면 늦게 누를 수 있는 시간까지 지난 뒤)</summary>
    public bool Finished
    {
        get { return !Running || _time >= _shape.duration + (_pressed ? 0f : _late); }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        _instance = null;
    }

    public static ParryUI Instance
    {
        get
        {
            if (_instance == null) _instance = Create();
            return _instance;
        }
    }

    private static ParryUI Create()
    {
        GameObject go = new GameObject("__ParryUI", typeof(RectTransform));
        go.layer = LayerMask.NameToLayer("UI");

        Canvas canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 500;      // 게임 UI 위, 설정 창(30000) 아래

        CanvasScaler scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        ParryUI ui = go.AddComponent<ParryUI>();
        ui._canvas = canvas;
        ui.Build();
        return ui;
    }

    private void Build()
    {
        GameObject group = new GameObject("Group", typeof(RectTransform));
        group.layer = gameObject.layer;
        group.transform.SetParent(transform, false);
        _group = (RectTransform)group.transform;
        _group.sizeDelta = Vector2.zero;

        _core = NewImage("Core", Fx.Shape.Dot, TargetSize * 1.5f);

        _texture = new Texture2D(Dots, Dots, TextureFormat.RGBA32, false);
        _texture.filterMode = FilterMode.Point;
        _texture.hideFlags = HideFlags.DontSave;
        _rings = UiKit.NewRect("Rings", _group).gameObject.AddComponent<RawImage>();
        _rings.texture = _texture;
        _rings.raycastTarget = false;
        _rings.rectTransform.sizeDelta = Vector2.one * (Dots * UiKit.BigDot);

        _label = NewText("Label", 58f, new Vector2(0f, TargetSize * 0.5f + 70f));
        _hint = NewText("Hint", 30f, new Vector2(0f, -TargetSize * 0.5f - 52f));

        _group.gameObject.SetActive(false);
    }

    private Image NewImage(string name, Fx.Shape shape, float size)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.layer = gameObject.layer;
        go.transform.SetParent(_group, false);
        Image image = go.AddComponent<Image>();
        image.sprite = Fx.Sprite(shape);
        image.raycastTarget = false;
        image.rectTransform.sizeDelta = new Vector2(size, size);
        return image;
    }

    private TextMeshProUGUI NewText(string name, float size, Vector2 position)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.layer = gameObject.layer;
        go.transform.SetParent(_group, false);
        TextMeshProUGUI text = go.AddComponent<TextMeshProUGUI>();
        if (Fx.Font != null) text.font = Fx.Font;
        text.fontSize = size;
        text.fontStyle = FontStyles.Bold;
        text.alignment = TextAlignmentOptions.Center;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.raycastTarget = false;
        if (Fx.Font != null) text.fontSharedMaterial = UiKit.OutlinedFont;
        text.color = Color.white;
        text.rectTransform.sizeDelta = new Vector2(700f, 90f);
        text.rectTransform.anchoredPosition = position;
        return text;
    }

    /// <summary>
    /// 시작한다. shape.duration 초 뒤에 고리가 겹친다.
    /// 겹치기 perfectBefore 초 전부터 late 초 뒤까지 누르면 Perfect, goodBefore 초 전부터면 Good, 그보다 이르면 Miss.
    /// worldPoint: 고리를 띄울 월드 위치 (매 프레임 다시 읽는다).
    /// </summary>
    public void Begin(ParryRing shape, Func<Vector3> worldPoint, float perfectBefore, float goodBefore, float late, string label)
    {
        _shape = shape;
        _worldPoint = worldPoint;
        _perfectBefore = perfectBefore;
        _goodBefore = Mathf.Max(goodBefore, perfectBefore);
        _late = late;
        _time = 0f;
        _pressed = false;
        _pressedAt = 0f;
        _resultShown = 0f;
        Outcome = Result.None;
        Running = true;

        _label.text = label;
        _hint.text = "클릭 / Space";
        SetShown(true);
        _group.localScale = Vector3.one;
        _group.gameObject.SetActive(true);
        Apply();
    }

    /// <summary>바로 끝낸다 (전투가 끝났을 때).</summary>
    public void Cancel()
    {
        Running = false;
        if (_group != null) _group.gameObject.SetActive(false);
    }

    private void Update()
    {
        if (PauseMenu.IsOpen) return;

        if (!Running)
        {
            // 결과를 잠깐 보여 준 뒤 사라진다
            if (_group.gameObject.activeSelf)
            {
                _resultShown += Time.unscaledDeltaTime;
                _group.localScale = Vector3.one * (1f + _resultShown * 0.8f);
                SetShown(_resultShown < 0.2f || Mathf.Repeat(_resultShown, 0.08f) < 0.04f);     // 깜빡이다가 사라진다
                if (_resultShown >= 0.35f) _group.gameObject.SetActive(false);
            }
            return;
        }

        _time += Time.deltaTime;

        if (_time >= IgnoreTime && (Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.Space))) Press();

        Apply();

        if (Finished)
        {
            if (Outcome == Result.None) Outcome = Result.Miss;
            Running = false;
            _resultShown = 0f;
            _hint.text = "";
            if (Outcome == Result.Miss) _group.gameObject.SetActive(false);     // 맞은 자리에는 피해 숫자와 이펙트가 나온다
        }
    }

    /// <summary>지금 눌렀다고 판정한다 (한 번뿐이다. 두 번째부터는 아무 일도 없다).</summary>
    public void Press()
    {
        if (!Running || _pressed) return;

        _pressed = true;
        float remaining = Remaining;
        _pressedAt = remaining;

        if (remaining <= _perfectBefore && remaining >= -_late) Outcome = Result.Perfect;
        else if (remaining <= _goodBefore && remaining > 0f) Outcome = Result.Good;
        else Outcome = Result.Miss;

        if (Outcome == Result.Miss)
        {
            _label.text = remaining > 0f ? "너무 빨랐다!" : "늦었다!";
        }
    }

    private void Apply()
    {
        Camera view = FloatingText.ViewCamera;
        if (view != null && _worldPoint != null)
        {
            FollowView(view);
            Vector3 screen = view.WorldToScreenPoint(_worldPoint());
            if (_canvas.renderMode == RenderMode.ScreenSpaceOverlay) _group.position = new Vector3(screen.x, screen.y, 0f);
            else
            {
                Vector3 place;
                if (RectTransformUtility.ScreenPointToWorldPointInRectangle((RectTransform)transform, screen, view, out place)) _group.position = place;
            }
        }

        bool locked = _pressed && Outcome == Result.Miss;
        float shrunk = _shape.At(_time);
        RingScale = Mathf.Lerp(StartScale, 1f, shrunk);
        RingHidden = _shape.hideAt > 0f && shrunk >= _shape.hideAt;
        DrawRings(locked || RingHidden ? 0f : RingScale * TargetSize);        // 잘못 눌렀거나 으스스의 고리면 줄어드는 고리가 사라진다
        // 겹친 순간에는 가운데가 채워진다. 이것을 보고 누르면 이미 늦다
        _core.enabled = Remaining <= _perfectBefore && !locked;
    }

    #region 고리 그리기
    private const int Dots = 88;                // 그림 한 변의 점 수. 점 하나가 UiKit.BigDot 이라, 가장 큰 고리가 꼭 들어간다
    private const float HalfLine = 1.05f;       // 선 굵기의 절반 (점)

    private Texture2D _texture;
    private readonly Color32[] _pixels = new Color32[Dots * Dots];
    private int _drawn = -1;

    /// <summary>줄어드는 고리의 크기. 가운데 고리와 겹치면 1 이다.</summary>
    public float RingScale { get; private set; }
    /// <summary>줄어드는 고리가 도중에 사라졌는지.</summary>
    public bool RingHidden { get; private set; }

    // 가운데 고리와, 지름이 diameter 인 고리를 그린다 (0 이면 가운데 고리만)
    private void DrawRings(float diameter)
    {
        int step = Mathf.RoundToInt(diameter / UiKit.BigDot * 2f);      // 지름을 반 점씩 끊는다
        if (step == _drawn) return;
        _drawn = step;

        const float Middle = (Dots - 1) * 0.5f;
        const float Target = TargetSize / UiKit.BigDot * 0.5f;
        float radius = step * 0.25f;
        Color32 white = Color.white, black = Color.black, clear = Color.clear;
        for (int y = 0; y < Dots; y++)
        {
            for (int x = 0; x < Dots; x++)
            {
                float far = Mathf.Sqrt((x - Middle) * (x - Middle) + (y - Middle) * (y - Middle));
                float off = Mathf.Abs(far - Target);
                if (step > 0) off = Mathf.Min(off, Mathf.Abs(far - radius));
                _pixels[y * Dots + x] = off <= HalfLine ? white : off <= HalfLine + 1f ? black : clear;
            }
        }
        _texture.SetPixels32(_pixels);
        _texture.Apply(false);
    }

    private void OnDestroy()
    {
        if (_texture != null) Destroy(_texture);
    }
    #endregion

    // 게임이 창 안에서 돌 때는 고리도 그 창 안에 그려야 한다 (화면 위에 바로 그리면 창의 크기와 굴곡을 따르지 않는다)
    private void FollowView(Camera view)
    {
        bool inWindow = view.targetTexture != null;
        if (inWindow == (_canvas.renderMode == RenderMode.ScreenSpaceCamera) && (!inWindow || _canvas.worldCamera == view)) return;

        _canvas.renderMode = inWindow ? RenderMode.ScreenSpaceCamera : RenderMode.ScreenSpaceOverlay;
        _canvas.worldCamera = inWindow ? view : null;
        _canvas.planeDistance = 0.5f;       // 전투 화면의 다른 UI 와 같은 거리
    }

    private void SetShown(bool shown)
    {
        _rings.enabled = _label.enabled = shown;
        _core.enabled = false;
    }

    /// <summary>결과에 맞는 글자로 바꾼다 (결과를 보여 주며 사라질 때 함께 보인다).</summary>
    public void ShowResult(string text)
    {
        _label.text = text;
        _resultShown = 0f;
        _group.gameObject.SetActive(true);
    }
}
