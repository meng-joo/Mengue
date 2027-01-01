using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>게시판에 걸린 의뢰 하나. RunData 에 들어가 함께 저장된다.</summary>
[Serializable]
public class QuestState
{
    /// <summary>종류. GameBalance.Quest...</summary>
    public int type;
    public int target;
    public int progress;
    /// <summary>보상 종류. GameBalance.QuestReward...</summary>
    public int reward;
    /// <summary>보상 양. 돈이면 "일반 적 한 마리가 주는 돈"의 배수 x10, 스킬이면 개수.</summary>
    public int amount;
}

/// <summary>
/// 의뢰. 집의 게시판에 세 개가 걸려 있고, 조건을 채운 뒤 게시판에 가면 보상을 받고 새 의뢰로 바뀐다.
/// 한 판(RunData) 안에서만 이어지며 죽으면 함께 사라진다.
/// 게임 곳곳에서 한 일을 <see cref="Report"/> 로 알려 주면 여기서 맞는 의뢰의 진행도를 올린다.
/// </summary>
public static class Quests
{
    /// <summary>게시판의 빈자리를 새 의뢰로 채운다.</summary>
    public static void Fill(RunData run)
    {
        if (run.quests == null) run.quests = new List<QuestState>();

        while (run.quests.Count < GameBalance.QuestBoardSize)
        {
            run.quests.Add(NewQuest(run));
        }
    }

    // 게시판에 이미 있는 종류는 피해서 하나 만든다
    private static QuestState NewQuest(RunData run)
    {
        int type = 0;
        for (int attempt = 0; attempt < 40; attempt++)
        {
            type = UnityEngine.Random.Range(0, GameBalance.QuestTypeCount);
            if (!HasType(run, type)) break;
        }

        QuestState quest = new QuestState();
        quest.type = type;
        quest.target = UnityEngine.Random.Range(GameBalance.QuestTargetMin(type), GameBalance.QuestTargetMax(type) + 1);
        quest.reward = GameBalance.QuestReward(type);
        quest.amount = GameBalance.QuestAmount(type);

        // 목표가 클수록 돈 보상도 그만큼 크다
        if (quest.reward == GameBalance.QuestRewardMoney)
        {
            quest.amount = Mathf.Max(1, Mathf.RoundToInt(quest.amount * quest.target / (float)GameBalance.QuestTargetMin(type)));
        }
        return quest;
    }

    private static bool HasType(RunData run, int type)
    {
        for (int i = 0; i < run.quests.Count; i++)
        {
            if (run.quests[i].type == type) return true;
        }
        return false;
    }

    public static bool IsDone(QuestState quest)
    {
        return quest.progress >= quest.target;
    }

    /// <summary>한 일을 알린다 (적을 잡았다, 상자를 열었다...). 맞는 의뢰가 있으면 진행도가 오른다.</summary>
    public static void Report(int type, int amount = 1)
    {
        RunData run = GameManager.Run;
        if (run == null || run.quests == null) return;

        for (int i = 0; i < run.quests.Count; i++)
        {
            QuestState quest = run.quests[i];
            if (quest.type != type || IsDone(quest)) continue;

            quest.progress = Mathf.Min(quest.target, quest.progress + amount);
            if (IsDone(quest)) Announce(quest);
        }
    }

    /// <summary>"어떤 값에 도달했다"를 알린다 (위험도). 지금까지의 가장 큰 값이 진행도가 된다.</summary>
    public static void ReportReached(int type, int value)
    {
        RunData run = GameManager.Run;
        if (run == null || run.quests == null) return;

        for (int i = 0; i < run.quests.Count; i++)
        {
            QuestState quest = run.quests[i];
            if (quest.type != type || IsDone(quest) || value <= quest.progress) continue;

            quest.progress = Mathf.Min(quest.target, value);
            if (IsDone(quest)) Announce(quest);
        }
    }

    private static void Announce(QuestState quest)
    {
        PlayerBehave player = PlayerBehave.instance;
        if (player == null || player._stateUI == null) return;

        player._stateUI.ShowInfo("의뢰 완료!\n집의 게시판에서 보상");
        if (SoundClips.instance != null) SoundClips.instance.PlayEffect(0, 0.8f, 1.35f);
    }

    /// <summary>의뢰의 내용. 예: "적 5마리 처치"</summary>
    public static string Title(QuestState quest)
    {
        switch (quest.type)
        {
            case GameBalance.QuestKill: return $"적 {quest.target}마리 처치";
            case GameBalance.QuestBoss: return "보스 처치";
            case GameBalance.QuestChest: return $"상자 {quest.target}개 열기";
            case GameBalance.QuestParry: return $"완벽한 패링 {quest.target}번";
            case GameBalance.QuestCoin: return $"코인 {quest.target}개 줍기";
            case GameBalance.QuestCounter: return $"반격 {quest.target}번 성공";
            case GameBalance.QuestDanger: return $"위험도 {quest.target} 도달";
            case GameBalance.QuestLuck: return $"행운 칸 {quest.target}번 쓰기";
        }
        return "?";
    }

    /// <summary>보상을 글자로. 예: "$120", "공격 스킬 +4"</summary>
    public static string RewardText(QuestState quest)
    {
        switch (quest.reward)
        {
            case GameBalance.QuestRewardAttackSkill: return $"공격 스킬 +{quest.amount}";
            case GameBalance.QuestRewardHealSkill: return $"회복 스킬 +{quest.amount}";
        }
        return "$" + MoneyReward(quest).ToString("N0");
    }

    private static int MoneyReward(QuestState quest)
    {
        return GameBalance.RewardMoney(GameManager.RewardUnit, quest.amount / 10f);
    }

    /// <summary>끝낸 의뢰의 보상을 모두 주고 새 의뢰로 바꾼다. 받은 것을 한 줄씩 lines 에 적는다. 받은 의뢰의 수를 돌려준다.</summary>
    public static int ClaimAll(RunData run, List<string> lines)
    {
        int claimed = 0;

        for (int i = 0; i < run.quests.Count; i++)
        {
            QuestState quest = run.quests[i];
            if (!IsDone(quest)) continue;

            lines.Add($"{Title(quest)}:  {RewardText(quest)}");
            Give(run, quest);
            run.questsDone++;
            claimed++;

            run.quests.RemoveAt(i);
            run.quests.Insert(i, NewQuest(run));
        }
        return claimed;
    }

    private static void Give(RunData run, QuestState quest)
    {
        switch (quest.reward)
        {
            case GameBalance.QuestRewardAttackSkill:
                AddSkill(run, GameBalance.SkillAttack, quest.amount);
                break;
            case GameBalance.QuestRewardHealSkill:
                AddSkill(run, GameBalance.SkillHeal, quest.amount);
                break;
            default:
                GameManager.AddMoney(MoneyReward(quest));
                break;
        }
    }

    /// <summary>스킬을 준다. 가질 수 있는 수를 넘는 만큼은 버려진다. 실제로 늘어난 수를 돌려준다.</summary>
    public static int AddSkill(RunData run, int skill, int count)
    {
        int before = run.skillCount[skill];
        run.skillCount[skill] = Mathf.Min(Mathf.Max(before, GameManager.SkillLimit), before + count);
        return run.skillCount[skill] - before;
    }
}
