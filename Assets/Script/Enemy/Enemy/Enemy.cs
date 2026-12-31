using System.Collections;
using DG.Tweening;
using UnityEngine;

/// <summary>
/// 동굴을 돌아다니는 적의 공통 부분. (일반 적 CommonEnemy, 보스 Boss)
/// 위치는 칸(GridX, GridZ)으로 관리하고, 플레이어가 시야 표시(enemyView) 안으로 들어오면 전투가 시작된다.
/// 전투의 계산과 진행은 SkillUI 가 하고, 여기는 능력치와 화면 연출만 맡는다.
/// </summary>
public abstract class Enemy : MonoBehaviour
{
    #region 프리팹에 연결된 값 (이름을 바꾸지 말 것)
    public bool _canEnemyMove = true;
    public GameObject enemyView;
    public PlayerBehave pPos;
    public ParticleSystem[] _particleSystem;
    public Vector3 tempVec;
    #endregion

    public EnemyDataSO Data { get; private set; }
    public int Level { get; private set; }
    public int MaxHealth { get; private set; }
    public int Health { get; set; }
    public int Attack { get; private set; }
    public int Defence { get; private set; }
    /// <summary>쓰러뜨리면 주는 돈 (돈가치를 곱하기 전).</summary>
    public int Money { get; private set; }

    public int GridX { get; private set; }
    public int GridZ { get; private set; }

    public abstract bool IsBoss { get; }
    /// <summary>전투에서 플레이어 옆에 설 때의 높이.</summary>
    protected abstract float BattleHeight { get; }
    /// <summary>전투에서 카메라 쪽으로 기울이는 각도.</summary>
    protected abstract float BattleTilt { get; }

    public string Name
    {
        get { return Data.displayName; }
    }

    private Setting _setting;
    private Vector3 _fieldOffset;     // 칸 좌표에서 실제 위치까지의 차이 (프리팹에 들어 있는 위치)
    private float _viewHalfX = 1.5f;  // 시야 표시의 절반 크기
    private float _viewHalfZ = 1.5f;
    private int _stepCount;

    public void Setup(EnemyDataSO data, int level, int x, int z, Vector3 fieldOffset, Setting setting)
    {
        Data = data;
        Level = level;
        _setting = setting;
        _fieldOffset = fieldOffset;

        MaxHealth = data.Health(level);
        Health = MaxHealth;
        Attack = data.Attack(level);
        Defence = data.Defence(level);
        Money = data.Money(level);

        GridX = x;
        GridZ = z;
        tempVec = transform.position;
        pPos = PlayerBehave.instance;
        _stepCount = Random.Range(0, data.MoveInterval);   // 적들이 한꺼번에 움직이지 않게

        if (enemyView != null)
        {
            Renderer view = enemyView.GetComponent<Renderer>();
            if (view != null)
            {
                _viewHalfX = view.bounds.extents.x;
                _viewHalfZ = view.bounds.extents.z;
            }
        }
    }

    #region 시야, 이동
    /// <summary>그 칸이 이 적의 시야 표시 안인지.</summary>
    public bool Sees(int x, int z)
    {
        float centerX = GridX + _fieldOffset.x;
        float centerZ = GridZ + _fieldOffset.z;
        return Mathf.Abs(x - centerX) < _viewHalfX - 0.05f && Mathf.Abs(z - centerZ) < _viewHalfZ - 0.05f;
    }

    /// <summary>플레이어가 한 걸음 걸을 때마다 불린다. 정해진 걸음 수마다 아무 방향으로 한 칸 움직인다.</summary>
    public void OnPlayerStepped()
    {
        _stepCount++;
        if (_stepCount < Data.MoveInterval) return;
        _stepCount = 0;

        int x = Random.Range(-1, 2);
        int z = Random.Range(-1, 2);
        if (x != 0) z = 0;
        if (x == 0 && z == 0) return;

        int nextX = GridX + x;
        int nextZ = GridZ + z;
        if (!_setting.CanEnemyEnter(this, nextX, nextZ)) return;

        GridX = nextX;
        GridZ = nextZ;
        transform.DOKill();
        transform.DOMove(FieldPosition(), 0.13f).SetLink(gameObject);
    }

    private Vector3 FieldPosition()
    {
        return new Vector3(GridX + _fieldOffset.x, _fieldOffset.y, GridZ + _fieldOffset.z);
    }
    #endregion

    #region 전투 연출
    /// <summary>전투가 시작될 때: 시야 표시를 끄고 플레이어 옆으로 온다.</summary>
    public void StartBattle(GameObject player)
    {
        StartCoroutine(BattleEnemy(player));
    }

    private IEnumerator BattleEnemy(GameObject player)
    {
        if (enemyView != null) enemyView.SetActive(false);
        yield return Waits.Seconds(0.2f);

        transform.DOKill();
        transform.position = player.transform.position + new Vector3(1f, BattleHeight, 1f);
        transform.LookAt(player.transform);
        transform.rotation *= Quaternion.Euler(BattleTilt, 0f, 0f);
    }

    /// <summary>맞았을 때의 이펙트.</summary>
    public void PlayHitParticle()
    {
        SpawnParticle(0, transform.position + Vector3.forward);
    }

    /// <summary>몇 번째 이펙트를 그 위치에 낸다. 프리팹에 그 번호가 없으면 아무것도 하지 않는다.</summary>
    public void SpawnParticle(int index, Vector3 position)
    {
        if (_particleSystem == null || index >= _particleSystem.Length || _particleSystem[index] == null) return;

        ParticleSystem particle = Instantiate(_particleSystem[index], position, Quaternion.identity);
        Destroy(particle.gameObject, 5f);
    }
    #endregion
}
