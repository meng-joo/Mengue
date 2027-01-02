using System.Threading;
using Cysharp.Threading.Tasks;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;

/// <summary>
/// 밟고 E 를 눌러 쓰는 특수 칸: 동굴의 상자·행운·이벤트·보스 칸과 집의 퀘스트 게시판.
/// 칸 위에 빛나는 판과 픽셀 아이콘을 올려 보여 주고, 쓰면 보상을 주거나 창을 띄운다. (Setting 이 실행 중에 붙인다)
///
///  - 상자·행운·이벤트 칸은 동굴에 처음 들어갈 때 놓이고, 쓴 만큼 시간이 지나면 다시 채워진다. 동굴을 나갔다 와도 그대로다
///  - 보스 칸은 위험도가 쌓여야 나타나고 시간이 지나면 사라진다. E 를 누르면 보스가 나타나 전투가 시작된다
///  - 어떤 칸인지는 GameManager.blockInfo 에도 올려서 이름표(InteractPrompt)와 미니맵(Minimap)이 함께 본다
/// </summary>
public class SpecialTiles : MonoBehaviour
{
    public enum Kind { Chest, Luck, Event, Boss, Quest }

    private class Tile
    {
        public Kind kind;
        public int x, z;
        public BlockInformation block;
        public GameObject root;
        public MeshRenderer plate;
        public MeshRenderer frame;
        public Transform icon;
        public Vector3 iconScale;
        public float left;          // 보스 칸: 사라지기까지 남은 시간(초)
        public float phase;
    }

    private static readonly Color[] _colors =
    {
        new Color(1f, 0.75f, 0.2f, 1f),         // 상자
        new Color(0.35f, 1f, 0.45f, 1f),        // 행운
        new Color(0.45f, 0.85f, 1f, 1f),        // 이벤트
        new Color(0.72f, 0.35f, 1f, 1f),        // 보스
        new Color(1f, 0.55f, 0.75f, 1f),        // 퀘스트 게시판
    };
    private static readonly string[] _blockNames = { "Chest", "Luck", "Event", "Boss", "Quest" };
    private static readonly int _tintId = Shader.PropertyToID("_TintColor");

    /// <summary>블록 윗면(0.05)보다 살짝 위. 지나간 칸의 빛(TileTrail)보다도 위다.</summary>
    private const float PlateHeight = 0.066f;
    private const float IconGlow = 0.3f;        // 아이콘이 그림보다 얼마나 더 밝은가
    private const float IconHeight = 0.078f;
    private const float IconSize = 0.62f;
    /// <summary>보스의 몸은 3x3 칸이다. 보스 칸은 벽에서 이만큼 떨어진 곳에 놓여야 보스가 설 자리가 있다.</summary>
    private const int BossMargin = 4;
    private const int TileSpacing = 4;

    private Setting _setting;
    private readonly List<Tile> _tiles = new List<Tile>();      // 동굴의 칸
    private Tile _board;                                        // 집의 퀘스트 게시판
    private bool _inCave;
    private bool _generated;
    private float _spawnTimer;
    private float _bossTimer;
    private float _ringTimer;
    private MaterialPropertyBlock _props;
    private readonly Material[] _iconMaterials = new Material[5];

    public static Color ColorOf(Kind kind)
    {
        return _colors[(int)kind];
    }

    public void Setup(Setting setting)
    {
        _setting = setting;
        _props = new MaterialPropertyBlock();
    }

    #region 동굴에 들어오고 나갈 때 (Setting 이 부른다)
    /// <summary>동굴의 블록이 깔린 뒤. 처음이면 칸을 놓고, 아니면 있던 칸을 다시 보여 준다.</summary>
    public void EnterCave()
    {
        _inCave = true;

        if (!_generated)
        {
            _generated = true;
            for (int i = 0; i < GameBalance.CaveChestCount; i++) Add(Kind.Chest, 1);
            for (int i = 0; i < GameBalance.CaveLuckCount; i++) Add(Kind.Luck, 1);
            for (int i = 0; i < GameBalance.CaveEventCount; i++) Add(Kind.Event, 1);
            _spawnTimer = GameBalance.SpecialTileInterval;
        }

        for (int i = 0; i < _tiles.Count; i++)
        {
            Tile tile = _tiles[i];
            if (tile.block == null) tile.block = Register(tile);
            tile.root.SetActive(true);
        }

        _bossTimer = GameBalance.BossTileFirstDelay;
    }

