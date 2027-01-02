using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

/// <summary>
/// 동굴을 돌아다니는 적의 공통 부분. (일반 적 CommonEnemy, 보스 Boss)
///
/// 필드에서는 스스로 움직인다: 순찰 → (시야에 플레이어가 들어오면) 발견 → 추격 → (놓치면) 두리번 → 순찰.
/// 위치는 칸(GridX, GridZ)이고 바라보는 방향이 있다. 시야는 바라보는 쪽으로 퍼지는 칸들이며 EnemySight 가 바닥에 그린다.
/// 플레이어와 맞닿으면 전투가 시작된다. 적이 몰랐으면 플레이어가 먼저이고, 알아챈 상태였으면 이속이 높은 쪽이 먼저 때린다.
/// 전투의 계산과 진행은 SkillUI 가 하고, 여기는 능력치와 필드에서의 행동만 맡는다.
/// </summary>
public abstract class Enemy : MonoBehaviour
{
    #region 프리팹에 연결된 값 (이름을 바꾸지 말 것)
    public bool _canEnemyMove = true;
    /// <summary>2022년의 시야 표시(바닥의 네모). 지금은 쓰지 않고 꺼 둔다. 시야는 EnemySight 가 그린다.</summary>
    public GameObject enemyView;
    public PlayerBehave pPos;
    /// <summary>예전 전투 이펙트(에셋). 지금은 쓰지 않는다. 전투의 이펙트는 모두 BattleFx 의 픽셀 이펙트다.</summary>
    public ParticleSystem[] _particleSystem;
    public Vector3 tempVec;
    #endregion

    public EnemyDataSO Data { get; private set; }
    /// <summary>적의 종류: 이름, 얼굴, 능력치의 배율, 특징.</summary>
    public EnemyKind Kind { get; private set; } = EnemyKinds.Plain;
    public int Level { get; private set; }
    /// <summary>나타났을 때의 동굴 위험도. 높을수록 체력·공격력·보상이 크다.</summary>
    public int Danger { get; private set; }
    /// <summary>전투가 끝나면 새 적으로 바뀌지 않고 사라지는 적 (보스 칸의 보스, 이벤트로 나타난 적).</summary>
    public bool Temporary { get; set; }
    public int MaxHealth { get; private set; }
    public int Health { get; set; }
    public int Attack { get; private set; }
    public int Defence { get; private set; }
    public int Speed { get; private set; }
    /// <summary>쓰러뜨리면 주는 돈 (돈가치를 곱하기 전).</summary>
    public int Money { get; private set; }

    public int GridX { get; private set; }
    public int GridZ { get; private set; }

    public abstract bool IsBoss { get; }
    /// <summary>몸이 차지하는 칸. 0이면 한 칸, 1이면 가운데 칸과 그 둘레(3x3).</summary>
    public abstract int BodyRadius { get; }
    /// <summary>전투에서 서 있는 높이.</summary>
    public abstract float BattleHeight { get; }
    /// <summary>전투에서 판을 세우는 각도.</summary>
    public abstract float BattleTilt { get; }
    /// <summary>전투에서 플레이어와 떨어져 서는 거리.</summary>
    public abstract float BattleDistance { get; }
    /// <summary>바닥의 시야 표시에 쓰는 색. 종류와 상관없이 일반 적은 빨강, 보스는 보라다 (위험한 칸이 한눈에 보이게).</summary>
    public abstract Color ThemeColor { get; }

    /// <summary>몸의 대표 색 (이펙트).</summary>
    public Color BodyColor
    {
        get { return Kind.color; }
    }

    // 흐헹헹과 뽀스는 이름과 공격의 이름이 데이터 에셋에 있다
    public string Name
    {
        get { return Kind.original ? Data.displayName : Kind.name; }
    }

    public string AttackName
    {
        get { return Kind.original ? Data.attackName : Kind.attack; }
    }

    private enum Mind { Patrol, Alert, Chase, Lost }

    private Setting _setting;
    private float _fieldHeight;       // 필드에서의 높이 (프리팹에 들어 있는 값)
    private Vector3 _fieldScale;
    private EnemySight _sight;
    private BattleActor _actor;

