using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UI;
using DG.Tweening;

public class SettingUI : MonoBehaviour
{
    private Button exitButton;
    [Range(-40, 0)]
    [SerializeField] float currentBGMSound;
    [Range(-40, 0)]
    [SerializeField] float currentEFTSound;
    

    public AudioMixer masterMixer;

    public Image[] _soundFillImage;
    public AudioSource _backgroundAudio;
    public AudioSource _effectAudio;

    private GameObject _helpPanel;
    private GameObject _settingPanel;


    private void Start()
    {
        exitButton = transform.Find("BackButton").GetComponent<Button>();
        _helpPanel = transform.Find("HelpPanel").gameObject;
        _settingPanel = transform.Find("SettingPanel").gameObject;

        RestoreVolume(0, GamePrefs.AudioBgm, "Background");
        RestoreVolume(1, GamePrefs.AudioEffect, "Effect");
    }

    #region 볼륨 저장
    // 지난번에 맞춰 둔 볼륨이 있으면 칸 표시와 믹서 값에 다시 적용한다. 저장된 값이 없으면 손대지 않는다.
    private void RestoreVolume(int index, string key, string parameter)
    {
        if (!GamePrefs.HasKey(key)) return;

        float fill = Mathf.Clamp01(GamePrefs.GetFloat(key, 1f));
        _soundFillImage[index].fillAmount = fill;
        masterMixer.SetFloat(parameter, VolumeOf(fill));
    }

    private void SaveVolume(int index, string key)
    {
        GamePrefs.SetFloat(key, _soundFillImage[index].fillAmount);
        GamePrefs.Save();
    }
    #endregion

    private void Update()
    {
        if (PauseMenu.IsOpen) return;

        if (PlayerBehave._playerState == PlayerBehave.PlayerState.INSETTING)
        {
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Tab))
            {
                GameInput.MarkEscapeUsed();
                OnClickExitButton();
            }
        }
    }

    public void OnClickExitButton()
    {
        if (PlayerBehave._playerState != PlayerBehave.PlayerState.INSETTING) return;

        PlayerBehave._playerState = PlayerBehave.PlayerState.IDLE;
        transform.DOLocalMoveX(1920, 0.2f).SetLink(gameObject);
        if (PlayerBehave.instance != null) PlayerBehave.instance._setting.RestartCoinSpawn();
    }

    public void OnClickSettingButton()
    {
        _helpPanel.SetActive(false);
        _settingPanel.SetActive(true);
    }

    public void OnClickHelpButton()
    {
        _settingPanel.SetActive(false);
        _helpPanel.SetActive(true);
    }

    #region 볼륨 조절
    // 칸 표시(0~8칸)를 믹서 값으로 바꾼다. 한 칸도 없으면 완전히 끈다
    private static float VolumeOf(float fill)
    {
        return fill <= 0.001f ? -80f : -40f + fill * 40f;
    }

    /// <summary>저장된 효과음 크기 (0~1 배율). 믹서를 거치지 않는 소리(시작 화면)에 직접 곱한다.</summary>
    public static float SavedEffectVolume
    {
        get
        {
            float fill = Mathf.Clamp01(GamePrefs.GetFloat(GamePrefs.AudioEffect, 1f));
            return fill <= 0.001f ? 0f : Mathf.Pow(10f, VolumeOf(fill) / 20f);
        }
    }

    private void StepVolume(int index, int direction, string parameter, string key)
    {
        // 8칸 단위로 맞춰서 여러 번 눌러도 값이 조금씩 어긋나지 않게 한다
        float fill = Mathf.Clamp01(Mathf.Round((_soundFillImage[index].fillAmount + direction / 8f) * 8f) / 8f);
        _soundFillImage[index].fillAmount = fill;
        masterMixer.SetFloat(parameter, VolumeOf(fill));
        SaveVolume(index, key);
    }

    public void AddBGBTN()
    {
        StepVolume(0, 1, "Background", GamePrefs.AudioBgm);
    }

    public void DECBGBTN()
    {
        StepVolume(0, -1, "Background", GamePrefs.AudioBgm);
    }

    public void AddEffectBTN()
    {
        StepVolume(1, 1, "Effect", GamePrefs.AudioEffect);
    }

    public void DECEffectBTN()
    {
        StepVolume(1, -1, "Effect", GamePrefs.AudioEffect);
    }
    #endregion
}
