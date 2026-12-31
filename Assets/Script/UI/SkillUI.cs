using System.Collections;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 전투 화면과 전투 진행. 내 차례(공격·회복·도망) → 적의 차례 → ... 를 코루틴 하나로 차례대로 돌린다.
/// 피해 계산식은 GameBalance, 능력치와 아이템 효과는 GameManager 에 있다.
/// </summary>
public class SkillUI : MonoBehaviour
{
    private Image skillUI;
    private Image skillPanel;
    public Animator playerBehave;
    private TextMeshProUGUI _stateText;
    private TextMeshProUGUI _runAwayCost;
    private TextMeshProUGUI[] _skillCountText = new TextMeshProUGUI[2];
    public Enemy _fightingEnemy = null;
    public StoreUI _storeUI;
    public StateUI _stateUI;

    public GameObject[] buttons;

    #region 이번 전투의 상태
    private bool _isPlayerTurn;     // 버튼을 누를 수 있는 때
    private bool _bubbleReady;      // 버블버블: 아직 안 터졌다
    private bool _demiGodReady;     // 데미갓: 아직 안 썼다
    #endregion

    #region 대사 즉시 완성
    private int _typeSerial;        // 문장을 찍기 시작할 때마다 1씩 늘어난다
    private int _typeSkipSerial;    // 이 번호까지의 문장은 클릭으로 끝낸 것
    private char[] _typingChars;    // 지금 찍고 있는(가장 나중에 시작한) 문장. 찍는 중이 아니면 null
    #endregion

    private void Start()
    {
        skillUI = GetComponent<Image>();
        _stateText = transform.Find("StateText/Text").GetComponent<TextMeshProUGUI>();
        _runAwayCost = transform.Find("ExitButton/PenaltyText").GetComponent<TextMeshProUGUI>();
        skillPanel = transform.Find("SkillPanel").GetComponent<Image>();
        _skillCountText[0] = transform.Find("SkillPanel/AttackSkill/CountSkillText").GetComponent<TextMeshProUGUI>();
        _skillCountText[1] = transform.Find("SkillPanel/HealSkill/CountSkillText").GetComponent<TextMeshProUGUI>();

        if (buttons == null || buttons.Length == 0)
        {
            buttons = new GameObject[]
            {
                transform.Find("SkillButton").gameObject,
                transform.Find("EnemyStateButton").gameObject,
                transform.Find("ExitButton").gameObject,
            };
        }

        if (_storeUI == null) _storeUI = FindAnyObjectByType<StoreUI>(FindObjectsInactive.Include);
        if (_stateUI == null) _stateUI = FindAnyObjectByType<StateUI>(FindObjectsInactive.Include);
    }

    #region 전투 시작과 끝
    /// <summary>전투 상대를 정한다. (적을 만난 순간)</summary>
    public void SetEnemy(Enemy enemy)
    {
        _fightingEnemy = enemy;
        _isPlayerTurn = false;
        _bubbleReady = GameManager.passive_Bouble;
        _demiGodReady = GameManager.passive_DemiGod;

        Boss boss = enemy as Boss;
        if (boss != null) boss.healCount = 0;

        StartCoroutine(ShowButtons());
    }

    /// <summary>전투 화면을 올린다. (VS 연출이 끝난 뒤)</summary>
    public void ViewSkillUI()
    {
        BattleSpeed.Apply(true);

        UpdateRunAwayCost();
        SetCountText();
        skillUI.transform.DOLocalMoveY(-354f, 1.3f).SetLink(gameObject);
        OtherWriteText($"당신은 {Josa.Attach(_fightingEnemy.Name, "을", "를")} 만났습니다! ");

        _isPlayerTurn = true;
    }

    public void HideSkillUI()
    {
        Sequence sequence = DOTween.Sequence().SetLink(gameObject);

        sequence.AppendInterval(0.8f);
        sequence.Append(skillUI.transform.DOLocalMoveY(-800, 0.9f));
    }

    private void UpdateRunAwayCost()
    {
        _runAwayCost.text = $"-{GameBalance.RunAwayCost(GameManager.Run.money, GameManager.RunDivisor)}$";
    }

    // 전투가 끝나 필드로 돌아간다. 적은 없어지고 같은 종류의 새 적이 다른 곳에 나타난다
    private void LeaveBattle()
    {
        Enemy enemy = _fightingEnemy;
        _fightingEnemy = null;
        _isPlayerTurn = false;

        PlayerBehave player = PlayerBehave.instance;
        player._setting.ReplaceEnemy(enemy);
        player.EndBattle();
    }
    #endregion

