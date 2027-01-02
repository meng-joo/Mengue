using System;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>마우스 오른쪽 단추로 누른 것을 알려 준다. 단추에 붙여도 왼쪽으로 누르는 것과 섞이지 않는다.</summary>
public class RightClick : MonoBehaviour, IPointerClickHandler
{
    private Action _onClick;

    public static void Attach(GameObject target, Action onClick)
    {
        target.AddComponent<RightClick>()._onClick = onClick;
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Right) _onClick();
    }
}