    /// <summary>동굴을 나간다. 칸은 숨기기만 한다 (보스 칸은 사라진다). blockInfo 는 Setting 이 비운다.</summary>
    public void LeaveCave()
    {
        _inCave = false;

        for (int i = _tiles.Count - 1; i >= 0; i--)
        {
            Tile tile = _tiles[i];
            tile.block = null;

            if (tile.kind == Kind.Boss)
            {
                Destroy(tile.root);
                _tiles.RemoveAt(i);
            }
            else tile.root.SetActive(false);
        }
    }

    /// <summary>집의 퀘스트 게시판 표시를 켜고 끈다.</summary>
    public void ShowHome(bool show)
    {
        if (_board == null)
        {
            if (!show) return;
            _board = NewTile(Kind.Quest, Setting.HomeQuestX, Setting.HomeQuestZ);
        }
        _board.root.SetActive(show);
    }
    #endregion

    #region 칸 만들기, 없애기
    private Tile Add(Kind kind, int margin)
    {
        int x, z;
        if (!FindSpot(margin, out x, out z)) return null;

        Tile tile = NewTile(kind, x, z);
        _tiles.Add(tile);
        if (_inCave) tile.block = Register(tile);
        return tile;
    }

    private BlockInformation Register(Tile tile)
    {
        return GameManager.instance.SetSpecialBlock(new Vector3(tile.x, 0f, tile.z), _blockNames[(int)tile.kind]);
    }

    private void Remove(Tile tile)
    {
        if (tile.block != null) GameManager.instance.RemoveSpecialBlock(tile.block);
        Destroy(tile.root);
        _tiles.Remove(tile);
        RefreshPrompts();
    }

    private static void RefreshPrompts()
    {
        if (PlayerBehave.instance != null) PlayerBehave.instance.RefreshPrompts();
    }

    // 계단·플레이어·다른 특수 칸에서 떨어진 빈 바닥 하나. margin: 벽에서 떨어져야 하는 칸 수
    private bool FindSpot(int margin, out int x, out int z)
    {
        PlayerBehave player = PlayerBehave.instance;
        bool playerOnMap = player != null && player.gameObject.activeInHierarchy;
        int playerX = playerOnMap ? player.GridX : 0;
        int playerZ = playerOnMap ? player.GridZ : 0;

        for (int attempt = 0; attempt < 120; attempt++)
        {
            x = Random.Range(Setting.CaveMinX + 1 + margin, Setting.CaveMaxX - margin);
            z = Random.Range(Setting.CaveMinZ + 1 + margin, Setting.CaveMaxZ - margin);

            if (Distance(x, z, Setting.CaveStairX, Setting.CaveStairZ) < GameBalance.SpecialTileDistance) continue;
            if (Distance(x, z, playerX, playerZ) < GameBalance.SpecialTileDistance) continue;
            if (_setting.HasCoin(x, z)) continue;

            bool crowded = false;
            for (int i = 0; i < _tiles.Count && !crowded; i++)
            {
                crowded = Distance(x, z, _tiles[i].x, _tiles[i].z) < TileSpacing;
            }
            if (crowded) continue;

            return true;
        }

        x = 0;
        z = 0;
        return false;
    }

    private static int Distance(int x1, int z1, int x2, int z2)
    {
        return Mathf.Max(Mathf.Abs(x1 - x2), Mathf.Abs(z1 - z2));
    }

    private int Count(Kind kind)
    {
        int count = 0;
        for (int i = 0; i < _tiles.Count; i++)
        {
            if (_tiles[i].kind == kind) count++;
        }
        return count;
    }

    private Tile Find(Kind kind)
    {
        for (int i = 0; i < _tiles.Count; i++)
        {
            if (_tiles[i].kind == kind) return _tiles[i];
        }
        return null;
    }
    #endregion