    #region 버튼 (씬에서 이름으로 부른다)
    public void InputSkillButton()
    {
        if (!_isPlayerTurn)
        {
            OtherWriteText("아직 상대 턴입니다. ");
        }
        else
        {
            SetCountText();
            OtherWriteText("무엇을 하시겠습니까? ");
            skillPanel.transform.DOLocalMoveX(670, 0.4f).SetLink(gameObject);
        }
    }

    public void BackButton()
    {
        skillPanel.transform.DOLocalMoveX(1250, 0.27f).SetLink(gameObject);
    }

    public void EnemyStateButton()
    {
        if (_fightingEnemy == null) return;

        Enemy e = _fightingEnemy;
        OtherWriteText($"이름: {e.Name} (Lv.{e.Level})\n체력: {Mathf.Max(0, e.Health)}/{e.MaxHealth}\n공격력: {e.Attack}\n방어력: {e.Defence}\n보상: ${(long)e.Money * GameManager.MoneyValue} ");
    }

    public void AttackButton()
    {
        if (!CanAct(GameBalance.SkillAttack)) return;

        BeginAction(GameBalance.SkillAttack);
        StartCoroutine(PlayerAttack());
    }

    public void HealButton()
    {
        if (!CanAct(GameBalance.SkillHeal)) return;

        BeginAction(GameBalance.SkillHeal);
        StartCoroutine(PlayerHeal());
    }

    public void RunAwayButton()
    {
        if (_fightingEnemy == null) return;

        if (!_isPlayerTurn)
        {
            OtherWriteText("아직 상대 턴입니다. ");
            return;
        }

        _isPlayerTurn = false;
        BackButton();

        int cost = GameBalance.RunAwayCost(GameManager.Run.money, GameManager.RunDivisor);
        GameManager.AddMoney(-cost);
        OtherWriteText(cost > 0 ? $"도망가~~! (-${cost}) " : "도망가~~! ");
        _stateUI.UpdateStateText();

        LeaveBattle();
    }

    private bool CanAct(int skill)
    {
        if (_fightingEnemy == null) return false;

        if (!_isPlayerTurn)
        {
            OtherWriteText("아직 상대 턴입니다. ");
            return false;
        }
        if (GameManager.Run.skillCount[skill] <= 0)
        {
            OtherWriteText("스킬을 다 소모하였습니다. ");
            return false;
        }
        return true;
    }

    private void BeginAction(int skill)
    {
        _isPlayerTurn = false;
        GameManager.Run.skillCount[skill]--;
        SetCountText();
        BackButton();
        StartCoroutine(HideButtons());
    }
    #endregion

    #region 내 차례
    private IEnumerator PlayerAttack()
    {
        Enemy enemy = _fightingEnemy;
        PlayerBehave player = PlayerBehave.instance;
        RunData run = GameManager.Run;

        player.PlayAttack();

        // 피해 계산: 기본 피해 → 강강약약 → 치명타 → 미다스
        int damage = GameBalance.PlayerHit(GameManager.Attack, enemy.Defence);
        if (GameManager.passive_David && GameManager.MaxHealth < enemy.MaxHealth)
        {
            damage = Mathf.RoundToInt(damage * GameBalance.GiantSlayerMultiplier);
        }

        bool critical = GameManager.passive_Critical && Random.value < GameBalance.CriticalChance;
        if (critical) damage = Mathf.RoundToInt(damage * GameBalance.CriticalMultiplier);

        int midas = GameManager.passive_Midas ? Mathf.RoundToInt(damage * GameBalance.MidasRatio(run.money)) : 0;
        int total = damage + midas;

        enemy.Health -= total;

        string name = enemy.Name;
        string bonus = midas > 0 ? $"(+{midas})" : "";
        if (critical) OtherWriteText($"치명적인 공격!!! 당신은 {name}의 피를 {damage}{bonus} 만큼 깎았습니다. ");
        else OtherWriteText($"당신은 {name}의 피를 {damage}{bonus} 만큼 깎았습니다. ");

        yield return Waits.Seconds(0.8f);
        SoundClips.instance.EffectSound(2);
        enemy.PlayHitParticle();

        if (GameManager.passive_Boold)
        {
            int before = run.health;
            GameManager.Heal(Mathf.Max(1, Mathf.RoundToInt(total * GameBalance.LifeStealRatio)));
            int healed = run.health - before;

            if (healed > 0)
            {
                yield return Waits.Seconds(1.4f);
                OtherWriteText($"당신은 +{healed}만큼 피를 빨았습니다. ");
                _stateUI.UpdateStateText();
            }
        }

        if (enemy.Health <= 0)
        {
            yield return EnemyDead();
            yield break;
        }

        yield return Waits.Seconds(1.6f);
        yield return EnemyTurn();
    }

