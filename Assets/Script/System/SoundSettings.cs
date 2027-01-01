using UnityEngine;
using UnityEngine.Audio;

/// <summary>
/// 배경음·효과음의 크기. 8칸이고 한 칸에 5dB, 0칸이면 완전히 끈다. 바꿀 때마다 저장한다.
/// 일시정지 메뉴와 집의 설정 창이 함께 쓴다. 게임 씬의 소리는 믹서로, 믹서를 거치지 않는 시작 화면의 소리는 Gain 을 곱해서 맞춘다.
/// </summary>
public static class SoundSettings
{
    public const int Bgm = 0;
    public const int Effect = 1;
    public const int Count = 2;

    /// <summary>가장 큰 소리의 칸 수.</summary>
    public const int MaxLevel = 8;

    private const float StepDecibel = 5f;
    private const float Silence = -80f;

    private static readonly string[] _keys = { GamePrefs.AudioBgm, GamePrefs.AudioEffect };
    private static readonly string[] _parameters = { "Background", "Effect" };      // 믹서에서 밖으로 꺼내 둔 이름

    private static AudioMixer _mixer;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        _mixer = null;
    }

    /// <summary>게임 씬의 믹서를 넘겨받아 저장된 크기를 적용한다. 그 뒤로는 바꿀 때마다 바로 적용된다.</summary>
    public static void Use(AudioMixer mixer)
    {
        _mixer = mixer;
        for (int kind = 0; kind < Count; kind++) Apply(kind);
    }

    /// <summary>지금 몇 칸인지 (0 ~ MaxLevel). 저장된 값이 없으면 가득이다.</summary>
    public static int Level(int kind)
    {
        // 저장은 0~1 로 한다 (원본 보존 브랜치도 같은 값을 읽으므로 형식을 바꾸지 않는다)
        return Mathf.RoundToInt(Mathf.Clamp01(GamePrefs.GetFloat(_keys[kind], 1f)) * MaxLevel);
    }

    public static void SetLevel(int kind, int level)
    {
        GamePrefs.SetFloat(_keys[kind], Mathf.Clamp(level, 0, MaxLevel) / (float)MaxLevel);
        GamePrefs.Save();
        Apply(kind);
    }

    /// <summary>소리에 곱할 배율 (0~1). 믹서를 거치지 않는 소리(시작 화면)에 쓴다.</summary>
    public static float Gain(int kind)
    {
        int level = Level(kind);
        return level == 0 ? 0f : Mathf.Pow(10f, Decibel(level) / 20f);
    }

    private static void Apply(int kind)
    {
        if (_mixer != null) _mixer.SetFloat(_parameters[kind], Decibel(Level(kind)));
    }

    private static float Decibel(int level)
    {
        return level == 0 ? Silence : (level - MaxLevel) * StepDecibel;
    }
}
