using UnityEngine;

/// <summary>
/// 전투 속도 (x1, x1.5, x2). 전투 화면이 떠 있는 동안에만 게임 시간(Time.timeScale)을 빠르게 한다.
/// 일시정지 메뉴에서 바꾸고, 고른 값은 저장된다.
/// </summary>
public static class BattleSpeed
{
    private static readonly float[] _steps = { 1f, 1.5f, 2f };

    /// <summary>지금 전투 속도가 적용돼 있는지 (전투 화면이 떠 있는지).</summary>
    public static bool Active { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Active = false;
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
    }

    /// <summary>전투 화면에 들어갈 때 true, 나올 때 false.</summary>
    public static void Apply(bool inBattle)
    {
        Active = inBattle;
        Time.timeScale = inBattle ? Current : 1f;
    }
}
