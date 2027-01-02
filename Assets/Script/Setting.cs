using System.Threading;
using Cysharp.Threading.Tasks;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

/// <summary>
/// 맵 담당. 집(상점·설정·계단)과 동굴(적·보스·코인)의 블록을 미리 만들어 두고, 계단을 쓰면 바꿔 보여 준다.
/// 집과 동굴은 같은 자리에 겹쳐 있고 한 번에 하나만 켜져 있다. 동굴의 층(<see cref="Floors"/>)은 블록을 함께 쓰고 색만 다르다.
/// 동굴에 있는 코인과 적, 위험도도 여기서 관리한다. 상자 같은 특수 칸은 <see cref="SpecialTiles"/> 가 맡는다.
/// </summary>
public class Setting : MonoBehaviour
{
    #region 맵 크기 (바깥 한 줄은 벽)
    public const int MinX = -5;
    public const int MaxX = 5;
    public const int MaxZ = 5;
    public const int MinZ = -5;

    public const int CaveMinX = -27;
    public const int CaveMaxX = 27;
    public const int CaveMaxZ = 27;
    public const int CaveMinZ = -27;

    private const int HomeWidth = MaxX - MinX + 1;
    private const int CaveWidth = CaveMaxX - CaveMinX + 1;

    /// <summary>동굴에서 걸어 다닐 수 있는 칸의 한 변 길이.</summary>
    private const int CaveInner = CaveMaxX - CaveMinX - 1;

    public const int HomeStoreX = 0, HomeStoreZ = MaxZ - 1;
    public const int HomeStairX = 0, HomeStairZ = MinZ + 1;
    public const int HomeSettingX = MinX + 1, HomeSettingZ = MaxZ - 1;
    public const int HomeQuestX = MaxX - 1, HomeQuestZ = MaxZ - 1;
    public const int CaveStairX = 0, CaveStairZ = -2;
    #endregion

    public float coinSpawnDeley = 7.5f;
    public int coinCount = 0;

    public GameObject backGroundPrefab = null;
    public GameObject Wall = null;
    public GameObject Player = null;
    public GameObject storeBlock = null;
    public GameObject coin = null;
    public GameObject stairBlock = null;
    public GameObject settingBlock = null;

    public GameObject[] allCoin = new GameObject[1000];
    public GameObject[] cave_Block = new GameObject[1000];
    public GameObject[] home_Block = new GameObject[200];

    public int maxCoinCount = 100;

    [Range(1, 30)]
    public int enemycount;

    [Range(1, 15)]
    public int bosscount;

    [Header("적 프리팹")]
    public GameObject enemyPrefab;
    public GameObject bossPrefab;

    private int[] _coinAt;                                      // 동굴 칸마다 놓여 있는 코인(allCoin 의 번호). 없으면 -1
    private readonly Stack<int> _freeCoins = new Stack<int>();  // 놓이지 않은 코인
    private readonly List<Enemy> _enemies = new List<Enemy>();
    private bool _inCave;
    private float _graceUntil;
    private int _dangerPoints;
    private SpecialTiles _tiles;

    /// <summary>지금 동굴에 있는지 (블록이 깔린 뒤부터).</summary>
    public bool InCave
    {
        get { return _inCave; }
    }

    /// <summary>상자·행운·이벤트·보스 칸과 집의 퀘스트 게시판.</summary>
    public SpecialTiles Tiles
    {
        get { return _tiles; }
    }

    /// <summary>동굴에 막 들어왔거나 전투가 막 끝나서, 적이 아직 플레이어를 알아채지 못하는 때인지.</summary>
    public bool InGrace
    {
        get { return Time.time < _graceUntil; }
    }

    /// <summary>지금부터 잠깐 동안 적이 플레이어를 알아채지 못하게 한다.</summary>
    public void StartGrace()
    {
        _graceUntil = Time.time + GameBalance.EnemyGraceTime;
    }

    /// <summary>동굴에서 걸어 다닐 수 있는 칸인지 (벽 안쪽).</summary>
    public static bool IsCaveFloor(int x, int z)
    {
        return x > CaveMinX && x < CaveMaxX && z > CaveMinZ && z < CaveMaxZ;
    }

