using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 화면 왼쪽 위에 늘 떠 있는 작은 상태 표시: 돈, 체력 막대, 능력치, 장착한 아이템, 캐릭터와 콤보, 전용 커맨드의 숙련,
/// 지금 있는 곳(동굴이면 위험도)과 플레이 시간.
/// 값은 매 프레임 <see cref="GameManager.Run"/> 에서 읽어 오므로 따로 갱신을 부를 필요가 없다.
/// 자세한 정보는 Tab 으로 여는 상태창에 있고(<see cref="StateUI"/>), 그 창이 열려 있는 동안에는 숨는다.
/// </summary>
public class PlayerHud : MonoBehaviour
{
    private const float Width = 343f;
    public const float Height = 304f;
    private const float Left = 22f;
    public const float Top = 97f;
    private const float Pad = 14f;

    private static readonly Color Gold = new Color(1f, 0.82f, 0.32f, 1f);
    private static readonly Color Dim = new Color(0.8f, 0.8f, 0.84f, 1f);

    private RandomGacha _gacha;
    private CanvasGroup _group;

    private TextMeshProUGUI _money;
    private RectTransform _coin;
    private HpBar _hp;
    private RectTransform _heart;
    private TextMeshProUGUI _hpText;
    private TextMeshProUGUI _stats;
    private TextMeshProUGUI _place;
    private Image _face;
    private TextMeshProUGUI _name;
    private TextMeshProUGUI _combo;
    private Image _comboTime;
    private TextMeshProUGUI _mastery;
    private readonly Image[] _items = new Image[GameBalance.EquipSlotCount];

    private float _shownMoney = -1f;
    private int _targetMoney = -1;
    private float _moneyPop;
    private int _statsKey = -1;
    private int _itemsKey = -1;
    private int _placeKey = -1;
    private int _lastHealth = -1;
    private float _heartPop;
    private int _characterKey = -1;
    private int _comboSerial = -1;
    private int _comboShown = -1;
    private float _comboPop;
    private int _masteryKey = -1;

    public static PlayerHud Create(Transform canvas, RandomGacha gacha)
    {
        RectTransform inside;
        Image frame = UiKit.NewBox("PlayerHud", canvas, new Color(0.8f, 0.8f, 0.85f, 1f), new Color(0.03f, 0.03f, 0.05f, 0.94f), 3f, out inside);
        UiKit.PlaceTopLeft(frame.rectTransform, Left, Top, Width, Height);
        frame.transform.SetAsFirstSibling();        // Tab 으로 여는 상태창이 이 위를 덮는다

        PlayerHud hud = frame.gameObject.AddComponent<PlayerHud>();
        hud._group = frame.gameObject.AddComponent<CanvasGroup>();
        hud._group.blocksRaycasts = false;
        hud._group.interactable = false;
        hud._gacha = gacha;
        hud.Build(inside);
        return hud;
    }

