using UnityEngine;

/// <summary>
/// 막기 고리 하나가 줄어드는 모양. 늘 같은 빠르기면 몇 번 만에 박자가 외워지므로 세 가지로 움직인다.
///  - 그대로: 같은 빠르기로 줄어든다
///  - 멈칫: 반쯤 줄어들다 멈추고, 잠깐 뒤 나머지가 한 번에 줄어든다
///  - 갑자기: 천천히 줄어들다가 끝에서 확 빨라진다
/// 멈칫·갑자기는 적의 레벨이 오를수록 자주 나온다. 마지막에 줄어드는 시간은 늘 <see cref="GameBalance.ParryLastTime"/> 이상이라 보고 누를 수 있다.
/// </summary>
public struct ParryRing
{
    public enum Move { Steady, Pause, Rush }

    public Move move;
    /// <summary>고리가 완전히 겹칠 때까지의 시간(초).</summary>
    public float duration;
    /// <summary>이만큼 줄어들면 고리가 보이지 않게 된다 (으스스). 0 이면 끝까지 보인다.</summary>
    public float hideAt;

    // 꺾이는 곳 둘: 그때의 시간과, 얼마나 줄어들었는지 (0 시작, 1 겹침)
    private float _time1, _at1, _time2, _at2;

    /// <summary>적의 이번 공격에 쓸 고리를 정한다. hit: 한 차례에 여러 번 때리는 적의 몇 번째 공격인지 (0부터).</summary>
    public static ParryRing Roll(int level, bool boss, EnemyKind kind = null, int hit = 0)
    {
        float roll = Random.value;
        float pause = GameBalance.ParryPauseChance(level, boss), rush = GameBalance.ParryRushChance(level, boss);
        float time = GameBalance.ParryRingTime(level, boss, Random.value);
        if (kind != null && kind.Has(EnemyTrait.HideRing))
        {
            // 사라진 뒤에도 박자를 셀 수 있게 늘 같은 빠르기로 줄어든다
            ParryRing ring = Make(Move.Steady, time, 0f);
            ring.hideAt = GameBalance.HideRingAt;
            return ring;
        }
        if (kind != null && kind.Has(EnemyTrait.QuickRing)) return Make(Move.Rush, Mathf.Max(GameBalance.ParryRingTimeLeast, time / GameBalance.QuickRingSpeed), 0f);
        if (hit > 0) pause = 0f;        // 이어지는 공격은 머뭇거리지 않는다

        Move move = roll < pause ? Move.Pause : (roll < pause + rush ? Move.Rush : Move.Steady);
        return Make(move, time, Random.Range(GameBalance.ParryPauseMin, GameBalance.ParryPauseMax));
    }

    /// <summary>움직임을 골라서 만든다. time: 보통 빠르기로 줄어드는 시간, pause: 멈칫할 때 멈춰 있는 시간.</summary>
    public static ParryRing Make(Move move, float time, float pause)
    {
        ParryRing ring = new ParryRing { move = move };
        switch (move)
        {
            case Move.Pause:
                ring._time1 = time * 0.5f;
                ring._at1 = ring._at2 = 0.5f;
                ring._time2 = ring._time1 + pause;
                ring.duration = ring._time2 + Mathf.Max(GameBalance.ParryLastTime, time * 0.36f);
                break;
            case Move.Rush:
                ring._time1 = ring._time2 = time * 0.75f;
                ring._at1 = ring._at2 = 0.35f;
                ring.duration = ring._time2 + Mathf.Max(GameBalance.ParryLastTime, time * 0.3f);
                break;
            default:
                ring.duration = time;
                break;
        }
        return ring;
    }

    /// <summary>시작한 지 time 초가 지났을 때 얼마나 줄어들었는지 (0 시작, 1 겹침).</summary>
    public float At(float time)
    {
        if (move == Move.Steady) return Mathf.Clamp01(time / duration);
        if (time < _time1) return _at1 * time / _time1;
        if (time < _time2) return Mathf.Lerp(_at1, _at2, (time - _time1) / (_time2 - _time1));
        return Mathf.Lerp(_at2, 1f, (time - _time2) / (duration - _time2));
    }
}