    /// <summary>집과 동굴을 바꾸는 중인지 (블록이 깔리는 동안).</summary>
    public bool IsTransitioning { get; private set; }

    public IReadOnlyList<Enemy> Enemies
    {
        get { return _enemies; }
    }

    void Start()
    {
        coinCount = 0;
        if (backGroundPrefab != null) CreateBlocks();

        SaveCoin();
        _tiles = gameObject.AddComponent<SpecialTiles>();
        _tiles.Setup(this);
        FirstHome(destroyCancellationToken).Forget();
    }

    #region 블록·코인 미리 만들기
    // 코인은 한꺼번에 놓일 수 있는 수만큼만 만들어 두고, 놓을 때 그 칸으로 옮긴다
    public void SaveCoin()
    {
        allCoin = new GameObject[GameBalance.MaxCoinCountGoldRush];
        _coinAt = new int[CaveInner * CaveInner];
        Quaternion rotation = Quaternion.Euler(0, 180, 0);

        for (int i = 0; i < _coinAt.Length; i++) _coinAt[i] = -1;

        _freeCoins.Clear();
        for (int i = allCoin.Length - 1; i >= 0; i--)
        {
            allCoin[i] = Instantiate(coin, Vector3.zero, rotation, transform);
            allCoin[i].SetActive(false);
            _freeCoins.Push(i);
        }
    }

    private static int CoinIndex(int x, int z)
    {
        return (CaveMaxZ - 1 - z) * CaveInner + (x - (CaveMinX + 1));
    }

    // 집과 동굴의 블록을 모두 꺼진 채로 만들어 둔다. 부딪힘은 칸으로 따지므로 충돌 상자는 떼고 베낀다
    private void CreateBlocks()
    {
        _caveGround = CopyMaterial(backGroundPrefab);
        _caveWall = CopyMaterial(Wall);

        GameObject ground = Template(backGroundPrefab, null), wall = Template(Wall, null);
        GameObject caveGround = Template(backGroundPrefab, _caveGround), caveWall = Template(Wall, _caveWall);
        GameObject stair = Template(stairBlock, null), store = Template(storeBlock, null), setting = Template(settingBlock, null);

        home_Block = new GameObject[HomeWidth * (MaxZ - MinZ + 1)];
        int total = 0;
        for (int z = MaxZ; z >= MinZ; z--)
        {
            for (int x = MinX; x <= MaxX; x++)
            {
                GameObject source = ground;
                if (x == MaxX || x == MinX || z == MinZ || z == MaxZ) source = wall;
                else if (z == HomeSettingZ && x == HomeSettingX) source = setting;
                else if (z == HomeStoreZ && x == HomeStoreX) source = store;
                else if (z == HomeStairZ && x == HomeStairX) source = stair;
                home_Block[total++] = Instantiate(source, new Vector3(x, 0, z), Quaternion.identity, transform);
            }
        }

        cave_Block = new GameObject[CaveWidth * (CaveMaxZ - CaveMinZ + 1)];
        total = 0;
        for (int z = CaveMaxZ; z >= CaveMinZ; z--)
        {
            for (int x = CaveMinX; x <= CaveMaxX; x++)
            {
                GameObject source = caveGround;
                if (x == CaveMaxX || x == CaveMinX || z == CaveMinZ || z == CaveMaxZ) source = caveWall;
                else if (z == CaveStairZ && x == CaveStairX) source = stair;
                cave_Block[total++] = Instantiate(source, new Vector3(x, 0, z), Quaternion.identity, transform);
            }
        }

        Destroy(ground);
        Destroy(wall);
        Destroy(caveGround);
        Destroy(caveWall);
        Destroy(stair);
        Destroy(store);
        Destroy(setting);
    }

    private GameObject Template(GameObject prefab, Material material)
    {
        GameObject template = Instantiate(prefab, transform);
        template.SetActive(false);
        Collider body = template.GetComponent<Collider>();
        if (body != null) DestroyImmediate(body);
        if (material != null) template.GetComponent<MeshRenderer>().sharedMaterial = material;
        return template;
    }

    // 동굴의 바닥과 벽은 층마다 색이 다르다. 에셋을 건드리지 않게 재질을 한 벌 베껴 쓴다 (집은 원래의 재질 그대로다)
    private Material _caveGround, _caveWall;
    private Color _groundColor, _wallColor;

