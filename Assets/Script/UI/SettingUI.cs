using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UI;
using DG.Tweening;

public class SettingUI : MonoBehaviour
{
    private Button exitButton;
    float sound;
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
        masterMixer.SetFloat(parameter, -40 + fill * 40);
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

    public void AddBGBTN()
    {
        if (sound > 0)
        {
            return;
        }
        else
        {
            _soundFillImage[0].fillAmount += 1 / 8f;
            sound = -40 + _soundFillImage[0].fillAmount * 40;
            masterMixer.SetFloat("Background", sound);
            SaveVolume(0, GamePrefs.AudioBgm);
        }
    }

    public void DECBGBTN()
    {
        if (sound < -40)
        {
            masterMixer.SetFloat("Background", -80);
            return;
        }
        else
        {
            _soundFillImage[0].fillAmount -= 1 / 8f;
            sound = -40 + _soundFillImage[0].fillAmount * 40;
            masterMixer.SetFloat("Background", sound);
            SaveVolume(0, GamePrefs.AudioBgm);
        }
    }

    public void AddEffectBTN()
    {
        if (sound > 0)
        {
            return;
        }
        else
        {
            _soundFillImage[1].fillAmount += 1 / 8f;
            sound = -40 + _soundFillImage[1].fillAmount * 40;
            masterMixer.SetFloat("Effect", sound);
            SaveVolume(1, GamePrefs.AudioEffect);
        }
    }

    public void DECEffectBTN()
    {
        if (sound < -40)
        {
            masterMixer.SetFloat("Effect", -80);
            return;
        }
        else
        {
            _soundFillImage[1].fillAmount -= 1 / 8f;
            sound = -40 + _soundFillImage[1].fillAmount * 40;
            masterMixer.SetFloat("Effect", sound);
            SaveVolume(1, GamePrefs.AudioEffect);
        }
    }
}
