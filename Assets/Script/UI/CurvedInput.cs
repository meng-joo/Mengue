using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// 휘어 보이는 화면에서 마우스가 보이는 대로 눌리게 한다. 바탕화면에는 렌즈 왜곡이 걸려서, 구석의 작은 단추는
/// 보이는 자리와 실제 자리가 20픽셀 넘게 어긋난다 (창의 X 를 눌러도 눌리지 않았다). 씬마다 있는 EventSystem 에 RetroDesktop 이 붙인다.
/// </summary>
public class CurvedInput : BaseInput
{
    public override Vector2 mousePosition
    {
        get
        {
            Vector2 seen = Input.mousePosition;
            return RetroDesktop.Instance != null ? RetroDesktop.Instance.Straighten(seen) : seen;
        }
    }
}
