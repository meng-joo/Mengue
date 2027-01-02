using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 전투 중 화면 위 가운데에 뜨는 적의 이름과 체력 막대. 검은 바탕에 흰색뿐이다.
/// 전투 화면이 열릴 때 <see cref="Show"/> 로 띄우면, 전투가 끝났을 때 스스로 내려간다.
/// 상태창(Tab)이 열려 있는 동안에는 겹치지 않게 그 오른쪽으로 비켜난다.
/// </summary>
public class EnemyHpBox : MonoBehaviour
{
    public static EnemyHpBox Instance { get; private set; }

    private const float Width = 660f;
    private const float Height = 86f;
    private const float Top = 97f;          // 화면 위에서 (창 제목 줄 아래)
    private const float HiddenY = 140f;     // 화면 밖
    private const float AsideX = StateUI.PanelRight + 44f + Width * 0.5f;       // 상태창이 열려 있을 때의 자리

    private RectTransform _rect;
    private TextMeshProUGUI _name;
    private TextMeshProUGUI _value;
    private HpBar _bar;
    private Enemy _enemy;
    private bool _shown;
    private int _lastHealth = -1;

    public static EnemyHpBox Create(Transform canvas)
    {
        Image frame = UiKit.NewImage("EnemyHpBox", canvas, Color.black);
        Transform inside = frame.transform;

        RectTransform rect = frame.rectTransform;
        rect.anchorMin = new Vector2(0.5f, 1f);
        rect.anchorMax = new Vector2(0.5f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.sizeDelta = new Vector2(Width, Height);
        rect.anchoredPosition = new Vector2(0f, HiddenY);

        EnemyHpBox box = frame.gameObject.AddComponent<EnemyHpBox>();
        box._rect = rect;

        box._name = UiKit.NewText("Name", inside, "", 23f, Color.white);
        UiKit.PlaceTopLeft(box._name.rectTransform, 12f, 6f, 420f, 32f);

        box._value = UiKit.NewText("Value", inside, "", 18f, Color.white, TextAlignmentOptions.Right);
        UiKit.PlaceTopLeft(box._value.rectTransform, Width - 12f - 220f, 8f, 220f, 30f);

        box._bar = HpBar.Create("Bar", inside);
        UiKit.PlaceTopLeft((RectTransform)box._bar.transform, 9f, 40f, Width - 18f, 39f);

        frame.gameObject.SetActive(false);
        Instance = box;
        return box;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    /// <summary>그 적의 체력을 띄운다 (delay 초 뒤에 위에서 내려온다).</summary>
    public void Show(Enemy enemy, float delay = 0f)
    {
        if (enemy == null) return;

        _enemy = enemy;
        _shown = true;
        _lastHealth = -1;

        _name.text = enemy.Name;
        _bar.Set(enemy.Health, enemy.MaxHealth, true);

        gameObject.SetActive(true);
        transform.SetAsLastSibling();
        _rect.DOKill();
        _rect.anchoredPosition = new Vector2(0f, HiddenY);
        _rect.DOAnchorPosY(-Top, 0.45f).SetDelay(delay).SetEase(Ease.OutBack).SetLink(gameObject);

        Refresh();
    }

    /// <summary>내린다.</summary>
    public void Hide()
    {
        if (!_shown) return;
        _shown = false;
        _enemy = null;

        _rect.DOKill();
        _rect.DOAnchorPosY(HiddenY, 0.25f).SetEase(Ease.InQuad).SetLink(gameObject).OnComplete(() => gameObject.SetActive(false));
    }

    private void Update()
    {
        if (!_shown) return;

        // 전투가 끝났거나 적이 사라졌으면 내린다
        if (_enemy == null || PlayerBehave._playerState != PlayerBehave.PlayerState.BATTLE)
        {
            Hide();
            return;
        }

        float side = StateUI.IsPanelOpen ? AsideX : 0f;
        Vector2 at = _rect.anchoredPosition;
        if (!Mathf.Approximately(at.x, side))
        {
            at.x = Mathf.MoveTowards(at.x, side, AsideX / 0.2f * Time.unscaledDeltaTime);
            _rect.anchoredPosition = at;
        }

        Refresh();
    }

    private void Refresh()
    {
        _bar.Set(_enemy.Health, _enemy.MaxHealth);

        if (_lastHealth == _enemy.Health) return;
        _lastHealth = _enemy.Health;
        _value.text = $"체력 {Mathf.Max(0, _enemy.Health)} / {_enemy.MaxHealth}";
    }
}
