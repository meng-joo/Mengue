using UnityEngine;

// 씬(MainGame)의 오브젝트에 붙어 있어 컴포넌트와 level 값은 그대로 둔다.
// (예전에는 스페이스 키를 누르면 경험치 계산 결과를 콘솔에 찍는 테스트 코드가 들어 있었다)
public class Store : MonoBehaviour
{
    [Range(0, 100)]
    public int level;
}
