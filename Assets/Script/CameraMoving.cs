using UnityEngine;

public class CameraMoving : MonoBehaviour
{
    public GameObject target = null;

    // 원본은 매 프레임 남은 거리의 12%씩 따라갔다(60프레임 기준). 프레임 수가 달라도 같은 속도가 되도록 시간으로 환산한다.
    private const float FollowPerFrameAt60 = 0.12f;

    void Update()
    {
        MovingCam();
    }

    void MovingCam()
    {
        Vector3 current = transform.position;
        Vector3 pos = target.transform.position;
        pos.y = current.y;
        float t = 1f - Mathf.Pow(1f - FollowPerFrameAt60, Time.deltaTime * 60f);
        transform.position = Vector3.Lerp(current, pos, t);
    }
}
