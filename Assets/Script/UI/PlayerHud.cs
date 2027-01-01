using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 화면 왼쪽 위에 늘 떠 있는 작은 상태 표시: 돈, 체력 막대, 능력치, 장착한 아이템, 지금 있는 곳(동굴이면 위험도)과 플레이 시간.
/// 값은 매 프레임 <see cref="GameManager.Run"/> 에서 읽어 오므로 따로 갱신을 부를 필요가 없다.
/// (자세한 정보는 Tab 으로 여는 상태창에 있다: <see cref="StateUI"/>)
/// </summary>
public class PlayerHud : MonoBehaviour
{
    private const float Width = 343f;
    private const float Height = 236f;
    private const float Left = 22f;
    private const float Top = 97f;
    private const float Pad = 14f;

    private static readonly Color Gold = new Color(1f, 0.82f, 0.32f, 1f);
    private static readonly Color Dim = new Color(0.8f, 0.8f, 0.84f, 1f);

    private RandomGacha _gacha;

    private TextMeshProUGUI _money;
    private RectTransform _coin;
    private HpBar _hp;
    private RectTransform _heart;
    private TextMeshProUGUI _hpText;
    private TextMeshProUGUI _stats;
    private TextMeshProUGUI _place;
    private readonly Image[] _items = new Image[GameBalance.EquipSlotCount];

    private float _shownMoney = -1f;
    private int _targetMoney = -1;
    private float _moneyPop;
    private int _statsKey = -1;
    private int _itemsKey = -1;
    private int _placeKey = -1;
    private int _lastHealth = -1;
    private float _heartPop;

    public static PlayerHud Create(Transform canvas, RandomGacha gacha)
    {
        RectTransform inside;
        Image frame = UiKit.NewBox("PlayerHud", canvas, new Color(0.8f, 0.8f, 0.85f, 1f), new Color(0.03f, 0.03f, 0.05f, 0.94f), 3f, out inside);
        UiKit.PlaceTopLeft(frame.rectTransform, Left, Top, Width, Height);
        frame.transform.SetAsFirstSibling();        // Tab 으로 여는 상태창이 이 위를 덮는다

        PlayerHud hud = frame.gameObject.AddComponent<PlayerHud>();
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

        // 지금 있는 곳, 플레이 시간
        Image line = UiKit.NewImage("Line", root, new Color(1f, 1f, 1f, 0.18f));
        UiKit.PlaceTopLeft(line.rectTransform, Pad - 4f, 186f, Width - Pad * 2f + 2f, 2f);

        _place = UiKit.NewText("Place", root, "", 19f, Dim);
        UiKit.PlaceTopLeft(_place.rectTransform, Pad, 194f, Width - Pad * 2f, 26f);
    }

    private void Update()
    {
        RunData run = GameManager.Run;
        if (run == null) return;

        UpdateMoney(run);
        UpdateHealth(run);
        UpdateStats();
        UpdateItems(run);
        UpdatePlace(run);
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
        int key = GameManager.Attack * 73856093 ^ GameManager.Defence * 19349663 ^ GameManager.MoneyValue * 83492791;
        if (key == _statsKey) return;
        _statsKey = key;

        _stats.text = $"공격 <color=#FFFFFF>{GameManager.Attack}</color>   방어 <color=#FFFFFF>{GameManager.Defence}</color>   돈가치 <color=#FFFFFF>{GameManager.MoneyValue}</color>";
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
