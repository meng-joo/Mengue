using UnityEngine;

/// <summary>일반 적. Enemy 프리팹에 붙어 있다. 종류(흐헹헹, 쿨쿨이 ...)는 EnemyKinds 에 있다.</summary>
public class CommonEnemy : Enemy
{
    public override bool IsBoss
    {
        get { return false; }
    }

    public override int BodyRadius
    {
        get { return 0; }
    }

    public override float BattleHeight
    {
        get { return 0.5f; }
    }

    public override float BattleTilt
    {
        get { return 75f; }
    }

    public override float BattleDistance
    {
        get { return 2.2f; }
    }

    public override Color ThemeColor
    {
        get { return new Color(1f, 0.27f, 0.3f, 1f); }
    }
}
