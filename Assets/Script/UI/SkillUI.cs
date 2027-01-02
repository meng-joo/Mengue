using System.Threading;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 전투 화면과 전투 진행. 내 차례(공격·회복·도망) → 적의 차례 → ... 를 async 메서드 한 줄기로 차례대로 돌린다.
/// 피해 계산식은 GameBalance, 능력치와 맹파워·아이템의 효과는 GameManager 에 있다. 아래의 메뉴(스킬·적 정보·도망치기)는 BattleMenu 다.
/// 몸짓은 BattleActor, 이펙트는 BattleFx, 카메라 각도는 BattleCamera, 적의 차례에 타이밍 맞춰 누르기는 ParryUI 가 맡는다.
/// </summary>
public class SkillUI : MonoBehaviour
{
    private Image skillUI;
    private BattleMenu _menu;
    public Animator playerBehave;
    private TextMeshProUGUI _stateText;
    private TextMeshProUGUI _runAwayCost;
    public Enemy _fightingEnemy = null;
    public StoreUI _storeUI;
    public StateUI _stateUI;

    public GameObject[] buttons;

    #region 이번 전투의 상태
    private bool _isPlayerTurn;     // 버튼을 누를 수 있는 때 (SetTurn 으로 바꾼다)
    private bool _bubbleReady;      // 버블버블: 아직 안 터졌다
    private bool _demiGodReady;     // 데미갓: 아직 안 썼다
    private bool _enemyFirst;       // 적이 먼저 때리는 전투 (적의 이속이 더 높다)
    private PlayerBehave.Encounter _start;      // 기습, 들킴, 도전 중 무엇으로 시작했는지
    private bool _skipIntro;        // 전투 시작 소개를 Esc 로 넘겼다
    private bool _ambushBonus;      // 날쌩이: 기습으로 시작했고 아직 첫 공격을 하지 않았다
    private bool _weakenReady;      // 밀치기: 다음 적 공격이 약해진다
    private bool _wallReady;        // 철벽: 다음 적 공격을 막고 반격한다
    private int _frenzyTurns;       // 폭주: 남은 내 차례 수
    private bool _firstHit;         // 이번 전투에서 아직 때리지 않았다 (아이템의 능력)
    private bool _payback;          // 완벽 막기를 했고, 그 뒤로 아직 때리지 않았다 (아이템의 능력)
    private bool _decided;          // 승부가 났다 (이겼거나, 졌거나, 적이 없어졌다). 남은 것은 보여 주는 일뿐이다
    #endregion

    /// <summary>싸우고 있고 아직 승부가 나지 않았는지. 이때 게임을 끄면 도망친 것이 된다.</summary>
    public bool IsFighting
    {
        get { return _fightingEnemy != null && !_decided && _fightingEnemy.Health > 0; }
    }

    /// <summary>버튼을 누를 수 있는 때인지. (<see cref="BattleMenu"/> 가 읽는다)</summary>
    public bool IsPlayerTurn
    {
        get { return _isPlayerTurn && _fightingEnemy != null; }
    }

    /// <summary>폭주가 남은 내 차례 수 (0 이면 폭주가 아니다).</summary>
    public int FrenzyTurns
    {
        get { return _frenzyTurns; }
    }

    #region 전투의 박자 (초)
    // 지루하지 않게 짧게 둔다. 결과를 읽는 동안(Rest)에는 클릭이나 Space 로 바로 넘어갈 수 있다.
    // 막기 고리가 줄어드는 시간은 여기 없다 (그것은 어려움이라서 GameBalance 에 있다)

    /// <summary>적이 튀어나와 때리는 데 걸리는 시간. 패링 고리가 겹치는 순간에 맞춰 닿는다.</summary>
    private const float StrikeTime = 0.09f;
    /// <summary>내려찍은 뒤 충격이 적에게 닿기까지의 시간.</summary>
    private const float SlamTravelTime = 0.08f;
    private const float LetterTime = 0.014f;        // 대사 한 글자
    private const float OpenTime = 0.45f;           // 전투 창이 올라오는 시간
    private const float ComboGap = 0.13f;           // 여러 번 때릴 때의 사이
    private const float MyHitRest = 0.55f;          // 내가 때린 뒤
    private const float MyHealRest = 0.7f;          // 내가 회복한 뒤
    private const float WallRest = 0.6f;            // 철벽 자세를 잡은 뒤
    private const float DrainRest = 0.45f;          // 피를 빤 뒤
    private const float GuardRest = 0.6f;           // 완벽하게 막거나 피하거나 비눗방울이 막은 뒤
    private const float HurtShow = 0.22f;           // 맞은 순간부터 글이 나올 때까지
    private const float HurtRest = 0.55f;           // 맞은 뒤
    private const float EnemyHealRest = 1f;         // 보스가 회복한 뒤
    private const float EnemyIdleRest = 0.75f;      // 적이 졸거나 힘을 모은 뒤
    private const float EnemyGoneRest = 1f;         // 적이 도망치거나 터져서 없어진 뒤
    private const float NextHitRest = 0.15f;        // 두 번 때리는 적의 첫 번째와 두 번째 사이
    private const float DownTime = 0.5f;            // 적이 쓰러지는 시간
    private const float RewardRest = 1f;            // 받은 돈을 보여 주는 시간
    private const float LootRest = 1.6f;            // 아이템도 얻었을 때
    private const float LearnedRest = 2f;           // 새 필살기가 열렸을 때는 조금 더
    private const float SkipFrom = 0.08f;           // Rest 가 시작되고 이만큼은 눌러도 넘어가지 않는다
    #endregion

    // 이펙트의 색 (글자는 모두 흰색이다)
    private static readonly Color _criticalColor = new Color(1f, 0.45f, 0.15f, 1f);
    private static readonly Color _goldColor = new Color(1f, 0.8f, 0.2f, 1f);

    private EnemyTactics _tactics;      // 이 전투에서 적의 특징이 쓰는 상태 (껍질, 독, 훔친 돈 ...)
    private string _hint;               // 처음 만난 적이면 첫 내 차례에 보여 줄 한마디. 아니면 null
    private string _notice = "";        // 내 차례가 열릴 때 보여 줄 말 (독, 아문 상처, 다시 생긴 껍질)

    /// <summary>손이 얼어서 이번 차례에는 회복할 수 없는지.</summary>
    public bool HandsFrozen
    {
        get { return _tactics != null && _fightingEnemy != null && _tactics.Frozen; }
    }

    /// <summary>지금 나에게 걸려 있는 것 (폭주, 독). 없으면 빈 글.</summary>
    public string StatusText
    {
        get
        {
            string text = _frenzyTurns > 0 ? $"폭주 {_frenzyTurns}번 남음" : "";
            if (_tactics == null || _fightingEnemy == null || _tactics.Venom <= 0) return text;
            return (text.Length > 0 ? $"폭주 {_frenzyTurns}번  " : "") + $"독 {_tactics.Venom}번 남음";
        }
    }

    #region 대사 즉시 완성
    private int _typeSerial;        // 문장을 찍기 시작할 때마다 1씩 늘어난다
    private int _typeSkipSerial;    // 이 번호까지의 문장은 클릭으로 끝낸 것
    private char[] _typingChars;    // 지금 찍고 있는(가장 나중에 시작한) 문장. 찍는 중이 아니면 null
    #endregion

    private void Start()
    {
        skillUI = GetComponent<Image>();
        _stateText = transform.Find("StateText/Text").GetComponent<TextMeshProUGUI>();
        UiKit.UseGameFont(_stateText);
        _stateText.fontSize = 27f;

        if (buttons == null || buttons.Length == 0)
        {
            buttons = new GameObject[]
            {
                transform.Find("SkillButton").gameObject,
                transform.Find("EnemyStateButton").gameObject,
                transform.Find("ExitButton").gameObject,
            };
        }

        // 도망칠 때 잃는 돈은 단추 안의 오른쪽에 쓴다
        _runAwayCost = transform.Find("ExitButton/PenaltyText").GetComponent<TextMeshProUGUI>();
        UiKit.UseGameFont(_runAwayCost);
        _runAwayCost.enableAutoSizing = false;
        _runAwayCost.fontSize = 18f;
        _runAwayCost.textWrappingMode = TextWrappingModes.NoWrap;
        _runAwayCost.alignment = TextAlignmentOptions.Right;
        UiKit.Stretch(_runAwayCost.rectTransform);
        _runAwayCost.margin = new Vector4(0f, 0f, 20f, 0f);

        // 2022년에 미끄러져 나오던 스킬 창은 쓰지 않는다. 그 안의 것은 메뉴의 "스킬" 에 있다
        transform.Find("SkillPanel").gameObject.SetActive(false);
        _menu = BattleMenu.Create(transform, this, buttons[0].GetComponent<Button>(), buttons[1].GetComponent<Button>(), buttons[2].GetComponent<Button>());
        SetTurn(false);

        if (_storeUI == null) _storeUI = FindAnyObjectByType<StoreUI>(FindObjectsInactive.Include);
        if (_stateUI == null) _stateUI = FindAnyObjectByType<StateUI>(FindObjectsInactive.Include);
    }

