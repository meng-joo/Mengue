using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 화면 오른쪽 위의 미니맵. 지금 있는 맵(집 또는 동굴) 전체를 한 칸 = 한 점으로 그린다.
/// 나(흰색, 뛰는 네모), 적(빨강. 나를 알아챈 적은 깜빡인다), 코인(어두운 금색), 계단·상점·설정과
/// 상자·행운·이벤트·보스 칸·의뢰 게시판(칸의 색 그대로)이 보인다.
/// 걸어 다닐 때만 보이고 전투·상점·설정 창에서는 숨는다. 씬에는 없고 StateUI 가 실행 중에 만든다.
/// </summary>
public class Minimap : MonoBehaviour
{
    /// <summary>한 변의 길이. 동굴(41칸)의 한 칸이 1080p 에서 7화소로 딱 떨어진다.</summary>
    private const float Size = 287f;
    private const float Border = 3f;
    private const float Right = 22f;
    private const float Top = 97f;
    /// <summary>다시 그리는 간격(초).</summary>
    private const float Interval = 0.1f;

    /// <summary>미니맵이 차지하는 높이 (그 아래에 다른 것을 놓을 때).</summary>
    public const float Bottom = Top + Size + Border * 2f;

    private static readonly Color32 FloorColor = new Color32(22, 22, 30, 255);
    private static readonly Color32 WallColor = new Color32(120, 120, 132, 255);
    private static readonly Color32 CoinColor = new Color32(120, 92, 24, 255);
    private static readonly Color32 EnemyColor = new Color32(255, 70, 70, 255);
    private static readonly Color32 EnemyAwareColor = new Color32(255, 235, 235, 255);
    private static readonly Color32 StoreColor = new Color32(255, 200, 64, 255);
    private static readonly Color32 SettingColor = new Color32(140, 255, 90, 255);
    private static readonly Color32 StairColor = new Color32(140, 216, 255, 255);

    private CanvasGroup _group;
    private RawImage _image;
    private RectTransform _marker;
    private Texture2D _texture;
    private Color32[] _pixels;

    private bool _cave;
    private int _minX, _minZ, _width, _height;
    private float _timer;

    public static Minimap Create(Transform canvas)
    {
        RectTransform inside;
        Image frame = UiKit.NewBox("Minimap", canvas, new Color(0.8f, 0.8f, 0.85f, 1f), new Color(0.03f, 0.03f, 0.05f, 0.94f), Border, out inside);
        RectTransform rect = frame.rectTransform;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(1f, 1f);
        rect.anchoredPosition = new Vector2(-Right, -Top);
        rect.sizeDelta = new Vector2(Size + Border * 2f, Size + Border * 2f);
        frame.transform.SetAsFirstSibling();

        Minimap map = frame.gameObject.AddComponent<Minimap>();
        map._group = frame.gameObject.AddComponent<CanvasGroup>();
        map._group.blocksRaycasts = false;
        map._group.interactable = false;
        map._group.alpha = 0f;

        RectTransform imageRect = UiKit.NewRect("Map", inside);
        UiKit.Stretch(imageRect);
        map._image = imageRect.gameObject.AddComponent<RawImage>();
        map._image.raycastTarget = false;

        Image marker = UiKit.NewImage("Player", imageRect, Color.white);
        map._marker = marker.rectTransform;
        map._marker.pivot = new Vector2(0.5f, 0.5f);
        return map;
    }

    private void OnDestroy()
    {
        if (_texture != null) Destroy(_texture);
    }

    private void Update()
    {
        PlayerBehave player = PlayerBehave.instance;
        Setting setting = player != null ? player._setting : null;
        if (setting == null)
        {
            _group.alpha = 0f;
            return;
        }

        // 걸어 다닐 때만 보인다
        PlayerBehave.PlayerState state = PlayerBehave._playerState;
        bool show = !setting.IsTransitioning && (state == PlayerBehave.PlayerState.IDLE || state == PlayerBehave.PlayerState.INEVENT);
        _group.alpha = Mathf.MoveTowards(_group.alpha, show ? 1f : 0f, Time.unscaledDeltaTime * 5f);
        if (!show) return;

        if (_texture == null || _cave != setting.InCave) Rebuild(setting.InCave);

        _timer -= Time.unscaledDeltaTime;
        if (_timer <= 0f)
        {
            _timer = Interval;
            Draw(setting, player);
        }

        // 내 위치는 매 프레임 맞춘다 (걷는 동안 부드럽게 따라오도록)
        Vector3 position = player.transform.position;
        Vector2 anchor = new Vector2((position.x - _minX + 0.5f) / _width, (position.z - _minZ + 0.5f) / _height);
        _marker.anchorMin = _marker.anchorMax = anchor;
        _marker.anchoredPosition = Vector2.zero;

        float tile = Size / _width;
        float pulse = 1f + 0.25f * Mathf.Max(0f, Mathf.Sin(Time.unscaledTime * 7f));
        _marker.sizeDelta = Vector2.one * Mathf.Max(11f, tile + 4f) * pulse;
    }