    private Mind _mind;
    private float _timer;             // 다음 행동까지 남은 시간
    private float _chaseLeft;         // 안 보인 채로 더 쫓아갈 시간
    private float _stamina;           // 보이든 안 보이든 더 쫓아갈 수 있는 시간
    private bool _tired;              // 지쳐서 포기했다: 쉬는 동안은 눈앞에 있어도 쫓지 않는다
    private int _faceX;
    private int _faceZ = -1;
    private int _straight;            // 같은 방향으로 이어서 걸은 칸 수
    private int _straightGoal;
    private bool _inBattle;
    private readonly List<Renderer> _hiddenBodies = new List<Renderer>();     // 다른 적의 전투 동안 꺼 둔 그림들

    /// <summary>
    /// 위험도에 맞춰 체력·공격력·보상을 다시 정한다 (체력은 가득 찬다).
    /// 동굴의 위험도가 바뀔 때마다 필드에 있는 적 모두에게 적용된다. 싸우는 중인 적은 건드리지 않는다.
    /// </summary>
    public void SetDanger(int danger)
    {
        if (_inBattle || Data == null) return;

        Danger = danger;
        float stat = GameBalance.DangerStat(danger, IsBoss);
        MaxHealth = Mathf.RoundToInt(Data.Health(Level) * Kind.health * stat);
        Health = MaxHealth;
        Attack = Mathf.RoundToInt(Data.Attack(Level) * Kind.power * stat);
        Money = GameBalance.RewardMoney(Data.Money(Level), Kind.money * GameBalance.DangerReward(danger) * GameBalance.FloorReward(GameManager.Floor));
    }

    /// <summary>최대 체력의 ratio 만큼 회복하고, 회복한 양을 돌려준다.</summary>
    public int Recover(float ratio)
    {
        return RecoverAbout(MaxHealth * ratio);
    }

    public int RecoverAbout(float amount)
    {
        int before = Health;
        Health = Mathf.Min(MaxHealth, Health + GameBalance.Vary(amount));
        return Health - before;
    }

    public void Setup(EnemyDataSO data, EnemyKind kind, int level, int danger, int x, int z, float fieldHeight, Setting setting)
    {
        Data = data;
        Kind = kind;
        ApplyLook();
        Level = level;
        Danger = danger;
        _setting = setting;
        _fieldHeight = fieldHeight;
        _fieldScale = transform.localScale;

        Defence = Mathf.RoundToInt(data.Defence(level) * kind.defence);
        Speed = Mathf.Max(1, data.Speed(level) + kind.speed);
        SetDanger(danger);

        GridX = x;
        GridZ = z;
        tempVec = transform.position;
        pPos = PlayerBehave.instance;

        if (enemyView != null) enemyView.SetActive(false);

        // 아무 방향이나 보고 시작한다. 적들이 한꺼번에 움직이지 않게 첫 걸음도 엇갈린다
        int[] directions = { 1, 0, -1, 0, 0, 1, 0, -1 };
        int pick = Random.Range(0, 4);
        _faceX = directions[pick * 2];
        _faceZ = directions[pick * 2 + 1];
        transform.position = FieldPosition();
        transform.rotation = FaceRotation();

        _mind = Mind.Patrol;
        _timer = Random.Range(0.2f, PatrolInterval);
        _straightGoal = Random.Range(2, 6);

        _sight = EnemySight.Create(this, kind.Has(EnemyTrait.Coward) ? _cowardSight : ThemeColor, setting.transform);
    }

    private static readonly int _colorId = Shader.PropertyToID("_Color");
    private static readonly int _mainTexId = Shader.PropertyToID("_MainTex");
    private static readonly Color _cowardSight = new Color(1f, 0.85f, 0.25f, 1f);       // 들켜도 덤비지 않고 도망치는 적