    #region 전투 시작과 끝
    /// <summary>전투 상대를 정한다. (적과 맞닿은 순간) enemyFirst: 적이 먼저 때리면 true.</summary>
    public void SetEnemy(Enemy enemy, bool enemyFirst, PlayerBehave.Encounter start)
    {
        _fightingEnemy = enemy;
        SetTurn(false);
        _enemyFirst = enemyFirst;
        _start = start;
        _skipIntro = false;
        _bubbleReady = GameManager.passive_Bouble;
        _demiGodReady = GameManager.passive_DemiGod;
        _ambushBonus = Characters.Current == GameBalance.CharSwift && start == PlayerBehave.Encounter.Ambush;
        _weakenReady = false;
        _wallReady = false;
        _frenzyTurns = 0;
        _firstHit = true;
        _payback = false;
        _decided = false;

        Boss boss = enemy as Boss;
        if (boss != null) boss.healCount = 0;

        _tactics = new EnemyTactics(enemy);
        _hint = Profile.Meet(enemy.Kind.id) ? enemy.Kind.hint : null;
        _notice = "";
        PlayLog.BeginFight(enemy, start, enemyFirst);
    }

    /// <summary>전투 화면을 올린다. (화면 전환으로 가려진 사이) introTime: 전투 카메라가 둘을 소개하는 시간. 그 뒤에 첫 차례가 시작된다.</summary>
    public void ViewSkillUI(float introTime = 0f)
    {
        BattleSpeed.Apply(true);

        if (EnemyHpBox.Instance != null) EnemyHpBox.Instance.Show(_fightingEnemy, 0.35f);

        UpdateRunAwayCost();
        skillUI.transform.DOLocalMoveY(-354f, OpenTime).SetLink(gameObject);

        BeginBattle(introTime, destroyCancellationToken).Forget();
    }

    /// <summary>전투 시작 소개를 넘기고 바로 첫 차례로. (Esc)</summary>
    public void SkipIntro()
    {
        _skipIntro = true;
    }

    private async UniTaskVoid BeginBattle(float introTime, CancellationToken stop)
    {
        string name = _fightingEnemy.Name;
        string faster = _fightingEnemy.Speed > GameManager.Speed ? "더 빨라서 먼저" : "먼저";
        string rush = $"{Josa.Attach(name, "이", "가")} {faster} 덤벼듭니다! ";
        // 돌아다니지 않는 적은 상자에 숨어 있던 적이다 (꿀꺽이)
        bool hidden = !_fightingEnemy.IsBoss && _fightingEnemy.Kind.weight == 0;
        if (hidden) OtherWriteText($"상자가 아니라 {Josa.Attach(name, "이었", "였")}습니다! " + (_enemyFirst ? rush : "하지만 당신이 더 빠릅니다! "));
        else if (_start == PlayerBehave.Encounter.Caught) OtherWriteText($"{name}에게 들켰습니다! " + (_enemyFirst ? rush : "하지만 당신이 더 빠릅니다! "));
        else if (_start == PlayerBehave.Encounter.Challenge) OtherWriteText($"당신은 {name}에게 도전했습니다! " + (_enemyFirst ? rush : ""));
        else OtherWriteText($"당신은 {Josa.Attach(name, "을", "를")} 기습했습니다! ");

        float left = introTime;
        while (left > 0f && !_skipIntro)
        {
            left -= Time.deltaTime;
            await Waits.Frame(stop);
        }

        PlayerBehave.instance.OnBattleIntroDone();
        if (_fightingEnemy == null) return;

        if (_enemyFirst)
        {
            await Waits.Seconds(0.15f, stop);
            await EnemyTurn(stop);
        }
        else
        {
            BeginPlayerTurn();
            if (_hint != null) Ask();
        }
    }

    // 내 차례의 첫 대사: 처음 만난 적이면 어떤 적인지, 아니면 방금 일어난 일(독 ...)이나 무엇을 할지
    private void Ask()
    {
        string text = _notice.Length > 0 ? _notice : "무엇을 하시겠습니까? ";
        if (_hint != null) text = $"{_fightingEnemy.Name}: {_hint}";
        _notice = "";
        _hint = null;
        OtherWriteText(text);
    }

    // 내 차례를 열고 닫는다. 메뉴는 내 차례에만 밝아지고 마우스를 받는다
    // (내가 먼저인 전투에서도, 소개가 끝나고 내 차례가 열릴 때 밝아진다)
    private void SetTurn(bool mine)
    {
        _isPlayerTurn = mine;
        _menu.SetTurn(mine);
    }

    // 내 차례를 연다. 기다리는 동안 카메라가 여러 각도를 천천히 오간다
    private void BeginPlayerTurn()
    {
        UpdateRunAwayCost();
        _stateUI.UpdateStateText();
        SetTurn(true);
        PlayLog.Turn();
        SoundClips.Play(Sfx.Turn);
        PlayerBehave.instance._battleCamera.SetIdle(true);
    }

    public void HideSkillUI()
    {
        skillUI.transform.DOKill();
        skillUI.transform.DOLocalMoveY(-800f, 0.3f).SetEase(Ease.InQuad).SetLink(gameObject);
    }

