using DG.Tweening;
using UnityEngine;

/// <summary>
/// 전투 화면에서의 몸짓. 플레이어와 적에게 실행 중에 붙는다.
/// "전투 자세"(위치·기울기)를 기준으로 두고, 그 위에 숨쉬기·점프·찌르기·밀려남·떨림을 더해서 매 프레임 자리를 정한다.
/// 애니메이션 클립을 쓰지 않으므로 어느 칸에서 싸우든, 어떤 순서로 겹치든 끝나면 정확히 기준 자세로 돌아온다.
///
/// 캐릭터는 납작한 판이다. 전투에서는 판을 세워 두므로 판의 z축이 "키", x축이 "너비"가 된다.
/// </summary>
public class BattleActor : MonoBehaviour
{
    private static readonly int _emissionId = Shader.PropertyToID("_EmissionColor");

    private bool _active;
    private Vector3 _basePosition;
    private Quaternion _baseRotation;
    private Vector3 _fieldScale;

    #region 기준 자세에 더하는 값 (트윈이 움직인다)
    private Vector3 _offset;            // 월드 기준 이동
    private float _stretch;             // 0이 보통. +면 키가 커지고 홀쭉해진다, -면 납작해진다
    private float _spin;                // 판의 면을 축으로 도는 각도
    private float _lean;                // 상대 쪽으로(+) 뒤로(-) 기우는 각도
    private float _grow = 1f;           // 전체 크기
    private float _shakeStrength;
    private float _shakeTime;
    private float _shakeLeft;
    private float _idleSeed;
    #endregion

    private Renderer _renderer;
    private MaterialPropertyBlock _block;

    /// <summary>늘 입혀 두는 값 (캐릭터의 색과 얼굴). 번쩍임이 끝나면 이 값으로 돌아간다. null 이면 재질 그대로.</summary>
    [System.NonSerialized] public MaterialPropertyBlock BaseBlock;
    private Color _flashColor;
    private float _flashTime;
    private float _flashLeft;

    public static BattleActor Get(GameObject go)
    {
        BattleActor actor = go.GetComponent<BattleActor>();
        if (actor == null) actor = go.AddComponent<BattleActor>();
        return actor;
    }

    private void Awake()
    {
        _renderer = GetComponent<Renderer>();
        _block = new MaterialPropertyBlock();
        _fieldScale = transform.localScale;
        _idleSeed = Random.Range(0f, 10f);
    }

    /// <summary>전투가 벌어지는 동안의 기준 위치.</summary>
    /// <summary>제자리에서 지금 얼마나 움직여 있는지 (점프, 돌진). 카메라가 따라갈 때 쓴다.</summary>
    public Vector3 Offset
    {
        get { return _offset; }
    }

    public Vector3 BasePosition
    {
        get { return _basePosition; }
    }

    public bool Active
    {
        get { return _active; }
    }

    #region 시작과 끝
    /// <summary>전투 자세로 선다.</summary>
    public void Begin(Vector3 position, Quaternion rotation)
    {
        KillMotion();
        transform.DOKill();
        _fieldScale = transform.localScale;
        _basePosition = position;
        _baseRotation = rotation;
        _active = true;
        ResetMotion();
        Apply();
    }

    /// <summary>전투 자세를 푼다. 크기만 되돌리고, 위치와 방향은 부른 쪽이 다시 정한다.</summary>
    public void End()
    {
        if (!_active) return;

        KillMotion();
        _active = false;
        ResetMotion();
        transform.localScale = _fieldScale;
        ClearFlash();
    }

    private void OnDisable()
    {
        ClearFlash();
    }

    private void ResetMotion()
    {
        _offset = Vector3.zero;
        _stretch = 0f;
        _spin = 0f;
        _lean = 0f;
        _grow = 1f;
        _shakeLeft = 0f;
    }

    private void KillMotion()
    {
        DOTween.Kill(this);
    }
    #endregion

    private void LateUpdate()
    {
        if (_flashLeft > 0f)
        {
            _flashLeft -= Time.deltaTime;
            if (_flashLeft <= 0f) ClearFlash();
            else ApplyFlash(_flashLeft / _flashTime);
        }

        if (_active) Apply();
    }

    private void Apply()
    {
        // 가만히 있을 때의 숨쉬기: 살짝 오르내리고 좌우로 흔들린다
        float time = Time.time + _idleSeed;
        Vector3 idle = new Vector3(0f, Mathf.Sin(time * 2.1f) * 0.035f, 0f);
        float sway = Mathf.Sin(time * 1.3f) * 1.6f;

        Vector3 shake = Vector3.zero;
        if (_shakeLeft > 0f)
        {
            _shakeLeft -= Time.deltaTime;
            shake = Random.insideUnitSphere * (_shakeStrength * Mathf.Clamp01(_shakeLeft / _shakeTime));
        }

        transform.position = _basePosition + _offset + idle + shake;
        transform.rotation = _baseRotation * Quaternion.Euler(_lean, _spin + sway, 0f);
        transform.localScale = new Vector3(
            _fieldScale.x * _grow * (1f - _stretch * 0.55f),
            _fieldScale.y * _grow,
            _fieldScale.z * _grow * (1f + _stretch));
    }

