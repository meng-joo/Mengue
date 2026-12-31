using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 맵 담당. 집(상점·설정·계단)과 동굴(적·보스·코인)의 블록을 미리 만들어 두고, 계단을 밟으면 바꿔 보여 준다.
/// 집과 동굴은 같은 자리에 겹쳐 있고 한 번에 하나만 켜져 있다.
/// 동굴에 있는 코인과 적도 여기서 관리한다.
/// </summary>
public class Setting : MonoBehaviour
{
    #region 맵 크기 (바깥 한 줄은 벽)
    public const int MinX = -5;
    public const int MaxX = 5;
    public const int MaxZ = 5;
    public const int MinZ = -5;

    public const int CaveMinX = -12;
    public const int CaveMaxX = 12;
    public const int CaveMaxZ = 12;
    public const int CaveMinZ = -12;

    /// <summary>동굴에서 걸어 다닐 수 있는 칸의 한 변 길이.</summary>
    private const int CaveInner = CaveMaxX - CaveMinX - 1;

    public const int HomeStoreX = 0, HomeStoreZ = MaxZ - 1;
    public const int HomeStairX = 0, HomeStairZ = MinZ + 1;
    public const int HomeSettingX = MinX + 1, HomeSettingZ = MaxZ - 1;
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

    private bool[] _coinOn;                                     // 동굴 칸마다 코인이 놓여 있는지
    private readonly List<Enemy> _enemies = new List<Enemy>();
    private bool _inCave;

    /// <summary>집과 동굴을 바꾸는 중인지 (블록이 깔리는 동안).</summary>
    public bool IsTransitioning { get; private set; }

    public IReadOnlyList<Enemy> Enemies
    {
        get { return _enemies; }
    }

    void Start()
    {
        coinCount = 0;
        if (backGroundPrefab != null)
        {
            CreateCaveBlock();
            CreateStartBlock();
        }

        SaveCoin();
        StartCoroutine(ActiveStartBlock());
    }

    #region 블록·코인 미리 만들기
    public void SaveCoin()
    {
        allCoin = new GameObject[CaveInner * CaveInner];
        _coinOn = new bool[allCoin.Length];
        Quaternion rotation = Quaternion.Euler(0, 180, 0);

        int total = 0;

        for (int i = CaveMaxZ - 1; i > CaveMinZ; i--)
        {
            for (int j = CaveMinX + 1; j < CaveMaxX; j++)
            {
                allCoin[total] = Instantiate(coin, new Vector3(j, 0, i), rotation, transform);
                allCoin[total].SetActive(false);
                total++;
            }
        }
    }

    private static int CoinIndex(int x, int z)
    {
        return (CaveMaxZ - 1 - z) * CaveInner + (x - (CaveMinX + 1));
    }

    void CreateStartBlock()
    {
        home_Block = new GameObject[(MaxX - MinX + 1) * (MaxZ - MinZ + 1)];
        int total = 0;

        for (int i = MaxZ; i >= MinZ; i--)
        {
            for (int j = MinX; j <= MaxX; j++)
            {
                Vector3 pos = new Vector3(j, 0, i);
                GameObject prefab;

                if (j == MaxX || j == MinX || i == MinZ || i == MaxZ) prefab = Wall;
                else if (i == HomeSettingZ && j == HomeSettingX) prefab = settingBlock;
                else if (i == HomeStoreZ && j == HomeStoreX) prefab = storeBlock;
                else if (i == HomeStairZ && j == HomeStairX) prefab = stairBlock;
                else prefab = backGroundPrefab;

                home_Block[total] = Instantiate(prefab, pos, Quaternion.identity, transform);
                home_Block[total].SetActive(false);
                total++;
            }
        }
    }

    void CreateCaveBlock()
    {
        cave_Block = new GameObject[(CaveMaxX - CaveMinX + 1) * (CaveMaxZ - CaveMinZ + 1)];
        int total = 0;

        for (int i = CaveMaxZ; i >= CaveMinZ; i--)
        {
            for (int j = CaveMinX; j <= CaveMaxX; j++)
            {
                Vector3 pos = new Vector3(j, 0, i);
                GameObject prefab;

                if (j == CaveMaxX || j == CaveMinX || i == CaveMinZ || i == CaveMaxZ) prefab = Wall;
                else if (i == CaveStairZ && j == CaveStairX) prefab = stairBlock;
                else prefab = backGroundPrefab;

                cave_Block[total] = Instantiate(prefab, pos, Quaternion.identity, transform);
                cave_Block[total].SetActive(false);
                total++;
            }
        }
    }

    public void CreatePlayer()
    {
        Player.SetActive(true);
    }
    #endregion

    #region 집 ↔ 동굴
    /// <summary>계단을 밟았을 때 불린다. (씬에서 PlayerBehave._PlayerMove 에 연결돼 있다)</summary>
    public void IsPlayerInCave()
    {
        if (IsTransitioning) return;

        if (_inCave)
        {
            ActivitingStartBlock();
        }
        else
        {
            ActivitingCaveBlock();
        }
    }

    public void ActivitingCaveBlock()
    {
        StartCoroutine(ActiveCaveBlock());
    }

