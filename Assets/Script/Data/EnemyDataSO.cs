using UnityEngine;

/// <summary>
/// 적 한 종류의 처음 값과 성장 값. (Assets/So/CommonEnemyData, BossEnemyData)
/// 실행 중에는 이 에셋을 고치지 않는다. 지금 단계의 값은 아래 계산 메서드로 구한다.
/// </summary>
[CreateAssetMenu(menuName ="SO/EnemyDataSO")]
public class EnemyDataSO : ScriptableObject
{
    [Header("적 강화 0단계의 값")]
    public int enemyHealth;
    public int enemyAttack;
    public int enemyDefence;
    public int enemyMoney;
    [Tooltip("걷는 빠르기. 나보다 높으면 전투에서 먼저 때린다")]
    public int enemySpeed = 10;
    [Tooltip("플레이어가 몇 걸음 걸을 때마다 한 칸 움직이는지")]
    public float enemyMoveDeley;

    [Header("적 강화 1단계마다 늘어나는 값")]
    public float healthPerLevel = 5f;
    public float attackPerLevel = 2f;
    public float defencePerLevel = 0.75f;
    public float speedPerLevel = 0.4f;
    [Tooltip("1단계마다 주는 돈에 곱해지는 값")]
    public float moneyGrowth = 1.22f;

    [Header("전투 대사")]
    public string displayName = "흐헹헹";
    public string attackName = "폭발펀치";

    public int Health(int level)
    {
        return enemyHealth + Mathf.RoundToInt(healthPerLevel * level);
    }

    public int Attack(int level)
    {
        return enemyAttack + Mathf.RoundToInt(attackPerLevel * level);
    }

    public int Defence(int level)
    {
        return enemyDefence + Mathf.RoundToInt(defencePerLevel * level);
    }

    public int Speed(int level)
    {
        return enemySpeed + Mathf.RoundToInt(speedPerLevel * level);
    }

    /// <summary>쓰러뜨렸을 때 주는 돈 (돈가치를 곱하기 전).</summary>
    public int Money(int level)
    {
        double money = enemyMoney * System.Math.Pow(moneyGrowth, level);
        if (money > GameBalance.GoalMoney) money = GameBalance.GoalMoney;
        return (int)System.Math.Ceiling(money - 0.0001);
    }

    /// <summary>플레이어가 몇 걸음 걸을 때마다 한 칸 움직이는지 (최소 1).</summary>
    public int MoveInterval
    {
        get { return Mathf.Max(1, Mathf.RoundToInt(enemyMoveDeley)); }
    }
}
