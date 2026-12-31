using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 전체화면·해상도·수직동기화 설정. 바꿀 때마다 저장하고, 다음 실행 때 저장된 값이 있으면 다시 적용한다.
/// 저장된 값이 없으면 아무것도 건드리지 않는다. (프로젝트 기본 설정 그대로)
/// </summary>
public static class DisplaySettings
{
    private static bool _loaded;
    private static bool _fullScreen;
    private static bool _vSync;
    private static int _width;
    private static int _height;
    private static readonly List<Vector2Int> _resolutions = new List<Vector2Int>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        _loaded = false;
        _resolutions.Clear();
    }

    public static bool FullScreen
    {
        get { Load(); return _fullScreen; }
    }

    public static bool VSync
    {
        get { Load(); return _vSync; }
    }

    public static Vector2Int Resolution
    {
        get { Load(); return new Vector2Int(_width, _height); }
    }

    /// <summary>게임을 켤 때 한 번 부른다. 저장된 값이 있을 때만 적용한다.</summary>
    public static void ApplySaved()
    {
        Load();
        if (GamePrefs.HasKey(GamePrefs.VSync)) QualitySettings.vSyncCount = _vSync ? 1 : 0;
        if (GamePrefs.HasKey(GamePrefs.Width) && GamePrefs.HasKey(GamePrefs.Height)) ApplyScreen();
    }

    public static void SetFullScreen(bool fullScreen)
    {
        Load();
        _fullScreen = fullScreen;

        // 화면 전체 크기 그대로 창 모드가 되면 창이 화면 밖으로 나가므로, 한 단계 작은 해상도로 낮춘다
        if (!fullScreen && _width >= Display.main.systemWidth && _height >= Display.main.systemHeight)
        {
            for (int i = _resolutions.Count - 1; i >= 0; i--)
            {
                if (_resolutions[i].x < Display.main.systemWidth && _resolutions[i].y < Display.main.systemHeight)
                {
                    _width = _resolutions[i].x;
                    _height = _resolutions[i].y;
                    break;
                }
            }
        }

        ApplyScreen();
        SaveScreen();
    }

    public static void SetVSync(bool vSync)
    {
        Load();
        _vSync = vSync;
        QualitySettings.vSyncCount = vSync ? 1 : 0;
        GamePrefs.SetInt(GamePrefs.VSync, vSync ? 1 : 0);
        GamePrefs.Save();
    }

    /// <summary>해상도 목록에서 앞(-1)이나 뒤(+1)로 한 칸 옮긴다.</summary>
    public static void StepResolution(int direction)
    {
        Load();
        if (_resolutions.Count == 0) return;

        int index = _resolutions.IndexOf(new Vector2Int(_width, _height));
        if (index < 0)
        {
            // 지금 해상도가 목록에 없으면(16:9가 아닌 화면 등) 가장 가까운 것부터 시작한다
            index = 0;
            for (int i = 1; i < _resolutions.Count; i++)
            {
                if (Mathf.Abs(_resolutions[i].x - _width) < Mathf.Abs(_resolutions[index].x - _width)) index = i;
            }
        }
        else
        {
            index = Mathf.Clamp(index + direction, 0, _resolutions.Count - 1);
        }

        _width = _resolutions[index].x;
        _height = _resolutions[index].y;
        ApplyScreen();
        SaveScreen();
    }

    private static void ApplyScreen()
    {
        Screen.SetResolution(_width, _height, _fullScreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed);
    }

    private static void SaveScreen()
    {
        GamePrefs.SetInt(GamePrefs.FullScreen, _fullScreen ? 1 : 0);
        GamePrefs.SetInt(GamePrefs.Width, _width);
        GamePrefs.SetInt(GamePrefs.Height, _height);
        GamePrefs.Save();
    }

    private static void Load()
    {
        if (_loaded) return;
        _loaded = true;

        _fullScreen = GamePrefs.GetInt(GamePrefs.FullScreen, Screen.fullScreen ? 1 : 0) != 0;
        _vSync = GamePrefs.GetInt(GamePrefs.VSync, QualitySettings.vSyncCount > 0 ? 1 : 0) != 0;
        _width = GamePrefs.GetInt(GamePrefs.Width, Screen.width);
        _height = GamePrefs.GetInt(GamePrefs.Height, Screen.height);

        BuildResolutionList();
    }

    // UI가 1920x1080(16:9) 기준으로 배치되어 있어, 화면 비율이 16:9인 해상도만 고를 수 있게 한다
    private static void BuildResolutionList()
    {
        _resolutions.Clear();
        Resolution[] all = Screen.resolutions;

        for (int pass = 0; pass < 2 && _resolutions.Count == 0; pass++)
        {
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i].height < 720) continue;
                bool wide = Mathf.Abs((float)all[i].width / all[i].height - 16f / 9f) < 0.01f;
                if (pass == 0 && !wide) continue;   // 16:9가 하나도 없는 화면이면 두 번째 바퀴에서 전부 넣는다

                Vector2Int size = new Vector2Int(all[i].width, all[i].height);
                if (!_resolutions.Contains(size)) _resolutions.Add(size);
            }
        }

        _resolutions.Sort((a, b) => a.x != b.x ? a.x.CompareTo(b.x) : a.y.CompareTo(b.y));
    }
}
