using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 한 판의 진행 상황(Run)과 거기서 계산한 능력치, 맹파워와 아이템의 효과를 들고 있는 곳.
/// 메인 게임 씬이 열릴 때마다 Run 을 새로 만들기 때문에(이어하기면 저장된 것을 받는다)
/// 죽거나 엔딩을 본 뒤에 이전 판의 값이 남지 않는다.
/// </summary>
[DefaultExecutionOrder(-100)]
public class GameManager : MonoBehaviour
{
    public static GameManager instance;

    public static bool _isGacha = false, _isStoresetting = false;

    #region 낀 맹파워의 효과 (Recalculate 가 켜고 끈다)
    public static bool passive_Critical = false;
    public static bool passive_Bouble = false;
    public static bool passive_Midas = false;
    public static bool passive_Poison = false;
    public static bool passive_Reflect = false;
    public static bool passive_David = false;
    public static bool passive_Boold = false;
    public static bool passive_DemiGod = false;
    public static bool passive_TheKing = false;
    public static bool passive_Quick = false;
    public static bool passive_Bag = false;
    public static bool passive_EagleEye = false;
    public static bool passive_GoldRush = false;
    public static bool passive_Dodge = false;
    public static bool passive_Sale = false;
    #endregion

    #region 진행 상황과 계산된 능력치
    /// <summary>지금 하고 있는 판.</summary>
    public static RunData Run;
    /// <summary>이어하기로 들어올 때, 씬을 부르기 전에 넣어 두는 저장 내용.</summary>
    public static RunData PendingRun;
    /// <summary>새 판이라 아직 캐릭터를 고르지 않았다. (<see cref="CharacterSelect"/> 가 뜨고, 고른 뒤에 집이 깔린다)</summary>
    public static bool PickPending;

    public static int Attack;
    public static int MaxHealth;
    public static int Defence;
    /// <summary>이속: 동굴에서 걷는 빠르기이고, 적과 견주어 누가 먼저 때릴지를 정한다.</summary>
    public static int Speed;
    public static int MoneyValue;
    #endregion

    #region 낀 아이템(무기·투구·갑옷)의 특수 능력
    private static readonly float[] _gearPower = new float[(int)GearPower.Coward + 1];      // 능력마다 낀 것들의 합 (Recalculate 가 채운다)

    /// <summary>낀 아이템들의 그 특수 능력을 더한 것 (0.2 = 20%). 없으면 0.</summary>
    public static float GearBonus(GearPower power)
    {
        return Mathf.Min(GameBalance.GearPowerMax(power), _gearPower[(int)power]);
    }
    #endregion

    [SerializeField]
    public List<BlockInformation> blockInfo = new List<BlockInformation>();

