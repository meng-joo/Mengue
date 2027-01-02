using UnityEngine;

/// <summary>보스 (뽀스). Boss 프리팹에 붙어 있다. 몸이 3x3 칸이고, 체력이 줄어들면 회복한다.</summary>
public class Boss : Enemy
{
    /// <summary>이번 전투에서 회복한 횟수.</summary>
    public int healCount;

    public override bool IsBoss
    {
        get { return true; }
    }

    public override int BodyRadius
    {
        get { return 1; }
    }

    public override float BattleHeight
    {
        get { return 1.5f; }
    }

    public override float BattleTilt
    {
        get { return 60f; }
    }

    public override float BattleDistance
    {
        get { return 3.6f; }
    }

    public override Color ThemeColor
    {
        get { return new Color(0.68f, 0.32f, 1f, 1f); }
    }

    /// <summary>지금 회복할 차례인지.</summary>
    public bool WantsToHeal()
    {
        return healCount < GameBalance.BossMaxHeal && Health < MaxHealth * GameBalance.BossHealBelow;
    }

    /// <summary>회복하고, 회복한 양을 돌려준다.</summary>
    public int HealSelf()
    {
        int before = Health;
        Health = Mathf.Min(MaxHealth, Health + GameBalance.Vary(MaxHealth * GameBalance.BossHealRatio));
        healCount++;
        return Health - before;
    }
}
