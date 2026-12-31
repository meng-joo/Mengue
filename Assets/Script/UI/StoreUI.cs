using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;
using TMPro;

public class StoreUI : MonoBehaviour
{
    public Button[] upgradePanel;
    public Button[] skillPanel;
    private TextMeshProUGUI[] lvText = new TextMeshProUGUI[5];
    private List<Text> priceText = new List<Text>();
    public int[] price = new int[5];
    private int[] skillLevel = new int[5];
    private TextMeshProUGUI[] skillPricetext = new TextMeshProUGUI[4];

    public TextMeshProUGUI _playerCoin;

    public TextMeshProUGUI _storeBuyPanelText;

    public BackGround _backGround = null;

    public int[] skillPrice = new int[4];
    private bool _ischatting;

    public RandomGacha _randomGacha;

    public int passive_Sale = 1;
    public TextMeshProUGUI[] _skillCountText = new TextMeshProUGUI[2];

    #region 대사 즉시 완성
    private int _typeSerial;        // 문장을 찍기 시작할 때마다 1씩 늘어난다
    private int _typeSkipSerial;    // 이 번호까지의 문장은 클릭으로 끝낸 것
    private char[] _typingChars;    // 지금 찍고 있는(가장 나중에 시작한) 문장. 찍는 중이 아니면 null
    #endregion

    void Start()
    {
        SetPrice();
        SetLevel();
    }

    public void SetLevel()
    {
        for (int i = 0; i < upgradePanel.Length; i++)
        {
            lvText[i] = upgradePanel[i].transform.Find("LvText").GetComponent<TextMeshProUGUI>();
            skillLevel[i] = 0;
        }
    }

    public void SetPrice()
    {
        for (int i = 0; i < upgradePanel.Length; i++)
        {
            priceText.Add(upgradePanel[i].transform.Find("GoldText").GetComponent<Text>());
            price[i] = 10;
        }

        for (int i = 0; i < skillPanel.Length; i++)
        {
            skillPricetext[i] = skillPanel[i].transform.Find("PriceText").GetComponent<TextMeshProUGUI>();
        }
        skillPrice[0] = 5;
        skillPrice[1] = 7;
        skillPrice[2] = Mathf.RoundToInt(Mathf.Max(1200, Moving.moneyValue * Moving.moneyValue * 3.6f));
        skillPrice[3] = 150;

        _skillCountText[0] = skillPanel[0].transform.Find("SkillCount").GetComponent<TextMeshProUGUI>();
        _skillCountText[1] = skillPanel[1].transform.Find("SkillCount").GetComponent<TextMeshProUGUI>();
        _skillCountText[0].text = string.Format("{0}/{1}", 10, 14);
        _skillCountText[1].text = string.Format("{0}/{1}", 3, 14);
    }

    public void BuySkills(int num)
    {
        AblingButtons(false);
        if (Moving.currentMoney < skillPrice[num] / passive_Sale && !Moving.passive_TheKing) { SetText("돈이 부족합니다 "); return; }
        if (Moving.playerCurrentHealth == Moving.playerAddHealth && num == 3) { SetText("이미 최대체력입니다."); return; }
        if (_randomGacha.count > 4 && num == 2) { SetText("아이템이 가득찼습니다."); return; }

        if (!Moving.passive_TheKing)
        {
            Moving.currentMoney -= skillPrice[num] / passive_Sale;
            _playerCoin.text = string.Format("{0}＄", Moving.currentMoney);
            if (num == 3)
            {
                SetText($"체력을 {Mathf.Min(Moving.playerAddHealth - Moving.playerCurrentHealth, 15)}만큼 회복하였습니다.");
                Moving.playerCurrentHealth = Mathf.Min(Moving.playerCurrentHealth + 15, Moving.playerAddHealth);
            }

            else if (num == 2)
            {
                Moving._isGacha = true;
                _randomGacha.SetPassiveItem();
                SoundClips.instance.StopSound();

                SetText("랜덤 뽑기!");
            }
        }

        else
        {
            if (num == 3)
            {
                SetText("'왕은 돈을 내지 않습니다' ");
                Moving.playerCurrentHealth = Mathf.Min(Moving.playerCurrentHealth + 15, Moving.playerAddHealth);
            }

            else if (num == 2)
            {
                Moving._isGacha = true;
                _randomGacha.SetPassiveItem();

                SetText("랜덤 뽑기!");
            }
        }
    }

