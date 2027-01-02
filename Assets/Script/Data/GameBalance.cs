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
    /// <summary>동시에 낄 수 있는 맹파워의 수.</summary>
    public const int EquipSlotCount = 5;
    #endregion

    #region 강화 (상점의 5칸. 순서는 씬의 버튼 번호와 같다)
    public const int UpgradeCount = 6;
    public const int UpgradeAttack = 0;
    public const int UpgradeHealth = 1;
    public const int UpgradeMoney = 2;
    public const int UpgradeDefence = 3;
    public const int UpgradeEnemy = 4;
    public const int UpgradeSpeed = 5;

    /// <summary>강화 0단계의 가격.</summary>
    private static readonly int[] _upgradeBasePrice = { 10, 10, 20, 10, 15, 15 };
    /// <summary>한 단계 올릴 때마다 가격에 곱해지는 값. 돈가치와 이속은 빨리 비싸진다(돈가치는 초반에만 압도적으로 좋지 않게, 이속은 적보다 한참 앞서 가지 못하게).
    /// 적의 레벨도 조금 빨리 비싸진다 (1층에서 레벨만 사는 것보다 아래층으로 내려가는 것이 낫게).</summary>
    private static readonly float[] _upgradePriceGrowth = { 1.24f, 1.24f, 1.5f, 1.24f, 1.35f, 1.6f };
    /// <summary>최대 단계. 가격이 int 범위를 넘지 않는 선에서 정했다.</summary>
    private static readonly int[] _upgradeMaxLevel = { 60, 60, 30, 60, 60, 30 };

    public const int AttackPerLevel = 2;
    public const int HealthPerLevel = 10;
    public const int DefencePerLevel = 1;
    public const int MoneyValuePerLevel = 1;
    public const int SpeedPerLevel = 1;

    public static int UpgradePrice(int upgrade, int level)
    {
        return Mathf.RoundToInt(_upgradeBasePrice[upgrade] * Mathf.Pow(_upgradePriceGrowth[upgrade], level));
    }

    public static int UpgradeMaxLevel(int upgrade)
    {
        return _upgradeMaxLevel[upgrade];
    }

    /// <summary>적 강화 단계가 이만큼 쌓일 때마다 동굴의 적이 한 마리 늘어난다.</summary>
    public const int EnemyLevelsPerExtraEnemy = 7;
    #endregion

    #region 스킬, 회복
    public const int SkillAttack = 0;
    public const int SkillHeal = 1;
    public const int StartAttackSkill = 10;
    public const int StartHealSkill = 2;
    public const int SkillLimit = 14;
    public const int SkillLimitWithBag = 24;
    /// <summary>회복 스킬은 이만큼만 들고 다닌다. 많이 쟁여 두면 아무리 맞아도 죽지 않는다.</summary>
    public const int HealSkillLimit = 5;
    public const int HealSkillLimitWithBag = 8;

    /// <summary>회복 스킬 한 번에 최대 체력의 몇 배를 회복하는지.</summary>
    public const float HealSkillRatio = 0.25f;
    /// <summary>상점의 회복약이 최대 체력의 몇 배를 회복하는지.</summary>
    public const float PotionRatio = 0.35f;

    /// <summary>공격 스킬 1개 값. enemyMoney 는 지금 단계의 일반 적이 주는 돈(돈가치를 곱하기 전).</summary>
    public static int AttackSkillPrice(int enemyMoney)
    {
        return Mathf.Max(1, Mathf.RoundToInt(enemyMoney * 0.06f));
    }

    public static int HealSkillPrice(int enemyMoney)
    {
        return Mathf.Max(3, Mathf.RoundToInt(enemyMoney * 0.3f));
    }

    public static int PotionPrice(int enemyMoney)
    {
        return Mathf.Max(5, Mathf.RoundToInt(enemyMoney * 1f));
    }
    #endregion

    #region 맹파워 뽑기
    /// <summary>처음부터 뽑지는 못하게 비싸게 시작한다 (2027-01 사용자가 정한 값).</summary>
    public const int GachaBasePrice = 20000;
    public const float GachaPriceGrowth = 1.25f;

    /// <summary>지금까지 뽑은 횟수에 따른 다음 뽑기 값.</summary>
    public static int GachaPrice(int drawCount)
    {
        return Mathf.RoundToInt(GachaBasePrice * Mathf.Pow(GachaPriceGrowth, drawCount));
    }
    #endregion

    #region 아이템 (무기·투구·갑옷. 무엇이 있는지는 Assets/Resources/Gear.txt, 쓰는 곳은 Gear)
    /// <summary>가방에 들어가는 아이템의 수 (낀 것은 빼고). 가방 창의 칸 수와 같다.</summary>
    public const int GearBagSize = 21;
    /// <summary>적이 아이템을 떨어뜨릴 확률.</summary>
    public const float GearDropChance = 0.35f;
    public const float GearDropChanceBoss = 1f;
    /// <summary>적의 레벨이 이만큼 오를 때마다 나오는 아이템의 재질이 한 단계 좋아진다.</summary>
    public const int GearLevelsPerTier = 4;
    /// <summary>재질이 한 단계 낮거나 / 그대로거나 / 한 단계 높을 가중치. 보스는 거기서 한 단계 더 높다.</summary>
    public static readonly int[] GearTierWeights = { 25, 60, 15 };
    /// <summary>팔면 "그 재질이 나오기 시작하는 레벨의 일반 적이 주는 돈"의 이만큼을 받는다.</summary>
    public const float GearSellRatio = 0.4f;

    public const int GearPlusMax = 5;
    /// <summary>대장간에서 강화할 때마다 능력치가 이만큼 커진다.</summary>
    public const float GearPlusRatio = 0.25f;
    /// <summary>한 번 두드리는 값: 그 재질이 나오는 적이 주는 돈 x ForgePrice x ForgeGrowth^(지금까지 두드린 횟수).</summary>
    public const float ForgePrice = 0.3f;
    public const float ForgeGrowth = 1.4f;
    /// <summary>강화한 아이템은 한 번에 이만큼 더 비싸게 팔린다.</summary>
    public const float GearSellPerPlus = 0.2f;

    /// <summary>특수 능력은 여러 개를 껴도 이보다 커지지 않는다 (1 = 100%).</summary>
    public static float GearPowerMax(GearPower power)
    {
        switch (power)
        {
            case GearPower.Sale: return 0.4f;
            case GearPower.GoodLuck: return 0.9f;
            case GearPower.Pierce: return 0.8f;
            case GearPower.Dodge: return 0.3f;
            case GearPower.Guard: return 0.8f;
            case GearPower.BossArmor: return 0.75f;
            case GearPower.Slippery: return 0.7f;
            case GearPower.Coward: return 0.9f;
        }
        return 10f;
    }
    #endregion

    #region 코인, 도망
    public const float CoinSpawnDelay = 3.4f;
    public const float CoinSpawnDelayGoldRush = 1.4f;
    public const int MaxCoinCount = 180;
    public const int MaxCoinCountGoldRush = 300;
    /// <summary>동굴에 처음 들어간 뒤 첫 코인이 나오기까지.</summary>
    public const float CoinFirstDelay = 3f;

    /// <summary>코인 하나의 값. 적이 강해질수록 코인도 조금씩 비싸진다.</summary>
    public static int CoinValue(int moneyValue, int enemyMoney)
    {
        return moneyValue * Mathf.Max(1, Mathf.RoundToInt(enemyMoney * 0.08f));
    }

    /// <summary>$1 짜리 코인의 크기 (가장 큰 코인에 대한 비율).</summary>
    public const float CoinMinScale = 0.35f;
    /// <summary>코인이 가장 커지는 값. 이보다 비싸도 더 커지지 않는다.</summary>
    public const int CoinFullValue = 1000;

    /// <summary>코인의 크기 (1 = 프리팹의 크기). 값이 10배가 될 때마다 같은 만큼 커진다: $1 0.35, $10 0.57, $100 0.78, $1,000 부터 1.</summary>
    public static float CoinScale(int value)
    {
        return Mathf.Lerp(CoinMinScale, 1f, Mathf.Log10(Mathf.Max(1, value)) / Mathf.Log10(CoinFullValue));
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

    /// <summary>모든 피해와 회복은 계산된 값에서 위아래로 이만큼 흔들린다 (0.1 = ±10%).</summary>
    public const float Wobble = 0.1f;

    /// <summary>
    /// 피해나 회복의 양을 흔든다. 때리고 맞고 회복하는 곳은 모두 마지막에 이것을 거친다.
    /// 소수점 아래는 확률로 올리거나 버린다. 그래서 3 처럼 작은 값도 가끔 2 나 4 가 되고, 평균은 그대로다.
    /// </summary>
    public static int Vary(float amount)
    {
        return Mathf.Max(1, Mathf.FloorToInt(amount * (1f + Random.Range(-Wobble, Wobble)) + Random.value));
    }

    /// <summary>적의 공격 세기. 여기서 방어력을 뺀 것이 피해다 (<see cref="EnemyHit"/>).</summary>
    public static int EnemyPower(int attack, bool boss)
    {
        return Mathf.RoundToInt(attack * (boss ? 1.15f : 1.05f));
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

    #region 막기 (적의 차례에 타이밍 맞춰 누르기. 고리의 움직임은 ParryRing)
    /// <summary>고리가 보통 빠르기로 줄어드는 시간(초). 이 범위에서 매번 다르게 뽑는다.</summary>
    public const float ParryRingTimeMin = 0.75f;
    public const float ParryRingTimeMax = 1.25f;
    /// <summary>적의 레벨마다 고리가 이만큼 빨라지고, 이 배율에서 멈춘다.</summary>
    public const float ParrySpeedPerLevel = 0.015f;
    public const float ParrySpeedMax = 1.35f;
    /// <summary>보스의 고리는 이만큼 더 빨리 줄어든다.</summary>
    public const float ParryBossSpeed = 1.1f;
    /// <summary>아무리 빨라도 이보다 짧게 줄어들지 않는다(초).</summary>
    public const float ParryRingTimeLeast = 0.6f;

    /// <summary>멈칫하는 고리가 멈춰 있는 시간(초).</summary>
    public const float ParryPauseMin = 0.18f;
    public const float ParryPauseMax = 0.5f;
    /// <summary>멈칫한 뒤나 갑자기 빨라진 뒤에, 겹칠 때까지 남는 시간(초). 이보다 짧으면 사람이 보고 누를 수 없다.</summary>
    public const float ParryLastTime = 0.34f;

    /// <summary>공격이 닿기 이만큼 전부터 누르면 완벽 막기 (피해 0).</summary>
    public const float ParryPerfectWindow = 0.035f;
    /// <summary>공격이 닿기 이만큼 전부터 누르면 막기 (피해가 줄어든다). 이보다 일찍 누르면 실패.</summary>
    public const float ParryGoodWindow = 0.12f;
    /// <summary>공격이 닿은 뒤에도 이만큼은 늦게 눌러도 완벽 막기로 받아 준다.</summary>
    public const float ParryLateGrace = 0.015f;
    /// <summary>막기에 성공했을 때 받는 피해의 비율.</summary>
    public const float ParryGoodDamageRatio = 0.6f;

    /// <summary>처음 하는 사람이 완벽하게 막는 비율과 막는 비율 (어림). 실제로 막을 때마다 진짜 값 쪽으로 <see cref="ParryRateWeight"/> 만큼 옮겨 간다 (Profile.ReportRing).</summary>
    public const float ParryFirstPerfect = 0.1f;
    public const float ParryFirstGuard = 0.2f;
    public const float ParryRateWeight = 0.03f;

    /// <summary>돌맹의 철벽이 되받아치는 피해 = 내 기본 공격 피해 x 이 값.</summary>
    public const float WallCounterRatio = 0.6f;

    public static float ParryRingTime(int level, bool boss, float roll)
    {
        float speed = Mathf.Min(ParrySpeedMax, 1f + ParrySpeedPerLevel * level) * (boss ? ParryBossSpeed : 1f);
        return Mathf.Max(ParryRingTimeLeast, Mathf.Lerp(ParryRingTimeMin, ParryRingTimeMax, roll) / speed);
    }

    /// <summary>고리가 멈칫할 확률과 갑자기 빨라질 확률. 레벨 0 은 거의 그대로 줄어들고, 레벨이 오를수록 잘 속인다.</summary>
    public static float ParryPauseChance(int level, bool boss)
    {
        return boss ? 0.4f : Mathf.Min(0.35f, 0.15f + 0.03f * level);
    }

    public static float ParryRushChance(int level, bool boss)
    {
        return boss ? 0.3f : Mathf.Min(0.3f, 0.04f * level);
    }
    #endregion

    #region 이속 (동굴에서 걷는 빠르기, 누가 먼저 때리는지)
    /// <summary>걷는 시간의 기준이 되는 이속. 아래의 시간은 모두 이 이속일 때의 값이다.</summary>
    public const int WalkBaseSpeed = 10;
    /// <summary>이속 1마다 이만큼 빨리 걷는다 (나와 적이 같다).</summary>
    public const float WalkPerSpeed = 0.05f;
    private const float WalkScaleMin = 0.5f;
    private const float WalkScaleMax = 2.5f;

    /// <summary>동굴에서 내가 한 칸 가는 시간(초).</summary>
    public const float PlayerStepTime = 0.22f;
    /// <summary>집에서 한 칸 가는 시간(초). 집은 이속과 상관없이 가볍게 걷는다 (동굴에서 더 빨라지면 집도 그만큼 빨라진다).</summary>
    public const float HomeStepTime = 0.14f;

    /// <summary>걷는 빠르기. 이속 10 이 1 이다.</summary>
    public static float WalkScale(int speed)
    {
        return Mathf.Clamp(1f + WalkPerSpeed * (speed - WalkBaseSpeed), WalkScaleMin, WalkScaleMax);
    }

    public static float PlayerStep(int speed, bool cave)
    {
        float step = PlayerStepTime / WalkScale(speed);
        return cave ? step : Mathf.Min(HomeStepTime, step);
    }

    /// <summary>
    /// 전투에서 적이 먼저 때리는지. 이속이 높은 쪽이 먼저이고, 같으면 먼저 덤빈 쪽이다.
    /// enemyStarted: 나를 알아챈 적과 부딪쳤으면 true, 내가 보스에게 도전했으면 false. (기습은 이속을 보지 않는다. 늘 내가 먼저다)
    /// </summary>
    public static bool EnemyStrikesFirst(bool enemyStarted, int enemySpeed, int mySpeed)
    {
        return enemyStarted ? enemySpeed >= mySpeed : enemySpeed > mySpeed;
    }
    #endregion

    #region 필드의 적 (순찰, 시야, 추격)
    /// <summary>순찰할 때 한 칸 움직이는 간격(초).</summary>
    public static float EnemyPatrolInterval(bool boss, int speed)
    {
        return (boss ? 1.2f : 0.93f) / WalkScale(speed);
    }

    /// <summary>쫓아올 때 한 칸 움직이는 간격(초). 이속이 같으면 내가 조금 더 빨라서(<see cref="PlayerStepTime"/>) 곧게 달리면 따돌릴 수 있다.</summary>
    public static float EnemyChaseInterval(bool boss, int speed)
    {
        return (boss ? 0.36f : 0.27f) / WalkScale(speed);
    }

    /// <summary>바라보는 쪽으로 몇 칸까지 보는지.</summary>
    public static int EnemySightRange(bool boss)
    {
        return boss ? 4 : 3;
    }

    /// <summary>시야가 양옆으로 최대 몇 칸까지 넓어지는지 (바로 앞 칸은 0, 한 칸 멀어질 때마다 1씩).</summary>
    public const int EnemySightHalfWidth = 1;

    /// <summary>동굴에 처음 놓이는 일반 적의 수 (적 강화 단계 0). 단계가 오르면 <see cref="EnemyLevelsPerExtraEnemy"/> 마다 하나씩 는다.</summary>
    public const int CaveEnemyCount = 11;

    /// <summary>발견하고 나서 쫓기 시작할 때까지 움찔하는 시간(초).</summary>
    public const float EnemyAlertTime = 0.5f;
    /// <summary>플레이어가 시야에서 벗어난 뒤에도 쫓는 시간(초).</summary>
    public const float EnemyChaseTime = 1.5f;
    /// <summary>계속 보고 있어도 이만큼 쫓아가서 못 잡으면 지쳐서 포기한다(초).</summary>
    public const float EnemyChaseLimit = 3.5f;
    /// <summary>지쳐서 포기한 뒤 쉬는 시간(초). 이 동안은 눈앞에 있어도 쫓지 않는다.</summary>
    public const float EnemyTiredTime = 3f;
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

    #region 적의 특징 (종류의 표는 EnemyKinds, 차례마다의 판단은 EnemyTactics)
    /// <summary>쿨쿨이: 졸아서 차례를 쉴 확률 (이어서 두 번 졸지는 않는다).</summary>
    public const float SleepChance = 0.45f;
    /// <summary>쿨쿨이: 필드에서 걷는 간격에 곱하는 값과, 덜 보이는 칸 수.</summary>
    public const float SleepyWalk = 1.7f;
    public const int SleepySight = 1;
    /// <summary>껍질이 막은 공격은 피해가 이만큼만 들어간다. 다시 생기는 껍질은 적의 차례 몇 번 뒤에 생긴다.</summary>
    public const float ShellCut = 0.25f;
    public const int ShellRegrow = 3;
    /// <summary>쫄쫄이: 이만큼 차례를 쓰고 나면 도망친다.</summary>
    public const int CowardTurns = 3;
    /// <summary>슬쩍이: 한 번에 훔치는 돈 ("일반 적 한 마리가 주는 돈"의 배수. 가진 돈보다 많이 훔치지는 않는다).</summary>
    public const float ThiefScale = 0.5f;
    /// <summary>부릅이: 더 멀리 보는 칸 수.</summary>
    public const int WideEyeSight = 2;
    /// <summary>따끔이: 내가 깎은 체력의 이만큼을 나도 잃는다 (이걸로 죽지는 않는다).</summary>
    public const float ThornRatio = 0.15f;
    /// <summary>말랑이: 차례마다 최대 체력의 이만큼 회복한다.</summary>
    public const float RegenRatio = 0.06f;
    /// <summary>두 번 때리는 적의 한 대의 피해.</summary>
    public const float TwiceScale = 0.55f;
    public const float BossTwiceFirst = 0.45f;
    public const float BossTwiceSecond = 0.7f;
    /// <summary>쪽쪽이: 준 피해의 이만큼 회복한다.</summary>
    public const float DrainRatio = 0.6f;
    /// <summary>폴짝이: 기본 공격을 피할 확률.</summary>
    public const float HopChance = 0.25f;
    /// <summary>독: 몇 차례 동안 최대 체력의 얼마씩 잃는지 (이걸로 죽지는 않는다).</summary>
    public const int VenomTurns = 3;
    public const float VenomRatio = 0.05f;
    /// <summary>씩씩이: 힘을 모은 뒤의 피해.</summary>
    public const float ChargeScale = 1.75f;
    /// <summary>펑펑이: 몇 번째 차례에 터지는지와 그때의 피해.</summary>
    public const int BombFuse = 3;
    public const float BombScale = 2.2f;
    /// <summary>번쩍이: 고리가 이만큼 더 빨리 줄어든다.</summary>
    public const float QuickRingSpeed = 1.2f;
    /// <summary>으스스: 고리가 이만큼 줄어들면 사라진다 (1 이면 겹치는 순간).</summary>
    public const float HideRingAt = 0.55f;
    /// <summary>부글이: 체력이 바닥일 때 더 아픈 정도.</summary>
    public const float RageBonus = 0.6f;
    /// <summary>따라쟁이: 나를 따라 회복하는 양과, 내가 필살기를 쓴 다음의 피해.</summary>
    public const float CopyHealRatio = 0.2f;
    public const float CopyCommandScale = 1.5f;

    /// <summary>이 층부터는 상자가 이 확률로 꿀꺽이다.</summary>
    public const int MimicFloor = 2;
    public const float MimicChance = 0.12f;
    #endregion

    #region 동굴의 층
    /// <summary>동굴의 층 수 (지하 1층부터).</summary>
    public const int FloorCount = 5;
    /// <summary>한 층 내려갈 때마다 적의 레벨이 이만큼 높다 (상점에서 산 적 레벨에 더한다).</summary>
    public const int FloorLevels = 2;
    /// <summary>한 층 내려갈 때마다 돈이 이만큼 더 많다 (레벨이 높아서 많아지는 것과 따로). 위험한 만큼 벌이가 좋아야 내려갈 까닭이 있다.</summary>
    public const float FloorRewardPerFloor = 0.3f;
    /// <summary>아래층으로 가는 계단은 처음 자리의 계단에서 이만큼 떨어진 곳에 있다(칸).</summary>
    public const int DownStairDistance = 14;

    // 그 층이 열리는 조건: 이번 판에 한 번에 가지고 있던 돈, 이번 판에 잡은 보스의 수
    private static readonly int[] _floorMoney = { 0, 300, 2000, 12000, 80000 };
    private static readonly int[] _floorBosses = { 0, 0, 1, 2, 3 };

    public static int FloorMoney(int floor)
    {
        return _floorMoney[Mathf.Clamp(floor - 1, 0, FloorCount - 1)];
    }

    /// <summary>그 층에서 버는 돈(적, 코인, 상자, 이벤트)에 곱하는 값. 집과 지하 1층은 1.</summary>
    public static float FloorReward(int floor)
    {
        return 1f + FloorRewardPerFloor * Mathf.Max(0, floor - 1);
    }

    public static int FloorBosses(int floor)
    {
        return _floorBosses[Mathf.Clamp(floor - 1, 0, FloorCount - 1)];
    }
    #endregion

    #region 위험도 (동굴에서 적을 잡을수록 오른다. 집에 돌아가면 0)
    public const int DangerMax = 5;
    /// <summary>위험도 한 단계에 필요한 점수. 일반 적을 잡으면 1점, 보스는 <see cref="DangerPointsBoss"/>점.</summary>
    public const int DangerPointsPerLevel = 1;
    public const int DangerPointsBoss = 2;
    /// <summary>위험도 1마다, 동굴에 있는 일반 적의 체력·공격력이 이만큼 늘어난다. 보스는 늘어나지 않는다.</summary>
    public const float DangerStatPerLevel = 0.1f;
    /// <summary>위험도 1마다, 적(보스 포함)과 상자·이벤트가 주는 돈이 이만큼 늘어난다.</summary>
    public const float DangerRewardPerLevel = 0.15f;

    public static int DangerLevel(int points)
    {
        return Mathf.Clamp(points / DangerPointsPerLevel, 0, DangerMax);
    }

    /// <summary>위험도에 따른 체력·공격력 배율. 보스는 위험도가 쌓여야 만날 수 있는 상대라서 더 강해지지 않는다.</summary>
    public static float DangerStat(int danger, bool boss = false)
    {
        return boss ? 1f : 1f + DangerStatPerLevel * danger;
    }

    public static float DangerReward(int danger)
    {
        return 1f + DangerRewardPerLevel * danger;
    }
    #endregion

    #region 동굴의 특수 칸 (상자, 행운, 이벤트, 보스)
    /// <summary>동굴에 함께 놓여 있을 수 있는 수.</summary>
    public const int CaveChestCount = 5;
    public const int CaveLuckCount = 2;
    public const int CaveEventCount = 4;
    /// <summary>쓴 칸이 다시 채워지는 간격(초). 동굴에 있는 동안에만 흐른다.</summary>
    public const float SpecialTileInterval = 40f;
    /// <summary>특수 칸은 계단·플레이어·다른 특수 칸에서 이만큼 떨어진 곳에 놓인다(칸).</summary>
    public const int SpecialTileDistance = 6;

    /// <summary>보스 칸은 위험도가 이 값이 되어야 나타난다.</summary>
    public const int BossTileDanger = 2;
    /// <summary>위험도가 찬 뒤 첫 보스 칸이 나타나기까지(초).</summary>
    public const float BossTileFirstDelay = 6f;
    /// <summary>보스 칸이 머무는 시간(초). 지나면 사라진다.</summary>
    public const float BossTileLifetime = 60f;
    /// <summary>보스 칸이 사라지거나 보스와 싸운 뒤, 다음 보스 칸이 나타나기까지(초).</summary>
    public const float BossTileInterval = 45f;
    /// <summary>보스 칸의 "너무 세다": 버틸 수 있는 피해가 맞을 피해의 이 배가 안 될 때 (BossCheck). 시뮬레이터에서 이보다 적으면 이기는 것이 절반쯤이거나 그 아래다.</summary>
    public const float BossWarnRatio = 1.2f;
    /// <summary>보스 칸의 "공격 스킬이 모자라다": 가진 공격 스킬이 드는 공격의 이만큼이 안 될 때. (콤보와 필살기가 있어서 다 없어도 된다)</summary>
    public const float BossWarnSkills = 0.7f;

    // 아래 돈은 모두 "지금 단계의 일반 적 한 마리가 주는 돈"(GameManager.RewardUnit)의 배수다
    /// <summary>상자: 돈(이 값의 0.8~1.3배) / 큰돈 / 공격 스킬 / 회복 스킬 / 아이템. 확률은 <see cref="ChestWeights"/> 순서대로.</summary>
    public const float ChestMoney = 0.7f;
    public const float ChestJackpot = 2f;
    public const int ChestAttackSkill = 3;
    public const int ChestHealSkill = 1;
    public static readonly int[] ChestWeights = { 55, 10, 20, 15, 20 };

    /// <summary>행운 칸: 대박 / 행운 / 회복 / 꽝 / 불운(돈을 잃음) / 저주(체력을 잃음). 확률은 <see cref="LuckWeights"/> 순서대로.</summary>
    public const float LuckJackpot = 2.5f;
    public const float LuckMoney = 0.9f;
    public const float LuckLoseRatio = 0.12f;
    public const float LuckHurtRatio = 0.25f;
    public const float LuckHealRatio = 0.5f;
    public static readonly int[] LuckWeights = { 12, 30, 20, 18, 12, 8 };
    private const int LuckBadFrom = 4;      // 여기부터가 나쁜 일이다

    // 이벤트 칸의 선택지가 쓰는 값. 돈과 값은 모두 "일반 적 한 마리가 주는 돈"의 배수
    public const float EventTinyMoney = 0.3f;
    public const float EventSmallMoney = 0.6f;
    public const float EventGoodMoney = 1f;
    public const float EventBigMoney = 1.5f;
    /// <summary>이벤트에서 무언가를 살 때의 값. 아이템은 보통 것과 재질이 한 단계 좋은 것.</summary>
    public const float EventPrice = 0.6f;
    public const float EventGearPrice = 1.5f;
    public const float EventGoodGearPrice = 3.5f;
    /// <summary>떠돌이 대장장이는 집의 대장간 값의 이만큼만 받는다.</summary>
    public const float EventForgeDiscount = 0.6f;
    /// <summary>살짝 다칠 때와 크게 다칠 때, 조금 나을 때와 많이 나을 때 (최대 체력의 비율).</summary>
    public const float EventScratchRatio = 0.12f;
    public const float EventHurtRatio = 0.3f;
    public const float EventHealRatio = 0.25f;
    public const float EventBigHealRatio = 0.5f;
    /// <summary>운에 맡기는 선택지가 잘될 확률: 대체로 된다 / 반반 / 좀처럼 안 된다.</summary>
    public const float EventLikely = 0.65f;
    public const float EventEven = 0.5f;
    public const float EventUnlikely = 0.3f;
    public const int EventCombo = 4;

    /// <summary>달리거나 뛰어넘는 선택지가 잘될 확률. 그 층의 적보다 이속이 높을수록 잘된다.</summary>
    public static float EventSpeedChance(int mine, int enemy)
    {
        return Mathf.Clamp(0.5f + 0.06f * (mine - enemy), 0.2f, 0.9f);
    }

    public const float EventBetRatio = 0.2f;
    public const float EventBetWin = 0.45f;
    public const float EventBetPayout = 2.2f;
    public const float EventStealWin = 0.6f;
    public const int EventAttackSkill = 2;
    public const int EventHealSkill = 1;

    /// <summary>"한 마리 보상"의 scale 배를 돈으로. (목표 금액을 넘지 않는다)</summary>
    public static int RewardMoney(long unit, float scale)
    {
        double money = System.Math.Round(unit * (double)scale);
        if (money > GoalMoney) money = GoalMoney;
        return (int)System.Math.Max(1, money);
    }

    /// <summary>가중치 목록에서 하나를 고른다. roll 은 0~1 난수.</summary>
    public static int Pick(int[] weights, float roll)
    {
        int total = 0;
        for (int i = 0; i < weights.Length; i++) total += weights[i];

        float left = roll * total;
        for (int i = 0; i < weights.Length; i++)
        {
            left -= weights[i];
            if (left < 0f) return i;
        }
        return weights.Length - 1;
    }
    #endregion

    #region 집의 건물 (잠겨 있다가 열린다. 표는 Buildings, 하는 일은 HomeMenus)
    // 열리는 조건. 지금까지의 모든 판을 합쳐서 세고, 한 번 열리면 죽어도 열려 있다
    /// <summary>대자보와 훈련장: 잡은 적의 수.</summary>
    public const int OpenBoardKills = 3;
    public const int OpenTrainingKills = 10;
    /// <summary>대장간: 주운 아이템의 수.</summary>
    public const int OpenForgeGears = 5;
    /// <summary>도감: 만나 본 적의 종류.</summary>
    public const int OpenBookFoes = 6;
    /// <summary>오락실: 한 번에 가지고 있던 돈.</summary>
    public const int OpenArcadeMoney = 1000;

    /// <summary>훈련장: 연습 한 번에 덤비는 수와, 시험 한 번에 덤비는 수.</summary>
    public const int PracticeRings = 8;
    public const int ExamRings = 5;
    // 시험의 단계마다 완벽하게 막아야 하는 수. 통과할 때마다 능력치 하나가 상점의 한 단계만큼 오른다
    private static readonly int[] _examNeeds = { 1, 1, 2, 2, 3, 3, 4, 4 };
    private static readonly int[] _examRewards = { UpgradeAttack, UpgradeHealth, UpgradeDefence, UpgradeSpeed };

    public static int ExamCount { get { return _examNeeds.Length; } }
    public static int ExamNeed(int stage) { return _examNeeds[stage]; }
    /// <summary>그 단계를 통과하면 오르는 것 (강화의 번호).</summary>
    public static int ExamReward(int stage) { return _examRewards[stage % _examRewards.Length]; }
    /// <summary>시험의 고리는 이 레벨의 적만큼 빠르고 잘 속인다. 뒤의 단계는 보스처럼 덤빈다.</summary>
    public static int ExamLevel(int stage) { return 1 + stage * 3; }
    public static bool ExamLikeBoss(int stage) { return stage >= 5; }

    /// <summary>시험을 passed 단계까지 통과했을 때 그 강화가 몇 단계 오른 셈인지.</summary>
    public static int ExamSteps(int passed, int upgrade)
    {
        int steps = 0;
        for (int i = 0; i < passed && i < _examNeeds.Length; i++)
        {
            if (ExamReward(i) == upgrade) steps++;
        }
        return steps;
    }

    /// <summary>오락실: 걸 수 있는 돈 ("일반 적 한 마리가 주는 돈"의 배수).</summary>
    public static readonly float[] ArcadeStakes = { 0.5f, 1f, 2f };
    /// <summary>카드는 1부터 이 숫자까지다.</summary>
    public const int ArcadeCards = 9;
    /// <summary>맞히면 돈이 (나올 확률로 나눈 만큼 x 이 값) 배가 된다. 1 이면 공평하고, 작을수록 기계가 이긴다.</summary>
    public const float ArcadeReturn = 0.92f;
    /// <summary>한 판에서 이어서 맞힐 수 있는 횟수와, 적을 잡고 올 때마다 할 수 있는 판 수.</summary>
    public const int ArcadeRounds = 5;
    public const int ArcadePlays = 3;

    /// <summary>지금 카드에서 높다(낮다)를 맞히면 돈이 몇 배가 되는지. 맞힐 수 없으면 0. 같은 숫자는 지는 것이다.</summary>
    public static float ArcadeTimes(int card, bool higher)
    {
        int wins = higher ? ArcadeCards - card : card - 1;
        return wins > 0 ? ArcadeReturn * ArcadeCards / wins : 0f;
    }
    #endregion

    #region 퀘스트 (집의 대자보. 한 판 안에서만 이어진다)
    public const int QuestBoardSize = 3;

    public const int QuestKill = 0;
    public const int QuestBoss = 1;
    public const int QuestChest = 2;
    public const int QuestParry = 3;
    public const int QuestCoin = 4;
    public const int QuestAmbush = 5;       // 예전에는 "반격" 이었다. 저장된 반격 퀘스트는 기습으로 바뀐다
    public const int QuestDanger = 6;
    public const int QuestLuck = 7;
    public const int QuestTypeCount = 8;

    public const int QuestRewardMoney = 0;
    public const int QuestRewardAttackSkill = 1;
    public const int QuestRewardHealSkill = 2;

    /// <summary>
    /// 퀘스트 종류마다: 목표(최소, 최대), 보상 종류, 보상 양.
    /// 돈 보상의 양은 "일반 적 한 마리가 주는 돈"의 배수 x10 이다 (15 = 1.5배). 돈은 받을 때의 적 단계로 계산한다.
    /// </summary>
    private static readonly int[,] _quests =
    {
        { 4, 6, QuestRewardMoney, 15 },           // 적 처치
        { 1, 1, QuestRewardMoney, 40 },           // 보스 처치
        { 2, 3, QuestRewardAttackSkill, 4 },      // 상자 열기
        { 2, 3, QuestRewardHealSkill, 2 },        // 완벽 막기
        { 10, 16, QuestRewardMoney, 12 },         // 코인 줍기
        { 2, 3, QuestRewardMoney, 15 },           // 기습
        { 4, 5, QuestRewardMoney, 20 },           // 위험도 도달
        { 2, 2, QuestRewardAttackSkill, 3 },      // 행운 칸 쓰기
    };

    public static int QuestTargetMin(int type) { return _quests[type, 0]; }
    public static int QuestTargetMax(int type) { return _quests[type, 1]; }
    public static int QuestReward(int type) { return _quests[type, 2]; }
    public static int QuestAmount(int type) { return _quests[type, 3]; }
    #endregion

    #region 캐릭터 (번호는 RunData.character. 이름·설명·색은 Characters, 해금 기록은 Profile)
    public const int CharacterCount = 7;
    public const int CharMeng = 0;          // 맹그
    public const int CharStone = 1;         // 돌맹
    public const int CharSwift = 2;         // 날쌩이
    public const int CharRich = 3;          // 부자맨
    public const int CharLucky = 4;         // 레이첼 모건
    public const int CharBreaker = 5;       // 파괴하는 자
    public const int CharDark = 6;          // 검은 맹그

    /// <summary>맹그를 1로 본 공격력·체력의 배율, 더해지는 방어력·돈가치·이속. (강화로 오른 값까지 포함해서 곱한다)</summary>
    private static readonly float[] _charAttack = { 1f, 0.8f, 1f, 0.9f, 1f, 1.3f, 1.2f };
    private static readonly float[] _charHealth = { 1f, 1.3f, 0.8f, 1f, 1f, 1f, 0.7f };
    private static readonly int[] _charDefence = { 0, 2, 0, 0, 0, -2, 0 };
    private static readonly int[] _charMoneyValue = { 0, 0, 0, 1, 0, 0, 0 };
    private static readonly int[] _charSpeed = { 0, -2, 3, 0, 0, 0, 0 };

    public static float CharAttack(int character) { return _charAttack[character]; }
    public static float CharHealth(int character) { return _charHealth[character]; }
    public static int CharDefence(int character) { return _charDefence[character]; }
    public static int CharMoneyValue(int character) { return _charMoneyValue[character]; }
    public static int CharSpeed(int character) { return _charSpeed[character]; }

    // 특성
    /// <summary>돌맹: 막기(조금 이른 패링)에 성공했을 때 받는 피해의 비율.</summary>
    public const float StoneGuardRatio = 0.35f;
    /// <summary>날쌩이: 기습으로 시작한 전투의 첫 공격에 곱해지는 값.</summary>
    public const float SwiftAmbushMultiplier = 2f;
    /// <summary>날쌩이: 도망칠 때 잃는 돈이 이만큼 나뉜다.</summary>
    public const int SwiftRunDivisorScale = 2;
    /// <summary>부자맨: 코인 하나의 값에 곱해지는 값.</summary>
    public const float RichCoinMultiplier = 1.5f;
    /// <summary>레이첼 모건: 행운 칸의 나쁜 결과(불운·저주)가 나올 가중치에 곱해지는 값.</summary>
    public const float LuckyBadScale = 0.5f;
    /// <summary>레이첼 모건: 상자에서 큰돈이 나올 가중치에 곱해지는 값.</summary>
    public const int LuckyChestJackpotScale = 2;
    /// <summary>파괴하는 자: 체력이 바닥일 때 더해지는 공격력의 비율. 체력이 가득이면 0, 그 사이는 잃은 체력에 비례한다.</summary>
    public const float BreakerLowHealthBonus = 0.5f;
    /// <summary>검은 맹그: 콤보의 상한과, 맞았을 때 남는 콤보의 비율.</summary>
    public const int DarkComboMax = 15;
    public const float DarkComboKeep = 0.5f;

    /// <summary>파괴하는 자의 지금 공격력 (잃은 체력만큼 오른다).</summary>
    public static int BreakerAttack(int attack, int health, int maxHealth)
    {
        float lost = 1f - Mathf.Clamp01(health / (float)Mathf.Max(1, maxHealth));
        return Mathf.RoundToInt(attack * (1f + BreakerLowHealthBonus * lost));
    }

    /// <summary>그 캐릭터가 상자를 열 때의 가중치.</summary>
    public static int[] ChestWeightsFor(int character)
    {
        if (character != CharLucky) return ChestWeights;
        return new[] { ChestWeights[0], ChestWeights[1] * LuckyChestJackpotScale, ChestWeights[2], ChestWeights[3], ChestWeights[4] };
    }

    /// <summary>그 캐릭터가 행운 칸을 쓸 때의 가중치. luck: 나쁜 일이 그만큼 덜 나온다 (아이템의 능력. 0.2 = 20%).</summary>
    public static int[] LuckWeightsFor(int character, float luck)
    {
        const int Fine = 100;       // 작은 차이가 반올림에 묻히지 않게 키워서 센다
        int[] weights = new int[LuckWeights.Length];
        float bad = (character == CharLucky ? LuckyBadScale : 1f) * (1f - luck);
        for (int i = 0; i < weights.Length; i++) weights[i] = Mathf.RoundToInt(LuckWeights[i] * Fine * (i >= LuckBadFrom ? bad : 1f));
        return weights;
    }

    // 해금 조건 (맹그는 처음부터 쓸 수 있다)
    public const int UnlockParries = 25;            // 돌맹: 완벽한 패링 (누적)
    public const int UnlockAmbushes = 15;           // 날쌩이: 기습으로 시작한 전투 (누적)
    public const int UnlockMoney = 50000;           // 부자맨: 한 판에서 가진 돈
    public const int UnlockLuckJackpots = 3;        // 레이첼 모건: 행운 칸의 대박 (누적)
    public const int UnlockBossDanger = 5;          // 파괴하는 자: 이 위험도에서 보스 처치
    public const int UnlockClears = 1;              // 검은 맹그: 클리어
    #endregion

    #region 콤보 (때리기·완벽 막기·철벽의 반격마다 +1. 그대로 맞으면 0. 전투가 끝나도 남고, 걸어 다니면 시간이 지나 사라진다)
    public const int ComboMax = 10;
    /// <summary>콤보 1마다 내가 주는 피해가 이만큼 늘어난다.</summary>
    public const float ComboDamagePerStack = 0.05f;
    /// <summary>전투 밖에서 콤보가 남아 있는 시간(초). 걸어 다닐 수 있는 동안에만 흐른다.</summary>
    public const float ComboFieldTime = 30f;

    public static float ComboScale(int combo)
    {
        return 1f + ComboDamagePerStack * combo;
    }
    #endregion

    #region 전용 커맨드 (캐릭터마다 둘. 콤보를 써서 쓴다. 스킬 수는 줄지 않고, 콤보도 쌓이지 않는다)
    public const int CommandCount = 2;
    /// <summary>그 캐릭터로 적을 이만큼 잡아야 커맨드가 열린다 (숙련. 죽어도 남는다).</summary>
    private static readonly int[] _commandKills = { 2, 12 };
    /// <summary>커맨드가 쓰는 콤보. [캐릭터, 첫째·둘째]</summary>
    private static readonly int[,] _commandCost =
    {
        { 2, 5 },       // 맹그: 박치기, 맹그러시
        { 2, 4 },       // 돌맹: 밀치기, 철벽
        { 2, 5 },       // 날쌩이: 연속 찌르기, 그림자 베기
        { 2, 5 },       // 부자맨: 동전 던지기, 황금 폭탄
        { 2, 5 },       // 레이첼 모건: 주사위, 잭팟
        { 2, 6 },       // 파괴하는 자: 분노, 폭주
        { 3, 8 },       // 검은 맹그: 암흑 박치기, 종말
    };

    public static int CommandKills(int slot) { return _commandKills[slot]; }
    public static int CommandCost(int character, int slot) { return _commandCost[character, slot]; }

    // 맹그
    public const float HeadbuttMultiplier = 1.6f;
    public const int RushHits = 3;
    public const float RushMultiplier = 0.7f;
    // 돌맹: 밀치기는 보통 피해 + 다음 적 공격이 약해진다. 철벽은 다음 적 공격을 막고 저절로 반격한다
    public const float ShoveMultiplier = 1f;
    public const float ShoveWeaken = 0.5f;
    // 날쌩이: 그림자 베기는 적의 방어력을 무시한다
    public const int TwinHits = 2;
    public const float TwinMultiplier = 0.6f;
    public const float ShadowMultiplier = 2f;
    // 부자맨: 돈을 쓴다 ("일반 적 한 마리가 주는 돈"의 배수)
    public const float CoinTossCost = 0.3f;
    public const float CoinTossMultiplier = 1.5f;
    public const float GoldBombCost = 1f;
    public const float GoldBombMultiplier = 3f;
    // 레이첼 모건
    public const float DiceMin = 0.5f;
    public const float DiceMax = 2.5f;
    public const float JackpotChance = 1f / 3f;
    public const float JackpotMultiplier = 4f;
    // 파괴하는 자: 분노는 최대 체력의 일부를 쓴다. 폭주는 이번 공격부터 내 차례 몇 번 동안 이어진다
    public const float RageHealthCost = 0.1f;
    public const float RageMultiplier = 2f;
    public const int FrenzyTurns = 3;
    public const float FrenzyBonus = 0.5f;
    // 검은 맹그: 암흑 박치기는 준 피해의 일부만큼 회복한다
    public const float DarkButtMultiplier = 2f;
    public const float DarkButtHeal = 0.25f;
    public const float DoomMultiplier = 4f;

    /// <summary>돈을 쓰는 커맨드의 값.</summary>
    public static int CommandMoney(long unit, float scale)
    {
        return (int)System.Math.Max(1, System.Math.Min(GoalMoney, System.Math.Round(unit * (double)scale)));
    }
    #endregion

    #region 맹파워 수치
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
    public const float LifeStealRatio = 0.15f;
    public const float TrinityBonus = 0.4f;
    public const int SaleDivisor = 2;

    /// <summary>미다스의 추가 피해 비율(0~1).</summary>
    public static float MidasRatio(int money)
    {
        return Mathf.Sqrt(Mathf.Clamp01(money / (float)MidasFullMoney));
    }
    #endregion
}
