using System;
using System.Collections.Generic;

/// <summary>이번 판에 싸운 수와 막은 수. 죽은 뒤의 결과 화면과 플레이 기록이 읽는다. 세는 곳은 <see cref="PlayLog"/>.</summary>
[Serializable]
public class RunStats
{
    /// <summary>싸운 수와 그것을 시작한 까닭 (기습, 보스에게 도전, 들킴), 도망친 수.</summary>
    public int fights, ambushes, challenges, caught, flees;
    /// <summary>적의 공격을 완벽하게 막은 수, 막은 수, 그대로 맞은 수.</summary>
    public int perfect, guarded, missed;
}

/// <summary>
/// 한 판의 진행 상황 전부. 저장 파일의 내용이기도 하다. (GameManager.Run)
/// 공격력·최대 체력 같은 값은 여기 없다. 강화 단계와 낀 아이템·맹파워로 GameManager.Recalculate 가 계산한다.
/// 진행에 영향을 주는 값을 새로 만들면 여기에 넣고 SaveGame.Version 을 올린다.
/// </summary>
[Serializable]
public class RunData
{
    public int version;

    public int money;
    public int health;

    /// <summary>이번 판의 캐릭터 (<see cref="GameBalance.CharMeng"/> ...). 판이 시작될 때 고르고 바뀌지 않는다.</summary>
    public int character;

    /// <summary>상점 강화 단계. 순서는 GameBalance.Upgrade...</summary>
    public int[] upgradeLevel = new int[GameBalance.UpgradeCount];
    /// <summary>가진 스킬 수. [0] 공격, [1] 회복</summary>
    public int[] skillCount = new int[2];

    /// <summary>뽑은 맹파워 전부 (RandomGacha.items 의 번호, 뽑은 순서).</summary>
    public List<int> ownedItems = new List<int>();
    /// <summary>맹파워를 낀 칸. 맹파워의 번호, 비어 있으면 -1.</summary>
    public int[] equipped = new int[GameBalance.EquipSlotCount];
    /// <summary>맹파워 '운명'이 올려 주는 능력치. -1: 아직 안 정해짐, 0: 공격력, 1: 방어력, 2: 체력</summary>
    public int fateStat = -1;
    public int gachaCount;

    /// <summary>가방에 든 아이템 (무기·투구·갑옷), 얻은 순서. 낀 것은 들어 있지 않다. 숫자의 뜻은 <see cref="Gear"/>.</summary>
    public List<int> gearBag = new List<int>();
    /// <summary>끼고 있는 무기, 투구, 갑옷. 비어 있으면 0.</summary>
    public int[] gearWorn = new int[Gear.SlotCount];

    /// <summary>이번 판에 한 번에 가지고 있던 가장 많은 돈 (층이 열리는 조건).</summary>
    public int bestMoney;
    /// <summary>마지막으로 간 동굴의 층 (1부터).</summary>
    public int floor = 1;
    /// <summary>열렸다고 알려 준 가장 깊은 층.</summary>
    public int floorTold = 1;

    public int kills;
    public int bossKills;
    public float playTime;
    public RunStats stats = new RunStats();
    /// <summary>이 판을 시작한 때. 플레이 기록에서 어느 판의 싸움인지 알아보는 데만 쓴다.</summary>
    public string started = "";

    /// <summary>싸우는 중에 저장했으면 그때 도망치면 잃을 돈, 아니면 -1. 이대로 게임을 끄면 이어할 때 이만큼 잃는다 (<see cref="SaveGame"/>).</summary>
    public int fleeCost = -1;
    /// <summary>싸우다가 꺼서 방금 잃은 돈. 집에 도착하면 알려 주고 -1 로 되돌린다 (저장하지 않는다).</summary>
    [NonSerialized] public int quitLoss = -1;

    /// <summary>훈련장의 시험을 몇 단계까지 통과했는지. 통과한 만큼 능력치가 올라 있다 (GameBalance.ExamSteps).</summary>
    public int training;
    /// <summary>마지막으로 시험을 보았을 때까지 잡은 적의 수. 그 뒤로 적을 잡아야 다시 볼 수 있다.</summary>
    public int examKills = -1;
    /// <summary>오락실: 마지막으로 판이 다시 찼을 때까지 잡은 적의 수와, 그 뒤로 한 판 수.</summary>
    public int arcadeKills = -1;
    public int arcadePlays;

