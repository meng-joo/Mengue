using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;

/// <summary>
/// 적의 시야를 바닥 칸으로 보여 준다. 적이 바라보는 쪽으로 부채꼴처럼 퍼지고, 이 칸에 들어가면 들킨다.
/// 평소에는 은은하게, 들킨 뒤에는 밝게 깜빡인다. 적의 머리 위에 뜨는 느낌표·물음표도 여기서 그린다.
/// 적의 자식이 아니라 따로 떠 있는 오브젝트다 (적이 돌거나 뛰어도 바닥 표시는 반듯하게 있도록).
/// </summary>
public class EnemySight : MonoBehaviour
{
    private const float Height = 0.07f;      // 블록 윗면보다 살짝 위
    private const float TileSize = 0.94f;

    private static readonly int _tintId = Shader.PropertyToID("_TintColor");

    private Enemy _enemy;
    private Mesh _mesh;
    private MeshRenderer _renderer;
    private MaterialPropertyBlock _block;
    private Color _color;
    private bool _alarmed;
    private float _blink;

    private TextMeshPro _mark;
    private Transform _markRoot;

    private readonly List<Vector3> _vertices = new List<Vector3>();
    private readonly List<Vector2> _uvs = new List<Vector2>();
    private readonly List<Color> _colors = new List<Color>();
    private readonly List<int> _triangles = new List<int>();

    public static EnemySight Create(Enemy enemy, Color color, Transform parent)
    {
        GameObject go = new GameObject(enemy.name + "_Sight");
        go.transform.SetParent(parent, false);

        EnemySight sight = go.AddComponent<EnemySight>();
        sight._enemy = enemy;
        sight._color = color;
        sight.Build();
        return sight;
    }

    private void Build()
    {
        _mesh = new Mesh();
        _mesh.name = "EnemySight";
        _mesh.MarkDynamic();

        gameObject.AddComponent<MeshFilter>().sharedMesh = _mesh;
        _renderer = gameObject.AddComponent<MeshRenderer>();
        _renderer.sharedMaterial = Fx.Blended(Fx.Shape.Square);
        _renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        _renderer.receiveShadows = false;
        _block = new MaterialPropertyBlock();

        transform.position = new Vector3(_enemy.GridX, 0f, _enemy.GridZ);
        Rebuild();
    }

    private void OnDestroy()
    {
        if (_mesh != null) Destroy(_mesh);
    }

    /// <summary>적이 움직이거나 돌아선 뒤: 보이는 칸을 다시 그린다.</summary>
    public void Rebuild()
    {
        _vertices.Clear();
        _uvs.Clear();
        _colors.Clear();
        _triangles.Clear();

        int range = _enemy.SightRange;
        float half = TileSize * 0.5f;

        for (int x = _enemy.GridX - range - 4; x <= _enemy.GridX + range + 4; x++)
        {
            for (int z = _enemy.GridZ - range - 4; z <= _enemy.GridZ + range + 4; z++)
            {
                int distance = _enemy.SightDistance(x, z);
                if (distance <= 0) continue;
                if (!Setting.IsCaveFloor(x, z)) continue;

                // 멀수록 옅게
                float alpha = Mathf.Lerp(1f, 0.38f, (distance - 1f) / Mathf.Max(1f, range - 1f));
                float cx = x - _enemy.GridX;
                float cz = z - _enemy.GridZ;

                int first = _vertices.Count;
                _vertices.Add(new Vector3(cx - half, Height, cz - half));
                _vertices.Add(new Vector3(cx - half, Height, cz + half));
                _vertices.Add(new Vector3(cx + half, Height, cz + half));
                _vertices.Add(new Vector3(cx + half, Height, cz - half));
                _uvs.Add(new Vector2(0f, 0f));
                _uvs.Add(new Vector2(0f, 1f));
                _uvs.Add(new Vector2(1f, 1f));
                _uvs.Add(new Vector2(1f, 0f));
                Color color = new Color(1f, 1f, 1f, alpha);
                for (int i = 0; i < 4; i++) _colors.Add(color);
                _triangles.Add(first);
                _triangles.Add(first + 1);
                _triangles.Add(first + 2);
                _triangles.Add(first);
                _triangles.Add(first + 2);
                _triangles.Add(first + 3);
            }
        }

        _mesh.Clear();
        _mesh.SetVertices(_vertices);
        _mesh.SetUVs(0, _uvs);
        _mesh.SetColors(_colors);
        _mesh.SetTriangles(_triangles, 0);
        _mesh.RecalculateBounds();
    }

    /// <summary>적이 옮겨 간 칸으로 따라간다. 칸 모양은 새 자리 기준으로 그리므로 바로 옮긴다 (보이는 칸 = 실제로 들키는 칸).</summary>
    public void Follow()
    {
        transform.position = new Vector3(_enemy.GridX, 0f, _enemy.GridZ);
    }

    /// <summary>들켰을 때 true: 밝게 빨리 깜빡인다.</summary>
    public void SetAlarmed(bool alarmed)
    {
        _alarmed = alarmed;
    }

    private void Update()
    {
        _blink += Time.deltaTime * (_alarmed ? 11f : 2.2f);
        float pulse = 0.5f + 0.5f * Mathf.Sin(_blink);
        float strength = _alarmed ? Mathf.Lerp(0.5f, 0.85f, pulse) : Mathf.Lerp(0.2f, 0.32f, pulse);

        // 옛 파티클 셰이더는 틴트의 2배를 낸다
        _block.SetColor(_tintId, new Color(_color.r * 0.5f, _color.g * 0.5f, _color.b * 0.5f, strength * 0.5f));
        _renderer.SetPropertyBlock(_block);

        if (_markRoot != null && _markRoot.gameObject.activeSelf)
        {
            _markRoot.position = _enemy.transform.position + new Vector3(0f, 1.2f, 0.75f + _enemy.BodyRadius);
        }
    }

    #region 머리 위 표시
    /// <summary>적의 머리 위에 글자를 띄운다. ("!" 들켰다, "?" 놓쳤다)</summary>
    public void ShowMark(string content, Color color)
    {
        if (_mark == null)
        {
            GameObject go = new GameObject("Mark");
            go.transform.SetParent(transform, false);
            // 필드 카메라는 바로 위에서 내려다본다. 글자도 위를 보게 눕힌다
            go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            _mark = FloatingText.NewWorldText(go, content, 13f);
            _mark.color = color;
            _markRoot = go.transform;
        }

        _mark.text = content;
        _mark.color = color;
        _markRoot.gameObject.SetActive(true);
        _markRoot.position = _enemy.transform.position + new Vector3(0f, 1.2f, 0.75f + _enemy.BodyRadius);
        _markRoot.DOKill();
        _markRoot.localScale = Vector3.one * 0.3f;
        _markRoot.DOScale(1f, 0.28f).SetEase(Ease.OutBack, 3f).SetLink(_markRoot.gameObject);
    }

    public void HideMark()
    {
        if (_markRoot != null) _markRoot.gameObject.SetActive(false);
    }
    #endregion
}