    #region 보이는 모습 (빛나는 판 + 테두리 + 픽셀 아이콘)
    private Tile NewTile(Kind kind, int x, int z)
    {
        Tile tile = new Tile();
        tile.kind = kind;
        tile.x = x;
        tile.z = z;
        tile.phase = Random.value * 6f;

        tile.root = new GameObject("Tile_" + kind);
        tile.root.transform.SetParent(transform, false);
        tile.root.transform.position = new Vector3(x, 0f, z);

        tile.plate = NewQuad("Plate", tile.root.transform, Fx.Additive(Fx.Shape.Square), PlateHeight, new Vector3(0.94f, 0.94f, 1f));
        tile.frame = NewQuad("Frame", tile.root.transform, Fx.Additive(Fx.Shape.Frame), PlateHeight + 0.004f, new Vector3(1f, 1f, 1f));

        Sprite sprite = IconOf(kind);
        float aspect = sprite.texture.width / (float)sprite.texture.height;
        tile.iconScale = aspect >= 1f ? new Vector3(IconSize, IconSize / aspect, 1f) : new Vector3(IconSize * aspect, IconSize, 1f);
        tile.icon = NewQuad("Icon", tile.root.transform, IconMaterial(kind), IconHeight, tile.iconScale).transform;

        Animate(tile, 0f);
        return tile;
    }

    // 바닥에 누운 네모 하나 (필드 카메라는 바로 위에서 내려다본다)
    private static MeshRenderer NewQuad(string objectName, Transform parent, Material material, float height, Vector3 scale)
    {
        GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
        quad.name = objectName;
        Destroy(quad.GetComponent<Collider>());
        quad.transform.SetParent(parent, false);
        quad.transform.localPosition = new Vector3(0f, height, 0f);
        quad.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        quad.transform.localScale = scale;

        MeshRenderer renderer = quad.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        return renderer;
    }

    private static Sprite IconOf(Kind kind)
    {
        switch (kind)
        {
            case Kind.Chest: return PixelArt.Chest;
            case Kind.Luck: return PixelArt.Clover;
            case Kind.Event: return PixelArt.Question;
            case Kind.Boss: return PixelArt.Skull;
        }
        return PixelArt.Scroll;
    }

    private Material IconMaterial(Kind kind)
    {
        int i = (int)kind;
        if (_iconMaterials[i] == null)
        {
            _iconMaterials[i] = Fx.NewBlended(IconOf(kind).texture, "Tile_" + kind);
            // 집의 상점·설정·계단 칸(재질의 "은은한 빛")처럼 아이콘도 조금 빛난다. 틴트 0.5 가 그림 그대로의 밝기다
            float tint = 0.5f * (1f + IconGlow);
            _iconMaterials[i].SetColor(_tintId, new Color(tint, tint, tint, 0.5f));
        }
        return _iconMaterials[i];
    }

    // 천천히 숨 쉬듯 밝아졌다 어두워진다. 보스 칸은 더 빠르게 뛴다
    private void Animate(Tile tile, float time)
    {
        bool boss = tile.kind == Kind.Boss;
        float wave = 0.5f + 0.5f * Mathf.Sin(time * (boss ? 7f : 3f) + tile.phase);
        Color color = _colors[(int)tile.kind];

        SetTint(tile.plate, color, Mathf.Lerp(0.1f, boss ? 0.34f : 0.22f, wave));
        SetTint(tile.frame, color, Mathf.Lerp(0.5f, 0.9f, wave));
        tile.icon.localScale = tile.iconScale * (1f + 0.07f * wave);
    }

    private void SetTint(MeshRenderer renderer, Color color, float alpha)
    {
        // 옛 파티클 셰이더는 (틴트 x 그림 x 2)를 낸다
        _props.SetColor(_tintId, new Color(color.r * 0.5f, color.g * 0.5f, color.b * 0.5f, alpha * 0.5f));
        renderer.SetPropertyBlock(_props);
    }
    #endregion

    private void Update()
    {
        float time = Time.time;

        if (_board != null && _board.root.activeSelf) Animate(_board, time);
        if (!_inCave) return;

        for (int i = 0; i < _tiles.Count; i++) Animate(_tiles[i], time);

        // 시간은 동굴을 걸어 다니는 동안에만 흐른다 (전투·창·일시정지 중에는 멈춘다)
        if (_setting.IsTransitioning || PlayerBehave._playerState != PlayerBehave.PlayerState.IDLE) return;
        float delta = Time.deltaTime;

        // 쓴 칸을 다시 채운다
        int limit = GameBalance.CaveChestCount + GameBalance.CaveLuckCount + GameBalance.CaveEventCount;
        int normal = _tiles.Count - Count(Kind.Boss);
        if (normal < limit)
        {
            _spawnTimer -= delta;
            if (_spawnTimer <= 0f)
            {
                _spawnTimer = GameBalance.SpecialTileInterval;
                if (AddMissing() != null) RefreshPrompts();
            }
        }

        UpdateBossTile(delta);
    }