    [Header("기본 데이터")]
    public PlayerDataSO playerData;
    public EnemyDataSO commonEnemyData;
    public EnemyDataSO bossEnemyData;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        instance = null;
        Run = null;
        PendingRun = null;
        PickPending = false;
        _isGacha = false;
        _isStoresetting = false;
    }

    private void Awake()
    {
        instance = this;
        _isGacha = false;
        _isStoresetting = false;
        Floor = 0;
        BattleSpeed.Apply(false);
        PlayerBehave._playerState = PlayerBehave.PlayerState.NONE;

        if (playerData == null)
        {
            PlayerBehave player = FindAnyObjectByType<PlayerBehave>(FindObjectsInactive.Include);
            if (player != null) playerData = player._playerDataSo;
        }

        PickPending = PendingRun == null;
        Run = PendingRun != null ? PendingRun : RunData.CreateNew(playerData);
        PendingRun = null;
        SaveGame.Suspended = false;
        if (string.IsNullOrEmpty(Run.started)) Run.started = PlayLog.Now;
        Quests.Fill(Run);
        Combo.Reset();

        if (PickPending) Run.character = Profile.Data.lastCharacter;
        Recalculate();
        if (PickPending) Run.health = MaxHealth;
    }

    /// <summary>이번 판의 캐릭터를 정한다 (판을 시작할 때 한 번). 능력치를 다시 계산하고 체력을 가득 채운다.</summary>
    public static void SetCharacter(int character)
    {
        if (!Profile.IsUnlocked(character)) character = GameBalance.CharMeng;

        Run.character = character;
        Profile.SetLastCharacter(character);
        PickPending = false;

        Recalculate();
        Run.health = MaxHealth;
        if (PlayerBehave.instance != null) PlayerBehave.instance.ApplyCharacter();
    }

    #region 능력치 계산
    /// <summary>
    /// 강화 단계와 낀 맹파워·아이템으로 능력치와 특수 효과를 다시 계산한다.
    /// 강화를 사거나 바꿔 낀 뒤에는 반드시 부른다. (PlayerBehave.PassiveApply 가 대신 불러 준다)
    /// </summary>
    public static void Recalculate()
    {
        RunData run = Run;
        PlayerDataSO start = instance.playerData;

        float attackBonus = 0f, healthBonus = 0f, defenceBonus = 0f;

        passive_Critical = passive_Bouble = passive_Midas = passive_Poison = passive_Reflect = false;
        passive_David = passive_Boold = passive_DemiGod = passive_TheKing = false;
        passive_Quick = passive_Bag = passive_EagleEye = passive_GoldRush = passive_Dodge = passive_Sale = false;

        for (int i = 0; i < run.equipped.Length; i++)
        {
            switch (run.equipped[i])
            {
                case ItemInfo.Dagger: attackBonus += GameBalance.DaggerAttack; break;
                case ItemInfo.Fate:
                    if (run.fateStat == 0) attackBonus += GameBalance.FateBonus;
                    else if (run.fateStat == 1) defenceBonus += GameBalance.FateBonus;
                    else if (run.fateStat == 2) healthBonus += GameBalance.FateBonus;
                    break;
                case ItemInfo.Critical: passive_Critical = true; break;
                case ItemInfo.HealthUp: healthBonus += GameBalance.HealthUpBonus; break;
                case ItemInfo.Quick: passive_Quick = true; break;
                case ItemInfo.ShieldSkin: defenceBonus += GameBalance.ShieldSkinDefence; break;
                case ItemInfo.Bag: passive_Bag = true; break;
                case ItemInfo.Bubble: passive_Bouble = true; break;
                case ItemInfo.EagleEye: passive_EagleEye = true; break;
                case ItemInfo.Midas: passive_Midas = true; break;
                case ItemInfo.Poison: passive_Poison = true; break;
                case ItemInfo.Reflect: passive_Reflect = true; break;
                case ItemInfo.GoldRush: passive_GoldRush = true; break;
                case ItemInfo.Dodge: passive_Dodge = true; break;
                case ItemInfo.GiantSlayer: passive_David = true; break;
                case ItemInfo.LifeSteal: passive_Boold = true; break;
                case ItemInfo.Trinity:
                    attackBonus += GameBalance.TrinityBonus;
                    healthBonus += GameBalance.TrinityBonus;
                    defenceBonus += GameBalance.TrinityBonus;
                    break;
                case ItemInfo.Sale: passive_Sale = true; break;
                case ItemInfo.DemiGod: passive_DemiGod = true; break;
                case ItemInfo.TheKing: passive_TheKing = true; break;
            }
        }

        // 아이템: 능력치는 그대로 더하고(캐릭터의 배율은 걸리지 않고, 맹파워의 %는 걸린다) 특수 능력은 종류마다 모은다
        int gearAttack = 0, gearHealth = 0, gearDefence = 0, gearSpeed = 0;
        System.Array.Clear(_gearPower, 0, _gearPower.Length);
        for (int i = 0; i < run.gearWorn.Length; i++)
        {
            int code = run.gearWorn[i];
            GearInfo gear = Gear.Info(code);
            if (gear == null) continue;

            gearAttack += Gear.Attack(code);
            gearHealth += Gear.Health(code);
            gearDefence += Gear.Defence(code);
            gearSpeed += Gear.Speed(code);
            _gearPower[(int)gear.power] += gear.value * 0.01f;
        }

        // 캐릭터: 공격력·체력은 배율, 방어력·돈가치·이속은 더한다
        int who = Characters.IsValid(run.character) ? run.character : GameBalance.CharMeng;

        float baseAttack = (start.playerAttack + GameBalance.AttackPerLevel * Steps(run, GameBalance.UpgradeAttack)) * GameBalance.CharAttack(who) + gearAttack;
        float baseHealth = (start.playerHealth + GameBalance.HealthPerLevel * Steps(run, GameBalance.UpgradeHealth)) * GameBalance.CharHealth(who) + gearHealth;
        int baseDefence = Mathf.Max(0, start.playerDefence + GameBalance.DefencePerLevel * Steps(run, GameBalance.UpgradeDefence) + GameBalance.CharDefence(who)) + gearDefence;

        Attack = Mathf.Max(1, Mathf.RoundToInt(baseAttack * (1f + attackBonus)));
        MaxHealth = Mathf.Max(1, Mathf.RoundToInt(baseHealth * (1f + healthBonus)));
        Defence = Mathf.RoundToInt(baseDefence * (1f + defenceBonus));
        Speed = Mathf.Max(1, start.playerSpeed + GameBalance.SpeedPerLevel * Steps(run, GameBalance.UpgradeSpeed) + GameBalance.CharSpeed(who) + gearSpeed);
        MoneyValue = start.moneyValue + GameBalance.CharMoneyValue(who) + GameBalance.MoneyValuePerLevel * run.upgradeLevel[GameBalance.UpgradeMoney];

        // 최대 체력이 줄어드는 쪽으로 바꿔 꼈으면 지금 체력도 거기에 맞춘다 (늘어날 때는 그대로)
        if (run.health > MaxHealth) run.health = MaxHealth;
    }

    // 상점에서 올린 단계 + 훈련장의 시험으로 올린 단계
    private static int Steps(RunData run, int upgrade)
    {
        return run.upgradeLevel[upgrade] + GameBalance.ExamSteps(run.training, upgrade);
    }

    /// <summary>그 스킬을 몇 개까지 가질 수 있는지. 회복 스킬은 공격 스킬보다 적다.</summary>
    public static int SkillLimit(int skill)
    {
        if (skill == GameBalance.SkillHeal) return passive_Bag ? GameBalance.HealSkillLimitWithBag : GameBalance.HealSkillLimit;
        return passive_Bag ? GameBalance.SkillLimitWithBag : GameBalance.SkillLimit;
    }

    public static int RunDivisor
    {
        get
        {
            int divisor = passive_Quick ? GameBalance.RunDivisorQuick : GameBalance.RunDivisor;
            return Characters.Current == GameBalance.CharSwift ? divisor * GameBalance.SwiftRunDivisorScale : divisor;
        }
    }

    /// <summary>지금 도망치면 잃는 돈.</summary>
    public static int RunAwayCost
    {
        get { return Mathf.RoundToInt(GameBalance.RunAwayCost(Run.money, RunDivisor) * (1f - GearBonus(GearPower.Coward))); }
    }

    /// <summary>지금 이 순간의 공격력. 파괴하는 자는 잃은 체력만큼 오른다. 전투의 피해 계산은 이 값을 쓴다.</summary>
    public static int AttackNow
    {
        get { return Characters.Current == GameBalance.CharBreaker ? GameBalance.BreakerAttack(Attack, Run.health, MaxHealth) : Attack; }
    }

    /// <summary>전용 커맨드를 쓸 때 콤보 말고 더 드는 돈 (부자맨만 든다. 나머지는 0).</summary>
    public static int CommandPrice(int slot)
    {
        if (Characters.Current != GameBalance.CharRich) return 0;
        return GameBalance.CommandMoney(RewardUnit, slot == 0 ? GameBalance.CoinTossCost : GameBalance.GoldBombCost);
    }

    /// <summary>막기(조금 이른 패링)에 성공했을 때 받는 피해의 비율.</summary>
    public static float GuardRatio
    {
        get { return (Characters.Current == GameBalance.CharStone ? GameBalance.StoneGuardRatio : GameBalance.ParryGoodDamageRatio) * (1f - GearBonus(GearPower.Guard)); }
    }

    /// <summary>내가 때릴 때 계산에 들어가는 적의 방어력 (아이템이 일부를 무시하게 한다).</summary>
    public static int PiercedDefence(Enemy enemy)
    {
        return Mathf.RoundToInt(enemy.Defence * (1f - GearBonus(GearPower.Pierce)));
    }

    public static float CriticalChance
    {
        get { return (passive_Critical ? GameBalance.CriticalChance : 0f) + GearBonus(GearPower.Critical); }
    }

    public static float DodgeChance
    {
        get { return (passive_Dodge ? GameBalance.DodgeChance : 0f) + GearBonus(GearPower.Dodge); }
    }

    /// <summary>맞았을 때 받은 피해 중 적에게 돌려주는 비율.</summary>
    public static float ReflectRatio
    {
        get { return (passive_Reflect ? GameBalance.ReflectRatio : 0f) + GearBonus(GearPower.Thorns); }
    }
    #endregion

    #region 적의 지금 단계
    /// <summary>상점에서 올린 적의 레벨. 상점의 값들이 이것을 따른다.</summary>
    public static int EnemyLevel
    {
        get { return Run.upgradeLevel[GameBalance.UpgradeEnemy]; }
    }

    /// <summary>지금 있는 층. 집이면 0, 지하 1층이면 1. (Setting 이 바꾼다)</summary>
    public static int Floor { get; set; }

    /// <summary>지금 있는 층에서 만나는 적의 레벨. 깊을수록 높다. 집에서는 상점의 레벨 그대로다.</summary>
    public static int FieldLevel
    {
        get { return EnemyLevel + Mathf.Max(0, Floor - 1) * GameBalance.FloorLevels; }
    }

    /// <summary>지금 있는 층의 일반 적이 주는 돈(돈가치를 곱하기 전). 스킬·회복약·코인 값의 기준.</summary>
    public static int EnemyMoneyNow
    {
        get { return Mathf.RoundToInt(instance.commonEnemyData.Money(FieldLevel) * GameBalance.FloorReward(Floor)); }
    }

    public static int CoinValue
    {
        get
        {
            float scale = (Characters.Current == GameBalance.CharRich ? GameBalance.RichCoinMultiplier : 1f) * (1f + GearBonus(GearPower.CoinMoney));
            return Mathf.RoundToInt(GameBalance.CoinValue(MoneyValue, EnemyMoneyNow) * scale);
        }
    }

    /// <summary>지금 단계의 일반 적 한 마리를 잡으면 받는 돈. 상자·행운·이벤트·퀘스트 보상의 기준.</summary>
    public static long RewardUnit
    {
        get { return (long)MoneyValue * EnemyMoneyNow; }
    }

    /// <summary>그 적을 잡으면 받는 돈.</summary>
    public static int RewardOf(Enemy enemy)
    {
        return GameBalance.RewardMoney((long)MoneyValue * enemy.Money, 1f + GearBonus(GearPower.HuntMoney));
    }
    #endregion

    #region 돈
    /// <summary>상점 가격에 할인(맹파워 '바겐세일'과 아이템의 능력)을 적용한다.</summary>
    public static int Discount(int price)
    {
        float cut = GearBonus(GearPower.Sale);
        if (!passive_Sale && cut <= 0f) return price;

        if (passive_Sale) price /= GameBalance.SaleDivisor;
        return Mathf.Max(1, Mathf.RoundToInt(price * (1f - cut)));
    }

    public static void AddMoney(int amount)
    {
        long money = (long)Run.money + amount;
        if (money > int.MaxValue) money = int.MaxValue;
        if (money < 0) money = 0;
        Run.money = (int)money;
        if (Run.money > Run.bestMoney) Run.bestMoney = Run.money;
        if (amount > 0) Profile.ReportMoney(Run.money);
    }

    public static bool ReachedGoal
    {
        get { return Run.money >= GameBalance.GoalMoney; }
    }

    public static void Heal(int amount)
    {
        Run.health = Mathf.Min(MaxHealth, Run.health + Mathf.Max(0, amount));
    }

    /// <summary>그만큼 회복한다 (조금씩 다르게 찬다. 아이템이 늘려 줄 수 있다). 실제로 찬 양을 돌려준다.</summary>
    public static int HealAbout(float amount)
    {
        int before = Run.health;
        Heal(GameBalance.Vary(amount * (1f + GearBonus(GearPower.HealUp))));
        return Run.health - before;
    }

    /// <summary>최대 체력의 ratio 만큼 회복한다. 실제로 찬 양을 돌려준다.</summary>
    public static int HealByRatio(float ratio)
    {
        return HealAbout(MaxHealth * ratio);
    }
    #endregion

    #region 특수 블록 (상점, 계단, 설정, 집의 건물들, 동굴의 상자·행운·이벤트·보스 칸, 아래층 계단)
    public BlockInformation SetSpecialBlock(Vector3 pos, string name)
    {
        BlockInformation _blockInfo = new BlockInformation();

        if (name == "Store") _blockInfo.isStore = true;
        else if (name == "Common_Enemy") _blockInfo.isCommon_Enemy = true;
        else if (name == "Boss") _blockInfo.is_Boss = true;
        else if (name == "Stair") _blockInfo.is_Stair = true;
        else if (name == "Setting") _blockInfo.is_Setting = true;
        else if (name == "Quest") _blockInfo.is_Quest = true;
        else if (name == "Chest") _blockInfo.is_Chest = true;
        else if (name == "Luck") _blockInfo.is_Luck = true;
        else if (name == "Event") _blockInfo.is_Event = true;

        _blockInfo._x = Mathf.RoundToInt(pos.x);
        _blockInfo._z = Mathf.RoundToInt(pos.z);

        blockInfo.Add(_blockInfo);
        return _blockInfo;
    }

    public void RemoveSpecialBlock(BlockInformation block)
    {
        blockInfo.Remove(block);
    }

    /// <summary>그 칸에 있는 특수 블록. 없으면 null.</summary>
    public BlockInformation FindBlock(int x, int z)
    {
        for (int i = 0; i < blockInfo.Count; i++)
        {
            if (blockInfo[i]._x == x && blockInfo[i]._z == z) return blockInfo[i];
        }
        return null;
    }
    #endregion
}
