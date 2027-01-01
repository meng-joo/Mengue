using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 버튼의 손맛. 마우스를 올리면 살짝 커지고 소리가 나며, 누르면 움츠렸다가 튕겨 돌아온다.
/// 씬의 버튼에는 붙어 있지 않다. 씬이 열릴 때 GameSystem 이 모든 버튼에 붙이고(AttachAll),
/// 코드로 만드는 버튼(일시정지 메뉴, 인벤토리)은 만들 때 Attach 로 붙인다.
/// 일시정지 중에도 움직이도록 게임 시간과 상관없이 돈다.
/// </summary>
public class UiJuice : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
{
    private const float HoverScale = 1.06f;
    private const float PressScale = 0.93f;

    private Selectable _selectable;
    private float _hoverScale = HoverScale;
    private Vector3 _baseScale;
    private bool _hasBase;
    private bool _hovering;
    private bool _pressing;
    private Tween _tween;       // 이 반응이 만든 움직임. 같은 버튼을 옮기는 다른 연출은 건드리지 않는다

    /// <summary>그 버튼에 붙인다. 이미 붙어 있으면 그대로 둔다.</summary>
    public static void Attach(Selectable selectable)
    {
        Attach(selectable, HoverScale);
    }

    /// <summary>커지는 정도를 정해서 붙인다 (옆 단추와 가까이 붙은 넓은 단추는 조금만 커져야 겹치지 않는다).</summary>
    public static void Attach(Selectable selectable, float hoverScale)
    {
        if (selectable == null || selectable.GetComponent<UiJuice>() != null) return;
        selectable.gameObject.AddComponent<UiJuice>()._hoverScale = hoverScale;
    }

    /// <summary>지금 씬의 모든 버튼에 붙인다 (꺼져 있는 것 포함).</summary>
    public static void AttachAll()
    {
        Button[] buttons = FindObjectsByType<Button>(FindObjectsInactive.Include);
        for (int i = 0; i < buttons.Length; i++) Attach(buttons[i]);
    }

    private void Awake()
    {
        _selectable = GetComponent<Selectable>();
    }

    private void OnDisable()
    {
        // 커진 채로 꺼지면 다음에 켜질 때도 커져 있다
        if (_hasBase)
        {
            _tween?.Kill();
            transform.localScale = _baseScale;
        }
        _hovering = false;
        _pressing = false;
        _hasBase = false;
    }

    private bool Usable
    {
        get { return _selectable == null || _selectable.IsInteractable(); }
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (!Usable) return;

        // 기준 크기는 처음 올렸을 때의 크기다 (다른 연출이 크기를 바꿔 둔 버튼도 그 크기를 기준으로 한다)
        if (!_hasBase)
        {
            if (DOTween.IsTweening(transform)) return;   // 다른 연출이 크기·위치를 움직이는 중이면 건드리지 않는다
            _baseScale = transform.localScale;
            _hasBase = true;
        }

        _hovering = true;
        ScaleTo(_hoverScale, 0.14f, Ease.OutBack);
        if (SoundClips.instance != null) SoundClips.instance.HoverSound();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (!_hasBase) return;

        _hovering = false;
        _pressing = false;
        ScaleTo(1f, 0.12f, Ease.OutQuad);
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (!_hasBase || !Usable) return;

        _pressing = true;
        ScaleTo(PressScale, 0.06f, Ease.OutQuad);
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (!_hasBase || !_pressing) return;

        _pressing = false;
        ScaleTo(_hovering ? _hoverScale : 1f, 0.22f, Ease.OutBack);
    }

    private void ScaleTo(float factor, float duration, Ease ease)
    {
        // transform.DOKill() 로 끄면 버튼을 옮기는 움직임까지 꺼진다
        // (전투 버튼이 화면 밖으로 나가는 동안 마우스가 그 위에 있으면, 벗어나는 순간 중간에 멈춰 섰다)
        _tween?.Kill();
        _tween = transform.DOScale(_baseScale * factor, duration).SetEase(ease).SetUpdate(true).SetLink(gameObject);
    }
}
