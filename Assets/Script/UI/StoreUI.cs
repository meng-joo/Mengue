using System.Threading;
using Cysharp.Threading.Tasks;
using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 상점. 강화 6종, 스킬 채우기, 회복약, 맹파워 뽑기, 가방 열기.
/// 가격과 강화 폭은 GameBalance 에서 가져온다.
/// </summary>
public class StoreUI : MonoBehaviour
{
    public Button[] allStoreButton;

    public Button[] upgradePanel;
    public Button[] skillPanel;
    public Button inventory;
    private TextMeshProUGUI[] lvText = new TextMeshProUGUI[GameBalance.UpgradeCount];
    private List<TextMeshProUGUI> priceText = new List<TextMeshProUGUI>();

    public int[] price = new int[5];
    private TextMeshProUGUI[] skillPricetext = new TextMeshProUGUI[4];

    public TextMeshProUGUI _playerCoin;

    public TextMeshProUGUI _storeBuyPanelText;

    public Setting _setting = null;

    public int[] skillPrice = new int[4];
    private bool _ischatting;

    public RandomGacha _randomGacha;

    public int passive_Sale = 1;
    public TextMeshProUGUI[] _skillCountText = new TextMeshProUGUI[2];

    public EnemyDataSO commonEnemyData;
    public EnemyDataSO bossEnemyData;

    public PlayerBehave _playerBehave = null;

    #region 씬의 버튼 번호 (BuySkills 의 인자)
    private const int SkillGacha = 2;
    private const int SkillPotion = 3;
    #endregion

    private Button _gachaButton;
    private Button _potionButton;
    private TextMeshProUGUI _potionLabel;
    private InventoryUI _inventoryUI;
    private bool _leaving;
    private readonly TaskSlot _idle = new TaskSlot();
    private readonly TaskSlot _typing = new TaskSlot();

    #region 대사 즉시 완성
    private int _typeSerial;        // 문장을 찍기 시작할 때마다 1씩 늘어난다
    private int _typeSkipSerial;    // 이 번호까지의 문장은 클릭으로 끝낸 것
    private char[] _typingChars;    // 지금 찍고 있는(가장 나중에 시작한) 문장. 찍는 중이 아니면 null
    #endregion

    void Start()
    {
        if (_setting == null) _setting = FindAnyObjectByType<Setting>();
        if (_randomGacha == null) _randomGacha = FindAnyObjectByType<RandomGacha>(FindObjectsInactive.Include);
        if (_playerBehave == null) _playerBehave = FindAnyObjectByType<PlayerBehave>(FindObjectsInactive.Include);

        AddSpeedPanel();
        StyleScreen();
        SetPrice();
        SetLevel();

        if (inventory != null) inventory.onClick.AddListener(OpenInventory);

        // 버튼에 마우스를 올리면 사기 전에 효과를 미리 보여 준다
        for (int i = 0; i < upgradePanel.Length; i++)
        {
            int num = i;
            AddHover(upgradePanel[i], () => UpgradeHint(num));
        }
        for (int i = 0; i < skillPanel.Length; i++)
        {
            Button button = skillPanel[i];
            AddHover(button, () => SkillHint(button));
        }
        AddHover(inventory, () => "아이템과 맹파워를\n바꿔 낄 수 있습니다. ");

        UpdatePriceText();
    }

    #region 화면의 크기 맞추기
    private const float ShownY = -35.5f;        // 창이 게임 화면의 위아래에 꼭 맞는 자리
    private const float PictureX = 284f;        // 상점 주인 (그림 128x73점)
    private const float PictureY = 119f;
    private const float NameSize = 20f;
    private const float PriceSize = 22f;

    // 강화의 이름. 순서는 GameBalance 의 Upgrade... 번호 (씬의 글자는 2022년의 것이라 쓰지 않는다)
    private static readonly string[] _upgradeNames = new string[GameBalance.UpgradeCount];

    private static void NameUpgrades()
    {
        _upgradeNames[GameBalance.UpgradeAttack] = "공격력";
        _upgradeNames[GameBalance.UpgradeHealth] = "체력";
        _upgradeNames[GameBalance.UpgradeMoney] = "버는 돈";
        _upgradeNames[GameBalance.UpgradeDefence] = "방어력";
        _upgradeNames[GameBalance.UpgradeEnemy] = "적 레벨";
        _upgradeNames[GameBalance.UpgradeSpeed] = "이속";
    }

