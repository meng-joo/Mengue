using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>정보창의 맹파워 칸 하나. 마우스를 올리면 그 맹파워의 설명을 보여 준다.</summary>
public class PassiveButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public RandomItemValue itemData = null;
    /// <summary>이 칸에 낀 맹파워의 번호. 비어 있으면 -1. (RandomGacha.RefreshEquipped 가 넣는다)</summary>
    public int itemIndex = -1;
    RandomGacha randomGacha;

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (itemIndex < 0 || randomGacha == null) return;
        randomGacha.skillExplanText.gameObject.SetActive(true);
        randomGacha.skillExplanText.text = $"[{randomGacha.items[itemIndex].skillName}]\n{randomGacha.Describe(itemIndex)}";
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (randomGacha == null) return;
        randomGacha.skillExplanText.gameObject.SetActive(false);
    }

    void Awake()
    {
        randomGacha = transform.parent.GetComponent<RandomGacha>();
    }
}
