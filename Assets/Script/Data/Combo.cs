using UnityEngine;

/// <summary>
/// 콤보. 때리기·완벽 막기·철벽의 반격마다 1씩 쌓이고, 쌓인 만큼 내가 주는 피해가 커진다 (<see cref="GameBalance.ComboScale"/>).
/// 그대로 맞으면 끊긴다. 전투가 끝나도 남지만 걸어 다니는 동안 시간이 지나면 사라진다.
/// 전용 커맨드는 이 값을 써서 쓴다. 저장하지 않는다 (이어하면 0).
/// </summary>
public static class Combo
{
    public static int Count { get; private set; }
    /// <summary>전투 밖에서 콤보가 사라지기까지 남은 시간(초).</summary>
    public static float TimeLeft { get; private set; }
    /// <summary>값이 바뀔 때마다 1씩 늘어난다 (화면 표시가 튀는 때를 알기 위해).</summary>
    public static int Serial { get; private set; }
    /// <summary>마지막으로 바뀐 것이 늘어난 것이면 true.</summary>
    public static bool Rose { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Reset();
        Serial = 0;
    }

    public static int Max
    {
        get { return Characters.Current == GameBalance.CharDark ? GameBalance.DarkComboMax : GameBalance.ComboMax; }
    }

    /// <summary>지금 콤보가 곱해 주는 피해의 배율.</summary>
    public static float Scale
    {
        get { return GameBalance.ComboScale(Count) + Count * GameManager.GearBonus(GearPower.ComboHit); }
    }

    public static void Reset()
    {
        Count = 0;
        TimeLeft = 0f;
    }

    public static void Add(int amount = 1)
    {
        Set(Mathf.Min(Max, Count + amount));
        TimeLeft = GameBalance.ComboFieldTime;
    }

    /// <summary>커맨드에 쓴다. 모자라면 false.</summary>
    public static bool Spend(int amount)
    {
        if (Count < amount) return false;
        Set(Count - amount);
        return true;
    }

    /// <summary>그대로 맞았다. keep: 남는 비율 (0 이면 전부 잃는다).</summary>
    public static void Break(float keep = 0f)
    {
        Set(Mathf.FloorToInt(Count * keep));
    }

    /// <summary>전투가 끝났다: 남은 시간을 다시 채운다.</summary>
    public static void Hold()
    {
        TimeLeft = GameBalance.ComboFieldTime;
    }

    /// <summary>걸어 다닐 수 있는 동안 매 프레임 부른다. 시간이 다 되면 콤보가 사라진다.</summary>
    public static void Tick(float deltaTime)
    {
        if (Count <= 0) return;

        TimeLeft -= deltaTime;
        if (TimeLeft <= 0f) Set(0);
    }

    private static void Set(int value)
    {
        if (value == Count) return;
        Rose = value > Count;
        Count = value;
        Serial++;
    }
}