    private static Material CopyMaterial(GameObject prefab)
    {
        Material copy = new Material(prefab.GetComponent<MeshRenderer>().sharedMaterial);
        copy.hideFlags = HideFlags.DontSave;
        return copy;
    }

    private void TintCave(int floor)
    {
        if (_caveGround == null) return;
        if (_groundColor.a == 0f)
        {
            _groundColor = _caveGround.color;
            _wallColor = _caveWall.color;
        }
        Color tint = Floors.Tint(floor);
        _caveGround.color = _groundColor * tint;
        _caveWall.color = _wallColor * tint;
    }

    private void OnDestroy()
    {
        if (_caveGround != null) Destroy(_caveGround);
        if (_caveWall != null) Destroy(_caveWall);
    }

    public void CreatePlayer()
    {
        Player.SetActive(true);
    }
    #endregion

    #region 집 ↔ 동굴의 층
    // 층을 옮기는 시간. 있던 곳이 위에서 아래로 걷히고, 새 곳이 위에서 아래로 깔린다 (모두 0.5초쯤. 2027-01 사용자의 요청으로 4초에서 줄였다)
    private const float StepInTime = 0.05f;
    private const float LeaveTime = 0.2f;
    private const float ArriveTime = 0.26f;

    private int _destination = -1;

    /// <summary>다음에 계단을 쓰면 갈 곳을 정한다 (0: 집, 1 이상: 지하 몇 층).</summary>
    public void SetDestination(int floor)
    {
        _destination = floor;
    }

    /// <summary>계단을 썼을 때 불린다. (씬에서 PlayerBehave._PlayerMove 에 연결돼 있다) 갈 곳을 정하지 않았으면 집과 동굴을 오간다.</summary>
    public void IsPlayerInCave()
    {
        if (IsTransitioning) return;

        int floor = _destination >= 0 ? _destination : (_inCave ? 0 : GameManager.Run.floor);
        _destination = -1;
        MoveTo(floor, destroyCancellationToken).Forget();
    }

    private async UniTaskVoid MoveTo(int floor, CancellationToken stop)
    {
        IsTransitioning = true;
        int from = GameManager.Floor;
        GameManager.instance.blockInfo.Clear();
        PlayerBehave._playerState = PlayerBehave.PlayerState.NONE;
        _coinSpawn.Stop();

        await Waits.Seconds(StepInTime, stop);

        // 있던 곳이 걷힌다
        Player.SetActive(false);
        if (from > 0)
        {
            ClearEnemies();
            ShowCoins(false);
            _tiles.LeaveCave();
            await Sweep(cave_Block, CaveWidth, false, LeaveTime, stop);
        }
        else
        {
            _tiles.ShowHome(false);
            await Sweep(home_Block, HomeWidth, false, LeaveTime, stop);
        }

        // 아무것도 없는 사이에 층을 바꾸고, 카메라도 새로 나타날 자리로 옮긴다
        GameManager.Floor = floor;
        _inCave = floor > 0;
        if (from == 0 || floor == 0) _dangerPoints = 0;      // 위험도는 집에 가면 사라지고, 더 깊이 내려갈 때는 따라온다
        PlayerBehave.instance.LeaveMap();

        // 새 곳이 깔린다
        if (_inCave)
        {
            GameManager.Run.floor = floor;
            TintCave(floor);
            await Sweep(cave_Block, CaveWidth, true, ArriveTime, stop);

            GameManager.instance.SetSpecialBlock(new Vector3(CaveStairX, 0, CaveStairZ), "Stair");
            if (_coinFloor != floor) ClearCoins();
            _coinFloor = floor;
            ShowCoins(true);
            _tiles.EnterCave(floor);
        }
        else
        {
            await Sweep(home_Block, HomeWidth, true, ArriveTime, stop);
            SetHomeTiles();
        }

        Arrive();
    }

