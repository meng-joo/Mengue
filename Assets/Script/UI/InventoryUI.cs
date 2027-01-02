using System;
using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 인벤토리 화면. 뽑은 아이템(보관함)과 장착 칸 5개를 보여 주고 바꿔 낄 수 있다. 상점과 Tab 창의 가방에서 연다.
/// 씬의 HomeCanvas/HomeImage(이름·초상화·Stat 이 있는 판) 위에, 처음 열 때 칸들을 코드로 만든다.
///  - 끌기: 보관함 → 장착 칸(끼우기, 차 있으면 교체) / 장착 칸 → 보관함(빼기) / 장착 칸 → 장착 칸(자리 바꾸기)
///  - 누르기: 보관함의 아이템은 빈 장착 칸에 바로 끼운다. 빈 칸이 없으면 골라 두고, 바꿀 장착 칸을 누른다.
///    장착 칸을 누르면 골라 둔 아이템과 교체하거나, 골라 둔 것이 없으면 뺀다
/// 뺀 아이템은 늘 보관함의 맨 뒤로 간다 (나머지의 순서가 바뀌지 않게)
/// </summary>
public class InventoryUI : MonoBehaviour
{
    #region 배치 (판의 가운데가 0)
    private const float Width = 1240f;
    private const float Height = 790f;
    private const int StorageColumns = 7;
    private const int StorageRows = 3;
    private const float IconSize = 96f;         // 아이템 그림 32점 x 3
    private const float SlotSize = IconSize + 12f;
    private const float SlotStep = SlotSize + 9f;
    private const float RightX = 168f;          // 장착 칸과 보관함의 가운데
    private const float LeftX = -430f;          // 이름, 초상화, 능력치의 가운데
    #endregion

    private static readonly Color Border = new Color(0.62f, 0.62f, 0.66f, 1f);
    private static readonly Color Gold = new Color(1f, 0.82f, 0.32f, 1f);
    private static readonly Color Pale = new Color(0.75f, 0.75f, 0.78f, 1f);
    private static readonly Color SlotFill = new Color(0f, 0f, 0f, 0f);
    private static readonly Color SlotHot = new Color(0.24f, 0.2f, 0.08f, 1f);

    /// <summary>인벤토리가 떠 있는지.</summary>
    public static bool IsShown { get; private set; }

    private RandomGacha _gacha;
    private GameObject _dim;                    // 뒤를 어둡게 덮고 클릭을 막는다

    private ItemSlot[] _equip;
    private ItemSlot[] _storage;
    private int[] _storageItems;                // 보관함 칸마다 들어 있는 아이템 번호 (-1: 빈 칸)
    private RectTransform _storageArea;
    private Image _storageFrame;

    private TextMeshProUGUI _equipTitle;
    private TextMeshProUGUI _statText;
    private TextMeshProUGUI _nameText;
    private Image _portrait;
    private Sprite _myPicture;                  // 씬에 있는 초상화 (맹그)
    private TextMeshProUGUI _detailName;
    private TextMeshProUGUI _detailText;
    private TextMeshProUGUI _hintText;

    private int _selected = -1;                 // 보관함에서 골라 둔 아이템 번호
    private ItemSlot _hovered;                  // 마우스가 올라가 있는 칸

    // 끌기
    private ItemSlot _dragFrom;
    private int _dragItem = -1;
    private Image _ghost;                       // 마우스를 따라다니는 그림

    private Action _onClosed;                   // Tab 창에서 열었을 때만 있다 (상점에서는 상점이 닫는다)

    public bool IsOpen
    {
        get { return gameObject.activeSelf; }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        IsShown = false;
    }

    /// <summary>씬의 HomeCanvas/HomeImage 에 인벤토리를 만든다. 그 오브젝트가 없으면 null.</summary>
    public static InventoryUI Create(RandomGacha gacha, Sprite closeSprite)
    {
        GameObject canvasObject = GameObject.Find("HomeCanvas");
        if (canvasObject == null) return null;

        Transform panel = canvasObject.transform.Find("HomeImage");
        if (panel == null) return null;

        // 이 캔버스만 고정 픽셀 크기로 돼 있다. 다른 화면들처럼 1920x1080 기준으로 맞춘다
        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        if (scaler != null)
        {
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0f;
        }

        Canvas canvas = canvasObject.GetComponent<Canvas>();
        if (canvas != null && canvas.worldCamera == null) canvas.worldCamera = Camera.main;

        InventoryUI ui = panel.gameObject.AddComponent<InventoryUI>();
        ui.Build(gacha, closeSprite);
        return ui;
    }