    // 강화 칸이 놓이는 순서 (적 레벨은 늘 맨 끝)와 자리. 씬의 다섯 칸이 있던 너비를 여섯이 나눠 쓴다
    private static readonly int[] _panelOrder =
    {
        GameBalance.UpgradeAttack, GameBalance.UpgradeHealth, GameBalance.UpgradeMoney,
        GameBalance.UpgradeDefence, GameBalance.UpgradeSpeed, GameBalance.UpgradeEnemy,
    };
    private const float PanelsLeft = -915.8f;
    private const float PanelsRight = 303.8f;
    private const float PanelGap = 6.6f;

    // 씬에는 강화 칸이 다섯뿐이다. 방어력 칸을 베껴 이속 칸을 만들고, 여섯 칸을 나란히 다시 놓는다
    private void AddSpeedPanel()
    {
        if (upgradePanel.Length >= GameBalance.UpgradeCount) return;

        Button source = upgradePanel[GameBalance.UpgradeDefence];
        Button panel = Instantiate(source, source.transform.parent);
        panel.name = "SpeedUpgradePanel";
        panel.transform.SetSiblingIndex(source.transform.GetSiblingIndex() + 1);
        panel.onClick = new Button.ButtonClickedEvent();        // 베낀 칸에는 방어력을 사는 일이 걸려 있다
        panel.onClick.AddListener(() => SelectUpgradePanel(GameBalance.UpgradeSpeed));
        panel.onClick.AddListener(() => SoundClips.Play(Sfx.Click));
        UiJuice.Attach(panel);

        Image icon = panel.transform.Find("EffectImage").GetComponent<Image>();
        icon.sprite = UiArt.Instance.Speed;
        icon.color = UiArt.SpeedTint;

        System.Array.Resize(ref upgradePanel, GameBalance.UpgradeCount);
        System.Array.Resize(ref price, GameBalance.UpgradeCount);
        upgradePanel[GameBalance.UpgradeSpeed] = panel;

        float width = (PanelsRight - PanelsLeft - PanelGap * (_panelOrder.Length - 1)) / _panelOrder.Length;
        for (int i = 0; i < _panelOrder.Length; i++)
        {
            RectTransform rect = (RectTransform)upgradePanel[_panelOrder[i]].transform;
            rect.sizeDelta = new Vector2(width, rect.sizeDelta.y);
            rect.anchoredPosition = new Vector2(PanelsLeft + width * 0.5f + i * (width + PanelGap), rect.anchoredPosition.y);
        }
    }

    // 씬에 놓인 것들의 글씨를 줄이고, 그림의 점 크기를 다른 화면과 맞춘다
    private void StyleScreen()
    {
        NameUpgrades();
        for (int i = 0; i < upgradePanel.Length; i++)
        {
            Transform panel = upgradePanel[i].transform;
            Image icon = panel.Find("EffectImage").GetComponent<Image>();
            UiKit.SizeByDots(icon, UiKit.BigDot);
            icon.rectTransform.anchoredPosition = new Vector2(0f, 80f);

            // 이름과 값은 크기를 줄여 놓은 옛 글자(Text)라서, 다른 글자와 같은 것으로 바꿔 놓는다
            Text oldName = panel.Find("EffectNameText").GetComponent<Text>();
            NewLabel(panel, "Name", _upgradeNames[i] + " UP+", NameSize, -4f);
            oldName.gameObject.SetActive(false);
            Text oldPrice = panel.Find("GoldText").GetComponent<Text>();
            NewLabel(panel, "Price", "", PriceSize, -104f);
            oldPrice.gameObject.SetActive(false);
            Shrink(panel.Find("LvText"), 18f).rectTransform.anchoredPosition = new Vector2(0f, -38f);
            InkButton.Attach(upgradePanel[i].image).Collect();
        }

        for (int i = 0; i < skillPanel.Length; i++)
        {
            Transform button = skillPanel[i].transform;
            Transform count = button.Find("SkillCount");
            TextMeshProUGUI label = Shrink(button.Find("Text (TMP)"), count != null ? NameSize : 23f);
            if (button.name == "RandomSkillButton") label.text = "맹파워 뽑기";
            TextMeshProUGUI price = Shrink(button.Find("PriceText"), PriceSize);
            if (count != null) Shrink(count, 18f);
            InkButton.Attach(skillPanel[i].image).Collect().Leave(price);      // 값은 단추의 옆에 있다
        }

        Shrink(_storeBuyPanelText.transform, 24f);
        Transform coin = _playerCoin.transform.parent;
        UiKit.SizeByDots(coin.GetComponent<Image>(), UiKit.Dot);
        ((RectTransform)coin).anchoredPosition = new Vector2(-862f, 420f);
        Shrink(_playerCoin.transform, 30f).alignment = TextAlignmentOptions.Left;
        _playerCoin.textWrappingMode = TextWrappingModes.NoWrap;
        _playerCoin.rectTransform.anchoredPosition = new Vector2(168f, 0f);

        Transform man = transform.Find("StoreManImage");
        if (man != null)
        {
            UiKit.SizeByDots(man.GetComponent<Image>(), UiKit.BigDot);
            ((RectTransform)man).anchoredPosition = new Vector2(PictureX, PictureY);
        }

        Transform back = transform.Find("BackButton");
        if (back != null)
        {
            Image image = back.GetComponent<Image>();
            image.type = Image.Type.Simple;
            UiKit.SizeByDots(image, UiKit.BigDot);
        }

        if (inventory != null)
        {
            UiKit.SizeByDots(inventory.image, UiKit.BigDot);
            Text oldLabel = inventory.GetComponentInChildren<Text>(true);
            if (oldLabel != null)
            {
                NewLabel(inventory.transform, "Label", "가방", NameSize, 68f);
                oldLabel.gameObject.SetActive(false);
            }
        }
    }

