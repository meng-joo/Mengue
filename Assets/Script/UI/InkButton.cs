using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 흑백 단추의 모습. 게임 안의 단추는 모두 이것으로 상태를 보여 준다 (색이나 흐림을 쓰지 않는다).
///  - 평소: 검은 바탕, 흰 글자
///  - 마우스를 올렸거나(<see cref="_hover"/>) 골라져 있다(<see cref="Picked"/>): 흰 바탕, 검은 글자
///  - 지금 쓸 수 없다(<see cref="Off"/>): 점선 테두리. 마우스를 올려도 뒤집히지 않는다
/// 안의 글자는 흰색/검은색을 이 스크립트가 정하므로 다른 곳에서 색을 바꾸지 않는다. 씬에 있던 단추에는 씬이 열릴 때 붙는다 (<see cref="AttachAll"/>).
/// </summary>
public class InkButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    // 이 단추를 베껴 만든 것(상점의 이속 칸)에도 연결이 남게 저장되는 칸으로 둔다
    [SerializeField] private Image _frame;
    [SerializeField] private Sprite _solid;
    [SerializeField] private Image.Type _solidType;
    [SerializeField] private Image _fill;
    [SerializeField] private List<Graphic> _inks = new List<Graphic>();     // 바탕이 뒤집힐 때 함께 뒤집히는 것 (글자, 바탕이 비어 있는 흰 그림)
    private bool _hover, _picked, _off;

    /// <summary>그 단추에 붙인다. 이미 붙어 있으면 그것을 돌려준다.</summary>
    public static InkButton Attach(Image frame)
    {
        InkButton ink = frame.GetComponent<InkButton>();
        if (ink != null) return ink;

        ink = frame.gameObject.AddComponent<InkButton>();
        ink._frame = frame;
        ink._solid = frame.sprite;
        ink._solidType = frame.type;
        frame.color = Color.white;

        // 뒤집힌 바탕. 테두리의 흰 선과 한 점 떨어져 있다
        ink._fill = UiKit.NewImage("Ink", frame.transform, Color.white);
        ink._fill.transform.SetAsFirstSibling();
        float inset = frame.sprite != null ? Mathf.Max(3f, frame.sprite.border.x) * UiKit.Dot : UiKit.Dot * 2f;
        UiKit.Stretch(ink._fill.rectTransform, inset);

        Selectable selectable = frame.GetComponent<Selectable>();
        if (selectable != null) selectable.transition = Selectable.Transition.None;
        ink.Collect();
        return ink;
    }

    /// <summary>지금 씬의 단추들에 붙인다. 테두리 그림이 있는 것만이고, 그림 자체가 단추인 것(닫기, 가방)은 그대로 둔다.</summary>
    public static void AttachAll()
    {
        if (UiArt.Instance == null) return;
        Button[] buttons = FindObjectsByType<Button>(FindObjectsInactive.Include);
        for (int i = 0; i < buttons.Length; i++)
        {
            Image image = buttons[i].targetGraphic as Image;
            if (image == null || image.gameObject != buttons[i].gameObject) continue;
            if (UiArt.Instance.IsFrame(image.sprite)) Attach(image);
            else buttons[i].transition = Selectable.Transition.None;
        }
    }

    /// <summary>안에 있는 글자를 모두 맡는다. (글자를 더 넣은 뒤에 다시 부른다)</summary>
    public InkButton Collect()
    {
        TMP_Text[] texts = GetComponentsInChildren<TMP_Text>(true);
        for (int i = 0; i < texts.Length; i++)
        {
            texts[i].enableVertexGradient = false;
            if (!_inks.Contains(texts[i])) _inks.Add(texts[i]);
        }
        Apply();
        return this;
    }

    /// <summary>뒤집지 않는다. 단추의 안이 아니라 옆에 놓인 글자 (상점의 값). 뒤집으면 검은 바탕 위의 검은 글자가 된다.</summary>
    public InkButton Leave(Graphic graphic)
    {
        if (graphic != null && _inks.Remove(graphic)) graphic.color = Color.white;
        return this;
    }

    /// <summary>바탕이 비어 있는 흰 그림도 함께 뒤집는다.</summary>
    public InkButton Add(Graphic graphic)
    {
        if (graphic != null && !_inks.Contains(graphic)) _inks.Add(graphic);
        Apply();
        return this;
    }

    /// <summary>골라져 있는지.</summary>
    public bool Picked
    {
        get { return _picked; }
        set { if (_picked != value) { _picked = value; Apply(); } }
    }

    /// <summary>지금 쓸 수 없는지.</summary>
    public bool Off
    {
        get { return _off; }
        set { if (_off != value) { _off = value; Apply(); } }
    }

    /// <summary>마우스가 올라가 있는지.</summary>
    public bool Hovering
    {
        get { return _hover; }
    }

    /// <summary>마우스를 올려도 뒤집히지 않는다 (키보드로도 고르는 목록. 고른 줄만 뒤집혀야 한다).</summary>
    public bool PickedOnly { get; set; }

    /// <summary>뒤집혀 있는지 (흰 바탕).</summary>
    public bool IsHot
    {
        get { return _picked || (_hover && !_off && !PickedOnly); }
    }

    private void Apply()
    {
        bool hot = IsHot;
        _fill.enabled = hot;
        for (int i = 0; i < _inks.Count; i++)
        {
            if (_inks[i] != null) _inks[i].color = hot ? Color.black : Color.white;
        }

        Sprite sprite = _off ? UiKit.Dash : _solid;
        if (_frame.sprite == sprite) return;
        _frame.sprite = sprite;
        _frame.type = _off ? Image.Type.Tiled : _solidType;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        _hover = true;
        Apply();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        _hover = false;
        Apply();
    }

    private void OnDisable()
    {
        if (!_hover) return;
        _hover = false;
        Apply();
    }
}
