using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;

/// <summary>
/// 전투 카메라. 플레이어와 적이 선 자리를 기준으로 여러 각도(Shot)를 계산해 두고, 장면에 따라 바꿔 가며 비춘다.
///   - 전투가 시작되면 적을 비춘 뒤 어깨 너머로 물러난다. 보스는 적 → 나 → 옆에서 대치 → 어깨 너머 순으로 소개한다 (PlayIntro)
///   - 내 차례를 기다리는 동안에는 어깨 너머 / 옆 / 위에서 본 모습을 천천히 오간다 (SetIdle)
///   - 공격할 때는 때리는 쪽을 가까이 잡는다 (Cut, Blend)
/// 위치·바라보는 곳·시야각을 값으로 들고 있다가 LateUpdate 에서 한 번에 적용하므로, 흔들림이나 느린 움직임을 겹쳐도 어긋나지 않는다.
/// </summary>
public class BattleCamera : MonoBehaviour
{
    public enum Shot
    {
        /// <summary>내 어깨 너머로 적을 본다. 기본 화면.</summary>
        Wide,
        /// <summary>위에서 둘을 내려다본다.</summary>
        High,
        /// <summary>옆에서 낮게, 둘이 마주 선 모습.</summary>
        Side,
        /// <summary>적을 가까이.</summary>
        EnemyFocus,
        /// <summary>나를 가까이 (적 쪽에서 본다).</summary>
        PlayerFocus,
        /// <summary>적이 공격해 올 때: 내 뒤에서 가까이.</summary>
        Clash
    }

    private struct Pose
    {
        public Vector3 position;
        public Vector3 look;
        public float fov;
    }

    private Camera subCam = null;
    public GameObject target = null;
    public Image hitSprite = null;

    public PlayerBehave _playerBehave;

    [Tooltip("전투 화면의 배경 하늘 (Assets/Mat/SkyBox). 비어 있으면 어두운 단색으로 채운다")]
    public Material battleSkybox;

    private Material _skyMaterial;
    private float _skySpin;
    private float _skyAngle;
    private BattleStage _stage;         // 먼 곳을 검게 지우는 어둠

    private static readonly int _exposureId = Shader.PropertyToID("_Exposure");
    private static readonly int _tintId = Shader.PropertyToID("_Tint");
    private static readonly int _rotationId = Shader.PropertyToID("_Rotation");

    #region 자리와 지금의 화면
    private Vector3 _player;        // 플레이어 판의 가운데
    private Vector3 _enemy;         // 적 판의 가운데
    private float _enemySize = 1f;

    private Pose _pose;             // 지금 화면 (흔들림을 뺀 값)
    private Pose _from;
    private Pose _to;
    private float _blend = 1f;
    private Tween _blendTween;
    private Sequence _intro;

    private float _shakeStrength;
    private float _shakeTime;
    private float _shakeLeft;
    private float _punch;           // 시야각을 순간 좁혔다 되돌리는 값

    private BattleActor _follow;    // 이 몸짓(점프 등)을 따라간다
    private float _followWeight;

    // 전투 화면은 위(적의 체력)와 아래(대사·스킬 창)가 UI 로 덮인다. 남은 부분(무대)의 가운데가 화면의 어디인지 (0~1, 아래에서 위로)
    private const float StageCenterX = 0.5f;
    private const float StageCenterY = 0.56f;

    // 둘을 함께 보는 각도는 정해 둔 자리에서 이만큼 더 물러난다 (바라보는 곳과 방향은 그대로). 캐릭터가 작게, 맵이 넓게 보인다.
    // 한쪽을 가까이 보는 각도(EnemyFocus, PlayerFocus)에는 쓰지 않는다: 물러나면 상대가 카메라 앞을 가린다
    private const float WideDistance = 2.5f;

    // 보는 쪽이 이보다 많이(도) 돌아가는 이동은 미끄러지지 않고 바로 바꾼다 (Blend)
    private const float TurnLimit = 120f;

    private bool _idle;
    private float _idleTimer;
    private int _idleIndex;
    private static readonly Shot[] _idleShots = { Shot.Wide, Shot.Side, Shot.Wide, Shot.High };
    private const float IdleInterval = 5.5f;
    #endregion