    private IEnumerator PlayerHeal()
    {
        RunData run = GameManager.Run;
        PlayerBehave.instance.PlayHeal();

        int before = run.health;
        GameManager.Heal(Mathf.RoundToInt(GameManager.MaxHealth * GameBalance.HealSkillRatio));
        OtherWriteText($"체력을 {run.health - before}회복 하였습니다. ");
        _stateUI.UpdateStateText();

        yield return Waits.Seconds(2f);
        yield return EnemyTurn();
    }

    private IEnumerator EnemyDead()
    {
        Enemy enemy = _fightingEnemy;
        RunData run = GameManager.Run;

        yield return Waits.Seconds(1.6f);

        long reward = (long)GameManager.MoneyValue * enemy.Money;
        if (reward > GameBalance.GoalMoney) reward = GameBalance.GoalMoney;

        OtherWriteText($"당신은 {Josa.Attach(enemy.Name, "을", "를")} 죽이고 {reward}원을 얻었습니다! ");
        GameManager.AddMoney((int)reward);
        if (enemy.IsBoss) run.bossKills++;
        else run.kills++;
        _stateUI.UpdateStateText();

        yield return Waits.Seconds(2.6f);

        if (GameManager.ReachedGoal)
        {
            PlayerBehave.instance.PlayerWin();
            yield break;
        }

        LeaveBattle();
    }
    #endregion

    #region 적의 차례
    private IEnumerator EnemyTurn()
    {
        Enemy enemy = _fightingEnemy;
        Boss boss = enemy as Boss;
        PlayerBehave player = PlayerBehave.instance;
        RunData run = GameManager.Run;
        string name = enemy.Name;

        if (boss != null && boss.WantsToHeal())
        {
            // 보스: 위기에 몰리면 회복한다
            int healed = boss.HealSelf();
            OtherWriteText($"{Josa.Attach(name, "은", "는")} 위기를 느껴 피를 {healed}회복하였습니다! ");
            player._battleCamera.BossHeal();

            yield return Waits.Seconds(1f);
            boss.SpawnParticle(2, boss.transform.position + Vector3.forward);
            yield return Waits.Seconds(2.2f);
        }
        else if (GameManager.passive_Dodge && Random.value < GameBalance.DodgeChance)
        {
            OtherWriteText("적은 당신에게 손이 닿지 않습니다! ");
            yield return Waits.Seconds(2f);
        }
        else if (_bubbleReady)
        {
            _bubbleReady = false;
            if (!enemy.IsBoss) enemy.SpawnParticle(1, player.transform.position);   // 일반 적 프리팹의 막기 이펙트
            OtherWriteText("당신은 비눗방울로 공격을 막았습니다! 비눗방울은 터졌습니다. ");
            yield return Waits.Seconds(2.8f);
        }
        else
        {
            player._battleCamera.EnemyAttack();
            OtherWriteText($"{name}의 {enemy.Data.attackName}!! ");
            yield return Waits.Seconds(2.2f);

            SoundClips.instance.EffectSound(enemy.IsBoss ? 4 : 3);

            int power = GameBalance.EnemyPower(enemy.Attack, Random.value, enemy.IsBoss);
            int damage = GameBalance.EnemyHit(power, GameManager.Defence, enemy.IsBoss);

            bool poisoned = GameManager.passive_Poison && Random.value < GameBalance.PoisonChance;
            if (poisoned) damage = Mathf.Max(1, Mathf.RoundToInt(damage * GameBalance.PoisonDamageMultiplier));

            run.health -= damage;
            player.PlayGetHit(enemy.IsBoss);
            _stateUI.UpdateStateText();

            yield return Waits.Seconds(1.2f);

            string subject = Josa.Attach(name, "이", "가");
            if (poisoned) OtherWriteText($"[중독된] {subject} 당신의 피를 {damage}만큼 깎았습니다. ");
            else OtherWriteText($"{subject} 당신의 피를 {damage}만큼 깎았습니다. ");

            if (run.health <= 0)
            {
                if (_demiGodReady)
                {
                    _demiGodReady = false;
                    run.health = 1;
                    yield return Waits.Seconds(1.6f);
                    OtherWriteText("'신은 죽지 않는다' ");
                    _stateUI.UpdateStateText();
                }
                else
                {
                    run.health = 0;
                    _stateUI.UpdateStateText();
                    yield return PlayerDead(name);
                    yield break;
                }
            }

            if (GameManager.passive_Reflect)
            {
                int reflected = Mathf.Max(1, Mathf.RoundToInt(damage * GameBalance.ReflectRatio));
                enemy.Health -= reflected;

                yield return Waits.Seconds(1.6f);
                enemy.PlayHitParticle();
                OtherWriteText($"{Josa.Attach(name, "은", "는")} 당신을 때리다가 가시에 찔려 {reflected}의 데미지를 받았습니다. ");

                if (enemy.Health <= 0)
                {
                    yield return EnemyDead();
                    yield break;
                }
            }

            yield return Waits.Seconds(1.6f);
        }

        // 다시 내 차례
        UpdateRunAwayCost();
        _stateUI.UpdateStateText();
        StartCoroutine(ShowButtons());
        _isPlayerTurn = true;
        OtherWriteText("무엇을 하시겠습니까? ");
    }

