using UnityEngine;

/// <summary>
/// 게임의 수치(밸런스)를 한곳에 모아 둔 표.
/// 값을 고치고 싶으면 여기와 Assets/So 의 데이터 에셋(플레이어 처음 값, 적 처음 값·성장 값)만 보면 된다.
/// 계산식도 여기에 있어서 상점·전투·상태창이 모두 같은 식을 쓴다.
/// </summary>
public static class GameBalance
{
    #region 목표, 장착
    /// <summary>이만큼 모으면 클리어.</summary>
    public const int GoalMoney = 1000000;
    /// <summary>동시에 장착할 수 있는 아이템 수.</summary>
    public const int EquipSlotCount = 5;
    #endregion

    #region 강화 (상점의 5칸. 순서는 씬의 버튼 번호와 같다)
    public const int UpgradeCount = 5;
    public const int UpgradeAttack = 0;
    public const int UpgradeHealth = 1;
    public const int UpgradeMoney = 2;
    public const int UpgradeDefence = 3;
    public const int UpgradeEnemy = 4;

    /// <summary>강화 0단계의 가격.</summary>
    private static readonly int[] _upgradeBasePrice = { 10, 10, 20, 10, 15 };
    /// <summary>한 단계 올릴 때마다 가격에 곱해지는 값. 돈가치만 빨리 비싸진다(초반에만 압도적으로 좋지 않게).</summary>
    private static readonly float[] _upgradePriceGrowth = { 1.24f, 1.24f, 1.5f, 1.24f, 1.24f };
    /// <summary>최대 단계. 가격이 int 범위를 넘지 않는 선에서 정했다.</summary>
    private static readonly int[] _upgradeMaxLevel = { 60, 60, 30, 60, 60 };

    public const int AttackPerLevel = 2;
    public const int HealthPerLevel = 10;
    public const int DefencePerLevel = 1;
    public const int MoneyValuePerLevel = 1;

    public static int UpgradePrice(int upgrade, int level)
    {
        return Mathf.RoundToInt(_upgradeBasePrice[upgrade] * Mathf.Pow(_upgradePriceGrowth[upgrade], level));
    }

    public static int UpgradeMaxLevel(int upgrade)
    {
        return _upgradeMaxLevel[upgrade];
    }

    /// <summary>적 강화 단계가 이만큼 쌓일 때마다 동굴의 적이 한 마리 늘어난다.</summary>
    public const int EnemyLevelsPerExtraEnemy = 11;
    /// <summary>적 강화 단계가 이만큼 쌓일 때마다 동굴의 보스가 한 마리 늘어난다.</summary>
    public const int EnemyLevelsPerExtraBoss = 25;
    #endregion

    #region 스킬, 회복
    public const int SkillAttack = 0;
    public const int SkillHeal = 1;
    public const int StartAttackSkill = 10;
    public const int StartHealSkill = 3;
    public const int SkillLimit = 14;
    public const int SkillLimitWithBag = 24;

    /// <summary>회복 스킬 한 번에 최대 체력의 몇 배를 회복하는지.</summary>
    public const float HealSkillRatio = 0.4f;
    /// <summary>상점의 회복약이 최대 체력의 몇 배를 회복하는지.</summary>
    public const float PotionRatio = 0.5f;

    /// <summary>공격 스킬 1개 값. enemyMoney 는 지금 단계의 일반 적이 주는 돈(돈가치를 곱하기 전).</summary>
    public static int AttackSkillPrice(int enemyMoney)
    {
        return Mathf.Max(1, Mathf.RoundToInt(enemyMoney * 0.06f));
    }

    public static int HealSkillPrice(int enemyMoney)
    {
        return Mathf.Max(2, Mathf.RoundToInt(enemyMoney * 0.12f));
    }

    public static int PotionPrice(int enemyMoney)
    {
        return Mathf.Max(5, Mathf.RoundToInt(enemyMoney * 0.8f));
    }
    #endregion

    #region 뽑기
    public const int GachaBasePrice = 60;
    public const float GachaPriceGrowth = 1.48f;

    /// <summary>지금까지 뽑은 횟수에 따른 다음 뽑기 값.</summary>
    public static int GachaPrice(int drawCount)
    {
        return Mathf.RoundToInt(GachaBasePrice * Mathf.Pow(GachaPriceGrowth, drawCount));
    }
    #endregion