    // 종류의 얼굴과 색, 크기를 몸에 입힌다. 재질 에셋은 건드리지 않는다 (흐헹헹과 뽀스는 프리팹 그대로다)
    private void ApplyLook()
    {
        transform.localScale *= Kind.size;
        Renderer body = GetComponent<Renderer>();
        if (Kind.original || body == null) return;

        MaterialPropertyBlock look = new MaterialPropertyBlock();
        look.SetTexture(_mainTexId, EnemyArt.Face(Kind).texture);
        look.SetColor(_colorId, EnemyArt.Tint(Kind));
        body.SetPropertyBlock(look);
        Actor.BaseBlock = look;
    }

    private void OnDestroy()
    {
        if (_sight != null) Destroy(_sight.gameObject);
    }

    #region 시야, 맞닿음
    public int SightRange
    {
        get { return GameBalance.EnemySightRange(IsBoss) + (Kind.Has(EnemyTrait.WideEye) ? GameBalance.WideEyeSight : 0) - (Kind.Has(EnemyTrait.Sleepy) ? GameBalance.SleepySight : 0); }
    }

    /// <summary>
    /// 그 칸이 시야 안이면 적의 몸에서 떨어진 거리(1부터), 아니면 0.
    /// 바라보는 쪽으로 한 칸 멀어질 때마다 양옆으로 한 칸씩 넓어진다 (양옆 최대 <see cref="GameBalance.EnemySightHalfWidth"/> 칸).
    /// </summary>
    public int SightDistance(int x, int z)
    {
        int relX = x - GridX;
        int relZ = z - GridZ;
        int forward = relX * _faceX + relZ * _faceZ - BodyRadius;
        if (forward < 1 || forward > SightRange) return 0;

        int side = Mathf.Abs(relX * _faceZ - relZ * _faceX);
        int halfWidth = Mathf.Min(forward - 1, GameBalance.EnemySightHalfWidth) + BodyRadius;
        return side <= halfWidth ? forward : 0;
    }

    /// <summary>그 칸이 이 적의 몸과 (옆으로) 맞닿아 있거나 겹치는지.</summary>
    public bool Touches(int x, int z)
    {
        int dx = Mathf.Abs(x - GridX);
        int dz = Mathf.Abs(z - GridZ);
        return Mathf.Max(dx, dz) <= BodyRadius + 1 && Mathf.Min(dx, dz) <= BodyRadius;
    }

    /// <summary>플레이어를 알아채고 덤비려는 상태인지 (발견했거나 쫓는 중). 겁쟁이는 덤비지 않고 등을 보이며 도망치므로 늘 false 다 (붙잡으면 기습이 된다).</summary>
    public bool IsAware
    {
        get { return !Kind.Has(EnemyTrait.Coward) && (_mind == Mind.Alert || _mind == Mind.Chase); }
    }
    #endregion

    #region 필드에서의 행동
    private void Update()
    {
        if (_inBattle || _setting == null || !_canEnemyMove) return;
        if (PauseMenu.IsOpen || _setting.IsTransitioning) return;
        if (PlayerBehave._playerState != PlayerBehave.PlayerState.IDLE) return;

        PlayerBehave player = PlayerBehave.instance;
        if (player == null) return;

        _timer -= Time.deltaTime;
        bool sees = !_setting.InGrace && SightDistance(player.GridX, player.GridZ) > 0;

        switch (_mind)
        {
            case Mind.Patrol:
                if (sees)
                {
                    Notice(player);
                }
                else if (_timer <= 0f)
                {
                    _timer = NextStep(PatrolInterval);
                    PatrolStep();
                }
                break;

            case Mind.Alert:
                if (_timer <= 0f)
                {
                    _mind = Mind.Chase;
                    _chaseLeft = GameBalance.EnemyChaseTime;
                    _stamina = GameBalance.EnemyChaseLimit * (1f - GameManager.GearBonus(GearPower.Slippery));
                    _timer = 0f;
                }
                break;

            case Mind.Chase:
                _chaseLeft -= Time.deltaTime;
                _stamina -= Time.deltaTime;
                if (sees) _chaseLeft = GameBalance.EnemyChaseTime;

                if (_stamina <= 0f) GiveUp(true);
                else if (_chaseLeft <= 0f || Distance(player) > GameBalance.EnemyLoseDistance) GiveUp(false);
                else if (_timer <= 0f)
                {
                    _timer = NextStep(GameBalance.EnemyChaseInterval(IsBoss, Speed));
                    if (Kind.Has(EnemyTrait.Coward)) FleeStep(player);
                    else ChaseStep(player);
                }
                break;

            case Mind.Lost:
                if (sees && !_tired)
                {
                    Notice(player);
                }
                else if (_timer <= 0f)
                {
                    _mind = Mind.Patrol;
                    _timer = PatrolInterval;
                    _sight.HideMark();
                    if (_tired) TurnAway();
                }
                break;
        }

        // 맞닿으면 전투. (전투 직후 등 봐주는 시간에는 적 쪽에서 먼저 걸지 않는다)
        if (!_inBattle && !_setting.InGrace && Touches(player.GridX, player.GridZ)) player.BeginEncounter(this);
    }

