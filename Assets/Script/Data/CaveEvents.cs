using System;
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
/// 이벤트 칸의 내용 모음. 칸을 쓸 때 <see cref="Draw"/> 로 하나를 뽑는다.
/// 돈은 "지금 단계의 일반 적 한 마리가 주는 돈"(GameManager.RewardUnit)을 기준으로 하고 위험도만큼 더 준다. 값은 GameBalance 의 Event... 에 있다.
/// 새 이벤트를 만들려면 아래처럼 메서드를 하나 쓰고 Draw 의 목록에 넣는다.
/// </summary>
public static class CaveEvents
{
    public const int FightNone = 0;
    /// <summary>싸움이 난다. 내가 먼저 공격한다.</summary>
    public const int FightAmbush = 1;
    /// <summary>싸움이 난다. 적이 먼저 공격한다.</summary>
    public const int FightCaught = 2;

    public struct Result
    {
        public string text;
        public int fight;

        public Result(string text, int fight = FightNone)
        {
            this.text = text;
            this.fight = fight;
        }
    }

    public static CaveEvent Draw(Setting setting)
    {
        switch (UnityEngine.Random.Range(0, 7))
        {
            case 0: return Merchant(setting);
            case 1: return Altar(setting);
            case 2: return SleepingEnemy(setting);
            case 3: return Well(setting);
            case 4: return Gambler();
            case 5: return Scarecrow();
        }
        return Crossroads(setting);
    }

