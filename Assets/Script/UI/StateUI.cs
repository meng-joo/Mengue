using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Tab 으로 여는 자세한 상태창과 오른쪽 위 알림창.
/// 늘 보이는 작은 상태 표시(<see cref="PlayerHud"/>)와 의뢰 표시(<see cref="QuestTracker"/>), 미니맵(<see cref="Minimap"/>),
/// 전투 중 적의 체력(<see cref="EnemyHpBox"/>), 이벤트·게시판 창(<see cref="ChoicePanel"/>)도 여기서 만든다.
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
    /// <summary>알림창의 윗변이 화면 위에서 얼마나 내려와 있는지 (미니맵 바로 아래).</summary>
    private const float InfoTop = Minimap.Bottom + 12f;
    #endregion

    private void Awake()
    {
        _stateText = transform.Find("PlayerCurrentState").GetComponent<TextMeshProUGUI>();

        _info = transform.parent.Find("InfomationImage");
        if (_info != null)
        {
            _infoText = _info.GetComponentInChildren<TextMeshProUGUI>(true);

            // 오른쪽 위는 미니맵 자리다. 알림창은 그 바로 아래에서 나온다 (화면 위쪽 끝을 기준으로 놓는다)
            RectTransform infoRect = _info as RectTransform;
            if (infoRect != null)
            {
                infoRect.anchorMin = new Vector2(infoRect.anchorMin.x, 1f);
                infoRect.anchorMax = new Vector2(infoRect.anchorMax.x, 1f);
                infoRect.anchoredPosition = new Vector2(infoRect.anchoredPosition.x, -(InfoTop + infoRect.rect.height * (1f - infoRect.pivot.y)));
            }
            _infoHiddenX = _info.localPosition.x;
        }

        if (settingBackGround == null)
        {
            SettingUI setting = FindAnyObjectByType<SettingUI>(FindObjectsInactive.Include);
            if (setting != null) settingBackGround = setting.GetComponent<Image>();
        }

        PlayerHud.Create(transform.parent, GetComponentInChildren<RandomGacha>(true));
        QuestTracker.Create(transform.parent);
        Minimap.Create(transform.parent);
        EnemyHpBox.Create(transform.parent);
        ChoicePanel.Create(transform.parent);
    }

    private void Start()
    {
        SetPassiveButton();
        UpdateStateText();

        // 상태창은 접힌 채로 시작한다 (씬에 접힌 자리로 놓여 있다). 평소에는 왼쪽 위의 작은 표시를 보고, 자세히 볼 때만 Tab 으로 연다
    }

    void Update()
    {
        if (PauseMenu.IsOpen) return;

        if (PlayerBehave._playerState != PlayerBehave.PlayerState.INSTORE)
        {
            if (Input.GetKeyDown(KeyCode.Tab))
            {
                TogglePanel();
            }
        }
    }

    private void TogglePanel()
    {
        range *= -1;
        transform.DOLocalMoveX(-960 - range, 0.2f).SetLink(gameObject);
        UpdateStateText();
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
