using UnityEngine;

/// <summary>
/// 톡 튀어나왔다 사라지는 작은 그림 하나. <see cref="Fx.Icon"/> 이 만들고, 시간이 지나면 스스로 사라진다.
/// 떠오르는 글자(<see cref="FloatingText"/>)처럼 매 프레임 카메라를 보고 크기를 맞춘다.
/// 그래서 카메라가 바뀌거나 옮겨 가는 중에도 화면에서 늘 같은 크기다.
/// </summary>
[DefaultExecutionOrder(100)]    // 카메라의 LateUpdate 보다 나중에
public class FxIcon : MonoBehaviour
{
    private const float Rise = 0.22f;       // 솟는 높이 (배율 1, 필드 카메라 기준)

    private static Mesh _quad;

    private Vector3 _start;
    private Vector2 _texels;
    private float _scale;
    private float _life;
    private float _age;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        _quad = null;
    }

    public static void Spawn(Material material, Vector3 position, float scale, float life)
    {
        GameObject go = new GameObject("FxIcon");
        go.AddComponent<MeshFilter>().sharedMesh = Quad();
        MeshRenderer renderer = go.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;

        FxIcon icon = go.AddComponent<FxIcon>();
        icon._start = position;
        icon._texels = new Vector2(material.mainTexture.width, material.mainTexture.height);
        icon._scale = scale;
        icon._life = Mathf.Max(0.05f, life);
        icon.Apply();
    }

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

        // 크기는 계단처럼 바뀐다: 튀어나올 때 잠깐 크고, 끝나기 직전에 작아진다
        float step = t < 0.125f ? 1.35f : (t < 0.875f ? 1f : 0.6f);
        // 톡 솟았다가 금방 멈춘다
        float left = 1f - Mathf.Clamp01(t * 2f);
        float rise = 1f - left * left * left;

        Camera view = FloatingText.ViewCamera;
        float viewScale = FloatingText.ViewScale(view, _start);
        float unit = Fx.Pixel * _scale * step * viewScale;

        Vector3 up = view != null ? view.transform.up : Vector3.up;
        transform.position = _start + up * (Rise * _scale * rise * viewScale);
        if (view != null) transform.rotation = view.transform.rotation;
        transform.localScale = new Vector3(_texels.x * unit, _texels.y * unit, 1f);
    }

    // 한 변이 1인 네모 (정점 색은 흰색: 파티클 셰이더가 정점 색을 곱한다)
    private static Mesh Quad()
    {
        if (_quad != null) return _quad;

        _quad = new Mesh();
        _quad.name = "FxIcon";
        _quad.hideFlags = HideFlags.DontSave;
        _quad.vertices = new[] { new Vector3(-0.5f, -0.5f), new Vector3(0.5f, -0.5f), new Vector3(-0.5f, 0.5f), new Vector3(0.5f, 0.5f) };
        _quad.uv = new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f) };
        _quad.colors32 = new[] { new Color32(255, 255, 255, 255), new Color32(255, 255, 255, 255), new Color32(255, 255, 255, 255), new Color32(255, 255, 255, 255) };
        _quad.triangles = new[] { 0, 2, 1, 2, 3, 1 };
        _quad.RecalculateBounds();
        return _quad;
    }
}