    // 모자란 종류 중 하나를 고른다 (많이 모자랄수록 잘 나온다)
    private Tile AddMissing()
    {
        int[] missing =
        {
            Mathf.Max(0, GameBalance.CaveChestCount - Count(Kind.Chest)),
            Mathf.Max(0, GameBalance.CaveLuckCount - Count(Kind.Luck)),
            Mathf.Max(0, GameBalance.CaveEventCount - Count(Kind.Event)),
        };
        if (missing[0] + missing[1] + missing[2] == 0) return null;

        return Add((Kind)GameBalance.Pick(missing, Random.value), 1);
    }

    #region 보스 칸
    private void UpdateBossTile(float delta)
    {
        Tile boss = Find(Kind.Boss);

        if (boss == null)
        {
            if (_setting.Danger < GameBalance.BossTileDanger) return;

            _bossTimer -= delta;
            if (_bossTimer <= 0f) ShowBossTile();
            return;
        }

        boss.left -= delta;
        if (boss.left <= 0f)
        {
            Vector3 at = new Vector3(boss.x, 0.2f, boss.z);
            Fx.Play(Fx.Clip.Poof, at + Vector3.up * 0.3f, ColorOf(Kind.Boss), 1.2f);
            Remove(boss);
            _bossTimer = GameBalance.BossTileInterval;
            ShowInfo("보스가 떠났다");
            return;
        }

        // 이름표에 남은 시간
        string note = Mathf.CeilToInt(boss.left) + "초";
        if (boss.block != null && boss.block.note != note) boss.block.note = note;

        _ringTimer -= delta;
        if (_ringTimer <= 0f)
        {
            _ringTimer = 1.3f;
            Fx.Ring(new Vector3(boss.x, 0.12f, boss.z), ColorOf(Kind.Boss), 2.6f, 0.7f, true);
        }
    }

    private void ShowBossTile()
    {
        Tile boss = Add(Kind.Boss, BossMargin);
        if (boss == null)
        {
            _bossTimer = 2f;
            return;
        }

        boss.left = GameBalance.BossTileLifetime;
        _ringTimer = 0f;
        RefreshPrompts();

        ShowInfo($"보스가 나타났다!\n{Mathf.RoundToInt(GameBalance.BossTileLifetime)}초 뒤에 사라진다");
        SoundClips.Play(Sfx.BossAppear);
    }

    // 보스 칸에서 E: 보스가 칸 앞에 나타나고 바로 전투가 된다 (이속이 높은 쪽이 먼저. 같으면 나)
    private void ChallengeBoss(Tile tile, PlayerBehave player)
    {
        int bossZ = Setting.IsCaveFloor(tile.x, tile.z + 3) ? tile.z + 2 : tile.z - 2;

        Remove(tile);
        _bossTimer = GameBalance.BossTileInterval;

        Enemy boss = _setting.SpawnEnemyAt(true, tile.x, bossZ, true);
        if (boss == null) return;

        Vector3 at = new Vector3(tile.x, 0.3f, bossZ);
        Fx.Play(Fx.Clip.Bolt, at + Vector3.up * 1.2f, ColorOf(Kind.Boss), 2.6f);
        Fx.Play(Fx.Clip.Dust, at, ColorOf(Kind.Boss), 2f, 0f, true);

        player.BeginEncounter(boss, PlayerBehave.Encounter.Challenge);
    }
    #endregion

    #region 쓰기 (PlayerBehave.Interact 가 부른다)
    /// <summary>그 칸이 특수 칸이면 쓴다. 쓴 것이 있으면 true.</summary>
    public bool Use(BlockInformation block)
    {
        PlayerBehave player = PlayerBehave.instance;

        if (block.is_Quest)
        {
            OpenBoard(player);
            return true;
        }

        Tile tile = null;
        for (int i = 0; i < _tiles.Count && tile == null; i++)
        {
            if (_tiles[i].block == block) tile = _tiles[i];
        }
        if (tile == null) return false;

        switch (tile.kind)
        {
            case Kind.Chest: OpenChest(tile, player); break;
            case Kind.Luck: TryLuck(tile, player, destroyCancellationToken).Forget(); break;
            case Kind.Event: OpenEvent(tile, player); break;
            case Kind.Boss: ChallengeBoss(tile, player); break;
        }
        return true;
    }

