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

        SoundSettings.Use(masterMixer);
        ShowVolume();
    }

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
    /// <summary>막대를 지금 크기에 맞춘다. 일시정지 메뉴에서도 바꿀 수 있어서 이 창을 열 때마다 부른다.</summary>
    public void ShowVolume()
    {
        for (int kind = 0; kind < SoundSettings.Count; kind++)
        {
            _soundFillImage[kind].fillAmount = SoundSettings.Level(kind) / (float)SoundSettings.MaxLevel;
        }
    }

    private void StepVolume(int kind, int direction)
    {
        SoundSettings.SetLevel(kind, SoundSettings.Level(kind) + direction);
        ShowVolume();
    }

    public void AddBGBTN()
    {
        StepVolume(SoundSettings.Bgm, 1);
    }

    public void DECBGBTN()
    {
        StepVolume(SoundSettings.Bgm, -1);
    }

    public void AddEffectBTN()
    {
        StepVolume(SoundSettings.Effect, 1);
    }

    public void DECEffectBTN()
    {
        StepVolume(SoundSettings.Effect, -1);
    }
    #endregion
}
