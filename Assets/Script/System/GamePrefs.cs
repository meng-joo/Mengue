using UnityEngine;

/// <summary>
/// PlayerPrefs를 감싼 저장소. 이 게임이 쓰는 키를 한 곳에 모으고, 모든 키 앞에 접두어를 붙인다.
/// </summary>
public static class GamePrefs
{
    /// <summary>키 앞에 붙는 접두어.</summary>
    public static string Prefix = "Mengue.";

    #region 키 목록
    public const string FullScreen = "display.fullscreen";
    public const string Width = "display.width";
    public const string Height = "display.height";
    public const string VSync = "display.vsync";
    public const string AudioBgm = "audio.bgm";
    public const string AudioEffect = "audio.effect";
    // 원본 보존 브랜치(optimize/complete-2022)도 같은 PlayerPrefs 위치에 "save" 키를 쓴다. 서로의 저장을 덮어쓰지 않게 다른 키를 쓴다
    public const string SaveSlot = "save.remake";
    public const string BattleSpeed = "battle.speed";
    public const string StatePanelOpen = "ui.statepanel";
    /// <summary>판이 끝나도 남는 기록 (캐릭터 해금, 숙련). <see cref="Profile"/></summary>
    public const string ProfileSlot = "profile.remake";
    /// <summary>시작 화면의 부팅 연출을 한 번이라도 끝까지 봤는지.</summary>
    public const string BootSeen = "ui.bootseen";
    /// <summary>게임 창이 화면을 가득 채우게 해 두었는지.</summary>
    public const string GameFull = "ui.gamefull";

    private static readonly string[] _allKeys = { FullScreen, Width, Height, VSync, AudioBgm, AudioEffect, SaveSlot, BattleSpeed, StatePanelOpen, ProfileSlot, BootSeen, GameFull };
    #endregion

    public static bool HasKey(string key)
    {
        return PlayerPrefs.HasKey(Prefix + key);
    }

    public static int GetInt(string key, int defaultValue)
    {
        return PlayerPrefs.GetInt(Prefix + key, defaultValue);
    }

    public static void SetInt(string key, int value)
    {
        PlayerPrefs.SetInt(Prefix + key, value);
    }

    public static float GetFloat(string key, float defaultValue)
    {
        return PlayerPrefs.GetFloat(Prefix + key, defaultValue);
    }

    public static void SetFloat(string key, float value)
    {
        PlayerPrefs.SetFloat(Prefix + key, value);
    }

    public static string GetString(string key, string defaultValue)
    {
        return PlayerPrefs.GetString(Prefix + key, defaultValue);
    }

    public static void SetString(string key, string value)
    {
        PlayerPrefs.SetString(Prefix + key, value);
    }

    public static void DeleteKey(string key)
    {
        PlayerPrefs.DeleteKey(Prefix + key);
    }

    /// <summary>이 게임이 저장한 값(설정, 진행 상황)을 전부 지운다.</summary>
    public static void DeleteAll()
    {
        for (int i = 0; i < _allKeys.Length; i++)
        {
            PlayerPrefs.DeleteKey(Prefix + _allKeys[i]);
        }
        PlayerPrefs.Save();
    }

    public static void Save()
    {
        PlayerPrefs.Save();
    }
}
