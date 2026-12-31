using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

/// <summary>
/// 플레이어. 칸 단위 이동, 밟은 칸의 처리(코인·상점·계단·설정), 전투 들어가기/나오기를 맡는다.
/// 능력치는 여기 없다. GameManager(Run, Attack, MaxHealth...)를 쓴다.
/// </summary>
public class PlayerBehave : MonoBehaviour
{
    public Camera maincam;
    public PassiveData _passiveData;

    public BattleCamera _battleCamera = null;
    [Range(1, 60f)]
    public float moveSpeed = 20;
    public Animator ani;
    public SkillUI _skillUI;
    public StoreUI _storeUI;
    public StateUI _stateUI;

    public PlayerDataSO _playerDataSo;

    public UnityEvent _PlayerMove;
    public UnityEvent _PlayerBattle;

    public GameObject[] _hitEffect;
    public GameObject _healEffect;

    public static PlayerBehave instance;

    public BattleEffect _battleEffect;

    public Setting _setting;

    public Canvas[] _canvas;
    public Camera _battleCam;

    public float moveDelay = 0.01f;
    public float currentDelay = 0.01f;

    public bool _isCave = false;

    public enum PlayerState
    {
        NONE,
        IDLE,
        MOVING,
        BATTLE,
        INSTORE,
        INSETTING
    }

    public static PlayerState _playerState = PlayerState.IDLE;

    /// <summary>지금 서 있는 칸.</summary>
    public int GridX { get; private set; }
    public int GridZ { get; private set; }

    private TextMeshPro exclamationMark;
    private float _defaultCameraSize;
    private Enemy _battleEnemy;

    #region 애니메이터 파라미터
    private static readonly int _battleHash = Animator.StringToHash("Battle");
    private static readonly int _noBattleHash = Animator.StringToHash("NoBattle");
    private static readonly int _getHitHash = Animator.StringToHash("GetHit");
    private static readonly int _attackHash = Animator.StringToHash("Attack");
    private static readonly int _healHash = Animator.StringToHash("Heal");
    private readonly HashSet<int> _animatorTriggers = new HashSet<int>();
    #endregion

    #region 전투 진입 연출 건너뛰기
    private Coroutine _battleIntro;
    private int _skippableBattleIntro = -1;   // 0: 적, 1: 보스의 VS 연출이 나오는 중. -1: 건너뛸 것이 없음
    #endregion

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetInstance()
    {
        instance = null;
        _playerState = PlayerState.NONE;
    }

    private void Awake()
    {
        instance = this;

        if (_setting == null) _setting = FindAnyObjectByType<Setting>();
        if (_skillUI == null) _skillUI = FindAnyObjectByType<SkillUI>(FindObjectsInactive.Include);
        if (_storeUI == null) _storeUI = FindAnyObjectByType<StoreUI>(FindObjectsInactive.Include);
        if (_stateUI == null) _stateUI = FindAnyObjectByType<StateUI>(FindObjectsInactive.Include);
        if (_battleEffect == null) _battleEffect = FindAnyObjectByType<BattleEffect>(FindObjectsInactive.Include);
        if (maincam == null) maincam = Camera.main;

        // VS 연출 오브젝트가 꺼져 있으면 코루틴을 돌릴 수 없다
        if (_battleEffect != null && !_battleEffect.gameObject.activeSelf) _battleEffect.gameObject.SetActive(true);

        exclamationMark = transform.Find("ExclamationMark").GetComponent<TextMeshPro>();
        _passiveData = transform.Find("PassiveData").GetComponent<PassiveData>();
        ani = GetComponent<Animator>();
        _defaultCameraSize = maincam.orthographicSize;

        // 위치는 칸으로 직접 옮긴다. 물리가 밀거나 떨어뜨리지 않게 한다
        Rigidbody body = GetComponent<Rigidbody>();
        if (body != null) body.isKinematic = true;

        AnimatorControllerParameter[] parameters = ani.parameters;
        for (int i = 0; i < parameters.Length; i++) _animatorTriggers.Add(parameters[i].nameHash);
    }

