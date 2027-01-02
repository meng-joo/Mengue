using System;
using UnityEngine;

/// <summary>저장되는 내용 (<see cref="Profile"/>).</summary>
[Serializable]
public class ProfileData
{
    public int version = Profile.Version;

    /// <summary>풀린 캐릭터. 맹그는 늘 true.</summary>
    public bool[] unlocked = new bool[Characters.Count];
    /// <summary>풀린 뒤 아직 선택 화면에서 보지 않은 캐릭터 ("NEW" 표시).</summary>
    public bool[] fresh = new bool[Characters.Count];
    /// <summary>숙련: 그 캐릭터로 잡은 적 수 (전용 커맨드가 열린다).</summary>
    public int[] kills = new int[Characters.Count];

    /// <summary>만나 본 적과 잡은 수 (EnemyKinds 의 번호 순서). 처음 만난 적은 어떤 적인지 알려 준다.</summary>
    public bool[] foeSeen = new bool[EnemyKinds.Count];
    public int[] foeKills = new int[EnemyKinds.Count];

    public int parries;         // 완벽한 패링
    public int ambushes;        // 기습으로 시작한 전투
    public int luckJackpots;    // 행운 칸의 대박
    public int clears;          // 클리어
    public int bestMoney;       // 한 판에서 가장 많이 가졌던 돈
    public int gears;           // 주운 아이템

    /// <summary>열린 집의 건물 (Buildings 의 번호 순서).</summary>
    public bool[] homeOpen = new bool[Buildings.Count];
    /// <summary>주워 본 아이템 (표의 번호). 32개씩 숫자 하나에 담는다.</summary>
    public int[] gearFound = new int[0];

    /// <summary>마지막으로 고른 캐릭터. 다음 판의 선택 화면이 여기서 시작한다.</summary>
    public int lastCharacter;

    /// <summary>요즘 적의 공격을 완벽하게 막은 비율과 막은 비율 (연습과 시험은 빼고). 보스를 이길 만한지 볼 때 쓴다 (BossCheck).</summary>
    public float perfectRate = GameBalance.ParryFirstPerfect;
    public float guardRate = GameBalance.ParryFirstGuard;
}

/// <summary>
/// 판이 끝나도(죽어도) 남는 기록: 캐릭터 해금, 해금 조건의 진행, 캐릭터별 숙련, 열린 집의 건물, 도감.
/// 한 판의 저장(<see cref="SaveGame"/>)과 다른 칸에 저장한다. 조건이 채워지는 곳에서 Report... 를 부르면 된다.
/// 자주 바뀌므로 값만 바꿔 두고, 실제로 쓰는 것은 <see cref="Flush"/> (자동 저장·죽음·클리어·해금 때).
/// </summary>
public static class Profile
{
    public const int Version = 1;

    /// <summary>캐릭터가 풀렸을 때 부른다 (화면의 안내. StateUI 가 넣는다).</summary>
    public static Action<int> Notify;