    // 블록을 한 줄씩 켜거나 끈다. 화면에 보이는 줄은 위에서 아래로 차례대로, 보이지 않는 줄은 그동안 몰래 나눠서 한다 (한 프레임에 몰리지 않게)
    private async UniTask Sweep(GameObject[] blocks, int rowLength, bool on, float time, CancellationToken stop)
    {
        Camera cam = PlayerBehave.instance.maincam;
        float middle = cam.transform.position.z, half = cam.orthographicSize + 1f;
        List<int> seen = new List<int>(), hidden = new List<int>();
        for (int row = 0; row * rowLength < blocks.Length; row++)
        {
            bool inView = Mathf.Abs(blocks[row * rowLength].transform.position.z - middle) <= half;
            (inView ? seen : hidden).Add(row);
        }

        float passed = 0f;
        int seenDone = 0, hiddenDone = 0;
        while (seenDone < seen.Count || hiddenDone < hidden.Count)
        {
            passed += Time.deltaTime;
            float part = Mathf.Clamp01(passed / time);
            for (int goal = Mathf.CeilToInt(seen.Count * part); seenDone < goal; seenDone++) ShowRow(blocks, seen[seenDone], rowLength, on);
            for (int goal = Mathf.CeilToInt(hidden.Count * part); hiddenDone < goal; hiddenDone++) ShowRow(blocks, hidden[hiddenDone], rowLength, on);
            await Waits.Frame(stop);
        }
    }

    private static void ShowRow(GameObject[] blocks, int row, int rowLength, bool on)
    {
        for (int i = 0; i < rowLength; i++) blocks[row * rowLength + i].SetActive(on);
    }

    // 새 곳에 섰다: 나타나자마자 움직일 수 있다
    private void Arrive()
    {
        Player.SetActive(true);
        PlayerBehave.instance._isCave = _inCave;
        if (_inCave)
        {
            SetEnemy();
            StartGrace();
        }

        PlayerBehave._playerState = PlayerBehave.PlayerState.IDLE;
        IsTransitioning = false;

        if (_inCave) RestartCoinSpawn();
        PlayerBehave.instance.OnArrived(_inCave);
    }

    // 게임을 켰을 때의 집. 로딩창 뒤에서 한 번에 깔아 두고, 로딩창이 걷힐 때 완성된 모습으로 나타난다.
    // 로딩창이 떠 있는 동안은 게임의 시간이 멈춰 있으므로 여기서는 시간을 기다리지 않는다
    private async UniTaskVoid FirstHome(CancellationToken stop)
    {
        IsTransitioning = true;
        GameManager.instance.blockInfo.Clear();
        PlayerBehave._playerState = PlayerBehave.PlayerState.NONE;

        await Waits.Frame(stop);      // 다른 스크립트의 Start 가 끝난 뒤에

        Player.SetActive(false);

        // 새 판이면 캐릭터부터 고른다 (이어하기로 들어온 판은 저장된 캐릭터 그대로).
        // 고르는 동안 게임은 시작되지 않는다: 집도 음악도 아직 없고 게임의 시간도 멈춰 있다 (BattleSpeed.Refresh).
        // 고르면 로딩창이 한 번 더 뜨고, 그 뒤에서 집을 깐다
        if (GameManager.PickPending && CharacterSelect.Instance != null)
        {
            CharacterSelect.Instance.Open();
            while (CharacterSelect.IsPicking) await Waits.Frame(stop);
            SoundClips.instance.PlayFieldBgm();
        }
        GameManager.PickPending = false;

        for (int i = 0; i < home_Block.Length; i++) home_Block[i].SetActive(true);
        SetHomeTiles();

        while (RetroDesktop.IsLoading) await Waits.Frame(stop);

        Arrive();
    }

    private void SetHomeTiles()
    {
        GameManager.instance.SetSpecialBlock(new Vector3(HomeSettingX, 0, HomeSettingZ), "Setting");
        GameManager.instance.SetSpecialBlock(new Vector3(HomeStoreX, 0, HomeStoreZ), "Store");
        GameManager.instance.SetSpecialBlock(new Vector3(HomeStairX, 0, HomeStairZ), "Stair");
        GameManager.instance.SetSpecialBlock(new Vector3(HomeQuestX, 0, HomeQuestZ), "Quest");
        _tiles.ShowHome(true);
    }
    #endregion

