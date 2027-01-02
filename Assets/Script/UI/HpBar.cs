using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 체력 막대. 직접 그린 테두리(<see cref="UiArt.gauge"/>) 안에서 흰 칸 열 개가 줄고 찬다. 흰색과 검은색만 쓴다. 값이 바뀌면 스스로 움직인다.
/// - 깎일 때: 막대는 바로 줄고, 잃은 만큼이 줄무늬로 잠깐 남았다가 따라 줄어든다. 번쩍이고 흔들린다
/// - 찰 때: 찰 만큼이 먼저 줄무늬로 보이고 막대가 따라 차오른다. 통 하고 부푼다
/// - 얼마 안 남으면 줄무늬와 흰색으로 깜빡인다
/// </summary>
public class HpBar : MonoBehaviour
{
    private const int Ticks = 10;               // 몇 칸으로 나눠 보일지
    private const float ChipWait = 0.28f;       // 줄무늬가 줄기 시작할 때까지
    private const float ChipSpeed = 1.5f;       // 줄무늬가 줄어드는 빠르기 (1초에 막대의 몇 배)
    private const float FillSpeed = 1.1f;       // 찰 때의 빠르기
    private const float LowRatio = 0.3f;        // 이 아래면 깜빡인다
    private const float FlashTime = 0.15f;      // 깎였을 때 두 번 번쩍이는 시간

    private RectTransform _rect;
    private RectTransform _fill;
    private RectTransform _ghost;               // 잃은 만큼이나 찰 만큼의 줄무늬 (흰 막대의 뒤에 있다)
    private Image _fillImage;
    private Image _flash;

    private Vector2 _home;
    private bool _homeKnown;

    private int _value = -1;
    private int _max = -1;
    private float _target = 1f;     // 실제 값의 비율
    private float _shown = 1f;      // 막대가 보여 주는 비율
    private float _chipRatio = 1f;
    private float _chipWait;
    private float _flashLeft;
    private float _shake;
    private float _bounce;

    /// <summary>지금 보여 주는 값 (숫자를 함께 적을 때 쓴다).</summary>
    public int Value
    {
        get { return _value; }
    }

    /// <summary>막대를 만든다. 높이는 점 12개(36)보다 커야 흰 칸이 들어간다.</summary>
    public static HpBar Create(string objectName, Transform parent)
    {
        Image frame = UiKit.NewImage(objectName, parent, Color.white, UiArt.Instance.gauge);
        frame.type = Image.Type.Sliced;
        RectTransform area = UiKit.NewRect("Area", frame.transform);
        UiKit.Stretch(area, UiKit.Dot * 4f);

        HpBar bar = frame.gameObject.AddComponent<HpBar>();
        bar._rect = frame.rectTransform;

        Image ghost = NewLayer("Ghost", area, UiKit.Stripe);
        ghost.type = Image.Type.Tiled;
        bar._ghost = ghost.rectTransform;
        bar._fillImage = NewLayer("Bar", area, null);
        bar._fill = bar._fillImage.rectTransform;

        // 칸을 나누는 검은 선
        for (int i = 1; i < Ticks; i++)
        {
            RectTransform rect = UiKit.NewImage("Tick", area, Color.black).rectTransform;
            rect.anchorMin = new Vector2((float)i / Ticks, 0f);
            rect.anchorMax = new Vector2((float)i / Ticks, 1f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(UiKit.Dot, 0f);
        }

        bar._flash = UiKit.NewImage("Flash", area, Color.white);
        UiKit.Stretch(bar._flash.rectTransform);
        bar._flash.enabled = false;

        bar.Apply();
        return bar;
    }

    private static Image NewLayer(string objectName, Transform parent, Sprite sprite)
    {
        Image image = UiKit.NewImage(objectName, parent, Color.white, sprite);
        RectTransform rect = image.rectTransform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(0f, 0.5f);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        return image;
    }

    /// <summary>값을 알려 준다. 매 프레임 불러도 된다 (바뀌었을 때만 움직인다). instant: 연출 없이 바로 맞춘다.</summary>
    public void Set(int value, int max, bool instant = false)
    {
        max = Mathf.Max(1, max);
        value = Mathf.Clamp(value, 0, max);
        if (!instant && value == _value && max == _max) return;

        float before = _target;
        bool first = _value < 0;
        _value = value;
        _max = max;
        _target = (float)value / max;

        if (instant || first)
        {
            _shown = _target;
            _chipRatio = _target;
            _flashLeft = 0f;
            _shake = 0f;
            _bounce = 0f;
            Apply();
            return;
        }

        if (_target < before)
        {
            // 깎였다
            float lost = before - _target;
            _chipRatio = Mathf.Max(_chipRatio, _shown);
            _shown = _target;
            _chipWait = ChipWait;
            _flashLeft = FlashTime;
            _shake = Mathf.Lerp(5f, 16f, Mathf.Clamp01(lost * 2.5f));
        }
        else if (_target > before)
        {
            // 찼다 (막대는 Update 에서 따라 차오른다)
            _bounce = 1f;
        }
    }

    private void Update()
    {
        if (_value < 0) return;

        float delta = Time.deltaTime;

        if (_shown < _target) _shown = Mathf.MoveTowards(_shown, _target, FillSpeed * delta);
        else _shown = _target;

        if (_chipWait > 0f) _chipWait -= delta;
        else _chipRatio = Mathf.MoveTowards(_chipRatio, _shown, ChipSpeed * delta);
        if (_chipRatio < _shown) _chipRatio = _shown;

        _flashLeft = Mathf.MoveTowards(_flashLeft, 0f, delta);
        _shake = Mathf.MoveTowards(_shake, 0f, 42f * delta);
        _bounce = Mathf.MoveTowards(_bounce, 0f, 4f * delta);

        Apply();
    }

    private void Apply()
    {
        SetWidth(_fill, _shown);
        SetWidth(_ghost, Mathf.Max(_shown, Mathf.Max(_chipRatio, _target)));

        // 얼마 안 남았으면 흰 칸이 꺼졌다 켜진다 (그 뒤의 줄무늬가 보인다)
        _fillImage.enabled = _value <= 0 || _target > LowRatio || Mathf.Repeat(Time.unscaledTime, 0.5f) < 0.3f;
        // 두 번 번쩍인다: 켜짐, 꺼짐, 켜짐
        _flash.enabled = _flashLeft > 0f && (_flashLeft > FlashTime * 0.67f || _flashLeft < FlashTime * 0.33f);

        // 흔들림과 부풀기
        if (!_homeKnown)
        {
            if (_shake <= 0f && _bounce <= 0f) return;
            _home = _rect.anchoredPosition;
            _homeKnown = true;
        }

        Vector2 offset = _shake > 0f ? new Vector2(Mathf.Round(Random.Range(-_shake, _shake)), Mathf.Round(Random.Range(-_shake, _shake) * 0.6f)) : Vector2.zero;
        _rect.anchoredPosition = _home + offset;

        float bump = Mathf.Sin(_bounce * Mathf.PI);
        _rect.localScale = new Vector3(1f + bump * 0.04f, 1f + bump * 0.3f, 1f);

        if (_shake <= 0f && _bounce <= 0f) _homeKnown = false;
    }

    private static void SetWidth(RectTransform rect, float ratio)
    {
        rect.anchorMax = new Vector2(Mathf.Clamp01(ratio), 1f);
    }
}