    public void SetStoreUI()
    {
        Sequence seq = DOTween.Sequence().SetLink(gameObject);

        Moving._isStoresetting = true;
        _playerCoin.text = string.Format("{0}＄", Moving.currentMoney);

        skillPrice[2] = Mathf.RoundToInt(Mathf.Max(1200, Moving.moneyValue * Moving.moneyValue * 3.6f));
        skillPricetext[2].text = $"$ {skillPrice[2] / passive_Sale}";

        seq.Append(transform.DOLocalMoveY(14, 0.4f));
        for (int i = 0; i < upgradePanel.Length; i++)
        {
            seq.Append(upgradePanel[i].transform.DOLocalMoveY(180, 0.1f));
        }

        seq.Append(skillPanel[0].transform.DOLocalMoveX(-540, 0.14f));
        seq.Append(skillPanel[1].transform.DOLocalMoveX(-540, 0.14f));

        seq.Append(skillPanel[3].transform.DOLocalMoveX(90, 0.14f));
        seq.Append(skillPanel[2].transform.DOLocalMoveX(90, 0.14f));

        seq.AppendCallback(() => Moving._isStoresetting = false);
        UpdatePriceText();

        SetText("어서오세요~~~!");
    }

    public void GetBackStoreUI()
    {
        Sequence seq = DOTween.Sequence().SetLink(gameObject);

        SoundClips.instance.PlayFieldBgm();

        for (int i = 0; i < upgradePanel.Length; i++)
        {
            seq.Append(upgradePanel[i].transform.DOLocalMoveY(830, 0.1f));
        }

        seq.Append(skillPanel[0].transform.DOLocalMoveX(-1240, 0.1f));
        seq.Append(skillPanel[1].transform.DOLocalMoveX(-1240, 0.1f));

        seq.Append(skillPanel[3].transform.DOLocalMoveX(716, 0.09f));
        seq.Append(skillPanel[2].transform.DOLocalMoveX(716, 0.08f));

        seq.Append(transform.DOLocalMoveY(960, 0.3f));
        seq.AppendCallback(() => Moving._playerState = Moving.PlayerState.IDLE);
    }

    public void SelectUpgradePanel(int num)
    {
        AblingButtons(false);
        if (Moving.currentMoney < price[num] / passive_Sale && !Moving.passive_TheKing)
        {
            SetText("돈이 모자랍니다!!");
            return;
        }

        if (skillLevel[num] > 150) { SetText("최대 레벨입니다."); return; }

        if(!Moving.passive_TheKing)
        {
            Moving.currentMoney -= price[num] / passive_Sale;
            price[num] += Mathf.RoundToInt(price[num] / passive_Sale * 0.24f);
            skillLevel[num]++;
            lvText[num].text = $"Lv.{skillLevel[num]}";
            priceText[num].text = $"$ {price[num] / passive_Sale}";
            skillPrice[2] = Mathf.RoundToInt(Mathf.Max(1200, Moving.moneyValue * Moving.moneyValue * 3.6f));
            skillPricetext[2].text = $"$ {skillPrice[2] / passive_Sale}";
            _playerCoin.text = string.Format("{0}＄", Moving.currentMoney);
        }
        else
        {
            SetText("'왕은 돈을 내지 않습니다' ");
            skillLevel[num]++;
            lvText[num].text = $"Lv.{skillLevel[num]}";
        }
        AblingButtons(true);
        UpgradeState(num);
    }

    public void UpgradeState(int num)
    {
        if (num == 0) { PlayerBehave.playerAttack += 2; SetText("공격력이 2올라갔습니다."); }
        else if (num == 1) { PlayerBehave.playerHealth += 10; PlayerBehave.playerCurrentHealth += 10; SetText("체력이 10올라갔습니다."); }
        else if (num == 2) { PlayerBehave.moneyValue += 1; SetText("돈가치가 1올라갔습니다."); }
        else if (num == 3) { PlayerBehave.playerDefence += 1; SetText("방어력이 1올라갔습니다."); }
        else if (num == 4)
        {
            Moving.enemyHealth += Mathf.RoundToInt(Moving.enemyHealth * 0.18f);
            Moving.enemyDefence += Mathf.RoundToInt(Mathf.Max(1,Moving.enemyDefence * 0.12f));
            Moving.enemyAttack += Mathf.RoundToInt(Mathf.Max(1, Moving.enemyAttack * 0.12f));
            Moving.enemyMoney += 1;

            Moving.bossHealth += Mathf.RoundToInt(Moving.enemyHealth * 0.38f);
            Moving.bossDefence += Mathf.RoundToInt(Moving.enemyDefence * 0.3f);
            Moving.bossAttack += Mathf.RoundToInt(Moving.enemyAttack * 0.4f);
            Moving.bossMoney += 3;

            SetText("적이 강화되었습니다.");
            if (skillLevel[num] % 11 == 10)
            {
                _backGround.CreateEnemy();
            }
            if(skillLevel[num] % 25 == 24)
            {
                _backGround.CreateBoss();
            }
        }

        StartCoroutine(SetIdle(2.5f));
        PlayerBehave.instance.PassiveApply();
        UpdatePriceText();
    }