    #region 코인, 도망
    public const float CoinSpawnDelay = 6f;
    public const float CoinSpawnDelayGoldRush = 2.4f;
    public const int MaxCoinCount = 100;
    public const int MaxCoinCountGoldRush = 200;
    /// <summary>동굴에 처음 들어간 뒤 첫 코인이 나오기까지.</summary>
    public const float CoinFirstDelay = 3f;

    /// <summary>코인 하나의 값. 적이 강해질수록 코인도 조금씩 비싸진다.</summary>
    public static int CoinValue(int moneyValue, int enemyMoney)
    {
        return moneyValue * Mathf.Max(1, Mathf.RoundToInt(enemyMoney * 0.08f));
    }

    /// <summary>도망칠 때 가진 돈을 이 값으로 나눈 만큼 잃는다.</summary>
    public const int RunDivisor = 3;
    public const int RunDivisorQuick = 12;

    public static int RunAwayCost(int money, int divisor)
    {
        return Mathf.Max(0, money / Mathf.Max(1, divisor));
    }
    #endregion

    #region 전투 계산
    /// <summary>내가 적에게 주는 기본 피해 (치명타·미다스 같은 보정 전).</summary>
    public static int PlayerHit(int attack, int enemyDefence)
    {
        int minimum = Mathf.Max(2, Mathf.RoundToInt(attack * 0.15f));
        return Mathf.Max(minimum, attack - enemyDefence);
    }

    /// <summary>적의 이번 공격 세기. roll 은 0~1 난수.</summary>
    public static int EnemyPower(int attack, float roll, bool boss)
    {
        return Mathf.RoundToInt(attack * (0.8f + roll * (boss ? 0.7f : 0.5f)));
    }

    /// <summary>적이 나에게 주는 피해. 방어력이 아무리 높아도 조금은 들어온다.</summary>
    public static int EnemyHit(int power, int defence, bool boss)
    {
        int minimum = Mathf.Max(1, Mathf.RoundToInt(power * (boss ? 0.15f : 0.1f)));
        return Mathf.Max(minimum, power - defence);
    }

    public const int BossMaxHeal = 2;
    /// <summary>보스가 한 번 회복하는 양(최대 체력의 배수).</summary>
    public const float BossHealRatio = 0.15f;
    /// <summary>보스의 체력이 최대 체력의 이 비율 아래로 내려가면 회복한다.</summary>
    public const float BossHealBelow = 1f / 3f;
    #endregion

    #region 전투 화면의 자세
    /// <summary>전투에서 플레이어가 서 있는 높이와 판을 세우는 각도. (적은 종류마다 다르다: Enemy.BattleHeight, BattleTilt)</summary>
    public const float PlayerBattleHeight = 0.5f;
    public const float PlayerBattleTilt = 75f;
    #endregion

    #region 패링, 반격 (적의 차례에 타이밍 맞춰 누르기)
    /// <summary>고리가 줄어드는 시간(초). 이 범위에서 매번 다르게 뽑아 박자를 외울 수 없게 한다.</summary>
    public const float ParryRingTimeMin = 0.8f;
    public const float ParryRingTimeMax = 1.35f;
    /// <summary>보스의 고리는 이만큼 더 빨리 줄어든다.</summary>
    public const float ParryBossSpeed = 1.15f;
    /// <summary>공격이 닿기 이만큼 전부터 누르면 완벽한 패링 (피해 0, 반격 기회).</summary>
    public const float ParryPerfectWindow = 0.09f;
    /// <summary>공격이 닿기 이만큼 전부터 누르면 막기 (피해가 줄어든다). 이보다 일찍 누르면 실패.</summary>
    public const float ParryGoodWindow = 0.24f;
    /// <summary>공격이 닿은 뒤에도 이만큼은 늦게 눌러도 받아 준다.</summary>
    public const float ParryLateGrace = 0.035f;
    /// <summary>막기에 성공했을 때 받는 피해의 비율.</summary>
    public const float ParryGoodDamageRatio = 0.5f;

    /// <summary>완벽한 패링 뒤, 반격 표시가 겹칠 때까지의 시간(초).</summary>
    public const float CounterRingTime = 0.6f;
    /// <summary>반격 표시가 겹치는 순간 앞뒤로 이만큼 안에 누르면 반격 성공.</summary>
    public const float CounterWindow = 0.13f;
    /// <summary>반격 피해 = 내 기본 공격 피해 x 이 값. 스킬은 쓰지 않는다.</summary>
    public const float CounterDamageRatio = 0.6f;

