using UnityEngine;

/// <summary>
/// 새 게임을 시작할 때의 플레이어 값. (Assets/So/PlayerDataSO)
/// 실행 중에는 이 에셋을 고치지 않는다. 진행 중의 값은 GameManager.Run 과 GameManager 의 계산 결과를 쓴다.
/// </summary>
[CreateAssetMenu(menuName = "SO/PlayerDataSO")]
public class PlayerDataSO : ScriptableObject
{
    public int playerAttack = 3;
    public int playerHealth = 20;
    public int playerDefence = 3;
    [Tooltip("동굴에서 걷는 빠르기. 적보다 높으면 전투에서 먼저 때린다")]
    public int playerSpeed = 10;
    [Tooltip("시작할 때 가진 돈")]
    public int currentMoney = 30;
    public int moneyValue = 1;
}