    private static TextMeshProUGUI Shrink(Transform target, float size)
    {
        TextMeshProUGUI text = target.GetComponent<TextMeshProUGUI>();
        UiKit.UseGameFont(text);
        text.enableAutoSizing = false;
        text.enableVertexGradient = false;
        text.fontSize = size;
        text.color = Color.white;
        return text;
    }

    private static void NewLabel(Transform parent, string objectName, string label, float size, float y)
    {
        TextMeshProUGUI text = UiKit.NewText(objectName, parent, label, size, Color.white, TextAlignmentOptions.Center);
        text.richText = true;
        text.rectTransform.anchoredPosition = new Vector2(0f, y);
        text.rectTransform.sizeDelta = new Vector2(230f, 36f);
    }
    #endregion

    public void SetLevel()
    {
        for (int i = 0; i < upgradePanel.Length; i++)
        {
            lvText[i] = upgradePanel[i].transform.Find("LvText").GetComponent<TextMeshProUGUI>();
        }
    }

    public void SetPrice()
    {
        priceText.Clear();
        for (int i = 0; i < upgradePanel.Length; i++)
        {
            priceText.Add(upgradePanel[i].transform.Find("Price").GetComponent<TextMeshProUGUI>());
        }

        for (int i = 0; i < skillPanel.Length; i++)
        {
            skillPricetext[i] = skillPanel[i].transform.Find("PriceText").GetComponent<TextMeshProUGUI>();

            // 뽑기와 회복약 버튼은 씬에서의 순서가 아니라 이름으로 찾는다
            if (skillPanel[i].name == "RandomSkillButton") _gachaButton = skillPanel[i];
            else if (skillPanel[i].name == "HealingButton") _potionButton = skillPanel[i];
        }

        _skillCountText[0] = skillPanel[0].transform.Find("SkillCount").GetComponent<TextMeshProUGUI>();
        _skillCountText[1] = skillPanel[1].transform.Find("SkillCount").GetComponent<TextMeshProUGUI>();

        if (_potionButton != null)
        {
            Transform label = _potionButton.transform.Find("Text (TMP)");
            if (label != null) _potionLabel = label.GetComponent<TextMeshProUGUI>();
        }
    }

    #region 가격
    /// <summary>강화 한 단계의 지금 가격 (할인 적용).</summary>
    public int UpgradePrice(int num)
    {
        return GameManager.Discount(GameBalance.UpgradePrice(num, GameManager.Run.upgradeLevel[num]));
    }

