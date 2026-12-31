using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BackGround : MonoBehaviour
{
    public const int MinX = -25;
    public const int MaxX = 25;
    public const int MaxZ = 25;
    public const int MinZ = -25;

    public float coinSpawnDeley = 7.5f;
    public int coinCount = 0;

    public List<Enemy> _enemyList = new List<Enemy>();
    public List<Boss> _bossList = new List<Boss>();

    public GameObject backGroundPrefab = null;
    public GameObject Wall = null;
    public GameObject Player = null;
    public GameObject storeBlock = null;
    public GameObject coin = null;
    public Enemy _enemy = null;
    public Boss _boss = null;

    public int maxCoinCount = 100;

    [Range(1, 25)]
    public int enemycount;

    /// <summary>맵을 다 깔고 처음 적·보스 배치까지 끝났으면 true. (이어하기가 이 뒤에 추가 적을 만든다)</summary>
    public bool IsWorldReady { get; private set; }

    // 주운 코인을 모아 두는 곳. 새 코인이 필요하면 여기서 먼저 꺼내 쓴다.
    private readonly Stack<GameObject> _coinPool = new Stack<GameObject>();
    private static readonly Quaternion _coinRotation = Quaternion.Euler(0, 180, 0);

    void Start()
    {
        coinCount = 0;
        if (backGroundPrefab != null)
        {
            StartCoroutine(CreateBackGroundBlock());
            StartCoroutine("SpawnCoin");
        }
        maxCoinCount = 100;
        coinSpawnDeley = 6f;
    }

    IEnumerator CreateBackGroundBlock()
    {
        GameObject _groundprefab = backGroundPrefab;
        GameObject _wall = Wall;
        GameObject _storeBlock = storeBlock;

        for (int i = MaxZ; i >= MinZ; i--)
        {
            for (int j = MinX; j <= MaxX; j++)
            {
                if (j == MaxX || j == MinX || i == MinZ || i == MaxZ)
                {
                    Instantiate(_wall, new Vector3(j, 0, i), Quaternion.identity);
                }
                else if (i >= MaxZ - 2 && (j >= -1 && j <= 1))
                {
                    Instantiate(_storeBlock, new Vector3(j, 0, i), Quaternion.identity);
                }
                else
                {
                    Instantiate(_groundprefab, new Vector3(j, 0, i), Quaternion.identity);
                }
            }
            yield return Waits.Seconds(0.1f);
        }

        CreatePlayer();
    }

    public void CreatePlayer()
    {
        int x = Random.Range(-2, 3);  //  2
        int z = Random.Range(-2, 3);  // -2
        Player.transform.position = new Vector3(x, 0, z);
        Player.SetActive(true);

        StartCoroutine(CreateEnemyForCount(x, z));
    }

    IEnumerator CreateEnemyForCount(int Px, int Pz)
    {
        Random.Range(1, 11); // 값은 쓰지 않지만 난수 순서(적 배치)를 원본과 같게 유지하려고 남긴다
        WaitForSeconds wait = Waits.Seconds(0.002f);
        for (int i = 0; i < enemycount; i++)
        {
            CreateEnemy(Px, Pz);
            yield return wait;
        }

        CreateBoss(Px, Pz);
        IsWorldReady = true;
    }


    public void CreateBoss(int Px = 0, int Pz = 0)
    {
        Boss boss = _boss;

        int z1 = Random.Range(MinZ + 2, -5);
        int z2 = Random.Range(5, MaxZ - 2);
        int x1 = Random.Range(MinX + 2, -5);
        int x2 = Random.Range(5, MaxX - 2);

        int a = Random.Range(0, 2);

        int x, z;
        x = a == 1 ? x1 : x2;
        z = a == 1 ? z1 : z2;

        for (int j = 0; j < _bossList.Count; j++)
        {
            if (x == Mathf.RoundToInt(_bossList[j].transform.position.x) && z == Mathf.RoundToInt(_bossList[j].transform.position.z))
            {
                x += Random.Range(-3, 3);
                z += Random.Range(-3, 3);
            }
        }

        // 주의: 목록에는 원본대로 프리팹을 넣는다 (적 이동의 겹침 판정이 이 값에 맞춰져 있다)
        _bossList.Add(boss);
        Instantiate(boss, new Vector3(x, 0, z), Quaternion.Euler(0, 180, 0));
    }

    public void CreateEnemy(int Px = 0, int Pz = 0)
    {
        Enemy enemy = _enemy;
        int z1 = Random.Range(MinZ + 2, -3);
        int z2 = Random.Range(3, MaxZ - 2);
        int x1 = Random.Range(MinX + 2, -3);
        int x2 = Random.Range(3, MaxX - 2);

        int a = Random.Range(0, 2);

        int x, z;
        x = a == 1 ? x1 : x2;
        z = a == 1 ? z1 : z2;

        for (int j = 0; j < _enemyList.Count; j++)
        {
            if (x == Mathf.RoundToInt(_enemyList[j].transform.position.x) && z == Mathf.RoundToInt(_enemyList[j].transform.position.z))
            {
                x += Random.Range(-3, 3);
                z += Random.Range(-3, 3);
            }
        }

        // 주의: 목록에는 원본대로 프리팹을 넣는다 (적 이동의 겹침 판정이 이 값에 맞춰져 있다)
        _enemyList.Add(enemy);
        Instantiate(enemy, new Vector3(x, 0, z), Quaternion.Euler(0, 180, 0));
    }

    private void PlaceCoin(Vector3 position)
    {
        if (_coinPool.Count > 0)
        {
            GameObject pooled = _coinPool.Pop();
            pooled.transform.SetPositionAndRotation(position, _coinRotation);
            pooled.SetActive(true);
        }
        else
        {
            Instantiate(coin, position, _coinRotation);
        }
    }

    /// <summary>플레이어가 주운 코인을 돌려받는다. (예전에는 Destroy로 없앴다)</summary>
    public void ReleaseCoin(GameObject coinObject)
    {
        coinObject.SetActive(false);
        _coinPool.Push(coinObject);
    }

    public IEnumerator SpawnCoin()
    {
        yield return Waits.Seconds(7f);

        while (true)
        {
            if (coinCount < maxCoinCount)
            {
                yield return Waits.Seconds(coinSpawnDeley);
                int x = Random.Range(MinX + 1, MaxX);
                int z = Random.Range(MinZ + 1, MaxZ - 2);

                PlaceCoin(new Vector3(x, 0, z));
                coinCount++;
            }

            else yield return Waits.Seconds(coinSpawnDeley * coinSpawnDeley - 7);
        }
    }
}
