using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;

public class StateUI : MonoBehaviour
{
    private TextMeshProUGUI _stateText;
    int range = 232;

    public Button[] passiveSkillButton;
    public Image settingBackGround;

    private void Start()
    {
        _stateText = transform.GetChild(0).GetComponent<TextMeshProUGUI>();
        SetPassiveButton();
    }

    void Update()
    {
        if (PauseMenu.IsOpen) return;

        if (Moving._playerState != Moving.PlayerState.INSTORE)
        {
            if (Input.GetKeyDown(KeyCode.Tab))
            {
                range *= -1;
                transform.DOLocalMoveX(-960 - range, 0.2f).SetLink(gameObject);
                UpdateStateText();
            }
        }
    }

    public void OnClickSettingButton()
    {
        Moving._playerState = Moving.PlayerState.INSETTING;
        settingBackGround.transform.DOLocalMoveX(0, 0.2f).SetLink(gameObject);
        PlayerBehave.instance._backGround.StopCoroutine("SpawnCoin");
    }

    public void UpdateStateText()
    {
        _stateText.text = $"이름: 맹주영\n체력: {Moving.playerCurrentHealth}/{Moving.playerAddHealth}\n공격력: {Moving.playerCurrentAttack}\n방어력: {Moving.playerCurrentDefence}\n돈: ${Moving.currentMoney}\n돈 가치: {Moving.moneyValue}";
    }

    public void SetPassiveButton()
    {
        Transform passiveBackground = transform.Find("PassiveBackground");
        for (int i = 0; i < passiveSkillButton.Length; i++)
        {
            passiveSkillButton[i] = passiveBackground.GetChild(i).GetComponent<Button>();
        }
    }
}
