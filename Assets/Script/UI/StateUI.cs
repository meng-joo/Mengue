using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 왼쪽 상태창(Tab으로 접고 펴기)과 오른쪽 위 알림창.
/// </summary>
public class StateUI : MonoBehaviour
{
    private TextMeshProUGUI _stateText;
    int range = 232;

    public Button[] passiveSkillButton;
    public Image settingBackGround;

    #region 알림창 (StateCanvas/InfomationImage)
    private Transform _info;
    private TextMeshProUGUI _infoText;
    private float _infoHiddenX;
    private Sequence _infoSequence;
    private const float InfoShownX = 742f;
    #endregion

    private void Awake()
    {
        _stateText = transform.Find("PlayerCurrentState").GetComponent<TextMeshProUGUI>();

        _info = transform.parent.Find("InfomationImage");
        if (_info != null)
        {
            _infoText = _info.GetComponentInChildren<TextMeshProUGUI>(true);
            _infoHiddenX = _info.localPosition.x;
        }

        if (settingBackGround == null)
        {
            SettingUI setting = FindAnyObjectByType<SettingUI>(FindObjectsInactive.Include);
            if (setting != null) settingBackGround = setting.GetComponent<Image>();
        }
    }

    private void Start()
    {
        SetPassiveButton();
        UpdateStateText();

        // 상태창은 펴진 채로 시작한다. 지난번에 접어 두었으면 접힌 채로.
        if (GamePrefs.GetInt(GamePrefs.StatePanelOpen, 1) == 1) TogglePanel(false);
    }

    void Update()
    {
        if (PauseMenu.IsOpen) return;

        if (PlayerBehave._playerState != PlayerBehave.PlayerState.INSTORE)
        {
            if (Input.GetKeyDown(KeyCode.Tab))
            {
                TogglePanel(true);
            }
        }
    }

    private void TogglePanel(bool remember)
    {
        range *= -1;
        transform.DOLocalMoveX(-960 - range, 0.2f).SetLink(gameObject);
        UpdateStateText();

        if (remember)
        {
            GamePrefs.SetInt(GamePrefs.StatePanelOpen, range < 0 ? 1 : 0);
            GamePrefs.Save();
        }
    }

    /// <summary>설정 창을 연다. (상태창의 톱니 버튼, 집의 설정 블록)</summary>
    public void OnClickSettingButton()
    {
        if (PlayerBehave._playerState != PlayerBehave.PlayerState.IDLE) return;

        PlayerBehave._playerState = PlayerBehave.PlayerState.INSETTING;
        settingBackGround.transform.DOLocalMoveX(0, 0.2f).SetLink(gameObject);
        if (PlayerBehave.instance != null) PlayerBehave.instance._setting.StopCoinSpawn();
    }

    public void UpdateStateText()
    {
        RunData run = GameManager.Run;
        if (run == null || _stateText == null) return;

        float goal = Mathf.Min(100f, run.money * 100f / GameBalance.GoalMoney);
        _stateText.text = $"이름: 맹주영\n체력: {run.health}/{GameManager.MaxHealth}\n공격력: {GameManager.Attack}\n방어력: {GameManager.Defence}\n돈: ${run.money} ({goal:0.#}%)\n돈 가치: {GameManager.MoneyValue}";
    }

    /// <summary>오른쪽 위 알림창을 잠깐 보여 준다.</summary>
    public void ShowInfo(string text)
    {
        if (_info == null || _infoText == null) return;

        if (_infoSequence != null && _infoSequence.IsActive()) _infoSequence.Kill();

        _infoText.text = text;
        _infoSequence = DOTween.Sequence().SetLink(gameObject);
        _infoSequence.Append(_info.DOLocalMoveX(InfoShownX, 0.35f).SetEase(Ease.OutBack));
        _infoSequence.AppendInterval(2.6f);
        _infoSequence.Append(_info.DOLocalMoveX(_infoHiddenX, 0.3f).SetEase(Ease.InQuad));
    }

    public void SetPassiveButton()
    {
        Transform passiveBackground = transform.Find("PassiveBackground");
        if (passiveSkillButton == null || passiveSkillButton.Length != passiveBackground.childCount)
        {
            passiveSkillButton = new Button[passiveBackground.childCount];
        }

        for (int i = 0; i < passiveSkillButton.Length; i++)
        {
            passiveSkillButton[i] = passiveBackground.GetChild(i).GetComponent<Button>();
        }
    }
}
