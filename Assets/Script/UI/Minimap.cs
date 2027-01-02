using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 화면 오른쪽 위의 미니맵. 동굴에서는 나를 가운데에 두고, 집에서는 집 전체를 그린다.
/// 평소에는 작고(11x11칸), Tab 창이 열려 있는 동안에는 커지면서(17x17칸) 아래에 그림마다의 이름이 나온다.
/// 한 칸이 7x7 점이고 점 하나가 다른 화면의 그림과 같은 크기(<see cref="UiKit.Dot"/>)라 적·상자·행운·이벤트·보스·계단·코인이 저마다 다른 그림으로 보인다.
/// 바탕은 흰색과 검은색뿐이다: 벽은 흰 벽돌, 바닥은 검은 바탕에 칸마다 흰 점 하나, 지도 밖은 검정. 색은 그림에만 있다.
/// 지도 밖에 있는 집(계단)과 아래층 계단, 보스 칸은 그쪽 가장자리에 표시한다.
/// 걸어 다닐 때만 보이고 전투·상점·설정 창에서는 숨는다. 씬에는 없고 StateUI 가 실행 중에 만든다.
/// </summary>
public class Minimap : MonoBehaviour
{
    /// <summary>한 칸의 점 수.</summary>
    private const int Cell = 7;
    /// <summary>보이는 칸 수: 평소 (집은 11칸이라 그 안에 다 들어온다) / Tab 창이 열려 있을 때. 홀수여야 내가 한가운데에 온다.</summary>
    private const int SmallView = 11;
    private const int LargeView = 17;
    private const int Tiles = LargeView + 2;    // 그림에 들어 있는 칸 수. 보이는 것보다 둘레로 한 칸씩 많다 (걷는 동안 밀려 나올 자리)
    private const float Tile = Cell * UiKit.Dot;
    private const float LargeSize = LargeView * Tile;
    private const float GrowInterval = 0.03f;   // 커지고 작아질 때 이 간격(초)마다 두 칸씩
    private const float Border = UiKit.Dot;
    private const float Right = 22f;
    private const float Top = 97f;
    private const float LegendHeight = 64f;
    /// <summary>다시 그리는 간격(초).</summary>
    private const float Interval = 0.1f;

    /// <summary>가장 클 때의 너비.</summary>
    public const float Width = LargeSize + Border * 2f;
    /// <summary>미니맵의 아랫변이 화면 위에서 얼마나 내려와 있는지. 크기가 바뀌면 따라 바뀐다 (그 아래에 다른 것을 놓을 때).</summary>
    public static float Bottom { get; private set; }

    private static readonly Color32 Black = new Color32(0, 0, 0, 255);
    private static readonly Color32 White = new Color32(255, 255, 255, 255);
    private static readonly Color32 CoinColor = new Color32(232, 176, 48, 255);
    private static readonly Color32 EnemyColor = new Color32(255, 70, 70, 255);
    private static readonly Color32 CowardColor = new Color32(255, 220, 80, 255);       // 덤비지 않고 도망치는 적 (돈이 많다)
    private static readonly Color32 StoreColor = new Color32(255, 200, 64, 255);
    private static readonly Color32 SettingColor = new Color32(140, 255, 90, 255);
    private static readonly Color32 StairColor = new Color32(140, 216, 255, 255);
    private static readonly Color32 DownColor = new Color32(255, 255, 255, 255);      // 적(빨강)과 헷갈리지 않게 흰색

