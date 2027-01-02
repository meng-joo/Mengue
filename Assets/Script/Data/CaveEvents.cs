using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>이벤트 칸에서 벌어지는 일 하나: 짧은 글과 선택지.</summary>
public class CaveEvent
{
    public string title;
    public string text;
    public string[] choices;
    /// <summary>선택지를 골랐을 때. 결과를 적용하고, 보여 줄 글과 싸움이 나는지를 돌려준다.</summary>
    public Func<int, CaveEvents.Result> pick;
}

/// <summary>
/// 이벤트 칸의 내용 모음. 칸을 쓸 때 <see cref="Draw"/> 로 하나를 뽑는다 (얼마 전에 나온 것은 다시 나오지 않는다).
/// 돈은 "지금 단계의 일반 적 한 마리가 주는 돈"(GameManager.RewardUnit)을 기준으로 하고 위험도만큼 더 준다. 값과 확률은 GameBalance 의 Event... 에 있다.
/// 새 이벤트를 만들려면 아래처럼 메서드를 하나 쓰고 <see cref="_all"/> 에 넣는다. Esc 는 맨 아래 선택지라서, 되도록 아무 일도 없는 것을 맨 아래에 둔다.
/// </summary>
public static class CaveEvents
{
    public const int FightNone = 0;
    /// <summary>싸움이 난다. 내가 먼저 공격한다.</summary>
    public const int FightAmbush = 1;
    /// <summary>싸움이 난다. 들켰을 때와 같다: 이속이 높은 쪽이 먼저 공격한다 (같으면 적).</summary>
    public const int FightCaught = 2;

    public struct Result
    {
        public string text;
        public int fight;
        /// <summary>싸울 적의 종류. 없으면 그 층에서 나오는 적 중 하나.</summary>
        public EnemyKind foe;
        /// <summary>얻은 아이템 (없으면 0). 창이 닫힐 때 준다.</summary>
        public int gear;

        public Result(string text, int fight = FightNone)
        {
            this.text = text;
            this.fight = fight;
            foe = null;
            gear = 0;
        }
    }

    #region 뽑기
    // 지금은 맞지 않는 이벤트는 null 을 돌려준다 (그러면 다른 것을 뽑는다)
    private static readonly Func<Setting, CaveEvent>[] _all =
    {
        Merchant, Altar, SleepingEnemy, Well, Gambler, Scarecrow, Crossroads,
        Backpack, GearSeller, Smith, Mushroom, LostChild, HotSpring, Statue, Cat, Riddle, TreasureMap, BrokenBridge, Mirror, SingingEnemy,
        CagedMerchant, ShinyWall, Fairy, TollCollector, CoinFlip, PondSpirit, Graffiti, TwoChests, FallenAdventurer, DrumParty,
        VendingMachine, OldComputer, EmptyShop,
    };