    #region 동작
    /// <summary>
    /// 제자리에서 움츠렸다가 뛰어올라 한 바퀴 돌고 내려찍는다. 땅에 닿는 순간 onLand 가 불린다.
    /// 돌려주는 값은 시작부터 땅에 닿을 때까지의 시간.
    /// </summary>
    public float JumpSlam(float height, System.Action onLand)
    {
        const float Crouch = 0.09f, Rise = 0.17f, Hang = 0.05f, Fall = 0.08f;

        KillMotion();
        ResetMotion();

        Sequence sequence = DOTween.Sequence().SetTarget(this).SetLink(gameObject);
        // 움츠리기
        sequence.Append(TweenStretch(-0.38f, Crouch).SetEase(Ease.OutQuad));
        // 뛰어오르며 길어지고 한 바퀴 돈다
        sequence.Append(TweenOffset(Vector3.up * height, Rise).SetEase(Ease.OutQuad));
        sequence.Join(TweenStretch(0.42f, Rise * 0.6f).SetEase(Ease.OutQuad));
        sequence.Join(DOTween.To(() => _spin, v => _spin = v, 360f, Rise).SetEase(Ease.OutCubic));
        sequence.AppendInterval(Hang);
        // 내려찍기
        sequence.Append(TweenOffset(Vector3.zero, Fall).SetEase(Ease.InQuad));
        sequence.AppendCallback(() =>
        {
            _spin = 0f;
            _stretch = -0.55f;
            if (onLand != null) onLand();
        });
        // 납작해졌다가 튕기며 돌아온다
        sequence.Append(TweenStretch(0f, 0.45f).SetEase(Ease.OutElastic, 1.2f, 0.35f));

        return Crouch + Rise + Hang + Fall;
    }

    /// <summary>작게 두 번 깡충 뛴다. (회복)</summary>
    public void HopTwice(float height)
    {
        KillMotion();
        ResetMotion();

        Sequence sequence = DOTween.Sequence().SetTarget(this).SetLink(gameObject);
        for (int i = 0; i < 2; i++)
        {
            sequence.Append(TweenOffset(Vector3.up * height, 0.16f).SetEase(Ease.OutQuad));
            sequence.Join(TweenStretch(0.22f, 0.16f));
            sequence.Append(TweenOffset(Vector3.zero, 0.14f).SetEase(Ease.InQuad));
            sequence.Join(TweenStretch(-0.2f, 0.14f));
        }
        sequence.Append(TweenStretch(0f, 0.3f).SetEase(Ease.OutElastic, 1.1f, 0.4f));
    }

    /// <summary>공격 준비: direction 반대쪽으로 물러나며 몸을 부풀리고 떤다. duration 동안 이어진다.</summary>
    public void Windup(Vector3 direction, float distance, float duration)
    {
        KillMotion();
        ResetMotion();

        Sequence sequence = DOTween.Sequence().SetTarget(this).SetLink(gameObject);
        sequence.Append(TweenOffset(-Flat(direction) * distance, duration).SetEase(Ease.OutCubic));
        sequence.Join(TweenStretch(-0.22f, duration).SetEase(Ease.OutCubic));
        sequence.Join(DOTween.To(() => _grow, v => _grow = v, 1.14f, duration).SetEase(Ease.OutCubic));
        sequence.Join(DOTween.To(() => _lean, v => _lean = v, -14f, duration).SetEase(Ease.OutCubic));
        Shake(0.035f, duration);
    }

    /// <summary>direction 쪽으로 distance 만큼 튀어 나갔다가 돌아온다. 돌려주는 값은 닿을 때까지의 시간.</summary>
    public float Strike(Vector3 direction, float distance, float strikeTime, float returnTime, System.Action onHit = null)
    {
        KillMotion();
        _shakeLeft = 0f;

        Sequence sequence = DOTween.Sequence().SetTarget(this).SetLink(gameObject);
        sequence.Append(TweenOffset(Flat(direction) * distance, strikeTime).SetEase(Ease.InQuad));
        sequence.Join(TweenStretch(0.3f, strikeTime));
        sequence.Join(DOTween.To(() => _lean, v => _lean = v, 18f, strikeTime));
        sequence.Join(DOTween.To(() => _grow, v => _grow = v, 1f, strikeTime));
        if (onHit != null) sequence.AppendCallback(() => onHit());
        sequence.AppendInterval(0.08f);
        sequence.Append(TweenOffset(Vector3.zero, returnTime).SetEase(Ease.OutQuad));
        sequence.Join(TweenStretch(0f, returnTime).SetEase(Ease.OutBack));
        sequence.Join(DOTween.To(() => _lean, v => _lean = v, 0f, returnTime));

        return strikeTime;
    }

