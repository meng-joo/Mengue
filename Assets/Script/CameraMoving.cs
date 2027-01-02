using DG.Tweening;
using UnityEngine;

/// <summary>
/// 필드 카메라. 플레이어를 조금 늦게 따라가서 움직임이 살아 보이게 하고, 걷는 방향으로는 살짝 앞을 보여 준다.
/// 적을 만났을 때는 두 캐릭터 사이로 당겨 들어가고(Focus), 충격이 있을 때 흔들린다(Shake).
/// </summary>
public class CameraMoving : MonoBehaviour
{
    public GameObject target = null;

    /// <summary>따라가는 데 걸리는 시간. 클수록 느긋하게 따라온다.</summary>
    private const float FollowTime = 0.2f;
    /// <summary>걷는 방향으로 미리 보여 주는 거리(칸).</summary>
    private const float LookAhead = 0.9f;
    private const float LookAheadTime = 0.35f;

    private Camera _camera;
    private Vector3 _position;          // 흔들림을 뺀 카메라 위치
    private Vector3 _velocity;
    private Vector3 _lastTarget;
    private Vector3 _ahead;
    private Vector3 _aheadVelocity;

    private bool _focusing;
    private Vector3 _focusPoint;
    private Tween _sizeTween;

    private float _shakeStrength;
    private float _shakeTime;
    private float _shakeLeft;

    private void Awake()
    {
        _camera = GetComponent<Camera>();
        _position = transform.position;
        if (target != null) _lastTarget = target.transform.position;
    }

    private void LateUpdate()
    {
        if (target == null) return;

        // 로딩창 뒤에서는 미끄러지지 않고 바로 그 자리에 선다 (걷힌 뒤에 화면이 움직이며 자리를 찾지 않게)
        if (RetroDesktop.IsLoading)
        {
            _lastTarget = target.transform.position;
            _position = new Vector3(_lastTarget.x, _position.y, _lastTarget.z);
            _velocity = _ahead = _aheadVelocity = Vector3.zero;
            transform.position = _position;
            return;
        }

        float delta = Time.deltaTime;
        Vector3 goal;

        if (_focusing)
        {
            goal = _focusPoint;
            _ahead = Vector3.zero;
        }
        else
        {
            // 걷는 중이면 그 방향으로, 멈추면 다시 가운데로
            Vector3 targetPosition = target.transform.position;
            Vector3 moved = targetPosition - _lastTarget;
            moved.y = 0f;
            _lastTarget = targetPosition;

            Vector3 wanted = Vector3.zero;
            if (delta > 0f && target.activeInHierarchy)
            {
                float speed = moved.magnitude / delta;
                if (speed > 0.5f && speed < 40f) wanted = moved.normalized * LookAhead;
            }
            _ahead = Vector3.SmoothDamp(_ahead, wanted, ref _aheadVelocity, LookAheadTime);
            goal = targetPosition + _ahead;
        }

        goal.y = _position.y;
        _position = Vector3.SmoothDamp(_position, goal, ref _velocity, _focusing ? FollowTime * 0.6f : FollowTime);

        Vector3 shake = Vector3.zero;
        if (_shakeLeft > 0f)
        {
            _shakeLeft -= Time.unscaledDeltaTime;
            Vector2 circle = Random.insideUnitCircle * (_shakeStrength * Mathf.Clamp01(_shakeLeft / _shakeTime));
            shake = new Vector3(circle.x, 0f, circle.y);
        }

        transform.position = _position + shake;
    }

    /// <summary>미끄러지지 않고 바로 그 자리를 본다. (층을 옮기는 동안, 화면에 아무것도 없을 때)</summary>
    public void Snap(Vector3 point)
    {
        _lastTarget = point;
        _position = new Vector3(point.x, _position.y, point.z);
        _velocity = _ahead = _aheadVelocity = Vector3.zero;
        transform.position = _position;
    }

    /// <summary>플레이어 대신 한 지점을 보며 당겨 들어간다. (적을 만난 순간)</summary>
    public void Focus(Vector3 point, float size, float duration)
    {
        _focusing = true;
        _focusPoint = point;
        TweenSize(size, duration, Ease.OutCubic);
    }

    /// <summary>다시 플레이어를 따라간다. size 는 돌아갈 화면 크기.</summary>
    public void Release(float size, float duration)
    {
        _focusing = false;
        if (target != null) _lastTarget = target.transform.position;
        if (duration <= 0f)
        {
            KillSizeTween();
            _camera.orthographicSize = size;
            return;
        }
        TweenSize(size, duration, Ease.OutQuad);
    }

    /// <summary>지금 당겨 들어가 있는지.</summary>
    public bool IsFocusing
    {
        get { return _focusing; }
    }

    public void Shake(float strength, float duration)
    {
        if (duration <= 0f) return;
        _shakeStrength = strength;
        _shakeTime = duration;
        _shakeLeft = duration;
    }

    private void TweenSize(float size, float duration, Ease ease)
    {
        KillSizeTween();
        _sizeTween = _camera.DOOrthoSize(size, duration).SetEase(ease).SetLink(gameObject);
    }

    private void KillSizeTween()
    {
        if (_sizeTween != null && _sizeTween.IsActive()) _sizeTween.Kill();
        _sizeTween = null;
    }
}