    #region 코인
    /// <summary>코인이 나오는 간격. (맹파워 '골드러쉬'와 아이템의 능력이 줄여 준다)</summary>
    private float CoinDelay
    {
        get { return (GameManager.passive_GoldRush ? GameBalance.CoinSpawnDelayGoldRush : GameBalance.CoinSpawnDelay) / (1f + GameManager.GearBonus(GearPower.CoinRain)); }
    }

    private int CoinLimit
    {
        get { return GameManager.passive_GoldRush ? GameBalance.MaxCoinCountGoldRush : GameBalance.MaxCoinCount; }
    }

    private readonly TaskSlot _coinSpawn = new TaskSlot();

    /// <summary>코인 놓기를 (다시) 시작한다. 겹쳐 돌지 않게 항상 먼저 멈춘다.</summary>
    public void RestartCoinSpawn()
    {
        _coinSpawn.Stop();
        if (_inCave) SpawnCoin(_coinSpawn.Begin(this)).Forget();
    }

    public void StopCoinSpawn()
    {
        _coinSpawn.Stop();
    }

    private async UniTaskVoid SpawnCoin(CancellationToken stop)
    {
        await Waits.Seconds(GameBalance.CoinFirstDelay, stop);

        while (true)
        {
            coinSpawnDeley = CoinDelay;
            maxCoinCount = CoinLimit;

            if (coinCount < maxCoinCount) PlaceCoin();

            await Waits.Seconds(coinSpawnDeley, stop);
        }
    }

    private void PlaceCoin()
    {
        if (_freeCoins.Count == 0) return;

        PlayerBehave player = PlayerBehave.instance;

        for (int attempt = 0; attempt < 30; attempt++)
        {
            int x = Random.Range(CaveMinX + 1, CaveMaxX);
            int z = Random.Range(CaveMinZ + 1, CaveMaxZ);
            int index = CoinIndex(x, z);

            if (_coinAt[index] >= 0) continue;
            if (GameManager.instance.FindBlock(x, z) != null) continue;      // 계단, 상자 같은 특수 칸
            if (player != null && player.GridX == x && player.GridZ == z) continue;

            int coinId = _freeCoins.Pop();
            _coinAt[index] = coinId;
            allCoin[coinId].transform.position = new Vector3(x, 0, z);
            allCoin[coinId].SetActive(true);
            coinCount++;
            PopCoin(allCoin[coinId].transform, player);
            return;
        }
    }

    #region 코인의 모습
    private const float CoinPopTime = 0.5f;
    private const float CoinHop = 0.75f;
    private const float FloorTop = 0.05f;
    private const float CoinHearNear = 7f;      // 이 안에서 나온 코인은 제 소리로, 멀수록 작게 들린다
    private const float CoinSecondRing = 0.075f;    // "짤" 과 "랑" 사이
    private const float CoinHearFar = 13f;      // 화면 밖의 코인은 들리지 않는다

    // 코인이 놓여 있을 때의 높이. 작은 코인도 바닥에 묻히지 않게, 바닥 위로 나오는 두께를 크기에 맞춘다
    private static float CoinRestY(float scale)
    {
        return FloorTop - FloorTop * scale;
    }

    // 짤랑! 작은 것이 튀어 올라 한 바퀴 돌면서 제 크기로 커진다
    private void PopCoin(Transform target, PlayerBehave player)
    {
        float scale = GameBalance.CoinScale(GameManager.CoinValue);
        float rest = CoinRestY(scale);
        Vector3 at = target.position;
        at.y = rest;

        target.DOKill();
        target.position = at;
        target.rotation = Quaternion.Euler(0f, 180f, 0f);
        target.localScale = coin.transform.localScale * (scale * 0.1f);
        DOTween.Sequence().SetTarget(target).SetLink(target.gameObject)
            .Append(target.DOMoveY(rest + CoinHop, CoinPopTime * 0.45f).SetEase(Ease.OutQuad))
            .Append(target.DOMoveY(rest, CoinPopTime * 0.55f).SetEase(Ease.InQuad))
            .Insert(0f, target.DOScale(coin.transform.localScale * scale, CoinPopTime).SetEase(Ease.OutQuad))
            .Insert(0f, target.DORotate(new Vector3(360f, 180f, 0f), CoinPopTime, RotateMode.FastBeyond360).SetEase(Ease.Linear));

        if (player == null) return;
        float distance = Vector2.Distance(new Vector2(at.x, at.z), new Vector2(player.GridX, player.GridZ));
        float volume = Mathf.InverseLerp(CoinHearFar, CoinHearNear, distance);
        if (volume <= 0f) return;
        SoundClips.Play(Sfx.CoinAppear, volume);
        DOVirtual.DelayedCall(CoinSecondRing, () => SoundClips.Play(Sfx.CoinAppear, volume, 1.19f)).SetLink(target.gameObject);
    }