    /// <summary>맞아서 direction 쪽으로 밀렸다가 돌아온다.</summary>
    public void Recoil(Vector3 direction, float distance, float returnTime = 0.35f)
    {
        KillMotion();
        _spin = 0f;

        Sequence sequence = DOTween.Sequence().SetTarget(this).SetLink(gameObject);
        sequence.Append(TweenOffset(Flat(direction) * distance, 0.07f).SetEase(Ease.OutQuad));
        sequence.Join(TweenStretch(-0.3f, 0.07f));
        sequence.Join(DOTween.To(() => _lean, v => _lean = v, -16f, 0.07f));
        sequence.Join(DOTween.To(() => _grow, v => _grow = v, 1f, 0.07f));
        sequence.Append(TweenOffset(Vector3.zero, returnTime).SetEase(Ease.OutBack));
        sequence.Join(TweenStretch(0f, returnTime).SetEase(Ease.OutElastic, 1.1f, 0.4f));
        sequence.Join(DOTween.To(() => _lean, v => _lean = v, 0f, returnTime));
    }

    /// <summary>옆으로 살짝 비켰다가 돌아온다. (회피)</summary>
    public void Sidestep(Vector3 side, float distance)
    {
        KillMotion();

        Sequence sequence = DOTween.Sequence().SetTarget(this).SetLink(gameObject);
        sequence.Append(TweenOffset(Flat(side) * distance, 0.1f).SetEase(Ease.OutQuad));
        sequence.AppendInterval(0.25f);
        sequence.Append(TweenOffset(Vector3.zero, 0.25f).SetEase(Ease.OutBack));
    }

    /// <summary>제자리에서 통 튄다.</summary>
    public void Pop(float amount = 0.3f)
    {
        _stretch = amount;
        TweenStretch(0f, 0.4f).SetEase(Ease.OutElastic, 1.1f, 0.35f).SetTarget(this).SetLink(gameObject);
    }

    /// <summary>direction 쪽으로 달아나며 작아진다 (돌아오지 않는다. End 에서 되돌린다).</summary>
    public void Flee(Vector3 direction, float distance, float duration)
    {
        KillMotion();

        Sequence sequence = DOTween.Sequence().SetTarget(this).SetLink(gameObject);
        sequence.Append(TweenStretch(-0.3f, 0.1f));
        sequence.Append(TweenOffset(Flat(direction) * distance, duration).SetEase(Ease.InQuad));
        sequence.Join(TweenStretch(0.35f, duration * 0.5f));
        sequence.Join(DOTween.To(() => _grow, v => _grow = v, 0f, duration).SetEase(Ease.InQuad));
    }

    /// <summary>쓰러진다: 돌면서 작아져 사라진다.</summary>
    public void Defeat(float duration)
    {
        KillMotion();

        Sequence sequence = DOTween.Sequence().SetTarget(this).SetLink(gameObject);
        sequence.Append(DOTween.To(() => _spin, v => _spin = v, 540f, duration).SetEase(Ease.InQuad));
        sequence.Join(DOTween.To(() => _grow, v => _grow = v, 0f, duration).SetEase(Ease.InBack));
        sequence.Join(TweenOffset(Vector3.up * 0.5f, duration).SetEase(Ease.OutQuad));
    }

    public void Shake(float strength, float duration)
    {
        if (duration <= 0f) return;
        _shakeStrength = strength;
        _shakeTime = duration;
        _shakeLeft = duration;
    }

    private Tween TweenOffset(Vector3 to, float duration)
    {
        return DOTween.To(() => _offset, v => _offset = v, to, duration);
    }

    private Tween TweenStretch(float to, float duration)
    {
        return DOTween.To(() => _stretch, v => _stretch = v, to, duration);
    }

    private static Vector3 Flat(Vector3 direction)
    {
        direction.y = 0f;
        return direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector3.zero;
    }
    #endregion

    #region 번쩍임
    /// <summary>몸 전체가 그 색으로 번쩍였다가 돌아온다. (재질 에셋은 건드리지 않는다)</summary>
    public void Flash(Color color, float duration)
    {
        if (_renderer == null || duration <= 0f) return;
        _flashColor = color;
        _flashTime = duration;
        _flashLeft = duration;
        ApplyFlash(1f);
    }

    private void ApplyFlash(float amount)
    {
        _renderer.GetPropertyBlock(_block);
        _block.SetColor(_emissionId, _flashColor * amount);
        _renderer.SetPropertyBlock(_block);
    }

    private void ClearFlash()
    {
        _flashLeft = 0f;
        if (_renderer != null) _renderer.SetPropertyBlock(BaseBlock);
    }
    #endregion
}
