using UnityEngine;

/// <summary>
/// 진행 상황 자동 저장과 이어하기. 저장 칸은 하나뿐이다.
///  - 저장하는 때: 코인을 주웠을 때, 상점에서 나올 때, 전투가 끝났을 때, 게임을 끌 때
///  - 지우는 때: 죽었을 때, 클리어했을 때
///  - 저장하지 않는 것: 맵 위의 위치(플레이어·적·코인). 이어하면 맵은 새 게임처럼 다시 깔린다.
/// </summary>
public static class SaveGame
{
    private const int Version = 1;

    /// <summary>true인 동안에는 저장하지 않는다. (죽었거나 클리어한 뒤 새로 시작하기 전, 저장을 되돌리는 중)</summary>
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
        if (Suspended) return;

        PlayerBehave player = PlayerBehave.instance;
        if (player == null) return;                                     // 메인 게임 씬이 아니거나 아직 맵을 까는 중
        if (Moving._playerState == Moving.PlayerState.BATTLE) return;   // 전투 중의 값은 저장하지 않는다 (끝나면 저장된다)

        RandomGacha gacha = player._storeUI._randomGacha;
        if (gacha.IsDrawPending) return;                                // 뽑기 값은 냈는데 아이템이 아직 정해지지 않았다

        SaveData data = new SaveData();
        data.version = Version;

        Moving.WriteTo(data);
        player._storeUI.WriteTo(data);

        SkillUI skill = player._skillUI;
        data.skillCount = (int[])skill._skillCount.Clone();
        data.skillLimit = skill.skillLimite;
        data.runValue = skill.runvalue;

        data.items = new int[gacha.AcquiredItems.Count];
        for (int i = 0; i < data.items.Length; i++) data.items[i] = gacha.AcquiredItems[i];

        data.coinSpawnDelay = player._backGround.coinSpawnDeley;
        data.maxCoinCount = player._backGround.maxCoinCount;
        data.cameraSize = player.maincam.orthographicSize;

        GamePrefs.SetString(GamePrefs.SaveSlot, JsonUtility.ToJson(data));
        GamePrefs.Save();
    }

    /// <summary>저장된 내용을 읽는다. 없거나 읽을 수 없으면 null.</summary>
    public static SaveData Load()
    {
        string json = GamePrefs.GetString(GamePrefs.SaveSlot, "");
        if (string.IsNullOrEmpty(json)) return null;

        SaveData data;
        try
        {
            data = JsonUtility.FromJson<SaveData>(json);
        }
        catch (System.ArgumentException)
        {
            return null;
        }

        return IsValid(data) ? data : null;
    }

    public static void Delete()
    {
        GamePrefs.DeleteKey(GamePrefs.SaveSlot);
        GamePrefs.Save();
    }

    /// <summary>씬에 있는 오브젝트들에 저장 내용을 되돌린다. 각 스크립트의 Start가 끝난 뒤에 불러야 한다.</summary>
    public static void ApplyToScene(SaveData data, PlayerBehave player, BackGround backGround)
    {
        player._storeUI.ReadFrom(data);

        SkillUI skill = player._skillUI;
        skill._skillCount[0] = data.skillCount[0];
        skill._skillCount[1] = data.skillCount[1];
        skill.skillLimite = data.skillLimit;
        skill.runvalue = data.runValue;

        RandomGacha gacha = player._storeUI._randomGacha;
        for (int i = 0; i < data.items.Length; i++) gacha.RestoreItem(data.items[i]);

        backGround.coinSpawnDeley = data.coinSpawnDelay;
        backGround.maxCoinCount = data.maxCoinCount;
        player.maincam.orthographicSize = data.cameraSize;

        player._stateUI.UpdateStateText();
    }

    /// <summary>적 강화 레벨에 따라 상점에서 추가로 만들어졌던 적의 수. (StoreUI.UpgradeState와 같은 규칙)</summary>
    public static int ExtraEnemies(SaveData data)
    {
        return (data.upgradeLevel[4] + 1) / 11;
    }

    public static int ExtraBosses(SaveData data)
    {
        return (data.upgradeLevel[4] + 1) / 25;
    }

    // 손상됐거나 다른 버전의 저장은 쓰지 않는다 (0으로 나누기 같은 문제가 생기지 않게 값의 범위도 본다)
    private static bool IsValid(SaveData data)
    {
        if (data == null || data.version != Version) return false;
        if (data.upgradePrice == null || data.upgradePrice.Length != 5) return false;
        if (data.upgradeLevel == null || data.upgradeLevel.Length != 5) return false;
        if (data.skillCount == null || data.skillCount.Length != 2) return false;
        if (data.items == null || data.items.Length > 5) return false;
        if (data.sale < 1 || data.runValue < 1 || data.skillLimit < 1 || data.passive100m < 1) return false;
        if (data.cameraSize <= 0f || data.coinSpawnDelay <= 0f) return false;
        return true;
    }
}