    // 놓여 있는 코인의 크기를 지금의 값에 맞춘다 (돈가치나 적이 강해지면 코인 하나의 값이 오른다)
    private void RestCoin(Transform target)
    {
        float scale = GameBalance.CoinScale(GameManager.CoinValue);
        Vector3 at = target.position;
        at.y = CoinRestY(scale);

        target.DOKill();
        target.SetPositionAndRotation(at, Quaternion.Euler(0f, 180f, 0f));
        target.localScale = coin.transform.localScale * scale;
    }
    #endregion

    /// <summary>그 칸에 코인이 놓여 있는지.</summary>
    public bool HasCoin(int x, int z)
    {
        return IsCaveFloor(x, z) && _coinAt[CoinIndex(x, z)] >= 0;
    }

    /// <summary>그 칸에 코인이 있으면 줍는다.</summary>
    public bool TryPickCoin(int x, int z)
    {
        if (!_inCave || !HasCoin(x, z)) return false;

        int index = CoinIndex(x, z);
        int coinId = _coinAt[index];

        _coinAt[index] = -1;
        allCoin[coinId].transform.DOKill();
        allCoin[coinId].SetActive(false);
        _freeCoins.Push(coinId);
        coinCount--;
        return true;
    }

    private int _coinFloor = 1;     // 지금 놓여 있는 코인들의 층

    // 다른 층으로 갔다: 놓여 있던 코인을 모두 거둔다
    private void ClearCoins()
    {
        for (int i = 0; i < _coinAt.Length; i++)
        {
            if (_coinAt[i] < 0) continue;
            _freeCoins.Push(_coinAt[i]);
            _coinAt[i] = -1;
        }
        coinCount = 0;
    }

    // 동굴을 나가면 코인을 숨기고, 같은 층에 다시 들어오면 그대로 보여 준다
    private void ShowCoins(bool show)
    {
        for (int i = 0; i < _coinAt.Length; i++)
        {
            if (_coinAt[i] < 0) continue;
            GameObject placed = allCoin[_coinAt[i]];
            if (show) RestCoin(placed.transform);
            placed.SetActive(show);
        }
    }
    #endregion

    #region 위험도
    /// <summary>
    /// 동굴에서 적을 잡을수록 오르는 값(0 ~ <see cref="GameBalance.DangerMax"/>). 집에 돌아가면 0 이 된다.
    /// 높을수록 새로 나타나는 적이 강하고 보상이 크다. 보스 칸도 위험도가 쌓여야 나타난다.
    /// </summary>
    public int Danger
    {
        get { return GameBalance.DangerLevel(_dangerPoints); }
    }

    /// <summary>적을 쓰러뜨렸다.</summary>
    public void AddDanger(bool boss)
    {
        SetDangerPoints(_dangerPoints + (boss ? GameBalance.DangerPointsBoss : 1));
    }

    /// <summary>위험도를 단계째 올리거나 내린다 (이벤트 칸).</summary>
    public void ChangeDanger(int levels)
    {
        SetDangerPoints((Danger + levels) * GameBalance.DangerPointsPerLevel);
    }