    #region 화면 만들기
    private void Build(RandomGacha gacha, Sprite closeSprite)
    {
        _gacha = gacha;

        RectTransform panel = (RectTransform)transform;
        panel.sizeDelta = new Vector2(Width, Height);
        panel.anchoredPosition = new Vector2(0f, -36f);

        Image dim = UiKit.NewImage("InventoryDim", transform.parent, new Color(0f, 0f, 0f, 0.7f));
        UiKit.Stretch(dim.rectTransform);
        dim.raycastTarget = true;
        dim.transform.SetSiblingIndex(transform.GetSiblingIndex());
        _dim = dim.gameObject;

        // 왼쪽: 씬에 있던 이름, 초상화, 능력치
        _nameText = FindText("Name");
        if (_nameText != null)
        {
            UiKit.UseGameFont(_nameText);
            _nameText.enableAutoSizing = false;
            _nameText.fontSize = 26f;
            _nameText.alignment = TextAlignmentOptions.Center;
            _nameText.textWrappingMode = TextWrappingModes.NoWrap;
            PlaceCenter(_nameText.rectTransform, LeftX, 322f, 300f, 40f);
        }

        Transform portrait = transform.Find("PlayerImage");
        if (portrait != null) _portrait = portrait.GetComponent<Image>();
        if (_portrait != null)
        {
            _myPicture = _portrait.sprite;
            PlaceCenter(_portrait.rectTransform, LeftX, 240f, 96f, 96f);
        }

        _statText = FindText("Stat");
        if (_statText != null)
        {
            UiKit.UseGameFont(_statText);
            _statText.enableAutoSizing = false;
            _statText.fontSize = 21f;
            _statText.lineSpacing = 34f;
            _statText.richText = true;
            _statText.alignment = TextAlignmentOptions.TopLeft;
            _statText.textWrappingMode = TextWrappingModes.NoWrap;
            PlaceCenter(_statText.rectTransform, LeftX, 30f, 230f, 260f);
        }

        // 오른쪽 위: 장착 칸
        _equipTitle = NewText("EquipTitle", RightX, 342f, 600f, 34f, 22f, Color.white);
        int slots = GameBalance.EquipSlotCount;
        _equip = new ItemSlot[slots];
        for (int i = 0; i < slots; i++) _equip[i] = NewSlot(true, i, RightX + (i - (slots - 1) * 0.5f) * SlotStep, 262f);

        // 오른쪽 가운데: 보관함. 이 판 안의 어디에 놓아도 장착이 풀린다
        NewText("StorageTitle", RightX, 180f, 600f, 34f, 22f, Color.white).text = "가방";
        float areaWidth = StorageColumns * SlotStep + 21f;
        float areaHeight = StorageRows * SlotStep + 21f;
        float areaY = 156f - areaHeight * 0.5f;
        RectTransform inside;
        _storageFrame = UiKit.NewFrame("StorageArea", transform, UiArt.Instance.frame, Color.white, out inside);
        _storageArea = _storageFrame.rectTransform;
        PlaceCenter(_storageArea, RightX, areaY, areaWidth, areaHeight);

        int storage = StorageColumns * StorageRows;
        _storage = new ItemSlot[storage];
        _storageItems = new int[storage];
        for (int i = 0; i < storage; i++)
        {
            float x = RightX + (i % StorageColumns - (StorageColumns - 1) * 0.5f) * SlotStep;
            float y = areaY - (i / StorageColumns - (StorageRows - 1) * 0.5f) * SlotStep;
            _storage[i] = NewSlot(false, i, x, y);
            _storageItems[i] = -1;
        }

        // 아래: 설명
        float below = areaY - areaHeight * 0.5f;
        _detailName = NewText("DetailName", RightX, below - 30f, 820f, 34f, 22f, Color.white);
        _detailText = NewText("DetailText", RightX, below - 74f, 820f, 50f, 19f, Pale);
        _detailText.textWrappingMode = TextWrappingModes.Normal;
        _hintText = NewText("Hint", RightX, below - 122f, 820f, 28f, 16f, new Color(0.6f, 0.6f, 0.65f, 1f));

        _ghost = UiKit.NewImage("DragIcon", transform, new Color(1f, 1f, 1f, 0.9f));
        _ghost.rectTransform.sizeDelta = new Vector2(IconSize, IconSize);
        _ghost.gameObject.SetActive(false);

        // 닫기
        Image close = UiKit.NewImage("CloseButton", transform, Color.white, closeSprite);
        close.raycastTarget = true;
        PlaceCenter(close.rectTransform, Width * 0.5f - 52f, Height * 0.5f - 52f, 48f, 48f);
        Button closeButton = close.gameObject.AddComponent<Button>();
        closeButton.targetGraphic = close;
        UiJuice.Attach(closeButton);
        closeButton.onClick.AddListener(Close);
        _ghost.transform.SetAsLastSibling();
    }