    #region 그림 (7x7. 1 = 그 칸의 색, 2 = 흰색, 3 = 검은색)
    private static readonly string[] PlayerArt = { "1111111", "1333331", "1313131", "1333331", "1311131", "1333331", "1111111" };
    private static readonly string[] EnemyArt = { ".11111.", "1111111", "1311131", "1131311", "1111111", "1133311", ".11111." };
    private static readonly string[] CoinArt = { ".......", "..111..", ".11211.", ".12111.", ".11111.", "..111..", "......." };
    private static readonly string[] ChestArt = { ".......", ".11111.", "1111111", "3332333", "1112111", "1111111", "......." };
    private static readonly string[] LuckArt = { ".11.11.", "1111111", ".11111.", "..131..", ".11111.", "1111111", ".11.11." };
    private static readonly string[] EventArt = { ".11111.", "11...11", "....11.", "...11..", "...1...", ".......", "...1..." };
    private static readonly string[] BossArt = { ".11111.", "1111111", "1331331", "1111111", ".11111.", ".1.1.1.", "......." };
    private static readonly string[] StairArt = { ".......", ".....11", ".....11", "...1111", "...1111", ".111111", ".111111" };
    private static readonly string[] HouseArt = { "...1...", "..111..", ".11111.", "1111111", ".11111.", ".11311.", ".11311." };     // 동굴에서 집으로 가는 계단
    private static readonly string[] DownArt = { "..111..", "..111..", "..111..", "1111111", ".11111.", "..111..", "...1..." };      // 아래층으로 가는 계단
    private static readonly string[] StoreArt = { "..111..", ".1...1.", "1111111", "1133311", "1131111", "1133311", ".11111." };     // 상점 칸의 쇼핑백
    private static readonly string[] SettingArt = { "...1...", ".11111.", ".1...1.", "11.1.11", ".1...1.", ".11111.", "...1..." };
    private static readonly string[] QuestArt = { "1111111", ".13331.", ".11111.", ".13331.", ".11111.", ".13331.", "1111111" };
    private static readonly string[] TrainingArt = { ".11111.", "1.....1", "1.111.1", "1.1.1.1", "1.111.1", "1.....1", ".11111." };
    private static readonly string[] ForgeArt = { "1111111", "1111111", "1111111", "...1...", "...1...", "...1...", "...1..." };
    private static readonly string[] BookArt = { "111.111", "1111111", "1331331", "1111111", "1331331", "111.111", "...1..." };
    private static readonly string[] ArcadeArt = { "..111..", "..111..", "...1...", "...1...", ".11111.", "1111111", "1111111" };
    private static readonly string[] LockArt = { "..111..", ".1...1.", ".1...1.", "1111111", "1113111", "1113111", "1111111" };      // 아직 열리지 않은 건물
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
    private EdgeMark _stairMark, _downMark, _bossMark;
    private GameObject _caveLegend, _homeLegend;
    private RectTransform _frame;
    private int _view;              // 지금 보이는 칸 수
    private float _growTimer;

    private bool _cave;
    private int _originX, _originZ; // 그림의 왼쪽 아래 칸
    private float _timer;

    public static Minimap Create(Transform canvas)
    {
        RectTransform inside;
        Image frame = UiKit.NewBox("Minimap", canvas, Color.white, Color.black, Border, out inside);
        RectTransform rect = frame.rectTransform;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(1f, 1f);
        rect.anchoredPosition = new Vector2(-Right, -Top);
        frame.transform.SetAsFirstSibling();

        Minimap map = frame.gameObject.AddComponent<Minimap>();
        map._frame = rect;
        map._group = frame.gameObject.AddComponent<CanvasGroup>();
        map._group.blocksRaycasts = false;
        map._group.interactable = false;
        map._group.alpha = 0f;

        RectTransform imageRect = UiKit.NewRect("Map", inside);
        map._image = imageRect.gameObject.AddComponent<RawImage>();
        map._image.raycastTarget = false;

        map._markerImage = UiKit.NewImage("Player", imageRect, Color.white, Art(PlayerArt, Color.white));
        map._marker = map._markerImage.rectTransform;
        map._marker.pivot = new Vector2(0.5f, 0.5f);

        map._stairMark = NewMark("StairMark", imageRect, HouseArt, StairColor);
        map._downMark = NewMark("DownMark", imageRect, DownArt, DownColor);
        map._bossMark = NewMark("BossMark", imageRect, BossArt, SpecialTiles.ColorOf(SpecialTiles.Kind.Boss));

        map._caveLegend = NewLegend("CaveLegend", inside,
            new[] { "적", "상자", "행운", "이벤트", "보스", "코인", "집", "아래층" },
            new[] { EnemyArt, ChestArt, LuckArt, EventArt, BossArt, CoinArt, HouseArt, DownArt },
            new Color[]
            {
                EnemyColor, SpecialTiles.ColorOf(SpecialTiles.Kind.Chest), SpecialTiles.ColorOf(SpecialTiles.Kind.Luck),
                SpecialTiles.ColorOf(SpecialTiles.Kind.Event), SpecialTiles.ColorOf(SpecialTiles.Kind.Boss), CoinColor, StairColor, DownColor,
            });
        map._homeLegend = NewLegend("HomeLegend", inside,
            new[] { "상점", "설정", "대자보", "동굴", "훈련장", "대장간", "도감", "오락실" },
            new[] { StoreArt, SettingArt, QuestArt, StairArt, TrainingArt, ForgeArt, BookArt, ArcadeArt },
            new Color[]
            {
                StoreColor, SettingColor, SpecialTiles.ColorOf(SpecialTiles.Kind.Quest), StairColor, SpecialTiles.ColorOf(SpecialTiles.Kind.Training),
                SpecialTiles.ColorOf(SpecialTiles.Kind.Forge), SpecialTiles.ColorOf(SpecialTiles.Kind.Book), SpecialTiles.ColorOf(SpecialTiles.Kind.Arcade),
            });
        map.Resize(SmallView);
        return map;
    }

