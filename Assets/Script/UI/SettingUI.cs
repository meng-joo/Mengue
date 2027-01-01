using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UI;

/// <summary>
/// 2022년의 설정창(소리와 도움말). 지금은 화면에 나오지 않는다: 설정은 바탕화면의 창(<see cref="PauseMenu"/>)에서 한다.
/// 씬의 믹서를 <see cref="SoundSettings"/> 에 넘기는 일만 남아 있다.
/// </summary>
public class SettingUI : MonoBehaviour
{
    [Range(-40, 0)]
    [SerializeField] float currentBGMSound;
    [Range(-40, 0)]
    [SerializeField] float currentEFTSound;

    public AudioMixer masterMixer;

    public Image[] _soundFillImage;
    public AudioSource _backgroundAudio;
    public AudioSource _effectAudio;

    private void Start()
    {
        SoundSettings.Use(masterMixer);
        gameObject.SetActive(false);
    }

    #region 씬의 단추가 이름으로 부르는 메서드 (창이 꺼져 있어서 불리지 않는다)
    public void OnClickExitButton()
    {
        gameObject.SetActive(false);
    }

    public void OnClickSettingButton()
    {
    }

    public void OnClickHelpButton()
    {
    }

    public void AddBGBTN()
    {
        SoundSettings.SetLevel(SoundSettings.Bgm, SoundSettings.Level(SoundSettings.Bgm) + 1);
    }

    public void DECBGBTN()
    {
        SoundSettings.SetLevel(SoundSettings.Bgm, SoundSettings.Level(SoundSettings.Bgm) - 1);
    }

    public void AddEffectBTN()
    {
        SoundSettings.SetLevel(SoundSettings.Effect, SoundSettings.Level(SoundSettings.Effect) + 1);
    }

    public void DECEffectBTN()
    {
        SoundSettings.SetLevel(SoundSettings.Effect, SoundSettings.Level(SoundSettings.Effect) - 1);
    }
    #endregion
}
