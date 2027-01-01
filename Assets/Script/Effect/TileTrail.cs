using UnityEngine;

/// <summary>
/// 플레이어가 지나간 칸이 잠깐 빛났다가 사라지는 자국.
/// 블록의 재질은 건드리지 않고, 칸 바로 위에 빛나는 판을 올렸다가 지운다. 판은 미리 만들어 두고 돌려 쓴다.
/// </summary>
public class TileTrail : MonoBehaviour
{
    private const int PoolSize = 28;
    private const float Life = 0.75f;
    /// <summary>블록 윗면(0.05)보다 살짝 위.</summary>
    private const float Height = 0.062f;
    private const float StartAlpha = 0.5f;

    private static readonly int _tintId = Shader.PropertyToID("_TintColor");

    private Transform[] _tiles;
    private MeshRenderer[] _renderers;
    private float[] _age;
    private Color[] _colors;
    private MaterialPropertyBlock _block;
    private int _next;

    public static TileTrail Create()
    {
        GameObject go = new GameObject("__TileTrail");
        return go.AddComponent<TileTrail>();
    }

    private void Awake()
    {
        _tiles = new Transform[PoolSize];
        _renderers = new MeshRenderer[PoolSize];
        _age = new float[PoolSize];
        _colors = new Color[PoolSize];
        _block = new MaterialPropertyBlock();

        Material material = Fx.Additive(Fx.Shape.Square);
        for (int i = 0; i < PoolSize; i++)
        {
            GameObject tile = GameObject.CreatePrimitive(PrimitiveType.Quad);
            tile.name = "Trail";
            Destroy(tile.GetComponent<Collider>());
            tile.transform.SetParent(transform, false);
            tile.transform.rotation = Quaternion.Euler(90f, 0f, 0f);

            MeshRenderer renderer = tile.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;

            _tiles[i] = tile.transform;
            _renderers[i] = renderer;
            _age[i] = Life;
            tile.SetActive(false);
        }
    }

    /// <summary>그 칸을 빛나게 한다.</summary>
    public void Light(int x, int z, Color color)
    {
        int i = _next;
        _next = (_next + 1) % PoolSize;

        _age[i] = 0f;
        _colors[i] = color;
        _tiles[i].position = new Vector3(x, Height, z);
        _tiles[i].gameObject.SetActive(true);
        Apply(i);
    }

    /// <summary>남아 있는 자국을 모두 지운다. (맵이 바뀔 때, 전투에 들어갈 때)</summary>
    public void Clear()
    {
        for (int i = 0; i < PoolSize; i++)
        {
            _age[i] = Life;
            _tiles[i].gameObject.SetActive(false);
        }
    }

    private void Update()
    {
        float delta = Time.deltaTime;
        for (int i = 0; i < PoolSize; i++)
        {
            if (_age[i] >= Life) continue;

            _age[i] += delta;
            if (_age[i] >= Life)
            {
                _tiles[i].gameObject.SetActive(false);
                continue;
            }
            Apply(i);
        }
    }

    private void Apply(int i)
    {
        float t = _age[i] / Life;
        float fade = (1f - t) * (1f - t);

        // 옛 파티클 셰이더는 틴트의 2배를 낸다. 0.5 가 원래 밝기
        Color color = _colors[i];
        _block.SetColor(_tintId, new Color(color.r * 0.5f, color.g * 0.5f, color.b * 0.5f, StartAlpha * fade * 0.5f));
        _renderers[i].SetPropertyBlock(_block);
        _tiles[i].localScale = Vector3.one * Mathf.Lerp(0.98f, 0.8f, t);
    }
}
