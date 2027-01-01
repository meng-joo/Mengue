using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 왼쪽 위 상태 표시(<see cref="PlayerHud"/>) 바로 아래에 지금 걸린 의뢰 세 개와 진행도를 보여 준다.
/// 진행도가 오르면 그 줄이 잠깐 밝아지고, 다 채우면 금색 "완료"로 바뀐다 (보상은 집의 게시판에서).
/// 걸어 다닐 때만 보이고 전투·상점에서, 그리고 상태창(Tab)이 열려 있는 동안에는 숨는다. 값은 매 프레임 GameManager.Run.quests 에서 읽는다.
/// </summary>
public class QuestTracker : MonoBehaviour
{
    private const float Width = 343f;
    private const float Left = 22f;
    private const float Top = PlayerHud.Top + PlayerHud.Height + 10f;       // PlayerHud 의 아래
    private const float Pad = 14f;
    private const float LineHeight = 29f;
    private const float Height = 44f + LineHeight * GameBalance.QuestBoardSize + 8f;

    private static readonly Color Gold = new Color(1f, 0.82f, 0.32f, 1f);
    private static readonly Color Dim = new Color(0.8f, 0.8f, 0.84f, 1f);

    private CanvasGroup _group;
    private readonly TextMeshProUGUI[] _lines = new TextMeshProUGUI[GameBalance.QuestBoardSize];
    private readonly int[] _keys = new int[GameBalance.QuestBoardSize];
    private readonly float[] _flash = new float[GameBalance.QuestBoardSize];
    private readonly bool[] _done = new bool[GameBalance.QuestBoardSize];

    public static QuestTracker Create(Transform canvas)
    {
        RectTransform inside;
        Image frame = UiKit.NewBox("QuestTracker", canvas, new Color(0.8f, 0.8f, 0.85f, 1f), new Color(0.03f, 0.03f, 0.05f, 0.9f), 3f, out inside);
        UiKit.PlaceTopLeft(frame.rectTransform, Left, Top, Width, Height);
        frame.transform.SetAsFirstSibling();

        QuestTracker tracker = frame.gameObject.AddComponent<QuestTracker>();
        tracker._group = frame.gameObject.AddComponent<CanvasGroup>();
        tracker._group.blocksRaycasts = false;
        tracker._group.interactable = false;
        tracker.Build(inside);
        return tracker;
    }

    private void Build(RectTransform root)
    {
        TextMeshProUGUI title = UiKit.NewText("Title", root, "의뢰", 21f, Gold);
        UiKit.PlaceTopLeft(title.rectTransform, Pad, 8f, Width - Pad * 2f, 28f);

        Image line = UiKit.NewImage("Line", root, new Color(1f, 1f, 1f, 0.18f));
        UiKit.PlaceTopLeft(line.rectTransform, Pad - 4f, 38f, Width - Pad * 2f + 2f, 2f);

        for (int i = 0; i < _lines.Length; i++)
        {
            _lines[i] = UiKit.NewText("Quest" + i, root, "", 20f, Dim);
            UiKit.PlaceTopLeft(_lines[i].rectTransform, Pad, 45f + i * LineHeight, Width - Pad * 2f, LineHeight);
            _keys[i] = -1;
        }
    }

    private void Update()
    {
        PlayerBehave.PlayerState state = PlayerBehave._playerState;
        bool show = state != PlayerBehave.PlayerState.BATTLE && state != PlayerBehave.PlayerState.INSTORE && state != PlayerBehave.PlayerState.INSETTING
            && !StateUI.IsPanelOpen;
        _group.alpha = Mathf.MoveTowards(_group.alpha, show ? 1f : 0f, Time.unscaledDeltaTime * 8f);

        RunData run = GameManager.Run;
        if (run == null || run.quests == null) return;

        for (int i = 0; i < _lines.Length; i++)
        {
            if (i >= run.quests.Count)
            {
                if (_keys[i] != -1)
                {
                    _keys[i] = -1;
                    _lines[i].text = "";
                }
                continue;
            }

            QuestState quest = run.quests[i];
            int key = (quest.type * 1000 + quest.target) * 1000 + quest.progress;
            if (key != _keys[i])
            {
                if (_keys[i] != -1) _flash[i] = 1f;     // 진행도가 올랐다 (또는 새 의뢰로 바뀌었다)
                _keys[i] = key;
                _done[i] = Quests.IsDone(quest);
                _lines[i].text = _done[i]
                    ? $"{Quests.Title(quest)}  완료!"
                    : $"{Quests.Title(quest)}  <color=#FFFFFF>{quest.progress}/{quest.target}</color>";
            }

            _flash[i] = Mathf.MoveTowards(_flash[i], 0f, Time.unscaledDeltaTime * 2.5f);
            Color color = _done[i] ? Gold : Dim;
            _lines[i].color = Color.Lerp(color, Color.white, _flash[i]);
            _lines[i].rectTransform.localScale = Vector3.one * (1f + 0.08f * Mathf.Sin(_flash[i] * Mathf.PI));
        }
    }
}