    /// <summary>대자보에 걸려 있는 퀘스트 (<see cref="GameBalance.QuestBoardSize"/>개까지).</summary>
    public List<QuestState> quests = new List<QuestState>();
    /// <summary>지금까지 끝내고 보상을 받은 퀘스트 수.</summary>
    public int questsDone;

    public static RunData CreateNew(PlayerDataSO start)
    {
        RunData run = new RunData();
        run.version = SaveGame.Version;
        run.money = run.bestMoney = start.currentMoney;
        run.health = start.playerHealth;
        run.skillCount[GameBalance.SkillAttack] = GameBalance.StartAttackSkill;
        run.skillCount[GameBalance.SkillHeal] = GameBalance.StartHealSkill;
        for (int i = 0; i < run.equipped.Length; i++) run.equipped[i] = -1;
        return run;
    }

    public bool Owns(int item)
    {
        return ownedItems.Contains(item);
    }

    /// <summary>그 맹파워를 낀 칸. 끼지 않았으면 -1.</summary>
    public int EquipSlotOf(int item)
    {
        for (int i = 0; i < equipped.Length; i++)
        {
            if (equipped[i] == item) return i;
        }
        return -1;
    }

    public bool IsEquipped(int item)
    {
        return EquipSlotOf(item) >= 0;
    }

    /// <summary>비어 있는 첫 장착 칸. 없으면 -1.</summary>
    public int FirstFreeSlot()
    {
        return EquipSlotOf(-1);
    }

    public int EquippedCount()
    {
        int count = 0;
        for (int i = 0; i < equipped.Length; i++)
        {
            if (equipped[i] >= 0) count++;
        }
        return count;
    }

    /// <summary>손상됐거나 다른 버전의 저장인지 확인한다. itemCount 는 게임에 있는 맹파워의 수.</summary>
    public bool IsValid(int itemCount)
    {
        if (version != SaveGame.Version) return false;
        if (money < 0 || health < 1) return false;
        if (!Characters.IsValid(character)) return false;
        if (upgradeLevel == null || upgradeLevel.Length != GameBalance.UpgradeCount) return false;
        if (skillCount == null || skillCount.Length != 2) return false;
        if (ownedItems == null || equipped == null || equipped.Length != GameBalance.EquipSlotCount) return false;

        for (int i = 0; i < upgradeLevel.Length; i++)
        {
            if (upgradeLevel[i] < 0 || upgradeLevel[i] > GameBalance.UpgradeMaxLevel(i)) return false;
        }

        if (skillCount[0] < 0 || skillCount[1] < 0) return false;
        if (skillCount[0] > GameBalance.SkillLimitWithBag || skillCount[1] > GameBalance.SkillLimitWithBag) return false;

        for (int i = 0; i < ownedItems.Count; i++)
        {
            if (ownedItems[i] < 0 || ownedItems[i] >= itemCount) return false;
            if (ownedItems.IndexOf(ownedItems[i]) != i) return false;   // 같은 맹파워가 두 번
        }

        for (int i = 0; i < equipped.Length; i++)
        {
            if (equipped[i] == -1) continue;
            if (!ownedItems.Contains(equipped[i])) return false;
            if (EquipSlotOf(equipped[i]) != i) return false;            // 같은 맹파워를 두 칸에
        }

        if (bestMoney < 0 || bossKills < 0 || floor < 1 || floor > GameBalance.FloorCount || floorTold < 1) return false;
        if (fateStat < -1 || fateStat > 2 || gachaCount < 0) return false;
        if (training < 0 || training > GameBalance.ExamCount || arcadePlays < 0) return false;
        if (gearBag == null || gearBag.Count > GameBalance.GearBagSize || gearWorn == null || gearWorn.Length != Gear.SlotCount) return false;

        if (quests == null || quests.Count > GameBalance.QuestBoardSize || questsDone < 0) return false;
        for (int i = 0; i < quests.Count; i++)
        {
            QuestState quest = quests[i];
            if (quest == null || quest.type < 0 || quest.type >= GameBalance.QuestTypeCount) return false;
            if (quest.target < 1 || quest.progress < 0 || quest.amount < 1) return false;
            if (quest.reward < GameBalance.QuestRewardMoney || quest.reward > GameBalance.QuestRewardHealSkill) return false;
        }
        return true;
    }
}