    private static ProfileData _data;
    private static bool _dirty;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        _data = null;
        _dirty = false;
        Notify = null;
    }

    public static ProfileData Data
    {
        get
        {
            if (_data == null) _data = Load();
            return _data;
        }
    }

    private static ProfileData Load()
    {
        ProfileData data = null;
        string json = GamePrefs.GetString(GamePrefs.ProfileSlot, "");
        if (!string.IsNullOrEmpty(json))
        {
            try { data = JsonUtility.FromJson<ProfileData>(json); }
            catch (ArgumentException) { data = null; }
        }

        if (data == null || data.version != Version) data = new ProfileData();

        // 손상됐거나 캐릭터 수가 달라진 저장도 읽을 수 있게 길이를 맞춘다
        data.unlocked = Fit(data.unlocked, Characters.Count);
        data.fresh = Fit(data.fresh, Characters.Count);
        data.kills = Fit(data.kills, Characters.Count);
        data.foeSeen = Fit(data.foeSeen, EnemyKinds.Count);
        data.foeKills = Fit(data.foeKills, EnemyKinds.Count);
        data.homeOpen = Fit(data.homeOpen, Buildings.Count);
        if (data.gearFound == null) data.gearFound = new int[0];
        data.unlocked[GameBalance.CharMeng] = true;
        if (!Characters.IsValid(data.lastCharacter) || !data.unlocked[data.lastCharacter]) data.lastCharacter = GameBalance.CharMeng;
        return data;
    }

    private static T[] Fit<T>(T[] array, int count)
    {
        if (array != null && array.Length == count) return array;

        T[] fitted = new T[count];
        if (array != null) Array.Copy(array, fitted, Mathf.Min(array.Length, fitted.Length));
        return fitted;
    }

    /// <summary>바뀐 것이 있으면 저장한다.</summary>
    public static void Flush()
    {
        if (!_dirty || _data == null) return;
        _dirty = false;

        GamePrefs.SetString(GamePrefs.ProfileSlot, JsonUtility.ToJson(_data));
        GamePrefs.Save();
    }

    #region 읽기
    public static bool IsUnlocked(int character)
    {
        return Characters.IsValid(character) && Data.unlocked[character];
    }

    public static bool IsFresh(int character)
    {
        return Data.fresh[character];
    }

    public static int Kills(int character)
    {
        return Data.kills[character];
    }

    public static int UnlockedCount
    {
        get
        {
            int count = 0;
            for (int i = 0; i < Characters.Count; i++)
            {
                if (Data.unlocked[i]) count++;
            }
            return count;
        }
    }

    /// <summary>지금까지 잡은 적의 수 (모든 판, 모든 캐릭터).</summary>
    public static int TotalKills
    {
        get
        {
            int total = 0;
            for (int i = 0; i < Data.kills.Length; i++) total += Data.kills[i];
            return total;
        }
    }

    /// <summary>만나 본 적의 종류.</summary>
    public static int FoesMet
    {
        get
        {
            int met = 0;
            for (int i = 0; i < Data.foeSeen.Length; i++)
            {
                if (Data.foeSeen[i]) met++;
            }
            return met;
        }
    }

    /// <summary>그 아이템을 주워 본 적이 있는지. id 는 아이템 표의 번호.</summary>
    public static bool HasFound(int id)
    {
        return id / 32 < Data.gearFound.Length && (Data.gearFound[id / 32] & 1 << id % 32) != 0;
    }

    /// <summary>해금 조건이 얼마나 찼는지. 풀렸으면 now 는 target 과 같다.</summary>
    public static void Progress(int character, out int now, out int target)
    {
        ProfileData data = Data;
        switch (character)
        {
            case GameBalance.CharStone: now = data.parries; target = GameBalance.UnlockParries; break;
            case GameBalance.CharSwift: now = data.ambushes; target = GameBalance.UnlockAmbushes; break;
            case GameBalance.CharRich: now = data.bestMoney; target = GameBalance.UnlockMoney; break;
            case GameBalance.CharLucky: now = data.luckJackpots; target = GameBalance.UnlockLuckJackpots; break;
            case GameBalance.CharDark: now = data.clears; target = GameBalance.UnlockClears; break;
            default: now = 0; target = 1; break;       // 맹그, 파괴하는 자(한 번에 풀린다)
        }

        if (data.unlocked[character]) now = target;
        else now = Mathf.Clamp(now, 0, target);
    }
    #endregion

    #region 기록 (일이 일어난 곳에서 부른다. 풀린 뒤에도 계속 센다 — 시작 화면의 "시스템 정보" 가 보여 준다)
    public static void ReportParry()
    {
        ProfileData data = Data;
        data.parries++;
        _dirty = true;
        if (data.parries >= GameBalance.UnlockParries) Unlock(GameBalance.CharStone);
    }

    /// <summary>싸움에서 적의 공격 하나를 어떻게 막았는지.</summary>
    public static void ReportRing(ParryUI.Result result)
    {
        ProfileData data = Data;
        data.perfectRate = Mathf.Lerp(data.perfectRate, result == ParryUI.Result.Perfect ? 1f : 0f, GameBalance.ParryRateWeight);
        data.guardRate = Mathf.Lerp(data.guardRate, result == ParryUI.Result.Good ? 1f : 0f, GameBalance.ParryRateWeight);
        _dirty = true;
    }

    public static void ReportAmbush()
    {
        ProfileData data = Data;
        data.ambushes++;
        _dirty = true;
        if (data.ambushes >= GameBalance.UnlockAmbushes) Unlock(GameBalance.CharSwift);
    }

    public static void ReportMoney(int money)
    {
        ProfileData data = Data;
        if (money > data.bestMoney)
        {
            data.bestMoney = money;
            _dirty = true;
        }
        if (data.bestMoney >= GameBalance.UnlockMoney) Unlock(GameBalance.CharRich);
    }

    public static void ReportLuckJackpot()
    {
        ProfileData data = Data;
        data.luckJackpots++;
        _dirty = true;
        if (data.luckJackpots >= GameBalance.UnlockLuckJackpots) Unlock(GameBalance.CharLucky);
    }

    /// <summary>보스를 잡았다. danger: 잡은 순간의 위험도.</summary>
    public static void ReportBossKill(int danger)
    {
        if (danger >= GameBalance.UnlockBossDanger) Unlock(GameBalance.CharBreaker);
    }

    public static void ReportClear()
    {
        ProfileData data = Data;
        data.clears++;
        _dirty = true;
        if (data.clears >= GameBalance.UnlockClears) Unlock(GameBalance.CharDark);
        Flush();
    }

    /// <summary>그 캐릭터로 적을 잡았다 (숙련).</summary>
    public static void AddKill(int character)
    {
        if (!Characters.IsValid(character)) return;
        Data.kills[character]++;
        _dirty = true;
    }

    /// <summary>이 종류의 적과 싸우기 시작했다. 처음 만난 종류면 true.</summary>
    public static bool Meet(int kind)
    {
        if (Data.foeSeen[kind]) return false;
        Data.foeSeen[kind] = true;
        _dirty = true;
        return true;
    }

    /// <summary>이 종류의 적을 잡았다.</summary>
    public static void ReportFoe(int kind)
    {
        Data.foeKills[kind]++;
        _dirty = true;
    }

    /// <summary>아이템을 얻었다. id 는 아이템 표의 번호.</summary>
    public static void ReportGear(int id)
    {
        ProfileData data = Data;
        data.gears++;
        if (id / 32 >= data.gearFound.Length) Array.Resize(ref data.gearFound, id / 32 + 1);
        data.gearFound[id / 32] |= 1 << id % 32;
        _dirty = true;
    }

    /// <summary>집의 건물을 연다.</summary>
    public static void OpenHome(int building)
    {
        Data.homeOpen[building] = true;
        _dirty = true;
        Flush();
    }

    public static void SetLastCharacter(int character)
    {
        if (!IsUnlocked(character) || Data.lastCharacter == character) return;
        Data.lastCharacter = character;
        _dirty = true;
    }

    /// <summary>선택 화면에서 봤다 ("NEW" 표시를 지운다).</summary>
    public static void MarkSeen(int character)
    {
        if (!Data.fresh[character]) return;
        Data.fresh[character] = false;
        _dirty = true;
    }

    private static void Unlock(int character)
    {
        ProfileData data = Data;
        if (data.unlocked[character]) return;

        data.unlocked[character] = true;
        data.fresh[character] = true;
        _dirty = true;
        Flush();

        if (Notify != null) Notify(character);
    }
    #endregion

#if UNITY_EDITOR
    #region 에디터 메뉴 "Mengue" 가 부른다
    /// <summary>캐릭터와 전용 커맨드, 집의 건물을 모두 연다 (시험용).</summary>
    public static void OpenAll()
    {
        int mastered = GameBalance.CommandKills(GameBalance.CommandCount - 1);
        for (int i = 0; i < Characters.Count; i++)
        {
            Data.unlocked[i] = true;
            Data.kills[i] = Mathf.Max(Data.kills[i], mastered);
        }
        for (int i = 0; i < Buildings.Count; i++) Data.homeOpen[i] = true;
        _dirty = true;
        Flush();
    }

    /// <summary>기록을 모두 지운다.</summary>
    public static void Clear()
    {
        _data = new ProfileData();
        _data.unlocked[GameBalance.CharMeng] = true;
        _dirty = true;
        Flush();
    }
    #endregion
#endif
}