    IEnumerator SetIdle(float value)
    {
        yield return Waits.Seconds(value);
        if (!_ischatting)
        {
            if (!Moving.passive_TheKing) SetText("어떤게 좋으신가요? ");
            else SetText("'왕은 돈을 내지 않습니다' ");
        }
    }

    public void AblingButtons(bool _is)
    {
        for (int i = 0; i < upgradePanel.Length; i++)
        {
            upgradePanel[i].enabled = _is;
        }

        for (int i = 0; i < skillPanel.Length; i++)
        {
            skillPanel[i].enabled = _is;
        }
    }

    public void SetText(string text)
    {
        StopCoroutine("ShowStoreBehave");
        StartCoroutine("ShowStoreBehave", text);
    }

    /// <summary>
    /// 상점 문장을 한 글자씩 늘려 가며 보여 준다. 원본과 같이 마지막 글자는 표시되지 않는다.
    /// (StopCoroutine("ShowStoreBehave")로 멈출 수 있도록 호출부는 문자열 방식 그대로 둔다)
    /// </summary>
    IEnumerator ShowStoreBehave(string text)
    {
        _ischatting = true;
        char[] chars = text.ToCharArray();
        int serial = ++_typeSerial;
        _typingChars = chars;

        WaitForSeconds wait = Waits.Seconds(0.05f);
        for (int i = 0; i < chars.Length; i++)
        {
            if (serial <= _typeSkipSerial) yield break;   // 클릭으로 이미 다 보여 줬다 (마무리도 거기서 했다)
            _storeBuyPanelText.SetCharArray(chars, 0, i);
            yield return wait;
        }
        if (serial == _typeSerial) _typingChars = null;
        _ischatting = false;

        AblingButtons(true);
    }

    // 글자가 찍히는 중에 화면을 클릭하면 문장을 바로 다 보여 준다
    private void LateUpdate()
    {
        if (_typingChars != null && !PauseMenu.IsOpen && Input.GetMouseButtonDown(0)) CompleteTyping();
    }

    /// <summary>
    /// 찍고 있던 문장을 다 찍은 상태로 바로 넘긴다. 다 찍었을 때 하던 마무리(버튼 다시 켜기)도 함께 한다.
    /// (원본과 같이 마지막 글자는 표시되지 않는다) 찍는 중이 아니면 false.
    /// </summary>
    public bool CompleteTyping()
    {
        if (_typingChars == null) return false;

        _typeSkipSerial = _typeSerial;
        _storeBuyPanelText.SetCharArray(_typingChars, 0, Mathf.Max(0, _typingChars.Length - 1));
        _typingChars = null;
        _ischatting = false;

        AblingButtons(true);
        return true;
    }

    #region 저장·이어하기
    public void WriteTo(SaveData data)
    {
        data.upgradePrice = (int[])price.Clone();
        data.upgradeLevel = (int[])skillLevel.Clone();
        data.sale = passive_Sale;
    }

    /// <summary>저장된 강화 가격·레벨을 되돌린다. Start가 끝난 뒤에 불러야 한다.</summary>
    public void ReadFrom(SaveData data)
    {
        for (int i = 0; i < upgradePanel.Length; i++)
        {
            price[i] = data.upgradePrice[i];
            skillLevel[i] = data.upgradeLevel[i];
            if (skillLevel[i] > 0) lvText[i].text = $"Lv.{skillLevel[i]}";
        }
        passive_Sale = data.sale;

        UpdatePriceText();
    }
    #endregion

    public void UpdatePriceText()
    {
        skillPrice[2] = Mathf.RoundToInt(Mathf.Max(1200, Moving.moneyValue * Moving.moneyValue * 3.6f));
        for (int i = 0; i < priceText.Count; i++)
        {
            priceText[i].text = $"$ {price[i] / passive_Sale}";
        }

        for (int i = 0; i < skillPanel.Length; i++)
        {
            skillPricetext[i].text = $"$ {skillPrice[i] / passive_Sale}";
        }
    }
}
