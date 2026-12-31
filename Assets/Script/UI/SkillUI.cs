using System.Collections;
using UnityEngine;
using TMPro;
using UnityEngine.UI;
using DG.Tweening;

public class SkillUI : MonoBehaviour
{
    private Image skillUI;
    private Image skillPanel;
    public Animator playerBehave;
    private TextMeshProUGUI _stateText;
    private TextMeshProUGUI _runAwayCost;
    private TextMeshProUGUI[] _skillCountText = new TextMeshProUGUI[2];
    public Enemy _fightingEnemy = null;
    public Boss _fightingBoss = null;
    public BackGround _backGround;
    public StoreUI _storeUI;
    public StateUI _stateUI;

    public AudioSource _audioSource;
    public SoundClips _soundClips;

    public GameObject[] buttons;

    public int[] _skillCount = new int[2];

    private bool _isAttaking = false;

    public int runvalue;

    public int skillLimite;

    private static readonly int _attackHash = Animator.StringToHash("Attack");
    private static readonly int _healHash = Animator.StringToHash("Heal");

    #region 대사 즉시 완성
    private int _typeSerial;        // 문장을 찍기 시작할 때마다 1씩 늘어난다
    private int _typeSkipSerial;    // 이 번호까지의 문장은 클릭으로 끝낸 것
    private char[] _typingChars;    // 지금 찍고 있는(가장 나중에 시작한) 문장. 찍는 중이 아니면 null
    #endregion

    private void Start()
    {
        skillUI = GetComponent<Image>();
        _stateText = transform.GetChild(0).Find("Text").GetComponent<TextMeshProUGUI>();
        _runAwayCost = transform.GetChild(3).Find("PenaltyText").GetComponent<TextMeshProUGUI>();
        skillPanel = transform.Find("SkillPanel").GetComponent<Image>();
        _skillCountText[0] = transform.Find("SkillPanel/AttackSkill/CountSkillText").GetComponent<TextMeshProUGUI>();
        _skillCountText[1] = transform.GetChild(4).Find("HealSkill/CountSkillText").GetComponent<TextMeshProUGUI>();
        _skillCount[0] = 10;
        _skillCount[1] = 3;
        skillLimite = 14;
        runvalue = 2;
    }

    public void SetEnemy(GameObject _enemy)
    {
        _fightingEnemy = _enemy.GetComponent<Enemy>();
        if (_fightingEnemy == null) _fightingBoss = _enemy.GetComponent<Boss>();
        StartCoroutine(ShowButtons());
    }

    public void ViewSkillUI()
    {
        Sequence sequence = DOTween.Sequence().SetLink(gameObject);
        _runAwayCost.text = $"-{Mathf.RoundToInt(Mathf.Max(Moving.currentMoney / runvalue, 1))}$";
        sequence.Append(skillUI.transform.DOLocalMoveY(-354f, 1.3f));
        StopCoroutine("WriteText");
        StartCoroutine("WriteText", "당신은 적(을)를 만났습니다!");
        //다른 스킬을 더 띄어주기 위해 시퀀스 구현해야함
    }

    public void HideSkillUI()
    {
        Sequence sequence = DOTween.Sequence().SetLink(gameObject);

        sequence.AppendInterval(0.8f);
        sequence.Append(skillUI.transform.DOLocalMoveY(-800, 0.9f));
        //다른 스킬을 더 띄어주기 위해 시퀀스 구현해야함
    }

    public void AttackButton()
    {
        if (!_isAttaking && _skillCount[0] > 0)
        {
            StartCoroutine(HideButtons());
            playerBehave.SetTrigger(_attackHash);
            if (_fightingEnemy != null) _fightingEnemy.GetAttack();
            else _fightingBoss.GetAttack();
            EnemyTurn();
            _skillCount[0]--;
            SetCountText();
        }
        //Dotext가 텍스트 메쉬 프로에 없어...
        else
        {
            if (_skillCount[0] <= 0)
            {
                // 원본은 여기서 진행 중인 타이핑을 멈추지 않고 새 문장을 시작한다 (그대로 유지)
                StartCoroutine("WriteText", "스킬을 다 소모하였습니다.");
            }
            else if (!Moving._isPlayerTurn)
            {
                StopCoroutine("WriteText");
                StartCoroutine("WriteText", "아직 상대 턴입니다.");
            }
        }
    }

