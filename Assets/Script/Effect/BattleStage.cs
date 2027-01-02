using DG.Tweening;
using UnityEngine;

/// <summary>
/// 전투 무대의 어둠. 싸우는 자리만 밝고, 멀어질수록 검게 사라진다.
///   - 바닥·벽·코인·특수 칸: 거리에 따라 셰이더가 어둡게 한다 (MengueStage.hlsl. 여기서 값을 넣는다)
///   - 하늘: 지평선 쪽을 검은 띠로 덮는다. 위로 갈수록 옅어져서, 바닥의 어둠과 하늘이 이어져 보인다
/// 전투 카메라(<see cref="BattleCamera"/>)가 만들고, 카메라가 켜져 있는 동안에만 쓴다.
/// </summary>
public class BattleStage : MonoBehaviour
{
    #region 어둠의 크기 (무대의 가운데에서 잰 칸 수)
    private const float Clear = 3.5f;           // 여기까지는 그대로 보인다
    private const float Dark = 12f;             // 여기부터는 완전히 검다
    private const float BossClear = 5f;         // 보스전은 둘 사이가 멀고 카메라도 더 물러난다
    private const float BossDark = 15f;
    private const float NearSide = 0.5f;        // 카메라 앞의 바닥은 거리를 이만큼만 친다 (발밑까지 어두워지지 않게)
    private const float OpenDistance = 45f;     // 전투가 시작될 때 어둠이 밀려오기 시작하는 거리 (동굴의 끝)
    private const float CloseTime = 1.1f;       // 그 어둠이 제자리까지 오는 시간(초)
    #endregion

    #region 하늘을 덮는 띠 (무대를 둘러싼 원통)
    private const int Sides = 32;
    private const float VeilRadius = 90f;
    // 맨 아래 줄은 가운데로 모여서 바닥을 막는다 (맵의 끝에서 벽 너머를 내려다봐도 하늘이 비치지 않게)
    private static readonly float[] _veilHeights = { -60f, -30f, 5f, 11f, 18f, 26f, 36f, 48f };
    private static readonly float[] _veilAlphas = { 1f, 1f, 1f, 0.88f, 0.64f, 0.36f, 0.13f, 0f };
    #endregion

    private static readonly int _stageId = Shader.PropertyToID("_MengueStage");
    private static readonly int _viewId = Shader.PropertyToID("_MengueStageView");

    private Mesh _mesh;
    private Material _material;
    private Vector3 _center;
    private float _clear, _dark;
    private Tween _closing;

    public static BattleStage Create()
    {
        GameObject go = new GameObject("__BattleStage");
        BattleStage stage = go.AddComponent<BattleStage>();
        stage.BuildVeil();
        go.SetActive(false);
        return stage;
    }

    private void OnDisable()
    {
        if (_closing != null && _closing.IsActive()) _closing.Kill();
        _closing = null;
        Shader.SetGlobalVector(_stageId, Vector4.zero);     // 필드의 화면은 그대로여야 한다
    }

    private void OnDestroy()
    {
        if (_mesh != null) Destroy(_mesh);
        if (_material != null) Destroy(_material);
    }

    /// <summary>전투가 시작됐다: delay 초 뒤에 동굴의 끝에서부터 어둠이 밀려와 두 캐릭터의 둘레만 남긴다.</summary>
    public void Show(Vector3 player, Vector3 enemy, bool boss, float delay)
    {
        _center = (player + enemy) * 0.5f;
        transform.position = new Vector3(_center.x, 0f, _center.z);
        gameObject.SetActive(true);

        float clear = boss ? BossClear : Clear, dark = boss ? BossDark : Dark;
        float closed = 0f;
        if (_closing != null && _closing.IsActive()) _closing.Kill();
        _closing = DOTween.To(() => closed, value =>
        {
            closed = value;
            _clear = Mathf.Lerp(OpenDistance * 0.5f, clear, value);
            _dark = Mathf.Lerp(OpenDistance, dark, value);
        }, 1f, CloseTime).SetDelay(delay).SetEase(Ease.OutCubic).SetLink(gameObject);
        _clear = OpenDistance * 0.5f;
        _dark = OpenDistance;
    }

    public void Hide()
    {
        gameObject.SetActive(false);
    }

    /// <summary>카메라가 보는 쪽. 카메라가 움직일 때마다 부른다.</summary>
    public void Aim(Vector3 forward)
    {
        if (!gameObject.activeSelf) return;

        Vector2 view = new Vector2(forward.x, forward.z);
        view = view.sqrMagnitude > 0.0001f ? view.normalized : Vector2.up;
        Shader.SetGlobalVector(_stageId, new Vector4(_center.x, _center.z, _clear, _dark));
        Shader.SetGlobalVector(_viewId, new Vector4(view.x, view.y, NearSide, 0f));
    }

    // 무대를 둘러싼 검은 원통. 아래는 꽉 막혀 있고 위로 갈수록 비친다
    private void BuildVeil()
    {
        int rows = _veilHeights.Length;
        Vector3[] vertices = new Vector3[(Sides + 1) * rows];
        Color[] colors = new Color[vertices.Length];
        int[] triangles = new int[Sides * (rows - 1) * 6];

        int t = 0;
        for (int side = 0; side <= Sides; side++)
        {
            float angle = side * Mathf.PI * 2f / Sides;
            for (int row = 0; row < rows; row++)
            {
                int at = side * rows + row;
                float radius = row == 0 ? 0f : VeilRadius;
                vertices[at] = new Vector3(Mathf.Cos(angle) * radius, _veilHeights[row], Mathf.Sin(angle) * radius);
                colors[at] = new Color(0f, 0f, 0f, _veilAlphas[row]);
                if (side == Sides || row == rows - 1) continue;

                triangles[t++] = at;
                triangles[t++] = at + 1;
                triangles[t++] = at + rows;
                triangles[t++] = at + rows;
                triangles[t++] = at + 1;
                triangles[t++] = at + rows + 1;
            }
        }

        _mesh = new Mesh();
        _mesh.name = "BattleVeil";
        _mesh.vertices = vertices;
        _mesh.uv = new Vector2[vertices.Length];
        _mesh.colors = colors;
        _mesh.triangles = triangles;

        _material = new Material(Shader.Find("Sprites/Default"));       // 양면, 정점의 색을 그대로 쓴다. (빌드에 늘 들어가는 셰이더다)
        _material.renderQueue = 2600;       // 하늘 바로 다음. 다른 반투명(이펙트, 글자)보다 먼저 그려야 그것들을 덮지 않는다

        gameObject.AddComponent<MeshFilter>().sharedMesh = _mesh;
        MeshRenderer veil = gameObject.AddComponent<MeshRenderer>();
        veil.sharedMaterial = _material;
        veil.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        veil.receiveShadows = false;
    }
}