    private float PatrolInterval
    {
        get { return GameBalance.EnemyPatrolInterval(IsBoss, Speed) * (Kind.Has(EnemyTrait.Sleepy) ? GameBalance.SleepyWalk : 1f); }
    }

    // 다음 걸음까지의 시간. 이번 프레임에 지나친 만큼을 빼서, 화면이 1초에 몇 장이든 같은 빠르기로 걷는다
    private float NextStep(float interval)
    {
        return interval + Mathf.Clamp(_timer, -Time.deltaTime, 0f);
    }

    /// <summary>전투가 끝난 뒤: 플레이어를 잊고 순찰로 돌아간다. 자리가 바뀌었으면 그곳으로 옮긴다.</summary>
    public void Calm(int x, int z)
    {
        if (_inBattle) return;

        _mind = Mind.Patrol;
        _tired = false;
        _timer = Random.Range(0.3f, PatrolInterval);
        _straight = 0;

        GridX = x;
        GridZ = z;
        transform.DOKill();
        transform.position = FieldPosition();
        transform.rotation = FaceRotation();
        transform.localScale = _fieldScale;

        _sight.SetAlarmed(false);
        _sight.HideMark();
        _sight.Follow();
        _sight.Rebuild();
    }

    private int Distance(PlayerBehave player)
    {
        return Mathf.Max(Mathf.Abs(player.GridX - GridX), Mathf.Abs(player.GridZ - GridZ));
    }

    // 플레이어를 발견했다: 느낌표를 띄우고 잠깐 움찔한 뒤 쫓기 시작한다
    private void Notice(PlayerBehave player)
    {
        _mind = Mind.Alert;
        _timer = GameBalance.EnemyAlertTime * (1f + GameManager.GearBonus(GearPower.Quiet));
        FaceToward(player.GridX, player.GridZ);
        ShowFacing(0.1f);
        _sight.Rebuild();
        _sight.SetAlarmed(true);
        _sight.ShowMark("!", new Color(1f, 0.85f, 0.2f, 1f));

        Hop(0.35f, 0.3f);
        SoundClips.Play(Sfx.Notice);
    }

    // 놓쳤으면 잠깐 두리번거리고, 오래 쫓다가 지쳤으면(tired) 그 자리에서 숨을 고른다
    private void GiveUp(bool tired)
    {
        _mind = Mind.Lost;
        _tired = tired;
        _timer = tired ? GameBalance.EnemyTiredTime : GameBalance.EnemyLostTime;
        _sight.SetAlarmed(false);
        _sight.ShowMark(tired ? "..." : "?", new Color(0.85f, 0.85f, 0.85f, 1f));
    }

    // 다 쉬었다: 뒤로 돌아서서 제 갈 길을 간다 (그대로 보고 있으면 바로 또 쫓는다)
    private void TurnAway()
    {
        _tired = false;
        _faceX = -_faceX;
        _faceZ = -_faceZ;
        _straight = 0;
        ShowFacing(0.18f);
        _sight.Rebuild();
    }