    // 보이는 칸 수에 맞춰 크기를 바꾼다. 다 커졌을 때만 아래에 이름들이 나온다
    private void Resize(int view)
    {
        _view = view;
        float size = view * Tile;
        bool named = view == LargeView;
        float height = size + (named ? LegendHeight : 0f) + Border * 2f;

        _frame.sizeDelta = new Vector2(size + Border * 2f, height);
        UiKit.PlaceTopLeft(_image.rectTransform, 0f, 0f, size, size);
        _caveLegend.SetActive(named && _cave);
        _homeLegend.SetActive(named && !_cave);
        Bottom = Top + height;
    }

    // Tab 창이 열려 있으면 한 단계씩 커지고, 닫히면 한 단계씩 작아진다
    private void Grow()
    {
        int goal = StateUI.IsPanelOpen ? LargeView : SmallView;
        if (_view == goal) return;

        _growTimer -= Time.deltaTime;
        if (_growTimer > 0f) return;
        _growTimer = GrowInterval;
        Resize(_view + (goal > _view ? 2 : -2));
    }

    private static Sprite Art(string[] rows, Color color)
    {
        return PixelArt.Make(rows, color, Color.white, Color.black);
    }

    private static EdgeMark NewMark(string objectName, Transform parent, string[] art, Color color)
    {
        RectTransform inside;
        Image box = UiKit.NewBox(objectName, parent, Color.white, Color.black, UiKit.Dot, out inside);
        box.rectTransform.sizeDelta = new Vector2(33f, 33f);
        Image icon = UiKit.NewImage("Icon", inside, Color.white, Art(art, color));
        icon.rectTransform.sizeDelta = new Vector2(Tile, Tile);
        box.gameObject.SetActive(false);
        return new EdgeMark { root = box.rectTransform };
    }

    private static GameObject NewLegend(string objectName, Transform parent, string[] names, string[][] arts, Color[] colors)
    {
        const int Columns = 4;
        RectTransform root = UiKit.NewRect(objectName, parent);
        UiKit.PlaceTopLeft(root, 0f, LargeSize, LargeSize, LegendHeight);
        float top = names.Length > Columns ? 5f : 19f;
        for (int i = 0; i < names.Length; i++)
        {
            float x = 9f + i % Columns * 87f, y = top + i / Columns * 28f;
            Image icon = UiKit.NewImage("Icon" + i, root, Color.white, Art(arts[i], colors[i]));
            UiKit.PlaceTopLeft(icon.rectTransform, x, y + 2f, Tile, Tile);
            TextMeshProUGUI text = UiKit.NewText("Name" + i, root, names[i], 17f, Color.white);
            UiKit.PlaceTopLeft(text.rectTransform, x + 26f, y, 58f, 26f);
        }
        return root.gameObject;
    }

    private void OnDestroy()
    {
        if (_texture != null) Destroy(_texture);
    }

