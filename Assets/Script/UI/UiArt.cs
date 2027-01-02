using UnityEngine;

/// <summary>
/// 직접 그린 그림들 중 단추와 창에 쓰는 것을 모아 둔 표 (Assets/Resources/UiArt.asset).
/// 게임 안의 단추는 모두 여기 있는 그림으로만 만든다. 다른 그림으로 바꾸려면 이 에셋의 칸에 끼우면 된다.
/// 테두리 그림은 모서리를 지키며 늘어나게 Sprite Editor 의 Border 가 잡혀 있어야 한다.
/// </summary>
public class UiArt : ScriptableObject
{
    public const string ResourceName = "UiArt";

    [Header("테두리 (늘려서 쓴다)")]
    [Tooltip("창")]
    public Sprite frame;
    [Tooltip("보통 단추")]
    public Sprite button;
    [Tooltip("스킬 단추 (상점의 스킬 사기와 같은 그림)")]
    public Sprite skill;
    [Tooltip("체력 막대의 테두리")]
    public Sprite gauge;

    [Header("단추 안의 그림")]
    public Sprite close;
    public Sprite bag;
    public Sprite quest;
    [Tooltip("공격력, 공격 스킬")]
    public Sprite attack;
    [Tooltip("체력, 회복 스킬")]
    public Sprite heal;
    [Tooltip("방어력")]
    public Sprite defence;
    [Tooltip("비어 있는 칸")]
    public Sprite empty;
    [Tooltip("필살기")]
    public Sprite special;
    [Tooltip("상점의 이속 강화. 비어 있으면 코드로 찍은 장화 그림이 나온다 (Mengue_UI_Defence 처럼 16x16, 흰 선)")]
    public Sprite speed;

    #region 그림에 입히는 색 (상점의 강화 그림과 같다. 글자와 테두리에는 쓰지 않는다)
    public static readonly Color AttackTint = new Color(1f, 0.38f, 0.2f, 1f);
    public static readonly Color HealTint = new Color(0.56f, 0.92f, 0.21f, 1f);
    public static readonly Color DefenceTint = new Color(0f, 0.9f, 1f, 1f);
    public static readonly Color SpeedTint = new Color(0.4f, 0.65f, 1f, 1f);
    public static readonly Color MoneyTint = new Color(1f, 0.82f, 0.1f, 1f);
    #endregion

    /// <summary>늘려서 쓰는 테두리 그림인지.</summary>
    public bool IsFrame(Sprite sprite)
    {
        return sprite != null && (sprite == frame || sprite == button || sprite == skill);
    }

    /// <summary>이속 그림. 아직 그린 것이 없으면 코드로 찍은 장화다.</summary>
    public Sprite Speed
    {
        get { return speed != null ? speed : PixelArt.BootUp; }
    }

    private static UiArt _instance;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        _instance = null;
    }

    public static UiArt Instance
    {
        get
        {
            if (_instance == null) _instance = Resources.Load<UiArt>(ResourceName);
            return _instance;
        }
    }
}