    // 보던 방향으로 한 칸. 막혔거나 충분히 걸었으면 이번에는 방향만 바꾼다 (돌아서는 것이 보이도록)
    private void PatrolStep()
    {
        int nextX = GridX + _faceX;
        int nextZ = GridZ + _faceZ;

        if (_straight >= _straightGoal || !_setting.CanEnemyEnter(this, nextX, nextZ, false))
        {
            TurnSomewhere();
            return;
        }

        _straight++;
        StepTo(nextX, nextZ, GameBalance.EnemyPatrolInterval(IsBoss, Speed) * 0.4f);
    }

    private void TurnSomewhere()
    {
        _straight = 0;
        _straightGoal = Random.Range(2, 6);

        // 왼쪽과 오른쪽 중 갈 수 있는 쪽으로. 둘 다 막혔으면 뒤로 돈다
        int leftX = -_faceZ, leftZ = _faceX;
        bool left = _setting.CanEnemyEnter(this, GridX + leftX, GridZ + leftZ, false);
        bool right = _setting.CanEnemyEnter(this, GridX - leftX, GridZ - leftZ, false);

        if (left && right)
        {
            if (Random.value < 0.5f) left = false;
            else right = false;
        }

        if (left) { _faceX = leftX; _faceZ = leftZ; }
        else if (right) { _faceX = -leftX; _faceZ = -leftZ; }
        else { _faceX = -_faceX; _faceZ = -_faceZ; }

        ShowFacing(0.18f);
        _sight.Rebuild();
    }

    // 플레이어 쪽으로 한 칸. 더 멀리 떨어진 축을 먼저 줄이고, 그쪽이 막혔으면 다른 축으로 간다
    private void ChaseStep(PlayerBehave player)
    {
        int dx = player.GridX - GridX;
        int dz = player.GridZ - GridZ;
        int stepX = dx > 0 ? 1 : (dx < 0 ? -1 : 0);
        int stepZ = dz > 0 ? 1 : (dz < 0 ? -1 : 0);
        bool xFirst = Mathf.Abs(dx) >= Mathf.Abs(dz);

        for (int attempt = 0; attempt < 2; attempt++)
        {
            bool useX = attempt == 0 ? xFirst : !xFirst;
            int sx = useX ? stepX : 0;
            int sz = useX ? 0 : stepZ;
            if (sx == 0 && sz == 0) continue;
            if (!_setting.CanEnemyEnter(this, GridX + sx, GridZ + sz, true)) continue;

            _faceX = sx;
            _faceZ = sz;
            StepTo(GridX + sx, GridZ + sz, GameBalance.EnemyChaseInterval(IsBoss, Speed) * 0.85f);
            return;
        }

        // 갈 수 없는 곳(계단 근처)에 있으면 노려보기만 한다
        FaceToward(player.GridX, player.GridZ);
        ShowFacing(0.1f);
        _sight.Rebuild();
    }

    // 겁쟁이: 플레이어에게서 멀어지는 쪽으로 한 칸. 벽에 막히면 벽을 따라 비켜난다
    private void FleeStep(PlayerBehave player)
    {
        int bestX = 0, bestZ = 0;
        float best = float.MinValue;
        int[] directions = { 1, 0, -1, 0, 0, 1, 0, -1 };
        for (int i = 0; i < directions.Length; i += 2)
        {
            int sx = directions[i], sz = directions[i + 1];
            if (!_setting.CanEnemyEnter(this, GridX + sx, GridZ + sz, true)) continue;

            float score = Mathf.Abs(GridX + sx - player.GridX) + Mathf.Abs(GridZ + sz - player.GridZ) + Random.value * 0.5f;
            if (sx == _faceX && sz == _faceZ) score += 0.4f;       // 되도록 가던 쪽으로
            if (score <= best) continue;
            best = score;
            bestX = sx;
            bestZ = sz;
        }
        if (bestX == 0 && bestZ == 0) return;       // 막다른 곳

        _faceX = bestX;
        _faceZ = bestZ;
        StepTo(GridX + bestX, GridZ + bestZ, GameBalance.EnemyChaseInterval(IsBoss, Speed) * 0.85f);
    }