    private const int RecentMax = 12;       // 얼마 전에 나온 이만큼은 다시 나오지 않는다
    private static readonly List<int> _recent = new List<int>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        _recent.Clear();
    }

    public static int Count
    {
        get { return _all.Length; }
    }

    /// <summary>번호로 이벤트 하나를 만든다. 지금은 맞지 않으면 null.</summary>
    public static CaveEvent Make(int index, Setting setting)
    {
        return _all[index](setting);
    }

    public static CaveEvent Draw(Setting setting)
    {
        for (int tries = 0; tries < 200; tries++)
        {
            int index = UnityEngine.Random.Range(0, _all.Length);
            if (_recent.Contains(index)) continue;

            CaveEvent cave = Make(index, setting);
            if (cave == null) continue;

            _recent.Add(index);
            if (_recent.Count > RecentMax) _recent.RemoveAt(0);
            return cave;
        }
        return Crossroads(setting);
    }
    #endregion

    #region 결과를 적용하는 도우미
    private static CaveEvent New(string title, string text, string[] choices, Func<int, Result> pick)
    {
        return new CaveEvent { title = title, text = text, choices = choices, pick = pick };
    }

    private static bool Chance(float chance)
    {
        return UnityEngine.Random.value < chance;
    }

    // 달리거나 뛰어넘는 일이 잘됐는지. 그 층의 적보다 이속이 높을수록 잘된다
    private static bool QuickEnough()
    {
        return Chance(GameBalance.EventSpeedChance(GameManager.Speed, GameManager.instance.commonEnemyData.Speed(GameManager.FieldLevel)));
    }

    private static int Money(Setting setting, float scale)
    {
        return GameBalance.RewardMoney(GameManager.RewardUnit, scale * GameBalance.DangerReward(setting.Danger));
    }

    private static int Price(float scale)
    {
        return GameManager.Discount(GameBalance.RewardMoney(GameManager.RewardUnit, scale));
    }

    /// <summary>최대 체력의 ratio 만큼 회복하고, 회복한 양을 돌려준다.</summary>
    private static int Heal(float ratio)
    {
        return GameManager.HealByRatio(ratio);
    }

    /// <summary>최대 체력의 ratio 만큼 잃는다 (1은 남는다). 잃은 양을 돌려준다.</summary>
    private static int Hurt(float ratio)
    {
        RunData run = GameManager.Run;
        int before = run.health;
        run.health = Mathf.Max(1, run.health - Mathf.RoundToInt(GameManager.MaxHealth * ratio));
        return before - run.health;
    }

    /// <summary>돈을 낸다. 모자라면 아무것도 하지 않고 false.</summary>
    private static bool Pay(int price)
    {
        if (GameManager.Run.money < price) return false;
        GameManager.AddMoney(-price);
        return true;
    }

    // 결과의 글: 일어난 일 한 줄 + 얻거나 잃은 것 한 줄
    private static Result Gain(Setting setting, float scale, string text)
    {
        int money = Money(setting, scale);
        GameManager.AddMoney(money);
        return new Result($"{text}\n+${money}");
    }

    private static Result Healed(float ratio, string text)
    {
        return new Result($"{text}\n체력 +{Heal(ratio)}");
    }

    private static Result Wounded(float ratio, string text)
    {
        return new Result($"{text}\n체력 -{Hurt(ratio)}");
    }

    private static Result Learned(int skill, int count, string text)
    {
        int added = Quests.AddSkill(GameManager.Run, skill, count);
        string name = skill == GameBalance.SkillAttack ? "공격 스킬" : "회복 스킬";
        return new Result(added > 0 ? $"{text}\n{name} +{added}" : $"{text}\n하지만 {name}이 가득 차서 더 가질 수 없다.");
    }

    // 아이템을 하나 얻는다. better: 재질이 이만큼 더 좋다, slot: 정해진 자리의 것 (없으면 아무거나)
    private static Result Found(string text, int better = 0, int slot = -1)
    {
        int tier = Mathf.Min(Gear.TierCount, Gear.RollTier(GameManager.FieldLevel, false) + better);
        int code = slot < 0 ? Gear.Roll(tier) : Gear.Roll(slot, tier);
        return new Result($"{text}\n{Josa.Attach(Gear.Name(code), "을", "를")} 얻었다!") { gear = code };
    }

    private static Result Fight(string text, bool ambush, string face = null)
    {
        return new Result(text, ambush ? FightAmbush : FightCaught) { foe = face == null ? null : EnemyKinds.Find(face) };
    }

    private static Result Nothing(string text)
    {
        return new Result(text);
    }
    #endregion

    #region 사고파는 사람들
    private static CaveEvent Merchant(Setting setting)
    {
        int price = Price(GameBalance.EventPrice);
        return New("떠돌이 상인", "낡은 보따리를 멘 상인이 길을 막는다.\n\"싸게 줄게. 하나 골라 봐.\"",
            new[] { $"물약을 산다  (-${price}, 체력이 조금 찬다)", $"공격 스킬 {GameBalance.EventAttackSkill}개를 산다  (-${price})", "지나친다" },
            index =>
            {
                if (index == 2) return Nothing("상인은 어깨를 으쓱하고 떠났다.");
                if (!Pay(price)) return Nothing("돈이 모자라다. 상인이 혀를 차며 떠났다.");
                if (index == 0) return Healed(GameBalance.EventHealRatio, "쓴 물약을 들이켰다.");
                return Learned(GameBalance.SkillAttack, GameBalance.EventAttackSkill, "상인에게 요령을 배웠다.");
            });
    }

    private static CaveEvent GearSeller(Setting setting)
    {
        int cheap = Price(GameBalance.EventGearPrice), good = Price(GameBalance.EventGoodGearPrice);
        return New("무기 장수", "커다란 칼을 진 장수가 좌판을 벌였다.\n\"진짜 물건이야. 눈 감고 하나 집어 봐.\"",
            new[] { $"비싼 것을 집는다  (-${good})", $"싼 것을 집는다  (-${cheap})", "지나친다" },
            index =>
            {
                if (index == 2) return Nothing("장수는 다시 칼을 닦기 시작했다.");
                if (!Pay(index == 0 ? good : cheap)) return Nothing("돈이 모자라다. 장수가 좌판을 덮어 버렸다.");
                return index == 0 ? Found("\"보는 눈이 있구먼!\"", 1) : Found("\"그것도 나쁘지 않지.\"");
            });
    }

    private static CaveEvent Smith(Setting setting)
    {
        // 두드릴 수 있는 것 중 가장 좋은 것과, 그 밖의 것 하나
        RunData run = GameManager.Run;
        List<int> slots = new List<int>();
        for (int slot = 0; slot < Gear.SlotCount; slot++)
        {
            if (Gear.CanForge(run.gearWorn[slot])) slots.Add(slot);
        }
        if (slots.Count == 0) return null;
        while (slots.Count > 2) slots.RemoveAt(UnityEngine.Random.Range(0, slots.Count));

        List<string> choices = new List<string>();
        List<int> prices = new List<int>();
        foreach (int slot in slots)
        {
            int price = GameManager.Discount(Mathf.Max(1, Mathf.RoundToInt(Gear.ForgePrice(run.gearWorn[slot]) * GameBalance.EventForgeDiscount)));
            prices.Add(price);
            choices.Add($"{Josa.Attach(Gear.Name(run.gearWorn[slot]), "을", "를")} 맡긴다  (-${price})");
        }
        choices.Add("지나친다");

        return New("떠돌이 대장장이", "망치를 든 노인이 모닥불을 피우고 있다.\n\"끼고 있는 것 하나를 두드려 주지. 단단해질 걸세.\"", choices.ToArray(),
            index =>
            {
                if (index >= slots.Count) return Nothing("노인은 다시 불을 들여다본다.");
                if (!Pay(prices[index])) return Nothing("돈이 모자라다. 노인이 고개를 젓는다.");
                Gear.Forge(run, slots[index]);
                PlayerBehave.instance.PassiveApply();
                return Nothing($"깡! 깡! 깡! 불꽃이 튄다.\n{Josa.Attach(Gear.Name(run.gearWorn[slots[index]]), "이", "가")} 되었다!");
            });
    }

    private static CaveEvent CagedMerchant(Setting setting)
    {
        return New("갇힌 상인", "쇠창살 안에 상인이 갇혀 있다.\n\"꺼내 주면 꼭 사례하겠네!\"",
            new[] { "온몸으로 문을 부순다  (다친다)", "지나친다" },
            index =>
            {
                if (index == 1) return Nothing("\"이봐! 이봐아!\" 목소리가 멀어진다.");
                int lost = Hurt(GameBalance.EventScratchRatio);
                Result result = Chance(GameBalance.EventEven) ? Found("\"고맙네! 이건 내가 아끼던 걸세.\"") : Gain(setting, GameBalance.EventGoodMoney, "\"고맙네! 적지만 받아 두게.\"");
                result.text += $"   체력 -{lost}";
                return result;
            });
    }

    private static CaveEvent VendingMachine(Setting setting)
    {
        int price = Price(GameBalance.EventPrice);
        return New("낡은 자판기", "먼지 쌓인 자판기가 웅웅거린다.\n무엇이 나올지는 적혀 있지 않다.",
            new[] { $"동전을 넣는다  (-${price})", "발로 찬다", "지나친다" },
            index =>
            {
                if (index == 2) return Nothing("자판기 불빛이 깜빡이다 꺼졌다.");
                if (index == 1)
                {
                    if (Chance(GameBalance.EventUnlikely)) return Gain(setting, GameBalance.EventSmallMoney, "덜컹! 잔돈이 쏟아졌다.");
                    return Wounded(GameBalance.EventScratchRatio, "쾅! 발가락만 아프다.");
                }
                if (!Pay(price)) return Nothing("동전이 모자라다.");
                switch (UnityEngine.Random.Range(0, 4))
                {
                    case 0: return Healed(GameBalance.EventBigHealRatio, "차가운 음료수가 나왔다. 시원하다!");
                    case 1: return Learned(GameBalance.SkillAttack, GameBalance.EventAttackSkill + 1, "\"싸움의 기술\" 이라는 책이 나왔다.");
                    case 2: return Found("이런 게 왜 여기서 나오지?");
                }
                return Nothing("아무것도 나오지 않는다. 먹혔다...");
            });
    }

    private static CaveEvent EmptyShop(Setting setting)
    {
        int price = Price(GameBalance.EventPrice);
        int count = GameBalance.EventAttackSkill + 1;
        return New("주인 없는 가게", "물건만 놓여 있고 주인이 없다.\n\"돈은 여기에\" 라고 적힌 통이 보인다.",
            new[] { $"돈을 내고 공격 스킬 {count}개를 가져간다  (-${price})", "그냥 가져간다", "지나친다" },
            index =>
            {
                if (index == 2) return Nothing("다음에 다시 오기로 했다.");
                if (index == 0)
                {
                    if (!Pay(price)) return Nothing("돈이 모자라다. 물건을 내려놓았다.");
                    return Learned(GameBalance.SkillAttack, count, "통에 돈을 넣었다. 기분이 좋다.");
                }
                setting.ChangeDanger(2);
                Result result = Learned(GameBalance.SkillAttack, count, "\"도둑이야!\" 어디선가 종이 울린다.");
                result.text += $"   위험도 {setting.Danger}";
                return result;
            });
    }
    #endregion

    #region 운에 맡기기
    private static CaveEvent Gambler(Setting setting)
    {
        int bet = Mathf.RoundToInt(GameManager.Run.money * GameBalance.EventBetRatio);
        int win = Mathf.RoundToInt(bet * GameBalance.EventBetPayout);
        return New("도박꾼", "\"한 판 어때? 이기면 두 배 넘게 돌려주지.\"\n도박꾼이 주사위를 흔든다.",
            new[] { $"${bet}을 건다  (이기면 ${win})", "거절한다" },
            index =>
            {
                if (index == 1) return Nothing("\"겁쟁이로군.\" 도박꾼이 웃으며 사라졌다.");
                if (bet < 1) return Nothing("\"빈털터리잖아?\" 도박꾼이 코웃음을 쳤다.");

                GameManager.AddMoney(-bet);
                if (!Chance(GameBalance.EventBetWin)) return Nothing($"주사위가 멈췄다... 졌다.\n-${bet}");
                GameManager.AddMoney(win);
                return Nothing($"주사위가 멈췄다... 이겼다!\n+${win - bet}");
            });
    }

    private static CaveEvent CoinFlip(Setting setting)
    {
        return New("동전 한 닢", "커다란 동전이 데굴데굴 굴러와 발 앞에서 돈다.\n어느 쪽이 위로 올까?",
            new[] { "앞면!", "뒷면!", "그냥 줍는다" },
            index =>
            {
                if (index == 2) return Gain(setting, GameBalance.EventTinyMoney, "돌기 전에 덥석 주웠다.");
                if (Chance(GameBalance.EventEven)) return Gain(setting, GameBalance.EventGoodMoney, "맞혔다! 동전이 여러 개로 늘어났다.");
                return Nothing("틀렸다. 동전은 데굴데굴 굴러가 버렸다.");
            });
    }

    private static CaveEvent Mushroom(Setting setting)
    {
        return New("수상한 버섯", "알록달록한 버섯이 한 무더기 자라 있다.\n냄새는 그럴듯하다.",
            new[] { "먹어 본다", "뜯어서 판다", "지나친다" },
            index =>
            {
                if (index == 2) return Nothing("아무거나 주워 먹으면 안 된다.");
                if (index == 1) return Gain(setting, GameBalance.EventTinyMoney, "지나가던 상인이 사 갔다.");
                float roll = UnityEngine.Random.value;
                if (roll < GameBalance.EventUnlikely) return Wounded(GameBalance.EventHurtRatio, "배가 부글부글 끓는다!");
                if (roll < GameBalance.EventLikely) return Healed(GameBalance.EventBigHealRatio, "맛있다! 온몸이 따뜻해진다.");
                return Learned(GameBalance.SkillAttack, GameBalance.EventAttackSkill + 1, "눈앞이 번쩍! 주먹이 근질근질하다.");
            });
    }

    private static CaveEvent TreasureMap(Setting setting)
    {
        return New("보물 지도", "찢어진 지도가 떨어져 있다.\n바로 이 근처에 X 표시가 있다.",
            new[] { "표시된 곳을 판다", "지도를 판다  (돈을 조금 받는다)", "지나친다" },
            index =>
            {
                if (index == 2) return Nothing("지도는 바람에 날아갔다.");
                if (index == 1) return Gain(setting, GameBalance.EventTinyMoney, "지나가던 사람이 눈을 빛내며 사 갔다.");
                if (Chance(GameBalance.EventStealWin)) return Gain(setting, GameBalance.EventBigMoney, "삽 끝에 무언가 걸렸다. 진짜였다!");
                return Fight("땅속에서 적이 튀어나왔다! 함정이다!", false);
            });
    }

    private static CaveEvent TwoChests(Setting setting)
    {
        return New("상자 둘", "똑같이 생긴 상자가 나란히 놓여 있다.\n방금 하나가 살짝 움직인 것 같다.",
            new[] { "왼쪽을 연다", "오른쪽을 연다", "지나친다" },
            index =>
            {
                if (index == 2) return Nothing("등 뒤에서 입맛 다시는 소리가 났다.");
                if (Chance(GameBalance.EventEven)) return Found("진짜 상자다! 옆의 상자가 몰래 달아난다.");
                return Fight("상자가 입을 쩍 벌렸다!", false, "꿀꺽이");
            });
    }

    private static CaveEvent OldComputer(Setting setting)
    {
        return New("켜져 있는 컴퓨터", "동굴 한가운데 컴퓨터가 켜져 있다.\n화면에는 \"예\" 와 \"아니요\" 만 떠 있다.",
            new[] { "예", "아니요", "전원을 끈다" },
            index =>
            {
                if (index == 2) return Nothing("화면이 꺼졌다.\n방금 내 이름이 보인 것 같은데...");
                if (index == 0)
                {
                    if (Chance(GameBalance.EventEven)) return Gain(setting, GameBalance.EventGoodMoney, "\"축하합니다!\" 돈이 인쇄되어 나온다.");
                    setting.ChangeDanger(1);
                    return Nothing($"\"적을 더 부르는 중...\" 잘못 누른 것 같다.\n위험도 {setting.Danger}");
                }
                if (Chance(GameBalance.EventEven)) return Healed(GameBalance.EventBigHealRatio, "\"고치는 중... 다 됐습니다.\" 몸이 가뿐하다.");
                return Nothing("\"알겠습니다.\" 그게 끝이다.");
            });
    }
    #endregion

    #region 몸을 쓰기
    private static CaveEvent Cat(Setting setting)
    {
        return New("도둑고양이", "고양이가 반짝이는 것을 물고 있다.\n눈이 마주쳤다.",
            new[] { "쫓아간다  (이속이 높을수록 잘된다)", "회복 스킬 하나와 바꾼다", "지나친다" },
            index =>
            {
                RunData run = GameManager.Run;
                if (index == 2) return Nothing("고양이는 꼬리를 세우고 사라졌다.");
                if (index == 0)
                {
                    if (QuickEnough()) return Found("막다른 길! 고양이가 물고 있던 것을 떨어뜨렸다.");
                    return Wounded(GameBalance.EventScratchRatio, "벽을 넘다가 미끄러졌다. 고양이가 비웃는다.");
                }
                if (run.skillCount[GameBalance.SkillHeal] <= 0) return Nothing("줄 것이 없다. 고양이가 하품을 한다.");
                run.skillCount[GameBalance.SkillHeal]--;
                return Found("고양이가 물고 있던 것을 내려놓고 야옹 한다.");
            });
    }

    private static CaveEvent BrokenBridge(Setting setting)
    {
        return New("끊어진 다리", "다리 한가운데가 끊어져 있다.\n건너편에서 무언가 반짝인다.",
            new[] { "뛰어넘는다  (이속이 높을수록 잘된다)", "멀리 돌아서 간다  (위험도 +1)", "그만둔다" },
            index =>
            {
                if (index == 2) return Nothing("아래를 내려다보고 마음을 접었다.");
                if (index == 0)
                {
                    if (QuickEnough()) return Found("훌쩍! 아슬아슬하게 건너편에 닿았다.");
                    return Wounded(GameBalance.EventHurtRatio, "발이 닿지 않는다. 떨어졌다!");
                }
                setting.ChangeDanger(1);
                Result result = Gain(setting, GameBalance.EventSmallMoney, "한참을 걸어 도착했더니 조금만 남아 있다.");
                result.text += $"   위험도 {setting.Danger}";
                return result;
            });
    }

    private static CaveEvent ShinyWall(Setting setting)
    {
        int use = GameBalance.EventAttackSkill;
        return New("반짝이는 벽", "벽 틈에서 무언가 반짝인다.\n캐내면 돈이 될 것 같다.",
            new[] { "맨손으로 캔다  (다친다)", $"공격 스킬 {use}개를 써서 부순다", "지나친다" },
            index =>
            {
                RunData run = GameManager.Run;
                if (index == 2) return Nothing("반짝임이 등 뒤로 멀어진다.");
                if (index == 1)
                {
                    if (run.skillCount[GameBalance.SkillAttack] < use) return Nothing("공격 스킬이 모자라다. 벽은 꿈쩍도 하지 않는다.");
                    run.skillCount[GameBalance.SkillAttack] -= use;
                    return Gain(setting, GameBalance.EventBigMoney, "쾅! 벽이 무너지며 돈덩이가 쏟아졌다.");
                }
                int lost = Hurt(GameBalance.EventHurtRatio);
                Result result = Gain(setting, GameBalance.EventBigMoney, "손톱이 다 부러졌지만 캐냈다!");
                result.text += $"   체력 -{lost}";
                return result;
            });
    }

    private static CaveEvent Scarecrow(Setting setting)
    {
        return New("훈련용 허수아비", "누군가 세워 둔 허수아비가 있다.\n몸을 풀기에 딱 좋아 보인다.",
            new[] { "마구 때린다", "막는 연습을 한다" },
            index => index == 0
                ? Learned(GameBalance.SkillAttack, GameBalance.EventAttackSkill, "손에 감이 잡힌다.")
                : Learned(GameBalance.SkillHeal, GameBalance.EventHealSkill, "숨 고르는 법을 익혔다."));
    }

    private static CaveEvent DrumParty(Setting setting)
    {
        return New("북소리", "안쪽에서 둥둥 북소리가 들린다.\n어깨가 저절로 들썩인다.",
            new[] { "박자에 맞춰 춤춘다", "북을 빼앗아 친다", "지나친다" },
            index =>
            {
                if (index == 2) return Nothing("북소리가 천천히 멀어졌다.");
                if (index == 1) return Fight("북 치던 적이 북채를 들고 일어섰다!", true, "두두둥");
                Combo.Add(GameBalance.EventCombo);
                return Nothing($"몸이 풀렸다! 지금이라면 세게 때릴 수 있다.\n콤보 +{GameBalance.EventCombo}");
            });
    }
    #endregion

    #region 만난 사람과 적
    private static CaveEvent SleepingEnemy(Setting setting)
    {
        return New("잠든 적", "적 하나가 코를 골며 자고 있다.\n옆에 두둑한 돈주머니가 보인다.",
            new[] { "몰래 돈주머니를 턴다", "깨워서 싸운다  (내가 먼저 공격)", "조용히 지나친다" },
            index =>
            {
                if (index == 2) return Nothing("발소리를 죽이고 지나갔다.");
                if (index == 1) return Fight("자는 적을 걷어찼다. 싸움이다!", true, "쿨쿨이");
                if (Chance(GameBalance.EventStealWin)) return Gain(setting, GameBalance.EventBigMoney, "살금살금... 성공이다!");
                return Fight("주머니에 손이 닿는 순간 적이 눈을 떴다!", false, "쿨쿨이");
            });
    }

    private static CaveEvent SingingEnemy(Setting setting)
    {
        return New("노래하는 적", "적 하나가 눈을 감고 노래를 부르고 있다.\n\"너도 같이 부르자!\"",
            new[] { "같이 부른다", "때려눕힌다  (내가 먼저 공격)", "지나친다" },
            index =>
            {
                if (index == 2) return Nothing("노랫소리가 한참 따라왔다.");
                if (index == 1) return Fight("노래가 뚝 끊겼다. 싸움이다!", true);
                int healed = Heal(GameBalance.EventHealRatio);
                if (Chance(GameBalance.EventLikely))
                {
                    Result good = Gain(setting, GameBalance.EventSmallMoney, "\"너 좋은 녀석이구나!\" 적이 돈을 쥐여 주고 갔다.");
                    good.text += $"   체력 +{healed}";
                    return good;
                }
                int lost = Mathf.RoundToInt(GameManager.Run.money * GameBalance.LuckLoseRatio);
                GameManager.AddMoney(-lost);
                return Nothing($"자장가였다... 눈을 떠 보니 적도 없고 지갑도 가볍다.\n-${lost}   체력 +{healed}");
            });
    }

    private static CaveEvent TollCollector(Setting setting)
    {
        int price = Price(GameBalance.EventPrice);
        return New("길막이", "덩치 큰 적이 길을 막고 손을 내민다.\n\"지나가려면 돈을 내.\"",
            new[] { "싸운다", "다리 사이로 빠져나간다  (이속이 높을수록 잘된다)", $"돈을 낸다  (-${price})" },
            index =>
            {
                if (index == 0) return Fight("\"덤벼 보겠다고?\"", false, "뚱땡이");
                if (index == 1)
                {
                    if (QuickEnough()) return Gain(setting, GameBalance.EventTinyMoney, "쏙! 빠져나오면서 떨어진 돈까지 주웠다.");
                    return Fight("엉덩이에 깔릴 뻔했다! 싸움이다!", false, "뚱땡이");
                }
                if (!Pay(price)) return Fight("\"돈도 없이 지나가려고?\" 적이 팔을 걷어붙인다!", false, "뚱땡이");
                return Nothing("\"잘 가라고.\" 적이 길을 비켜 줬다.");
            });
    }

    private static CaveEvent LostChild(Setting setting)
    {
        return New("길 잃은 아이", "꼬마 하나가 쪼그려 앉아 울고 있다.\n\"계단이 어디예요?\"",
            new[] { "계단까지 데려다준다", "길만 알려 준다", "못 본 척한다" },
            index =>
            {
                if (index == 2) return Nothing("울음소리가 뒤에서 더 커졌다. 마음이 무겁다.");
                if (index == 1) return Gain(setting, GameBalance.EventTinyMoney, "\"고맙습니다!\" 꼬마가 주머니를 뒤져 동전을 내밀었다.");
                setting.ChangeDanger(-GameBalance.DangerMax);
                return Healed(GameBalance.EventHealRatio, "꼬마와 노래를 부르며 걸었다. 적들도 조용해졌다.\n위험도 0");
            });
    }

    private static CaveEvent FallenAdventurer(Setting setting)
    {
        return New("쓰러진 모험가", "갑옷을 입은 모험가가 쓰러져 있다.\n아직 숨은 쉬고 있다.",
            new[] { "회복 스킬 하나를 써 준다", "주머니를 뒤진다  (위험도 +1)", "지나친다" },
            index =>
            {
                RunData run = GameManager.Run;
                if (index == 2) return Nothing("누군가 도와주겠지.");
                if (index == 1)
                {
                    setting.ChangeDanger(1);
                    Result result = Gain(setting, GameBalance.EventGoodMoney, "돈을 챙겼다. 등 뒤가 서늘하다.");
                    result.text += $"   위험도 {setting.Danger}";
                    return result;
                }
                if (run.skillCount[GameBalance.SkillHeal] <= 0) return Nothing("써 줄 회복 스킬이 없다. 미안한 마음만 남았다.");
                run.skillCount[GameBalance.SkillHeal]--;
                return Found("\"살았군. 이건 자네가 쓰게.\"", 1, UnityEngine.Random.Range(1, Gear.SlotCount));
            });
    }

    private static CaveEvent Mirror(Setting setting)
    {
        return New("이상한 거울", "벽에 커다란 거울이 걸려 있다.\n그런데 거울 속의 내가 먼저 웃었다.",
            new[] { "거울을 깬다", "가만히 들여다본다", "천으로 덮는다" },
            index =>
            {
                if (index == 2) return Nothing("천 너머에서 똑똑 두드리는 소리가 난다.");
                if (index == 0) return Fight("깨진 거울에서 내가 걸어 나왔다!", true, "따라쟁이");
                if (Chance(GameBalance.EventEven)) return Healed(GameBalance.EventBigHealRatio, "거울 속의 내가 상처를 가져갔다.");
                setting.ChangeDanger(1);
                return Nothing($"거울 속의 내가 어딘가로 달려가 소리친다.\n위험도 {setting.Danger}");
            });
    }

    private static CaveEvent Fairy(Setting setting)
    {
        return New("작은 요정", "손바닥만 한 요정이 날아왔다.\n\"소원 하나만 들어줄게. 딱 하나!\"",
            new[] { "돈을 주세요", "상처를 낫게 해 주세요", "힘을 주세요" },
            index =>
            {
                if (index == 0) return Gain(setting, GameBalance.EventGoodMoney, "\"다들 그것만 찾더라.\" 머리 위로 돈이 떨어졌다.");
                if (index == 1) return Healed(GameBalance.EventBigHealRatio, "\"호오-\" 상처가 사르르 사라졌다.");
                return Learned(GameBalance.SkillAttack, GameBalance.EventAttackSkill * 2, "\"얍!\" 주먹이 따끈따끈하다.");
            });
    }

    private static CaveEvent PondSpirit(Setting setting)
    {
        return New("연못의 신령", "연못에서 신령이 솟아올랐다.\n\"이 금도끼가 네 것이냐?\"",
            new[] { "네, 제 것입니다", "아니요, 제 것이 아닙니다", "저는 도끼를 안 떨어뜨렸는데요" },
            index =>
            {
                if (index == 0) return Wounded(GameBalance.EventHurtRatio, "\"거짓말쟁이!\" 신령이 찬물을 끼얹고 사라졌다.");
                if (index == 1) return Found("\"정직하구나. 이걸 가져가거라.\"", 0, 0);
                return Gain(setting, GameBalance.EventSmallMoney, "\"어... 그럼 이거라도.\" 신령이 머쓱해하며 가라앉았다.");
            });
    }

    // 전래 수수께끼: 문제, 답, 틀린 답 둘
    private static readonly string[][] _riddles =
    {
        new[] { "파면 팔수록 커지는 것은?", "구멍", "감자", "산" },
        new[] { "아무리 먹어도 배부르지 않은 것은?", "나이", "떡국", "솜사탕" },
        new[] { "위로 먹고 옆으로 나오는 것은?", "맷돌", "우물", "굴뚝" },
        new[] { "때릴수록 잘 도는 것은?", "팽이", "북", "바퀴" },
        new[] { "내 것인데 남이 더 많이 쓰는 것은?", "이름", "지갑", "그림자" },
        new[] { "발이 없는데 온 동네를 돌아다니는 것은?", "소문", "달팽이", "강아지" },
        new[] { "아침에는 네 발, 낮에는 두 발, 저녁에는 세 발인 것은?", "사람", "개구리", "의자" },
        new[] { "불을 켜면 사라지고 끄면 나타나는 것은?", "어둠", "그림자", "시계" },
        new[] { "다리로 올라가서 엉덩이로 내려오는 것은?", "미끄럼틀", "계단", "나무" },
        new[] { "귀는 있는데 듣지 못하는 것은?", "바늘", "토끼", "전화기" },
        new[] { "이가 있는데 씹지 못하는 것은?", "톱", "악어", "강아지" },
        new[] { "더우면 옷을 입고 추우면 벗는 것은?", "나무", "눈사람", "거북이" },
    };

    private static CaveEvent Riddle(Setting setting)
    {
        string[] riddle = _riddles[UnityEngine.Random.Range(0, _riddles.Length)];
        int right = UnityEngine.Random.Range(0, 3);
        string[] choices = new string[3];
        for (int i = 0, wrong = 2; i < choices.Length; i++) choices[i] = i == right ? riddle[1] : riddle[wrong++];

        return New("수수께끼 노인", $"노인이 수염을 쓰다듬는다. \"맞히면 상을 주지.\"\n{riddle[0]}", choices,
            index => index == right
                ? Gain(setting, GameBalance.EventGoodMoney, "\"허허, 똑똑하구먼!\"")
                : Nothing($"\"땡! 답은 {Josa.Attach(riddle[1], "이다", "다")}.\" 노인이 껄껄 웃으며 사라졌다."));
    }
    #endregion

    #region 놓여 있는 것
    private static CaveEvent Altar(Setting setting)
    {
        int hurt = Mathf.RoundToInt(GameBalance.EventHurtRatio * 100f);
        return New("금이 간 제단", "바닥에 금이 간 제단이 놓여 있다.\n무언가를 바치라는 듯 희미하게 빛난다.",
            new[] { $"피를 바친다  (체력 -{hurt}%, 돈을 얻는다)", "기도한다", "지나친다" },
            index =>
            {
                if (index == 2) return Nothing("제단을 그대로 두고 떠났다.");
                if (index == 1) return Chance(GameBalance.EventEven) ? Healed(GameBalance.EventHealRatio, "따뜻한 빛이 몸을 감쌌다.") : Nothing("아무 일도 일어나지 않았다.");
                int lost = Hurt(GameBalance.EventHurtRatio);
                Result result = Gain(setting, GameBalance.EventBigMoney, "제단이 붉게 빛나더니 돈이 쏟아졌다.");
                result.text += $"   체력 -{lost}";
                return result;
            });
    }

    private static CaveEvent Well(Setting setting)
    {
        int price = Price(GameBalance.EventPrice);
        return New("오래된 우물", "맑은 물이 고인 우물이다.\n바닥에 동전 몇 개가 반짝인다.",
            new[] { "물을 마신다", $"동전을 던지고 소원을 빈다  (-${price})", "지나친다" },
            index =>
            {
                if (index == 0) return Healed(GameBalance.EventHealRatio, "시원하다. 힘이 난다.");
                if (index == 2) return Nothing("우물을 지나쳤다.");
                if (!Pay(price)) return Nothing("던질 동전이 모자라다.");
                if (setting.Danger <= 0) return Learned(GameBalance.SkillHeal, GameBalance.EventHealSkill, "마음이 편안해졌다.");
                setting.ChangeDanger(-1);
                return Nothing($"동굴이 조금 조용해진 것 같다.\n위험도 {setting.Danger}");
            });
    }

    private static CaveEvent HotSpring(Setting setting)
    {
        return New("따뜻한 온천", "김이 모락모락 나는 물웅덩이가 있다.\n몸을 담그면 피로가 풀릴 것 같다.",
            new[] { "푹 담근다  (위험도 +1)", "발만 담근다", "지나친다" },
            index =>
            {
                if (index == 2) return Nothing("옷을 벗기 귀찮았다.");
                if (index == 1) return Healed(GameBalance.EventHealRatio * 0.5f, "발끝부터 따뜻해진다.");
                setting.ChangeDanger(1);
                Result result = Healed(GameBalance.EventBigHealRatio, "깜빡 잠들었다! 그사이 적들이 몰려왔다.");
                result.text += $"   위험도 {setting.Danger}";
                return result;
            });
    }

    private static CaveEvent Statue(Setting setting)
    {
        return New("낡은 동상", "어딘가 나를 닮은 동상이 서 있다.\n받침대에 \"절하시오\" 라고 적혀 있다.",
            new[] { "절한다", "머리를 떼어 판다  (위험도 +2)", "지나친다" },
            index =>
            {
                if (index == 2) return Nothing("뒤통수가 따갑다.");
                if (index == 1)
                {
                    setting.ChangeDanger(2);
                    Result result = Gain(setting, GameBalance.EventBigMoney, "꽤 값을 받았다. 멀리서 성난 소리가 들린다.");
                    result.text += $"   위험도 {setting.Danger}";
                    return result;
                }
                if (Chance(GameBalance.EventEven)) return Nothing("무릎만 아프다.");
                Combo.Add(GameBalance.EventCombo);
                return Nothing($"동상이 고개를 끄덕인 것 같다. 자신감이 생긴다!\n콤보 +{GameBalance.EventCombo}");
            });
    }

    private static CaveEvent Backpack(Setting setting)
    {
        return New("버려진 배낭", "흙먼지를 뒤집어쓴 배낭이 놓여 있다.\n들어 보니 꽤 묵직하다.",
            new[] { "손을 쑥 넣어 본다", "거꾸로 들고 턴다", "지나친다" },
            index =>
            {
                if (index == 2) return Nothing("남의 물건이다. 그대로 두고 떠났다.");
                if (index == 1) return Gain(setting, GameBalance.EventTinyMoney, "동전 몇 개가 굴러 나왔다. 나머지는 돌멩이다.");
                float roll = UnityEngine.Random.value;
                if (roll < GameBalance.EventUnlikely) return Wounded(GameBalance.EventScratchRatio, "딱! 쥐덫이 들어 있었다!");
                if (roll < GameBalance.EventEven) return Gain(setting, GameBalance.EventSmallMoney, "지갑이 들어 있었다.");
                return Found("옷가지 사이에 쓸 만한 것이 있다.");
            });
    }

    private static CaveEvent Crossroads(Setting setting)
    {
        return New("갈림길", "길이 둘로 갈린다.\n한쪽에서는 으르렁대는 소리가, 다른 쪽에서는 바람 소리가 난다.",
            new[] { "소리 나는 쪽으로  (위험도 +1, 돈을 얻는다)", "조용한 쪽으로  (위험도 -1)" },
            index =>
            {
                if (index == 1)
                {
                    setting.ChangeDanger(-1);
                    return Nothing($"바람이 잦아들었다.\n위험도 {setting.Danger}");
                }
                setting.ChangeDanger(1);
                Result result = Gain(setting, GameBalance.EventSmallMoney, "누군가 떨어뜨린 돈을 주웠다. 하지만 동굴이 술렁인다.");
                result.text += $"   위험도 {setting.Danger}";
                return result;
            });
    }

    // 먼저 다녀간 사람들의 낙서 (놀이의 요령)
    private static readonly string[] _graffiti =
    {
        "\"노란 불빛을 단 녀석은 도망만 친다. 돈이 많다더라.\"",
        "\"등 뒤에서 부딪치면 늘 먼저 때릴 수 있다.\"",
        "\"고리가 겹치는 순간에 눌러라. 일찍 누르면 아프다.\"",
        "\"집에 가면 동굴이 조용해진다. 욕심부리지 마라.\"",
        "\"빨리 걷는 쪽이 먼저 때린다. 장화를 아끼지 마라.\"",
        "\"가끔 상자가 입맛을 다신다.\"",
        "\"그대로 맞으면 콤보가 끊긴다. 막기만 해도 남는다.\"",
        "\"힘을 모으는 녀석 앞에서는 꼭 막을 준비를 해라.\"",
        "\"깊이 내려갈수록 돈도 커진다. 적도 그렇다.\"",
        "\"세 번 안에 잡지 못하면 터지는 녀석이 있다.\"",
    };

    private static CaveEvent Graffiti(Setting setting)
    {
        return New("낙서한 벽", "누군가 벽에 빼곡히 글을 남겼다.\n글씨가 삐뚤빼뚤하다.",
            new[] { "읽어 본다", "나도 한 줄 쓴다", "지나친다" },
            index =>
            {
                if (index == 2) return Nothing("낙서는 나쁜 짓이다.");
                if (index == 1) return Healed(GameBalance.EventHealRatio * 0.5f, $"\"{Characters.Name(Characters.Current)} 다녀감.\" 뿌듯하다.");
                return Nothing(_graffiti[UnityEngine.Random.Range(0, _graffiti.Length)]);
            });
    }
    #endregion
}