    public void ActivitingStartBlock()
    {
        StartCoroutine(ActiveStartBlock());
    }

    public IEnumerator ActiveCaveBlock()
    {
        IsTransitioning = true;
        GameManager.instance.blockInfo.Clear();
        PlayerBehave._playerState = PlayerBehave.PlayerState.NONE;

        yield return Waits.Seconds(0.2f);

        Player.SetActive(false);

        yield return Waits.Seconds(0.2f);

        WaitForSeconds rowWait = Waits.Seconds(0.01f);
        int rowLength = MaxX - MinX + 1;

        for (int i = 0; i < home_Block.Length; i++)
        {
            home_Block[i].SetActive(false);
            if (i % rowLength == rowLength - 1) yield return rowWait;
        }

        yield return Waits.Seconds(2f);

        rowLength = CaveMaxX - CaveMinX + 1;

        for (int i = 0; i < cave_Block.Length; i++)
        {
            cave_Block[i].SetActive(true);
            if (i % rowLength == rowLength - 1) yield return rowWait;
        }

        GameManager.instance.SetSpecialBlock(new Vector3(CaveStairX, 0, CaveStairZ), "Stair");

        _inCave = true;
        ShowCoins(true);

        yield return Waits.Seconds(0.6f);

        Player.SetActive(true);
        PlayerBehave.instance._isCave = true;
        SetEnemy();

        PlayerBehave._playerState = PlayerBehave.PlayerState.IDLE;
        IsTransitioning = false;

        RestartCoinSpawn();
        PlayerBehave.instance.OnArrived(true);
    }

    public IEnumerator ActiveStartBlock()
    {
        IsTransitioning = true;
        GameManager.instance.blockInfo.Clear();
        PlayerBehave._playerState = PlayerBehave.PlayerState.NONE;

        StopCoroutine("SpawnCoin");

        yield return Waits.Seconds(0.2f);

        Player.SetActive(false);
        ClearEnemies();
        ShowCoins(false);

        yield return Waits.Seconds(0.2f);

        WaitForSeconds rowWait = Waits.Seconds(0.01f);

        if (_inCave)
        {
            int rowLength = CaveMaxX - CaveMinX + 1;

            for (int i = 0; i < cave_Block.Length; i++)
            {
                cave_Block[i].SetActive(false);
                if (i % rowLength == rowLength - 1) yield return rowWait;
            }

            yield return Waits.Seconds(1f);
        }

        _inCave = false;

        // 집은 블록 하나씩 깔린다
        for (int i = 0; i < home_Block.Length; i++)
        {
            home_Block[i].SetActive(true);
            yield return rowWait;
        }

        GameManager.instance.SetSpecialBlock(new Vector3(HomeSettingX, 0, HomeSettingZ), "Setting");
        GameManager.instance.SetSpecialBlock(new Vector3(HomeStoreX, 0, HomeStoreZ), "Store");
        GameManager.instance.SetSpecialBlock(new Vector3(HomeStairX, 0, HomeStairZ), "Stair");

        yield return Waits.Seconds(0.6f);

        Player.SetActive(true);
        PlayerBehave.instance._isCave = false;
        PlayerBehave._playerState = PlayerBehave.PlayerState.IDLE;
        IsTransitioning = false;

        PlayerBehave.instance.OnArrived(false);
    }
    #endregion

    #region 코인
    /// <summary>코인이 나오는 간격. (아이템 '골드러쉬'가 있으면 빨라진다)</summary>
    private float CoinDelay
    {
        get { return GameManager.passive_GoldRush ? GameBalance.CoinSpawnDelayGoldRush : GameBalance.CoinSpawnDelay; }
    }

    private int CoinLimit
    {
        get { return GameManager.passive_GoldRush ? GameBalance.MaxCoinCountGoldRush : GameBalance.MaxCoinCount; }
    }

    /// <summary>코인 놓기를 (다시) 시작한다. 겹쳐 돌지 않게 항상 먼저 멈춘다.</summary>
    public void RestartCoinSpawn()
    {
        StopCoroutine("SpawnCoin");
        if (_inCave) StartCoroutine("SpawnCoin");
    }

    public void StopCoinSpawn()
    {
        StopCoroutine("SpawnCoin");
    }

    public IEnumerator SpawnCoin()
    {
        yield return Waits.Seconds(GameBalance.CoinFirstDelay);

        while (true)
        {
            coinSpawnDeley = CoinDelay;
            maxCoinCount = CoinLimit;

            if (coinCount < maxCoinCount) PlaceCoin();

            yield return Waits.Seconds(coinSpawnDeley);
        }
    }

    private void PlaceCoin()
    {
        PlayerBehave player = PlayerBehave.instance;

        for (int attempt = 0; attempt < 30; attempt++)
        {
            int x = Random.Range(CaveMinX + 1, CaveMaxX);
            int z = Random.Range(CaveMinZ + 1, CaveMaxZ);
            int index = CoinIndex(x, z);

            if (_coinOn[index]) continue;
            if (x == CaveStairX && z == CaveStairZ) continue;
            if (player != null && player.GridX == x && player.GridZ == z) continue;

            _coinOn[index] = true;
            allCoin[index].SetActive(true);
            coinCount++;
            return;
        }
    }

