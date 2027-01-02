using System;
using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 가방 화면. 쪽이 둘이다: 아이템(무기·투구·갑옷. <see cref="Gear"/>)과 맹파워(뽑기로 얻은 특수 능력. <see cref="ItemInfo"/>). 상점과 Tab 창의 가방에서 연다.
/// 씬의 HomeCanvas/HomeImage(이름·초상화·Stat 이 있는 판) 위에, 처음 열 때 칸들을 코드로 만든다. 위의 칸은 낀 것, 아래의 칸은 안 낀 것이다.
///  - 끌기: 아래 → 위(끼기, 차 있으면 바꾸기) / 위 → 아래(빼기) / 맹파워는 위 → 위(자리 바꾸기) / 아이템은 왼쪽 아래의 "팔기" 로
///  - 누르기: 아이템은 낄 자리가 정해져 있어서 바로 끼거나 뺀다. 맹파워는 빈 칸이 있으면 바로 끼고, 없으면 골라 두고 바꿀 칸을 누른다
///  - Shift+누르기: 아이템을 판다
/// 빠진 것은 늘 맨 뒤로 간다 (나머지의 순서가 바뀌지 않게)
/// </summary>
public class InventoryUI : MonoBehaviour
{
    public enum Page { Gear, Power }

    #region 배치 (판의 가운데가 0)
    private const float Width = 1240f;
    private const float Height = 850f;
    private const int StorageColumns = 7;
    private const int StorageRows = 3;
    private const float IconSize = 96f;         // 아이템 그림 16점 x 6, 맹파워 그림 32점 x 3
    private const float SlotSize = IconSize + 12f;
    private const float SlotStep = SlotSize + 9f;
    private const float GearStep = SlotSize + 64f;
    private const float RightX = 168f;          // 칸들의 가운데
    private const float LeftX = -430f;          // 이름, 초상화, 능력치의 가운데
    private const float TabWidth = 220f;
    private const float TabHeight = 58f;
    private const float TabY = 366f;
    private const float CaptionY = 314f;        // 낀 칸 위의 글
    private const float EquipY = 244f;
    private const float StorageTitleY = 168f;
    private const float StorageTop = 148f;
    private const float SellY = -268f;
    #endregion

    /// <summary>가방이 떠 있는지.</summary>
    public static bool IsShown { get; private set; }

    private RandomGacha _gacha;
    private GameObject _dim;                    // 화면 전체를 덮어 뒤의 단추가 눌리지 않게 한다 (보이지 않는다)
    private Page _page = Page.Gear;
    private readonly InkButton[] _tabs = new InkButton[2];

    private ItemSlot[] _equip;                  // 낀 칸 (아이템 쪽에서는 앞의 셋만 쓴다: 무기, 투구, 갑옷)
    private ItemSlot[] _storage;
    private int[] _storageItems;                // 아래 칸마다 들어 있는 것 (-1: 빈 칸). 아이템이면 Gear 의 code, 맹파워면 그 번호
    private RectTransform _storageArea;
    private Image _storageFrame;

    private TextMeshProUGUI _equipTitle;        // 맹파워 쪽: 낀 수와 모은 수
    private readonly TextMeshProUGUI[] _gearTitles = new TextMeshProUGUI[Gear.SlotCount];     // 아이템 쪽: 무기, 투구, 갑옷
    private TextMeshProUGUI _storageTitle;
    private TextMeshProUGUI _statText;
    private TextMeshProUGUI _nameText;
    private Image _portrait;
    private Sprite _myPicture;                  // 씬에 있는 초상화 (맹그)
    private TextMeshProUGUI _detailName;
    private TextMeshProUGUI _detailText;
    private TextMeshProUGUI _hintText;

    private Image _sellFrame;                   // 아이템 쪽의 "팔기" 상자
    private Image _sellFill;
    private TextMeshProUGUI _sellText;
    private string _sold = "";                  // 방금 판 것 (다른 것에 마우스를 올릴 때까지 보여 준다)

    private int _selected = -1;                 // 골라 둔 맹파워의 번호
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

