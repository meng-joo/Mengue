using System;

/// <summary>
/// 이어하기용 저장 내용. JSON 한 덩어리로 저장된다. (SaveGame 참고)
/// </summary>
[Serializable]
public class SaveData
{
    public int version;

    #region 플레이어
    public int money;
    public int moneyValue;
    public int attack;
    public int currentAttack;
    public int health;
    public int addHealth;
    public int currentHealth;
    public int defence;
    public int currentDefence;
    #endregion

    #region 적, 보스
    public int enemyAttack;
    public int enemyHealth;
    public int enemyCurrentHealth;
    public int enemyDefence;
    public int enemyMoney;
    public int bossAttack;
    public int bossHealth;
    public int bossCurrentHealth;
    public int bossDefence;
    public int bossMoney;
    #endregion

    #region 패시브
    public int passive100m;
    public bool damageBlock;
    public bool critical;
    public bool bubble;
    public bool midas;
    public bool poison;
    public bool reflect;
    public bool david;
    public bool blood;
    public bool demiGod;
    public bool theKing;

    /// <summary>뽑은 패시브 아이템. RandomGacha.items의 번호를 뽑은 순서대로 담는다.</summary>
    public int[] items;
    #endregion

    #region 상점, 스킬
    public int[] upgradePrice;
    public int[] upgradeLevel;
    public int sale;

    public int[] skillCount;
    public int skillLimit;
    public int runValue;
    #endregion

    #region 패시브가 바꿔 놓는 그 밖의 값
    public float coinSpawnDelay;
    public int maxCoinCount;
    public float cameraSize;
    #endregion
}
