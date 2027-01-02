using UnityEngine;

/// <summary>
/// 진행 상황 자동 저장과 이어하기. 저장 칸은 하나뿐이고, 내용은 GameManager.Run(RunData) 그대로다.
///  - 저장하는 때: 집·동굴에 도착했을 때, 상점에서 나올 때, 아이템을 뽑거나 바꿔 꼈을 때, 전투가 끝났을 때, 게임을 끌 때
///  - 지우는 때: 죽었을 때, 클리어했을 때
///  - 저장하지 않는 것: 맵 위의 위치(플레이어·적·코인). 이어하면 집에서 시작한다.
/// </summary>
public static class SaveGame
{
    /// <summary>저장 형식의 버전. RunData 의 내용이 바뀌면 올린다. (예전 저장은 무시된다)</summary>
    public const int Version = 8;
    /// <summary>퀘스트가 생기기 전의 저장. 퀘스트만 비어 있을 뿐 나머지는 같아서 그대로 이어 쓴다.</summary>
    private const int VersionBeforeQuests = 2;
    /// <summary>캐릭터가 생기기 전의 저장. 맹그로 하던 판이다.</summary>
    private const int VersionBeforeCharacters = 3;
    /// <summary>이속이 생기기 전의 저장. 이속 강화를 0단계로 더하고 이어받는다.</summary>
    private const int VersionBeforeSpeed = 4;
    /// <summary>아이템(무기·투구·갑옷)이 생기기 전의 저장. 빈 가방으로 이어받는다. 그때의 "아이템" 은 지금의 맹파워다.</summary>
    private const int VersionBeforeGear = 5;
    /// <summary>동굴의 층이 생기기 전의 저장. 지금 가진 돈으로 열릴 층을 정한다.</summary>
    private const int VersionBeforeFloors = 6;
    /// <summary>훈련장과 오락실이 생기기 전의 저장. 시험을 하나도 보지 않은 것으로 이어받는다.</summary>
    private const int VersionBeforeHome = 7;

    /// <summary>true인 동안에는 저장하지 않는다. (죽었거나 클리어한 뒤 새로 시작하기 전)</summary>
    public static bool Suspended;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Suspended = false;
    }

    public static bool HasSave
    {
        get { return Load() != null; }
    }

    /// <summary>지금 상태를 저장한다. 저장하면 안 되는 순간이면 아무것도 하지 않는다.</summary>
    public static void Save()
    {
        Profile.Flush();        // 해금·숙련 기록은 판의 저장과 상관없이 쓴다

        if (Suspended) return;
        if (GameManager.PickPending) return;    // 아직 캐릭터를 고르지 않은 판은 저장하지 않는다 (다시 켜면 선택 화면부터)
        if (GameManager.instance == null || GameManager.Run == null) return;                // 메인 게임 씬이 아니다
        if (PlayerBehave._playerState == PlayerBehave.PlayerState.BATTLE) return;           // 전투 중의 값은 저장하지 않는다 (끝나면 저장된다)

        GamePrefs.SetString(GamePrefs.SaveSlot, JsonUtility.ToJson(GameManager.Run));
        GamePrefs.Save();
    }

    /// <summary>저장된 내용을 읽는다. 없거나 읽을 수 없으면 null.</summary>
    public static RunData Load()
    {
        string json = GamePrefs.GetString(GamePrefs.SaveSlot, "");
        if (string.IsNullOrEmpty(json)) return null;

        RunData data;
        try
        {
            data = JsonUtility.FromJson<RunData>(json);
        }
        catch (System.ArgumentException)
        {
            return null;
        }

        if (data != null && data.version == VersionBeforeQuests)
        {
            data.quests = new System.Collections.Generic.List<QuestState>();
            data.questsDone = 0;
            data.version = VersionBeforeCharacters;
        }

        if (data != null && data.version == VersionBeforeCharacters)
        {
            data.character = GameBalance.CharMeng;
            data.version = VersionBeforeSpeed;
        }

        if (data != null && data.version == VersionBeforeSpeed)
        {
            if (data.upgradeLevel != null && data.upgradeLevel.Length == GameBalance.UpgradeSpeed) System.Array.Resize(ref data.upgradeLevel, GameBalance.UpgradeCount);
            data.version = VersionBeforeGear;
        }

        if (data != null && data.version == VersionBeforeGear)
        {
            data.gearBag = new System.Collections.Generic.List<int>();
            data.gearWorn = new int[Gear.SlotCount];
            data.version = VersionBeforeFloors;
        }

        if (data != null && data.version == VersionBeforeFloors)
        {
            data.bestMoney = data.money;
            data.floor = data.floorTold = 1;
            data.version = VersionBeforeHome;
        }

        if (data != null && data.version == VersionBeforeHome)
        {
            data.training = data.arcadePlays = 0;
            data.examKills = data.arcadeKills = -1;
            data.version = Version;
        }
        if (data != null) Gear.Clean(data);

        // 손상됐거나 다른 버전의 저장은 쓰지 않는다
        return data != null && data.IsValid(ItemInfo.Count) ? data : null;
    }

    public static void Delete()
    {
        GamePrefs.DeleteKey(GamePrefs.SaveSlot);
        GamePrefs.Save();
    }
}