    private static void ShowInfo(string text)
    {
        PlayerBehave player = PlayerBehave.instance;
        if (player != null && player._stateUI != null) player._stateUI.ShowInfo(text);
    }

    // 보상을 받은 뒤: 화면의 숫자를 맞추고, 목표 금액을 채웠으면 끝낸다
    private static void AfterReward(PlayerBehave player)
    {
        player._stateUI.UpdateStateText();
        if (GameManager.ReachedGoal) player.PlayerWin();
    }

    private int Money(float scale)
    {
        return GameBalance.RewardMoney(GameManager.RewardUnit, scale * GameBalance.DangerReward(_setting.Danger));
    }

    /// <summary>싸움 밖에서 아이템을 얻는다 (상자, 이벤트): 머리 위에 그림과 이름이 튀어나오고, 어떻게 됐는지는 오른쪽 위에 나온다.</summary>
    public static void GiveGear(PlayerBehave player, int code)
    {
        Gear.Taken taken = Gear.Take(GameManager.Run, code);
        player.PassiveApply();

        Vector3 at = new Vector3(player.GridX, 1f, player.GridZ);
        Fx.Icon(GearArt.Icon(Gear.Info(code).shape), Gear.Tint(code), at + new Vector3(0f, 0.3f, 2.5f), 1.8f, 1.5f);
        FloatingText.Spawn(at + new Vector3(0f, 0f, 1.05f), Gear.Name(code), 4f, 0.25f, 1.6f);
        SoundClips.Play(Sfx.ItemReveal, 0.8f);

        string what = taken.worn ? "바로 꼈다" : (taken.better ? "지금 것보다 좋아 보인다" : "가방에 넣었다");
        if (taken.sold == code) what = $"가방이 가득 차서\n${taken.money}에 팔았다";
        else if (taken.sold != 0) what = $"가방이 가득 차서\n{Josa.Attach(Gear.Name(taken.sold), "을", "를")} ${taken.money}에 팔았다";
        ShowInfo(Gear.Name(code) + "\n" + what);
    }

    // 상자: 돈이 가장 흔하고, 가끔 큰돈이나 스킬, 아이템이 나온다
    private void OpenChest(Tile tile, PlayerBehave player)
    {
        RunData run = GameManager.Run;
        Color color = ColorOf(Kind.Chest);
        Vector3 at = new Vector3(tile.x, 0.4f, tile.z);

        int pick = GameBalance.Pick(GameBalance.ChestWeightsFor(Characters.Current), Random.value);
        // 스킬이 가득 찼으면 돈으로 준다
        if (pick == 2 && run.skillCount[GameBalance.SkillAttack] >= GameManager.SkillLimit(GameBalance.SkillAttack)) pick = 0;
        if (pick == 3 && run.skillCount[GameBalance.SkillHeal] >= GameManager.SkillLimit(GameBalance.SkillHeal)) pick = 0;

        string text;
        float size = 4.4f;
        float more = 1f + GameManager.GearBonus(GearPower.ChestMoney);
        int gear = 0;
        Sfx sound = Sfx.Money;
        switch (pick)
        {
            case 1:
            {
                int money = Money(GameBalance.ChestJackpot * more);
                GameManager.AddMoney(money);
                text = "대박! +$" + money;
                sound = Sfx.Jackpot;
                size = 5.6f;
                Fx.Chips(at, color, 8, 5f, 0.2f, 0.6f, Vector3.up, 60f);
                break;
            }
            case 2:
                text = "공격 스킬 +" + Quests.AddSkill(run, GameBalance.SkillAttack, GameBalance.ChestAttackSkill);
                color = new Color(1f, 0.45f, 0.4f, 1f);
                sound = Sfx.SkillGain;
                break;
            case 3:
                text = "회복 스킬 +" + Quests.AddSkill(run, GameBalance.SkillHeal, GameBalance.ChestHealSkill);
                color = new Color(0.5f, 1f, 0.55f, 1f);
                sound = Sfx.SkillGain;
                break;
            case 4:
                gear = Gear.Roll(Gear.RollTier(GameManager.EnemyLevel, false));
                text = "";       // 이름은 GiveGear 가 띄운다
                color = Gear.Tint(gear);
                sound = Sfx.SkillGain;
                break;
            default:
            {
                int money = Money(GameBalance.ChestMoney * more * Random.Range(0.8f, 1.3f));
                GameManager.AddMoney(money);
                text = "+$" + money;
                break;
            }
        }

        Fx.Play(Fx.Clip.Pickup, at, color, 1.3f);
        if (text.Length > 0) FloatingText.Spawn(at + new Vector3(0f, 0.6f, 0.6f), text, size, 0.9f, 1.1f);
        SoundClips.Play(Sfx.Chest);
        SoundClips.Play(sound);
        if (gear != 0) GiveGear(player, gear);

        Remove(tile);
        Quests.Report(GameBalance.QuestChest);
        AfterReward(player);
    }