    private void OnEnable()
    {
        // 집이든 동굴이든 가운데(0, 0)에서 나타난다
        GridX = 0;
        GridZ = 0;
        transform.DOKill();
        transform.position = Vector3.zero;
        currentDelay = moveDelay;
    }

    private void Start()
    {
        PassiveApply();
    }

    private void Update()
    {
        if (PauseMenu.IsOpen) return;

        if (_playerState != PlayerState.NONE) GameManager.Run.playTime += Time.unscaledDeltaTime;

        Move();
    }

    private void Move()
    {
        if (_playerState == PlayerState.IDLE)
        {
            InputPlayerMovingKey();
        }
        else if (_playerState == PlayerState.INSTORE && !GameManager._isGacha && !GameManager._isStoresetting)
        {
            if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Tab))
            {
                GameInput.MarkEscapeUsed();
                if (!_storeUI.CloseInventory()) ExitStoreButton();
            }
        }
        else if (_skippableBattleIntro >= 0 && GameInput.TakeEscape())
        {
            SkipBattleIntro();
        }
    }

    #region 이동
    private void InputPlayerMovingKey()
    {
        if (currentDelay > 0)
        {
            currentDelay -= Time.deltaTime;
            return;
        }

        int vertical = Mathf.RoundToInt(Input.GetAxisRaw("Vertical"));
        int horizontal = Mathf.RoundToInt(Input.GetAxisRaw("Horizontal"));

        if ((horizontal != 0 && vertical != 0) || (horizontal == 0 && vertical == 0))
        {
            return;
        }

        TryStep(horizontal, vertical);
    }

    /// <summary>한 칸 움직인다. 벽이면 방향만 바꾼다. 움직였으면 true.</summary>
    public bool TryStep(int horizontal, int vertical)
    {
        if (_playerState != PlayerState.IDLE) return false;

        currentDelay = moveDelay;

        transform.rotation = Quaternion.LookRotation(new Vector3(horizontal, 0, vertical));

        int nextX = GridX + horizontal;
        int nextZ = GridZ + vertical;

        if (!_isCave)
        {
            if (nextX >= Setting.MaxX || nextX <= Setting.MinX || nextZ >= Setting.MaxZ || nextZ <= Setting.MinZ) return false;
        }
        else
        {
            if (nextX >= Setting.CaveMaxX || nextX <= Setting.CaveMinX || nextZ >= Setting.CaveMaxZ || nextZ <= Setting.CaveMinZ) return false;
        }

        GridX = nextX;
        GridZ = nextZ;

        transform.DOKill();
        transform.DOMove(new Vector3(GridX, 0, GridZ), Mathf.Min(0.08f, moveDelay * 0.7f)).SetEase(Ease.OutQuad).SetLink(gameObject);
        SoundClips.instance.MoveSound();

        OnStepped();
        return true;
    }

    // 새 칸에 들어선 뒤: 코인 → 특수 블록 → 적의 차례 → 적의 시야
    private void OnStepped()
    {
        if (_isCave && _setting.TryPickCoin(GridX, GridZ))
        {
            SoundClips.instance.EffectSound(0);
            GameManager.AddMoney(GameManager.CoinValue);
            _stateUI.UpdateStateText();

            if (GameManager.ReachedGoal)
            {
                PlayerWin();
                return;
            }
        }

        BlockInformation block = GameManager.instance.FindBlock(GridX, GridZ);
        if (block != null)
        {
            if (block.isStore)
            {
                PlayerInStore();
                return;
            }
            if (block.is_Setting)
            {
                SnapToGrid();
                _stateUI.OnClickSettingButton();
                return;
            }
            if (block.is_Stair)
            {
                SnapToGrid();
                if (_PlayerMove.GetPersistentEventCount() > 0) _PlayerMove.Invoke();
                else _setting.IsPlayerInCave();
                return;
            }
        }

        if (_isCave)
        {
            _setting.StepEnemies();

            Enemy enemy = _setting.FindEnemySeeing(GridX, GridZ);
            if (enemy != null) SetBattle(enemy);
        }
    }

    private void SnapToGrid()
    {
        transform.DOKill();
        transform.position = new Vector3(GridX, 0, GridZ);
    }

    /// <summary>집이나 동굴에 도착했을 때 (Setting 이 부른다).</summary>
    public void OnArrived(bool cave)
    {
        PassiveApply();

        if (cave)
        {
            _stateUI.ShowInfo($"동굴  (적 Lv.{GameManager.EnemyLevel})\n코인 1개 = ${GameManager.CoinValue}");
        }
        else if (GameManager.Run.playTime < 1f)
        {
            _stateUI.ShowInfo($"${GameBalance.GoalMoney}을 모아\n던전을 탈출하자!");
        }
        else
        {
            _stateUI.ShowInfo("집에 돌아왔다\n(자동 저장됨)");
        }

        SaveGame.Save();
    }
    #endregion

    #region 상점
    void PlayerInStore()
    {
        SnapToGrid();
        _playerState = PlayerState.INSTORE;
        SoundClips.instance.PlayStoreBgm();
        _storeUI.SetStoreUI();
        _stateUI.UpdateStateText();
    }

    /// <summary>상점에서 나간다. (씬의 상점 뒤로가기 버튼, Esc, Tab)</summary>
    public void ExitStoreButton()
    {
        if (_playerState != PlayerState.INSTORE || GameManager._isGacha || GameManager._isStoresetting) return;
        if (!_storeUI.GetBackStoreUI()) return;

        PassiveApply();
        SaveGame.Save();
    }

    /// <summary>
    /// 강화·장착 아이템이 바뀐 뒤 능력치와 화면을 맞춘다. (씬의 뽑기 닫기 버튼도 이 메서드를 부른다)
    /// </summary>
    public void PassiveApply()
    {
        GameManager.Recalculate();

        if (maincam != null && _defaultCameraSize > 0f)
        {
            maincam.orthographicSize = GameManager.passive_EagleEye ? GameBalance.EagleEyeCameraSize : _defaultCameraSize;
        }

        if (_stateUI != null) _stateUI.UpdateStateText();
        if (_storeUI != null) _storeUI.UpdatePriceText();
    }
    #endregion

    #region 전투
    void SetBattle(Enemy enemy)
    {
        SnapToGrid();
        _playerState = PlayerState.BATTLE;
        _battleEnemy = enemy;
        _setting.StopCoinSpawn();

        int i = enemy.IsBoss ? 1 : 0;
        _skillUI.SetEnemy(enemy);
        enemy.StartBattle(gameObject);
        _PlayerBattle.Invoke();
        _battleIntro = StartCoroutine(PlayerFindEnemyToBattle(i));
    }

    IEnumerator PlayerFindEnemyToBattle(int i)
    {
        exclamationMark.gameObject.SetActive(true);
        SoundClips.instance.EffectSound(6);

        yield return Waits.Seconds(1f);

        _battleEffect.SetProfile(i);
        if (i == 0) SoundClips.instance.PlayBattleBgm();
        else SoundClips.instance.PlayBossBattleBgm();

        // VS 연출이 나오는 동안에는 Esc로 건너뛸 수 있다
        _skippableBattleIntro = i;
        yield return Waits.Seconds(5f);

        EnterBattleView(i);
    }

    /// <summary>전투에 들어가는 VS 연출을 끝내고 바로 전투 화면으로 넘어간다. 건너뛸 것이 없으면 false.</summary>
    public bool SkipBattleIntro()
    {
        if (_skippableBattleIntro < 0) return false;

        int i = _skippableBattleIntro;
        StopCoroutine(_battleIntro);
        _battleEffect.Skip();
        EnterBattleView(i);
        return true;
    }

    private void EnterBattleView(int i)
    {
        _skippableBattleIntro = -1;

        exclamationMark.gameObject.SetActive(false);
        _battleCamera.SetBackdrop(i == 1);
        _battleCamera.gameObject.SetActive(true);
        SetBattleCanvasCamera();
        StartBattle(i);
        SetTrigger(_battleHash);
        _skillUI.ViewSkillUI();
    }

    private void StartBattle(int i)
    {
        transform.position += new Vector3(0, 0.5f, 0);
        Quaternion quaternion = Quaternion.Euler(new Vector3(75f, 0f, 0f));
        if (i == 0) transform.LookAt(_battleEnemy.transform);
        else transform.LookAt(_battleEnemy.transform.position - new Vector3(0, 0.8f, 0f));
        transform.rotation *= quaternion;
    }

    public void PlayAttack()
    {
        SetTrigger(_attackHash);
    }

    public void PlayHeal()
    {
        SetTrigger(_healHash);
        GameObject effect = Instantiate(_healEffect);
        effect.transform.position = transform.position;
        Destroy(effect, 5f);
    }

    /// <summary>적에게 맞았을 때. 이펙트와 피격 애니메이션을 낸다.</summary>
    public void PlayGetHit(bool byBoss)
    {
        int index = byBoss ? 1 : 0;
        if (_hitEffect != null && index < _hitEffect.Length && _hitEffect[index] != null)
        {
            GameObject effect = Instantiate(_hitEffect[index], transform.position, Quaternion.identity);
            Destroy(effect, 5f);
        }
        SetTrigger(_getHitHash);
    }

    private void SetTrigger(int hash)
    {
        if (_animatorTriggers.Contains(hash)) ani.SetTrigger(hash);
    }

    /// <summary>전투가 끝났다(이겼거나 도망쳤다). 필드로 돌아간다.</summary>
    public void EndBattle()
    {
        StartCoroutine(EndBattleSettting());
    }

    IEnumerator EndBattleSettting()
    {
        _skillUI.HideSkillUI();
        yield return Waits.Seconds(1.8f);
        _battleCamera.gameObject.SetActive(false);
        SetMainCanvasCamera();
        if (_animatorTriggers.Contains(_battleHash)) ani.ResetTrigger(_battleHash);
        SetTrigger(_noBattleHash);
        SoundClips.instance.PlayFieldBgm();

        yield return Waits.Seconds(0.9f);
        transform.position = new Vector3(GridX, 0, GridZ);
        transform.rotation = Quaternion.Euler(new Vector3(0f, 180f, 0f));

        _battleEnemy = null;
        BattleSpeed.Apply(false);
        _playerState = PlayerState.IDLE;
        currentDelay = moveDelay;
        _setting.RestartCoinSpawn();
        _stateUI.UpdateStateText();
        SaveGame.Save();
    }

    public void PlayerDead()
    {
        // 죽으면 모든 것을 잃는다. 씬을 다시 부르면 GameManager 가 새 판을 만든다
        SaveGame.Delete();
        SaveGame.Suspended = true;

        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void ChangeStateToMove()
    {
        if (_playerState == PlayerState.IDLE)
        {
            _playerState = PlayerState.MOVING;
            return;
        }
        _playerState = PlayerState.IDLE;
    }

    public void PlayerWin()
    {
        // 클리어하면 이어할 것이 없다
        _playerState = PlayerState.NONE;
        SaveGame.Delete();
        SaveGame.Suspended = true;

        SceneManager.LoadScene("END");
    }

    void SetBattleCanvasCamera()
    {
        for (int i = 0; i < _canvas.Length; i++)
        {
            _canvas[i].worldCamera = _battleCam;
        }
    }

    void SetMainCanvasCamera()
    {
        for (int i = 0; i < _canvas.Length; i++)
        {
            _canvas[i].worldCamera = maincam;
        }
    }
    #endregion
}