    public void BackButton()
    {
        skillPanel.transform.DOLocalMoveX(1250, 0.27f).SetLink(gameObject);
    }

    public void EnemyStateButton()
    {
        // 적 쪽은 원본대로 이름 없이(코루틴 객체로) 시작한다. StopCoroutine("WriteText")로는 멈추지 않는다.
        if (_fightingEnemy != null) { StopCoroutine("WriteText"); StartCoroutine(WriteText($"이름: 흥행행\n체력: {Moving.enemycurrnetHealth}/{Moving.enemyHealth}\n공격력: {Moving.enemyAttack}\n방어력: {Moving.enemyDefence}\n특징: 어쩔티비 ")); }
        else { StopCoroutine("WriteText"); StartCoroutine("WriteText", $"이름: 뽀스\n체력: {Moving.bosscurrnetHealth}/{Moving.bossHealth}\n공격력: {Moving.bossAttack}\n방어력: {Moving.bossDefence}\n특징: 꽤 쎄다 "); }
    }

    public void InputSkillButton()
    {
        if (!Moving._isPlayerTurn)
        {
            StopCoroutine("WriteText");
            StartCoroutine("WriteText", "아직 상대 턴입니다.");
        }
        else
        {
            SetCountText();
            StopCoroutine("WriteText");
            StartCoroutine("WriteText", "무엇을 하시겠습니까? ");
            skillPanel.transform.DOLocalMoveX(670, 0.4f).SetLink(gameObject);
        }
    }

    private void EnemyTurn()
    {
        BackButton();
    }

    public void OtherWriteText(string text)
    {
        StopCoroutine("WriteText");
        StartCoroutine("WriteText", text);
    }

    /// <summary>
    /// 문장을 한 글자씩 늘려 가며 보여 준다. 원본과 같이 마지막 글자는 표시되지 않는다.
    /// (StopCoroutine("WriteText")로 멈출 수 있도록 호출부는 문자열 방식 그대로 둔다)
    /// </summary>
    public IEnumerator WriteText(string text)
    {
        char[] chars = text.ToCharArray();
        int serial = ++_typeSerial;
        _typingChars = chars;

        WaitForSeconds wait = Waits.Seconds(0.037f);
        for (int i = 0; i < chars.Length; i++)
        {
            if (serial <= _typeSkipSerial) yield break;   // 클릭으로 이미 다 보여 줬다
            _stateText.SetCharArray(chars, 0, i);
            yield return wait;
        }

        if (serial == _typeSerial) _typingChars = null;
    }

    // 글자가 찍히는 중에 화면을 클릭하면 문장을 바로 다 보여 준다
    private void LateUpdate()
    {
        if (_typingChars != null && !PauseMenu.IsOpen && Input.GetMouseButtonDown(0)) CompleteTyping();
    }

    /// <summary>
    /// 찍고 있던 문장을 다 찍은 상태로 바로 넘긴다. (원본과 같이 마지막 글자는 표시되지 않는다)
    /// 찍는 중이 아니면 false.
    /// </summary>
    public bool CompleteTyping()
    {
        if (_typingChars == null) return false;

        _typeSkipSerial = _typeSerial;
        _stateText.SetCharArray(_typingChars, 0, Mathf.Max(0, _typingChars.Length - 1));
        _typingChars = null;
        return true;
    }

    public void HealButton()
    {
        if (!_isAttaking && _skillCount[1] > 0)
        {
            StartCoroutine(HideButtons());
            playerBehave.SetTrigger(_healHash);
            GameObject effect = Instantiate(PlayerBehave.instance._healEffect);
            effect.transform.position = PlayerBehave.instance.transform.position;
            StopCoroutine("WriteText");
            StartCoroutine("WriteText", $"체력을 {Mathf.Min(7, Moving.playerAddHealth - Moving.playerCurrentHealth)}회복 하였습니다.");
            Moving.playerCurrentHealth = Mathf.Min(Moving.playerCurrentHealth + 7, Moving.playerAddHealth);
            _stateUI.UpdateStateText();
            if (_fightingEnemy != null) _fightingEnemy.EnemyAttack(0);
            else _fightingBoss.EnemyAttack(0);
            EnemyTurn();
            _skillCount[1]--;
            SetCountText();
        }
        else
        {
            if (_skillCount[1] <= 0)
            {
                StopCoroutine("WriteText");
                StartCoroutine("WriteText", "스킬을 다 소모하였습니다.");
            }
            else if (!Moving._isPlayerTurn)
            {
                StopCoroutine("WriteText");
                StartCoroutine("WriteText", "아직 상대 턴입니다.");
            }
        }
    }