    private void Build(RectTransform root)
    {
        // 돈
        Image coin = UiKit.NewImage("Coin", root, Color.white, PixelArt.Coin);
        UiKit.PlaceTopLeft(coin.rectTransform, Pad - 4f, 10f, 40f, 40f);
        _coin = coin.rectTransform;
        _coin.pivot = new Vector2(0.5f, 0.5f);
        _coin.anchoredPosition += new Vector2(20f, -20f);

        _money = UiKit.NewText("Money", root, "$ 0", 31f, Gold);
        UiKit.PlaceTopLeft(_money.rectTransform, 62f, 10f, 260f, 40f);

        // 체력
        Image heart = UiKit.NewImage("Heart", root, Color.white, PixelArt.Heart);
        UiKit.PlaceTopLeft(heart.rectTransform, Pad, 62f, 30f, 27f);
        _heart = heart.rectTransform;
        _heart.pivot = new Vector2(0.5f, 0.5f);
        _heart.anchoredPosition += new Vector2(15f, -13.5f);

        _hp = HpBar.Create("Hp", root, Gold, new Color(0.85f, 0.85f, 0.9f, 1f));
        UiKit.PlaceTopLeft((RectTransform)_hp.transform, 54f, 63f, 172f, 25f);

        _hpText = UiKit.NewText("HpText", root, "", 20f, Color.white);
        UiKit.PlaceTopLeft(_hpText.rectTransform, 236f, 60f, 100f, 30f);

        // 능력치
        _stats = UiKit.NewText("Stats", root, "", 21f, Dim);
        UiKit.PlaceTopLeft(_stats.rectTransform, Pad, 100f, Width - Pad * 2f, 28f);

        // 장착한 아이템
        for (int i = 0; i < _items.Length; i++)
        {
            Image icon = UiKit.NewImage("Item" + i, root, Color.white);
            UiKit.PlaceTopLeft(icon.rectTransform, Pad - 2f + i * 48f, 134f, 42f, 42f);
            icon.preserveAspect = true;
            icon.enabled = false;
            _items[i] = icon;
        }

        // 캐릭터와 콤보
        Image faceBack = UiKit.NewImage("FaceBack", root, Color.black);
        UiKit.PlaceTopLeft(faceBack.rectTransform, Pad - 2f, 184f, 32f, 32f);
        _face = UiKit.NewImage("Face", faceBack.transform, Color.white);
        UiKit.Stretch(_face.rectTransform);

        _name = UiKit.NewText("Name", root, "", 21f, Color.white);
        UiKit.PlaceTopLeft(_name.rectTransform, Pad + 38f, 186f, 160f, 28f);

        // 오른쪽 끝을 축으로 커졌다 작아진다
        _combo = UiKit.NewText("Combo", root, "", 24f, Dim, TextAlignmentOptions.Right);
        RectTransform comboRect = _combo.rectTransform;
        comboRect.anchorMin = comboRect.anchorMax = new Vector2(0f, 1f);
        comboRect.pivot = new Vector2(1f, 0.5f);
        comboRect.anchoredPosition = new Vector2(Width - 6f - Pad, -200f);
        comboRect.sizeDelta = new Vector2(170f, 30f);

        // 전투 밖에서 콤보가 남아 있는 시간
        Image timeBack = UiKit.NewImage("ComboTimeBack", root, new Color(1f, 1f, 1f, 0.1f));
        UiKit.PlaceTopLeft(timeBack.rectTransform, Pad - 2f, 220f, Width - Pad * 2f - 2f, 4f);
        _comboTime = UiKit.NewImage("ComboTime", timeBack.transform, Color.white);
        _comboTime.rectTransform.anchorMin = Vector2.zero;
        _comboTime.rectTransform.anchorMax = new Vector2(0f, 1f);
        _comboTime.rectTransform.offsetMin = Vector2.zero;
        _comboTime.rectTransform.offsetMax = Vector2.zero;

        // 전용 커맨드의 숙련 (이 캐릭터로 잡은 적 수)
        _mastery = UiKit.NewText("Mastery", root, "", 18f, Dim);
        UiKit.PlaceTopLeft(_mastery.rectTransform, Pad, 229f, Width - Pad * 2f, 24f);

        // 지금 있는 곳, 플레이 시간
        Image line = UiKit.NewImage("Line", root, new Color(1f, 1f, 1f, 0.18f));
        UiKit.PlaceTopLeft(line.rectTransform, Pad - 4f, 256f, Width - Pad * 2f + 2f, 2f);

        _place = UiKit.NewText("Place", root, "", 19f, Dim);
        UiKit.PlaceTopLeft(_place.rectTransform, Pad, 263f, Width - Pad * 2f, 26f);
    }

    private void Update()
    {
        _group.alpha = Mathf.MoveTowards(_group.alpha, StateUI.IsPanelOpen ? 0f : 1f, Time.unscaledDeltaTime * 8f);

        RunData run = GameManager.Run;
        if (run == null) return;

        UpdateMoney(run);
        UpdateHealth(run);
        UpdateStats();
        UpdateItems(run);
        UpdateCharacter(run);
        UpdatePlace(run);
    }

    // 캐릭터의 얼굴과 이름, 콤보(바뀌면 통 튄다), 전용 커맨드가 열리기까지 남은 수
    private void UpdateCharacter(RunData run)
    {
        int who = Characters.Current;
        Color mine = Characters.Color(who);

        if (_characterKey != who)
        {
            _characterKey = who;
            _face.sprite = PixelArt.Face(who);
            _name.text = Characters.Name(who);
            _name.color = mine;
            _comboTime.color = mine;
            _comboShown = -1;
            _masteryKey = -1;
        }

        if (_comboSerial != Combo.Serial)
        {
            if (_comboSerial >= 0) _comboPop = 1f;
            _comboSerial = Combo.Serial;
        }

        int combo = Combo.Count;
        if (_comboShown != combo)
        {
            _comboShown = combo;
            _combo.text = "COMBO x" + combo;
        }

        _comboPop = Mathf.MoveTowards(_comboPop, 0f, 5f * Time.unscaledDeltaTime);
        float pop = Mathf.Sin(_comboPop * Mathf.PI);
        _combo.rectTransform.localScale = Vector3.one * (1f + pop * (Combo.Rose ? 0.35f : -0.2f));
        _combo.color = combo > 0 ? Color.Lerp(mine, Color.white, pop) : new Color(0.5f, 0.5f, 0.55f, 1f);

        // 남은 시간은 걸어 다닐 때만 줄어든다 (상점·이벤트에서는 멈춰 있고, 전투에 들어가면 다시 가득 찬다)
        bool battle = PlayerBehave._playerState == PlayerBehave.PlayerState.BATTLE;
        float left = combo <= 0 ? 0f : (battle ? 1f : Mathf.Clamp01(Combo.TimeLeft / GameBalance.ComboFieldTime));
        _comboTime.rectTransform.anchorMax = new Vector2(left, 1f);

        int kills = Mathf.Min(Profile.Kills(who), GameBalance.CommandKills(GameBalance.CommandCount - 1));
        int key = who * 100 + kills;
        if (key == _masteryKey) return;
        _masteryKey = key;

        string tint = "#" + ColorUtility.ToHtmlStringRGB(mine);
        string text = "";
        for (int slot = 0; slot < GameBalance.CommandCount; slot++)
        {
            int need = GameBalance.CommandKills(slot);
            bool learned = kills >= need;
            if (slot > 0) text += "  ›  ";
            text += learned
                ? $"<color={tint}>{Characters.CommandName(who, slot)}</color>"
                : $"{Characters.CommandName(who, slot)} {Mathf.Min(kills, need)}/{need}";
        }
        _mastery.text = text;
    }

