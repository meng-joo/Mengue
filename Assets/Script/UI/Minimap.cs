using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 화면 오른쪽 위의 미니맵. 동굴에서는 나를 가운데에 두고 화면보다 조금 먼 곳까지만(19x19칸), 집에서는 집 전체를 그린다.
/// 한 칸이 7x7 점이라 적·상자·행운·이벤트·보스·계단·코인이 저마다 다른 그림으로 보이고, 아래의 범례가 무엇인지 알려 준다.
/// 지도 밖에 있는 계단과 보스 칸은 그쪽 가장자리에 표시한다.
/// 걸어 다닐 때만 보이고 전투·상점·설정 창에서는 숨는다. 씬에는 없고 StateUI 가 실행 중에 만든다.
/// </summary>
public class Minimap : MonoBehaviour
{
    /// <summary>한 칸의 점 수.</summary>
    private const int Cell = 7;
    /// <summary>동굴에서 보이는 칸 수. 한 칸이 1080p 에서 18화소다.</summary>
    private const float CaveView = 19f;
    /// <summary>집에서 보이는 칸 수 (집은 11칸).</summary>
    private const float HomeView = 11.5f;
    private const float Size = 342f;
    private const float Border = 3f;
    private const float Right = 22f;
    private const float Top = 97f;
    private const float LegendHeight = 64f;
    /// <summary>다시 그리는 간격(초).</summary>
    private const float Interval = 0.1f;

    /// <summary>미니맵이 차지하는 높이 (그 아래에 다른 것을 놓을 때).</summary>
    public const float Bottom = Top + Size + LegendHeight + Border * 2f;

    private static readonly Color32 VoidColor = new Color32(6, 6, 9, 255);
    private static readonly Color32 FloorColor = new Color32(24, 24, 32, 255);
    private static readonly Color32 LineColor = new Color32(46, 46, 58, 255);
    private static readonly Color32 WallColor = new Color32(128, 128, 140, 255);
    private static readonly Color32 WallLineColor = new Color32(78, 78, 90, 255);
    private static readonly Color32 DarkColor = new Color32(12, 12, 16, 255);
    private static readonly Color32 CoinColor = new Color32(232, 176, 48, 255);
    private static readonly Color32 EnemyColor = new Color32(255, 70, 70, 255);
    private static readonly Color32 EnemyAwareColor = new Color32(255, 235, 235, 255);
    private static readonly Color32 StoreColor = new Color32(255, 200, 64, 255);
    private static readonly Color32 SettingColor = new Color32(140, 255, 90, 255);
    private static readonly Color32 StairColor = new Color32(140, 216, 255, 255);

    #region 그림 (7x7. 1 = 그 칸의 색, 2 = 흰색, 3 = 어두운 색)
    private static readonly string[] PlayerArt = { "1111111", "1333331", "1313131", "1333331", "1311131", "1333331", "1111111" };
    private static readonly string[] EnemyArt = { ".11111.", "1111111", "1311131", "1131311", "1111111", "1133311", ".11111." };
    private static readonly string[] CoinArt = { ".......", "..111..", ".11211.", ".12111.", ".11111.", "..111..", "......." };
    private static readonly string[] ChestArt = { ".......", ".11111.", "1111111", "3332333", "1112111", "1111111", "......." };
    private static readonly string[] LuckArt = { ".11.11.", "1111111", ".11111.", "..131..", ".11111.", "1111111", ".11.11." };
    private static readonly string[] EventArt = { ".11111.", "11...11", "....11.", "...11..", "...1...", ".......", "...1..." };
    private static readonly string[] BossArt = { ".11111.", "1111111", "1331331", "1111111", ".11111.", ".1.1.1.", "......." };
    private static readonly string[] StairArt = { ".......", ".....11", ".....11", "...1111", "...1111", ".111111", ".111111" };
    private static readonly string[] StoreArt = { "..111..", ".1...1.", "1111111", "1133311", "1131111", "1133311", ".11111." };     // 상점 칸의 쇼핑백
    private static readonly string[] SettingArt = { "...1...", ".11111.", ".1...1.", "11.1.11", ".1...1.", ".11111.", "...1..." };
    private static readonly string[] QuestArt = { "1111111", ".13331.", ".11111.", ".13331.", ".11111.", ".13331.", "1111111" };
    #endregion

    // 지도 밖에 있는 칸을 가리키는 표시
    private class EdgeMark
    {
        public RectTransform root;
    }