    private void Awake()
    {
        subCam = GetComponent<Camera>();
        subCam.depth = 20;

        // 화면을 덮는 빨간 번쩍임은 전투 버튼보다 위의 캔버스에 있다. 번쩍이는 동안 버튼의 클릭을 막지 않게 한다
        if (hitSprite != null) hitSprite.raycastTarget = false;

        if (battleSkybox != null)
        {
            // 이 카메라에만 하늘을 씌운다 (필드 화면과 조명 설정은 그대로)
            _skyMaterial = new Material(battleSkybox);
            Skybox sky = gameObject.GetComponent<Skybox>();
            if (sky == null) sky = gameObject.AddComponent<Skybox>();
            sky.material = _skyMaterial;
            subCam.clearFlags = CameraClearFlags.Skybox;
        }
        else
        {
            subCam.clearFlags = CameraClearFlags.SolidColor;
        }
        SetBackdrop(false);
        _stage = BattleStage.Create();

        // 필드의 빛은 위에서 곧장 내려와서, 서로 마주 보고 선 판의 얼굴에는 거의 닿지 않는다.
        // 전투 카메라가 보는 쪽으로 비추는 빛을 하나 더 둔다 (카메라가 꺼지면 같이 꺼진다)
        GameObject lamp = new GameObject("BattleLight");
        lamp.transform.SetParent(transform, false);
        lamp.transform.localRotation = Quaternion.Euler(6f, -10f, 0f);
        Light light = lamp.AddComponent<Light>();
        light.type = LightType.Directional;
        light.color = Color.white;
        light.intensity = 1.8f;
        light.shadows = LightShadows.None;
    }

    private void OnDestroy()
    {
        if (_skyMaterial != null) Destroy(_skyMaterial);
        if (_stage != null) Destroy(_stage.gameObject);
    }

    private void OnDisable()
    {
        KillMoves();
        _idle = false;
        _follow = null;
        _shakeLeft = 0f;
        _punch = 0f;
        if (hitSprite != null) hitSprite.gameObject.SetActive(false);
        if (_stage != null) _stage.Hide();
    }

    private void Update()
    {
        if (_skyMaterial != null)
        {
            _skyAngle = Mathf.Repeat(_skyAngle + _skySpin * Time.deltaTime, 360f);
            _skyMaterial.SetFloat(_rotationId, _skyAngle);
        }

        if (_idle)
        {
            // 기다리는 동안 각도를 천천히 바꾼다
            _idleTimer -= Time.deltaTime;
            if (_idleTimer <= 0f)
            {
                _idleTimer = IdleInterval;
                _idleIndex = (_idleIndex + 1) % _idleShots.Length;
                Blend(_idleShots[_idleIndex], 1.5f, Ease.InOutSine);
            }
        }
    }

    private void LateUpdate()
    {
        if (_blend < 1f)
        {
            _pose.position = Vector3.LerpUnclamped(_from.position, _to.position, _blend);
            _pose.look = Vector3.LerpUnclamped(_from.look, _to.look, _blend);
            _pose.fov = Mathf.LerpUnclamped(_from.fov, _to.fov, _blend);
        }
        else
        {
            _pose = _to;
        }

        Vector3 shake = Vector3.zero;
        if (_shakeLeft > 0f)
        {
            _shakeLeft -= Time.unscaledDeltaTime;
            shake = Random.insideUnitSphere * (_shakeStrength * Mathf.Clamp01(_shakeLeft / _shakeTime));
        }

        Place(shake);
    }

    // 지금의 값(_pose)대로 카메라를 놓는다
    private void Place(Vector3 shake)
    {
        // 가만히 있어도 아주 조금씩 떠다닌다
        float time = Time.time;
        Vector3 drift = new Vector3(Mathf.Sin(time * 0.53f), Mathf.Sin(time * 0.71f + 1.3f), Mathf.Sin(time * 0.43f + 2.1f)) * 0.05f;

        // 뛰어오른 캐릭터를 따라간다
        Vector3 follow = _follow != null ? _follow.Offset * _followWeight : Vector3.zero;

        Vector3 position = _pose.position + drift + shake + follow * 0.5f;
        Vector3 forward = _pose.look + follow + shake * 0.5f - position;
        if (forward.sqrMagnitude < 0.0001f) forward = Vector3.forward;

        float fov = _pose.fov - _punch;

        // 바라보는 곳이 화면 한가운데가 아니라 무대(UI 에 가리지 않는 부분)의 가운데에 오도록 카메라를 돌린다
        if (subCam == null) subCam = GetComponent<Camera>();
        float halfHeight = Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad);
        float halfWidth = halfHeight * subCam.aspect;
        float yaw = -Mathf.Atan((StageCenterX * 2f - 1f) * halfWidth) * Mathf.Rad2Deg;
        float pitch = Mathf.Atan((StageCenterY * 2f - 1f) * halfHeight) * Mathf.Rad2Deg;

