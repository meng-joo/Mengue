/// <summary>
/// 맹파워(뽑기로만 얻는 특수 능력 20가지)의 번호와 설명 글. 번호는 RandomGacha.items 의 순서다.
/// 적이 떨어뜨리는 무기·투구·갑옷은 이것이 아니라 <see cref="Gear"/> 다 (2027-01 사용자의 요청으로 나눴다. 그 전에는 이것을 "아이템" 이라고 불렀다).
/// 설명의 숫자는 GameBalance 의 값으로 만들기 때문에 수치를 바꾸면 설명도 같이 바뀐다.
/// 실제 효과는 GameManager.Recalculate 와 SkillUI(전투)에 있다.
/// </summary>
public static class ItemInfo
{
    public const int Dagger = 0;        // 유용한 단검
    public const int Fate = 1;          // 운명
    public const int Critical = 2;      // 치명타
    public const int HealthUp = 3;      // 체력 증가
    public const int Quick = 4;         // 신속함
    public const int ShieldSkin = 5;    // 방패 피부
    public const int Bag = 6;           // 쓸만한 가방
    public const int Bubble = 7;        // 버블버블
    public const int EagleEye = 8;      // 독수리눈
    public const int Midas = 9;         // 미다스의 힘
    public const int Poison = 10;       // 독
    public const int Reflect = 11;      // 너도 아플걸?
    public const int GoldRush = 12;     // 골드러쉬
    public const int Dodge = 13;        // 전방100m
    public const int GiantSlayer = 14;  // 강강약약
    public const int LifeSteal = 15;    // 피해흡혈
    public const int Trinity = 16;      // Trinity
    public const int Sale = 17;         // 바겐세일
    public const int DemiGod = 18;      // 데미갓
    public const int TheKing = 19;      // 던전의 지배자

    /// <summary>맹파워의 수.</summary>
    public const int Count = 20;

    private static readonly string[] _fateStatName = { "공격력", "방어력", "체력" };

    public static string FateStatName(int fateStat)
    {
        return fateStat >= 0 && fateStat < _fateStatName.Length ? _fateStatName[fateStat] : "";
    }

    /// <summary>맹파워의 설명. 모르는 번호면 fallback(씬에 적혀 있는 글)을 그대로 돌려준다.</summary>
    public static string Describe(int item, string fallback)
    {
        switch (item)
        {
            case Dagger: return $"공격력이 {Percent(GameBalance.DaggerAttack)}% 올라간다";
            case Fate:
                {
                    RunData run = GameManager.Run;
                    string text = $"공격력, 방어력, 체력 중 하나가 {Percent(GameBalance.FateBonus)}% 올라간다";
                    if (run != null && run.fateStat >= 0) text += $"\n(이번에는 {FateStatName(run.fateStat)})";
                    return text;
                }
            case Critical: return $"{Percent(GameBalance.CriticalChance)}% 확률로 {GameBalance.CriticalMultiplier:0.#}배 세게 때린다";
            case HealthUp: return $"최대 체력이 {Percent(GameBalance.HealthUpBonus)}% 올라간다";
            case Quick: return $"도망칠 때 잃는 돈이 1/{GameBalance.RunDivisor}에서 1/{GameBalance.RunDivisorQuick}로 줄어든다";
            case ShieldSkin: return $"방어력이 {Percent(GameBalance.ShieldSkinDefence)}% 올라간다";
            case Bag: return $"공격 스킬 {GameBalance.SkillLimitWithBag}개, 회복 스킬 {GameBalance.HealSkillLimitWithBag}개까지 들고 다닐 수 있다";
            case Bubble: return "전투마다 적의 첫 공격을 비눗방울이 막아 준다";
            case EagleEye: return "더 넓게 볼 수 있다";
            case Midas: return $"가진 돈이 많을수록 세게 때린다 (${GameBalance.MidasFullMoney:N0}이면 2배)";
            case Poison: return $"{Percent(GameBalance.PoisonChance)}% 확률로 적에게 독을 걸어, 내가 받는 피해를 {Percent(1f - GameBalance.PoisonDamageMultiplier)}% 줄인다";
            case Reflect: return $"받은 피해의 {Percent(GameBalance.ReflectRatio)}%를 적에게 돌려준다";
            case GoldRush: return "동굴의 코인이 더 빨리, 더 많이 나온다";
            case Dodge: return $"{Percent(GameBalance.DodgeChance)}% 확률로 적의 공격을 피한다";
            case GiantSlayer: return $"나보다 최대 체력이 많은 적을 {GameBalance.GiantSlayerMultiplier:0.#}배 세게 때린다";
            case LifeSteal: return $"준 피해의 {Percent(GameBalance.LifeStealRatio)}%만큼 체력을 회복한다";
            case Trinity: return $"공격력, 방어력, 체력이 모두 {Percent(GameBalance.TrinityBonus)}% 올라간다";
            case Sale: return $"상점의 모든 것이 {Percent(1f - 1f / GameBalance.SaleDivisor)}% 싸진다";
            case DemiGod: return "전투마다 한 번, 쓰러질 공격을 맞아도 체력 1로 버틴다";
            case TheKing: return "스킬과 회복약이 공짜다";
            default: return fallback;
        }
    }

    private static int Percent(float ratio)
    {
        return UnityEngine.Mathf.RoundToInt(ratio * 100f);
    }
}
