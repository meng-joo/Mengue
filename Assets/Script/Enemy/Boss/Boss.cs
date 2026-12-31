/// <summary>보스 (뽀스). Boss 프리팹에 붙어 있다. 체력이 줄어들면 회복한다.</summary>
public class Boss : Enemy
{
    /// <summary>이번 전투에서 회복한 횟수.</summary>
    public int healCount;

    public override bool IsBoss
    {
        get { return true; }
    }

    protected override float BattleHeight
    {
        get { return 1.5f; }
    }

    protected override float BattleTilt
    {
        get { return 60f; }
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
        Health = UnityEngine.Mathf.Min(MaxHealth, Health + UnityEngine.Mathf.RoundToInt(MaxHealth * GameBalance.BossHealRatio));
        healCount++;
        return Health - before;
    }
}
