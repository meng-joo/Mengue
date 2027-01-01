using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 인벤토리 화면. 뽑은 아이템(보관함)과 장착 칸 5개를 보여 주고 바꿔 낄 수 있다.
/// 씬의 HomeCanvas/HomeImage(이름·초상화·Stat 이 있는 판) 위에, 처음 열 때 칸들을 코드로 만든다.
///  - 보관함의 아이템을 누르면: 빈 장착 칸이 있으면 바로 장착, 없으면 선택 → 바꿀 장착 칸을 누른다
///  - 장착 칸을 누르면: 선택한 아이템이 있으면 그것과 교체, 없으면 해제
/// </summary>
public class InventoryUI : MonoBehaviour
{
    private const int StorageColumns = 7;
    private const int StorageRows = 3;
    private const float EquipSize = 130f;
    private const float StorageSize = 108f;

    private RandomGacha _gacha;
    private Color _textColor = Color.white;

    private Image[] _equipIcons;
    private Outline[] _equipOutlines;
    private Image[] _storageIcons;
    private Outline[] _storageOutlines;
    private int[] _storageItems;                // 보관함 칸마다 들어 있는 아이템 번호 (-1: 빈 칸)

    private TextMeshProUGUI _equipTitle;
    private TextMeshProUGUI _statText;
    private TextMeshProUGUI _nameText;
    private Image _portrait;
    private Sprite _myPicture;      // 씬에 있는 초상화 (맹그)
    private TextMeshProUGUI _detailName;
    private TextMeshProUGUI _detailText;
    private TextMeshProUGUI _hintText;

    private int _selected = -1;                 // 보관함에서 골라 둔 아이템 번호
    private int _hovered = -1;                  // 마우스가 올라가 있는 아이템 번호

    public bool IsOpen
    {
        get { return gameObject.activeSelf; }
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

        _nameText = FindText("Name");
        if (_nameText != null)
        {
            UiKit.UseGameFont(_nameText);
            _textColor = _nameText.color;
            _nameText.textWrappingMode = TextWrappingModes.NoWrap;      // 긴 이름(파괴하는 자)이 두 줄로 꺾여 초상화에 가리지 않게
        }

        Transform portrait = transform.Find("PlayerImage");
        if (portrait != null) _portrait = portrait.GetComponent<Image>();
        if (_portrait != null) _myPicture = _portrait.sprite;

        // 왼쪽: 씬에 있던 Stat 글자를 여러 줄짜리 능력치 표시로 쓴다
        _statText = FindText("Stat");
        if (_statText != null)
        {
            RectTransform rect = _statText.rectTransform;
            float top = rect.anchoredPosition.y + rect.sizeDelta.y * 0.5f;
            rect.sizeDelta = new Vector2(rect.sizeDelta.x, 430f);
            rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, top - 215f);
            UiKit.UseGameFont(_statText);       // 줄 높이가 고르다. 여섯 줄이 판 안에 다 들어온다
            _statText.alignment = TextAlignmentOptions.TopLeft;
            _statText.textWrappingMode = TextWrappingModes.NoWrap;
        }

        // 오른쪽 위: 장착 칸
        _equipTitle = NewText("EquipTitle", new Vector2(250f, 400f), new Vector2(900f, 70f), 48f, TextAlignmentOptions.Center);

        int slots = GameBalance.EquipSlotCount;
        _equipIcons = new Image[slots];
        _equipOutlines = new Outline[slots];
        for (int i = 0; i < slots; i++)
        {
            int slot = i;
            Vector2 position = new Vector2(250f + (i - (slots - 1) * 0.5f) * 150f, 285f);
            NewSlot("EquipSlot_" + i, position, EquipSize, () => OnClickEquipSlot(slot), () => OnHover(GameManager.Run.equipped[slot]), out _equipIcons[i], out _equipOutlines[i]);
        }

        // 오른쪽 가운데: 보관함
        NewText("StorageTitle", new Vector2(250f, 160f), new Vector2(900f, 60f), 40f, TextAlignmentOptions.Center).text = "보관함";

        int storage = StorageColumns * StorageRows;
        _storageIcons = new Image[storage];
        _storageOutlines = new Outline[storage];
        _storageItems = new int[storage];
        for (int i = 0; i < storage; i++)
        {
            int index = i;
            int column = i % StorageColumns;
            int row = i / StorageColumns;
            Vector2 position = new Vector2(250f + (column - (StorageColumns - 1) * 0.5f) * 122f, 60f - row * 122f);
            NewSlot("StorageSlot_" + i, position, StorageSize, () => OnClickStorageSlot(index), () => OnHover(_storageItems[index]), out _storageIcons[i], out _storageOutlines[i]);
            _storageItems[i] = -1;
        }