    /// <summary>num 0: 공격 스킬, 1: 회복 스킬, 2: 뽑기, 3: 회복약 의 지금 가격 (할인 적용).</summary>
    public int SkillPrice(int num)
    {
        int enemyMoney = GameManager.EnemyMoneyNow;

        switch (num)
        {
            case GameBalance.SkillAttack: return GameManager.passive_TheKing ? 0 : GameManager.Discount(GameBalance.AttackSkillPrice(enemyMoney));
            case GameBalance.SkillHeal: return GameManager.passive_TheKing ? 0 : GameManager.Discount(GameBalance.HealSkillPrice(enemyMoney));
            case SkillGacha: return GameManager.Discount(GameBalance.GachaPrice(GameManager.Run.gachaCount));
            case SkillPotion: return GameManager.passive_TheKing ? 0 : GameManager.Discount(GameBalance.PotionPrice(enemyMoney));
            default: return 0;
        }
    }

    private TextMeshProUGUI PriceTextOf(Button button)
    {
        for (int i = 0; i < skillPanel.Length; i++)
        {
            if (skillPanel[i] == button) return skillPricetext[i];
        }
        return null;
    }

    /// <summary>상점의 모든 글자(가격, 단계, 스킬 수, 가진 돈)를 지금 값으로 맞춘다.</summary>
    public void UpdatePriceText()
    {
        if (priceText.Count == 0 || GameManager.Run == null) return;   // 아직 Start 전

        RunData run = GameManager.Run;
        passive_Sale = GameManager.passive_Sale ? GameBalance.SaleDivisor : 1;

        for (int i = 0; i < priceText.Count; i++)
        {
            bool max = run.upgradeLevel[i] >= GameBalance.UpgradeMaxLevel(i);
            price[i] = max ? 0 : UpgradePrice(i);
            priceText[i].text = max ? "최대" : $"$ {price[i]:N0}";
            lvText[i].text = $"레벨 {run.upgradeLevel[i]}";
        }

        for (int i = 0; i < skillPrice.Length; i++) skillPrice[i] = SkillPrice(i);

        skillPricetext[0].text = $"$ {skillPrice[GameBalance.SkillAttack]:N0}";
        skillPricetext[1].text = $"$ {skillPrice[GameBalance.SkillHeal]:N0}";

        TextMeshProUGUI gachaPrice = PriceTextOf(_gachaButton);
        if (gachaPrice != null) gachaPrice.text = _randomGacha != null && _randomGacha.RemainingCount == 0 ? "-" : $"$ {skillPrice[SkillGacha]:N0}";

        TextMeshProUGUI potionPrice = PriceTextOf(_potionButton);
        if (potionPrice != null) potionPrice.text = $"$ {skillPrice[SkillPotion]:N0}";
        if (_potionLabel != null) _potionLabel.text = "체력 회복";

        _skillCountText[0].text = $"({run.skillCount[0]}/{GameManager.SkillLimit(0)})";
        _skillCountText[1].text = $"({run.skillCount[1]}/{GameManager.SkillLimit(1)})";

        _playerCoin.text = string.Format("{0}＄", run.money);
    }
    #endregion

    #region 사기 (씬의 버튼이 이름으로 부른다)
    /// <summary>num 2: 맹파워 뽑기, 3: 회복약. (공격·회복 스킬은 SkillUI.BuySkills)</summary>
    public void BuySkills(int num)
    {
        RunData run = GameManager.Run;

        if (num == SkillPotion)
        {
            if (run.health >= GameManager.MaxHealth) { Refuse("체력이 이미 가득합니다. "); return; }

            int cost = SkillPrice(SkillPotion);
            if (run.money < cost) { Refuse("돈이 모자랍니다. "); return; }

            GameManager.AddMoney(-cost);
            int healed = GameManager.HealByRatio(GameBalance.PotionRatio);
            SoundClips.Play(Sfx.Heal);

            if (GameManager.passive_TheKing) SetText("'왕은 돈을 내지 않습니다' ");
            else SetText($"체력이 {healed} 찼습니다. ");
        }
        else if (num == SkillGacha)
        {
            if (GameManager._isGacha) return;
            if (_randomGacha.RemainingCount == 0) { Refuse("더 뽑을 맹파워가 없습니다. "); return; }

            int cost = SkillPrice(SkillGacha);
            if (run.money < cost) { Refuse("돈이 모자랍니다. "); return; }

            GameManager.AddMoney(-cost);
            run.gachaCount++;

            GameManager._isGacha = true;
            _randomGacha.SetPassiveItem();
            SoundClips.instance.StopSound();
            SoundClips.Play(Sfx.Buy);

            SetText("무엇이 나올까요! ");
        }

        UpdatePriceText();
        if (PlayerBehave.instance != null) PlayerBehave.instance._stateUI.UpdateStateText();
    }

