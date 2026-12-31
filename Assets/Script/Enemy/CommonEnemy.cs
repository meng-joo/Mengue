/// <summary>일반 적 (흐헹헹). Enemy 프리팹에 붙어 있다.</summary>
public class CommonEnemy : Enemy
{
    public override bool IsBoss
    {
        get { return false; }
    }

    protected override float BattleHeight
    {
        get { return 0.5f; }
    }

    protected override float BattleTilt
    {
        get { return 75f; }
    }
}