    private void SetDangerPoints(int points)
    {
        int before = Danger;
        _dangerPoints = Mathf.Clamp(points, 0, GameBalance.DangerMax * GameBalance.DangerPointsPerLevel);
        int now = Danger;
        if (now == before || !_inCave) return;

        // 이미 나와 있는 적도 함께 강해진다 (보상도 함께 커진다)
        for (int i = 0; i < _enemies.Count; i++)
        {
            if (_enemies[i] != null) _enemies[i].SetDanger(now);
        }

        Quests.ReportReached(GameBalance.QuestDanger, now);

        PlayerBehave player = PlayerBehave.instance;
        if (player == null || player._stateUI == null) return;

        int stat = Mathf.RoundToInt((GameBalance.DangerStat(now) - 1f) * 100f);
        int reward = Mathf.RoundToInt((GameBalance.DangerReward(now) - 1f) * 100f);
        player._stateUI.ShowInfo(now > 0 ? $"위험도 {now}\n적이 {stat}% 세지고\n돈은 {reward}% 더 준다" : "위험도 0\n동굴이 조용해졌다");
    }
    #endregion

    #region 적
    /// <summary>
    /// 동굴에 들어올 때 적을 놓는다. 적 강화 단계가 높을수록 수가 늘어난다.
    /// 보스는 여기서 놓지 않는다. 위험도가 쌓이면 보스 칸이 나타나고, 거기서 불러낸다 (<see cref="SpecialTiles"/>).
    /// </summary>
    public void SetEnemy()
    {
        ClearEnemies();

        // (씬에 적힌 enemycount, bosscount 는 쓰지 않는다. 수는 GameBalance 에 있다)
        int commons = GameBalance.CaveEnemyCount + GameManager.FieldLevel / GameBalance.EnemyLevelsPerExtraEnemy;
        for (int i = 0; i < commons; i++) SpawnEnemy(false);
    }

    /// <summary>적 하나를 플레이어·계단·다른 적과 떨어진 빈자리에 놓는다. 자리가 없으면 null.</summary>
    public Enemy SpawnEnemy(bool boss)
    {
        GameObject prefab = boss ? bossPrefab : enemyPrefab;
        if (prefab == null) return null;

        int radius = prefab.GetComponent<Enemy>().BodyRadius;
        int x, z;
        if (!FindEnemySpot(null, radius, out x, out z)) return null;

        return SpawnEnemyAt(boss, x, z, false);
    }

    /// <summary>
    /// 적 하나를 정해진 칸에 놓는다 (보스 칸에서 불러낸 보스, 이벤트로 나타난 적).
    /// temporary 인 적은 전투가 끝나도 새 적으로 바뀌지 않고 그냥 사라진다.
    /// kind 를 정하지 않으면 일반 적은 지금 층에서 나오는 종류 중 하나, 보스는 그 층의 보스다.
    /// </summary>
    public Enemy SpawnEnemyAt(bool boss, int x, int z, bool temporary, EnemyKind kind = null)
    {
        GameObject prefab = boss ? bossPrefab : enemyPrefab;
        if (prefab == null) return null;
        if (kind == null) kind = boss ? EnemyKinds.Boss(GameManager.Floor) : EnemyKinds.Roll(GameManager.Floor, GameManager.FieldLevel);

        // 프리팹에 들어 있는 높이만 쓴다. 가로 위치는 칸 한가운데에 맞춘다
        float height = prefab.transform.position.y;
        GameObject created = Instantiate(prefab, new Vector3(x, height, z), Quaternion.Euler(0, 180, 0), transform);
        Enemy enemy = created.GetComponent<Enemy>();
        enemy.Setup(boss ? GameManager.instance.bossEnemyData : GameManager.instance.commonEnemyData, kind, GameManager.FieldLevel, Danger, x, z, height, this);
        enemy.Temporary = temporary;
        _enemies.Add(enemy);
        return enemy;
    }

    // 플레이어에게서 멀고, 적이 들어갈 수 있는 자리 하나
    private bool FindEnemySpot(Enemy self, int radius, out int x, out int z)
    {
        PlayerBehave player = PlayerBehave.instance;
        int playerX = player != null ? player.GridX : 0;
        int playerZ = player != null ? player.GridZ : 0;

        for (int attempt = 0; attempt < 120; attempt++)
        {
            x = Random.Range(CaveMinX + 1 + radius, CaveMaxX - radius);
            z = Random.Range(CaveMinZ + 1 + radius, CaveMaxZ - radius);

            if (Distance(x, z, playerX, playerZ) < GameBalance.EnemySpawnDistance + radius) continue;
            if (!CanEnemyEnter(self, radius, x, z, false)) continue;
            return true;
        }

        x = 0;
        z = 0;
        return false;
    }