    public void SelectUpgradePanel(int num)
    {
        RunData run = GameManager.Run;

        if (run.upgradeLevel[num] >= GameBalance.UpgradeMaxLevel(num)) { Refuse("더 올릴 수 없습니다. "); return; }

        int cost = UpgradePrice(num);
        if (run.money < cost) { Refuse("돈이 모자랍니다. "); return; }

        GameManager.AddMoney(-cost);
        run.upgradeLevel[num]++;

        UpgradeState(num);
        SoundClips.Play(Sfx.Upgrade, 1f, num == GameBalance.UpgradeEnemy ? 0.75f : 1f);      // 적을 강하게 할 때는 낮게
    }

    /// <summary>살 수 없다: 까닭을 말하고 안 된다는 소리를 낸다.</summary>
    public void Refuse(string text)
    {
        SetText(text);
        SoundClips.Play(Sfx.Denied);
    }

    public void UpgradeState(int num)
    {
        // 캐릭터와 맹파워의 배율 때문에, 실제로 오르는 값은 강화 한 단계의 값과 다를 수 있다
        int attack = GameManager.Attack, health = GameManager.MaxHealth, defence = GameManager.Defence, speed = GameManager.Speed;
        GameManager.Recalculate();

        if (num == GameBalance.UpgradeAttack) SetText($"공격력이 {GameManager.Attack - attack} 올랐습니다. ");
        else if (num == GameBalance.UpgradeHealth)
        {
            int gained = GameManager.MaxHealth - health;
            GameManager.Heal(gained);
            SetText($"체력이 {gained} 올랐습니다. ");
        }
        else if (num == GameBalance.UpgradeMoney) SetText($"이제 돈을 {GameManager.MoneyValue}배로 법니다. ");
        else if (num == GameBalance.UpgradeDefence) SetText($"방어력이 {GameManager.Defence - defence} 올랐습니다. ");
        else if (num == GameBalance.UpgradeSpeed) SetText($"이속이 {GameManager.Speed - speed} 올랐습니다. ");
        else if (num == GameBalance.UpgradeEnemy)
        {
            int level = GameManager.EnemyLevel;
            SetText($"적이 세졌습니다. (레벨 {level}, 잡으면 ${(long)GameManager.EnemyMoneyNow * GameManager.MoneyValue}) ");
        }

        SetIdle(2.5f, _idle.Begin(this)).Forget();

        // 능력치·화면 글자 갱신
        if (PlayerBehave.instance != null) PlayerBehave.instance.PassiveApply();
        else UpdatePriceText();
    }

    private async UniTaskVoid SetIdle(float value, CancellationToken stop)
    {
        await Waits.Seconds(value, stop);
        if (!_ischatting && !_leaving) SetText("어떤게 좋으신가요? ");
        _idle.End(stop);
    }
    #endregion

    #region 열기, 닫기
    public void SetStoreUI()
    {
        Sequence seq = DOTween.Sequence().SetLink(gameObject);

        GameManager._isStoresetting = true;
        _leaving = false;
        UpdatePriceText();

        seq.Append(transform.DOLocalMoveY(ShownY, 0.7f).SetEase(Ease.OutElastic));

        float time = 0.45f;
        for (int i = 0; i < upgradePanel.Length; i++)
        {
            seq.Insert(time, upgradePanel[i].transform.DOLocalMoveY(-280, 0.4f).SetEase(Ease.OutElastic));
            time += 0.09f;
        }

        seq.Insert(time, skillPanel[0].transform.DOLocalMoveX(-770, 0.2f));
        seq.Insert(time + 0.08f, skillPanel[1].transform.DOLocalMoveX(-770, 0.2f));
        seq.Insert(time + 0.16f, skillPanel[3].transform.DOLocalMoveX(90, 0.2f));
        seq.Insert(time + 0.24f, skillPanel[2].transform.DOLocalMoveX(90, 0.2f));
        seq.Insert(time + 0.32f, inventory.transform.DOLocalMoveX(760, 0.2f));

        seq.AppendCallback(() => GameManager._isStoresetting = false);

        AblingButtons(true);

        SetText("어서와... ");
    }