        transform.position = position;
        // (좌우는 세로축으로 돌려야 지평선이 기울지 않는다)
        transform.rotation = Quaternion.AngleAxis(yaw, Vector3.up) * Quaternion.LookRotation(forward, Vector3.up) * Quaternion.Euler(pitch, 0f, 0f);
        subCam.fieldOfView = fov;
        if (_stage != null) _stage.Aim(transform.forward);
    }

    /// <summary>전투 배경의 분위기를 정한다. 보스전은 더 붉고 밝게, 하늘이 더 빨리 돈다.</summary>
    public void SetBackdrop(bool boss)
    {
        if (subCam == null) subCam = GetComponent<Camera>();
        subCam.backgroundColor = boss ? new Color(0.13f, 0.015f, 0.025f, 1f) : new Color(0.03f, 0.028f, 0.045f, 1f);
        if (_skyMaterial == null) return;

        _skyMaterial.SetFloat(_exposureId, boss ? 0.95f : 0.5f);
        _skyMaterial.SetColor(_tintId, boss ? new Color(0.62f, 0.3f, 0.3f, 1f) : new Color(0.42f, 0.4f, 0.5f, 1f));
        _skySpin = boss ? 2.4f : 0.8f;
    }

    #region 각도
    /// <summary>전투가 시작됐다: 먼 곳이 검게 사라지고 둘의 둘레만 남는다. 카메라를 켠 뒤에 부른다 (카메라가 꺼지면 함께 사라진다).</summary>
    public void DimFar(bool boss)
    {
        _stage.Show(_player, _enemy, boss, BattleEffect.CoveredTime * 0.8f);      // 화면을 덮은 띠가 걷힐 때부터
        _stage.Aim(transform.forward);
    }

    /// <summary>이번 전투의 자리. 카메라를 켜기 전에 부른다.</summary>
    public void Setup(Vector3 player, Vector3 enemy, bool boss)
    {
        _player = player;
        _enemy = enemy;
        _enemySize = boss ? 3f : 1f;

        KillMoves();
        _idle = false;
        _follow = null;
        _shakeLeft = 0f;
        _punch = 0f;
        _to = Compute(Shot.EnemyFocus);
        _pose = _to;
        _blend = 1f;
    }

    private Pose Compute(Shot shot)
    {
        Vector3 axis = _enemy - _player;        // 나 → 적
        axis.y = 0f;
        float distance = axis.magnitude;
        axis = distance > 0.01f ? axis / distance : Vector3.forward;
        Vector3 side = Vector3.Cross(Vector3.up, axis);   // 내가 적을 볼 때의 오른쪽
        Vector3 up = Vector3.up;
        Vector3 middle = (_player + _enemy) * 0.5f;

        // 보스전은 둘 사이가 멀고 보스가 커서 카메라도 그만큼 물러난다
        float wide = Mathf.Lerp(1f, distance / 2.2f, 0.65f);
        float big = Mathf.InverseLerp(1f, 3f, _enemySize);      // 0: 일반 적, 1: 보스

        // _player, _enemy 는 판의 가운데다. 화면에 보이는 무대는 세로로 화면의 60% 쯤이라 시야각을 넉넉히 잡는다
        Pose pose = new Pose();
        switch (shot)
        {
            case Shot.Wide:
                pose.position = _player - axis * (2.35f * wide) + side * (1.55f * wide) + up * (1.35f * wide);
                pose.look = middle + axis * (0.08f * distance) + up * (0.1f * _enemySize);
                pose.fov = 58f;
                break;

            case Shot.High:
                // 바로 위에서 보면 서 있는 판이 선으로만 보인다. 내 뒤쪽 높은 곳에서 비스듬히 내려다본다
                pose.position = _player - axis * (2.1f * wide) - side * (1.1f * wide) + up * (3.3f * wide);
                pose.look = middle + up * (0.05f * _enemySize);
                pose.fov = 56f;
                break;

            case Shot.Side:
                // 완전히 옆에서 보면 서로를 향해 선 판이 선으로만 보인다. 그래서 내 뒤쪽으로 비껴서 본다
                pose.position = middle - side * Mathf.Lerp(3.4f, 6.8f, big) - axis * Mathf.Lerp(2.3f, 1.0f * wide, big) + up * (0.9f * wide);
                pose.look = middle + up * (0.1f * _enemySize);
                pose.fov = 56f;
                break;

            case Shot.EnemyFocus:
                // 나와 적 사이에서 옆으로 비켜서 본다 (더 물러나면 내가 화면 앞을 가린다)
                pose.position = _enemy - axis * Mathf.Lerp(1.7f, 0.85f * distance, big) + side * Mathf.Lerp(2.5f, 4.6f, big) + up * Mathf.Lerp(0.8f, 1.9f, big);
                pose.look = _enemy + up * (0.05f * _enemySize);
                pose.fov = 56f;
                break;

            case Shot.PlayerFocus:
                // 적 쪽에서 내 얼굴을 본다
                pose.position = _player + axis * 1.7f - side * 2.3f + up * 0.8f;
                pose.look = _player + up * 0.15f;
                pose.fov = 56f;
                break;

            default:    // Clash
                pose.position = _player - axis * (2.3f * wide) - side * (1.5f * wide) + up * (1.15f * wide);
                pose.look = middle + axis * (0.05f * distance) + up * (0.08f * _enemySize);
                pose.fov = 62f;
                break;
        }

        bool focus = shot == Shot.EnemyFocus || shot == Shot.PlayerFocus;
        if (!focus) pose.position = pose.look + (pose.position - pose.look) * WideDistance;
        return pose;
    }

    /// <summary>카메라의 자리. 옮겨 가는 중이면 도착할 자리다. 이펙트가 몸의 앞·뒤를 정할 때 쓴다.</summary>
    public Vector3 ViewPoint
    {
        get { return _to.position; }
    }

    /// <summary>그 자리에서 볼 때의 화면 오른쪽.</summary>
    public Vector3 ViewRight
    {
        get
        {
            Vector3 right = Vector3.Cross(Vector3.up, _to.look - _to.position);
            return right.sqrMagnitude > 0.0001f ? right.normalized : Vector3.right;
        }
    }

    /// <summary>그 캐릭터의 몸짓(점프 등)을 카메라가 따라간다. null 이면 그만둔다. weight: 얼마나 따라갈지 (0~1).</summary>
    public void Follow(BattleActor actor, float weight = 0.7f)
    {
        _follow = actor;
        _followWeight = weight;
    }

    /// <summary>
    /// 그 각도로 바로 바꾼다. LateUpdate 를 기다리지 않고 그 자리에서 카메라를 옮긴다.
    /// (바로 뒤에 만드는 이펙트와 글자가 새 카메라를 기준으로 크기와 자리를 정하게)
    /// </summary>
    public void Cut(Shot shot)
    {
        KillBlend();
        _to = Compute(shot);
        _pose = _to;
        _blend = 1f;
        Place(Vector3.zero);
    }

    /// <summary>그 각도로 부드럽게 옮겨 간다. 가는 길에 캐릭터를 뚫고 지나가거나 거의 반대쪽으로 돌아서야 하면 바로 바꾼다.</summary>
    public void Blend(Shot shot, float duration, Ease ease = Ease.InOutQuad)
    {
        KillBlend();
        _from = _pose;
        _to = Compute(shot);

        // 내 뒤에서 내 앞으로 가는 것처럼 캐릭터를 사이에 두고 옮기면, 한두 프레임 동안 화면이 그 캐릭터로 꽉 찬다.
        // 쓰러진 적을 보다가 나를 볼 때처럼 반대쪽으로 돌아서면, 가는 길에 바닥을 내려다보며 화면이 휙 돈다
        if (PassesNear(_from.position, _to.position, _player, 1f) || PassesNear(_from.position, _to.position, _enemy, _enemySize)
            || TurnsAround(_from, _to))
        {
            _pose = _to;
            _blend = 1f;
            Place(Vector3.zero);
            return;
        }

        _blend = 0f;
        _blendTween = DOTween.To(() => _blend, value => _blend = value, 1f, duration).SetEase(ease).SetLink(gameObject);
    }

    /// <summary>from 에서 to 로 곧장 갈 때 point 의 radius 안쪽을 지나가는지.</summary>
    private static bool PassesNear(Vector3 from, Vector3 to, Vector3 point, float radius)
    {
        Vector3 path = to - from;
        float length = path.sqrMagnitude;
        if (length < 0.0001f) return false;

        float t = Mathf.Clamp01(Vector3.Dot(point - from, path) / length);
        return (from + path * t - point).sqrMagnitude < radius * radius;
    }

    /// <summary>두 화면이 보는 쪽(높낮이는 빼고)이 거의 반대인지.</summary>
    private static bool TurnsAround(Pose from, Pose to)
    {
        Vector3 before = from.look - from.position;
        Vector3 after = to.look - to.position;
        before.y = 0f;
        after.y = 0f;
        return Vector3.Angle(before, after) > TurnLimit;
    }

    /// <summary>지금 각도에서 바라보는 곳으로 천천히 다가간다 (amount 0~1: 남은 거리의 비율).</summary>
    public void PushIn(float amount, float duration)
    {
        KillBlend();
        _from = _pose;
        _to = _pose;
        _to.position = Vector3.Lerp(_pose.position, _pose.look, amount);
        _blend = 0f;
        _blendTween = DOTween.To(() => _blend, value => _blend = value, 1f, duration).SetEase(Ease.OutQuad).SetLink(gameObject);
    }

    /// <summary>
    /// 전투 시작 소개. 보통 적은 적 → 어깨 너머로 짧게, 보스는 적 → 나 → 옆에서 대치 → 어깨 너머. delay 동안은 적을 비춘 채 기다린다 (화면을 덮은 띠가 걷힐 때까지).
    /// 돌려주는 값은 소개 전체의 길이(초).
    /// </summary>
    public float PlayIntro(float delay, bool boss)
    {
        const float EnemyTime = 0.4f, PlayerTime = 0.4f, SideTime = 0.45f, SettleTime = 0.35f;

        KillMoves();
        Cut(Shot.EnemyFocus);

        _intro = DOTween.Sequence().SetLink(gameObject);
        _intro.AppendCallback(() => PushIn(0.12f, delay + EnemyTime));
        _intro.AppendInterval(delay + EnemyTime);
        if (!boss)
        {
            _intro.AppendCallback(() => Blend(Shot.Wide, SettleTime, Ease.OutCubic));
            _intro.AppendInterval(SettleTime);
            return delay + EnemyTime + SettleTime;
        }

        _intro.AppendCallback(() => { Cut(Shot.PlayerFocus); PushIn(0.12f, PlayerTime); });
        _intro.AppendInterval(PlayerTime);
        _intro.AppendCallback(() => { Cut(Shot.Side); PushIn(0.06f, SideTime); });
        _intro.AppendInterval(SideTime);
        _intro.AppendCallback(() => Blend(Shot.Wide, SettleTime, Ease.OutCubic));
        _intro.AppendInterval(SettleTime);

        return delay + EnemyTime + PlayerTime + SideTime + SettleTime;
    }

    /// <summary>소개를 끝내고 바로 기본 화면으로.</summary>
    public void SkipIntro()
    {
        if (_intro != null && _intro.IsActive()) _intro.Kill();
        _intro = null;
        Cut(Shot.Wide);
    }

    /// <summary>true: 기다리는 동안 각도를 천천히 바꿔 가며 보여 준다.</summary>
    public void SetIdle(bool idle)
    {
        if (idle && !_idle)
        {
            _idleTimer = IdleInterval;
            _idleIndex = 0;
        }
        _idle = idle;
    }

    private void KillBlend()
    {
        if (_blendTween != null && _blendTween.IsActive()) _blendTween.Kill();
        _blendTween = null;
    }

    private void KillMoves()
    {
        KillBlend();
        if (_intro != null && _intro.IsActive()) _intro.Kill();
        _intro = null;
    }
    #endregion

    #region 충격
    public void Shake(float strength, float duration)
    {
        if (duration <= 0f) return;
        _shakeStrength = strength;
        _shakeTime = duration;
        _shakeLeft = duration;
    }

    /// <summary>시야각을 순간 좁혔다가 되돌린다 (화면이 쿵 하고 당겨지는 느낌).</summary>
    public void Punch(float degrees, float duration)
    {
        _punch = degrees;
        DOTween.To(() => _punch, value => _punch = value, 0f, duration).SetEase(Ease.OutQuad).SetLink(gameObject);
    }

    private readonly TaskSlot _hitFade = new TaskSlot();

    /// <summary>맞았을 때 화면이 붉게 번쩍인다.</summary>
    public void HitFlash()
    {
        if (hitSprite == null || !isActiveAndEnabled) return;

        CancellationToken stop = _hitFade.Begin(this);
        Color color = hitSprite.color;
        color.a = 0f;
        hitSprite.color = color;
        hitSprite.gameObject.SetActive(true);
        FadeHitImage(stop).Forget();
    }

    private async UniTaskVoid FadeHitImage(CancellationToken stop)
    {
        Color c = hitSprite.color;
        float wait = 0f;

        while (c.a <= 1)
        {
            c.a += 0.1f;
            hitSprite.color = c;
            wait += Pace.TwoFrames;
            while (wait > Pace.Epsilon) { await Waits.Frame(stop); wait -= Time.deltaTime; }
        }

        while (c.a >= 0)
        {
            c.a -= 0.1f;
            hitSprite.color = c;
            wait += Pace.TwoFrames;
            while (wait > Pace.Epsilon) { await Waits.Frame(stop); wait -= Time.deltaTime; }
        }

        hitSprite.gameObject.SetActive(false);
        _hitFade.End(stop);
    }
    #endregion
}
