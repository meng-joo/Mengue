using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class ExitButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public Image whiteXImage = null;

    // 지금 돌고 있는 밝아짐/어두워짐. 새로 시작할 때 앞의 것을 멈춰서 둘이 겹쳐 깜빡이거나 밝은 채로 남지 않게 한다.
    private readonly TaskSlot _fade = new TaskSlot();

    public void OnPointerEnter(PointerEventData eventData)
    {
        EnterX(_fade.Begin(this)).Forget();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        ExitX(_fade.Begin(this)).Forget();
    }

    private async UniTaskVoid EnterX(CancellationToken stop)
    {
        Color al = whiteXImage.color;
        float wait = 0f;

        while (al.a <= 1)
        {
            al.a += 0.2f;
            whiteXImage.color = al;
            wait += Pace.OneFrame;
            while (wait > Pace.Epsilon) { await Waits.Frame(stop); wait -= Time.deltaTime; }
        }
        _fade.End(stop);
    }

    private async UniTaskVoid ExitX(CancellationToken stop)
    {
        Color al = whiteXImage.color;
        float wait = 0f;

        while (al.a >= 0)
        {
            al.a -= 0.2f;
            whiteXImage.color = al;
            wait += Pace.OneFrame;
            while (wait > Pace.Epsilon) { await Waits.Frame(stop); wait -= Time.deltaTime; }
        }
        _fade.End(stop);
    }
}