    // 맵이 바뀌었다: 그 크기의 그림을 새로 만든다 (벽까지 포함)
    private void Rebuild(bool cave)
    {
        _cave = cave;
        _minX = cave ? Setting.CaveMinX : Setting.MinX;
        _minZ = cave ? Setting.CaveMinZ : Setting.MinZ;
        _width = (cave ? Setting.CaveMaxX : Setting.MaxX) - _minX + 1;
        _height = (cave ? Setting.CaveMaxZ : Setting.MaxZ) - _minZ + 1;

        if (_texture != null) Destroy(_texture);
        _texture = new Texture2D(_width, _height, TextureFormat.RGBA32, false);
        _texture.filterMode = FilterMode.Point;
        _texture.wrapMode = TextureWrapMode.Clamp;
        _texture.hideFlags = HideFlags.DontSave;
        _pixels = new Color32[_width * _height];
        _image.texture = _texture;
        _timer = 0f;
    }

    private void Draw(Setting setting, PlayerBehave player)
    {
        bool blink = Mathf.Repeat(Time.unscaledTime, 0.5f) < 0.25f;

        // 바닥과 벽, 코인
        for (int z = 0; z < _height; z++)
        {
            for (int x = 0; x < _width; x++)
            {
                bool wall = x == 0 || z == 0 || x == _width - 1 || z == _height - 1;
                Color32 color = wall ? WallColor : FloorColor;
                if (!wall && _cave && setting.HasCoin(x + _minX, z + _minZ)) color = CoinColor;
                _pixels[z * _width + x] = color;
            }
        }

        // 특수 칸
        List<BlockInformation> blocks = GameManager.instance.blockInfo;
        for (int i = 0; i < blocks.Count; i++)
        {
            BlockInformation block = blocks[i];
            if (block.is_Boss && !blink) continue;      // 보스 칸은 깜빡인다
            Plot(block._x, block._z, BlockColor(block));
        }

        // 적 (보스는 몸이 3x3 칸)
        if (_cave)
        {
            IReadOnlyList<Enemy> enemies = setting.Enemies;
            for (int i = 0; i < enemies.Count; i++)
            {
                Enemy enemy = enemies[i];
                if (enemy == null) continue;

                Color32 color = enemy.IsAware && blink ? EnemyAwareColor : EnemyColor;
                int radius = enemy.BodyRadius;
                for (int dz = -radius; dz <= radius; dz++)
                {
                    for (int dx = -radius; dx <= radius; dx++) Plot(enemy.GridX + dx, enemy.GridZ + dz, color);
                }
            }
        }

        _texture.SetPixels32(_pixels);
        _texture.Apply(false);
    }

    private void Plot(int x, int z, Color32 color)
    {
        int px = x - _minX;
        int pz = z - _minZ;
        if (px < 0 || pz < 0 || px >= _width || pz >= _height) return;
        _pixels[pz * _width + px] = color;
    }

    private static Color32 BlockColor(BlockInformation block)
    {
        if (block.isStore) return StoreColor;
        if (block.is_Setting) return SettingColor;
        if (block.is_Stair) return StairColor;
        if (block.is_Chest) return SpecialTiles.ColorOf(SpecialTiles.Kind.Chest);
        if (block.is_Luck) return SpecialTiles.ColorOf(SpecialTiles.Kind.Luck);
        if (block.is_Event) return SpecialTiles.ColorOf(SpecialTiles.Kind.Event);
        if (block.is_Boss) return SpecialTiles.ColorOf(SpecialTiles.Kind.Boss);
        if (block.is_Quest) return SpecialTiles.ColorOf(SpecialTiles.Kind.Quest);
        return WallColor;
    }
}