    private TextMeshProUGUI FindText(string childName)
    {
        Transform child = transform.Find(childName);
        return child != null ? child.GetComponent<TextMeshProUGUI>() : null;
    }

    private static void PlaceCenter(RectTransform rect, float x, float y, float width, float height)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(x, y);
        rect.sizeDelta = new Vector2(width, height);
    }

    private TextMeshProUGUI NewText(string objectName, float x, float y, float width, float height, float size, Color color)
    {
        TextMeshProUGUI text = UiKit.NewText(objectName, transform, "", size, color, TextAlignmentOptions.Center);
        text.richText = true;
        PlaceCenter(text.rectTransform, x, y, width, height);
        return text;
    }

    private ItemSlot NewSlot(bool equip, int index, float x, float y)
    {
        RectTransform inside;
        Image frame = UiKit.NewFrame((equip ? "EquipSlot_" : "StorageSlot_") + index, transform, UiArt.Instance.frame, Border, out inside);
        frame.raycastTarget = true;
        PlaceCenter(frame.rectTransform, x, y, SlotSize, SlotSize);

        Image fill = UiKit.NewImage("Fill", inside, SlotFill);
        UiKit.Stretch(fill.rectTransform);
        Image icon = UiKit.NewImage("Icon", inside, Color.white);
        icon.rectTransform.sizeDelta = new Vector2(IconSize, IconSize);

        // 손맛(올리면 커지고 누르면 움츠린다)만 쓰는 단추. 누르기는 ItemSlot 이 받는다
        Button button = frame.gameObject.AddComponent<Button>();
        button.transition = Selectable.Transition.None;
        UiJuice.Attach(button);

        ItemSlot slot = frame.gameObject.AddComponent<ItemSlot>();
        slot.Setup(this, equip, index, frame, fill, icon);
        return slot;
    }
    #endregion

    #region 열기, 닫기
    /// <summary>onClosed: 닫힌 뒤에 부를 것 (Tab 창에서 열 때). 이때는 Esc 와 Tab 을 이 화면이 받아 스스로 닫는다.</summary>
    public void Open(Action onClosed = null)
    {
        _onClosed = onClosed;
        _selected = -1;
        _hovered = null;
        IsShown = true;
        SoundClips.Play(Sfx.Open);
        _dim.SetActive(true);
        gameObject.SetActive(true);
        Refresh();

        transform.DOKill();
        transform.localScale = Vector3.one * 0.92f;
        transform.DOScale(1f, 0.18f).SetEase(Ease.OutBack).SetLink(gameObject);
    }

    public void Close()
    {
        StopDrag();
        if (IsShown) SoundClips.Play(Sfx.Close);
        IsShown = false;
        transform.DOKill();
        transform.localScale = Vector3.one;
        _dim.SetActive(false);
        gameObject.SetActive(false);

        Action onClosed = _onClosed;
        _onClosed = null;
        if (onClosed != null) onClosed();
        if (PlayerBehave.instance != null) SaveGame.Save();
    }

    private void OnDestroy()
    {
        IsShown = false;
    }

    private void Update()
    {
        if (PauseMenu.IsOpen || _onClosed == null) return;

        if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Tab))
        {
            GameInput.MarkEscapeUsed();
            Close();
        }
    }
    #endregion

    #region 누르기
    /// <summary>그 칸에 든 아이템 번호. 비어 있으면 -1.</summary>
    public int ItemOf(ItemSlot slot)
    {
        if (slot == null) return -1;
        return slot.Equip ? GameManager.Run.equipped[slot.Index] : _storageItems[slot.Index];
    }

    public void OnHover(ItemSlot slot, bool enter)
    {
        if (enter) _hovered = slot;
        else if (_hovered == slot) _hovered = null;
        RefreshDetail();
    }

    public void OnClick(ItemSlot slot)
    {
        RunData run = GameManager.Run;
        int item = ItemOf(slot);

        if (slot.Equip)
        {
            if (_selected < 0 && item < 0) return;
            run.equipped[slot.Index] = _selected;       // 골라 둔 것이 없으면 -1: 뺀다
            SendToEnd(item);
            Apply(_selected >= 0);
            return;
        }

        if (item < 0) return;
        int free = run.FirstFreeSlot();
        if (free >= 0)
        {
            run.equipped[free] = item;
            Apply(true);
            return;
        }

        // 빈 칸이 없으면 골라 두고, 바꿀 장착 칸을 누르게 한다
        SoundClips.Play(Sfx.Pick);
        _selected = _selected == item ? -1 : item;
        Refresh();
    }

    // 빠진 아이템은 가방의 맨 뒤로 보낸다. 뽑은 순서의 제자리로 돌아가면 뒤의 아이템들이 한 칸씩 밀려서 늘 자리가 바뀐다
    private static void SendToEnd(int item)
    {
        List<int> owned = GameManager.Run.ownedItems;
        if (item >= 0 && owned.Remove(item)) owned.Add(item);
    }

    // 장착이 바뀌었다: 능력치를 다시 계산하고 화면들을 맞춘다
    private void Apply(bool equipped)
    {
        SoundClips.Play(equipped ? Sfx.Equip : Sfx.Unequip);
        _selected = -1;
        if (PlayerBehave.instance != null) PlayerBehave.instance.PassiveApply();
        else GameManager.Recalculate();

        _gacha.RefreshEquipped();
        Refresh();
    }
    #endregion

    #region 끌기
    public void BeginDrag(ItemSlot slot, PointerEventData eventData)
    {
        int item = ItemOf(slot);
        if (item < 0) return;

        _dragFrom = slot;
        _dragItem = item;
        _selected = -1;
        _ghost.sprite = _gacha.items[item].passiveImage;
        _ghost.gameObject.SetActive(true);
        SoundClips.Play(Sfx.Pick);
        Drag(eventData);
        Refresh();
    }

    public void Drag(PointerEventData eventData)
    {
        if (_dragFrom == null) return;

        Vector2 at;
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform, eventData.position, eventData.pressEventCamera, out at))
        {
            _ghost.rectTransform.anchoredPosition = at;
        }

        // 지금 놓으면 들어갈 곳을 밝힌다
        ItemSlot target = EquipSlotAt(eventData);
        for (int i = 0; i < _equip.Length; i++) _equip[i].Fill.color = _equip[i] == target ? SlotHot : SlotFill;
        _storageFrame.color = _dragFrom.Equip && target == null && OverStorage(eventData) ? Gold : Color.white;
    }

    public void EndDrag(PointerEventData eventData)
    {
        if (_dragFrom == null) return;

        ItemSlot from = _dragFrom;
        int item = _dragItem;
        ItemSlot target = EquipSlotAt(eventData);
        bool toStorage = target == null && OverStorage(eventData);
        StopDrag();

        int[] equipped = GameManager.Run.equipped;
        if (target != null && target != from)
        {
            if (from.Equip) equipped[from.Index] = equipped[target.Index];      // 장착 칸끼리는 자리를 바꾼다
            else SendToEnd(equipped[target.Index]);
            equipped[target.Index] = item;
            Apply(true);
        }
        else if (from.Equip && toStorage)
        {
            equipped[from.Index] = -1;
            SendToEnd(item);
            Apply(false);
        }
        else Refresh();     // 엉뚱한 곳에 놓았다: 제자리로
    }

    private void StopDrag()
    {
        if (_dragFrom == null) return;
        _dragFrom = null;
        _dragItem = -1;
        _ghost.gameObject.SetActive(false);
        for (int i = 0; i < _equip.Length; i++) _equip[i].Fill.color = SlotFill;
        _storageFrame.color = Color.white;
    }

    private ItemSlot EquipSlotAt(PointerEventData eventData)
    {
        for (int i = 0; i < _equip.Length; i++)
        {
            if (Contains(_equip[i].Frame.rectTransform, eventData)) return _equip[i];
        }
        return null;
    }

    private bool OverStorage(PointerEventData eventData)
    {
        return Contains(_storageArea, eventData);
    }

    private static bool Contains(RectTransform rect, PointerEventData eventData)
    {
        return RectTransformUtility.RectangleContainsScreenPoint(rect, eventData.position, eventData.pressEventCamera);
    }
    #endregion

    #region 그리기
    public void Refresh()
    {
        RunData run = GameManager.Run;

        // 이름과 초상화는 이번 판의 캐릭터 (맹그의 초상화는 씬에 있는 그림 그대로)
        if (_nameText != null) _nameText.text = Characters.Name(Characters.Current);
        if (_portrait != null) _portrait.sprite = Characters.Current == GameBalance.CharMeng ? _myPicture : PixelArt.Face(Characters.Current);

        // 끌거나 골라 둔 것이 있으면, 넣을 수 있는 장착 칸을 모두 강조한다
        bool choosing = _selected >= 0 || _dragItem >= 0;
        for (int i = 0; i < _equip.Length; i++)
        {
            int item = run.equipped[i];
            Draw(_equip[i], item >= 0 && item < _gacha.items.Count ? item : -1, 0.25f);
            _equip[i].Frame.color = choosing ? Gold : Border;
        }

        // 보관함: 들어온 순서대로 (새로 뽑은 것과 방금 뺀 것이 맨 뒤), 장착 중인 것은 빼고
        int slot = 0;
        List<int> owned = run.ownedItems;
        for (int i = 0; i < owned.Count && slot < _storage.Length; i++)
        {
            if (run.IsEquipped(owned[i])) continue;
            _storageItems[slot] = owned[i];
            Draw(_storage[slot], owned[i], 0f);
            _storage[slot].Frame.color = owned[i] == _selected ? Gold : Border;
            slot++;
        }
        for (; slot < _storage.Length; slot++)
        {
            _storageItems[slot] = -1;
            Draw(_storage[slot], -1, 0f);
            _storage[slot].Frame.color = new Color(Border.r, Border.g, Border.b, 0.35f);
        }

        _equipTitle.text = $"끼고 있는 아이템 ({run.EquippedCount()}/{GameBalance.EquipSlotCount})";

        if (_statText != null)
        {
            const string Head = "<color=#B8B8C7>";
            _statText.text = $"{Head}체력</color><pos=44%>{run.health}/{GameManager.MaxHealth}\n{Head}공격력</color><pos=44%>{GameManager.AttackNow}\n{Head}방어력</color><pos=44%>{GameManager.Defence}\n{Head}이속</color><pos=44%>{GameManager.Speed}\n"
                + $"{Head}아이템</color><pos=44%>{run.ownedItems.Count}/{_gacha.items.Count}";
        }

        RefreshDetail();
    }

    // empty: 빈 칸에 물음표를 얼마나 진하게 보일지 (0 이면 비워 둔다)
    private void Draw(ItemSlot slot, int item, float empty)
    {
        bool filled = item >= 0;
        slot.Icon.enabled = filled || empty > 0f;
        slot.Icon.sprite = filled ? _gacha.items[item].passiveImage : _gacha.EmptySlotSprite;
        float alpha = filled ? (slot == _dragFrom ? 0.25f : 1f) : empty;        // 끌고 있는 것은 있던 자리에 흐리게 남는다
        slot.Icon.color = new Color(1f, 1f, 1f, alpha);
    }

    private void RefreshDetail()
    {
        RunData run = GameManager.Run;
        int item = _dragItem >= 0 ? _dragItem : ItemOf(_hovered);
        if (item < 0) item = _selected;

        if (item >= 0 && item < _gacha.items.Count)
        {
            RandomItemValue value = _gacha.items[item];
            bool equipped = run.IsEquipped(item);
            _detailName.text = $"{value.skillName}  <color={RandomGacha.GradeLabelColor(value._ItemRating)}>[{value._ItemRating}]</color>" + (equipped ? "  <size=76%>끼고 있음</size>" : "");
            _detailText.text = _gacha.Describe(item);
        }
        else
        {
            _detailName.text = "";
            _detailText.text = run.ownedItems.Count == 0 ? "아직 아이템이 없다. 상점의 '아이템 뽑기'에서 뽑을 수 있다." : "아이템에 마우스를 올리면 효과를 볼 수 있다";
        }

        if (_dragItem >= 0) _hintText.text = _dragFrom.Equip ? "가방에 놓으면 뺀다      다른 칸에 놓으면 자리를 바꾼다" : "위의 다섯 칸에 놓으면 낀다";
        else if (_selected >= 0) _hintText.text = "위에서 바꿀 칸을 누르세요  (같은 아이템을 다시 누르면 취소)";
        else _hintText.text = "끌어다 놓거나 눌러서 끼고 뺀다      Esc: 닫기";
    }
    #endregion
}