    private void Update()
    {
        Grow();

        PlayerBehave player = PlayerBehave.instance;
        Setting setting = player != null ? player._setting : null;
        if (setting == null)
        {
            _group.alpha = 0f;
            return;
        }

        // 걸어 다닐 때만 보인다
        PlayerBehave.PlayerState state = PlayerBehave._playerState;
        bool show = !setting.IsTransitioning && !ResultPanel.IsShown && (state == PlayerBehave.PlayerState.IDLE || state == PlayerBehave.PlayerState.INEVENT);
        _group.alpha = show ? 1f : 0f;
        if (!show) return;

        if (_texture == null || _cave != setting.InCave) Rebuild(setting.InCave);

        // 동굴에서는 내가, 집에서는 집의 한가운데가 지도의 가운데다
        Vector3 position = player.transform.position;
        Vector2 middle = _cave ? new Vector2(position.x, position.z)
            : new Vector2((Setting.MinX + Setting.MaxX) * 0.5f, (Setting.MinZ + Setting.MaxZ) * 0.5f);
        int originX = Mathf.RoundToInt(middle.x) - Tiles / 2, originZ = Mathf.RoundToInt(middle.y) - Tiles / 2;

        _timer -= Time.unscaledDeltaTime;
        if (_timer <= 0f || originX != _originX || originZ != _originZ)
        {
            _timer = Interval;
            _originX = originX;
            _originZ = originZ;
            Draw(setting);
        }

        // 걷는 동안 지도가 부드럽게 밀린다 (반 점씩 끊어서 점의 굵기가 들쭉날쭉하지 않게)
        const float Span = Tiles * Cell;
        float u = Mathf.Round((middle.x - _originX + 0.5f) * Cell * 2f - _view * Cell) * 0.5f;
        float v = Mathf.Round((middle.y - _originZ + 0.5f) * Cell * 2f - _view * Cell) * 0.5f;
        _image.uvRect = new Rect(u / Span, v / Span, _view * Cell / Span, _view * Cell / Span);

        _marker.anchoredPosition = new Vector2(position.x - middle.x, position.z - middle.y) * Tile;
        _marker.sizeDelta = Vector2.one * (Mathf.Repeat(Time.unscaledTime, 0.8f) < 0.4f ? Tile + Cell : Tile);      // 깜빡이듯 커졌다 작아진다
        _markerImage.color = Characters.Color(Characters.Current);

        PlaceMarks(middle);
    }

    // 맵이 바뀌었다: 그림을 (없으면) 만들고 바로 다시 그리게 한다
    private void Rebuild(bool cave)
    {
        _cave = cave;
        _timer = 0f;

        if (_texture == null)
        {
            const int Side = Tiles * Cell;
            _texture = new Texture2D(Side, Side, TextureFormat.RGBA32, false);
            _texture.filterMode = FilterMode.Point;
            _texture.wrapMode = TextureWrapMode.Clamp;
            _texture.hideFlags = HideFlags.DontSave;
            _pixels = new Color32[Side * Side];
            _image.texture = _texture;
        }

        Resize(_view);
    }

    // 지도 밖에 있는 집(계단)과 아래층 계단, 보스 칸을 그쪽 가장자리에 붙여 둔다
    private void PlaceMarks(Vector2 middle)
    {
        bool stair = false, down = false, boss = false;
        if (_cave)
        {
            List<BlockInformation> blocks = GameManager.instance.blockInfo;
            for (int i = 0; i < blocks.Count; i++)
            {
                if (blocks[i].is_Stair) stair |= PlaceMark(_stairMark, blocks[i], middle);
                else if (blocks[i].tile == (int)SpecialTiles.Kind.Down) down |= PlaceMark(_downMark, blocks[i], middle);
                else if (blocks[i].is_Boss) boss |= PlaceMark(_bossMark, blocks[i], middle);
            }
        }
        if (_stairMark.root.gameObject.activeSelf != stair) _stairMark.root.gameObject.SetActive(stair);
        if (_downMark.root.gameObject.activeSelf != down) _downMark.root.gameObject.SetActive(down);
        if (_bossMark.root.gameObject.activeSelf != boss) _bossMark.root.gameObject.SetActive(boss);
    }