    // 행운 칸: 글자가 빠르게 돌다가 멈추는 곳이 결과다. 좋은 일이 더 많지만 잃을 수도 있다
    private async UniTaskVoid TryLuck(Tile tile, PlayerBehave player, CancellationToken stop)
    {
        string[] faces = { "대박", "돈", "회복", "꽝", "돈 잃음", "다침" };
        Color good = ColorOf(Kind.Luck);
        Color bad = new Color(1f, 0.3f, 0.3f, 1f);
        Vector3 at = new Vector3(tile.x, 0.4f, tile.z);

        PlayerBehave._playerState = PlayerBehave.PlayerState.INEVENT;

        GameObject spinner = new GameObject("LuckSpinner");
        spinner.transform.position = at + new Vector3(0f, 0.8f, 1.15f);
        spinner.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        TextMeshPro text = FloatingText.NewWorldText(spinner, "", 7f);

        int pick = GameBalance.Pick(GameBalance.LuckWeightsFor(Characters.Current, GameManager.GearBonus(GearPower.GoodLuck)), Random.value);
        RunData run = GameManager.Run;
        if (pick == 2 && run.health >= GameManager.MaxHealth) pick = 1;     // 다칠 데가 없으면 회복 대신 돈

        const int Spins = 13;
        for (int i = 0; i < Spins; i++)
        {
            text.text = i == Spins - 1 ? faces[pick] : faces[(pick + 1 + i * 5) % faces.Length];
            SoundClips.Play(Sfx.Roulette, 1f, 1f + i * 0.04f);
            await Waits.Seconds(0.045f + i * 0.012f, stop);
        }

        string result;

        switch (pick)
        {
            case 0:
            {
                int money = Money(GameBalance.LuckJackpot);
                GameManager.AddMoney(money);
                Profile.ReportLuckJackpot();        // 레이첼 모건의 해금 조건
                result = "+$" + money;
                Fx.Play(Fx.Clip.Pickup, at, ColorOf(Kind.Chest), 1.8f);
                Fx.Icon(PixelArt.Coin, at + Vector3.up * 0.9f, 1.6f);
                SoundClips.Play(Sfx.Jackpot);
                break;
            }
            case 1:
            {
                int money = Money(GameBalance.LuckMoney);
                GameManager.AddMoney(money);
                result = "+$" + money;
                Fx.Play(Fx.Clip.Pickup, at, ColorOf(Kind.Chest), 1.2f);
                SoundClips.Play(Sfx.Money);
                break;
            }
            case 2:
            {
                result = "체력 +" + GameManager.HealByRatio(GameBalance.LuckHealRatio);
                Fx.Play(Fx.Clip.Sparkle, at, good, 1.3f);
                Fx.Icon(PixelArt.Plus, at + Vector3.up * 0.9f, 1.4f);
                SoundClips.Play(Sfx.Heal);
                break;
            }
            case 3:
                result = "아무 일도 없었다";
                Fx.Play(Fx.Clip.Poof, at, new Color(0.7f, 0.7f, 0.72f, 1f), 0.9f);
                SoundClips.Play(Sfx.Nothing);
                break;
            case 4:
            {
                int lost = Mathf.RoundToInt(run.money * GameBalance.LuckLoseRatio);
                GameManager.AddMoney(-lost);
                result = "-$" + lost;
                Fx.Play(Fx.Clip.Spark, at, bad, 1.4f);
                SoundClips.Play(Sfx.Lose);
                break;
            }
            default:
            {
                int before = run.health;
                run.health = Mathf.Max(1, run.health - Mathf.RoundToInt(GameManager.MaxHealth * GameBalance.LuckHurtRatio));
                result = "체력 -" + (before - run.health);
                Fx.Play(Fx.Clip.Claw, at, bad, 1.5f);
                SoundClips.Play(Sfx.Trap);
                break;
            }
        }

        FloatingText.Spawn(at + new Vector3(0f, 0.6f, 0.2f), result, 4.6f, 0.8f, 1.2f);
        spinner.transform.localScale = Vector3.one * 1.25f;

        await Waits.Seconds(0.7f, stop);

        Destroy(spinner);
        Remove(tile);
        PlayerBehave._playerState = PlayerBehave.PlayerState.IDLE;

        Quests.Report(GameBalance.QuestLuck);
        AfterReward(player);
    }