    /// <summary>전투가 끝난 적을 없애고, 새 일반 적을 다른 곳에 놓는다. (보스와 이벤트로 나타난 적은 그냥 사라진다)</summary>
    public void ReplaceEnemy(Enemy enemy)
    {
        if (enemy == null) return;

        bool respawn = !enemy.IsBoss && !enemy.Temporary;
        _enemies.Remove(enemy);
        Destroy(enemy.gameObject);

        if (_inCave && respawn) SpawnEnemy(false);
    }

    private void ClearEnemies()
    {
        for (int i = 0; i < _enemies.Count; i++)
        {
            if (_enemies[i] != null) Destroy(_enemies[i].gameObject);
        }
        _enemies.Clear();
    }

    /// <summary>적이 그 칸으로 가도 되는지. (벽·계단·다른 적과 너무 가깝지 않아야 한다. 쫓는 중에는 다른 적에게 더 붙을 수 있다)</summary>
    public bool CanEnemyEnter(Enemy self, int x, int z, bool chasing)
    {
        return CanEnemyEnter(self, self.BodyRadius, x, z, chasing);
    }

    private bool CanEnemyEnter(Enemy self, int radius, int x, int z, bool chasing)
    {
        if (x <= CaveMinX + radius || x >= CaveMaxX - radius || z <= CaveMinZ + radius || z >= CaveMaxZ - radius) return false;
        if (Distance(x, z, CaveStairX, CaveStairZ) < GameBalance.EnemyStairDistance + radius) return false;

        int spacing = chasing ? GameBalance.EnemySpacingChasing : GameBalance.EnemySpacing;
        for (int i = 0; i < _enemies.Count; i++)
        {
            Enemy other = _enemies[i];
            if (other == null || other == self) continue;
            if (Distance(x, z, other.GridX, other.GridZ) < spacing + radius + other.BodyRadius) return false;
        }
        return true;
    }

    /// <summary>그 칸과 맞닿아 있는 적. 없으면 null.</summary>
    public Enemy FindEnemyTouching(int x, int z)
    {
        for (int i = 0; i < _enemies.Count; i++)
        {
            if (_enemies[i] != null && _enemies[i].Touches(x, z)) return _enemies[i];
        }
        return null;
    }

    /// <summary>전투 중에는 다른 적들의 시야 표시를 숨긴다.</summary>
    public void ShowEnemySights(bool show)
    {
        for (int i = 0; i < _enemies.Count; i++)
        {
            if (_enemies[i] != null) _enemies[i].ShowSight(show);
        }
    }

    /// <summary>전투 화면에는 지금 싸우는 적만 남긴다. 다른 적의 몸을 감추고, null 을 넣으면 모두 다시 보여 준다.</summary>
    public void ShowOnlyEnemy(Enemy fighter)
    {
        for (int i = 0; i < _enemies.Count; i++)
        {
            if (_enemies[i] != null) _enemies[i].ShowBody(fighter == null || _enemies[i] == fighter);
        }
    }

    /// <summary>
    /// 전투가 끝난 뒤: 적들이 플레이어를 잊고 순찰로 돌아간다. 바로 옆에 붙어 있던 적은 다른 곳으로 옮긴다
    /// (전투가 끝나자마자 또 전투가 되지 않게).
    /// </summary>
    public void CalmEnemies(int playerX, int playerZ)
    {
        for (int i = 0; i < _enemies.Count; i++)
        {
            Enemy enemy = _enemies[i];
            if (enemy == null) continue;

            int x = enemy.GridX, z = enemy.GridZ;
            bool tooClose = Distance(x, z, playerX, playerZ) <= 3 + enemy.BodyRadius;
            if (tooClose)
            {
                int newX, newZ;
                if (FindEnemySpot(enemy, enemy.BodyRadius, out newX, out newZ))
                {
                    x = newX;
                    z = newZ;
                }
            }
            enemy.Calm(x, z);
        }
        StartGrace();
    }

    private static int Distance(int x1, int z1, int x2, int z2)
    {
        return Mathf.Max(Mathf.Abs(x1 - x2), Mathf.Abs(z1 - z2));
    }
    #endregion
}
