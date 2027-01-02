using System;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>마우스가 올라오고 나가는 것을 알려 준다. (단추가 아닌 그림에 설명을 붙일 때)</summary>
public class HoverAction : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    private Action _enter, _exit;

    public static void Attach(GameObject target, Action enter, Action exit)
    {
        HoverAction hover = target.AddComponent<HoverAction>();
        hover._enter = enter;
        hover._exit = exit;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        _enter();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        _exit();
    }
}