    // 이벤트 칸: 짧은 글과 선택지. 고른 결과를 보여 준 뒤 닫는다
    private void OpenEvent(Tile tile, PlayerBehave player)
    {
        CaveEvent cave = CaveEvents.Draw(_setting);
        int fight = CaveEvents.FightNone;

        ChoicePanel.Instance.Open(cave.title, cave.text, cave.choices,
            index =>
            {
                RunData run = GameManager.Run;
                int money = run.money, health = run.health, skills = SkillTotal(run);
                CaveEvents.Result result = cave.pick(index);
                fight = result.fight;
                PlayOutcome(run.money - money, run.health - health, SkillTotal(run) - skills);
                player._stateUI.UpdateStateText();
                return result.text;
            },
            () =>
            {
                Remove(tile);
                if (GameManager.ReachedGoal)
                {
                    player.PlayerWin();
                    return;
                }
                if (fight != CaveEvents.FightNone) StartEventFight(player, fight == CaveEvents.FightCaught);
            });
    }

    private static int SkillTotal(RunData run)
    {
        return run.skillCount[GameBalance.SkillAttack] + run.skillCount[GameBalance.SkillHeal];
    }

    // 이벤트의 결과를 소리로도 알린다: 얻은 것이 있으면 그 소리, 잃기만 했으면 잃는 소리
    private static void PlayOutcome(int money, int health, int skills)
    {
        if (money > 0) SoundClips.Play(Sfx.Money);
        else if (skills > 0) SoundClips.Play(Sfx.SkillGain);
        else if (health > 0) SoundClips.Play(Sfx.Heal);
        else if (health < 0) SoundClips.Play(Sfx.Trap);
        else if (money < 0) SoundClips.Play(Sfx.Lose);
    }

    // 이벤트에서 싸움이 났다: 적 하나가 바로 옆 칸에 나타난다
    private void StartEventFight(PlayerBehave player, bool caught)
    {
        int[] offsets = { 0, 1, 1, 0, -1, 0, 0, -1 };
        for (int i = 0; i < 4; i++)
        {
            int x = player.GridX + offsets[i * 2];
            int z = player.GridZ + offsets[i * 2 + 1];
            if (!Setting.IsCaveFloor(x, z)) continue;

            Enemy enemy = _setting.SpawnEnemyAt(false, x, z, true);
            if (enemy == null) return;

            player.BeginEncounter(enemy, caught ? PlayerBehave.Encounter.Caught : PlayerBehave.Encounter.Ambush);
            return;
        }
    }

    // 집의 퀘스트 게시판: 끝낸 퀘스트의 보상을 받고, 지금 걸린 퀘스트를 본다
    private void OpenBoard(PlayerBehave player)
    {
        List<string> got = new List<string>();
        if (Quests.ClaimAll(GameManager.Run, got) > 0)
        {
            Vector3 at = new Vector3(Setting.HomeQuestX, 0.4f, Setting.HomeQuestZ);
            Fx.Play(Fx.Clip.Pickup, at, ColorOf(Kind.Quest), 1.6f);
            Fx.Icon(PixelArt.Scroll, at + Vector3.up * 0.9f, 1.4f);
            SoundClips.Play(Sfx.QuestReward);
            player._stateUI.UpdateStateText();
            SaveGame.Save();
        }

        QuestPanel.Instance.Open(got, () =>
        {
            if (GameManager.ReachedGoal) player.PlayerWin();
        });
    }
    #endregion
}
