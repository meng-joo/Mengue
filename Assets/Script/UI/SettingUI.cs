using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UI;
using DG.Tweening;
using TMPro;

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

        FixWarning();
        SoundSettings.Use(masterMixer);
        ShowVolume();
    }

    // 도움말에는 오른쪽 위의 X 를 가리키며 "절대 누르지 마세요! 저장이 안됩니다!" 라고 적혀 있다.
    // 지금은 X 를 누르면 물어보고 저장한다. 창 안에서는 그 X 가 보이지도 않으므로 화살표는 치운다
    private void FixWarning()
    {
        Transform arrow = _helpPanel.transform.Find("Arrow");
        if (arrow != null) arrow.gameObject.SetActive(false);

        Transform warning = _helpPanel.transform.Find("Warning");
        TMP_Text text = warning != null ? warning.GetComponent<TMP_Text>() : null;
        if (text == null) return;
        UiKit.UseGameFont(text);
        text.text = "창의 X : 저장하고 나가기\nF11 : 화면 가득 / 창";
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