    /// <summary>
    /// 결과를 읽을 시간을 준다. 기다리는 동안 클릭하거나 Space 를 누르면 바로 다음으로 넘어간다
    /// (글이 아직 다 안 나왔으면 그 클릭은 글을 끝까지 보여 주는 데 쓰인다)
    /// </summary>
    private async UniTask Rest(float seconds, CancellationToken stop)
    {
        float time = 0f;
        while (time < seconds)
        {
            await Waits.Frame(stop);
            time += Time.deltaTime;
            if (time < SkipFrom || _typingChars != null || PauseMenu.IsOpen) continue;
            if (Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.Space)) return;
        }
    }

    private void UpdateRunAwayCost()
    {
        _runAwayCost.text = $"-${GameManager.RunAwayCost:N0}";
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
        _menu.Show(BattleMenu.Page.Skills);
    }

    public void BackButton()
    {
        _menu.Show(BattleMenu.Page.Skills);
    }

    public void EnemyStateButton()
    {
        _menu.Show(BattleMenu.Page.Enemy);
    }

    public void AttackButton()
    {
        if (!CanAct(GameBalance.SkillAttack)) return;

        BeginAction(GameBalance.SkillAttack);
        PlayerAttack(BasicAttack, destroyCancellationToken).Forget();
    }

    public void HealButton()
    {
        if (!CanAct(GameBalance.SkillHeal)) return;
        if (_tactics.Frozen)
        {
            OtherWriteText("손이 얼어서 이번 차례에는 회복할 수 없습니다. ");
            SoundClips.Play(Sfx.Denied);
            return;
        }

        BeginAction(GameBalance.SkillHeal);
        PlayerHeal(destroyCancellationToken).Forget();
    }

    public void RunAwayButton()
    {
        if (_fightingEnemy == null) return;

        if (!_isPlayerTurn)
        {
            OtherWriteText("아직 적의 차례입니다. ");
            return;
        }

        SetTurn(false);

        int cost = GameManager.RunAwayCost;
        GameManager.AddMoney(-cost);
        OtherWriteText(cost > 0 ? $"도망가~~! (-${cost:N0}) " : "도망가~~! ");
        _stateUI.UpdateStateText();
        PlayLog.EndFight(PlayLog.Fled);

        // 적의 반대쪽으로 튀어 나간다
        PlayerBehave runner = PlayerBehave.instance;
        runner._battleCamera.SetIdle(false);
        runner._battleCamera.Blend(BattleCamera.Shot.High, 0.3f, Ease.OutCubic);
        Vector3 away = runner.Actor.BasePosition - _fightingEnemy.Actor.BasePosition;
        runner.Actor.Flee(away, 5f, 0.4f);
        BattleFx.Jump(runner.Actor.BasePosition + Vector3.down * 0.45f);
        SoundClips.Play(Sfx.Flee);

        LeaveBattle();
    }

    private bool CanAct(int skill)
    {
        if (_fightingEnemy == null) return false;

        if (!_isPlayerTurn)
        {
            OtherWriteText("아직 적의 차례입니다. ");
            return false;
        }
        if (GameManager.Run.skillCount[skill] <= 0)
        {
            OtherWriteText("스킬을 다 썼습니다. ");
            SoundClips.Play(Sfx.Denied);
            return false;
        }
        return true;
    }

    private void BeginAction(int skill)
    {
        GameManager.Run.skillCount[skill]--;
        BeginTurn();
    }

    // 내 차례의 행동을 시작한다: 메뉴를 닫는다
    private void BeginTurn()
    {
        SetTurn(false);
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

    /// <summary>전용 커맨드 버튼 (<see cref="BattleMenu"/>). slot 0: 첫째, 1: 둘째. 콤보를 쓰고, 스킬 수는 줄지 않는다.</summary>
    public void UseCommand(int slot)
    {
        if (_fightingEnemy == null) return;

        if (!_isPlayerTurn)
        {
            OtherWriteText("아직 적의 차례입니다. ");
            return;
        }

        RunData run = GameManager.Run;
        int who = Characters.Current;
        string name = Characters.CommandName(who, slot);

        if (!Characters.CommandOpen(who, slot))
        {
            int need = GameBalance.CommandKills(slot);
            OtherWriteText($"아직 쓸 수 없습니다. {Josa.Attach(Characters.Name(who), "으로", "로")} 적을 {need}마리 잡으면 열립니다. ({Profile.Kills(who)}/{need}) ");
            SoundClips.Play(Sfx.Denied);
            return;
        }

        int cost = GameBalance.CommandCost(who, slot);
        if (Combo.Count < cost)
        {
            OtherWriteText($"콤보가 모자랍니다. {name}: 콤보 {cost} 필요 (지금 {Combo.Count}) ");
            SoundClips.Play(Sfx.Denied);
            return;
        }

        // 부자맨의 커맨드는 돈도 쓴다
        int price = GameManager.CommandPrice(slot);
        if (run.money < price)
        {
            OtherWriteText($"돈이 모자랍니다. {name}: ${price} 필요 ");
            SoundClips.Play(Sfx.Denied);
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
                PlayerWall(destroyCancellationToken).Forget();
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
                    SoundClips.Play(Sfx.Nothing);
                }
                break;
            case 10:    // 파괴하는 자: 분노 (체력을 쓴다. 이걸로 죽지는 않는다)
            {
                int before = run.health;
                run.health = Mathf.Max(1, run.health - Mathf.RoundToInt(GameManager.MaxHealth * GameBalance.RageHealthCost));
                plan.note = $"(체력 -{before - run.health}) ";
                plan.multiplier = GameBalance.RageMultiplier;
                SoundClips.Play(Sfx.Power);
                plan.heavy = true;
                _stateUI.UpdateStateText();
                break;
            }
            case 11:    // 파괴하는 자: 폭주 (이번 공격부터 내 차례 몇 번 동안)
                _frenzyTurns = GameBalance.FrenzyTurns;
                SoundClips.Play(Sfx.Power);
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

        PlayerAttack(plan, destroyCancellationToken).Forget();
    }

    // 낀 아이템의 능력이 이번 공격에 곱하는 것. 능력끼리는 더하고, 콤보·필살기·폭주에는 곱한다
    private float GearScale(Enemy enemy, bool command)
    {
        float bonus = 0f;
        int health = GameManager.Run.health;
        if (enemy.IsBoss) bonus += GameManager.GearBonus(GearPower.BossHit);
        if (command) bonus += GameManager.GearBonus(GearPower.CommandHit);
        if (_firstHit) bonus += GameManager.GearBonus(GearPower.FirstHit);
        if (_firstHit && _start == PlayerBehave.Encounter.Ambush) bonus += GameManager.GearBonus(GearPower.Ambush);
        if (_payback) bonus += GameManager.GearBonus(GearPower.Payback);
        if (health * 2 < GameManager.MaxHealth) bonus += GameManager.GearBonus(GearPower.LowHealth);
        if (health >= GameManager.MaxHealth) bonus += GameManager.GearBonus(GearPower.FullHealth);
        return 1f + bonus;
    }

    private async UniTaskVoid PlayerAttack(AttackPlan plan, CancellationToken stop)
    {
        Enemy enemy = _fightingEnemy;
        PlayerBehave player = PlayerBehave.instance;
        RunData run = GameManager.Run;
        BattleCamera cam = player._battleCamera;
        BattleActor me = player.Actor;
        BattleActor foe = enemy.Actor;
        float size = enemy.IsBoss ? 2f : 1f;
        Color mine = PlayerBehave.ThemeColor;

        // 피해 계산: 기본 피해 → 강강약약 → 치명타 → 커맨드·콤보·폭주·기습·아이템의 배율 → 한 대마다 ±10% → 미다스
        int damage = GameBalance.PlayerHit(GameManager.AttackNow, plan.ignoreDefence ? 0 : GameManager.PiercedDefence(enemy));
        bool giantSlayer = GameManager.passive_David && GameManager.MaxHealth < enemy.MaxHealth;
        if (giantSlayer) damage = Mathf.RoundToInt(damage * GameBalance.GiantSlayerMultiplier);

        bool critical = Random.value < GameManager.CriticalChance;
        if (critical) damage = Mathf.RoundToInt(damage * GameBalance.CriticalMultiplier);

        bool ambush = _ambushBonus;     // 날쌩이: 기습으로 시작한 전투의 첫 공격
        _ambushBonus = false;

        _tactics.OnPlayerAct(false, plan.command);
        bool hopped = _tactics.Hops(plan.command, _firstHit);       // 폴짝이가 피하는지

        float scale = plan.multiplier * Combo.Scale * GearScale(enemy, plan.command);
        if (_frenzyTurns > 0) scale *= 1f + GameBalance.FrenzyBonus;
        if (ambush) scale *= GameBalance.SwiftAmbushMultiplier;
        _firstHit = false;
        _payback = false;
        float power = damage * scale;

        bool big = critical || plan.heavy;

        // 제자리에서 움츠렸다가 뛰어올라 내려찍는다
        OtherWriteText(plan.command ? $"{plan.shout}! {plan.note}" : "당신의 공격! ");
        cam.Cut(BattleCamera.Shot.PlayerFocus);
        cam.PushIn(0.1f, 0.5f);
        cam.Follow(me);

        Vector3 feet = me.BasePosition + Vector3.down * 0.45f;
        BattleFx.Jump(feet);
        SoundClips.Play(Sfx.Jump, 1f, big ? 0.85f : 1f);

        // 이름은 몸의 옆에 띄운다 (위에 띄우면 뛰어오르는 몸이 가린다)
        Vector3 shoutAt = me.BasePosition + Vector3.up + cam.ViewRight * 1.5f;
        if (plan.command)
        {
            BattleFx.Command(me.BasePosition, mine);
            FloatingText.Spawn(shoutAt, plan.shout + "!", 6f, 0.35f, 0.9f);
        }
        else if (ambush)
        {
            FloatingText.Spawn(shoutAt, $"기습 x{GameBalance.SwiftAmbushMultiplier:0.#}!", 5.5f, 0.35f, 0.9f);
        }

        bool landed = false;
        me.JumpSlam(big ? 1.9f : 1.4f, () => landed = true);
        while (!landed) await Waits.Frame(stop);

        // 내려찍은 충격이 바닥을 타고 적에게 간다
        cam.Follow(null);
        cam.Cut(BattleCamera.Shot.Wide);
        cam.Shake(0.14f, 0.2f);
        BattleFx.Slam(feet, foe.BasePosition, critical ? _criticalColor : (plan.command ? mine : _goldColor), SlamTravelTime);
        SoundClips.Play(Sfx.Slam);
        await Waits.Seconds(SlamTravelTime, stop);

        Vector3 hitPoint = foe.BasePosition;
        Vector3 push = foe.BasePosition - me.BasePosition;
        int dealt = 0;          // 깎은 체력 (미다스 제외)
        int midasDealt = 0;
        bool cracked = false;   // 적의 껍질이 막고 깨졌다

        if (hopped)
        {
            // 폴짝 피했다: 피해도 콤보도 없다
            Vector3 aside = Vector3.Cross(Vector3.up, push.normalized);
            foe.Sidestep(aside, 1f);
            BattleFx.Dodge(foe.BasePosition, aside);
            SoundClips.Play(Sfx.Dodge);
            FloatingText.Spawn(hitPoint + Vector3.up * 0.9f, "폴짝!", 5f, 0.6f, 1f);
            OtherWriteText($"{Josa.Attach(enemy.Name, "은", "는")} 폴짝 뛰어 피했습니다! ");
            await Rest(MyHitRest, stop);
            await EnemyTurn(stop);
            return;
        }

        for (int hit = 0; hit < plan.hits; hit++)
        {
            if (hit > 0)
            {
                // 이어 치기: 짧게 튀어 나가 한 번 더
                await Waits.Seconds(ComboGap, stop);
                me.Strike(push, push.magnitude * 0.5f, 0.06f, 0.1f);
                SoundClips.Play(Sfx.Jump, 0.8f, 1.2f + hit * 0.15f);
                await Waits.Seconds(0.06f, stop);
            }

            damage = GameBalance.Vary(power);
            if (_tactics.BreakShell(ref damage, plan.ignoreDefence))
            {
                cracked = true;
                BattleFx.ShellBreak(hitPoint, me.BasePosition, size);
                SoundClips.Play(Sfx.Guard);
                FloatingText.Spawn(hitPoint + Vector3.up * (1.25f * size), "껍질이 깨졌다!", 4.5f, 0.5f, 1f);
            }
            int midas = GameManager.passive_Midas ? Mathf.RoundToInt(damage * GameBalance.MidasRatio(run.money)) : 0;
            enemy.Health -= damage + midas;
            dealt += damage;
            midasDealt += midas;
            SoundClips.Play(Sfx.Hit, 1f, 1f + hit * 0.12f);
            if ((critical && hit == 0) || plan.heavy) SoundClips.Play(Sfx.Critical);
            if (midas > 0) SoundClips.Play(Sfx.CoinAppear);

            if (critical && hit == 0)
            {
                BattleFx.Critical(hitPoint, me.BasePosition, size);
                cam.Shake(0.5f, 0.45f);
                cam.Punch(9f, 0.4f);
                BattleSpeed.HitStop(0.14f);
                if (!cracked) FloatingText.Spawn(hitPoint + Vector3.up * (1.25f * size), "치명타!", 5f, 0.5f, 1f);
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
            FloatingText.Spawn(numberAt, damage.ToString(), big ? 7f : 5.5f, 0.7f, 1f);

            if (midas > 0)
            {
                BattleFx.Midas(hitPoint, size);
                FloatingText.Spawn(hitPoint + Vector3.up * (0.3f * size) + cam.ViewRight * 0.5f, "+" + midas, 4f, 0.6f, 1.1f);
            }
        }

        if (!plan.command) Combo.Add();     // 기본 공격만 콤보가 쌓인다

        // 아이템의 흡혈은 조금씩이라 멈추지 않고 바로 찬다
        float sip = GameManager.GearBonus(GearPower.LifeSteal);
        int sipped = sip > 0f && run.health < GameManager.MaxHealth ? GameManager.HealAbout((dealt + midasDealt) * sip) : 0;
        if (sipped > 0)
        {
            BattleFx.LifeStealArrive(me.BasePosition);
            FloatingText.Spawn(me.BasePosition + Vector3.up * 0.8f, "+" + sipped, 4f, 0.6f, 0.9f);
            _stateUI.UpdateStateText();
        }

        // 따끔이: 때린 만큼 나도 찔린다 (이걸로 죽지는 않는다)
        int pricked = 0;
        if (_tactics.Has(EnemyTrait.Thorns) && enemy.Health > 0)
        {
            int before = run.health;
            run.health = Mathf.Max(1, run.health - GameBalance.Vary((dealt + midasDealt) * GameBalance.ThornRatio));
            pricked = before - run.health;
            if (pricked > 0)
            {
                BattleFx.Pricked(me.BasePosition, enemy.BodyColor);
                SoundClips.Play(Sfx.Thorns);
                me.Flash(new Color(1f, 0.2f, 0.2f, 1f), 0.18f);
                FloatingText.Spawn(me.BasePosition + Vector3.up * 0.8f, "-" + pricked, 4.5f, 0.6f, 0.9f);
                _stateUI.UpdateStateText();
            }
        }

        string name = enemy.Name;
        string bonus = midasDealt > 0 ? $"(+{midasDealt})" : "";
        string head = cracked && !plan.ignoreDefence ? "껍질이 거의 다 막았습니다! " : (critical ? "치명적인 공격!!! " : (plan.hits > 1 ? $"{plan.hits}번 때렸다! " : ""));
        string tail = pricked > 0 ? $"가시에 찔려 당신의 피도 {pricked}만큼 깎였습니다. " : "";
        OtherWriteText($"{head}당신은 {name}의 피를 {dealt}{bonus} 만큼 깎았습니다. {tail}");

        await Rest(enemy.Health <= 0 && plan.healRatio <= 0f ? 0.3f : MyHitRest, stop);

        // 피해흡혈(맹파워)과 암흑 박치기: 준 피해의 일부를 회복한다
        float healRatio = plan.healRatio + (GameManager.passive_Boold ? GameBalance.LifeStealRatio : 0f);
        if (healRatio > 0f)
        {
            int healed = GameManager.HealAbout((dealt + midasDealt) * healRatio);

            if (healed > 0)
            {
                // 적에게서 붉은 빛이 빨려 온다
                BattleFx.LifeSteal(foe.BasePosition, me.BasePosition, 0.22f);
                await Waits.Seconds(0.22f, stop);

                BattleFx.LifeStealArrive(me.BasePosition);
                SoundClips.Play(Sfx.Heal, 0.7f, 1.2f);
                me.Pop(0.2f);
                FloatingText.Spawn(me.BasePosition + Vector3.up * 0.8f, "+" + healed, 4.5f, 0.6f, 0.9f);
                OtherWriteText($"당신은 +{healed}만큼 피를 빨았습니다. ");
                _stateUI.UpdateStateText();
                await Rest(DrainRest, stop);
            }
        }

        if (enemy.Health <= 0)
        {
            await EnemyDead(stop);
            return;
        }

        await EnemyTurn(stop);
    }

    // 철벽: 때리지 않고 자세를 잡는다. 다음 적 공격을 받아 내고 저절로 반격한다
    private async UniTaskVoid PlayerWall(CancellationToken stop)
    {
        PlayerBehave player = PlayerBehave.instance;
        BattleCamera cam = player._battleCamera;
        BattleActor me = player.Actor;

        _wallReady = true;
        _tactics.OnPlayerAct(false, true);

        cam.Cut(BattleCamera.Shot.PlayerFocus);
        cam.PushIn(0.1f, 0.5f);
        BattleFx.Wall(me.BasePosition);
        me.Pop(0.3f);
        SoundClips.Play(Sfx.Wall);
        FloatingText.Spawn(me.BasePosition + Vector3.up * 0.8f + cam.ViewRight * 1.3f, "철벽!", 6f, 0.3f, 1f);
        OtherWriteText("철벽! 단단히 버티고 섭니다. ");

        await Rest(WallRest, stop);
        await EnemyTurn(stop);
    }

    private async UniTaskVoid PlayerHeal(CancellationToken stop)
    {
        PlayerBehave player = PlayerBehave.instance;
        BattleCamera cam = player._battleCamera;

        cam.Cut(BattleCamera.Shot.PlayerFocus);
        cam.PushIn(0.1f, 0.5f);
        player.PlayHeal();
        SoundClips.Play(Sfx.Heal);

        _tactics.OnPlayerAct(true, false);
        int healed = GameManager.HealByRatio(GameBalance.HealSkillRatio);
        OtherWriteText($"체력을 {healed}회복 하였습니다. ");
        FloatingText.Spawn(player.Actor.BasePosition + Vector3.up * 0.6f + cam.ViewRight * 1.3f, "+" + healed, 6.5f, 0.35f, 1.1f);
        _stateUI.UpdateStateText();

        await Rest(MyHealRest, stop);
        await EnemyTurn(stop);
    }

    private async UniTask EnemyDead(CancellationToken stop)
    {
        Enemy enemy = _fightingEnemy;
        RunData run = GameManager.Run;
        PlayerBehave player = PlayerBehave.instance;
        BattleCamera cam = player._battleCamera;
        float size = enemy.IsBoss ? 2f : 1f;
        _decided = true;

        // 돌면서 쓰러져 사라진다
        cam.Cut(BattleCamera.Shot.EnemyFocus);
        cam.Shake(0.3f, 0.4f);
        enemy.Actor.Defeat(DownTime);
        BattleFx.Defeat(enemy.Actor.BasePosition, enemy.BodyColor, size);
        SoundClips.Play(Sfx.EnemyDown, 1f, enemy.IsBoss ? 0.85f : 1f);
        if (enemy.IsBoss) SoundClips.Play(Sfx.BossDown);

        await Waits.Seconds(enemy.IsBoss ? DownTime * 1.8f : DownTime, stop);

        int reward = GameManager.RewardOf(enemy);

        // 숙련: 이 캐릭터로 잡은 수가 차면 전용 커맨드가 열린다
        int who = Characters.Current;
        int killsBefore = Profile.Kills(who);
        Profile.AddKill(who);
        Profile.ReportFoe(enemy.Kind.id);
        string learned = "";
        for (int slot = 0; slot < GameBalance.CommandCount; slot++)
        {
            if (killsBefore + 1 != GameBalance.CommandKills(slot)) continue;
            learned = $"새 필살기 '{Characters.CommandName(who, slot)}'! ";
        }

        // 아이템: 일반 적은 가끔, 보스는 늘 하나를 떨어뜨린다
        int loot = Gear.RollDrop(enemy.Level, enemy.IsBoss, enemy.Kind.Has(EnemyTrait.Loot));
        string found = "";
        if (loot != 0)
        {
            Gear.Taken taken = Gear.Take(run, loot);
            string what = Josa.Attach(Gear.Name(loot), "을", "를");
            if (taken.worn) found = $"{what} 주워서 바로 꼈습니다! ";
            else if (taken.sold == 0) found = $"{what} 주웠습니다! ";
            else if (taken.sold == loot) found = $"{what} 주웠지만 가방이 가득 차서 ${taken.money}에 팔았습니다. ";
            else found = $"{what} 주웠습니다! 가방이 가득 차서 {Josa.Attach(Gear.Name(taken.sold), "을", "를")} ${taken.money}에 팔았습니다. ";
            player.PassiveApply();
        }

        // 슬쩍이가 훔쳐 간 돈은 돌려받는다
        string back = _tactics.Stolen > 0 ? $"훔쳐 간 {_tactics.Stolen}원도 돌려받았습니다. " : "";
        OtherWriteText($"당신은 {Josa.Attach(enemy.Name, "을", "를")} 죽이고 {reward}원을 얻었습니다! {back}{learned}{found}");
        GameManager.AddMoney(reward + _tactics.Stolen);

        // 적을 잡으면 회복하는 아이템
        float snack = GameManager.GearBonus(GearPower.KillHeal);
        int healed = snack > 0f && run.health < GameManager.MaxHealth ? GameManager.HealByRatio(snack) : 0;
        if (enemy.IsBoss) run.bossKills++;
        else run.kills++;
        Quests.Report(enemy.IsBoss ? GameBalance.QuestBoss : GameBalance.QuestKill);
        if (enemy.IsBoss) Profile.ReportBossKill(player._setting.Danger);      // 오르기 전의 위험도로 본다
        PlayLog.EndFight(PlayLog.Won);
        player._setting.AddDanger(enemy.IsBoss);     // 잡을수록 동굴이 위험해진다
        _stateUI.UpdateStateText();

        cam.Blend(BattleCamera.Shot.PlayerFocus, 0.3f, Ease.OutCubic);
        BattleFx.Reward(player.Actor.BasePosition);
        player.Actor.HopTwice(0.4f);
        SoundClips.Play(enemy.IsBoss ? Sfx.Jackpot : Sfx.Victory);
        // 가까운 화면에서는 머리 위가 적의 체력 상자에 가린다. 돈은 왼쪽의 금화 아이콘 밑에, 새 커맨드는 오른쪽 위에 띄운다
        // (오른쪽 가운데는 위험도 안내가 나오는 자리)
        Vector3 body = player.Actor.BasePosition;
        FloatingText.Spawn(body - cam.ViewRight * 1.1f, "+$" + reward, 5.5f, 0.15f, 1.5f);
        if (healed > 0) FloatingText.Spawn(body + Vector3.up * 0.8f, "+" + healed, 4.5f, 0.5f, 1f);
        if (loot != 0)
        {
            // 주운 것의 그림과 이름은 돈의 반대쪽에
            Vector3 drop = body + cam.ViewRight * 1.35f;
            Fx.Icon(GearArt.Icon(Gear.Info(loot).shape), Gear.Tint(loot), drop + Vector3.up * 0.45f, 1.6f, 1.5f);
            FloatingText.Spawn(drop, Gear.Name(loot), 3.6f, 0.15f, 1.6f);
            SoundClips.Play(Sfx.ItemReveal, 0.8f);
        }
        if (learned.Length > 0)
        {
            Vector3 news = body + cam.ViewRight * 1.72f + Vector3.up * 0.9f;
            Fx.Icon(PixelArt.Up, news - cam.ViewRight * 0.6f, 1.1f, 1.6f);
            SoundClips.Play(Sfx.Unlock);
            FloatingText.Spawn(news, "새 필살기!", 5f, 0.2f, 1.9f);
        }

        await Rest(learned.Length > 0 ? LearnedRest : (loot != 0 ? LootRest : RewardRest), stop);

        if (GameManager.ReachedGoal)
        {
            PlayerBehave.instance.PlayerWin();
            return;
        }

        LeaveBattle();
    }
    #endregion

    #region 적의 차례
    private async UniTask EnemyTurn(CancellationToken stop)
    {
        Enemy enemy = _fightingEnemy;
        RunData run = GameManager.Run;
        BattleCamera cam = PlayerBehave.instance._battleCamera;
        string who = Josa.Attach(enemy.Name, "은", "는");

        cam.SetIdle(false);

        EnemyTactics.Move move = _tactics.Next();
        switch (move)
        {
            case EnemyTactics.Move.Heal:        // 보스: 위기에 몰리면 회복한다
            {
                int healed = ((Boss)enemy).HealSelf();
                await EnemyHeal(enemy, healed, $"{who} 위기를 느껴 피를 {healed}회복하였습니다! ", stop);
                break;
            }
            case EnemyTactics.Move.CopyHeal:    // 따라쟁이: 내가 회복하면 따라서 회복한다
            {
                int healed = enemy.Recover(GameBalance.CopyHealRatio);
                await EnemyHeal(enemy, healed, $"{who} 당신을 따라서 피를 {healed}회복하였습니다! ", stop);
                break;
            }
            case EnemyTactics.Move.Sleep:
                await EnemyWait(enemy, PixelArt.Sleep, Sfx.Nothing, $"{who} 쿨쿨 자고 있습니다. ", stop);
                break;
            case EnemyTactics.Move.Charge:
                await EnemyWait(enemy, PixelArt.Zap, Sfx.Power, $"{who} 힘을 잔뜩 모았습니다! 다음 공격을 조심하세요! ", stop);
                break;
            case EnemyTactics.Move.Fuse:
                await EnemyWait(enemy, PixelArt.Flame, Sfx.Windup, _tactics.Fuse > 1 ? $"{who} 부글부글 부풀어 오릅니다! " : $"{who} 곧 터질 것 같습니다!! ", stop);
                break;
            case EnemyTactics.Move.Flee:
                await EnemyFlee(enemy, stop);
                return;
            default:
                for (int hit = 0; hit < _tactics.Hits; hit++)
                {
                    await EnemyAttack(enemy, hit, stop);
                    if (_fightingEnemy == null || enemy.Health <= 0 || run.health <= 0) return;   // 전투가 끝났다
                }
                break;
        }

        if (move == EnemyTactics.Move.Explode)
        {
            // 터진 적은 잡은 것이 아니라서 아무것도 주지 않는다
            _decided = true;
            PlayLog.EndFight(PlayLog.Burst);
            OtherWriteText($"{who} 터져서 사라졌습니다. 아무것도 남지 않았습니다. ");
            await Rest(EnemyGoneRest, stop);
            LeaveBattle();
            return;
        }

        cam.Blend(BattleCamera.Shot.Wide, 0.3f);
        EndEnemyTurn(enemy);

        // 다시 내 차례
        if (_frenzyTurns > 0) _frenzyTurns--;
        BeginPlayerTurn();
        Ask();
    }

    // 적이 공격 대신 회복한다
    private async UniTask EnemyHeal(Enemy enemy, int healed, string text, CancellationToken stop)
    {
        BattleCamera cam = PlayerBehave.instance._battleCamera;
        BattleActor foe = enemy.Actor;
        OtherWriteText(text);

        cam.Cut(BattleCamera.Shot.EnemyFocus);
        cam.PushIn(0.12f, 0.9f);
        cam.Shake(0.06f, 0.8f);
        foe.Pop(0.25f);
        BattleFx.BossHeal(foe.BasePosition, enemy.IsBoss ? 2f : 1f);
        SoundClips.Play(Sfx.Heal, 1f, 0.7f);
        FloatingText.Spawn(foe.BasePosition + Vector3.up * (enemy.IsBoss ? 1.6f : 0.9f), "+" + healed, 6f, 0.8f, 1.2f);

        await Rest(EnemyHealRest, stop);
    }

    // 때리지 않고 보내는 적의 차례 (졸기, 힘 모으기, 심지)
    private async UniTask EnemyWait(Enemy enemy, Sprite icon, Sfx sound, string text, CancellationToken stop)
    {
        BattleCamera cam = PlayerBehave.instance._battleCamera;
        BattleActor foe = enemy.Actor;
        OtherWriteText(text);

        cam.Cut(BattleCamera.Shot.EnemyFocus);
        cam.PushIn(0.1f, 0.6f);
        foe.Pop(0.25f);
        BattleFx.Sign(foe.BasePosition, icon, enemy.IsBoss ? 2f : 1f, false, 1f);
        if (_tactics.Charged) BattleFx.Charge(foe.BasePosition, enemy.BodyColor, 1f);
        SoundClips.Play(sound);

        await Rest(EnemyIdleRest, stop);
    }

    // 겁쟁이가 달아난다. 잡은 것이 아니라서 아무것도 주지 않는다
    private async UniTask EnemyFlee(Enemy enemy, CancellationToken stop)
    {
        PlayerBehave player = PlayerBehave.instance;
        BattleActor foe = enemy.Actor;
        _decided = true;
        PlayLog.EndFight(PlayLog.Escaped);

        player._battleCamera.Blend(BattleCamera.Shot.High, 0.3f, Ease.OutCubic);
        BattleFx.Jump(foe.BasePosition + Vector3.down * 0.45f);
        foe.Flee(foe.BasePosition - player.Actor.BasePosition, 5f, 0.45f);
        SoundClips.Play(Sfx.Flee);
        OtherWriteText($"{Josa.Attach(enemy.Name, "은", "는")} 돈을 안고 달아났습니다! ");

        await Rest(EnemyGoneRest, stop);
        LeaveBattle();
    }

    // 적의 차례가 끝날 때의 일: 상처가 아물고, 깨진 껍질이 다시 생기고, 내 몸의 독이 돈다.
    // 기다리지 않고 숫자만 띄운다. 글은 내 차례의 첫 대사로 나온다 (Ask)
    private void EndEnemyTurn(Enemy enemy)
    {
        BattleActor me = PlayerBehave.instance.Actor;
        BattleActor foe = enemy.Actor;
        float size = enemy.IsBoss ? 2f : 1f;

        if (_tactics.Has(EnemyTrait.Regen) && enemy.Health < enemy.MaxHealth)
        {
            int healed = enemy.Recover(GameBalance.RegenRatio);
            BattleFx.Sign(foe.BasePosition, PixelArt.Plus, size, false);
            FloatingText.Spawn(foe.BasePosition + Vector3.up * (0.8f * size), "+" + healed, 4.5f, 0.6f, 1f);
            _notice += $"{enemy.Name}의 상처가 조금 아물었습니다. ";
        }

        if (_tactics.RegrowShell())
        {
            BattleFx.Sign(foe.BasePosition, PixelArt.Shield, size, false, 1.1f);
            foe.Pop(0.25f);
            SoundClips.Play(Sfx.Wall, 0.8f);
            _notice += $"{enemy.Name}의 껍질이 다시 생겼습니다! ";
        }

        if (_tactics.VenomTick())
        {
            RunData run = GameManager.Run;
            int before = run.health;
            run.health = Mathf.Max(1, run.health - GameBalance.Vary(GameManager.MaxHealth * GameBalance.VenomRatio));
            int lost = before - run.health;
            if (lost > 0)
            {
                BattleFx.Venom(me.BasePosition);
                SoundClips.Play(Sfx.Poison, 0.8f);
                FloatingText.Spawn(me.BasePosition + Vector3.up * 0.9f, "-" + lost, 4.5f, 0.6f, 1f);
                _notice += $"독 때문에 피가 {lost}만큼 줄었습니다. ";
            }
        }
    }

    // 그대로 맞았을 때 적의 특징이 하는 일. 대사 뒤에 붙일 말을 돌려준다
    private string Afflict(Enemy enemy, int damage)
    {
        RunData run = GameManager.Run;
        Vector3 body = PlayerBehave.instance.Actor.BasePosition;
        Vector3 under = body - PlayerBehave.instance._battleCamera.ViewRight * 1.1f;
        string text = "";

        if (_tactics.Has(EnemyTrait.Thief) && run.money > 0)
        {
            int stolen = Mathf.Clamp(Mathf.RoundToInt(enemy.Money * GameBalance.ThiefScale), 1, run.money);
            GameManager.AddMoney(-stolen);
            _tactics.Stolen += stolen;
            BattleFx.Sign(body, PixelArt.Coin, 1f, true);
            FloatingText.Spawn(under, "-$" + stolen, 4.5f, 0.3f, 1.1f);
            SoundClips.Play(Sfx.Coin);
            text += $"돈도 {stolen}원 훔쳐 갔습니다! ";
        }
        if (_tactics.Has(EnemyTrait.Drain) && enemy.Health < enemy.MaxHealth)
        {
            int healed = enemy.RecoverAbout(damage * GameBalance.DrainRatio);
            FloatingText.Spawn(enemy.Actor.BasePosition + Vector3.up * 0.9f, "+" + healed, 4.5f, 0.6f, 1f);
            SoundClips.Play(Sfx.Heal, 0.7f, 0.8f);
            text += $"{enemy.Name}의 피는 {healed}만큼 찼습니다. ";
        }
        if (_tactics.Has(EnemyTrait.Venom))
        {
            _tactics.Poison();
            SoundClips.Play(Sfx.Poison);
            text += "독에 걸렸습니다! ";
        }
        if (_tactics.Has(EnemyTrait.Freeze))
        {
            _tactics.Frozen = true;
            text += "손이 얼어서 회복할 수 없습니다! ";
        }
        if (_tactics.Has(EnemyTrait.Eat) && run.skillCount[GameBalance.SkillAttack] > 1)       // 마지막 하나는 남긴다
        {
            run.skillCount[GameBalance.SkillAttack]--;
            BattleFx.Sign(body, UiArt.Instance.attack, 1f, true);
            FloatingText.Spawn(under, "공격 -1", 4.5f, 0.3f, 1.1f);
            text += "공격 스킬 하나를 먹어 버렸습니다! ";
        }
        return text;
    }

    // 적의 공격 한 번: 준비 → (패링 타이밍) → 타격 → 결과. hit: 두 번 때리는 적의 몇 번째인지 (0부터)
    private async UniTask EnemyAttack(Enemy enemy, int hit, CancellationToken stop)
    {
        PlayerBehave player = PlayerBehave.instance;
        RunData run = GameManager.Run;
        BattleCamera cam = player._battleCamera;
        BattleActor me = player.Actor;
        BattleActor foe = enemy.Actor;
        string name = enemy.Name;
        bool isBoss = enemy.IsBoss;
        float size = isBoss ? 2f : 1f;
        bool more = hit + 1 < _tactics.Hits;            // 이어서 한 번 더 때린다
        bool blast = _tactics.Has(EnemyTrait.Bomb);     // 몸이 통째로 터진다

        Vector3 toPlayer = me.BasePosition - foe.BasePosition;
        toPlayer.y = 0f;
        float distance = toPlayer.magnitude;
        Vector3 side = Vector3.Cross(Vector3.up, toPlayer.normalized);

        // 이번 공격이 어떻게 될지 미리 정해 둔다 (피할지, 방울이 막을지, 독에 걸렸는지)
        bool walled = _wallReady;       // 철벽: 이번 공격을 받아 낸다
        bool weakened = _weakenReady;   // 밀치기: 이번 공격이 약하다
        _wallReady = false;
        _weakenReady = false;

        bool dodged = !walled && Random.value < GameManager.DodgeChance;
        bool bubbled = !walled && !dodged && _bubbleReady;
        bool poisoned = GameManager.passive_Poison && Random.value < GameBalance.PoisonChance;
        bool canParry = !walled && !dodged && !bubbled;

        bool angry = _tactics.Has(EnemyTrait.Rage) && enemy.Health * 2 < enemy.MaxHealth;
        OtherWriteText(hit > 0 ? "한 번 더!! " : $"{(angry ? "화난 " : "")}{name}의 {enemy.AttackName}!! ");
        if (angry) BattleFx.Sign(foe.BasePosition, PixelArt.Flame, size, false);
        cam.Blend(BattleCamera.Shot.Clash, 0.25f, Ease.OutCubic);

        if (poisoned)
        {
            BattleFx.Poison(foe.BasePosition, size);
            SoundClips.Play(Sfx.Poison);
            FloatingText.Spawn(foe.BasePosition + Vector3.up * (0.9f * size), "독!", 4f, 0.5f, 1f);
        }

        // 준비: 뒤로 물러나 힘을 모은다. 고리가 겹치는 순간에 공격이 닿는다
        ParryRing ring = ParryRing.Roll(enemy.Level, isBoss, enemy.Kind, hit);
        float windup = ring.duration - StrikeTime;

        BattleSpeed.Hold(true);     // 타이밍은 전투 속도와 상관없이 같다
        ParryUI parry = ParryUI.Instance;
        if (canParry)
        {
            parry.Begin(ring, () => me.BasePosition, GameBalance.ParryPerfectWindow, GameBalance.ParryGoodWindow, GameBalance.ParryLateGrace, "막아라!");
        }
        foe.Windup(toPlayer, 0.4f * size, windup);
        SoundClips.Play(Sfx.Windup, 1f, isBoss ? 0.8f : 1f);

        float elapsed = 0f;
        float nextCharge = 0f;
        while (elapsed < windup)
        {
            elapsed += Time.deltaTime;
            if (elapsed >= nextCharge)
            {
                BattleFx.Charge(foe.BasePosition, enemy.BodyColor, size);
                nextCharge += 0.16f;
            }
            await Waits.Frame(stop);
        }

        // 타격
        foe.Strike(toPlayer, distance * 0.6f, StrikeTime, 0.32f);
        SoundClips.Play(Sfx.Swing, 1f, isBoss ? 0.8f : 1f);
        if (canParry)
        {
            while (!parry.Finished) await Waits.Frame(stop);
        }
        else
        {
            await Waits.Seconds(StrikeTime, stop);
        }
        BattleSpeed.Hold(false);
        if (blast)
        {
            foe.Defeat(0.15f);
            BattleFx.Blast(foe.BasePosition);
            SoundClips.Play(Sfx.BossDown, 0.9f, 1.2f);
            cam.Shake(0.5f, 0.45f);
        }

        Vector3 hitPoint = me.BasePosition - toPlayer.normalized * 0.35f;

        if (walled)
        {
            // 철벽: 그대로 받아 내고 저절로 되받아친다
            BattleFx.ParryPerfect(hitPoint, foe.BasePosition);
            SoundClips.Play(Sfx.Parry, 1f, 0.8f);
            cam.Shake(0.3f, 0.3f);
            BattleSpeed.HitStop(0.1f);
            if (!blast) foe.Recoil(-toPlayer, 0.7f);
            me.Pop(0.25f);
            FloatingText.Spawn(me.BasePosition + Vector3.up * 0.95f, "철벽!", 7f, 0.6f, 0.9f);
            OtherWriteText(blast ? "철벽! 폭발을 받아 냈습니다! " : "철벽! 공격을 받아 내고 되받아칩니다! ");
            if (blast)
            {
                await Rest(GuardRest, stop);
                return;
            }

            await Waits.Seconds(0.25f, stop);
            await CounterStrike(enemy, stop);
            return;
        }

        if (dodged)
        {
            me.Sidestep(side, 1f);
            BattleFx.Dodge(me.BasePosition, side);
            SoundClips.Play(Sfx.Dodge);
            FloatingText.Spawn(me.BasePosition + Vector3.up * 0.9f, "피했다!", 5f, 0.6f, 1f);
            OtherWriteText("적은 당신에게 손이 닿지 않습니다! ");
            await Rest(more ? NextHitRest : GuardRest, stop);
            return;
        }

        if (bubbled)
        {
            _bubbleReady = false;
            BattleFx.Bubble(me.BasePosition);
            SoundClips.Play(Sfx.Bubble);
            cam.Shake(0.12f, 0.25f);
            if (!blast) foe.Recoil(-toPlayer, 0.5f);
            FloatingText.Spawn(me.BasePosition + Vector3.up * 0.9f, "퐁!", 5.5f, 0.6f, 1f);
            OtherWriteText("당신은 비눗방울로 공격을 막았습니다! 비눗방울은 터졌습니다. ");
            await Rest(more ? NextHitRest : GuardRest, stop);
            return;
        }

        // 피해 계산: 공격 세기 - 방어력 → 적의 특징(모은 힘, 두 번 중 한 번 ...) → 독 → 밀치기 → 아이템(보스에게 덜 맞는다) → 막기 → ±10%
        float power = GameBalance.EnemyHit(GameBalance.EnemyPower(enemy.Attack, isBoss), GameManager.Defence, isBoss) * _tactics.Scale(hit);
        if (poisoned) power *= GameBalance.PoisonDamageMultiplier;
        if (weakened) power *= GameBalance.ShoveWeaken;
        if (isBoss) power *= 1f - GameManager.GearBonus(GearPower.BossArmor);

        ParryUI.Result result = parry.Outcome;
        Profile.ReportRing(result);
        PlayLog.Ring(ring, parry);

        if (result == ParryUI.Result.Perfect)
        {
            // 완벽 막기: 피해 없음, 콤보 +1
            Quests.Report(GameBalance.QuestParry);
            Profile.ReportParry();
            Combo.Add();
            _payback = true;
            BattleFx.ParryPerfect(hitPoint, foe.BasePosition);
            SoundClips.Play(Sfx.Parry);
            cam.Shake(0.3f, 0.3f);
            cam.Punch(7f, 0.3f);
            BattleSpeed.HitStop(0.13f);
            if (!blast) foe.Recoil(-toPlayer, 0.7f);
            me.Pop(0.25f);
            parry.ShowResult("");       // 글자는 바로 아래의 떠오르는 글자가 보여 준다
            FloatingText.Spawn(me.BasePosition + Vector3.up * 0.95f, "완벽!", 8f, 0.6f, 0.9f);
            OtherWriteText("완벽하게 막았다! ");

            await Rest(more ? NextHitRest : GuardRest, stop);
            return;
        }

        bool guarded = result == ParryUI.Result.Good;
        if (guarded) power *= GameManager.GuardRatio;
        int damage = GameBalance.Vary(power);

        SoundClips.Play(isBoss ? Sfx.BossHurt : Sfx.Hurt, guarded ? 0.45f : 1f);
        run.health -= damage;
        if (run.health <= 0 && !_demiGodReady)
        {
            // 죽었다. 쓰러지는 것을 보는 동안 꺼도 되살아나지 않게 지금 바로 저장을 지운다
            _decided = true;
            PlayLog.EndFight(PlayLog.Died);
            PlayLog.EndRun(false, enemy);
            SaveGame.End();
        }

        if (guarded)
        {
            BattleFx.ParryGood(hitPoint, foe.BasePosition);
            SoundClips.Play(Sfx.Guard);
            me.Recoil(toPlayer, 0.22f);
            cam.Shake(0.16f, 0.22f);
            parry.ShowResult("막았다!");
        }
        else
        {
            BattleFx.PlayerHit(me.BasePosition, enemy.Kind);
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
                FloatingText.Spawn(me.BasePosition + Vector3.up * 1.5f, lostAll ? "콤보 끊김" : "콤보 절반", 3.6f, 0.7f, 0.9f);
            }
        }

        FloatingText.Spawn(me.BasePosition + Vector3.up * 0.9f, "-" + damage, guarded ? 4.5f : 6f, 0.7f, 1f);
        _stateUI.UpdateStateText();

        await Waits.Seconds(HurtShow, stop);

        string subject = Josa.Attach(name, "이", "가");
        string prefix = (poisoned ? "[독에 걸린] " : "") + (weakened ? "[밀려난] " : "");
        if (guarded) OtherWriteText($"막았다! {prefix}{subject} 당신의 피를 {damage}만큼만 깎았습니다. ");
        else OtherWriteText($"{prefix}{subject} 당신의 피를 {damage}만큼 깎았습니다. {(run.health > 0 ? Afflict(enemy, damage) : "")}");
        _stateUI.UpdateStateText();

        if (run.health <= 0)
        {
            if (_demiGodReady)
            {
                _demiGodReady = false;
                run.health = 1;
                await Waits.Seconds(0.6f, stop);
                BattleFx.DemiGod(me.BasePosition);
                me.Pop(0.35f);
                SoundClips.Play(Sfx.Revive);
                OtherWriteText("'신은 죽지 않는다' ");
                _stateUI.UpdateStateText();
            }
            else
            {
                run.health = 0;
                _stateUI.UpdateStateText();
                await PlayerDead(name, stop);
                return;
            }
        }

        if (GameManager.ReflectRatio > 0f && !blast)
        {
            int reflected = GameBalance.Vary(damage * GameManager.ReflectRatio);
            enemy.Health -= reflected;

            await Rest(0.4f, stop);
            BattleFx.Thorns(me.BasePosition, foe.BasePosition, 0.12f);
            await Waits.Seconds(0.12f, stop);
            BattleFx.ThornsHit(foe.BasePosition, size);
            foe.Recoil(-toPlayer, 0.25f);
            SoundClips.Play(Sfx.Thorns);
            FloatingText.Spawn(foe.BasePosition + Vector3.up * (0.75f * size), reflected.ToString(), 4.5f, 0.6f, 0.9f);
            OtherWriteText($"{Josa.Attach(name, "은", "는")} 당신을 때리다가 가시에 찔려 피가 {reflected}만큼 깎였습니다. ");

            if (enemy.Health <= 0)
            {
                await EnemyDead(stop);
                return;
            }
        }

        await Rest(more ? NextHitRest : HurtRest, stop);
    }

    // 철벽이 받아 낸 공격을 되받아친다: 앞으로 튀어 나가 벤다
    private async UniTask CounterStrike(Enemy enemy, CancellationToken stop)
    {
        PlayerBehave player = PlayerBehave.instance;
        BattleCamera cam = player._battleCamera;
        BattleActor me = player.Actor;
        BattleActor foe = enemy.Actor;
        float size = enemy.IsBoss ? 2f : 1f;
        Vector3 toEnemy = foe.BasePosition - me.BasePosition;
        toEnemy.y = 0f;

        float scale = Combo.Scale * (_frenzyTurns > 0 ? 1f + GameBalance.FrenzyBonus : 1f);
        int damage = GameBalance.Vary(GameBalance.PlayerHit(GameManager.AttackNow, GameManager.PiercedDefence(enemy)) * GameBalance.WallCounterRatio * scale);
        cam.Blend(BattleCamera.Shot.Wide, 0.2f, Ease.OutCubic);
        me.Strike(toEnemy, toEnemy.magnitude * 0.62f, 0.08f, 0.3f);
        SoundClips.Play(Sfx.Jump, 1f, 1.3f);
        await Waits.Seconds(0.08f, stop);

        if (_tactics.BreakShell(ref damage)) BattleFx.ShellBreak(foe.BasePosition, me.BasePosition, size);
        enemy.Health -= damage;
        Combo.Add();
        SoundClips.Play(Sfx.Hit, 1f, 1.1f);
        BattleFx.Counter(foe.BasePosition, me.BasePosition, size);
        cam.Shake(0.32f, 0.3f);
        BattleSpeed.HitStop(0.1f);
        foe.Recoil(toEnemy, 0.6f);
        foe.Flash(Color.white, 0.2f);
        FloatingText.Spawn(foe.BasePosition + Vector3.up * (0.75f * size), damage.ToString(), 6f, 0.7f, 1f);
        OtherWriteText($"반격! 당신은 {enemy.Name}의 피를 {damage} 만큼 깎았습니다. ");

        if (enemy.Health <= 0)
        {
            await Waits.Seconds(0.25f, stop);
            await EnemyDead(stop);
            return;
        }

        await Rest(MyHitRest, stop);
    }

    private async UniTask PlayerDead(string enemyName, CancellationToken stop)
    {
        PlayerBehave player = PlayerBehave.instance;
        player._battleCamera.Blend(BattleCamera.Shot.PlayerFocus, 0.6f, Ease.OutCubic);
        player.Actor.Defeat(1.1f);
        BattleFx.Defeat(player.Actor.BasePosition, PlayerBehave.ThemeColor, 1f);
        SoundClips.Play(Sfx.PlayerDown);

        await Waits.Seconds(1.2f, stop);
        OtherWriteText($"헐... 당신은 {enemyName}에게 죽고 말았습니다!! ");
        SoundClips.Play(Sfx.GameOver);
        await Rest(2.2f, stop);
        OtherWriteText("풉.. 창피하지도 않으신가요? 당신은 모든 것을 잃었습니다. 처음으로 돌아갑니다 ");
        await Rest(3f, stop);

        PlayerBehave.instance.PlayerDead();
    }
    #endregion

    #region 대사
    public void OtherWriteText(string text)
    {
        WriteText(text, _typing.Begin(this)).Forget();
    }

    private readonly TaskSlot _typing = new TaskSlot();

    // 대사를 한 글자씩 찍는다
    private async UniTaskVoid WriteText(string text, CancellationToken stop)
    {
        char[] chars = text.ToCharArray();
        int serial = ++_typeSerial;
        _typingChars = chars;

        for (int i = 1; i <= chars.Length; i++)
        {
            if (serial <= _typeSkipSerial) break;   // 클릭으로 이미 다 보여 줬다
            _stateText.SetCharArray(chars, 0, i);
            await Waits.Seconds(LetterTime, stop);
        }

        if (serial == _typeSerial) _typingChars = null;
        _typing.End(stop);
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
        int limit = GameManager.SkillLimit(num);
        bool free = GameManager.passive_TheKing;
        int price = _storeUI.SkillPrice(num);

        if (run.skillCount[num] >= limit) { _storeUI.Refuse($"스킬은 {limit}개까지만 가질 수 있습니다. "); return; }
        if (!free && run.money < price) { _storeUI.Refuse("돈이 모자랍니다. "); return; }

        int wanted = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift) ? limit - run.skillCount[num] : 1;
        int bought = 0;

        while (bought < wanted && run.skillCount[num] < limit && (free || run.money >= price))
        {
            if (!free) GameManager.AddMoney(-price);
            run.skillCount[num]++;
            bought++;
        }
        SoundClips.Play(Sfx.Buy);

        if (free) _storeUI.SetText("'왕은 돈을 내지 않습니다' ");
        else if (bought > 1) _storeUI.SetText($"스킬을 {bought}개 샀습니다. ");
        else _storeUI.SetText("스킬을 샀습니다. ");

        _storeUI.UpdatePriceText();
        _stateUI.UpdateStateText();
    }
    #endregion
}
