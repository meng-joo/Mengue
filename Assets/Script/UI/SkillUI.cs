using System.Collections;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 전투 화면과 전투 진행. 내 차례(공격·회복·도망) → 적의 차례 → ... 를 코루틴 하나로 차례대로 돌린다.
/// 피해 계산식은 GameBalance, 능력치와 아이템 효과는 GameManager 에 있다.
/// 몸짓은 BattleActor, 이펙트는 BattleFx, 카메라 각도는 BattleCamera, 적의 차례에 타이밍 맞춰 누르기는 ParryUI 가 맡는다.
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
    private bool _isPlayerTurn;     // 버튼을 누를 수 있는 때 (SetTurn 으로 바꾼다)
    private bool _bubbleReady;      // 버블버블: 아직 안 터졌다
    private bool _demiGodReady;     // 데미갓: 아직 안 썼다
    private bool _enemyFirst;       // 들켜서 시작한 전투: 적이 먼저 공격한다
    private bool _challenge;          // 보스 칸에서 도전해 시작한 전투
    private bool _skipIntro;        // 전투 시작 소개를 Esc 로 넘겼다
    private bool _ambushBonus;      // 날쌩이: 기습으로 시작했고 아직 첫 공격을 하지 않았다
    private bool _weakenReady;      // 밀치기: 다음 적 공격이 약해진다
    private bool _wallReady;        // 철벽: 다음 적 공격을 막고 반격한다
    private int _frenzyTurns;       // 폭주: 남은 내 차례 수
    #endregion

    /// <summary>버튼을 누를 수 있는 때인지. (<see cref="CommandBar"/> 가 읽는다)</summary>
    public bool IsPlayerTurn
    {
        get { return _isPlayerTurn && _fightingEnemy != null; }
    }

    /// <summary>폭주가 남은 내 차례 수 (0 이면 폭주가 아니다).</summary>
    public int FrenzyTurns
    {
        get { return _frenzyTurns; }
    }

    /// <summary>적이 튀어나와 때리는 데 걸리는 시간. 패링 고리가 겹치는 순간에 맞춰 닿는다.</summary>
    private const float StrikeTime = 0.09f;
    /// <summary>내려찍은 뒤 충격이 적에게 닿기까지의 시간.</summary>
    private const float SlamTravelTime = 0.1f;

    private static readonly Color _damageColor = new Color(1f, 0.95f, 0.6f, 1f);
    private static readonly Color _criticalColor = new Color(1f, 0.45f, 0.15f, 1f);
    private static readonly Color _hurtColor = new Color(1f, 0.3f, 0.3f, 1f);
    private static readonly Color _healColor = new Color(0.45f, 1f, 0.55f, 1f);
    private static readonly Color _goldColor = new Color(1f, 0.8f, 0.2f, 1f);
    private static readonly Color _parryColor = new Color(0.45f, 0.9f, 1f, 1f);

    private CanvasGroup[] _turnGroups;      // 내 차례에만 마우스를 받는 것들: 버튼 셋과 스킬 창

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
        // 도망칠 때 잃는 돈은 버튼 왼쪽에 오른쪽 맞춤으로 한 줄에 쓴다 (돈이 많아져도 줄이 바뀌거나 버튼을 덮지 않게)
        _runAwayCost.textWrappingMode = TextWrappingModes.NoWrap;
        _runAwayCost.alignment = TextAlignmentOptions.Right;
        _runAwayCost.rectTransform.anchoredPosition += new Vector2(-10f, 0f);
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

        _turnGroups = new CanvasGroup[buttons.Length + 1];
        for (int i = 0; i < buttons.Length; i++) _turnGroups[i] = buttons[i].AddComponent<CanvasGroup>();
        _turnGroups[buttons.Length] = skillPanel.gameObject.AddComponent<CanvasGroup>();
        SetTurn(false);

        if (_storeUI == null) _storeUI = FindAnyObjectByType<StoreUI>(FindObjectsInactive.Include);
        if (_stateUI == null) _stateUI = FindAnyObjectByType<StateUI>(FindObjectsInactive.Include);

        CommandBar.Create(transform, this);
    }

    #region 전투 시작과 끝
    /// <summary>전투 상대를 정한다. (적과 맞닿은 순간) enemyFirst: 들켜서 시작했으면 true, 적이 먼저 공격한다.</summary>
    public void SetEnemy(Enemy enemy, bool enemyFirst = false, bool challenge = false)
    {
        _fightingEnemy = enemy;
        SetTurn(false);
        _enemyFirst = enemyFirst;
        _challenge = challenge;
        _skipIntro = false;
        _bubbleReady = GameManager.passive_Bouble;
        _demiGodReady = GameManager.passive_DemiGod;
        _ambushBonus = Characters.Current == GameBalance.CharSwift && !enemyFirst && !challenge;
        _weakenReady = false;
        _wallReady = false;
        _frenzyTurns = 0;

        Boss boss = enemy as Boss;
        if (boss != null) boss.healCount = 0;

        StartCoroutine(HideButtons());      // 내가 먼저인 전투에서도, 소개가 끝나고 내 차례가 열릴 때 나온다
    }

    /// <summary>전투 화면을 올린다. (화면 전환으로 가려진 사이) introTime: 전투 카메라가 둘을 소개하는 시간. 그 뒤에 첫 차례가 시작된다.</summary>
    public void ViewSkillUI(float introTime = 0f)
    {
        BattleSpeed.Apply(true);

        if (EnemyHpBox.Instance != null) EnemyHpBox.Instance.Show(_fightingEnemy, 0.7f);

        UpdateRunAwayCost();
        SetCountText();
        skillUI.transform.DOLocalMoveY(-354f, 1.3f).SetLink(gameObject);

        StartCoroutine(BeginBattle(introTime));
    }

    /// <summary>전투 시작 소개를 넘기고 바로 첫 차례로. (Esc)</summary>
    public void SkipIntro()
    {
        _skipIntro = true;
    }

    private IEnumerator BeginBattle(float introTime)
    {
        string name = _fightingEnemy.Name;
        if (_enemyFirst) OtherWriteText($"{name}에게 들켰습니다! {Josa.Attach(name, "이", "가")} 먼저 덤벼듭니다! ");
        else if (_challenge) OtherWriteText($"당신은 {name}에게 도전했습니다! ");
        else OtherWriteText($"당신은 {Josa.Attach(name, "을", "를")} 기습했습니다! ");

        float left = introTime;
        while (left > 0f && !_skipIntro)
        {
            left -= Time.deltaTime;
            yield return null;
        }

        PlayerBehave.instance.OnBattleIntroDone();
        if (_fightingEnemy == null) yield break;

        if (_enemyFirst)
        {
            yield return Waits.Seconds(0.3f);
            yield return EnemyTurn();
        }
        else
        {
            BeginPlayerTurn();
        }
    }

    // 내 차례를 열고 닫는다. 버튼과 스킬 창은 내 차례에만 마우스를 받는다
    // (미끄러져 나가는 동안 한 번 더 눌리면 "아직 상대 턴입니다"가 방금 나온 결과를 지웠다)
    private void SetTurn(bool mine)
    {
        _isPlayerTurn = mine;
        for (int i = 0; i < _turnGroups.Length; i++) _turnGroups[i].blocksRaycasts = mine;
    }

    // 내 차례를 연다. 기다리는 동안 카메라가 여러 각도를 천천히 오간다
    private void BeginPlayerTurn()
    {
        UpdateRunAwayCost();
        _stateUI.UpdateStateText();
        StartCoroutine(ShowButtons());
        SetTurn(true);
        PlayerBehave.instance._battleCamera.SetIdle(true);
    }

    public void HideSkillUI()
    {
        Sequence sequence = DOTween.Sequence().SetLink(gameObject);

        sequence.AppendInterval(0.5f);
        sequence.Append(skillUI.transform.DOLocalMoveY(-800, 0.7f));
    }

    private void UpdateRunAwayCost()
    {
        _runAwayCost.text = $"-{GameBalance.RunAwayCost(GameManager.Run.money, GameManager.RunDivisor)}$";
    }

    // 전투가 끝나 필드로 돌아간다. (싸운 적을 없애고 새 적을 놓는 것은 PlayerBehave 가 전투 화면을 닫을 때 한다)
    private void LeaveBattle()
    {
        _fightingEnemy = null;
        SetTurn(false);
        _frenzyTurns = 0;
        Combo.Hold();       // 콤보는 남는다. 걸어 다니는 동안 시간이 지나면 사라진다

        BattleSpeed.Hold(false);
        ParryUI.Instance.Cancel();
        PlayerBehave.instance.EndBattle();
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
            MoveSkillPanel(670, 0.4f);
        }
    }

    public void BackButton()
    {
        MoveSkillPanel(1250, 0.27f);
    }

    // 열리는 중에 닫으면 여는 움직임은 그만둔다 (여는 쪽이 더 길어서, 그대로 두면 닫은 뒤에 다시 열린다)
    private void MoveSkillPanel(float x, float duration)
    {
        skillPanel.transform.DOKill();
        skillPanel.transform.DOLocalMoveX(x, duration).SetLink(gameObject);
    }

    public void EnemyStateButton()
    {
        if (_fightingEnemy == null) return;

        Enemy e = _fightingEnemy;
        string danger = e.Danger > 0 ? $"  위험도 {e.Danger}" : "";
        OtherWriteText($"이름: {e.Name} (Lv.{e.Level}){danger}\n체력: {Mathf.Max(0, e.Health)}/{e.MaxHealth}\n공격력: {e.Attack}\n방어력: {e.Defence}\n보상: ${(long)e.Money * GameManager.MoneyValue} ");
    }

    public void AttackButton()
    {
        if (!CanAct(GameBalance.SkillAttack)) return;

        BeginAction(GameBalance.SkillAttack);
        StartCoroutine(PlayerAttack(BasicAttack));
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

        SetTurn(false);
        BackButton();

        int cost = GameBalance.RunAwayCost(GameManager.Run.money, GameManager.RunDivisor);
        GameManager.AddMoney(-cost);
        OtherWriteText(cost > 0 ? $"도망가~~! (-${cost}) " : "도망가~~! ");
        _stateUI.UpdateStateText();
        StartCoroutine(HideButtons());

        // 적의 반대쪽으로 튀어 나간다
        PlayerBehave runner = PlayerBehave.instance;
        runner._battleCamera.SetIdle(false);
        runner._battleCamera.Blend(BattleCamera.Shot.High, 0.5f, Ease.OutCubic);
        Vector3 away = runner.Actor.BasePosition - _fightingEnemy.Actor.BasePosition;
        runner.Actor.Flee(away, 5f, 0.5f);
        BattleFx.Jump(runner.Actor.BasePosition + Vector3.down * 0.45f);
        SoundClips.instance.PlayExtra(0, 1, 0.7f, 1.2f);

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
        GameManager.Run.skillCount[skill]--;
        SetCountText();
        BeginTurn();
    }

    // 내 차례의 행동을 시작한다: 버튼을 치운다
    private void BeginTurn()
    {
        SetTurn(false);
        BackButton();
        StartCoroutine(HideButtons());
        PlayerBehave.instance._battleCamera.SetIdle(false);
    }
    #endregion

    #region 내 차례
    /// <summary>공격 한 번의 내용. 기본 공격과 전용 커맨드가 같은 흐름(<see cref="PlayerAttack"/>)을 쓴다.</summary>
    private struct AttackPlan
    {
        public bool command;            // 전용 커맨드 (콤보가 쌓이지 않는다)
        public string shout;            // 머리 위에 뜨는 이름
        public string note;             // 대사 뒤에 붙는 말 (쓴 돈·체력)
        public float multiplier;        // 한 대의 피해 배율
        public int hits;                // 몇 번 때리는지
        public bool ignoreDefence;      // 적의 방어력을 무시한다
        public float healRatio;         // 준 피해 중 이만큼 회복한다
        public bool heavy;              // 큰 한 방 (이펙트와 흔들림이 크다)
    }

    private static AttackPlan BasicAttack
    {
        get { return new AttackPlan { multiplier = 1f, hits = 1 }; }
    }

    /// <summary>전용 커맨드 버튼 (<see cref="CommandBar"/>). slot 0: 첫째, 1: 둘째. 콤보를 쓰고, 스킬 수는 줄지 않는다.</summary>
    public void UseCommand(int slot)
    {
        if (_fightingEnemy == null) return;

        if (!_isPlayerTurn)
        {
            OtherWriteText("아직 상대 턴입니다. ");
            return;
        }

        RunData run = GameManager.Run;
        int who = Characters.Current;
        string name = Characters.CommandName(who, slot);

        if (!Characters.CommandOpen(who, slot))
        {
            int need = GameBalance.CommandKills(slot);
            OtherWriteText($"아직 익히지 못했습니다. {Josa.Attach(Characters.Name(who), "으로", "로")} 적을 {need}마리 잡으면 열립니다. ({Profile.Kills(who)}/{need}) ");
            return;
        }

        int cost = GameBalance.CommandCost(who, slot);
        if (Combo.Count < cost)
        {
            OtherWriteText($"콤보가 모자랍니다. {name}: 콤보 {cost} 필요 (지금 {Combo.Count}) ");
            return;
        }

        // 부자맨의 커맨드는 돈도 쓴다
        int price = GameManager.CommandPrice(slot);
        if (run.money < price)
        {
            OtherWriteText($"돈이 부족합니다. {name}: ${price} 필요 ");
            return;
        }

        Combo.Spend(cost);
        if (price > 0) GameManager.AddMoney(-price);
        BeginTurn();

        AttackPlan plan = new AttackPlan { command = true, shout = name, multiplier = 1f, hits = 1 };
        if (price > 0) plan.note = $"(-${price}) ";

        switch (who * GameBalance.CommandCount + slot)
        {
            case 0:     // 맹그: 박치기
                plan.multiplier = GameBalance.HeadbuttMultiplier;
                break;
            case 1:     // 맹그: 맹그러시
                plan.multiplier = GameBalance.RushMultiplier;
                plan.hits = GameBalance.RushHits;
                break;
            case 2:     // 돌맹: 밀치기 (다음 적 공격이 약해진다)
                plan.multiplier = GameBalance.ShoveMultiplier;
                _weakenReady = true;
                break;
            case 3:     // 돌맹: 철벽 (때리지 않고 자세를 잡는다)
                StartCoroutine(PlayerWall());
                return;
            case 4:     // 날쌩이: 연속 찌르기
                plan.multiplier = GameBalance.TwinMultiplier;
                plan.hits = GameBalance.TwinHits;
                break;
            case 5:     // 날쌩이: 그림자 베기
                plan.multiplier = GameBalance.ShadowMultiplier;
                plan.ignoreDefence = true;
                plan.heavy = true;
                break;
            case 6:     // 부자맨: 동전 던지기
                plan.multiplier = GameBalance.CoinTossMultiplier;
                break;
            case 7:     // 부자맨: 황금 폭탄
                plan.multiplier = GameBalance.GoldBombMultiplier;
                plan.heavy = true;
                break;
            case 8:     // 레이첼 모건: 주사위
                plan.multiplier = Mathf.Round(Random.Range(GameBalance.DiceMin, GameBalance.DiceMax) * 10f) / 10f;
                plan.shout = $"{name} x{plan.multiplier:0.0}";
                plan.heavy = plan.multiplier >= 2f;
                break;
            case 9:     // 레이첼 모건: 잭팟
                if (Random.value < GameBalance.JackpotChance)
                {
                    plan.multiplier = GameBalance.JackpotMultiplier;
                    plan.shout = name + "!!";
                    plan.heavy = true;
                }
                else
                {
                    plan.shout = "꽝...";
                }
                break;
            case 10:    // 파괴하는 자: 분노 (체력을 쓴다. 이걸로 죽지는 않는다)
            {
                int before = run.health;
                run.health = Mathf.Max(1, run.health - Mathf.RoundToInt(GameManager.MaxHealth * GameBalance.RageHealthCost));
                plan.note = $"(체력 -{before - run.health}) ";
                plan.multiplier = GameBalance.RageMultiplier;
                plan.heavy = true;
                _stateUI.UpdateStateText();
                break;
            }
            case 11:    // 파괴하는 자: 폭주 (이번 공격부터 내 차례 몇 번 동안)
                _frenzyTurns = GameBalance.FrenzyTurns;
                plan.heavy = true;
                break;
            case 12:    // 검은 맹그: 암흑 박치기
                plan.multiplier = GameBalance.DarkButtMultiplier;
                plan.healRatio = GameBalance.DarkButtHeal;
                break;
            default:    // 검은 맹그: 종말
                plan.multiplier = GameBalance.DoomMultiplier;
                plan.heavy = true;
                break;
        }

        StartCoroutine(PlayerAttack(plan));
    }

    private IEnumerator PlayerAttack(AttackPlan plan)
    {
        Enemy enemy = _fightingEnemy;
        PlayerBehave player = PlayerBehave.instance;
        RunData run = GameManager.Run;
        BattleCamera cam = player._battleCamera;
        BattleActor me = player.Actor;
        BattleActor foe = enemy.Actor;
        float size = enemy.IsBoss ? 2f : 1f;
        Color mine = PlayerBehave.ThemeColor;

        // 피해 계산: 기본 피해 → 강강약약 → 치명타 → 커맨드·콤보·폭주·기습의 배율 → 미다스
        int damage = GameBalance.PlayerHit(GameManager.AttackNow, plan.ignoreDefence ? 0 : enemy.Defence);
        bool giantSlayer = GameManager.passive_David && GameManager.MaxHealth < enemy.MaxHealth;
        if (giantSlayer) damage = Mathf.RoundToInt(damage * GameBalance.GiantSlayerMultiplier);

        bool critical = GameManager.passive_Critical && Random.value < GameBalance.CriticalChance;
        if (critical) damage = Mathf.RoundToInt(damage * GameBalance.CriticalMultiplier);

        bool ambush = _ambushBonus;     // 날쌩이: 기습으로 시작한 전투의 첫 공격
        _ambushBonus = false;

        float scale = plan.multiplier * Combo.Scale;
        if (_frenzyTurns > 0) scale *= 1f + GameBalance.FrenzyBonus;
        if (ambush) scale *= GameBalance.SwiftAmbushMultiplier;
        damage = Mathf.Max(1, Mathf.RoundToInt(damage * scale));

        bool big = critical || plan.heavy;

        // 제자리에서 움츠렸다가 뛰어올라 내려찍는다
        OtherWriteText(plan.command ? $"{plan.shout}! {plan.note}" : "당신의 공격! ");
        cam.Cut(BattleCamera.Shot.PlayerFocus);
        cam.PushIn(0.1f, 0.5f);
        cam.Follow(me);

        Vector3 feet = me.BasePosition + Vector3.down * 0.45f;
        BattleFx.Jump(feet);
        SoundClips.instance.PlayExtra(0, 1, 0.7f, big ? 0.85f : 1.1f);

        // 이름은 몸의 옆에 띄운다 (위에 띄우면 뛰어오르는 몸이 가린다)
        Vector3 shoutAt = me.BasePosition + Vector3.up + cam.ViewRight * 1.5f;
        if (plan.command)
        {
            BattleFx.Command(me.BasePosition, mine);
            FloatingText.Spawn(shoutAt, plan.shout + "!", mine, 6f, 0.35f, 0.9f);
        }
        else if (ambush)
        {
            FloatingText.Spawn(shoutAt, $"기습 x{GameBalance.SwiftAmbushMultiplier:0.#}!", mine, 5.5f, 0.35f, 0.9f);
        }

        bool landed = false;
        me.JumpSlam(big ? 1.9f : 1.4f, () => landed = true);
        while (!landed) yield return null;

        // 내려찍은 충격이 바닥을 타고 적에게 간다
        cam.Follow(null);
        cam.Cut(BattleCamera.Shot.Wide);
        cam.Shake(0.14f, 0.2f);
        BattleFx.Slam(feet, foe.BasePosition, critical ? _criticalColor : (plan.command ? mine : _goldColor), SlamTravelTime);
        SoundClips.instance.PlayEffect(5, 0.5f, 0.7f);
        yield return Waits.Seconds(SlamTravelTime);

        Vector3 hitPoint = foe.BasePosition;
        Vector3 push = foe.BasePosition - me.BasePosition;
        int dealt = 0;          // 깎은 체력 (미다스 제외)
        int midasDealt = 0;

        for (int hit = 0; hit < plan.hits; hit++)
        {
            if (hit > 0)
            {
                // 이어 치기: 짧게 튀어 나가 한 번 더
                yield return Waits.Seconds(0.2f);
                me.Strike(push, push.magnitude * 0.5f, 0.07f, 0.12f);
                SoundClips.instance.PlayExtra(0, 1, 0.5f, 1.3f + hit * 0.15f);
                yield return Waits.Seconds(0.07f);
            }

            int midas = GameManager.passive_Midas ? Mathf.RoundToInt(damage * GameBalance.MidasRatio(run.money)) : 0;
            enemy.Health -= damage + midas;
            dealt += damage;
            midasDealt += midas;
            SoundClips.instance.EffectSound(2);

            if (critical && hit == 0)
            {
                BattleFx.Critical(hitPoint, me.BasePosition, size);
                cam.Shake(0.5f, 0.45f);
                cam.Punch(9f, 0.4f);
                BattleSpeed.HitStop(0.14f);
                FloatingText.Spawn(hitPoint + Vector3.up * (1.25f * size), "치명타!", _criticalColor, 5f, 0.5f, 1f);
            }
            else if (plan.command)
            {
                BattleFx.CommandHit(hitPoint, me.BasePosition, mine, size, plan.heavy);
                cam.Shake(plan.heavy ? 0.45f : 0.26f, plan.heavy ? 0.4f : 0.25f);
                if (plan.heavy) cam.Punch(8f, 0.35f);
                BattleSpeed.HitStop(plan.heavy ? 0.12f : 0.06f);
            }
            else
            {
                BattleFx.Hit(hitPoint, me.BasePosition, size);
                cam.Shake(0.22f, 0.25f);
                BattleSpeed.HitStop(0.06f);
            }
            if (giantSlayer && hit == 0) BattleFx.GiantSlayer(hitPoint, size);

            foe.Recoil(push, big ? 0.75f : 0.4f);
            foe.Flash(Color.white, 0.2f);

            // 여러 번 때리면 숫자가 옆으로 나란히 뜬다
            Vector3 numberAt = hitPoint + Vector3.up * (0.75f * size) + cam.ViewRight * ((hit - (plan.hits - 1) * 0.5f) * 0.7f);
            Color numberColor = critical ? _criticalColor : (plan.command ? mine : _damageColor);
            FloatingText.Spawn(numberAt, damage.ToString(), numberColor, big ? 7f : 5.5f, 0.7f, 1f);

            if (midas > 0)
            {
                BattleFx.Midas(hitPoint, size);
                FloatingText.Spawn(hitPoint + Vector3.up * (0.3f * size) + cam.ViewRight * 0.5f, "+" + midas, _goldColor, 4f, 0.6f, 1.1f);
            }
        }

        if (!plan.command) Combo.Add();     // 기본 공격만 콤보가 쌓인다

        string name = enemy.Name;
        string bonus = midasDealt > 0 ? $"(+{midasDealt})" : "";
        string head = critical ? "치명적인 공격!!! " : (plan.hits > 1 ? $"{plan.hits}연타! " : "");
        OtherWriteText($"{head}당신은 {name}의 피를 {dealt}{bonus} 만큼 깎았습니다. ");

        yield return Waits.Seconds(0.9f);

        // 흡혈(아이템)과 암흑 박치기: 준 피해의 일부를 회복한다
        float healRatio = plan.healRatio + (GameManager.passive_Boold ? GameBalance.LifeStealRatio : 0f);
        if (healRatio > 0f)
        {
            int before = run.health;
            GameManager.Heal(Mathf.Max(1, Mathf.RoundToInt((dealt + midasDealt) * healRatio)));
            int healed = run.health - before;

            if (healed > 0)
            {
                // 적에게서 붉은 빛이 빨려 온다
                BattleFx.LifeSteal(foe.BasePosition, me.BasePosition, 0.3f);
                yield return Waits.Seconds(0.3f);

                BattleFx.LifeStealArrive(me.BasePosition);
                me.Pop(0.2f);
                FloatingText.Spawn(me.BasePosition + Vector3.up * 0.8f, "+" + healed, _hurtColor, 4.5f, 0.6f, 0.9f);
                OtherWriteText($"당신은 +{healed}만큼 피를 빨았습니다. ");
                _stateUI.UpdateStateText();
                yield return Waits.Seconds(0.9f);
            }
        }

        if (enemy.Health <= 0)
        {
            yield return EnemyDead();
            yield break;
        }

        yield return Waits.Seconds(0.5f);
        yield return EnemyTurn();
    }

    // 철벽: 때리지 않고 자세를 잡는다. 다음 적 공격을 받아 내고 저절로 반격한다
    private IEnumerator PlayerWall()
    {
        PlayerBehave player = PlayerBehave.instance;
        BattleCamera cam = player._battleCamera;
        BattleActor me = player.Actor;

        _wallReady = true;

        cam.Cut(BattleCamera.Shot.PlayerFocus);
        cam.PushIn(0.1f, 0.5f);
        BattleFx.Wall(me.BasePosition);
        me.Pop(0.3f);
        SoundClips.instance.PlayExtra(1, 1, 0.8f, 0.8f);
        FloatingText.Spawn(me.BasePosition + Vector3.up * 0.8f + cam.ViewRight * 1.3f, "철벽!", PlayerBehave.ThemeColor, 6f, 0.3f, 1f);
        OtherWriteText("철벽! 단단히 버티고 섭니다. ");

        yield return Waits.Seconds(1.1f);
        cam.Blend(BattleCamera.Shot.Wide, 0.4f);
        yield return Waits.Seconds(0.4f);
        yield return EnemyTurn();
    }

    private IEnumerator PlayerHeal()
    {
        RunData run = GameManager.Run;
        PlayerBehave player = PlayerBehave.instance;
        BattleCamera cam = player._battleCamera;

        cam.Cut(BattleCamera.Shot.PlayerFocus);
        cam.PushIn(0.1f, 0.5f);
        player.PlayHeal();
        SoundClips.instance.PlayExtra(0, 1, 0.6f, 1.4f);

        int before = run.health;
        GameManager.Heal(Mathf.RoundToInt(GameManager.MaxHealth * GameBalance.HealSkillRatio));
        int healed = run.health - before;
        OtherWriteText($"체력을 {healed}회복 하였습니다. ");
        FloatingText.Spawn(player.Actor.BasePosition + Vector3.up * 0.6f + cam.ViewRight * 1.3f, "+" + healed, _healColor, 6.5f, 0.35f, 1.1f);
        _stateUI.UpdateStateText();

        yield return Waits.Seconds(1.3f);
        cam.Blend(BattleCamera.Shot.Wide, 0.4f);
        yield return Waits.Seconds(0.4f);
        yield return EnemyTurn();
    }

    private IEnumerator EnemyDead()
    {
        Enemy enemy = _fightingEnemy;
        RunData run = GameManager.Run;
        PlayerBehave player = PlayerBehave.instance;
        BattleCamera cam = player._battleCamera;
        float size = enemy.IsBoss ? 2f : 1f;

        yield return Waits.Seconds(0.45f);

        // 돌면서 쓰러져 사라진다
        cam.Cut(BattleCamera.Shot.EnemyFocus);
        cam.Shake(0.3f, 0.4f);
        enemy.Actor.Defeat(0.7f);
        BattleFx.Defeat(enemy.Actor.BasePosition, enemy.ThemeColor, size);
        SoundClips.instance.PlayEffect(enemy.IsBoss ? 4 : 3, 0.8f, 0.9f);

        yield return Waits.Seconds(1f);

        long reward = (long)GameManager.MoneyValue * enemy.Money;
        if (reward > GameBalance.GoalMoney) reward = GameBalance.GoalMoney;

        // 숙련: 이 캐릭터로 잡은 수가 차면 전용 커맨드가 열린다
        int who = Characters.Current;
        int killsBefore = Profile.Kills(who);
        Profile.AddKill(who);
        string learned = "";
        for (int slot = 0; slot < GameBalance.CommandCount; slot++)
        {
            if (killsBefore + 1 != GameBalance.CommandKills(slot)) continue;
            learned = $"새 커맨드 '{Characters.CommandName(who, slot)}' 습득! ";
        }

        OtherWriteText($"당신은 {Josa.Attach(enemy.Name, "을", "를")} 죽이고 {reward}원을 얻었습니다! {learned}");
        GameManager.AddMoney((int)reward);
        if (enemy.IsBoss) run.bossKills++;
        else run.kills++;
        Quests.Report(enemy.IsBoss ? GameBalance.QuestBoss : GameBalance.QuestKill);
        if (enemy.IsBoss) Profile.ReportBossKill(player._setting.Danger);      // 오르기 전의 위험도로 본다
        player._setting.AddDanger(enemy.IsBoss);     // 잡을수록 동굴이 위험해진다
        _stateUI.UpdateStateText();

        cam.Blend(BattleCamera.Shot.PlayerFocus, 0.45f, Ease.OutCubic);
        BattleFx.Reward(player.Actor.BasePosition);
        player.Actor.HopTwice(0.4f);
        SoundClips.instance.PlayEffect(0, 0.9f, 1f);
        // 가까운 화면에서는 머리 위가 적의 체력 상자에 가린다. 돈은 왼쪽의 금화 아이콘 밑에, 새 커맨드는 오른쪽 위에 띄운다
        // (오른쪽 가운데는 위험도 안내가 나오는 자리)
        Vector3 body = player.Actor.BasePosition;
        FloatingText.Spawn(body - cam.ViewRight * 1.1f, "+$" + reward, _goldColor, 5.5f, 0.15f, 1.5f);
        if (learned.Length > 0)
        {
            Vector3 news = body + cam.ViewRight * 1.72f + Vector3.up * 0.9f;
            Fx.Icon(PixelArt.Up, news - cam.ViewRight * 0.6f, 1.1f, 1.6f);
            FloatingText.Spawn(news, "새 커맨드!", PlayerBehave.ThemeColor, 5f, 0.2f, 1.9f);
        }

        yield return Waits.Seconds(learned.Length > 0 ? 3.2f : 2.1f);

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
        BattleCamera cam = player._battleCamera;
        BattleActor me = player.Actor;
        BattleActor foe = enemy.Actor;
        string name = enemy.Name;
        float size = enemy.IsBoss ? 2f : 1f;

        cam.SetIdle(false);

        if (boss != null && boss.WantsToHeal())
        {
            // 보스: 위기에 몰리면 회복한다
            int healed = boss.HealSelf();
            OtherWriteText($"{Josa.Attach(name, "은", "는")} 위기를 느껴 피를 {healed}회복하였습니다! ");

            cam.Cut(BattleCamera.Shot.EnemyFocus);
            cam.PushIn(0.12f, 1.4f);
            cam.Shake(0.06f, 1.2f);
            foe.Pop(0.25f);
            BattleFx.BossHeal(foe.BasePosition, size);
            FloatingText.Spawn(foe.BasePosition + Vector3.up * 1.6f, "+" + healed, _healColor, 6f, 0.8f, 1.2f);

            yield return Waits.Seconds(1.9f);
            cam.Blend(BattleCamera.Shot.Wide, 0.45f);
            yield return Waits.Seconds(0.5f);
        }
        else
        {
            yield return EnemyAttack(enemy);
            if (_fightingEnemy == null || enemy.Health <= 0 || run.health <= 0) yield break;   // 전투가 끝났다

            cam.Blend(BattleCamera.Shot.Wide, 0.45f);
        }

        // 다시 내 차례
        if (_frenzyTurns > 0) _frenzyTurns--;
        BeginPlayerTurn();
        OtherWriteText("무엇을 하시겠습니까? ");
    }

    // 적의 공격 한 번: 준비 → (패링 타이밍) → 타격 → 결과
    private IEnumerator EnemyAttack(Enemy enemy)
    {
        PlayerBehave player = PlayerBehave.instance;
        RunData run = GameManager.Run;
        BattleCamera cam = player._battleCamera;
        BattleActor me = player.Actor;
        BattleActor foe = enemy.Actor;
        string name = enemy.Name;
        bool isBoss = enemy.IsBoss;
        float size = isBoss ? 2f : 1f;

        Vector3 toPlayer = me.BasePosition - foe.BasePosition;
        toPlayer.y = 0f;
        float distance = toPlayer.magnitude;
        Vector3 side = Vector3.Cross(Vector3.up, toPlayer.normalized);

        // 이번 공격이 어떻게 될지 미리 정해 둔다 (피할지, 방울이 막을지, 독에 걸렸는지)
        bool walled = _wallReady;       // 철벽: 이번 공격을 받아 낸다
        bool weakened = _weakenReady;   // 밀치기: 이번 공격이 약하다
        _wallReady = false;
        _weakenReady = false;

        bool dodged = !walled && GameManager.passive_Dodge && Random.value < GameBalance.DodgeChance;
        bool bubbled = !walled && !dodged && _bubbleReady;
        bool poisoned = GameManager.passive_Poison && Random.value < GameBalance.PoisonChance;
        bool canParry = !walled && !dodged && !bubbled;

        OtherWriteText($"{name}의 {enemy.Data.attackName}!! ");
        cam.Blend(BattleCamera.Shot.Clash, 0.3f, Ease.OutCubic);

        if (poisoned)
        {
            BattleFx.Poison(foe.BasePosition, size);
            FloatingText.Spawn(foe.BasePosition + Vector3.up * (0.9f * size), "중독", new Color(0.8f, 0.5f, 1f, 1f), 4f, 0.5f, 1f);
        }

        // 준비: 뒤로 물러나 힘을 모은다. 고리가 겹치는 순간에 공격이 닿는다
        float ringTime = Random.Range(GameBalance.ParryRingTimeMin, GameBalance.ParryRingTimeMax);
        if (isBoss) ringTime /= GameBalance.ParryBossSpeed;
        float windup = ringTime - StrikeTime;

        BattleSpeed.Hold(true);     // 타이밍은 전투 속도와 상관없이 같다
        ParryUI parry = ParryUI.Instance;
        if (canParry)
        {
            parry.Begin(ringTime, () => me.BasePosition, GameBalance.ParryPerfectWindow, GameBalance.ParryGoodWindow, GameBalance.ParryLateGrace, _parryColor, "막아라!");
        }
        foe.Windup(toPlayer, 0.4f * size, windup);

        float elapsed = 0f;
        float nextCharge = 0f;
        while (elapsed < windup)
        {
            elapsed += Time.deltaTime;
            if (elapsed >= nextCharge)
            {
                BattleFx.Charge(foe.BasePosition, enemy.ThemeColor, size);
                nextCharge += 0.16f;
            }
            yield return null;
        }

        // 타격
        foe.Strike(toPlayer, distance * 0.6f, StrikeTime, 0.32f);
        if (canParry)
        {
            while (!parry.Finished) yield return null;
        }
        else
        {
            yield return Waits.Seconds(StrikeTime);
        }
        BattleSpeed.Hold(false);

        Vector3 hitPoint = me.BasePosition - toPlayer.normalized * 0.35f;

        if (walled)
        {
            // 철벽: 그대로 받아 내고 저절로 되받아친다
            BattleFx.ParryPerfect(hitPoint, foe.BasePosition);
            SoundClips.instance.PlayExtra(1, 1, 1f, 1.3f);
            cam.Shake(0.3f, 0.3f);
            BattleSpeed.HitStop(0.1f);
            foe.Recoil(-toPlayer, 0.7f);
            me.Pop(0.25f);
            FloatingText.Spawn(me.BasePosition + Vector3.up * 0.95f, "철벽!", _parryColor, 7f, 0.6f, 0.9f);
            OtherWriteText("철벽! 공격을 받아 내고 되받아칩니다! ");

            yield return Waits.Seconds(0.45f);
            yield return CounterStrike(enemy, false);
            yield break;
        }

        if (dodged)
        {
            me.Sidestep(side, 1f);
            BattleFx.Dodge(me.BasePosition, side);
            SoundClips.instance.PlayExtra(0, 1, 0.5f, 1.6f);
            FloatingText.Spawn(me.BasePosition + Vector3.up * 0.9f, "회피!", _parryColor, 5f, 0.6f, 1f);
            OtherWriteText("적은 당신에게 손이 닿지 않습니다! ");
            yield return Waits.Seconds(1.5f);
            yield break;
        }

        if (bubbled)
        {
            _bubbleReady = false;
            BattleFx.Bubble(me.BasePosition);
            SoundClips.instance.PlayEffect(1, 0.9f, 1.5f);
            cam.Shake(0.12f, 0.25f);
            foe.Recoil(-toPlayer, 0.5f);
            FloatingText.Spawn(me.BasePosition + Vector3.up * 0.9f, "퐁!", _parryColor, 5.5f, 0.6f, 1f);
            OtherWriteText("당신은 비눗방울로 공격을 막았습니다! 비눗방울은 터졌습니다. ");
            yield return Waits.Seconds(2f);
            yield break;
        }

        int power = GameBalance.EnemyPower(enemy.Attack, Random.value, isBoss);
        int damage = GameBalance.EnemyHit(power, GameManager.Defence, isBoss);
        if (poisoned) damage = Mathf.Max(1, Mathf.RoundToInt(damage * GameBalance.PoisonDamageMultiplier));
        if (weakened) damage = Mathf.Max(1, Mathf.RoundToInt(damage * GameBalance.ShoveWeaken));

        ParryUI.Result result = parry.Outcome;

        if (result == ParryUI.Result.Perfect)
        {
            // 완벽한 패링: 피해 없음 + 반격 기회
            Quests.Report(GameBalance.QuestParry);
            Profile.ReportParry();
            Combo.Add();
            BattleFx.ParryPerfect(hitPoint, foe.BasePosition);
            SoundClips.instance.PlayExtra(1, 1, 1f, 1.7f);
            SoundClips.instance.PlayEffect(2, 0.5f, 1.6f);
            cam.Shake(0.3f, 0.3f);
            cam.Punch(7f, 0.3f);
            BattleSpeed.HitStop(0.13f);
            foe.Recoil(-toPlayer, 0.7f);
            me.Pop(0.25f);
            parry.ShowResult("완벽!", Color.white);
            FloatingText.Spawn(me.BasePosition + Vector3.up * 0.95f, "완벽!", Color.white, 8f, 0.6f, 0.9f);
            OtherWriteText("완벽한 패링! 지금이다, 반격! ");

            yield return Waits.Seconds(0.4f);
            yield return CounterChance(enemy);
            yield break;
        }

        bool guarded = result == ParryUI.Result.Good;
        if (guarded) damage = GameBalance.ParryDamage(damage, GameManager.GuardRatio);

        SoundClips.instance.EffectSound(isBoss ? 4 : 3);
        run.health -= damage;

        if (guarded)
        {
            BattleFx.ParryGood(hitPoint, foe.BasePosition);
            SoundClips.instance.PlayExtra(1, 1, 0.8f, 1.1f);
            me.Recoil(toPlayer, 0.22f);
            cam.Shake(0.16f, 0.22f);
            parry.ShowResult("막았다!", _parryColor);
        }
        else
        {
            BattleFx.PlayerHit(me.BasePosition, isBoss);
            me.Recoil(toPlayer, isBoss ? 0.75f : 0.55f);
            me.Flash(new Color(1f, 0.2f, 0.2f, 1f), 0.22f);
            cam.Shake(isBoss ? 0.6f : 0.4f, 0.4f);
            cam.HitFlash();
            BattleSpeed.HitStop(0.08f);

            // 그대로 맞으면 콤보가 끊긴다 (폭주 중에는 남고, 검은 맹그는 절반이 남는다)
            if (_frenzyTurns <= 0 && Combo.Count > 0)
            {
                bool lostAll = Characters.Current != GameBalance.CharDark || Combo.Count < 2;
                Combo.Break(Characters.Current == GameBalance.CharDark ? GameBalance.DarkComboKeep : 0f);
                FloatingText.Spawn(me.BasePosition + Vector3.up * 1.35f, lostAll ? "콤보 끊김" : "콤보 절반", new Color(0.75f, 0.75f, 0.78f, 1f), 3.6f, 0.4f, 0.9f);
            }
        }

        FloatingText.Spawn(me.BasePosition + Vector3.up * 0.9f, "-" + damage, _hurtColor, guarded ? 4.5f : 6f, 0.7f, 1f);
        _stateUI.UpdateStateText();

        yield return Waits.Seconds(0.6f);

        string subject = Josa.Attach(name, "이", "가");
        string prefix = (poisoned ? "[중독된] " : "") + (weakened ? "[밀려난] " : "");
        if (guarded) OtherWriteText($"막았다! {prefix}{subject} 당신의 피를 {damage}만큼만 깎았습니다. ");
        else OtherWriteText($"{prefix}{subject} 당신의 피를 {damage}만큼 깎았습니다. ");

        if (run.health <= 0)
        {
            if (_demiGodReady)
            {
                _demiGodReady = false;
                run.health = 1;
                yield return Waits.Seconds(1.2f);
                BattleFx.DemiGod(me.BasePosition);
                me.Pop(0.35f);
                SoundClips.instance.PlayEffect(6, 0.9f, 0.8f);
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

            yield return Waits.Seconds(1f);
            BattleFx.Thorns(me.BasePosition, foe.BasePosition, 0.15f);
            yield return Waits.Seconds(0.15f);
            BattleFx.ThornsHit(foe.BasePosition, size);
            foe.Recoil(-toPlayer, 0.25f);
            SoundClips.instance.PlayEffect(2, 0.6f, 1.3f);
            FloatingText.Spawn(foe.BasePosition + Vector3.up * (0.75f * size), reflected.ToString(), _healColor, 4.5f, 0.6f, 0.9f);
            OtherWriteText($"{Josa.Attach(name, "은", "는")} 당신을 때리다가 가시에 찔려 {reflected}의 데미지를 받았습니다. ");

            if (enemy.Health <= 0)
            {
                yield return EnemyDead();
                yield break;
            }
        }

        yield return Waits.Seconds(1.2f);
    }

    // 완벽한 패링 뒤의 반격 기회. 적 위의 표시가 겹치는 순간에 한 번 더 누르면 반격한다
    private IEnumerator CounterChance(Enemy enemy)
    {
        PlayerBehave player = PlayerBehave.instance;
        BattleCamera cam = player._battleCamera;
        BattleActor me = player.Actor;
        BattleActor foe = enemy.Actor;
        float size = enemy.IsBoss ? 2f : 1f;
        Vector3 toEnemy = foe.BasePosition - me.BasePosition;
        toEnemy.y = 0f;

        BattleSpeed.Hold(true);
        ParryUI parry = ParryUI.Instance;
        parry.Begin(GameBalance.CounterRingTime, () => foe.BasePosition, GameBalance.CounterWindow, GameBalance.CounterWindow, GameBalance.CounterWindow, _goldColor, "반격!");
        while (!parry.Finished) yield return null;
        BattleSpeed.Hold(false);

        if (parry.Outcome != ParryUI.Result.Perfect)
        {
            parry.ShowResult("놓쳤다", new Color(0.75f, 0.75f, 0.75f, 1f));
            OtherWriteText("반격할 틈을 놓쳤습니다. ");
            yield return Waits.Seconds(1f);
            yield break;
        }

        parry.ShowResult("반격!", _goldColor);
        yield return CounterStrike(enemy, true);
    }

    // 반격: 앞으로 튀어 나가 벤다. timed: 타이밍을 맞춰서 한 반격 (의뢰에 센다. 철벽의 자동 반격은 세지 않는다)
    private IEnumerator CounterStrike(Enemy enemy, bool timed)
    {
        PlayerBehave player = PlayerBehave.instance;
        BattleCamera cam = player._battleCamera;
        BattleActor me = player.Actor;
        BattleActor foe = enemy.Actor;
        float size = enemy.IsBoss ? 2f : 1f;
        Vector3 toEnemy = foe.BasePosition - me.BasePosition;
        toEnemy.y = 0f;

        float scale = Combo.Scale * (_frenzyTurns > 0 ? 1f + GameBalance.FrenzyBonus : 1f);
        int damage = GameBalance.CounterDamage(GameBalance.PlayerHit(GameManager.AttackNow, enemy.Defence));
        damage = Mathf.Max(1, Mathf.RoundToInt(damage * scale));
        cam.Blend(BattleCamera.Shot.Wide, 0.2f, Ease.OutCubic);
        me.Strike(toEnemy, toEnemy.magnitude * 0.62f, 0.08f, 0.3f);
        SoundClips.instance.PlayExtra(0, 1, 0.6f, 1.5f);
        yield return Waits.Seconds(0.08f);

        enemy.Health -= damage;
        if (timed) Quests.Report(GameBalance.QuestCounter);
        Combo.Add();
        SoundClips.instance.EffectSound(2);
        BattleFx.Counter(foe.BasePosition, me.BasePosition, size);
        cam.Shake(0.32f, 0.3f);
        BattleSpeed.HitStop(0.1f);
        foe.Recoil(toEnemy, 0.6f);
        foe.Flash(Color.white, 0.2f);
        FloatingText.Spawn(foe.BasePosition + Vector3.up * (0.75f * size), damage.ToString(), _parryColor, 6f, 0.7f, 1f);
        OtherWriteText($"반격! 당신은 {enemy.Name}의 피를 {damage} 만큼 깎았습니다. ");

        if (enemy.Health <= 0)
        {
            yield return Waits.Seconds(0.4f);
            yield return EnemyDead();
            yield break;
        }

        yield return Waits.Seconds(1.3f);
    }

    private IEnumerator PlayerDead(string enemyName)
    {
        PlayerBehave player = PlayerBehave.instance;
        player._battleCamera.Blend(BattleCamera.Shot.PlayerFocus, 0.6f, Ease.OutCubic);
        player.Actor.Defeat(1.1f);
        BattleFx.Defeat(player.Actor.BasePosition, PlayerBehave.ThemeColor, 1f);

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

    // 버튼을 내놓거나 치울 때마다 1씩 늘어난다. 나중에 시킨 쪽만 끝까지 간다
    // (차례가 열리는 순간에 1·2 키로 커맨드를 쓰면 둘이 겹쳐서, 내놓는 쪽이 늦게 끝나 버튼이 남는다)
    private int _buttonSerial;

    public IEnumerator HideButtons()
    {
        int serial = ++_buttonSerial;
        yield return Waits.Seconds(0.2f);
        WaitForSeconds wait = Waits.Seconds(0.04f);
        for (int i = 0; i < buttons.Length; i++)
        {
            if (serial != _buttonSerial) yield break;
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
        int serial = ++_buttonSerial;
        yield return Waits.Seconds(0.2f);

        WaitForSeconds wait = Waits.Seconds(0.08f);
        for (int i = 0; i < buttons.Length; i++)
        {
            if (serial != _buttonSerial) yield break;
            buttons[i].transform.DOLocalMoveX(680, 0.12f).SetLink(gameObject);
            yield return wait;
        }
    }
}