    public static int ParryDamage(int damage)
    {
        return Mathf.Max(1, Mathf.RoundToInt(damage * ParryGoodDamageRatio));
    }

    public static int CounterDamage(int playerHit)
    {
        return Mathf.Max(1, Mathf.RoundToInt(playerHit * CounterDamageRatio));
    }
    #endregion

    #region 필드의 적 (순찰, 시야, 추격)
    /// <summary>순찰할 때 한 칸 움직이는 간격(초).</summary>
    public static float EnemyPatrolInterval(bool boss)
    {
        return boss ? 0.85f : 0.6f;
    }

    /// <summary>쫓아올 때 한 칸 움직이는 간격(초). 플레이어는 한 칸에 약 0.12초라 곧게 달리면 따돌릴 수 있다.</summary>
    public static float EnemyChaseInterval(bool boss)
    {
        return boss ? 0.26f : 0.17f;
    }

    /// <summary>바라보는 쪽으로 몇 칸까지 보는지.</summary>
    public static int EnemySightRange(bool boss)
    {
        return boss ? 4 : 3;
    }

    /// <summary>시야가 양옆으로 최대 몇 칸까지 넓어지는지 (바로 앞 칸은 0, 한 칸 멀어질 때마다 1씩).</summary>
    public const int EnemySightHalfWidth = 1;

    /// <summary>동굴에 처음 놓이는 일반 적의 수 (적 강화 단계 0). 단계가 오르면 <see cref="EnemyLevelsPerExtraEnemy"/> 마다 하나씩 는다.</summary>
    public const int CaveEnemyCount = 3;
    /// <summary>동굴에 처음 놓이는 보스의 수.</summary>
    public const int CaveBossCount = 1;

    /// <summary>발견하고 나서 쫓기 시작할 때까지 움찔하는 시간(초).</summary>
    public const float EnemyAlertTime = 0.5f;
    /// <summary>플레이어가 시야에서 벗어난 뒤에도 쫓는 시간(초).</summary>
    public const float EnemyChaseTime = 3f;
    /// <summary>이만큼 멀어지면 바로 포기한다(칸).</summary>
    public const int EnemyLoseDistance = 9;
    /// <summary>놓친 뒤 두리번거리는 시간(초).</summary>
    public const float EnemyLostTime = 1.3f;
    /// <summary>동굴에 들어온 직후·전투가 끝난 직후 이 시간 동안은 들키지 않는다(초).</summary>
    public const float EnemyGraceTime = 1.6f;
    /// <summary>적은 플레이어에게서 이만큼 떨어진 곳에만 새로 나타난다(칸).</summary>
    public const int EnemySpawnDistance = 7;
    /// <summary>적끼리 유지하는 거리(칸). 쫓는 중에는 더 붙을 수 있다.</summary>
    public const int EnemySpacing = 4;
    public const int EnemySpacingChasing = 2;
    /// <summary>계단에서 이 거리 안으로는 적이 들어오지 않는다(칸). 계단 근처는 안전하다.</summary>
    public const int EnemyStairDistance = 4;
    #endregion

    #region 아이템 수치
    public const float DaggerAttack = 0.15f;
    public const float FateBonus = 0.2f;
    public const float CriticalChance = 0.25f;
    public const float CriticalMultiplier = 2f;
    public const float HealthUpBonus = 0.2f;
    public const float ShieldSkinDefence = 0.15f;
    public const float EagleEyeCameraSize = 7.9f;
    /// <summary>미다스: 가진 돈이 이만큼이면 피해가 2배. 그보다 적으면 제곱근에 비례.</summary>
    public const int MidasFullMoney = 100000;
    public const float PoisonChance = 0.4f;
    public const float PoisonDamageMultiplier = 0.5f;
    public const float ReflectRatio = 0.25f;
    public const float DodgeChance = 0.35f;
    public const float GiantSlayerMultiplier = 2f;
    public const float LifeStealRatio = 0.25f;
    public const float TrinityBonus = 0.4f;
    public const int SaleDivisor = 2;

    /// <summary>미다스의 추가 피해 비율(0~1).</summary>
    public static float MidasRatio(int money)
    {
        return Mathf.Sqrt(Mathf.Clamp01(money / (float)MidasFullMoney));
    }
    #endregion
}