    public void RunAwayButton()
    {
        if (Moving._isPlayerTurn)
        {
            if (_fightingEnemy != null)
            {
                StopCoroutine("WriteText");
                StartCoroutine("WriteText", "도망가~~! ");
                Moving.currentMoney -= Mathf.RoundToInt(Mathf.Max(Moving.currentMoney / runvalue, 0));
                _backGround.CreateEnemy();
                Moving.enemycurrnetHealth = Moving.enemyHealth;
                Moving._playerState = Moving.PlayerState.IDLE;
                PlayerBehave.instance.EndBattle();
                Destroy(_fightingEnemy.gameObject);
                _fightingEnemy = null;
            }
            else
            {
                StopCoroutine("WriteText");
                StartCoroutine("WriteText", "도망가~~! ");
                Moving.currentMoney -= Mathf.RoundToInt(Mathf.Max(Moving.currentMoney / runvalue, 0));
                _backGround.CreateBoss();
                Moving.bosscurrnetHealth = Moving.bossHealth;
                Moving._playerState = Moving.PlayerState.IDLE;
                PlayerBehave.instance.EndBattle();
                Destroy(_fightingBoss.gameObject);
                _fightingBoss = null;
            }
        }
        else
        {
            StartCoroutine(WriteText("아직 상대 턴입니다."));
        }
        _stateUI.UpdateStateText();
    }

    public void BuySkills(int num)
    {
        _storeUI.AblingButtons(false);

        // 상점 문장은 원본대로 이전 타이핑을 멈추지 않고 시작한다
        if (Moving.currentMoney < _storeUI.skillPrice[num] / _storeUI.passive_Sale && !Moving.passive_TheKing) { _storeUI.StartCoroutine("ShowStoreBehave", "돈이 부족해요."); return; }
        if (_skillCount[num] >= skillLimite) { _storeUI.StartCoroutine("ShowStoreBehave", $"스킬은 최대 {skillLimite}개까지 살수 있습니다."); return; }


        if (!Moving.passive_TheKing)
        {
            Moving.currentMoney -= _storeUI.skillPrice[num] / _storeUI.passive_Sale;
            _storeUI.StartCoroutine("ShowStoreBehave", "스킬을 구매하였습니다.");
        }
        else
        {
            _storeUI.StartCoroutine("ShowStoreBehave", "'왕은 돈을 내지 않습니다' ");
        }

        _skillCount[num] += 1;
        _storeUI._skillCountText[num].text = string.Format("{0}/{1}", _skillCount[num], skillLimite);
        _storeUI._playerCoin.text = string.Format("{0}＄", Moving.currentMoney);
    }

    private void SetCountText()
    {
        _skillCountText[0].text = $"{_skillCount[0]} X";
        _skillCountText[1].text = $"{_skillCount[1]} X";
    }

    public IEnumerator HideButtons()
    {
        yield return Waits.Seconds(0.2f);
        WaitForSeconds wait = Waits.Seconds(0.04f);
        for (int i = 0; i < buttons.Length; i++)
        {
            buttons[i].transform.DOLocalMoveX(1800, 0.18f).SetLink(gameObject);
            yield return wait;
        }
    }

    /// <summary>적·보스가 자기 차례를 마쳤을 때 버튼을 다시 보여 준다.</summary>
    public void PlayShowButtons()
    {
        StartCoroutine(ShowButtons());
    }

    public IEnumerator ShowButtons()
    {
        yield return Waits.Seconds(0.2f);

        WaitForSeconds wait = Waits.Seconds(0.08f);
        for (int i = 0; i < buttons.Length; i++)
        {
            buttons[i].transform.DOLocalMoveX(680, 0.12f).SetLink(gameObject);
            yield return wait;
        }
    }
}
