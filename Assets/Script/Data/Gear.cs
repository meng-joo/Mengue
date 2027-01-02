using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 아이템이 하나씩 가진 특수 능력. 번호는 아이템 표의 "능력" 번호와 같다 (이미 있는 번호는 바꾸지 않는다).
/// 낀 것들의 값을 더한 것이 <see cref="GameManager.GearBonus"/> 이고, 효과가 끼어드는 곳마다 그것을 부른다.
/// </summary>
public enum GearPower
{
    None = 0,
    CoinMoney = 1,      // 줍는 돈
    HuntMoney = 2,      // 싸워서 번 돈
    ChestMoney = 3,     // 상자에서 나온 돈
    QuestMoney = 4,     // 퀘스트로 받는 돈
    Sale = 5,           // 상점 값
    GoodLuck = 6,       // 행운 칸의 나쁜 일
    Finder = 7,         // 적이 아이템을 떨어뜨릴 확률
    CoinRain = 8,       // 코인이 나오는 빠르기
    Critical = 9,       // 치명타 확률
    Pierce = 10,        // 적의 방어력을 무시한다
    Ambush = 11,        // 기습한 첫 공격
    FirstHit = 12,      // 싸움의 첫 공격
    BossHit = 13,       // 보스에게 주는 피해
    ComboHit = 14,      // 콤보 1마다 피해
    CommandHit = 15,    // 필살기 피해
    LowHealth = 16,     // 체력이 절반 아래일 때의 피해
    FullHealth = 17,    // 체력이 가득할 때의 피해
    Payback = 18,       // 완벽 막기를 한 다음 공격
    Guard = 19,         // 막았을 때 받는 피해
    BossArmor = 20,     // 보스에게 받는 피해
    Dodge = 21,         // 피할 확률
    Thorns = 22,        // 맞으면 돌려주는 피해
    LifeSteal = 23,     // 준 피해만큼 회복
    KillHeal = 24,      // 적을 잡으면 회복
    HealUp = 25,        // 회복하는 양
    Quiet = 26,         // 적이 늦게 알아챈다
    Slippery = 27,      // 적이 빨리 지친다
    Coward = 28,        // 도망칠 때 잃는 돈
}

/// <summary>아이템 표의 한 줄.</summary>
public class GearInfo
{
    public int id;
    /// <summary>끼는 자리. <see cref="Gear.Weapon"/>, <see cref="Gear.Helmet"/>, <see cref="Gear.Armor"/>.</summary>
    public int slot;
    /// <summary>재질의 단계. 1(나무) ~ 8(맹).</summary>
    public int tier;
    /// <summary>모양의 이름. 그림은 <see cref="GearArt"/> 가 이 이름으로 찾는다.</summary>
    public string shape;
    public string name;
    public int attack, health, defence, speed;
    public GearPower power;
    /// <summary>특수 능력의 세기 (%).</summary>
    public int value;
}

/// <summary>
/// 아이템 (무기·투구·갑옷). 적이 떨어뜨리거나 상자·이벤트에서 나온다. 종류마다 하나씩 끼고, 능력치를 올려 주면서 특수 능력을 하나씩 가진다.
/// 뽑기로만 얻는 맹파워(<see cref="ItemInfo"/>)와는 다른 것이다.
///  - 무엇이 있는지는 코드가 아니라 표(Assets/Resources/Gear.txt)에 있다. 사람이 고치는 것은 기획/MENGUE_아이템표.xlsx 이고, Tools/gear_table.py 가 그것을 이 표로 바꾼다
///  - 가진 아이템 하나는 숫자 하나(code)다: 표의 번호 x 10 + 대장간에서 강화한 횟수. 한 판의 상태(RunData)와 저장에는 이 숫자만 들어간다
///  - 확률과 공식은 GameBalance 의 "아이템" 구역, 특수 능력의 효과는 그것이 끼어드는 곳(GameManager, SkillUI, SpecialTiles ...)에 있다
/// </summary>
public static class Gear
{
    public const int Weapon = 0;
    public const int Helmet = 1;
    public const int Armor = 2;
    public const int SlotCount = 3;
    public const int TierCount = 8;
    private const int CodeStep = 10;
    private const string ResourceName = "Gear";

    private static readonly string[] _slotNames = { "무기", "투구", "갑옷" };

