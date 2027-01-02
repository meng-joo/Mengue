using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 동굴의 층 (지하 1층 ~ 5층). 처음에는 1층만 갈 수 있고, 조건을 채우면 그 판이 끝날 때까지 열려 있다.
/// 내려갈수록 적의 레벨이 높아서 위험하지만, 돈도 아이템도 좋은 것이 나온다. 수치는 <see cref="GameBalance"/> 의 "동굴의 층" 구역.
/// </summary>
public static class Floors
{
    // 층마다 바닥과 벽의 색이 조금 다르다 (1층은 원래 그림 그대로)
    private static readonly Color[] _tints =
    {
        Color.white,
        new Color(0.62f, 0.86f, 1f, 1f),
        new Color(0.66f, 1f, 0.7f, 1f),
        new Color(1f, 0.8f, 0.5f, 1f),
        new Color(1f, 0.55f, 0.6f, 1f),
    };

    public static string Name(int floor)
    {
        return $"지하 {floor}층";
    }

    public static Color Tint(int floor)
    {
        return _tints[Mathf.Clamp(floor - 1, 0, _tints.Length - 1)];
    }

    /// <summary>그 층에 갈 수 있는지.</summary>
    public static bool IsOpen(RunData run, int floor)
    {
        return floor >= 1 && floor <= Deepest(run);
    }

    /// <summary>지금까지 열린 가장 깊은 층.</summary>
    public static int Deepest(RunData run)
    {
        int floor = 1;
        while (floor < GameBalance.FloorCount && run.bestMoney >= GameBalance.FloorMoney(floor + 1) && run.bossKills >= GameBalance.FloorBosses(floor + 1)) floor++;
        return floor;
    }

    /// <summary>그 층이 열리는 조건. ("$3,000 모으기 + 보스 1마리")</summary>
    public static string Condition(int floor)
    {
        List<string> parts = new List<string>();
        if (GameBalance.FloorMoney(floor) > 0) parts.Add($"${GameBalance.FloorMoney(floor):N0} 모으기");
        if (GameBalance.FloorBosses(floor) > 0) parts.Add($"보스 {GameBalance.FloorBosses(floor)}마리");
        return string.Join(" + ", parts);
    }
}