    /// <summary>상점을 닫는다. 이미 닫는 중이면 false.</summary>
    public bool GetBackStoreUI()
    {
        if (_leaving) return false;
        _leaving = true;

        CloseInventory();
        SoundClips.Play(Sfx.Close);

        Sequence seq = DOTween.Sequence().SetLink(gameObject);

        SoundClips.instance.PlayFieldBgm();

        AblingButtons(false);

        SetText("잘가... ");

        float time = 0f;
        for (int i = 0; i < upgradePanel.Length; i++)
        {
            seq.Insert(time, upgradePanel[i].transform.DOLocalMoveY(-700, 0.2f));
            time += 0.05f;
        }

        seq.Insert(time, inventory.transform.DOLocalMoveX(1100, 0.2f));
        seq.Insert(time, skillPanel[0].transform.DOLocalMoveX(-1150, 0.2f));
        seq.Insert(time + 0.05f, skillPanel[1].transform.DOLocalMoveX(-1150, 0.2f));
        seq.Insert(time + 0.1f, skillPanel[3].transform.DOLocalMoveX(716, 0.15f));
        seq.Insert(time + 0.15f, skillPanel[2].transform.DOLocalMoveX(716, 0.15f));

        seq.Append(transform.DOLocalMoveY(-1250, 0.4f).SetEase(Ease.OutQuad));
        seq.AppendCallback(() => PlayerBehave._playerState = PlayerBehave.PlayerState.IDLE);
        return true;
    }

    public void AblingButtons(bool _is)
    {
        for (int i = 0; i < allStoreButton.Length; i++)
        {
            if (allStoreButton[i] != null) allStoreButton[i].enabled = _is;
        }
    }
    #endregion

    #region 인벤토리
    public void OpenInventory()
    {
        if (_leaving || GameManager._isGacha || PlayerBehave._playerState != PlayerBehave.PlayerState.INSTORE) return;
        if (Inventory != null) Inventory.Open();
    }

    /// <summary>가방 화면 (처음 쓸 때 만든다). 상점과 Tab 창이 함께 쓴다.</summary>
    public InventoryUI Inventory
    {
        get
        {
            if (_inventoryUI == null)
            {
                Transform back = transform.Find("BackButton");
                Image backImage = back != null ? back.GetComponent<Image>() : null;
                _inventoryUI = InventoryUI.Create(_randomGacha, backImage != null ? backImage.sprite : null);
            }
            return _inventoryUI;
        }
    }

    /// <summary>인벤토리가 열려 있으면 닫는다. 닫았으면 true.</summary>
    public bool CloseInventory()
    {
        if (_inventoryUI == null || !_inventoryUI.IsOpen) return false;

        _inventoryUI.Close();
        return true;
    }
    #endregion

    #region 미리 보기 (마우스를 올렸을 때)
    private void AddHover(Button button, System.Func<string> text)
    {
        if (button == null) return;

        EventTrigger trigger = button.GetComponent<EventTrigger>();
        if (trigger == null) trigger = button.gameObject.AddComponent<EventTrigger>();

        EventTrigger.Entry enter = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
        enter.callback.AddListener(_ => ShowHint(text()));
        trigger.triggers.Add(enter);
    }

    // 미리 보기는 한 글자씩 찍지 않고 바로 보여 준다 (여러 버튼을 훑어볼 때 답답하지 않게)
    private void ShowHint(string text)
    {
        if (string.IsNullOrEmpty(text) || GameManager.Run == null) return;
        if (_leaving || GameManager._isGacha || GameManager._isStoresetting) return;
        if (PlayerBehave._playerState != PlayerBehave.PlayerState.INSTORE) return;
        if (_inventoryUI != null && _inventoryUI.IsOpen) return;

        _typing.Stop();
        _typeSkipSerial = _typeSerial;
        _typingChars = null;
        _ischatting = false;
        _idle.Stop();

        _storeBuyPanelText.text = text;
    }

