using System.Threading;
using Cysharp.Threading.Tasks;
using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

/// <summary>
/// 플레이어. 칸 단위 이동, 밟은 칸의 처리(코인, 특수 칸 안내와 E 상호작용), 적과 마주치는 연출, 전투 들어가기/나오기를 맡는다.
/// 능력치는 여기 없다. GameManager(Run, Attack, MaxHealth...)를 쓴다.
/// 몸짓은 애니메이터 대신 코드(DOTween, BattleActor)로 만든다.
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

    public GameObject[] _hitEffect;     // 예전 피격 이펙트 (에셋의 폭발과 빛줄기). 화면을 덮고 그림체가 달라서 지금은 쓰지 않는다
    public GameObject _healEffect;      // 예전 회복 이펙트 (에셋). 이것도 쓰지 않는다. 전투의 이펙트는 모두 BattleFx 가 낸다

    public static PlayerBehave instance;

    public BattleEffect _battleEffect;

    public Setting _setting;

    public Canvas[] _canvas;
    public Camera _battleCam;

    public float moveDelay = 0.01f;     // 지금은 쓰지 않는다 (한 칸 가는 시간은 GameBalance.PlayerStep 이 정한다)
    public float currentDelay = 0.01f;  // 다음 칸으로 갈 수 있을 때까지 남은 시간

    public bool _isCave = false;

    public enum PlayerState
    {
        NONE,
        IDLE,
        MOVING,
        BATTLE,
        INSTORE,
        /// <summary>이벤트·퀘스트·건물의 창이나 (Tab 창에서 연) 인벤토리가 떠 있거나 행운 칸의 결과를 기다리는 중. 움직일 수 없고 적도 멈춘다.</summary>
        INEVENT
    }

    /// <summary>전투가 어떻게 시작됐는지. 누가 먼저 때리는지와 첫 글자가 달라진다 (GameBalance.EnemyStrikesFirst).</summary>
    public enum Encounter
    {
        /// <summary>필드에서 맞닿았다. 적이 나를 알아챈 상태였으면 들킨 것(Caught), 아니면 기습(Ambush)이다.</summary>
        Natural,
        /// <summary>내가 기습했다 (늘 내가 먼저).</summary>
        Ambush,
        /// <summary>들켰다 (이속이 높은 쪽이 먼저. 같으면 적).</summary>
        Caught,
        /// <summary>보스 칸에서 도전했다 (이속이 높은 쪽이 먼저. 같으면 나).</summary>
        Challenge
    }

    public static PlayerState _playerState = PlayerState.IDLE;

    /// <summary>지금 서 있는 칸.</summary>
    public int GridX { get; private set; }
    public int GridZ { get; private set; }

    /// <summary>플레이어를 나타내는 색 (지나간 칸의 빛, 이펙트). 캐릭터마다 다르다.</summary>
    public static Color ThemeColor
    {
        get { return Characters.Color(Characters.Current); }
    }

    private static readonly int _colorId = Shader.PropertyToID("_Color");
    private static readonly int _mainTexId = Shader.PropertyToID("_MainTex");
    private MaterialPropertyBlock _look;
    private Mesh _bodyMesh;

    private TextMeshPro exclamationMark;
    private float _defaultCameraSize;
    private Enemy _battleEnemy;
    private Vector3 _fieldScale;

    private CameraMoving _fieldCamera;
    private TileTrail _trail;
    private InteractPrompt _prompt;
    private BattleActor _actor;
    private Canvas _effectCanvas;      // VS 연출이 그려지는 캔버스

    #region 전투 진입 연출
    private enum Intro { None, Field, Battle }   // Field: 필드에서 마주친 순간, Battle: 화면 전환 ~ 전투 카메라 소개

    private readonly TaskSlot _battleIntro = new TaskSlot();
    private Intro _intro = Intro.None;
    private bool _enemyFirst;
    private string _encounterWord;      // 들켰을 때 머리 위에 띄울 말. 보통은 null
    private Encounter _start;          // 기습, 들킴, 도전 중 하나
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

        // VS 연출 오브젝트가 꺼져 있으면 트윈이 돌지 않는다
        if (_battleEffect != null && !_battleEffect.gameObject.activeSelf) _battleEffect.gameObject.SetActive(true);

        exclamationMark = transform.Find("ExclamationMark").GetComponent<TextMeshPro>();
        _passiveData = transform.Find("PassiveData").GetComponent<PassiveData>();
        _defaultCameraSize = maincam.orthographicSize;
        _fieldScale = transform.localScale;

        // 위치는 칸으로 직접 옮긴다. 물리가 밀거나 떨어뜨리지 않게 한다
        Rigidbody body = GetComponent<Rigidbody>();
        if (body != null) body.isKinematic = true;

        // 몸짓은 코드로 만든다. 2022년의 애니메이터(칼 휘두르기 등)는 쓰지 않는다.
        // 켜 두면 위치·회전을 애니메이터가 덮어써서 코드로 만든 움직임과 싸운다
        ani = GetComponent<Animator>();
        if (ani != null) ani.enabled = false;
        for (int i = 0; i < transform.childCount; i++)
        {
            Transform child = transform.GetChild(i);
            if (child.name.StartsWith("MoonSword")) child.gameObject.SetActive(false);
        }

        _actor = BattleActor.Get(gameObject);
        _fieldCamera = maincam.GetComponent<CameraMoving>();
        _trail = TileTrail.Create();
        _prompt = InteractPrompt.Create();

        if (_battleEffect != null && _battleEffect._battleEffectPanel != null && _battleEffect._battleEffectPanel.Length > 0)
        {
            _effectCanvas = _battleEffect._battleEffectPanel[0].GetComponentInParent<Canvas>(true);
        }

        TurnBackFace();
        ApplyCharacter();
    }

    // 전투에서는 어깨 너머로 판의 뒷면을 보는데, 유니티의 기본 상자는 그 면의 그림이 거꾸로 붙어 있다.
    // 뒷면의 그림만 반 바퀴 돌려서 얼굴이 바로 보이게 한다 (필드에서 보이는 윗면은 그대로다)
    private void TurnBackFace()
    {
        MeshFilter filter = GetComponent<MeshFilter>();
        if (filter == null || filter.sharedMesh == null || !filter.sharedMesh.isReadable) return;

        _bodyMesh = filter.mesh;        // 이 오브젝트만의 복사본 (OnDestroy 에서 지운다)
        Vector2[] uv = _bodyMesh.uv;
        Vector3[] normals = _bodyMesh.normals;
        for (int i = 0; i < uv.Length; i++)
        {
            if (normals[i].y < -0.5f) uv[i] = Vector2.one - uv[i];
        }
        _bodyMesh.uv = uv;
    }

    private void OnDestroy()
    {
        if (_bodyMesh != null) Destroy(_bodyMesh);
    }

    /// <summary>
    /// 이번 판의 캐릭터의 색과 얼굴을 몸에 입힌다. 재질 에셋은 건드리지 않는다
    /// (재질의 노란색을 흰색으로 덮고, 색이 들어 있는 얼굴 그림으로 바꾼다).
    /// </summary>
    public void ApplyCharacter()
    {
        Renderer body = GetComponent<Renderer>();
        if (body == null) return;

        if (_look == null) _look = new MaterialPropertyBlock();
        _look.Clear();
        _look.SetColor(_colorId, Color.white);
        _look.SetTexture(_mainTexId, PixelArt.Face(Characters.Current).texture);
        body.SetPropertyBlock(_look);

        if (_actor != null) _actor.BaseBlock = _look;
    }

    private void OnEnable()
    {
        // 집이든 동굴이든 가운데(0, 0)에서 나타난다
        GridX = 0;
        GridZ = 0;
        transform.DOKill();
        transform.position = Vector3.zero;
        transform.localScale = _fieldScale;
        currentDelay = StepTime;
        if (_trail != null) _trail.Clear();
    }

    private void Start()
    {
        PassiveApply();
    }

    private void Update()
    {
        if (PauseMenu.IsOpen) return;

        if (_playerState != PlayerState.NONE) GameManager.Run.playTime += Time.unscaledDeltaTime;

        // 콤보는 걸어 다닐 수 있는 동안에만 식는다 (전투·상점·이벤트 중에는 그대로)
        if (_playerState == PlayerState.IDLE || _playerState == PlayerState.MOVING) Combo.Tick(Time.deltaTime);
        if (_playerState == PlayerState.IDLE && !_setting.IsTransitioning)
        {
            TellNewFloor();
            TellNewBuilding();
        }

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
        else if (_intro != Intro.None && GameInput.TakeEscape())
        {
            SkipBattleIntro();
        }
    }

    #region 이동
    private void InputPlayerMovingKey()
    {
        if (_setting != null && _setting.IsTransitioning) return;

        if (Input.GetKeyDown(KeyCode.E) && Interact()) return;

        TrackMoveKeys();

        if (currentDelay > 0)
        {
            currentDelay -= Time.deltaTime;
            if (currentDelay > 0) return;
        }

        int first, second;
        PickMoveKeys(out first, out second);

        if (first < 0)
        {
            // 키보드가 아닌 입력(패드): 더 많이 기운 쪽
            float axisX = Input.GetAxisRaw("Horizontal");
            float axisZ = Input.GetAxisRaw("Vertical");
            if (Mathf.Abs(axisX) < 0.5f && Mathf.Abs(axisZ) < 0.5f) return;

            if (Mathf.Abs(axisX) >= Mathf.Abs(axisZ)) TryStep(axisX > 0f ? 1 : -1, 0);
            else TryStep(0, axisZ > 0f ? 1 : -1);
            return;
        }

        // 가려는 쪽이 벽이면, 함께 누르고 있는 다른 쪽으로 간다 (벽을 타고 미끄러지듯)
        if (second >= 0 && IsWall(MoveX[first], MoveZ[first]) && !IsWall(MoveX[second], MoveZ[second])) first = second;

        TryStep(MoveX[first], MoveZ[first]);
    }

    // 위, 아래, 왼쪽, 오른쪽
    private static readonly KeyCode[] MoveKeyA = { KeyCode.W, KeyCode.S, KeyCode.A, KeyCode.D };
    private static readonly KeyCode[] MoveKeyB = { KeyCode.UpArrow, KeyCode.DownArrow, KeyCode.LeftArrow, KeyCode.RightArrow };
    private static readonly int[] MoveX = { 0, 0, -1, 1 };
    private static readonly int[] MoveZ = { 1, -1, 0, 0 };
    private const float StairFadeTime = 0.4f;   // 계단을 쓰면 듣던 음악이 이만큼에 걸쳐 잦아든다(초)
    private const float TapMemory = 0.16f;      // 짧게 누른 키를 기억하는 시간(초). 걷는 중에 눌렀으면 그 걸음이 끝날 때까지는 기억한다

    private readonly int[] _movePressOrder = new int[4];    // 누른 순서 (0: 누르고 있지 않다)
    private int _movePressCount;
    private int _tappedMove = -1;
    private float _tappedUntil;

    /// <summary>방향키를 누른 순서를 적어 둔다. 움직일 수 없는 동안(한 칸 가는 중)에도 매 프레임 부른다.</summary>
    private void TrackMoveKeys()
    {
        for (int i = 0; i < 4; i++)
        {
            bool down = Input.GetKeyDown(MoveKeyA[i]) || Input.GetKeyDown(MoveKeyB[i]);
            bool held = Input.GetKey(MoveKeyA[i]) || Input.GetKey(MoveKeyB[i]);

            if (down)
            {
                _movePressOrder[i] = ++_movePressCount;
                _tappedMove = i;
                _tappedUntil = Time.unscaledTime + Mathf.Max(TapMemory, currentDelay + 0.03f);
            }
            else if (!held) _movePressOrder[i] = 0;
            else if (_movePressOrder[i] == 0) _movePressOrder[i] = 1;      // 전투나 상점에서 돌아왔을 때 이미 누르고 있던 키
        }
    }

    /// <summary>
    /// 갈 방향을 고른다. 여러 개를 누르고 있으면 가장 나중에 누른 것이 first, 그 전 것이 second 다
    /// (대각선으로 두 키를 함께 눌러도 멈추지 않는다). 누르고 있는 것이 없어도, 방금 짧게 눌렀다 뗀 키가 있으면 그것을 한 번 돌려준다.
    /// </summary>
    private void PickMoveKeys(out int first, out int second)
    {
        first = -1;
        second = -1;
        for (int i = 0; i < 4; i++)
        {
            if (_movePressOrder[i] == 0) continue;

            if (first < 0 || _movePressOrder[i] > _movePressOrder[first])
            {
                second = first;
                first = i;
            }
            else if (second < 0 || _movePressOrder[i] > _movePressOrder[second]) second = i;
        }

        if (first < 0 && _tappedMove >= 0 && Time.unscaledTime <= _tappedUntil) first = _tappedMove;
        _tappedMove = -1;
    }

    /// <summary>지금 있는 곳에서 한 칸 가는 시간(초). 동굴에서는 이속에 따라 달라진다.</summary>
    public float StepTime
    {
        get { return GameBalance.PlayerStep(GameManager.Speed, _isCave); }
    }

    private bool IsWall(int horizontal, int vertical)
    {
        int nextX = GridX + horizontal;
        int nextZ = GridZ + vertical;

        if (!_isCave) return nextX >= Setting.MaxX || nextX <= Setting.MinX || nextZ >= Setting.MaxZ || nextZ <= Setting.MinZ;
        return nextX >= Setting.CaveMaxX || nextX <= Setting.CaveMinX || nextZ >= Setting.CaveMaxZ || nextZ <= Setting.CaveMinZ;
    }

    /// <summary>한 칸 움직인다. 벽이면 방향만 바꾼다. 움직였으면 true.</summary>
    public bool TryStep(int horizontal, int vertical)
    {
        if (_playerState != PlayerState.IDLE) return false;

        // 한 프레임이 안 되게 지나친 시간은 다음 칸에서 뺀다 (화면이 1초에 몇 장이든 같은 빠르기로 걷는다)
        float step = StepTime;
        currentDelay = step + Mathf.Clamp(currentDelay, -Time.deltaTime, 0f);

        transform.rotation = Quaternion.LookRotation(new Vector3(horizontal, 0, vertical));

        int nextX = GridX + horizontal;
        int nextZ = GridZ + vertical;

        bool blocked = IsWall(horizontal, vertical);

        transform.DOKill();
        transform.localScale = _fieldScale;

        if (blocked)
        {
            // 벽에 부딪혔다: 제자리에서 움찔한다
            transform.position = new Vector3(GridX, 0, GridZ);
            transform.DOPunchPosition(new Vector3(horizontal, 0, vertical) * 0.14f, 0.16f, 6, 0.4f).SetLink(gameObject);
            return false;
        }

        int fromX = GridX;
        int fromZ = GridZ;
        GridX = nextX;
        GridZ = nextZ;

        // 가는 방향으로 길쭉해졌다가 통 하고 돌아온다 (판의 z축이 바라보는 방향)
        float duration = step * 0.8f;
        transform.DOMove(new Vector3(GridX, 0, GridZ), duration).SetEase(Ease.OutQuad).SetLink(gameObject);
        transform.DOPunchScale(new Vector3(-0.16f * _fieldScale.x, 0f, 0.26f * _fieldScale.z), duration + 0.12f, 7, 0.55f).SetLink(gameObject);
        SoundClips.Play(Sfx.Step);

        // 떠난 칸이 잠깐 빛난다
        _trail.Light(fromX, fromZ, ThemeColor);
        Fx.Dust(new Vector3(fromX, 0.15f, fromZ), new Color(1f, 1f, 1f, 0.22f), 2, 0.9f, 0.3f, 0.3f);

        OnStepped();
        return true;
    }

    // 새 칸에 들어선 뒤: 코인 → 특수 칸 안내 → 맞닿은 적
    private void OnStepped()
    {
        if (_isCave && _setting.TryPickCoin(GridX, GridZ))
        {
            SoundClips.Play(Sfx.Coin);
            GameManager.AddMoney(GameManager.CoinValue);
            Quests.Report(GameBalance.QuestCoin);
            _stateUI.UpdateStateText();

            Vector3 coin = new Vector3(GridX, 0.4f, GridZ);
            Fx.Play(Fx.Clip.Pickup, coin, ThemeColor);
            FloatingText.Spawn(coin + new Vector3(0f, 0.6f, 0.5f), $"+${GameManager.CoinValue}", 3.6f, 0.7f, 0.7f);

            if (GameManager.ReachedGoal)
            {
                PlayerWin();
                return;
            }
        }

        _prompt.OnPlayerMoved(GridX, GridZ);

        if (_isCave)
        {
            Enemy enemy = _setting.FindEnemyTouching(GridX, GridZ);
            if (enemy != null) BeginEncounter(enemy);
        }
    }

    /// <summary>
    /// 서 있는 칸을 쓴다 (E). 상점에 들어가고, 설정을 열고, 계단을 오르내린다.
    /// 상자·행운·이벤트·보스 칸과 집의 건물들은 <see cref="SpecialTiles"/> 가 처리한다. 쓸 것이 있었으면 true.
    /// </summary>
    public bool Interact()
    {
        if (_playerState != PlayerState.IDLE) return false;
        if (ChoicePanel.ClosedFrame == Time.frameCount || QuestPanel.ClosedFrame == Time.frameCount || ListPanel.ClosedFrame == Time.frameCount || BookPanel.ClosedFrame == Time.frameCount) return false;      // 방금 창을 닫은 E 다

        BlockInformation block = GameManager.instance.FindBlock(GridX, GridZ);
        if (block == null) return false;

        if (block.isStore)
        {
            PlayerInStore();
            return true;
        }
        if (block.is_Setting)
        {
            SnapToGrid();
            _stateUI.OnClickSettingButton();
            return true;
        }
        if (block.is_Stair)
        {
            if (_isCave) UseStairs(0);
            else if (Floors.Deepest(GameManager.Run) <= 1) UseStairs(1);
            else OpenFloors();
            return true;
        }

        if (_setting.Tiles != null)
        {
            SnapToGrid();
            return _setting.Tiles.Use(block);
        }
        return false;
    }

    #region 층 옮기기
    /// <summary>계단을 써서 그곳으로 간다 (0: 집, 1 이상: 지하 몇 층).</summary>
    public void UseStairs(int floor)
    {
        SnapToGrid();
        _trail.Clear();
        _prompt.SetVisible(false);
        SoundClips.Play(Sfx.Stairs, 1f, floor > GameManager.Floor ? 0.85f : 1.1f);      // 내려갈 때는 낮게, 올라올 때는 높게
        if ((floor == 0) != (GameManager.Floor == 0)) SoundClips.instance.FadeOutBgm(StairFadeTime);     // 동굴 안에서는 음악이 이어진다

        _setting.SetDestination(floor);
        if (_PlayerMove.GetPersistentEventCount() > 0) _PlayerMove.Invoke();
        else _setting.IsPlayerInCave();
    }

    // 집의 계단에서 어느 층으로 갈지 고른다 (둘째 층이 열린 뒤부터). 처음에는 지난번에 간 층이 골라져 있다
    private void OpenFloors()
    {
        SnapToGrid();
        RunData run = GameManager.Run;
        int chosen = 0;

        List<ListPanel.Row> rows = new List<ListPanel.Row>();
        for (int floor = 1; floor <= GameBalance.FloorCount; floor++)
        {
            bool open = Floors.IsOpen(run, floor);
            string level = $"적 레벨 {GameManager.EnemyLevel + (floor - 1) * GameBalance.FloorLevels}";
            if (floor > 1) level = $"돈 +{Mathf.RoundToInt((GameBalance.FloorReward(floor) - 1f) * 100f)}%   " + level;
            rows.Add(new ListPanel.Row { text = Floors.Name(floor), right = open ? level : Floors.Condition(floor), off = !open });
        }

        ListPanel.Instance.Open("어디로 갈까?", () => rows, index =>
        {
            if (!Floors.IsOpen(run, index + 1)) return ListPanel.Denied;
            chosen = index + 1;
            return null;
        },
        Mathf.Clamp(run.floor, 1, Floors.Deepest(run)) - 1, null, () =>
        {
            if (chosen > 0) UseStairs(chosen);
        });
    }

    // 조건을 채워서 새 층이 열렸으면 알려 준다 (전투나 창이 끝나고 걸어 다닐 수 있게 되었을 때)
    private void TellNewFloor()
    {
        RunData run = GameManager.Run;
        int deepest = Floors.Deepest(run);
        if (deepest <= run.floorTold) return;

        run.floorTold = deepest;
        _stateUI.ShowInfo($"{Floors.Name(deepest)}이 열렸다!\n계단으로 내려갈 수 있다");
        SoundClips.Play(Sfx.Unlock);
        if (_setting.Tiles != null) _setting.Tiles.RefreshLocks();
    }

    // 조건을 채워서 집의 건물이 열렸으면 알려 준다
    private void TellNewBuilding()
    {
        List<Building> opened = Buildings.OpenNew();
        if (opened == null) return;

        string names = "";
        for (int i = 0; i < opened.Count; i++) names += (i > 0 ? ", " : "") + Buildings.OpenName(opened[i].id);
        _stateUI.ShowInfo($"{Josa.Attach(names, "이", "가")} 열렸다!\n{(opened.Count == 1 ? opened[0].use : "집에서 쓸 수 있다")}");
        SoundClips.Play(Sfx.Unlock);
        if (_setting.Tiles != null) _setting.Tiles.RefreshLocks();
    }

    /// <summary>층을 옮기는 사이 (화면에 아무것도 없다): 새로 나타날 자리로 몸과 카메라를 옮겨 둔다. (Setting 이 부른다)</summary>
    public void LeaveMap()
    {
        transform.DOKill();
        transform.position = Vector3.zero;
        if (_fieldCamera != null) _fieldCamera.Snap(Vector3.zero);
        ActiveEffect effect = GetComponent<ActiveEffect>();
        if (effect != null) effect.ClearPop();
    }
    #endregion

    /// <summary>특수 칸이 생기거나 없어졌을 때 이름표를 다시 만든다.</summary>
    public void RefreshPrompts()
    {
        if (_setting != null && _setting.IsTransitioning) return;    // 도착하면 OnArrived 가 만든다

        _prompt.Rebuild(_isCave);
        _prompt.OnPlayerMoved(GridX, GridZ);
    }

    private void SnapToGrid()
    {
        transform.DOKill();
        transform.position = new Vector3(GridX, 0, GridZ);
        transform.localScale = _fieldScale;
    }

    private float FieldCameraSize
    {
        get { return GameManager.passive_EagleEye ? GameBalance.EagleEyeCameraSize : _defaultCameraSize; }
    }

    /// <summary>집이나 동굴에 도착했을 때 (Setting 이 부른다).</summary>
    public void OnArrived(bool cave)
    {
        PassiveApply();
        SoundClips.instance.EnterField(cave);

        _prompt.Rebuild(cave);
        _prompt.SetVisible(true);
        _prompt.OnPlayerMoved(GridX, GridZ);

        if (cave)
        {
            _stateUI.ShowPlace($"{Floors.Name(GameManager.Floor)}  (적 레벨 {GameManager.FieldLevel})\n코인 1개에 ${GameManager.CoinValue}");
        }
        else if (GameManager.Run.quitLoss >= 0)
        {
            int loss = GameManager.Run.quitLoss;
            GameManager.Run.quitLoss = -1;
            _stateUI.ShowPlace("싸우다가 게임을 껐다\n도망친 것이 됐다" + (loss > 0 ? $" (-${loss:N0})" : ""));
        }
        else if (GameManager.Run.playTime < 1f)
        {
            _stateUI.ShowInfo($"${GameBalance.GoalMoney:N0} 을 모아\n던전을 탈출하자!");
        }
        else
        {
            _stateUI.ShowPlace("집에 돌아왔다\n(저장했다)");
        }

        Profile.ReportMoney(GameManager.Run.money);     // 해금이 없던 때의 저장을 이어받으면, 이미 가진 돈을 여기서 센다
        SaveGame.Save();
    }
    #endregion

    #region 상점
    void PlayerInStore()
    {
        SnapToGrid();
        _playerState = PlayerState.INSTORE;
        SoundClips.Play(Sfx.Open);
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
    /// 강화나 낀 것(아이템, 맹파워)이 바뀐 뒤 능력치와 화면을 맞춘다. (씬의 뽑기 닫기 버튼도 이 메서드를 부른다)
    /// </summary>
    public void PassiveApply()
    {
        GameManager.Recalculate();

        // 적과 마주쳐 화면을 당기는 중에는 카메라 크기를 건드리지 않는다
        if (maincam != null && _defaultCameraSize > 0f && (_fieldCamera == null || !_fieldCamera.IsFocusing))
        {
            maincam.orthographicSize = FieldCameraSize;
        }

        if (_stateUI != null) _stateUI.UpdateStateText();
        if (_storeUI != null) _storeUI.UpdatePriceText();
    }
    #endregion

    #region 전투
    /// <summary>
    /// 적과 맞닿았다. 적이 몰랐으면 "기습"(내가 먼저), 이미 알아챈 상태였으면 이속이 높은 쪽이 먼저 때린다.
    /// 필드에서 서로 마주 보고 화면이 당겨진 뒤, 띠가 화면을 덮는 사이에 전투 화면으로 바뀐다.
    /// </summary>
    public void BeginEncounter(Enemy enemy)
    {
        BeginEncounter(enemy, Encounter.Natural);
    }

    /// <summary>정해진 방식으로 전투를 시작한다 (보스 칸의 도전, 이벤트에서 난 싸움).</summary>
    /// <param name="word">머리 위에 "들켰다!" 대신 띄울 말 (상자에 숨어 있던 적).</param>
    public void BeginEncounter(Enemy enemy, Encounter how, string word = null)
    {
        if (_playerState != PlayerState.IDLE || enemy == null) return;

        SnapToGrid();
        _playerState = PlayerState.BATTLE;
        _battleEnemy = enemy;
        _encounterWord = word;
        _start = how != Encounter.Natural ? how : enemy.IsAware ? Encounter.Caught : Encounter.Ambush;
        _enemyFirst = _start != Encounter.Ambush && GameBalance.EnemyStrikesFirst(_start == Encounter.Caught, enemy.Speed, GameManager.Speed);
        if (_start == Encounter.Ambush)
        {
            Profile.ReportAmbush();       // 기습으로 시작한 전투 (날쌩이의 해금 조건)
            Quests.Report(GameBalance.QuestAmbush);
        }
        _setting.StopCoinSpawn();
        _setting.ShowEnemySights(false);
        _prompt.SetVisible(false);

        _skillUI.SetEnemy(enemy, _enemyFirst, _start);
        enemy.OnEncounter(this, _enemyFirst);
        SaveGame.Save();        // 여기서부터는 꺼지면 도망친 것이다
        _PlayerBattle.Invoke();

        _intro = Intro.Field;
        EncounterIntro(enemy, _battleIntro.Begin(this)).Forget();
    }

    private async UniTaskVoid EncounterIntro(Enemy enemy, CancellationToken stop)
    {
        Vector3 me = new Vector3(GridX, 0f, GridZ);
        Vector3 foe = new Vector3(enemy.GridX, 0f, enemy.GridZ);
        Vector3 toFoe = foe - me;

        // 서로 마주 본다
        if (toFoe.sqrMagnitude > 0.01f) transform.DORotateQuaternion(Quaternion.LookRotation(toFoe), 0.1f).SetLink(gameObject);
        transform.DOPunchScale(new Vector3(0.3f * _fieldScale.x, 0f, 0.3f * _fieldScale.z), 0.35f, 6, 0.6f).SetLink(gameObject);

        // 글자는 상대가 없는 쪽에 띄운다 (필드 화면에서 위가 +z). 상대가 위에 있으면 아래로, 아니면 위로
        float markSide = toFoe.z > 0.5f ? -1f : 1f;
        Vector3 markPoint = new Vector3(0f, 1.2f, 1.05f * markSide);
        Vector3 wordPoint = new Vector3(0f, 1.2f, (markSide > 0f ? 2.1f : -2.0f));

        if (_start == Encounter.Caught && _enemyFirst)
        {
            // 들켰다: 내 머리 위에 느낌표
            Color red = new Color(1f, 0.25f, 0.25f, 1f);
            FloatingText.Spawn(me + markPoint, "!", 13f, 0.4f, 0.9f);
            FloatingText.Spawn(me + wordPoint, _encounterWord ?? "들켰다!", 6f, 0.25f, 0.9f);
            Fx.Play(Fx.Clip.Spark, me + Vector3.up * 0.4f, red, 1.8f);
        }
        else if (_start == Encounter.Caught)
        {
            // 들켰지만 내가 더 빠르다: 덤벼드는 적을 앞지른다
            FloatingText.Spawn(me + wordPoint, _encounterWord ?? "내가 먼저!", 6f, 0.25f, 0.9f);
            Fx.Icon(PixelArt.Boot, me + markPoint, 1.6f);
            Fx.Play(Fx.Clip.Spark, foe + Vector3.up * 0.4f, ThemeColor, 1.8f + enemy.BodyRadius);
        }
        else if (_start == Encounter.Challenge)
        {
            // 보스 칸에서 불러냈다: 보스가 으르렁댄다
            float foeSide = toFoe.z < -0.5f ? -1f : 1f;
            FloatingText.Spawn(foe + new Vector3(0f, 1.2f, (1.05f + enemy.BodyRadius) * foeSide), "!!", 12f, 0.4f, 0.9f);
            FloatingText.Spawn(me + wordPoint, "도전!", 6f, 0.25f, 0.9f);
            Fx.Play(Fx.Clip.Bolt, foe + Vector3.up * 1.2f, enemy.ThemeColor, 2.4f);
        }
        else
        {
            // 기습: 적이 놀란다
            // (적의 글자는 내가 없는 쪽: 내가 적의 위에 있으면 아래로)
            float foeSide = toFoe.z < -0.5f ? -1f : 1f;
            FloatingText.Spawn(foe + new Vector3(0f, 1.2f, (1.05f + enemy.BodyRadius) * foeSide), "?!", 12f, 0.4f, 0.9f);
            FloatingText.Spawn(me + wordPoint, "기습!", 6f, 0.25f, 0.9f);
            Fx.Play(Fx.Clip.Spark, foe + Vector3.up * 0.4f, ThemeColor, 1.8f + enemy.BodyRadius);
        }

        SoundClips.Play(Sfx.Encounter, 1f, enemy.IsBoss ? 0.8f : 1f);
        if (_fieldCamera != null)
        {
            _fieldCamera.Focus((me + foe) * 0.5f, Mathf.Min(FieldCameraSize, 3.1f + enemy.BodyRadius), 0.28f);
            _fieldCamera.Shake(0.16f, 0.28f);
        }

        await Waits.Seconds(enemy.IsBoss ? 0.7f : 0.45f, stop);

        _battleIntro.End(stop);
        StartTransition(enemy);
    }

    // 띠가 화면을 덮고, 덮인 사이에 전투 화면으로 바뀐다
    private void StartTransition(Enemy enemy)
    {
        _intro = Intro.Battle;

        if (enemy.IsBoss) SoundClips.instance.PlayBossBattleBgm();
        else SoundClips.instance.PlayBattleBgm();

        _battleEffect.Play(enemy, EnterBattleView, RestoreEffectCanvas);
    }

    /// <summary>전투에 들어가는 연출을 끝내고 바로 내(또는 적의) 차례로 넘어간다. 건너뛸 것이 없으면 false.</summary>
    public bool SkipBattleIntro()
    {
        if (_intro == Intro.None || _battleEnemy == null) return false;

        if (_intro == Intro.Field)
        {
            _battleIntro.Stop();
            StartTransition(_battleEnemy);
        }

        _battleEffect.Skip();
        _battleCamera.SkipIntro();
        _skillUI.SkipIntro();
        _intro = Intro.None;
        return true;
    }

    /// <summary>전투 카메라의 소개가 끝나 첫 차례가 시작됐다 (SkillUI 가 알려 준다).</summary>
    public void OnBattleIntroDone()
    {
        _intro = Intro.None;
    }

    // 화면이 띠로 덮인 순간: 두 캐릭터를 전투 자리에 세우고 전투 카메라로 바꾼다
    private void EnterBattleView()
    {
        Enemy enemy = _battleEnemy;

        exclamationMark.gameObject.SetActive(false);
        _trail.Clear();
        SnapToGrid();

        Vector3 playerPosition, enemyPosition;
        PlaceBattle(enemy, out playerPosition, out enemyPosition);

        Vector3 axis = enemyPosition - playerPosition;
        _actor.Begin(playerPosition + Vector3.up * GameBalance.PlayerBattleHeight, Quaternion.LookRotation(axis) * Quaternion.Euler(GameBalance.PlayerBattleTilt, 0f, 0f));
        enemy.EnterBattle(enemyPosition + Vector3.up * enemy.BattleHeight, playerPosition);
        _setting.ShowOnlyEnemy(enemy);

        _battleCamera.SetBackdrop(enemy.IsBoss);
        _battleCamera.Setup(_actor.BasePosition, enemy.Actor.BasePosition, enemy.IsBoss);
        _battleCamera.gameObject.SetActive(true);
        _battleCamera.DimFar(enemy.IsBoss);
        SetBattleCanvasCamera();
        if (_effectCanvas != null) _effectCanvas.worldCamera = _battleCam;   // 띠가 전투 화면 위에서 걷히도록
        if (_fieldCamera != null) _fieldCamera.Release(FieldCameraSize, 0f);

        float intro = _battleCamera.PlayIntro(BattleEffect.CoveredTime, enemy.IsBoss);
        _skillUI.ViewSkillUI(intro);
    }

    private void RestoreEffectCanvas()
    {
        if (_effectCanvas != null) _effectCanvas.worldCamera = maincam;
    }

    // 전투에서 서는 자리. 적이 있던 쪽으로 BattleDistance 만큼 떨어져 마주 선다. 벽에 박히면 둘 다 안쪽으로 당긴다
    private void PlaceBattle(Enemy enemy, out Vector3 playerPosition, out Vector3 enemyPosition)
    {
        Vector3 me = new Vector3(GridX, 0f, GridZ);
        float dx = enemy.GridX - GridX;
        float dz = enemy.GridZ - GridZ;

        Vector3 axis;
        if (Mathf.Abs(dx) >= Mathf.Abs(dz)) axis = new Vector3(dx >= 0f ? 1f : -1f, 0f, 0f);
        else axis = new Vector3(0f, 0f, dz >= 0f ? 1f : -1f);

        float limitX = Setting.CaveMaxX - 1 - enemy.BodyRadius;
        float limitZ = Setting.CaveMaxZ - 1 - enemy.BodyRadius;

        enemyPosition = me + axis * enemy.BattleDistance;
        enemyPosition.x = Mathf.Clamp(enemyPosition.x, -limitX, limitX);
        enemyPosition.z = Mathf.Clamp(enemyPosition.z, -limitZ, limitZ);
        playerPosition = enemyPosition - axis * enemy.BattleDistance;
    }

    /// <summary>싸우고 있고 아직 승부가 나지 않았는지. 이때 게임을 끄면 도망친 것이 된다 (<see cref="SaveGame"/>).</summary>
    public static bool IsFighting
    {
        get { return _playerState == PlayerState.BATTLE && instance != null && instance._skillUI.IsFighting; }
    }

    /// <summary>전투에서의 몸짓 (점프, 밀려남, 번쩍임).</summary>
    public BattleActor Actor
    {
        get { return _actor; }
    }

    /// <summary>회복 스킬: 두 번 깡충 뛰고 초록 십자가 떠오른다.</summary>
    public void PlayHeal()
    {
        _actor.HopTwice(0.45f);
        BattleFx.Heal(_actor.BasePosition);
    }

    /// <summary>전투가 끝났다(이겼거나 도망쳤다). 필드로 돌아간다.</summary>
    public void EndBattle()
    {
        EndBattleSettting(destroyCancellationToken).Forget();
    }

    private async UniTaskVoid EndBattleSettting(CancellationToken stop)
    {
        _skillUI.HideSkillUI();
        _battleCamera.SetIdle(false);
        await Waits.Seconds(0.42f, stop);

        _battleCamera.gameObject.SetActive(false);
        SetMainCanvasCamera();
        RestoreEffectCanvas();

        // 싸운 적은 없어지고 새 일반 적이 다른 곳에 나타난다 (보스는 그냥 사라진다). 나머지 적은 나를 잊고 순찰로 돌아간다
        _actor.End();
        transform.position = new Vector3(GridX, 0, GridZ);
        transform.rotation = Quaternion.Euler(new Vector3(0f, 180f, 0f));
        transform.localScale = _fieldScale;

        _setting.ShowOnlyEnemy(null);
        _setting.ReplaceEnemy(_battleEnemy);
        _battleEnemy = null;
        _setting.CalmEnemies(GridX, GridZ);
        _setting.ShowEnemySights(true);
        _prompt.SetVisible(true);
        SoundClips.instance.PlayFieldBgm();

        await Waits.Seconds(0.12f, stop);

        BattleSpeed.Apply(false);
        _playerState = PlayerState.IDLE;
        currentDelay = StepTime;
        _setting.StartGrace();
        _setting.RestartCoinSpawn();
        _stateUI.UpdateStateText();
        SaveGame.Save();
    }

    /// <summary>
    /// 쓰러지는 장면이 끝났다. 결과를 보여 준다. 죽으면 모든 것을 잃는다:
    /// "다시 하기" 를 누르면 씬을 다시 불러서 GameManager 가 새 판을 만든다 (해금·숙련 기록은 남는다)
    /// </summary>
    public void PlayerDead()
    {
        SaveGame.End();
        BattleSpeed.Apply(false);
        _skillUI.HideSkillUI();
        SoundClips.instance.FadeOutBgm(1.5f);

        ResultPanel.Instance.Open(_battleEnemy);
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
        Profile.ReportClear();      // 검은 맹그의 해금 조건
        PlayLog.EndRun(true, null);
        SaveGame.End();
        BattleSpeed.Apply(false);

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