    #region 결과를 적용하는 도우미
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
        int before = GameManager.Run.health;
        GameManager.Heal(Mathf.RoundToInt(GameManager.MaxHealth * ratio));
        return GameManager.Run.health - before;
    }

    /// <summary>최대 체력의 ratio 만큼 잃는다 (1은 남는다). 잃은 양을 돌려준다.</summary>
    private static int Hurt(float ratio)
    {
        RunData run = GameManager.Run;
        int before = run.health;
        run.health = Mathf.Max(1, run.health - Mathf.RoundToInt(GameManager.MaxHealth * ratio));
        return before - run.health;
    }

    private static int AddSkill(int skill, int count)
    {
        return Quests.AddSkill(GameManager.Run, skill, count);
    }
    #endregion

    #region 이벤트
    private static CaveEvent Merchant(Setting setting)
    {
        int price = Price(GameBalance.EventPrice);
        int heal = Mathf.RoundToInt(GameBalance.EventHealRatio * 100f);

        CaveEvent cave = new CaveEvent();
        cave.title = "떠돌이 상인";
        cave.text = "낡은 보따리를 멘 상인이 길을 막는다.\n\"싸게 줄게. 하나 골라 봐.\"";
        cave.choices = new[]
        {
            $"물약을 산다  (-${price}, 체력 +{heal}%)",
            $"공격 스킬 {GameBalance.EventAttackSkill}개를 산다  (-${price})",
            "지나친다",
        };
        cave.pick = index =>
        {
            if (index == 2) return new Result("상인은 어깨를 으쓱하고 떠났다.");
            if (GameManager.Run.money < price) return new Result("돈이 모자라다. 상인이 혀를 차며 떠났다.");

            GameManager.AddMoney(-price);
            if (index == 0) return new Result($"쓴 물약을 들이켰다.\n체력 +{Heal(GameBalance.EventHealRatio)}");
            return new Result($"상인에게 요령을 배웠다.\n공격 스킬 +{AddSkill(GameBalance.SkillAttack, GameBalance.EventAttackSkill)}");
        };
        return cave;
    }

    private static CaveEvent Altar(Setting setting)
    {
        int hurt = Mathf.RoundToInt(GameBalance.EventHurtRatio * 100f);

        CaveEvent cave = new CaveEvent();
        cave.title = "금이 간 제단";
        cave.text = "바닥에 금이 간 제단이 놓여 있다.\n무언가를 바치라는 듯 희미하게 빛난다.";
        cave.choices = new[]
        {
            $"피를 바친다  (체력 -{hurt}%, 돈을 얻는다)",
            "기도한다",
            "지나친다",
        };
        cave.pick = index =>
        {
            if (index == 0)
            {
                int lost = Hurt(GameBalance.EventHurtRatio);
                int money = Money(setting, GameBalance.EventBigMoney);
                GameManager.AddMoney(money);
                return new Result($"제단이 붉게 빛나더니 돈이 쏟아졌다.\n체력 -{lost},  +${money}");
            }
            if (index == 1)
            {
                if (UnityEngine.Random.value < 0.5f) return new Result($"따뜻한 빛이 몸을 감쌌다.\n체력 +{Heal(GameBalance.EventHealRatio)}");
                return new Result("아무 일도 일어나지 않았다.");
            }
            return new Result("제단을 그대로 두고 떠났다.");
        };
        return cave;
    }

    private static CaveEvent SleepingEnemy(Setting setting)
    {
        CaveEvent cave = new CaveEvent();
        cave.title = "잠든 적";
        cave.text = "적 하나가 코를 골며 자고 있다.\n옆에 두둑한 돈주머니가 보인다.";
        cave.choices = new[]
        {
            "몰래 돈주머니를 턴다",
            "깨워서 싸운다  (내가 먼저 공격)",
            "조용히 지나친다",
        };
        cave.pick = index =>
        {
            if (index == 0)
            {
                if (UnityEngine.Random.value < GameBalance.EventStealWin)
                {
                    int money = Money(setting, GameBalance.EventBigMoney);
                    GameManager.AddMoney(money);
                    return new Result($"살금살금... 성공이다!\n+${money}");
                }
                return new Result("주머니에 손이 닿는 순간 적이 눈을 떴다!", FightCaught);
            }
            if (index == 1) return new Result("자는 적을 걷어찼다. 싸움이다!", FightAmbush);
            return new Result("발소리를 죽이고 지나갔다.");
        };
        return cave;
    }

    private static CaveEvent Well(Setting setting)
    {
        int price = Price(GameBalance.EventPrice);

        CaveEvent cave = new CaveEvent();
        cave.title = "오래된 우물";
        cave.text = "맑은 물이 고인 우물이다.\n바닥에 동전 몇 개가 반짝인다.";
        cave.choices = new[]
        {
            "물을 마신다",
            $"동전을 던지고 소원을 빈다  (-${price})",
            "지나친다",
        };
        cave.pick = index =>
        {
            if (index == 0) return new Result($"시원하다. 힘이 난다.\n체력 +{Heal(GameBalance.EventHealRatio)}");
            if (index == 2) return new Result("우물을 지나쳤다.");
            if (GameManager.Run.money < price) return new Result("던질 동전이 모자라다.");

            GameManager.AddMoney(-price);
            if (setting.Danger > 0)
            {
                setting.ChangeDanger(-1);
                return new Result($"동굴이 조금 조용해진 것 같다.\n위험도 {setting.Danger}");
            }
            return new Result($"마음이 편안해졌다.\n회복 스킬 +{AddSkill(GameBalance.SkillHeal, GameBalance.EventHealSkill)}");
        };
        return cave;
    }

    private static CaveEvent Gambler()
    {
        int bet = Mathf.RoundToInt(GameManager.Run.money * GameBalance.EventBetRatio);
        int win = Mathf.RoundToInt(bet * GameBalance.EventBetPayout);

        CaveEvent cave = new CaveEvent();
        cave.title = "도박꾼";
        cave.text = "\"한 판 어때? 이기면 두 배 넘게 돌려주지.\"\n도박꾼이 주사위를 흔든다.";
        cave.choices = new[]
        {
            $"${bet}을 건다  (이기면 ${win})",
            "거절한다",
        };
        cave.pick = index =>
        {
            if (index == 1) return new Result("\"겁쟁이로군.\" 도박꾼이 웃으며 사라졌다.");
            if (bet < 1) return new Result("\"빈털터리잖아?\" 도박꾼이 코웃음을 쳤다.");

            GameManager.AddMoney(-bet);
            if (UnityEngine.Random.value < GameBalance.EventBetWin)
            {
                GameManager.AddMoney(win);
                return new Result($"주사위가 멈췄다... 이겼다!\n+${win - bet}");
            }
            return new Result($"주사위가 멈췄다... 졌다.\n-${bet}");
        };
        return cave;
    }

    private static CaveEvent Scarecrow()
    {
        CaveEvent cave = new CaveEvent();
        cave.title = "훈련용 허수아비";
        cave.text = "누군가 세워 둔 허수아비가 있다.\n몸을 풀기에 딱 좋아 보인다.";
        cave.choices = new[]
        {
            "마구 때린다",
            "막는 연습을 한다",
        };
        cave.pick = index =>
        {
            if (index == 0) return new Result($"손에 감이 잡힌다.\n공격 스킬 +{AddSkill(GameBalance.SkillAttack, GameBalance.EventAttackSkill)}");
            return new Result($"숨 고르는 법을 익혔다.\n회복 스킬 +{AddSkill(GameBalance.SkillHeal, GameBalance.EventHealSkill)}");
        };
        return cave;
    }

    private static CaveEvent Crossroads(Setting setting)
    {
        CaveEvent cave = new CaveEvent();
        cave.title = "갈림길";
        cave.text = "길이 둘로 갈린다.\n한쪽에서는 으르렁대는 소리가, 다른 쪽에서는 바람 소리가 난다.";
        cave.choices = new[]
        {
            "소리 나는 쪽으로  (위험도 +1, 돈을 얻는다)",
            "조용한 쪽으로  (위험도 -1)",
        };
        cave.pick = index =>
        {
            if (index == 0)
            {
                setting.ChangeDanger(1);
                int money = Money(setting, GameBalance.EventSmallMoney);
                GameManager.AddMoney(money);
                return new Result($"누군가 떨어뜨린 돈을 주웠다. 하지만 동굴이 술렁인다.\n+${money},  위험도 {setting.Danger}");
            }

            setting.ChangeDanger(-1);
            return new Result($"바람이 잦아들었다.\n위험도 {setting.Danger}");
        };
        return cave;
    }
    #endregion
}