    private string UpgradeHint(int num)
    {
        RunData run = GameManager.Run;
        if (run.upgradeLevel[num] >= GameBalance.UpgradeMaxLevel(num)) return "더 올릴 수 없습니다. ";

        if (num == GameBalance.UpgradeMoney)
        {
            int now = GameManager.MoneyValue;
            return $"버는 돈 {now}배 → {now + GameBalance.MoneyValuePerLevel}배\n적과 코인이 주는\n돈이 늘어납니다. ";
        }

        if (num == GameBalance.UpgradeEnemy)
        {
            int level = GameManager.EnemyLevel;
            long now = (long)commonEnemyData.Money(level) * GameManager.MoneyValue;
            long next = (long)commonEnemyData.Money(level + 1) * GameManager.MoneyValue;
            return $"적 레벨 {level} → {level + 1}\n더 세지지만 잡으면\n${now} → ${next} ";
        }

        if (num == GameBalance.UpgradeSpeed)
        {
            return $"이속 {GameManager.Speed} → {GameManager.Speed + GameBalance.SpeedPerLevel}  (적 {commonEnemyData.Speed(GameManager.EnemyLevel)})\n동굴에서 더 빨리 걷고,\n적보다 높으면 먼저 때립니다. ";
        }

        // 낀 것들의 효과까지 넣은 실제 값을 보여 주려고, 한 단계 올린 것으로 잠깐 계산해 본다
        int attack = GameManager.Attack, health = GameManager.MaxHealth, defence = GameManager.Defence;
        run.upgradeLevel[num]++;
        GameManager.Recalculate();
        int nextAttack = GameManager.Attack, nextHealth = GameManager.MaxHealth, nextDefence = GameManager.Defence;
        run.upgradeLevel[num]--;
        GameManager.Recalculate();

        if (num == GameBalance.UpgradeAttack) return $"공격력 {attack} → {nextAttack} ";
        if (num == GameBalance.UpgradeHealth) return $"최대 체력 {health} → {nextHealth}\n(오른 만큼 체력도 찹니다) ";
        return $"방어력 {defence} → {nextDefence}\n받는 피해가 줄어듭니다. ";
    }

    private string SkillHint(Button button)
    {
        RunData run = GameManager.Run;

        if (button == _gachaButton)
        {
            int remaining = _randomGacha != null ? _randomGacha.RemainingCount : 0;
            if (remaining == 0) return "맹파워를 모두 모았습니다. ";
            return $"맹파워 뽑기 (남은 것 {remaining}개)\n아이템에는 없는\n아주 특별한 힘이 나옵니다. ";
        }
        if (button == _potionButton)
        {
            return $"지금 바로 체력을\n조금 채웁니다.\n(체력 {run.health}/{GameManager.MaxHealth}) ";
        }
        if (skillPanel.Length > 0 && button == skillPanel[0])
        {
            return $"공격 스킬 ({run.skillCount[GameBalance.SkillAttack]}/{GameManager.SkillLimit(GameBalance.SkillAttack)})\n때릴 때마다 1개를 씁니다\nShift+클릭: 가득 사기 ";
        }
        if (skillPanel.Length > 1 && button == skillPanel[1])
        {
            return $"회복 스킬 ({run.skillCount[GameBalance.SkillHeal]}/{GameManager.SkillLimit(GameBalance.SkillHeal)})\n싸울 때 체력을 조금 채웁니다\nShift+클릭: 가득 사기 ";
        }
        return null;
    }
    #endregion

    #region 상점 주인의 말
    public void SetText(string text)
    {
        ShowStoreBehave(text, _typing.Begin(this)).Forget();
    }

    /// <summary>상점 주인의 말을 한 글자씩 찍는다.</summary>
    private async UniTaskVoid ShowStoreBehave(string text, CancellationToken stop)
    {
        _ischatting = true;
        char[] chars = text.ToCharArray();
        int serial = ++_typeSerial;
        _typingChars = chars;

        for (int i = 1; i <= chars.Length; i++)
        {
            if (serial <= _typeSkipSerial) break;   // 클릭으로 이미 다 보여 줬다
            _storeBuyPanelText.SetCharArray(chars, 0, i);
            await Waits.Seconds(0.04f, stop);
        }
        if (serial == _typeSerial) _typingChars = null;
        _ischatting = false;
        _typing.End(stop);
    }

    // 버튼의 onClick(Update 단계) 뒤에 확인해야 "방금 누른 버튼이 띄운 말"이 바로 넘겨지지 않는다
    private void LateUpdate()
    {
        if (_typingChars != null && !PauseMenu.IsOpen && Input.GetMouseButtonDown(0)) CompleteTyping();
    }

    /// <summary>찍고 있는 말을 끝까지 한 번에 보여 준다. 찍고 있는 말이 없으면 false.</summary>
    public bool CompleteTyping()
    {
        if (_typingChars == null) return false;

        _typeSkipSerial = _typeSerial;
        _storeBuyPanelText.SetCharArray(_typingChars, 0, _typingChars.Length);
        _typingChars = null;
        _ischatting = false;
        return true;
    }
    #endregion
}