    // 돈: 숫자가 드르륵 따라가고, 벌면 동전이 통 튄다
    private void UpdateMoney(RunData run)
    {
        if (_targetMoney != run.money)
        {
            if (_targetMoney >= 0 && run.money > _targetMoney) _moneyPop = 1f;
            if (_targetMoney < 0) _shownMoney = run.money;
            _targetMoney = run.money;
        }

        if (!Mathf.Approximately(_shownMoney, _targetMoney))
        {
            float gap = Mathf.Abs(_targetMoney - _shownMoney);
            _shownMoney = Mathf.MoveTowards(_shownMoney, _targetMoney, Mathf.Max(30f, gap * 8f) * Time.unscaledDeltaTime);
        }

        int shown = Mathf.RoundToInt(_shownMoney);
        string text = "$ " + shown.ToString("N0");
        if (_money.text != text) _money.text = text;

        _moneyPop = Mathf.MoveTowards(_moneyPop, 0f, 5f * Time.unscaledDeltaTime);
        float pop = Mathf.Sin(_moneyPop * Mathf.PI);
        _coin.localScale = Vector3.one * (1f + pop * 0.35f);
        _money.color = Color.Lerp(Gold, Color.white, pop);
    }

    private void UpdateHealth(RunData run)
    {
        int max = GameManager.MaxHealth;
        _hp.Set(run.health, max);

        if (_lastHealth != run.health)
        {
            if (_lastHealth >= 0) _heartPop = 1f;
            _lastHealth = run.health;
        }

        string text = run.health + "/" + max;
        if (_hpText.text != text) _hpText.text = text;

        // 하트: 값이 바뀌면 통 튀고, 얼마 안 남으면 두근거린다
        _heartPop = Mathf.MoveTowards(_heartPop, 0f, 4f * Time.unscaledDeltaTime);
        float scale = 1f + Mathf.Sin(_heartPop * Mathf.PI) * 0.4f;
        if (run.health > 0 && run.health <= max * 0.3f) scale += Mathf.Max(0f, Mathf.Sin(Time.unscaledTime * 9f)) * 0.18f;
        _heart.localScale = Vector3.one * scale;
    }

    private void UpdateStats()
    {
        // 공격력은 지금 이 순간의 값이다 (파괴하는 자는 체력이 낮을수록 오른다). 올라 있으면 캐릭터의 색으로 쓴다
        int attack = GameManager.AttackNow;
        bool raised = attack > GameManager.Attack;
        int key = (attack * 2 + (raised ? 1 : 0)) * 73856093 ^ GameManager.Defence * 19349663 ^ GameManager.MoneyValue * 83492791;
        if (key == _statsKey) return;
        _statsKey = key;

        string tint = raised ? ColorUtility.ToHtmlStringRGB(Characters.Color(Characters.Current)) : "FFFFFF";
        _stats.text = $"공격 <color=#{tint}>{attack}</color>   방어 <color=#FFFFFF>{GameManager.Defence}</color>   돈가치 <color=#FFFFFF>{GameManager.MoneyValue}</color>";
    }

    private void UpdateItems(RunData run)
    {
        int key = 17;
        for (int i = 0; i < run.equipped.Length; i++) key = key * 31 + run.equipped[i] + 1;
        if (key == _itemsKey) return;
        _itemsKey = key;

        // 빈칸 없이 왼쪽부터 채운다
        int slot = 0;
        for (int i = 0; i < run.equipped.Length && slot < _items.Length; i++)
        {
            int item = run.equipped[i];
            if (item < 0 || _gacha == null || _gacha.items == null || item >= _gacha.items.Count) continue;

            _items[slot].sprite = _gacha.items[item].passiveImage;
            _items[slot].enabled = true;
            slot++;
        }
        for (; slot < _items.Length; slot++) _items[slot].enabled = false;
    }

    private void UpdatePlace(RunData run)
    {
        PlayerBehave player = PlayerBehave.instance;
        bool cave = player != null && player._isCave;
        int danger = cave && player._setting != null ? player._setting.Danger : 0;
        int seconds = Mathf.FloorToInt(run.playTime);
        int key = (seconds * 2 + (cave ? 1 : 0)) * 8 + danger;
        if (key == _placeKey) return;
        _placeKey = key;

        // 위험도가 높을수록 붉어진다
        string place = "집";
        if (cave)
        {
            string color = danger >= 4 ? "#FF5A5A" : (danger >= 2 ? "#FFB347" : "#FFFFFF");
            place = $"동굴  ·  위험도 <color={color}>{danger}</color>";
        }
        _place.text = $"{place}  ·  {seconds / 60:00}:{seconds % 60:00}";
    }
}