    private IEnumerator PlayerDead(string enemyName)
    {
        yield return Waits.Seconds(1.8f);
        OtherWriteText($"헐... 당신은 {enemyName}에게 죽고 말았습니다!! ");
        yield return Waits.Seconds(3.3f);
        OtherWriteText("풉.. 창피하지도 않으신가요? 당신은 모든 것을 잃었습니다. 처음으로 돌아갑니다 ");
        yield return Waits.Seconds(4f);

        PlayerBehave.instance.PlayerDead();
    }
    #endregion

    #region 대사
    public void OtherWriteText(string text)
    {
        StopCoroutine("WriteText");
        StartCoroutine("WriteText", text);
    }

    /// <summary>
    /// 대사를 한 글자씩 찍는다. 이름으로 시작하고 멈추는 코루틴이므로("WriteText") 메서드 이름을 바꾸지 말 것.
    /// </summary>
    public IEnumerator WriteText(string text)
    {
        char[] chars = text.ToCharArray();
        int serial = ++_typeSerial;
        _typingChars = chars;

        WaitForSeconds wait = Waits.Seconds(0.037f);
        for (int i = 1; i <= chars.Length; i++)
        {
            if (serial <= _typeSkipSerial) yield break;   // 클릭으로 이미 다 보여 줬다
            _stateText.SetCharArray(chars, 0, i);
            yield return wait;
        }

        if (serial == _typeSerial) _typingChars = null;
    }

    // 버튼의 onClick(Update 단계) 뒤에 확인해야 "방금 누른 버튼이 띄운 대사"가 바로 넘겨지지 않는다
    private void LateUpdate()
    {
        if (_typingChars != null && !PauseMenu.IsOpen && Input.GetMouseButtonDown(0)) CompleteTyping();
    }

    /// <summary>찍고 있는 대사를 끝까지 한 번에 보여 준다. 찍고 있는 대사가 없으면 false.</summary>
    public bool CompleteTyping()
    {
        if (_typingChars == null) return false;

        _typeSkipSerial = _typeSerial;
        _stateText.SetCharArray(_typingChars, 0, _typingChars.Length);
        _typingChars = null;
        return true;
    }
    #endregion

    #region 상점에서 스킬 사기 (씬의 상점 버튼이 부른다)
    /// <summary>num 0: 공격 스킬, 1: 회복 스킬. Shift를 누른 채 누르면 살 수 있는 만큼 산다.</summary>
    public void BuySkills(int num)
    {
        RunData run = GameManager.Run;
        int limit = GameManager.SkillLimit;
        bool free = GameManager.passive_TheKing;
        int price = _storeUI.SkillPrice(num);

        if (run.skillCount[num] >= limit) { _storeUI.SetText($"스킬은 최대 {limit}개까지 살수 있습니다. "); return; }
        if (!free && run.money < price) { _storeUI.SetText("돈이 부족해요. "); return; }

        int wanted = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift) ? limit - run.skillCount[num] : 1;
        int bought = 0;

        while (bought < wanted && run.skillCount[num] < limit && (free || run.money >= price))
        {
            if (!free) GameManager.AddMoney(-price);
            run.skillCount[num]++;
            bought++;
        }

        if (free) _storeUI.SetText("'왕은 돈을 내지 않습니다' ");
        else if (bought > 1) _storeUI.SetText($"스킬을 {bought}개 구매하였습니다. ");
        else _storeUI.SetText("스킬을 구매하였습니다. ");

        _storeUI.UpdatePriceText();
        _stateUI.UpdateStateText();
    }
    #endregion

    private void SetCountText()
    {
        _skillCountText[0].text = $"{GameManager.Run.skillCount[0]} X";
        _skillCountText[1].text = $"{GameManager.Run.skillCount[1]} X";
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