    /// <summary>그 칸에 코인이 있으면 줍는다.</summary>
    public bool TryPickCoin(int x, int z)
    {
        if (!_inCave) return false;
        if (x <= CaveMinX || x >= CaveMaxX || z <= CaveMinZ || z >= CaveMaxZ) return false;

        int index = CoinIndex(x, z);
        if (!_coinOn[index]) return false;

        _coinOn[index] = false;
        allCoin[index].SetActive(false);
        coinCount--;
        return true;
    }

    // 동굴을 나가면 코인을 숨기고, 다시 들어오면 그대로 보여 준다
    private void ShowCoins(bool show)
    {
        for (int i = 0; i < allCoin.Length; i++)
        {
            if (_coinOn[i]) allCoin[i].SetActive(show);
        }
    }
    #endregion

    #region 적
    /// <summary>동굴에 들어올 때 적과 보스를 놓는다. 적 강화 단계가 높을수록 수가 늘어난다.</summary>
    public void SetEnemy()
    {
        ClearEnemies();

        int level = GameManager.EnemyLevel;
        int commons = enemycount + level / GameBalance.EnemyLevelsPerExtraEnemy;
        int bosses = bosscount + level / GameBalance.EnemyLevelsPerExtraBoss;

        for (int i = 0; i < bosses; i++) SpawnEnemy(true);
        for (int i = 0; i < commons; i++) SpawnEnemy(false);
    }

    /// <summary>적 하나를 플레이어·계단·다른 적과 떨어진 빈자리에 놓는다. 자리가 없으면 null.</summary>
    public Enemy SpawnEnemy(bool boss)
    {
        GameObject prefab = boss ? bossPrefab : enemyPrefab;
        if (prefab == null) return null;

        PlayerBehave player = PlayerBehave.instance;
        int playerX = player != null ? player.GridX : 0;
        int playerZ = player != null ? player.GridZ : 0;

        for (int attempt = 0; attempt < 80; attempt++)
        {
            int x = Random.Range(CaveMinX + 2, CaveMaxX - 2);
            int z = Random.Range(CaveMinZ + 2, CaveMaxZ - 2);

            if (Distance(x, z, playerX, playerZ) < 5) continue;
            if (!CanEnemyEnter(null, x, z)) continue;

            Vector3 offset = prefab.transform.position;
            GameObject created = Instantiate(prefab, new Vector3(x + offset.x, offset.y, z + offset.z), Quaternion.Euler(0, 180, 0), transform);
            Enemy enemy = created.GetComponent<Enemy>();
            enemy.Setup(boss ? GameManager.instance.bossEnemyData : GameManager.instance.commonEnemyData, GameManager.EnemyLevel, x, z, offset, this);
            _enemies.Add(enemy);
            return enemy;
        }

        return null;
    }

    /// <summary>전투가 끝난 적을 없애고, 같은 종류의 새 적을 다른 곳에 놓는다.</summary>
    public void ReplaceEnemy(Enemy enemy)
    {
        if (enemy == null) return;

        bool boss = enemy.IsBoss;
        _enemies.Remove(enemy);
        Destroy(enemy.gameObject);

        if (_inCave) SpawnEnemy(boss);
    }

    private void ClearEnemies()
    {
        for (int i = 0; i < _enemies.Count; i++)
        {
            if (_enemies[i] != null) Destroy(_enemies[i].gameObject);
        }
        _enemies.Clear();
    }

    /// <summary>적이 그 칸으로 가도 되는지. (벽·계단·다른 적과 너무 가깝지 않아야 한다)</summary>
    public bool CanEnemyEnter(Enemy self, int x, int z)
    {
        if (x < CaveMinX + 2 || x > CaveMaxX - 3 || z < CaveMinZ + 2 || z > CaveMaxZ - 3) return false;
        if (Distance(x, z, CaveStairX, CaveStairZ) < 4) return false;

        for (int i = 0; i < _enemies.Count; i++)
        {
            Enemy other = _enemies[i];
            if (other == null || other == self) continue;
            if (Distance(x, z, other.GridX, other.GridZ) < 5) return false;
        }
        return true;
    }

    /// <summary>플레이어가 한 걸음 걸은 뒤: 적들을 움직인다.</summary>
    public void StepEnemies()
    {
        for (int i = 0; i < _enemies.Count; i++)
        {
            if (_enemies[i] != null) _enemies[i].OnPlayerStepped();
        }
    }

    /// <summary>그 칸을 보고 있는 적. 없으면 null.</summary>
    public Enemy FindEnemySeeing(int x, int z)
    {
        for (int i = 0; i < _enemies.Count; i++)
        {
            if (_enemies[i] != null && _enemies[i].Sees(x, z)) return _enemies[i];
        }
        return null;
    }

    private static int Distance(int x1, int z1, int x2, int z2)
    {
        return Mathf.Max(Mathf.Abs(x1 - x2), Mathf.Abs(z1 - z2));
    }
    #endregion
}