    private bool PlaceMark(EdgeMark mark, BlockInformation block, Vector2 middle)
    {
        Vector2 at = new Vector2(block._x - middle.x, block._z - middle.y) * Tile;
        float edge = _view * Tile * 0.5f;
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
        for (int tz = 0; tz < Tiles; tz++)
        {
            for (int tx = 0; tx < Tiles; tx++)
            {
                int x = tx + _originX, z = tz + _originZ;
                if (x < minX || x > maxX || z < minZ || z > maxZ)
                {
                    Fill(x, z, Black);
                    continue;
                }
                bool wall = x == minX || x == maxX || z == minZ || z == maxZ;
                if (wall) FillBrick(x, z);
                else Fill(x, z, Black);
                if (!wall && _cave && setting.HasCoin(x, z)) Stamp(x, z, CoinArt, CoinColor, 0);
            }
        }

        // 바닥의 점: 네 칸이 만나는 곳마다 하나
        for (int tz = 0; tz < Tiles; tz++)
        {
            for (int tx = 0; tx < Tiles; tx++)
            {
                int x = tx + _originX, z = tz + _originZ;
                if (x > minX && x < maxX - 1 && z > minZ + 1 && z < maxZ) Put(tx * Cell + Cell - 1, tz * Cell, White);
            }
        }

        // 특수 칸
        List<BlockInformation> blocks = GameManager.instance.blockInfo;
        for (int i = 0; i < blocks.Count; i++)
        {
            BlockInformation block = blocks[i];
            Color32 color;
            string[] art = BlockArt(block, out color);
            if (art == null) continue;
            Fill(block._x, block._z, block.is_Boss && blink ? White : Black);       // 보스 칸은 깜빡인다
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
                Stamp(enemy.GridX, enemy.GridZ, EnemyArt, enemy.IsAware && blink ? White : (enemy.Kind.Has(EnemyTrait.Coward) ? CowardColor : EnemyColor), enemy.BodyRadius);
            }
        }

        _texture.SetPixels32(_pixels);
        _texture.Apply(false);
    }

    private void Put(int px, int py, Color32 color)
    {
        const int Side = Tiles * Cell;
        if (px >= 0 && py >= 0 && px < Side && py < Side) _pixels[py * Side + px] = color;
    }

    // 칸 하나를 칠한다
    private void Fill(int x, int z, Color32 color)
    {
        int left = (x - _originX) * Cell, bottom = (z - _originZ) * Cell;
        for (int py = 0; py < Cell; py++)
        {
            for (int px = 0; px < Cell; px++) Put(left + px, bottom + py, color);
        }
    }

    // 벽: 흰 벽돌. 오른쪽과 아래의 한 줄이 검어서 칸이 나뉘어 보인다
    private void FillBrick(int x, int z)
    {
        int left = (x - _originX) * Cell, bottom = (z - _originZ) * Cell;
        for (int py = 0; py < Cell; py++)
        {
            for (int px = 0; px < Cell; px++) Put(left + px, bottom + py, px == Cell - 1 || py == 0 ? Black : White);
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
                Put(left + px, bottom + py, c == '1' ? color : c == '2' ? White : Black);
            }
        }
    }

    private string[] BlockArt(BlockInformation block, out Color32 color)
    {
        if (block.isStore) { color = StoreColor; return StoreArt; }
        if (block.is_Setting) { color = SettingColor; return SettingArt; }
        if (block.is_Stair) { color = StairColor; return _cave ? HouseArt : StairArt; }
        if (block.tile == (int)SpecialTiles.Kind.Down) { color = DownColor; return DownArt; }
        if (block.is_Chest) { color = SpecialTiles.ColorOf(SpecialTiles.Kind.Chest); return ChestArt; }
        if (block.is_Luck) { color = SpecialTiles.ColorOf(SpecialTiles.Kind.Luck); return LuckArt; }
        if (block.is_Event) { color = SpecialTiles.ColorOf(SpecialTiles.Kind.Event); return EventArt; }
        if (block.is_Boss) { color = SpecialTiles.ColorOf(SpecialTiles.Kind.Boss); return BossArt; }
        color = White;
        if (block.tile < 0) return null;
        if (block.locked != null) return LockArt;

        SpecialTiles.Kind kind = (SpecialTiles.Kind)block.tile;
        color = SpecialTiles.ColorOf(kind);
        switch (kind)
        {
            case SpecialTiles.Kind.Quest: return QuestArt;
            case SpecialTiles.Kind.Training: return TrainingArt;
            case SpecialTiles.Kind.Forge: return ForgeArt;
            case SpecialTiles.Kind.Book: return BookArt;
            case SpecialTiles.Kind.Arcade: return ArcadeArt;
        }
        return null;
    }
}