    private CanvasGroup _group;
    private RawImage _image;
    private RectTransform _marker;
    private Image _markerImage;
    private Texture2D _texture;
    private Color32[] _pixels;
    private EdgeMark _stairMark, _bossMark;
    private GameObject _caveLegend, _homeLegend;

    private bool _cave;
    private int _tiles;             // 그림에 들어 있는 칸 수 (보이는 것보다 둘레로 한 칸씩 많다. 걷는 동안 밀려 나올 자리)
    private int _originX, _originZ; // 그림의 왼쪽 아래 칸
    private float _timer;

    public static Minimap Create(Transform canvas)
    {
        RectTransform inside;
        Image frame = UiKit.NewBox("Minimap", canvas, new Color(0.8f, 0.8f, 0.85f, 1f), new Color(0.03f, 0.03f, 0.05f, 0.94f), Border, out inside);
        RectTransform rect = frame.rectTransform;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(1f, 1f);
        rect.anchoredPosition = new Vector2(-Right, -Top);
        rect.sizeDelta = new Vector2(Size + Border * 2f, Size + LegendHeight + Border * 2f);
        frame.transform.SetAsFirstSibling();

        Minimap map = frame.gameObject.AddComponent<Minimap>();
        map._group = frame.gameObject.AddComponent<CanvasGroup>();
        map._group.blocksRaycasts = false;
        map._group.interactable = false;
        map._group.alpha = 0f;

        RectTransform imageRect = UiKit.NewRect("Map", inside);
        UiKit.PlaceTopLeft(imageRect, 0f, 0f, Size, Size);
        map._image = imageRect.gameObject.AddComponent<RawImage>();
        map._image.raycastTarget = false;

        map._markerImage = UiKit.NewImage("Player", imageRect, Color.white, Art(PlayerArt, Color.white));
        map._marker = map._markerImage.rectTransform;
        map._marker.pivot = new Vector2(0.5f, 0.5f);

        map._stairMark = NewMark("StairMark", imageRect, StairArt, StairColor);
        map._bossMark = NewMark("BossMark", imageRect, BossArt, SpecialTiles.ColorOf(SpecialTiles.Kind.Boss));

        map._caveLegend = NewLegend("CaveLegend", inside,
            new[] { "적", "상자", "행운", "이벤트", "보스", "계단", "코인" },
            new[] { EnemyArt, ChestArt, LuckArt, EventArt, BossArt, StairArt, CoinArt },
            new Color[]
            {
                EnemyColor, SpecialTiles.ColorOf(SpecialTiles.Kind.Chest), SpecialTiles.ColorOf(SpecialTiles.Kind.Luck),
                SpecialTiles.ColorOf(SpecialTiles.Kind.Event), SpecialTiles.ColorOf(SpecialTiles.Kind.Boss), StairColor, CoinColor,
            });
        map._homeLegend = NewLegend("HomeLegend", inside,
            new[] { "상점", "설정", "의뢰", "동굴" },
            new[] { StoreArt, SettingArt, QuestArt, StairArt },
            new Color[] { StoreColor, SettingColor, SpecialTiles.ColorOf(SpecialTiles.Kind.Quest), StairColor });
        return map;
    }

    private static Sprite Art(string[] rows, Color color)
    {
        return PixelArt.Make(rows, color, Color.white, DarkColor);
    }

    private static EdgeMark NewMark(string objectName, Transform parent, string[] art, Color color)
    {
        RectTransform inside;
        Image box = UiKit.NewBox(objectName, parent, color, DarkColor, 2f, out inside);
        box.rectTransform.sizeDelta = new Vector2(30f, 30f);
        Image icon = UiKit.NewImage("Icon", inside, Color.white, Art(art, color));
        icon.rectTransform.sizeDelta = new Vector2(21f, 21f);
        box.gameObject.SetActive(false);
        return new EdgeMark { root = box.rectTransform };
    }

