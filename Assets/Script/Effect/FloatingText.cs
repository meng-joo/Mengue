using TMPro;
using UnityEngine;

/// <summary>
/// 월드에 잠깐 떠오르는 글자 (피해 숫자, "완벽!", "기습!" 등). 보고 있는 카메라 쪽으로 늘 돌아선다.
/// FloatingText.Spawn(위치, 글, 색) 으로 만들고, 시간이 지나면 스스로 사라진다.
/// </summary>
[DefaultExecutionOrder(100)]    // 카메라의 LateUpdate 보다 나중에
public class FloatingText : MonoBehaviour
{
    private TextMeshPro _text;
    private Vector3 _start;
    private Color _color;
    private float _rise;
    private float _life;
    private float _age;
    private float _scale;

    /// <param name="size">글자 크기. 어느 카메라에서 보든 화면에서 같은 크기다 (대략 화면 높이의 size %)</param>
    /// <param name="rise">떠오르는 높이 (필드 화면의 칸 수 기준)</param>
    public static FloatingText Spawn(Vector3 position, string content, Color color, float size = 5f, float rise = 0.8f, float life = 0.9f)
    {
        GameObject go = new GameObject("FloatingText");
        FloatingText floating = go.AddComponent<FloatingText>();
        floating._text = NewWorldText(go, content, color, size);
        floating._start = position;
        floating._color = color;
        floating._rise = rise;
        floating._life = life;
        floating._scale = 1f;
        floating.Apply();
        return floating;
    }

    /// <summary>월드에 놓는 글자 하나를 만든다. (안내 표시, 적 머리 위의 느낌표도 이것을 쓴다)</summary>
    public static TextMeshPro NewWorldText(GameObject go, string content, Color color, float size)
    {
        TextMeshPro text = go.AddComponent<TextMeshPro>();
        if (Fx.Font != null) text.font = Fx.Font;
        text.fontSize = size;
        text.fontStyle = FontStyles.Bold;
        text.alignment = TextAlignmentOptions.Center;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.overflowMode = TextOverflowModes.Overflow;
        text.color = color;
        text.rectTransform.sizeDelta = new Vector2(12f, 2f);
        text.text = content;
        return text;
    }

    /// <summary>
    /// 그 자리의 글자가 화면에서 늘 같은 크기로 보이게 하는 배율. 필드 카메라(직교, 크기 5)에서 1이다.
    /// 전투 카메라는 원근이라 가까운 글자는 커지고 먼 글자는 작아지는데, 그 차이를 없앤다.
    /// </summary>
    public static float ViewScale(Camera view, Vector3 position)
    {
        const float ReferenceSize = 5f;
        if (view == null) return 1f;
        if (view.orthographic) return view.orthographicSize / ReferenceSize;

        float depth = Mathf.Max(0.5f, Vector3.Dot(position - view.transform.position, view.transform.forward));
        return depth * Mathf.Tan(view.fieldOfView * 0.5f * Mathf.Deg2Rad) / ReferenceSize;
    }

    /// <summary>지금 화면을 그리고 있는 카메라 (전투 중이면 전투 카메라).</summary>
    public static Camera ViewCamera
    {
        get
        {
            PlayerBehave player = PlayerBehave.instance;
            if (player != null)
            {
                if (player._battleCam != null && player._battleCam.isActiveAndEnabled) return player._battleCam;
                if (player.maincam != null) return player.maincam;
            }
            return Camera.main;
        }
    }

    // 카메라가 움직인 뒤에 맞춘다 (각도가 바뀐 바로 그 프레임에 글자가 옆이나 뒤를 보지 않게)
    private void LateUpdate()
    {
        _age += Time.deltaTime;
        if (_age >= _life)
        {
            Destroy(gameObject);
            return;
        }
        Apply();
    }

    private void Apply()
    {
        float t = _age / _life;

        // 튀어나오듯 커졌다가(처음 15%) 제 크기로, 끝 35% 동안 흐려진다
        float pop = t < 0.15f ? Mathf.Lerp(0.3f, 1.25f, t / 0.15f) : Mathf.Lerp(1.25f, 1f, Mathf.Clamp01((t - 0.15f) / 0.15f));
        float fade = Mathf.Clamp01((1f - t) / 0.35f);
        float rise = 1f - (1f - t) * (1f - t);

        Camera view = ViewCamera;
        Vector3 up = view != null ? view.transform.up : Vector3.up;
        float viewScale = ViewScale(view, _start);
        transform.position = _start + up * (_rise * rise * viewScale);
        if (view != null) transform.rotation = view.transform.rotation;
        transform.localScale = Vector3.one * (pop * _scale * viewScale);

        Color color = _color;
        color.a *= fade;
        _text.color = color;
    }
}
