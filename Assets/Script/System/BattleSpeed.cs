using UnityEngine;

/// <summary>
/// 전투 속도 (x1, x1.5, x2). 전투 화면이 떠 있는 동안에만 게임 시간(Time.timeScale)을 빠르게 한다.
/// 일시정지 메뉴에서 바꾸고, 고른 값은 저장된다.
///
/// Time.timeScale 은 여기서만 정한다 (Refresh). 일시정지, 캐릭터를 고르는 동안의 멈춤, 타격 순간의 멈칫(HitStop),
/// 패링 타이밍 동안의 x1 고정(Hold)이 서로의 값을 덮어쓰지 않게 하기 위해서다.
/// </summary>
public static class BattleSpeed
{
    private static readonly float[] _steps = { 1f, 1.5f, 2f };

    /// <summary>지금 전투 속도가 적용돼 있는지 (전투 화면이 떠 있는지).</summary>
    public static bool Active { get; private set; }

    private static bool _held;
    private static float _hitStopUntil;     // Time.unscaledTime 기준
    private static float _hitStopScale;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Active = false;
        _held = false;
        _hitStopUntil = 0f;
    }

    public static float Current
    {
        get { return _steps[CurrentIndex]; }
    }

    private static int CurrentIndex
    {
        get
        {
            float saved = GamePrefs.GetFloat(GamePrefs.BattleSpeed, _steps[0]);
            for (int i = 0; i < _steps.Length; i++)
            {
                if (Mathf.Approximately(saved, _steps[i])) return i;
            }
            return 0;
        }
    }

    public static string Label
    {
        get { return "x" + Current.ToString("0.#"); }
    }

    /// <summary>다음 속도로 바꾸고 저장한다.</summary>
    public static void Step()
    {
        int next = (CurrentIndex + 1) % _steps.Length;
        GamePrefs.SetFloat(GamePrefs.BattleSpeed, _steps[next]);
        GamePrefs.Save();
        Refresh();
    }

    /// <summary>전투 화면에 들어갈 때 true, 나올 때 false.</summary>
    public static void Apply(bool inBattle)
    {
        Active = inBattle;
        if (!inBattle)
        {
            _held = false;
            _hitStopUntil = 0f;
        }
        Refresh();
    }

    /// <summary>true 인 동안 전투 속도를 x1 로 둔다. (패링·반격 타이밍은 전투 속도와 상관없이 같아야 한다)</summary>
    public static void Hold(bool hold)
    {
        _held = hold;
        Refresh();
    }

    /// <summary>타격 순간의 멈칫. seconds 는 실제 시간.</summary>
    public static void HitStop(float seconds, float scale = 0.04f)
    {
        _hitStopUntil = Time.unscaledTime + seconds;
        _hitStopScale = scale;
        Refresh();
    }

    /// <summary>매 프레임 (GameSystem 이 부른다): 멈칫이 끝났으면 속도를 되돌린다.</summary>
    public static void Tick()
    {
        if (_hitStopUntil > 0f && Time.unscaledTime >= _hitStopUntil)
        {
            _hitStopUntil = 0f;
            Refresh();
        }
    }

    /// <summary>지금 상태에 맞는 게임 시간 배율을 다시 정한다.</summary>
    public static void Refresh()
    {
        if (RetroDesktop.GameHeld || CharacterSelect.IsPicking) Time.timeScale = 0f;
        else if (_hitStopUntil > 0f && Time.unscaledTime < _hitStopUntil) Time.timeScale = _hitStopScale;
        else Time.timeScale = Active && !_held ? Current : 1f;
    }
}