    private static GameObject NewLegend(string objectName, Transform parent, string[] names, string[][] arts, Color[] colors)
    {
        const int Columns = 4;
        RectTransform root = UiKit.NewRect(objectName, parent);
        UiKit.PlaceTopLeft(root, 0f, Size, Size, LegendHeight);
        float top = names.Length > Columns ? 5f : 19f;
        for (int i = 0; i < names.Length; i++)
        {
            float x = 8f + i % Columns * 83f, y = top + i / Columns * 28f;
            Image icon = UiKit.NewImage("Icon" + i, root, Color.white, Art(arts[i], colors[i]));
            UiKit.PlaceTopLeft(icon.rectTransform, x, y + 2f, 21f, 21f);
            TextMeshProUGUI text = UiKit.NewText("Name" + i, root, names[i], 18f, new Color(0.85f, 0.85f, 0.9f, 1f));
            UiKit.PlaceTopLeft(text.rectTransform, x + 26f, y, 52f, 26f);
        }
        return root.gameObject;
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

        // 동굴에서는 내가, 집에서는 집의 한가운데가 지도의 가운데다
        Vector3 position = player.transform.position;
        Vector2 middle = _cave ? new Vector2(position.x, position.z)
            : new Vector2((Setting.MinX + Setting.MaxX) * 0.5f, (Setting.MinZ + Setting.MaxZ) * 0.5f);
        int originX = Mathf.RoundToInt(middle.x) - _tiles / 2, originZ = Mathf.RoundToInt(middle.y) - _tiles / 2;

        _timer -= Time.unscaledDeltaTime;
        if (_timer <= 0f || originX != _originX || originZ != _originZ)
        {
            _timer = Interval;
            _originX = originX;
            _originZ = originZ;
            Draw(setting);
        }

        // 걷는 동안 지도가 부드럽게 밀린다 (반 점씩 끊어서 점의 굵기가 들쭉날쭉하지 않게)
        float view = _cave ? CaveView : HomeView;
        float span = _tiles * Cell;
        float u = Mathf.Round((middle.x - _originX + 0.5f) * Cell * 2f - view * Cell) * 0.5f;
        float v = Mathf.Round((middle.y - _originZ + 0.5f) * Cell * 2f - view * Cell) * 0.5f;
        _image.uvRect = new Rect(u / span, v / span, view * Cell / span, view * Cell / span);

        float tile = Size / view;
        _marker.anchoredPosition = new Vector2(position.x - middle.x, position.z - middle.y) * tile;
        _marker.sizeDelta = Vector2.one * (Mathf.Repeat(Time.unscaledTime, 0.8f) < 0.4f ? tile + 7f : tile);
        _markerImage.color = Characters.Color(Characters.Current);

        PlaceMarks(middle, tile);
    }

    // 맵이 바뀌었다: 그 크기의 그림을 새로 만든다
    private void Rebuild(bool cave)
    {
        _cave = cave;
        _tiles = cave ? Mathf.RoundToInt(CaveView) + 2 : Setting.MaxX - Setting.MinX + 3;

        if (_texture != null) Destroy(_texture);
        int side = _tiles * Cell;
        _texture = new Texture2D(side, side, TextureFormat.RGBA32, false);
        _texture.filterMode = FilterMode.Point;
        _texture.wrapMode = TextureWrapMode.Clamp;
        _texture.hideFlags = HideFlags.DontSave;
        _pixels = new Color32[side * side];
        _image.texture = _texture;
        _timer = 0f;

        _caveLegend.SetActive(cave);
        _homeLegend.SetActive(!cave);
    }

    // 지도 밖에 있는 계단과 보스 칸을 그쪽 가장자리에 붙여 둔다
    private void PlaceMarks(Vector2 middle, float tile)
    {
        bool stair = false, boss = false;
        if (_cave)
        {
            List<BlockInformation> blocks = GameManager.instance.blockInfo;
            for (int i = 0; i < blocks.Count; i++)
            {
                if (blocks[i].is_Stair) stair |= PlaceMark(_stairMark, blocks[i], middle, tile);
                else if (blocks[i].is_Boss) boss |= PlaceMark(_bossMark, blocks[i], middle, tile);
            }
        }
        if (_stairMark.root.gameObject.activeSelf != stair) _stairMark.root.gameObject.SetActive(stair);
        if (_bossMark.root.gameObject.activeSelf != boss) _bossMark.root.gameObject.SetActive(boss);
    }

    private static bool PlaceMark(EdgeMark mark, BlockInformation block, Vector2 middle, float tile)
    {
        Vector2 at = new Vector2(block._x - middle.x, block._z - middle.y) * tile;
        float edge = Size * 0.5f;
        if (Mathf.Abs(at.x) < edge && Mathf.Abs(at.y) < edge) return false;
        edge -= 17f;
        mark.root.anchoredPosition = new Vector2(Mathf.Clamp(at.x, -edge, edge), Mathf.Clamp(at.y, -edge, edge));
        return true;
    }

