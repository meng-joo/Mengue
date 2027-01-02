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
    [Tooltip("창과 보통 단추")]
    public Sprite frame;
    [Tooltip("스킬 단추 (상점의 스킬 사기와 같은 그림)")]
    public Sprite skill;

    [Header("단추 안의 그림")]
    public Sprite close;
    public Sprite bag;
    public Sprite quest;
    public Sprite attack;
    public Sprite heal;
    [Tooltip("필살기")]
    public Sprite special;
    [Tooltip("상점의 이속 강화. 비어 있으면 코드로 찍은 장화 그림이 나온다 (Mengue_UI_Defence 처럼 16x16, 흰 선)")]
    public Sprite speed;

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