    private void StepTo(int x, int z, float duration)
    {
        GridX = x;
        GridZ = z;

        transform.DOKill();
        transform.localScale = _fieldScale;
        transform.DOJump(FieldPosition(), IsBoss ? 0.12f : 0.18f, 1, duration).SetEase(Ease.OutQuad).SetLink(gameObject);
        transform.DORotateQuaternion(FaceRotation(), Mathf.Min(0.12f, duration)).SetLink(gameObject);
        transform.DOPunchScale(new Vector3(-0.1f, 0.06f, -0.1f), duration + 0.06f, 5, 0.5f).SetLink(gameObject);

        _sight.Follow();
        _sight.Rebuild();
    }

    private void FaceToward(int x, int z)
    {
        int dx = x - GridX;
        int dz = z - GridZ;
        if (dx == 0 && dz == 0) return;

        if (Mathf.Abs(dx) >= Mathf.Abs(dz)) { _faceX = dx > 0 ? 1 : -1; _faceZ = 0; }
        else { _faceX = 0; _faceZ = dz > 0 ? 1 : -1; }
    }

    private void ShowFacing(float duration)
    {
        transform.DOKill();
        transform.position = FieldPosition();
        transform.localScale = _fieldScale;
        transform.DORotateQuaternion(FaceRotation(), duration).SetLink(gameObject);
    }

    private void Hop(float height, float duration)
    {
        transform.DOJump(FieldPosition(), height, 1, duration).SetLink(gameObject);
    }

    private Quaternion FaceRotation()
    {
        return Quaternion.LookRotation(new Vector3(_faceX, 0f, _faceZ));
    }

    private Vector3 FieldPosition()
    {
        return new Vector3(GridX, _fieldHeight, GridZ);
    }
    #endregion

    #region 전투
    /// <summary>플레이어와 맞닿은 순간: 멈춰 서서 플레이어를 돌아본다.</summary>
    public void OnEncounter(PlayerBehave player, bool caughtPlayer)
    {
        _inBattle = true;

        FaceToward(player.GridX, player.GridZ);
        ShowFacing(0.1f);
        _sight.gameObject.SetActive(false);
        _sight.HideMark();

        // 들킨 쪽이 놀란다: 적이 잡았으면 으스대듯 크게, 기습당했으면 화들짝
        Hop(caughtPlayer ? 0.25f : 0.6f, caughtPlayer ? 0.25f : 0.35f);
    }

    /// <summary>전투 자리에 선다. position 은 서 있을 곳, opponent 는 마주 볼 상대의 자리.</summary>
    public void EnterBattle(Vector3 position, Vector3 opponent)
    {
        _inBattle = true;
        if (_sight != null) _sight.gameObject.SetActive(false);

        Vector3 look = opponent - position;
        look.y = 0f;
        Quaternion rotation = Quaternion.LookRotation(look) * Quaternion.Euler(BattleTilt, 0f, 0f);

        transform.DOKill();
        transform.localScale = _fieldScale;
        Actor.Begin(position, rotation);
    }

    /// <summary>전투에서의 몸짓.</summary>
    public BattleActor Actor
    {
        get
        {
            if (_actor == null) _actor = BattleActor.Get(gameObject);
            return _actor;
        }
    }

    /// <summary>다른 적이 싸우는 동안 시야 표시를 숨긴다 / 다시 보여 준다.</summary>
    public void ShowSight(bool show)
    {
        if (_sight == null || _inBattle) return;
        _sight.gameObject.SetActive(show);
        if (!show) _sight.HideMark();
    }

    /// <summary>다른 적이 싸우는 동안 몸을 감춘다 / 다시 보여 준다. 자리와 상태는 그대로다.</summary>
    public void ShowBody(bool show)
    {
        if (show)
        {
            for (int i = 0; i < _hiddenBodies.Count; i++)
            {
                if (_hiddenBodies[i] != null) _hiddenBodies[i].enabled = true;
            }
            _hiddenBodies.Clear();
            return;
        }

        foreach (Renderer body in GetComponentsInChildren<Renderer>(true))
        {
            if (!body.enabled) continue;        // 원래 꺼져 있던 것은 나중에 켜지 않는다
            body.enabled = false;
            _hiddenBodies.Add(body);
        }
    }
    #endregion
}
