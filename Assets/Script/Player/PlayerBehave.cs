using System.Collections;
using UnityEngine;
using TMPro;
using UnityEngine.SceneManagement;

public class PlayerBehave : Moving
{
    public Camera maincam;
    private GameObject _enemy = null;
    public Enemy _currentEnemy = null;
    public PassiveData _passiveData;

    public BattleCamera _battleCamera = null;
    private CharacterController characterController;
    [Range(1, 60f)]
    public float moveSpeed = 20;
    private TextMeshPro exclamationMark;
    public Animator ani;
    public SkillUI _skillUI;
    private BoxCollider _boxCollider;
    public StoreUI _storeUI;
    public StateUI _stateUI;

    public GameObject[] _hitEffect;
    public GameObject _healEffect;

    public static PlayerBehave instance;

    public BattleEffect _battleEffect;

    public BackGround _backGround;

    public Canvas[] _canvas;
    public Camera _battleCam;

    #region 애니메이터 파라미터
    private static readonly int _battleHash = Animator.StringToHash("Battle");
    private static readonly int _noBattleHash = Animator.StringToHash("NoBattle");
    private static readonly int _getHitHash = Animator.StringToHash("GetHit");
    private bool _hasGetHitParameter;
    #endregion

    #region 전투 진입 연출 건너뛰기
    private Coroutine _battleIntro;
    private int _skippableBattleIntro = -1;   // 0: 적, 1: 보스의 VS 연출이 나오는 중. -1: 건너뛸 것이 없음
    #endregion

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetInstance()
    {
        instance = null;
    }

    private void Awake()
    {
        instance = this;

        if (_backGround == null) _backGround = FindAnyObjectByType<BackGround>();
    }

    private void Start()
    {
        characterController = GetComponent<CharacterController>();
        exclamationMark = transform.Find("ExclamationMark").GetComponent<TextMeshPro>();
        _passiveData = transform.Find("PassiveData").GetComponent<PassiveData>();
        ani = GetComponent<Animator>();
        _boxCollider = GetComponent<BoxCollider>();

        AnimatorControllerParameter[] parameters = ani.parameters;
        for (int i = 0; i < parameters.Length; i++)
        {
            if (parameters[i].nameHash == _getHitHash) _hasGetHitParameter = true;
        }
    }

