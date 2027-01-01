using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 인벤토리의 칸 하나 (장착 칸이나 보관함 칸). 누르기·끌기·마우스 올리기를 <see cref="InventoryUI"/> 에 알린다.
/// EventTrigger 를 쓰면 끌기를 가로채서 누르기가 취소되므로 필요한 것만 직접 받는다.
/// </summary>
public class ItemSlot : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    /// <summary>장착 칸이면 true, 보관함 칸이면 false.</summary>
    public bool Equip { get; private set; }
    public int Index { get; private set; }

    public Image Frame { get; private set; }
    public Image Fill { get; private set; }
    public Image Icon { get; private set; }

    private InventoryUI _owner;

    public void Setup(InventoryUI owner, bool equip, int index, Image frame, Image fill, Image icon)
    {
        _owner = owner;
        Equip = equip;
        Index = index;
        Frame = frame;
        Fill = fill;
        Icon = icon;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        _owner.OnHover(this, true);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        _owner.OnHover(this, false);
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left || eventData.dragging) return;     // 끌다가 같은 칸에 놓은 것은 누른 것이 아니다
        _owner.OnClick(this);
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Left) _owner.BeginDrag(this, eventData);
    }

    public void OnDrag(PointerEventData eventData)
    {
        _owner.Drag(eventData);
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        _owner.EndDrag(eventData);
    }
}