    private void Draw(Setting setting)
    {
        bool blink = Mathf.Repeat(Time.unscaledTime, 0.5f) < 0.25f;
        int minX = _cave ? Setting.CaveMinX : Setting.MinX, maxX = _cave ? Setting.CaveMaxX : Setting.MaxX;
        int minZ = _cave ? Setting.CaveMinZ : Setting.MinZ, maxZ = _cave ? Setting.CaveMaxZ : Setting.MaxZ;

        // 바닥과 벽, 코인
        for (int tz = 0; tz < _tiles; tz++)
        {
            for (int tx = 0; tx < _tiles; tx++)
            {
                int x = tx + _originX, z = tz + _originZ;
                if (x < minX || x > maxX || z < minZ || z > maxZ)
                {
                    Fill(x, z, VoidColor, VoidColor);
                    continue;
                }
                bool wall = x == minX || x == maxX || z == minZ || z == maxZ;
                Fill(x, z, wall ? WallColor : FloorColor, wall ? WallLineColor : LineColor);
                if (!wall && _cave && setting.HasCoin(x, z)) Stamp(x, z, CoinArt, CoinColor, 0);
            }
        }

        // 특수 칸: 어둡게 깐 그 칸의 색 위에 그림
        List<BlockInformation> blocks = GameManager.instance.blockInfo;
        for (int i = 0; i < blocks.Count; i++)
        {
            BlockInformation block = blocks[i];
            Color32 color;
            string[] art = BlockArt(block, out color);
            if (art == null) continue;
            bool bright = block.is_Boss && blink;       // 보스 칸은 깜빡인다
            Color32 back = Color32.Lerp(DarkColor, color, bright ? 0.6f : 0.28f);
            Fill(block._x, block._z, back, back);
            Stamp(block._x, block._z, art, color, 0);
        }

        // 적 (보스는 몸이 3x3 칸)
        if (_cave)
        {
            IReadOnlyList<Enemy> enemies = setting.Enemies;
            for (int i = 0; i < enemies.Count; i++)
            {
                Enemy enemy = enemies[i];
                if (enemy == null) continue;
                Stamp(enemy.GridX, enemy.GridZ, EnemyArt, enemy.IsAware && blink ? EnemyAwareColor : EnemyColor, enemy.BodyRadius);
            }
        }

        _texture.SetPixels32(_pixels);
        _texture.Apply(false);
    }

    private void Put(int px, int py, Color32 color)
    {
        int side = _tiles * Cell;
        if (px >= 0 && py >= 0 && px < side && py < side) _pixels[py * side + px] = color;
    }

    // 칸 하나를 칠한다. 오른쪽과 아래의 한 줄은 칸을 나누는 선
    private void Fill(int x, int z, Color32 color, Color32 line)
    {
        int left = (x - _originX) * Cell, bottom = (z - _originZ) * Cell;
        for (int py = 0; py < Cell; py++)
        {
            for (int px = 0; px < Cell; px++) Put(left + px, bottom + py, px == Cell - 1 || py == 0 ? line : color);
        }
    }

    // 그림 하나를 찍는다. radius 가 1 이면 3x3 칸에 세 배로 크게
    private void Stamp(int x, int z, string[] art, Color32 color, int radius)
    {
        int scale = radius * 2 + 1;
        int left = (x - radius - _originX) * Cell, bottom = (z - radius - _originZ) * Cell;
        for (int py = 0; py < Cell * scale; py++)
        {
            string row = art[Cell - 1 - py / scale];
            for (int px = 0; px < Cell * scale; px++)
            {
                char c = row[px / scale];
                if (c == '.') continue;
                Put(left + px, bottom + py, c == '1' ? color : c == '2' ? new Color32(255, 255, 255, 255) : DarkColor);
            }
        }
    }

    private static string[] BlockArt(BlockInformation block, out Color32 color)
    {
        if (block.isStore) { color = StoreColor; return StoreArt; }
        if (block.is_Setting) { color = SettingColor; return SettingArt; }
        if (block.is_Stair) { color = StairColor; return StairArt; }
        if (block.is_Chest) { color = SpecialTiles.ColorOf(SpecialTiles.Kind.Chest); return ChestArt; }
        if (block.is_Luck) { color = SpecialTiles.ColorOf(SpecialTiles.Kind.Luck); return LuckArt; }
        if (block.is_Event) { color = SpecialTiles.ColorOf(SpecialTiles.Kind.Event); return EventArt; }
        if (block.is_Boss) { color = SpecialTiles.ColorOf(SpecialTiles.Kind.Boss); return BossArt; }
        if (block.is_Quest) { color = SpecialTiles.ColorOf(SpecialTiles.Kind.Quest); return QuestArt; }
        color = WallColor;
        return null;
    }
}