    #region 표 읽기
    private static Dictionary<int, GearInfo> _items;
    private static List<GearInfo>[] _lists;         // 자리 x 단계
    private static readonly string[] _tierNames = new string[TierCount + 1];
    private static readonly Color[] _tierColors = new Color[TierCount + 1];
    private static readonly Dictionary<int, string> _powerTexts = new Dictionary<int, string>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        _items = null;
    }

    private static void Load()
    {
        if (_items != null) return;

        _items = new Dictionary<int, GearInfo>();
        _powerTexts.Clear();
        _lists = new List<GearInfo>[SlotCount * TierCount];
        for (int i = 0; i < _lists.Length; i++) _lists[i] = new List<GearInfo>();

        TextAsset table = Resources.Load<TextAsset>(ResourceName);
        if (table == null)
        {
            Debug.LogError("아이템 표가 없다: Assets/Resources/Gear.txt");
            return;
        }

        string[] lines = table.text.Split('\n');
        for (int i = 0; i < lines.Length; i++)
        {
            string[] cell = lines[i].TrimEnd('\r').Split('\t');
            if (cell[0] == "T")
            {
                int tier = int.Parse(cell[1]);
                _tierNames[tier] = cell[2];
                ColorUtility.TryParseHtmlString("#" + cell[3], out _tierColors[tier]);
            }
            else if (cell[0] == "P")
            {
                _powerTexts[int.Parse(cell[1])] = cell[3];
            }
            else if (cell[0] == "I")
            {
                GearInfo info = new GearInfo();
                info.id = int.Parse(cell[1]);
                info.slot = int.Parse(cell[2]);
                info.tier = int.Parse(cell[3]);
                info.shape = cell[4];
                info.name = cell[5];
                info.attack = int.Parse(cell[6]);
                info.health = int.Parse(cell[7]);
                info.defence = int.Parse(cell[8]);
                info.speed = int.Parse(cell[9]);
                info.power = (GearPower)int.Parse(cell[10]);
                info.value = int.Parse(cell[11]);
                _items[info.id] = info;
                _lists[info.slot * TierCount + info.tier - 1].Add(info);
            }
        }
    }

    /// <summary>표에 있는 아이템의 수.</summary>
    public static int Count
    {
        get { Load(); return _items.Count; }
    }

    /// <summary>그 자리와 재질의 아이템 전부 (도감).</summary>
    public static IReadOnlyList<GearInfo> All(int slot, int tier)
    {
        Load();
        return _lists[slot * TierCount + tier - 1];
    }
    #endregion

    #region 아이템 하나 (code)
    public static int Code(int id, int plus)
    {
        return id * CodeStep + Mathf.Clamp(plus, 0, GameBalance.GearPlusMax);
    }

    /// <summary>표의 어느 줄인지. 비어 있거나(0) 표에 없는 것이면 null.</summary>
    public static GearInfo Info(int code)
    {
        Load();
        GearInfo info;
        return code > 0 && _items.TryGetValue(code / CodeStep, out info) ? info : null;
    }

    /// <summary>대장간에서 강화한 횟수.</summary>
    public static int Plus(int code)
    {
        return code % CodeStep;
    }

    public static string SlotName(int slot)
    {
        return _slotNames[slot];
    }

    public static string TierName(int tier)
    {
        Load();
        return _tierNames[tier];
    }

    public static int Attack(int code)
    {
        GearInfo info = Info(code);
        return info == null ? 0 : Grow(info.attack, Plus(code), info.slot == Weapon);
    }

    public static int Health(int code)
    {
        GearInfo info = Info(code);
        return info == null ? 0 : Grow(info.health, Plus(code), info.slot == Helmet);
    }

    public static int Defence(int code)
    {
        GearInfo info = Info(code);
        return info == null ? 0 : Grow(info.defence, Plus(code), info.slot == Armor);
    }

    public static int Speed(int code)
    {
        GearInfo info = Info(code);
        return info == null ? 0 : info.speed;
    }

    // 강화한 만큼 커진 능력치. 그 자리의 주된 능력치(무기 공격력, 투구 체력, 갑옷 방어력)는 강화할 때마다 적어도 1은 오른다
    private static int Grow(int value, int plus, bool main)
    {
        if (plus <= 0 || value <= 0) return value;
        float step = value * GameBalance.GearPlusRatio;
        return value + (main ? plus * Mathf.Max(1, Mathf.RoundToInt(step)) : Mathf.RoundToInt(step * plus));
    }

    /// <summary>이름. 강화했으면 "+2" 가 붙는다.</summary>
    public static string Name(int code)
    {
        GearInfo info = Info(code);
        if (info == null) return "";
        int plus = Plus(code);
        return plus > 0 ? $"{info.name} +{plus}" : info.name;
    }

    /// <summary>능력치. 예: "공격력 +12   이속 -1"</summary>
    public static string StatText(int code)
    {
        string text = "";
        AddStat(ref text, "공격력", Attack(code));
        AddStat(ref text, "체력", Health(code));
        AddStat(ref text, "방어력", Defence(code));
        AddStat(ref text, "이속", Speed(code));
        return text;
    }

    private static void AddStat(ref string text, string label, int value)
    {
        if (value == 0) return;
        if (text.Length > 0) text += "   ";
        text += label + (value > 0 ? " +" : " -") + Mathf.Abs(value);
    }

    /// <summary>특수 능력. 예: "줍는 돈 +20%"</summary>
    public static string PowerText(int code)
    {
        GearInfo info = Info(code);
        string text;
        return info != null && _powerTexts.TryGetValue((int)info.power, out text) ? text.Replace("{0}", info.value.ToString()) : "";
    }

    /// <summary>재질의 색. 그림에 입힌다.</summary>
    public static Color Tint(int code)
    {
        GearInfo info = Info(code);
        return info == null ? Color.white : _tierColors[info.tier];
    }

    // 그 재질이 나오기 시작하는 레벨의 일반 적이 주는 돈 (팔 때와 두드릴 때의 값이 여기에서 나온다)
    private static long Unit(GearInfo info)
    {
        return (long)GameManager.MoneyValue * GameManager.instance.commonEnemyData.Money((info.tier - 1) * GameBalance.GearLevelsPerTier);
    }

    /// <summary>팔 때 받는 돈.</summary>
    public static int Price(int code)
    {
        GearInfo info = Info(code);
        if (info == null) return 0;
        return GameBalance.RewardMoney(Unit(info), GameBalance.GearSellRatio * (1f + GameBalance.GearSellPerPlus * Plus(code)));
    }

    /// <summary>더 두드릴 수 있는지.</summary>
    public static bool CanForge(int code)
    {
        return Info(code) != null && Plus(code) < GameBalance.GearPlusMax;
    }

    /// <summary>한 번 두드리는 값.</summary>
    public static int ForgePrice(int code)
    {
        GearInfo info = Info(code);
        if (info == null) return 0;
        return GameBalance.RewardMoney(Unit(info), GameBalance.ForgePrice * Mathf.Pow(GameBalance.ForgeGrowth, Plus(code)));
    }

    /// <summary>끼고 있는 것을 두드려 한 단계 강하게 한다. 부른 곳에서 PassiveApply 를 부른다.</summary>
    public static void Forge(RunData run, int slot)
    {
        if (CanForge(run.gearWorn[slot])) run.gearWorn[slot]++;
    }

    /// <summary>얼마나 좋은지를 한 숫자로. 같은 자리의 것끼리 견줄 때 쓴다 (가방의 ▲ 표시, 가방이 가득 찼을 때 무엇을 팔지).</summary>
    public static int Score(int code)
    {
        GearInfo info = Info(code);
        if (info == null) return 0;
        return Attack(code) * 5 + Health(code) + Defence(code) * 10 + Speed(code) * 6 + 4 + 3 * info.tier;
    }
    #endregion

    #region 얻기
    /// <summary>그 레벨의 적에게서 나오는 재질의 단계. 가끔 한 단계 낮거나 높다.</summary>
    public static int RollTier(int level, bool boss)
    {
        int step = GameBalance.Pick(GameBalance.GearTierWeights, Random.value) - 1;
        return Mathf.Clamp(1 + level / GameBalance.GearLevelsPerTier + step + (boss ? 1 : 0), 1, TierCount);
    }

    /// <summary>그 재질의 아이템 하나 (무기·투구·갑옷 중 아무거나).</summary>
    public static int Roll(int tier)
    {
        return Roll(Random.Range(0, SlotCount), tier);
    }

    public static int Roll(int slot, int tier)
    {
        Load();
        // 표에서 그 단계를 모두 지웠으면 가까운 아래 단계, 그것도 없으면 위 단계에서 고른다
        for (int distance = 0; distance < TierCount * 2; distance++)
        {
            int at = distance < tier ? tier - distance : distance + 1;
            if (at < 1 || at > TierCount) continue;
            List<GearInfo> list = _lists[slot * TierCount + at - 1];
            if (list.Count > 0) return Code(list[Random.Range(0, list.Count)].id, 0);
        }
        return 0;
    }

    /// <summary>적을 잡았을 때 떨어뜨리는 아이템. 떨어뜨리지 않으면 0.</summary>
    public static int RollDrop(int level, bool boss, bool sure = false)
    {
        float chance = boss ? GameBalance.GearDropChanceBoss : GameBalance.GearDropChance * (1f + GameManager.GearBonus(GearPower.Finder));
        return sure || Random.value < chance ? Roll(RollTier(level, boss)) : 0;
    }

    /// <summary>아이템을 얻은 결과.</summary>
    public struct Taken
    {
        public int code;
        public bool worn;           // 그 자리가 비어 있어서 바로 꼈다
        public bool better;         // 지금 낀 것보다 좋아 보인다
        public int sold;            // 가방이 가득 차서 대신 판 것 (없으면 0)
        public int money;           // 그것을 판 돈
    }

    /// <summary>
    /// 아이템을 얻는다. 그 자리가 비어 있으면 바로 끼고, 아니면 가방의 맨 뒤에 넣는다.
    /// 가방이 가득하면 가방 안에서 가장 못한 것을 판다 (방금 얻은 것일 수도 있다).
    /// 능력치가 달라지므로 부른 쪽에서 PlayerBehave.PassiveApply 를 부른다.
    /// </summary>
    public static Taken Take(RunData run, int code)
    {
        Taken taken = new Taken { code = code };
        GearInfo info = Info(code);
        if (info == null) return taken;
        Profile.ReportGear(info.id);

        if (run.gearWorn[info.slot] == 0)
        {
            run.gearWorn[info.slot] = code;
            taken.worn = true;
            return taken;
        }

        taken.better = Score(code) > Score(run.gearWorn[info.slot]);
        run.gearBag.Add(code);
        if (run.gearBag.Count <= GameBalance.GearBagSize) return taken;

        int worst = 0;
        for (int i = 1; i < run.gearBag.Count; i++)
        {
            if (Score(run.gearBag[i]) < Score(run.gearBag[worst])) worst = i;
        }
        taken.sold = run.gearBag[worst];
        taken.money = SellFromBag(run, worst);
        return taken;
    }
    #endregion

    #region 가방
    /// <summary>가방의 것을 낀다. 끼고 있던 것은 가방의 맨 뒤로 간다.</summary>
    public static void Wear(RunData run, int bagIndex)
    {
        int code = run.gearBag[bagIndex];
        int slot = Info(code).slot;
        int before = run.gearWorn[slot];
        run.gearBag.RemoveAt(bagIndex);
        if (before != 0) run.gearBag.Add(before);
        run.gearWorn[slot] = code;
    }

    /// <summary>끼고 있는 것을 빼서 가방의 맨 뒤에 넣는다. 가방이 가득이면 false.</summary>
    public static bool TakeOff(RunData run, int slot)
    {
        if (run.gearWorn[slot] == 0 || run.gearBag.Count >= GameBalance.GearBagSize) return false;
        run.gearBag.Add(run.gearWorn[slot]);
        run.gearWorn[slot] = 0;
        return true;
    }

    public static int SellFromBag(RunData run, int bagIndex)
    {
        int money = Price(run.gearBag[bagIndex]);
        run.gearBag.RemoveAt(bagIndex);
        GameManager.AddMoney(money);
        return money;
    }

    public static int SellWorn(RunData run, int slot)
    {
        int money = Price(run.gearWorn[slot]);
        run.gearWorn[slot] = 0;
        GameManager.AddMoney(money);
        return money;
    }

    /// <summary>표에서 사라진 아이템을 걷어 낸다 (표를 고친 뒤 예전 저장을 이어 할 때).</summary>
    public static void Clean(RunData run)
    {
        if (run.gearBag == null || run.gearWorn == null || run.gearWorn.Length != SlotCount) return;

        run.gearBag.RemoveAll(code => Info(code) == null || Plus(code) > GameBalance.GearPlusMax);
        if (run.gearBag.Count > GameBalance.GearBagSize) run.gearBag.RemoveRange(GameBalance.GearBagSize, run.gearBag.Count - GameBalance.GearBagSize);
        for (int i = 0; i < SlotCount; i++)
        {
            GearInfo info = Info(run.gearWorn[i]);
            if (info == null || info.slot != i || Plus(run.gearWorn[i]) > GameBalance.GearPlusMax) run.gearWorn[i] = 0;
        }
    }
    #endregion
}