        // 오른쪽 아래: 설명
        _detailName = NewText("DetailName", new Vector2(250f, -308f), new Vector2(1100f, 64f), 46f, TextAlignmentOptions.Center);
        _detailText = NewText("DetailText", new Vector2(250f, -376f), new Vector2(1150f, 84f), 34f, TextAlignmentOptions.Center);
        _hintText = NewText("Hint", new Vector2(250f, -446f), new Vector2(1150f, 44f), 27f, TextAlignmentOptions.Center);
        _hintText.color = new Color(_textColor.r, _textColor.g, _textColor.b, 0.6f);

        // 닫기
        Image close = NewImage("CloseButton", transform, new Vector2(880f, 420f), new Vector2(80f, 76f), closeSprite, Color.white);
        close.raycastTarget = true;
        Button closeButton = close.gameObject.AddComponent<Button>();
        closeButton.targetGraphic = close;
        UiJuice.Attach(closeButton);
        closeButton.onClick.AddListener(() =>
        {
            SoundClips.instance.EffectSound(1);
            Close();
        });
        if (closeSprite == null)
        {
            close.color = new Color(0f, 0f, 0f, 0.4f);
            NewText("X", new Vector2(0f, 0f), new Vector2(80f, 76f), 44f, TextAlignmentOptions.Center, close.transform).text = "X";
        }
    }

    private TextMeshProUGUI FindText(string childName)
    {
        Transform child = transform.Find(childName);
        return child != null ? child.GetComponent<TextMeshProUGUI>() : null;
    }

    private TextMeshProUGUI NewText(string objectName, Vector2 position, Vector2 size, float fontSize, TextAlignmentOptions alignment, Transform parent = null)
    {
        GameObject go = new GameObject(objectName, typeof(RectTransform));
        go.layer = gameObject.layer;
        RectTransform rect = (RectTransform)go.transform;
        rect.SetParent(parent != null ? parent : transform, false);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;

        TextMeshProUGUI text = go.AddComponent<TextMeshProUGUI>();
        UiKit.UseGameFont(text);
        text.fontSize = fontSize;
        text.alignment = alignment;
        text.color = _textColor;
        text.raycastTarget = false;
        text.text = "";
        return text;
    }

    private Image NewImage(string objectName, Transform parent, Vector2 position, Vector2 size, Sprite sprite, Color color)
    {
        GameObject go = new GameObject(objectName, typeof(RectTransform));
        go.layer = gameObject.layer;
        RectTransform rect = (RectTransform)go.transform;
        rect.SetParent(parent, false);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;

        Image image = go.AddComponent<Image>();
        image.sprite = sprite;
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private void NewSlot(string objectName, Vector2 position, float size, UnityEngine.Events.UnityAction onClick, UnityEngine.Events.UnityAction onEnter, out Image icon, out Outline outline)
    {
        Image background = NewImage(objectName, transform, position, new Vector2(size, size), null, new Color(0f, 0f, 0f, 0.38f));
        background.raycastTarget = true;

        outline = background.gameObject.AddComponent<Outline>();
        outline.effectColor = new Color(1f, 0.85f, 0.2f, 1f);
        outline.effectDistance = new Vector2(5f, -5f);
        outline.enabled = false;

        icon = NewImage("Icon", background.transform, Vector2.zero, new Vector2(size - 14f, size - 14f), null, Color.white);

        Button button = background.gameObject.AddComponent<Button>();
        button.targetGraphic = background;
        button.onClick.AddListener(onClick);
        UiJuice.Attach(button);

        EventTrigger trigger = background.gameObject.AddComponent<EventTrigger>();

        EventTrigger.Entry enter = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
        enter.callback.AddListener(_ => onEnter());
        trigger.triggers.Add(enter);

        EventTrigger.Entry exit = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit };
        exit.callback.AddListener(_ => OnHover(-1));
        trigger.triggers.Add(exit);
    }
    #endregion

    #region 열기, 닫기
    public void Open()
    {
        _selected = -1;
        _hovered = -1;
        gameObject.SetActive(true);
        Refresh();

        transform.DOKill();
        transform.localScale = Vector3.one * 0.92f;
        transform.DOScale(1f, 0.18f).SetEase(Ease.OutBack).SetLink(gameObject);
    }

    public void Close()
    {
        transform.DOKill();
        transform.localScale = Vector3.one;
        gameObject.SetActive(false);

        if (PlayerBehave.instance != null) SaveGame.Save();
    }
    #endregion

    #region 누르기
    private void OnClickStorageSlot(int index)
    {
        int item = _storageItems[index];
        if (item < 0) return;

        SoundClips.instance.EffectSound(1);
        RunData run = GameManager.Run;

        int free = run.FirstFreeSlot();
        if (free >= 0)
        {
            run.equipped[free] = item;
            _selected = -1;
            Apply();
            return;
        }

        // 빈 칸이 없으면 골라 두고, 바꿀 장착 칸을 누르게 한다
        _selected = _selected == item ? -1 : item;
        Refresh();
    }

    private void OnClickEquipSlot(int slot)
    {
        RunData run = GameManager.Run;

        if (_selected >= 0)
        {
            SoundClips.instance.EffectSound(1);
            run.equipped[slot] = _selected;
            _selected = -1;
            Apply();
        }
        else if (run.equipped[slot] >= 0)
        {
            SoundClips.instance.EffectSound(1);
            run.equipped[slot] = -1;
            Apply();
        }
    }

    private void OnHover(int item)
    {
        _hovered = item;
        RefreshDetail();
    }

    // 장착이 바뀌었다: 능력치를 다시 계산하고 화면들을 맞춘다
    private void Apply()
    {
        if (PlayerBehave.instance != null) PlayerBehave.instance.PassiveApply();
        else GameManager.Recalculate();

        _gacha.RefreshEquipped();
        Refresh();
    }
    #endregion

    #region 그리기
    public void Refresh()
    {
        RunData run = GameManager.Run;

        // 이름과 초상화는 이번 판의 캐릭터 (맹그의 초상화는 씬에 있는 그림 그대로)
        if (_nameText != null) _nameText.text = "Name: " + Characters.Name(Characters.Current);
        if (_portrait != null) _portrait.sprite = Characters.Current == GameBalance.CharMeng ? _myPicture : PixelArt.Face(Characters.Current);

        for (int i = 0; i < _equipIcons.Length; i++)
        {
            int item = run.equipped[i];
            bool filled = item >= 0 && item < _gacha.items.Count;

            _equipIcons[i].sprite = filled ? _gacha.items[item].passiveImage : _gacha.EmptySlotSprite;
            _equipIcons[i].color = filled ? Color.white : new Color(1f, 1f, 1f, 0.25f);
            _equipOutlines[i].enabled = _selected >= 0;   // 교체할 칸을 고르는 중이면 다섯 칸을 모두 강조
        }

        // 보관함: 뽑은 순서대로, 장착 중인 것은 빼고
        int slot = 0;
        List<int> owned = run.ownedItems;
        for (int i = 0; i < owned.Count && slot < _storageItems.Length; i++)
        {
            if (run.IsEquipped(owned[i])) continue;

            _storageItems[slot] = owned[i];
            _storageIcons[slot].enabled = true;
            _storageIcons[slot].sprite = _gacha.items[owned[i]].passiveImage;
            _storageIcons[slot].color = Color.white;
            _storageOutlines[slot].enabled = owned[i] == _selected;
            slot++;
        }
        for (; slot < _storageItems.Length; slot++)
        {
            // 빈 칸은 희미한 테두리만 보여서 보관함의 크기를 알 수 있게 한다
            _storageItems[slot] = -1;
            _storageIcons[slot].enabled = _gacha.EmptySlotSprite != null;
            _storageIcons[slot].sprite = _gacha.EmptySlotSprite;
            _storageIcons[slot].color = new Color(1f, 1f, 1f, 0.1f);
            _storageOutlines[slot].enabled = false;
        }

        _equipTitle.text = $"장착 중 ({run.EquippedCount()}/{GameBalance.EquipSlotCount})";

        if (_statText != null)
        {
            _statText.text = $"Stat:\n체력  {run.health}/{GameManager.MaxHealth}\n공격력  {GameManager.AttackNow}\n방어력  {GameManager.Defence}\n돈가치  {GameManager.MoneyValue}\n아이템  {run.ownedItems.Count}/{_gacha.items.Count}";
        }

        RefreshDetail();
    }

    private void RefreshDetail()
    {
        RunData run = GameManager.Run;
        int item = _hovered >= 0 ? _hovered : _selected;

        if (item >= 0 && item < _gacha.items.Count)
        {
            RandomItemValue value = _gacha.items[item];
            bool equipped = run.IsEquipped(item);

            _detailName.text = $"{value.skillName}  <color={RandomGacha.GradeLabelColor(value._ItemRating)}>[{value._ItemRating}]</color>" + (equipped ? "  <size=70%>장착 중</size>" : "");
            _detailText.text = _gacha.Describe(item);
        }
        else
        {
            _detailName.text = "";
            _detailText.text = run.ownedItems.Count == 0 ? "아직 아이템이 없다. 상점의 '랜덤 스킬'에서 뽑을 수 있다." : "아이템에 마우스를 올리면 효과를 볼 수 있다";
        }

        if (_selected >= 0) _hintText.text = "바꿀 장착 칸을 누르세요  (같은 아이템을 다시 누르면 취소)";
        else _hintText.text = "보관함의 아이템: 장착      장착 칸: 해제      Esc: 닫기";
    }
    #endregion
}
