using UnityEngine;

public abstract class Moving : MonoBehaviour
{
    public static int currentMoney = 200000;
    public static int moneyValue = 1;

    #region 플레이어의 공격력, 피, 방어력
    public static int playerAttack = 3;
    public static int playerCurrentAttack = playerAttack;
    public static int playerHealth = 20;
    public static int playerAddHealth = playerHealth;
    public static int playerCurrentHealth = playerHealth;
    public static int playerDefence = 3;
    public static int playerCurrentDefence = playerDefence;
    #endregion

    #region 적의 공격력, 피, 방어력
    public static int enemyAttack = 3;
    public static int enemyHealth = 17;
    public static int enemycurrnetHealth = enemyHealth;
    public static int enemyDefence = 2;
    public static int enemyMoney = 3;
    #endregion

    #region 보스 공격력, 피, 방어력
    public static int bossAttack = 11;
    public static int bossHealth = 72;
    public static int bosscurrnetHealth = bossHealth;
    public static int bossDefence = 10;
    public static int bossMoney = 18;
    #endregion

    public static bool _isPlayerTurn = true;

    public bool _canEnemyMove = true;
    public static bool _isGacha = false, _isStoresetting = false;

    protected static int passive_100m = 1;

    protected static bool demageBlock = false;

    #region 패시브 아이템 불체크
    public static bool passive_Critical = false;
    public static bool passive_Bouble = false;
    public static bool passive_Midas = false;
    public static bool passive_Poison = false;
    public static bool passive_Reflect = false;
    public static bool passive_David = false;
    public static bool passive_Boold = false;
    public static bool passive_DemiGod = false;
    public static bool passive_TheKing = false;
    #endregion

    public enum PlayerState
    {
        IDLE,
        MOVING,
        BATTLE,
        INSTORE,
        INSETTING
    }

    public static PlayerState _playerState = PlayerState.INSETTING;

    #region 정적 상태 초기화
    /// <summary>
    /// 게임 전체가 공유하는 정적 값을 처음 값으로 되돌린다. 처음 값은 여기 한 곳에서만 관리한다.
    /// 플레이 시작 시 자동으로 한 번 불린다. (에디터에서 도메인 리로드를 꺼도 이전 플레이의 값이 남지 않게)
    /// </summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    public static void ResetStatics()
    {
        currentMoney = 200000;
        moneyValue = 1;

        playerAttack = 3;
        playerCurrentAttack = playerAttack;
        playerHealth = 20;
        playerAddHealth = playerHealth;
        playerCurrentHealth = playerHealth;
        playerDefence = 3;
        playerCurrentDefence = playerDefence;

        enemyAttack = 3;
        enemyHealth = 17;
        enemycurrnetHealth = enemyHealth;
        enemyDefence = 2;
        enemyMoney = 3;

        bossAttack = 11;
        bossHealth = 72;
        bosscurrnetHealth = bossHealth;
        bossDefence = 10;
        bossMoney = 18;

        _isPlayerTurn = true;
        _isGacha = false;
        _isStoresetting = false;
        passive_100m = 1;
        demageBlock = false;

        passive_Critical = false;
        passive_Bouble = false;
        passive_Midas = false;
        passive_Poison = false;
        passive_Reflect = false;
        passive_David = false;
        passive_Boold = false;
        passive_DemiGod = false;
        passive_TheKing = false;

        _playerState = PlayerState.INSETTING;
    }
    #endregion

    #region 저장·이어하기
    /// <summary>이어하기에 필요한 정적 값을 저장 내용에 적는다.</summary>
    public static void WriteTo(SaveData data)
    {
        data.money = currentMoney;
        data.moneyValue = moneyValue;

        data.attack = playerAttack;
        data.currentAttack = playerCurrentAttack;
        data.health = playerHealth;
        data.addHealth = playerAddHealth;
        data.currentHealth = playerCurrentHealth;
        data.defence = playerDefence;
        data.currentDefence = playerCurrentDefence;

        data.enemyAttack = enemyAttack;
        data.enemyHealth = enemyHealth;
        data.enemyCurrentHealth = enemycurrnetHealth;
        data.enemyDefence = enemyDefence;
        data.enemyMoney = enemyMoney;

        data.bossAttack = bossAttack;
        data.bossHealth = bossHealth;
        data.bossCurrentHealth = bosscurrnetHealth;
        data.bossDefence = bossDefence;
        data.bossMoney = bossMoney;

        data.passive100m = passive_100m;
        data.damageBlock = demageBlock;

        data.critical = passive_Critical;
        data.bubble = passive_Bouble;
        data.midas = passive_Midas;
        data.poison = passive_Poison;
        data.reflect = passive_Reflect;
        data.david = passive_David;
        data.blood = passive_Boold;
        data.demiGod = passive_DemiGod;
        data.theKing = passive_TheKing;
    }

    /// <summary>저장 내용으로 정적 값을 되돌린다. 나머지(차례, 상태 등)는 게임을 막 켰을 때의 값으로 맞춘다.</summary>
    public static void ReadFrom(SaveData data)
    {
        ResetStatics();

        currentMoney = data.money;
        moneyValue = data.moneyValue;

        playerAttack = data.attack;
        playerCurrentAttack = data.currentAttack;
        playerHealth = data.health;
        playerAddHealth = data.addHealth;
        playerCurrentHealth = data.currentHealth;
        playerDefence = data.defence;
        playerCurrentDefence = data.currentDefence;

        enemyAttack = data.enemyAttack;
        enemyHealth = data.enemyHealth;
        enemycurrnetHealth = data.enemyCurrentHealth;
        enemyDefence = data.enemyDefence;
        enemyMoney = data.enemyMoney;

        bossAttack = data.bossAttack;
        bossHealth = data.bossHealth;
        bosscurrnetHealth = data.bossCurrentHealth;
        bossDefence = data.bossDefence;
        bossMoney = data.bossMoney;

        passive_100m = data.passive100m;
        demageBlock = data.damageBlock;

        passive_Critical = data.critical;
        passive_Bouble = data.bubble;
        passive_Midas = data.midas;
        passive_Poison = data.poison;
        passive_Reflect = data.reflect;
        passive_David = data.david;
        passive_Boold = data.blood;
        passive_DemiGod = data.demiGod;
        passive_TheKing = data.theKing;
    }
    #endregion

    protected virtual void Update()
    {
        if (PauseMenu.IsOpen) return;

        Move();
    }

    protected virtual void Move()
    {
        if (_playerState == PlayerState.IDLE)
        {
            if (Input.GetKeyDown(KeyCode.W) ||
                Input.GetKeyDown(KeyCode.A) ||
                Input.GetKeyDown(KeyCode.S) ||
                Input.GetKeyDown(KeyCode.D) ||
                Input.GetKeyDown(KeyCode.DownArrow) ||
                Input.GetKeyDown(KeyCode.UpArrow) ||
                Input.GetKeyDown(KeyCode.LeftArrow) ||
                Input.GetKeyDown(KeyCode.RightArrow))
            {
                if (_canEnemyMove)
                {
                    _canEnemyMove = false;
                    InputEnemyMovingKey();
                }
                InputPlayerMovingKey();
                SoundClips.instance.MoveSound();
            }
        }
    }

    protected virtual void InputPlayerMovingKey()
    {
        //흐헤헤
    }

    protected virtual void InputEnemyMovingKey()
    {
        //흐헤헤
    }
}