    protected override void Move()
    {
        base.Move();
        if (_playerState == PlayerState.INSTORE && !_isGacha && !_isStoresetting)
        {
            if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Tab))
            {
                GameInput.MarkEscapeUsed();
                ExitStoreButton();
            }
        }
        else if (_skippableBattleIntro >= 0 && GameInput.TakeEscape())
        {
            SkipBattleIntro();
        }
    }

    public void ExitStoreButton()
    {
        _storeUI.GetBackStoreUI();
        PassiveApply();
        _backGround.StartCoroutine("SpawnCoin");
        SaveGame.Save();
    }

    public void PassiveApply()
    {
        playerAddHealth = playerHealth;
        playerCurrentDefence = playerDefence;
        playerCurrentAttack = playerAttack;

        for (int i = 0; i < _passiveData.activeItem.Count; i++)
        {
            if (_passiveData.activeItem[i].isactive == true)
            {
                if (i == 0)
                {
                    playerCurrentAttack = Mathf.RoundToInt(playerAttack * 1.15f);
                }
                else if (i == 1)
                {
                    int Ran = Random.Range(0, 3);
                    switch (Ran)
                    {
                        case 0:
                            playerAddHealth = Mathf.RoundToInt(playerAddHealth > playerHealth ? playerAddHealth * 1.1f : playerHealth * 1.1f);
                            break;
                        case 1:
                            playerCurrentAttack = Mathf.RoundToInt(playerCurrentAttack > playerAttack ? playerCurrentAttack * 1.1f : playerAttack * 1.1f);
                            break;
                        case 2:
                            playerCurrentDefence = Mathf.RoundToInt(playerCurrentDefence > playerDefence ? playerCurrentDefence * 1.1f : playerDefence * 1.1f);
                            break;
                    }
                }
                else if (i == 2)
                {
                    passive_Critical = true;
                }
                else if (i == 3)
                {
                    playerAddHealth = Mathf.RoundToInt(playerHealth * 1.2f);
                    playerCurrentHealth += Mathf.RoundToInt(playerHealth * 0.2f);
                    playerCurrentHealth = playerCurrentHealth > playerAddHealth ? playerAddHealth : playerCurrentHealth;
                }
                else if (i == 4) //
                {
                    _skillUI.runvalue = 5;
                }
                else if (i == 5) // 방어증가
                {
                    playerCurrentDefence = Mathf.RoundToInt(playerCurrentDefence > playerDefence ? playerCurrentDefence * 1.15f : playerDefence * 1.15f);
                }
                else if (i == 6) //가방
                {
                    _skillUI.skillLimite = 24;
                    _storeUI._skillCountText[0].text = string.Format("{0}/{1}", _skillUI._skillCount[0], _skillUI.skillLimite);
                    _storeUI._skillCountText[1].text = string.Format("{0}/{1}", _skillUI._skillCount[0], _skillUI.skillLimite);
                }
                else if (i == 7)
                {
                    //방울 방패
                    passive_Bouble = true;
                }
                else if (i == 8)
                {
                    maincam.orthographicSize = 7.9f;
                }
                else if (i == 9)
                {
                    //미다스의 힘
                    passive_Midas = true;
                }
                else if (i == 10)
                {
                    //독
                    passive_Poison = true;
                }
                else if (i == 11)
                {
                    //가시방패
                    passive_Reflect = true;
                }
                else if (i == 12)
                {
                    _backGround.coinSpawnDeley = 2.4f;
                    _backGround.maxCoinCount = 200;
                }
                else if (i == 13)
                {
                    passive_100m = 2;
                }
                else if (i == 14)
                {
                    //강강약약
                    passive_David = true;
                }
                else if (i == 15)
                {
                    //피해 흡혈
                    passive_Boold = true;
                }
                else if (i == 16)
                {
                    playerAddHealth = Mathf.RoundToInt(playerAddHealth > playerHealth ? playerAddHealth * 4f : playerHealth * 4f);
                    playerCurrentAttack = playerCurrentAttack > playerAttack ? playerCurrentAttack * 5 : playerAttack * 5;
                    playerCurrentDefence = playerCurrentDefence > playerDefence ? playerCurrentDefence * 5 : playerDefence * 5;
                    playerCurrentHealth = playerCurrentHealth + playerAddHealth * 3 > playerAddHealth ? playerAddHealth : playerCurrentHealth;
                }
                else if (i == 17)
                {
                    _storeUI.passive_Sale = 2;
                }
                else if (i == 18)
                {
                    passive_DemiGod = true;
                }
                else if (i == 19)
                {
                    passive_TheKing = true;
                }
            }

        }
        _stateUI.UpdateStateText();
    }

    protected override void InputPlayerMovingKey()
    {
        int vertical = Mathf.RoundToInt(Input.GetAxisRaw("Vertical"));
        int horizontal = Mathf.RoundToInt(Input.GetAxisRaw("Horizontal"));

        if (horizontal != 0 && vertical != 0)
        {
            return;
        }

        Vector3 inputTransform = new Vector3(horizontal, 0, vertical);
        if (inputTransform != Vector3.zero) transform.rotation = Quaternion.LookRotation(inputTransform);

        inputTransform.y = 0;

        Vector3 position = transform.position;
        if (position.x + inputTransform.x >= BackGround.MaxX || position.x + inputTransform.x <= BackGround.MinX || position.z + inputTransform.z >= BackGround.MaxZ || position.z + inputTransform.z <= BackGround.MinZ)
        {
            return;
        }

        characterController.Move(inputTransform);
    }

    private void OnTriggerEnter(Collider collison)
    {
        if (collison.CompareTag("Coin"))
        {
            _backGround.coinCount = _backGround.coinCount - 1;
            SoundClips.instance.EffectSound(0);

            currentMoney += moneyValue;

            if (currentMoney >= 1000000) PlayerWin();

            _backGround.ReleaseCoin(collison.gameObject);
            _stateUI.UpdateStateText();
            SaveGame.Save();
        }
        if (collison.CompareTag("Enemy"))
        {
            SetBattle(collison.gameObject, 0);
            collison.transform.parent.GetComponent<Enemy>().StartBattle(gameObject);
        }
        else if (collison.CompareTag("Boss"))
        {
            SetBattle(collison.gameObject, 1);
            collison.transform.parent.GetComponent<Boss>().StartBattle(gameObject);
        }
        if (collison.CompareTag("Store"))
        {
            _backGround.StopCoroutine("SpawnCoin");
            _playerState = PlayerState.INSTORE;
            SoundClips.instance.PlayStoreBgm();
            _storeUI._skillCountText[0].text = string.Format("{0}/{1}", _skillUI._skillCount[0], _skillUI.skillLimite);
            _storeUI._skillCountText[1].text = string.Format("{0}/{1}", _skillUI._skillCount[1], _skillUI.skillLimite);
            _storeUI.SetStoreUI();
            _stateUI.UpdateStateText();
        }
    }

    void SetBattle(GameObject g, int i)
    {
        _boxCollider.enabled = false;
        _playerState = PlayerState.BATTLE;
        _skillUI.SetEnemy(g.transform.parent.gameObject);
        _enemy = g.gameObject;
        if (passive_Bouble) demageBlock = true;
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

        // 여기부터 5초(VS 연출이 나오는 동안)는 Esc로 건너뛸 수 있다
        _skippableBattleIntro = i;
        yield return Waits.Seconds(5f);

        EnterBattleView(i);
    }

    /// <summary>VS 연출을 끝 상태로 넘기고 바로 전투 화면으로 들어간다. 건너뛸 연출이 없으면 false.</summary>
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

        characterController.enabled = false;
        exclamationMark.gameObject.SetActive(false);
        _battleCamera.gameObject.SetActive(true);
        SetBattleCanvasCamera();
        StartBattle(i);
        ani.SetTrigger(_battleHash);
        _skillUI.ViewSkillUI();
    }

    private void StartBattle(int i)
    {
        transform.position += new Vector3(0, 0.5f, 0);
        Quaternion quaternion = Quaternion.Euler(new Vector3(75f, 0f, 0f));
        if (i == 0) transform.LookAt(_enemy.transform);
        else transform.LookAt(_enemy.transform.position - new Vector3(0, 0.8f, 0f));
        transform.rotation *= quaternion;
    }

    /// <summary>
    /// 적에게 맞았을 때의 애니메이션 트리거.
    /// 현재 Player 애니메이터에는 "GetHit" 파라미터가 없어 원본에서도 경고만 찍히고 아무 일도 일어나지 않았다.
    /// 파라미터가 있을 때만 호출해 경고 로그를 없앤다. (애니메이터에 파라미터를 추가하면 그대로 동작한다)
    /// </summary>
    public void PlayGetHit()
    {
        if (_hasGetHitParameter) ani.SetTrigger(_getHitHash);
    }

    public void PlayerDead()
    {
        // 죽으면 이어하기용 저장도 지운다. 다시 시작하기 전까지는 새로 저장하지 않는다.
        SaveGame.Delete();
        SaveGame.Suspended = true;

        //아직 아무것도 없음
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
        Vector3 currentPos = new Vector3(Mathf.RoundToInt(transform.position.x), 0, Mathf.RoundToInt(transform.position.z));
        ani.ResetTrigger(_battleHash);
        ani.SetTrigger(_noBattleHash);
        _boxCollider.enabled = true;
        SoundClips.instance.PlayFieldBgm();

        if (passive_Bouble) demageBlock = true;

        yield return Waits.Seconds(0.9f);
        transform.localPosition = currentPos;
        transform.rotation = Quaternion.Euler(new Vector3(0f, 180f, 0f));
        characterController.enabled = true;
        _stateUI.UpdateStateText();
        SaveGame.Save();
    }

    public void PlayerWin()
    {
        // 클리어하면 이어할 것이 없으므로 저장을 지운다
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
        Camera main = Camera.main;
        for (int i = 0; i < _canvas.Length; i++)
        {
            _canvas[i].worldCamera = main;
        }
    }
}