    /// <summary>지금 보고 있는 쪽.</summary>
    public Page Current
    {
        get { return _page; }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        IsShown = false;
    }

    /// <summary>씬의 HomeCanvas/HomeImage 에 가방을 만든다. 그 오브젝트가 없으면 null.</summary>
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

        Image dim = UiKit.NewImage("InventoryDim", transform.parent, Color.clear);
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
            _nameText.color = Color.white;
            _nameText.alignment = TextAlignmentOptions.Center;
            _nameText.textWrappingMode = TextWrappingModes.NoWrap;
            PlaceCenter(_nameText.rectTransform, LeftX, 362f, 300f, 40f);
        }

        Transform portrait = transform.Find("PlayerImage");
        if (portrait != null) _portrait = portrait.GetComponent<Image>();
        if (_portrait != null)
        {
            _myPicture = _portrait.sprite;
            PlaceCenter(_portrait.rectTransform, LeftX, 284f, 96f, 96f);
        }

        _statText = FindText("Stat");
        if (_statText != null)
        {
            UiKit.UseGameFont(_statText);
            _statText.enableAutoSizing = false;
            _statText.fontSize = 21f;
            _statText.color = Color.white;
            _statText.lineSpacing = 34f;
            _statText.richText = true;
            _statText.alignment = TextAlignmentOptions.TopLeft;
            _statText.textWrappingMode = TextWrappingModes.NoWrap;
            PlaceCenter(_statText.rectTransform, LeftX, 56f, 250f, 300f);
        }

        // 왼쪽 아래: 팔기
        RectTransform sellInside;
        _sellFrame = UiKit.NewFrame("Sell", transform, UiArt.Instance.frame, Color.white, out sellInside);
        PlaceCenter(_sellFrame.rectTransform, LeftX, SellY, 250f, 120f);
        _sellFill = UiKit.NewImage("Fill", sellInside, Color.white);
        _sellFill.enabled = false;
        UiKit.Stretch(_sellFill.rectTransform);
        _sellText = UiKit.NewText("Label", sellInside, "", 20f, Color.white, TextAlignmentOptions.Center);
        _sellText.richText = true;
        _sellText.lineSpacing = 12f;
        UiKit.Stretch(_sellText.rectTransform);

        // 오른쪽 위: 쪽 고르기와 낀 칸
        NewTab(Page.Gear, "아이템", RightX - (TabWidth + 12f) * 0.5f);
        NewTab(Page.Power, "맹파워", RightX + (TabWidth + 12f) * 0.5f);
        _equipTitle = NewText("EquipTitle", RightX, CaptionY, 600f, 30f, 19f);
        for (int i = 0; i < _gearTitles.Length; i++)
        {
            _gearTitles[i] = NewText("GearTitle" + i, RightX + (i - 1) * GearStep, CaptionY, 200f, 30f, 19f);
            _gearTitles[i].text = Gear.SlotName(i);
        }
        _equip = new ItemSlot[GameBalance.EquipSlotCount];
        for (int i = 0; i < _equip.Length; i++) _equip[i] = NewSlot(true, i, RightX, EquipY);

        // 오른쪽 가운데: 안 낀 것들. 이 판 안의 어디에 놓아도 빠진다
        _storageTitle = NewText("StorageTitle", RightX, StorageTitleY, 600f, 30f, 19f);
        float areaWidth = StorageColumns * SlotStep + 21f;
        float areaHeight = StorageRows * SlotStep + 21f;
        float areaY = StorageTop - areaHeight * 0.5f;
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
        _detailName = NewText("DetailName", RightX, below - 26f, 820f, 34f, 24f);
        _detailText = NewText("DetailText", RightX, below - 92f, 820f, 92f, 20f);
        _detailText.lineSpacing = 12f;
        _detailText.alignment = TextAlignmentOptions.Top;
        _detailText.textWrappingMode = TextWrappingModes.Normal;
        _hintText = NewText("Hint", RightX, below - 160f, 820f, 26f, 17f);

        _ghost = UiKit.NewImage("DragIcon", transform, Color.white);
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

    private TextMeshProUGUI NewText(string objectName, float x, float y, float width, float height, float size)
    {
        TextMeshProUGUI text = UiKit.NewText(objectName, transform, "", size, Color.white, TextAlignmentOptions.Center);
        text.richText = true;
        PlaceCenter(text.rectTransform, x, y, width, height);
        return text;
    }

    private void NewTab(Page page, string label, float x)
    {
        RectTransform inside;
        InkButton tab = UiKit.NewButton(page + "Tab", transform, UiArt.Instance.button, () =>
        {
            SoundClips.Play(Sfx.Click);
            ShowPage(page);
        }, out inside);
        PlaceCenter((RectTransform)tab.transform, x, TabY, TabWidth, TabHeight);
        UiKit.Stretch(UiKit.NewText("Label", inside, label, 23f, Color.white, TextAlignmentOptions.Center).rectTransform);
        _tabs[(int)page] = tab.Collect();
    }

    private ItemSlot NewSlot(bool equip, int index, float x, float y)
    {
        RectTransform inside;
        Image frame = UiKit.NewFrame((equip ? "EquipSlot_" : "StorageSlot_") + index, transform, UiArt.Instance.frame, Color.white, out inside);
        frame.raycastTarget = true;
        PlaceCenter(frame.rectTransform, x, y, SlotSize, SlotSize);

        Image fill = UiKit.NewImage("Fill", inside, Color.white);
        fill.enabled = false;
        UiKit.Stretch(fill.rectTransform);
        Image icon = UiKit.NewImage("Icon", inside, Color.white);
        icon.rectTransform.sizeDelta = new Vector2(IconSize, IconSize);

        // 왼쪽 위: 지금 낀 것보다 좋다는 표시, 오른쪽 아래: 강화한 횟수. 그림 위에 겹치므로 검은 테두리를 두른다
        TextMeshProUGUI mark = NewBadge("Better", inside, TextAlignmentOptions.TopLeft);
        TextMeshProUGUI plus = NewBadge("Plus", inside, TextAlignmentOptions.BottomRight);

        // 손맛(올리면 커지고 누르면 움츠린다)만 쓰는 단추. 누르기는 ItemSlot 이 받는다
        Button button = frame.gameObject.AddComponent<Button>();
        button.transition = Selectable.Transition.None;
        UiJuice.Attach(button);

        ItemSlot slot = frame.gameObject.AddComponent<ItemSlot>();
        slot.Setup(this, equip, index, frame, fill, icon, mark, plus);
        return slot;
    }

    private static TextMeshProUGUI NewBadge(string objectName, Transform parent, TextAlignmentOptions alignment)
    {
        TextMeshProUGUI text = UiKit.NewText(objectName, parent, "", 22f, Color.white, alignment);
        if (UiKit.OutlinedFont != null) text.fontSharedMaterial = UiKit.OutlinedFont;
        UiKit.Stretch(text.rectTransform);
        return text;
    }
    #endregion

    #region 열기, 닫기, 쪽 넘기기
    /// <summary>onClosed: 닫힌 뒤에 부를 것 (Tab 창에서 열 때). 이때는 Esc 와 Tab 을 이 화면이 받아 스스로 닫는다.</summary>
    public void Open(Action onClosed = null)
    {
        _onClosed = onClosed;
        IsShown = true;
        SoundClips.Play(Sfx.Open);
        _dim.SetActive(true);
        gameObject.SetActive(true);
        ShowPage(_page);

        transform.DOKill();
        transform.localScale = Vector3.one * 0.92f;
        transform.DOScale(1f, 0.18f).SetEase(Ease.OutBack).SetLink(gameObject);
    }

    /// <summary>아이템 쪽이나 맹파워 쪽을 보여 준다.</summary>
    public void ShowPage(Page page)
    {
        StopDrag();
        _page = page;
        _selected = -1;
        _hovered = null;
        _sold = "";

        bool gear = page == Page.Gear;
        for (int i = 0; i < _tabs.Length; i++) _tabs[i].Picked = i == (int)page;
        for (int i = 0; i < _gearTitles.Length; i++) _gearTitles[i].enabled = gear;
        _equipTitle.enabled = !gear;
        _sellFrame.gameObject.SetActive(gear);

        int shown = gear ? Gear.SlotCount : _equip.Length;
        float step = gear ? GearStep : SlotStep;
        for (int i = 0; i < _equip.Length; i++)
        {
            _equip[i].gameObject.SetActive(i < shown);
            _equip[i].Frame.rectTransform.anchoredPosition = new Vector2(RightX + (i - (shown - 1) * 0.5f) * step, EquipY);
        }
        Refresh();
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

        PlayerBehave player = PlayerBehave.instance;
        if (player == null) return;
        if (GameManager.ReachedGoal) player.PlayerWin();        // 아이템을 팔아서 목표 금액을 채웠다
        else SaveGame.Save();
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
    /// <summary>그 칸에 든 것 (아이템이면 Gear 의 code, 맹파워면 번호). 비어 있으면 -1.</summary>
    public int ItemOf(ItemSlot slot)
    {
        if (slot == null) return -1;
        if (!slot.Equip) return _storageItems[slot.Index];
        if (_page == Page.Power) return GameManager.Run.equipped[slot.Index];
        return slot.Index < Gear.SlotCount && GameManager.Run.gearWorn[slot.Index] != 0 ? GameManager.Run.gearWorn[slot.Index] : -1;
    }

    public void OnHover(ItemSlot slot, bool enter)
    {
        if (enter)
        {
            _hovered = slot;
            if (ItemOf(slot) >= 0) _sold = "";
        }
        else if (_hovered == slot) _hovered = null;
        RefreshDetail();
    }

    public void OnClick(ItemSlot slot)
    {
        if (_page == Page.Gear) ClickGear(slot);
        else ClickPower(slot);
    }

    private void ClickGear(ItemSlot slot)
    {
        if (ItemOf(slot) < 0) return;
        if (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift)) Sell(slot);
        else if (slot.Equip) TakeOff(slot.Index);
        else Wear(slot.Index);
    }

    private void ClickPower(ItemSlot slot)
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

        // 빈 칸이 없으면 골라 두고, 바꿀 칸을 누르게 한다
        SoundClips.Play(Sfx.Pick);
        _selected = _selected == item ? -1 : item;
        Refresh();
    }

    // 빠진 맹파워는 맨 뒤로 보낸다. 뽑은 순서의 제자리로 돌아가면 뒤의 것들이 한 칸씩 밀려서 늘 자리가 바뀐다
    private static void SendToEnd(int item)
    {
        List<int> owned = GameManager.Run.ownedItems;
        if (item >= 0 && owned.Remove(item)) owned.Add(item);
    }

    private void Wear(int bagIndex)
    {
        Gear.Wear(GameManager.Run, bagIndex);
        Apply(true);
    }

    private void TakeOff(int slot)
    {
        if (Gear.TakeOff(GameManager.Run, slot))
        {
            Apply(false);
            return;
        }
        SoundClips.Play(Sfx.Denied);
        Refresh();
        _hintText.text = "가방이 가득 차서 뺄 수 없다";
    }

    private void Sell(ItemSlot slot)
    {
        RunData run = GameManager.Run;
        int money = slot.Equip ? Gear.SellWorn(run, slot.Index) : Gear.SellFromBag(run, slot.Index);
        _sold = $"팔았다\n+${money:N0}";
        SoundClips.Play(Sfx.Money);
        ApplyQuietly();

        Transform box = _sellFrame.transform;
        box.DOKill();
        box.localScale = Vector3.one * 1.12f;
        box.DOScale(1f, 0.2f).SetEase(Ease.OutBack).SetLink(gameObject);
    }

    // 낀 것이 바뀌었다: 능력치를 다시 계산하고 화면들을 맞춘다
    private void Apply(bool equipped)
    {
        SoundClips.Play(equipped ? Sfx.Equip : Sfx.Unequip);
        ApplyQuietly();
    }

    private void ApplyQuietly()
    {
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
        _ghost.sprite = PictureOf(item);
        _ghost.color = TintOf(item);
        _ghost.gameObject.SetActive(true);
        SoundClips.Play(Sfx.Pick);
        Refresh();
        Drag(eventData);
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
        for (int i = 0; i < _equip.Length; i++) Fill(_equip[i], !Fits(_equip[i]) ? FillNone : (_equip[i] == target ? FillSolid : FillStripe));
        if (_page == Page.Gear) FillSell(Contains(_sellFrame.rectTransform, eventData));
    }

    // 끌거나 골라 둔 것을 그 칸에 낄 수 있는지 (무기는 무기 칸에만 들어간다)
    private bool Fits(ItemSlot slot)
    {
        if (_page == Page.Power) return _selected >= 0 || _dragItem >= 0;
        return _dragItem >= 0 && !_dragFrom.Equip && Gear.Info(_dragItem).slot == slot.Index;
    }

    public void EndDrag(PointerEventData eventData)
    {
        if (_dragFrom == null) return;

        ItemSlot from = _dragFrom;
        int item = _dragItem;
        ItemSlot target = EquipSlotAt(eventData);
        bool fits = target != null && target != from && Fits(target);
        bool toStorage = target == null && Contains(_storageArea, eventData);
        bool toSell = _page == Page.Gear && Contains(_sellFrame.rectTransform, eventData);
        StopDrag();

        if (_page == Page.Gear)
        {
            if (toSell) Sell(from);
            else if (fits) Wear(from.Index);
            else if (from.Equip && toStorage) TakeOff(from.Index);
            else Refresh();     // 엉뚱한 곳에 놓았다: 제자리로
            return;
        }

        int[] equipped = GameManager.Run.equipped;
        if (fits)
        {
            if (from.Equip) equipped[from.Index] = equipped[target.Index];      // 낀 칸끼리는 자리를 바꾼다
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
        else Refresh();
    }

    private void StopDrag()
    {
        if (_dragFrom == null) return;
        _dragFrom = null;
        _dragItem = -1;
        _ghost.gameObject.SetActive(false);
    }

    private ItemSlot EquipSlotAt(PointerEventData eventData)
    {
        for (int i = 0; i < _equip.Length; i++)
        {
            if (_equip[i].gameObject.activeSelf && Contains(_equip[i].Frame.rectTransform, eventData)) return _equip[i];
        }
        return null;
    }

    private static bool Contains(RectTransform rect, PointerEventData eventData)
    {
        return RectTransformUtility.RectangleContainsScreenPoint(rect, eventData.position, eventData.pressEventCamera);
    }
    #endregion

    #region 그리기
    private Sprite PictureOf(int item)
    {
        return _page == Page.Gear ? GearArt.Icon(Gear.Info(item).shape) : _gacha.items[item].passiveImage;
    }

    private Color TintOf(int item)
    {
        return _page == Page.Gear ? Gear.Tint(item) : Color.white;
    }

    public void Refresh()
    {
        RunData run = GameManager.Run;
        bool gear = _page == Page.Gear;

        // 이름과 초상화는 이번 판의 캐릭터 (맹그의 초상화는 씬에 있는 그림 그대로)
        if (_nameText != null) _nameText.text = Characters.Name(Characters.Current);
        if (_portrait != null) _portrait.sprite = Characters.Current == GameBalance.CharMeng ? _myPicture : PixelArt.Face(Characters.Current);

        // 끌거나 골라 둔 것이 있으면, 넣을 수 있는 칸을 모두 강조한다
        for (int i = 0; i < _equip.Length; i++)
        {
            if (!_equip[i].gameObject.activeSelf) continue;
            Draw(_equip[i], ItemOf(_equip[i]));
            Fill(_equip[i], Fits(_equip[i]) ? FillStripe : FillNone);
        }

        // 아래 칸: 들어온 순서대로 (새로 얻은 것과 방금 뺀 것이 맨 뒤)
        int slot = 0;
        List<int> items = gear ? run.gearBag : run.ownedItems;
        for (int i = 0; i < items.Count && slot < _storage.Length; i++)
        {
            if (!gear && run.IsEquipped(items[i])) continue;
            _storageItems[slot] = items[i];
            Draw(_storage[slot], items[i]);
            Fill(_storage[slot], !gear && items[i] == _selected ? FillSolid : FillNone);
            slot++;
        }
        for (; slot < _storage.Length; slot++)
        {
            _storageItems[slot] = -1;
            Draw(_storage[slot], -1);
            Fill(_storage[slot], FillNone);
        }

        _equipTitle.text = $"낀 맹파워 {run.EquippedCount()}/{GameBalance.EquipSlotCount}      모은 맹파워 {run.ownedItems.Count}/{_gacha.items.Count}";
        _storageTitle.text = gear ? $"가방 {run.gearBag.Count}/{GameBalance.GearBagSize}" : "가방";
        RefreshDetail();
    }

    private const int FillNone = 0, FillStripe = 1, FillSolid = 2;

    // 칸의 바탕: 그대로 / 줄무늬(여기에 넣을 수 있다) / 흰색(골랐거나, 지금 놓으면 들어간다)
    private void Fill(ItemSlot slot, int how)
    {
        slot.Fill.enabled = how != FillNone;
        slot.Fill.sprite = how == FillStripe ? UiKit.Stripe : null;
        slot.Fill.type = how == FillStripe ? Image.Type.Tiled : Image.Type.Simple;
        // 아이템의 그림은 선뿐이라 흰 바탕에서는 보이지 않는다
        if (_page == Page.Gear && ItemOf(slot) >= 0) slot.Icon.color = how == FillSolid ? Color.black : TintOf(ItemOf(slot));
    }

    // 낀 것이 없는 칸에는 물음표가 있고, 가방의 빈 칸은 점선이다. 끌고 있는 것은 있던 자리에서 빠져 보인다
    private void Draw(ItemSlot slot, int item)
    {
        bool filled = item >= 0 && (_page == Page.Gear || item < _gacha.items.Count);
        slot.Icon.enabled = filled ? slot != _dragFrom : slot.Equip;
        slot.Icon.sprite = filled ? PictureOf(item) : _gacha.EmptySlotSprite;
        slot.Icon.color = filled ? TintOf(item) : Color.white;
        bool dash = !filled && !slot.Equip;
        slot.Frame.sprite = dash ? UiKit.Dash : UiArt.Instance.frame;
        slot.Frame.type = dash ? Image.Type.Tiled : Image.Type.Sliced;

        bool badge = filled && _page == Page.Gear && slot != _dragFrom;
        slot.Mark.text = badge && !slot.Equip && IsBetter(item) ? "▲" : "";
        slot.Plus.text = badge && Gear.Plus(item) > 0 ? "+" + Gear.Plus(item) : "";
    }

    private static bool IsBetter(int code)
    {
        return Gear.Score(code) > Gear.Score(GameManager.Run.gearWorn[Gear.Info(code).slot]);
    }

    private void RefreshDetail()
    {
        int item = _dragItem >= 0 ? _dragItem : ItemOf(_hovered);
        ItemSlot from = _dragItem >= 0 ? _dragFrom : _hovered;
        if (item < 0 && _page == Page.Power) item = _selected;

        if (_page == Page.Gear) GearDetail(item, item >= 0 && from.Equip);
        else PowerDetail(item);
        RefreshStats(_page == Page.Gear && item >= 0 && !from.Equip ? item : 0);
    }

    private void GearDetail(int code, bool worn)
    {
        RunData run = GameManager.Run;
        if (code >= 0)
        {
            int now = run.gearWorn[Gear.Info(code).slot];
            _detailName.text = Gear.Name(code) + (worn ? "  <size=76%>끼고 있음</size>" : "");
            _detailText.text = $"{Gear.StatText(code)}\n{Gear.PowerText(code)}";
            if (!worn && now != 0) _detailText.text += $"\n<size=88%>지금 낀 것:  {Gear.StatText(now)}   {Gear.PowerText(now)}</size>";
        }
        else
        {
            bool none = run.gearBag.Count == 0 && run.gearWorn[Gear.Weapon] == 0 && run.gearWorn[Gear.Helmet] == 0 && run.gearWorn[Gear.Armor] == 0;
            _detailName.text = "";
            _detailText.text = none ? "아직 아이템이 없다\n적을 잡거나 상자를 열면 나온다" : "마우스를 올리면 무엇인지 볼 수 있다\n▲ 는 지금 낀 것보다 좋다는 뜻이다";
        }

        if (_dragItem >= 0) _hintText.text = _dragFrom.Equip ? "가방에 놓으면 뺀다      왼쪽 아래에 놓으면 판다" : $"{Gear.SlotName(Gear.Info(_dragItem).slot)} 칸에 놓으면 낀다      왼쪽 아래에 놓으면 판다";
        else _hintText.text = "누르면 끼고 뺀다      Shift+누르기: 팔기      Esc: 닫기";

        if (_dragItem < 0) FillSell(false);
        if (_sold.Length > 0) _sellText.text = _sold;
        else _sellText.text = code >= 0 ? $"팔기\n${Gear.Price(code):N0}" : "팔기\n<size=80%>여기로 끌어다 놓기</size>";
    }

    // 팔기 상자: 지금 놓으면 팔린다 (흰 바탕에 검은 글자)
    private void FillSell(bool over)
    {
        _sellFill.enabled = over;
        _sellText.color = over ? Color.black : Color.white;
    }

    private void PowerDetail(int item)
    {
        RunData run = GameManager.Run;
        if (item >= 0 && item < _gacha.items.Count)
        {
            RandomItemValue value = _gacha.items[item];
            _detailName.text = $"{value.skillName}  [{value._ItemRating}]" + (run.IsEquipped(item) ? "  <size=76%>끼고 있음</size>" : "");
            _detailText.text = _gacha.Describe(item);
        }
        else
        {
            _detailName.text = "";
            _detailText.text = run.ownedItems.Count == 0 ? "아직 맹파워가 없다\n상점의 '맹파워 뽑기'에서 뽑을 수 있다" : "맹파워에 마우스를 올리면 효과를 볼 수 있다";
        }

        if (_dragItem >= 0) _hintText.text = _dragFrom.Equip ? "가방에 놓으면 뺀다      다른 칸에 놓으면 자리를 바꾼다" : "위의 다섯 칸에 놓으면 낀다";
        else if (_selected >= 0) _hintText.text = "위에서 바꿀 칸을 누르세요  (같은 것을 다시 누르면 취소)";
        else _hintText.text = "끌어다 놓거나 눌러서 끼고 뺀다      Esc: 닫기";
    }

    // 왼쪽의 능력치. 안 낀 아이템(candidate)을 보고 있으면, 그것을 꼈을 때 어떻게 달라지는지도 보여 준다
    private void RefreshStats(int candidate)
    {
        if (_statText == null) return;

        RunData run = GameManager.Run;
        int attack = GameManager.AttackNow, health = GameManager.MaxHealth, defence = GameManager.Defence, speed = GameManager.Speed;
        string healthText = $"{run.health}/{health}", attackText = attack.ToString(), defenceText = defence.ToString(), speedText = speed.ToString();

        if (candidate > 0)
        {
            int slot = Gear.Info(candidate).slot, worn = run.gearWorn[slot], healthNow = run.health;
            run.gearWorn[slot] = candidate;
            GameManager.Recalculate();
            if (GameManager.MaxHealth != health) healthText = $"{health} → {GameManager.MaxHealth}";
            if (GameManager.AttackNow != attack) attackText += " → " + GameManager.AttackNow;
            if (GameManager.Defence != defence) defenceText += " → " + GameManager.Defence;
            if (GameManager.Speed != speed) speedText += " → " + GameManager.Speed;
            run.gearWorn[slot] = worn;
            GameManager.Recalculate();
            run.health = healthNow;     // 최대 체력이 잠깐 줄었을 때 깎인 것을 되돌린다
        }

        _statText.text = $"체력<pos=38%>{healthText}\n공격력<pos=38%>{attackText}\n방어력<pos=38%>{defenceText}\n이속<pos=38%>{speedText}\n돈<pos=38%>${run.money:N0}";
    }
    #endregion
}
