using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 바탕화면의 마우스. 게임 창 안을 가리키고 있으면 비켜서서 게임의 버튼이 마우스를 받게 한다.
/// 그 밖의 곳(제목 줄, 다른 창, 바탕)을 누르고 있는 동안에는 게임을 멈춘다 (창을 옮기는 클릭이 패링으로 먹지 않게).
/// </summary>
public class DesktopRaycaster : GraphicRaycaster
{
    private readonly List<RaycastResult> _hits = new List<RaycastResult>();
    private RetroDesktop _desktop;

    public override void Raycast(PointerEventData eventData, List<RaycastResult> resultAppendList)
    {
        _hits.Clear();
        base.Raycast(eventData, _hits);
        if (_hits.Count == 0) return;

        if (_desktop == null) _desktop = GetComponent<RetroDesktop>();
        if (_desktop != null)
        {
            if (_desktop.PassesToGame(_hits[0].gameObject)) return;
            if (Input.GetMouseButtonDown(0)) _desktop.HoldWhilePressed();
        }
        resultAppendList.AddRange(_hits);
    }
}
