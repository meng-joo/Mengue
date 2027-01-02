using System;
using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 퀘스트 창: 지금 걸린 퀘스트 세 개를 보여 준다. 할 일과 얼마나 했는지만 있고, 우클릭하면 어떻게 하는지 한 줄로 나온다.
/// 걸어 다니다가 Q 를 누르거나 Tab 창의 "퀘스트" 단추로 열고(<see cref="StateUI"/>), 집의 퀘스트 게시판(<see cref="SpecialTiles"/>)에서도 열린다.
/// 보상은 게시판에서만 받는다. 게시판에서 열면 아래에 방금 받은 보상이 나온다.
/// 열려 있는 동안 플레이어와 적은 멈춘다 (PlayerState.INEVENT). 씬에는 없고 StateUI 가 실행 중에 만든다.
/// </summary>
public class QuestPanel : MonoBehaviour
{
    public static QuestPanel Instance { get; private set; }

    /// <summary>창이 떠 있는지.</summary>
    public static bool IsShown
    {
        get { return Instance != null && Instance.gameObject.activeSelf; }
    }

    /// <summary>창이 닫힌 프레임. 창을 닫은 E 가 같은 프레임에 게시판을 다시 열지 않게 한다.</summary>
    public static int ClosedFrame { get; private set; }

    #region 크기
    private const float Width = 780f;
    private const float Height = 540f;
    private const float Pad = 36f;
    private const float Inner = Width - Pad * 2f;
    private const float RowTop = 104f;
    private const float RowHeight = 84f;
    private const float RowGap = 12f;
    #endregion

    // 퀘스트 한 줄: 할 일과 얼마나 했는지만 있다
    private class Row
    {
        public InkButton frame;
        public TextMeshProUGUI title;
        public TextMeshProUGUI count;
    }

    private RectTransform _box;
    private TextMeshProUGUI _bottom;            // 방금 받은 보상이나, 우클릭한 퀘스트를 어떻게 하는지
    private readonly Row[] _rows = new Row[GameBalance.QuestBoardSize];
    private float _openedAt;
    private Action _onClosed;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Instance = null;
        ClosedFrame = -1;
    }

    public static QuestPanel Create(Transform canvas)
    {
        // 화면 전체를 덮는 보이지 않는 판 (뒤의 단추가 눌리지 않게 클릭을 막는다)
        Image dim = UiKit.NewImage("QuestPanel", canvas, Color.clear);
        UiKit.Stretch(dim.rectTransform);
        dim.raycastTarget = true;

        QuestPanel panel = dim.gameObject.AddComponent<QuestPanel>();
        panel.Build();
        dim.gameObject.SetActive(false);
        Instance = panel;
        return panel;
    }

    #region 만들기
    private void Build()
    {
        RectTransform content;
        _box = UiKit.NewWindow("Box", transform, Width, Height, out content);
        _box.anchoredPosition = new Vector2(0f, 20f);

        TextMeshProUGUI title = UiKit.NewText("Title", content, "퀘스트", 32f, Color.white, TextAlignmentOptions.Center);
        UiKit.PlaceTopLeft(title.rectTransform, Pad, 32f, Inner, 48f);

        for (int i = 0; i < _rows.Length; i++) _rows[i] = NewRow(i, content);

        _bottom = UiKit.NewText("Bottom", content, "", 23f, Color.white, TextAlignmentOptions.Center);
        _bottom.textWrappingMode = TextWrappingModes.Normal;
        _bottom.lineSpacing = 12f;
        UiKit.PlaceTopLeft(_bottom.rectTransform, Pad, RowTop + _rows.Length * (RowHeight + RowGap), Inner, Height - Pad - RowTop - _rows.Length * (RowHeight + RowGap));

        UiKit.PlaceTopLeft((RectTransform)UiKit.NewCloseButton(content, Close).transform, Width - Pad - 48f, 30f, 48f, 48f);
    }

    private Row NewRow(int index, Transform parent)
    {
        Row row = new Row();
        RectTransform inside;
        Image frame = UiKit.NewFrame("Quest" + index, parent, UiArt.Instance.button, Color.white, out inside);
        UiKit.PlaceTopLeft(frame.rectTransform, Pad, RowTop + index * (RowHeight + RowGap), Inner, RowHeight);
        frame.raycastTarget = true;
        RightClick.Attach(frame.gameObject, () => Explain(index));

        row.title = UiKit.NewText("Title", inside, "", 26f, Color.white);
        UiKit.Stretch(row.title.rectTransform);
        row.title.margin = new Vector4(20f, 0f, 150f, 0f);
        row.count = UiKit.NewText("Count", inside, "", 26f, Color.white, TextAlignmentOptions.Right);
        UiKit.Stretch(row.count.rectTransform);
        row.count.margin = new Vector4(0f, 0f, 20f, 0f);
        row.frame = InkButton.Attach(frame);
        row.frame.PickedOnly = true;        // 누르는 것이 아니다. 다 한 퀘스트만 뒤집힌다
        return row;
    }
    #endregion

    /// <summary>창을 연다. got: 게시판에서 방금 받은 보상들 (없으면 null 이나 빈 것). 닫힌 뒤에 onClosed 를 부른다.</summary>
    public void Open(List<string> got = null, Action onClosed = null)
    {
        if (gameObject.activeSelf) return;

        _onClosed = onClosed;
        _openedAt = Time.unscaledTime;
        Fill(got);

        PlayerBehave._playerState = PlayerBehave.PlayerState.INEVENT;
        transform.SetAsLastSibling();
        gameObject.SetActive(true);

        _box.DOKill();
        _box.localScale = Vector3.one * 0.86f;
        _box.DOScale(1f, 0.22f).SetEase(Ease.OutBack).SetLink(gameObject);
        SoundClips.Play(Sfx.EventOpen);
    }

    private void Fill(List<string> got)
    {
        RunData run = GameManager.Run;
        _bottom.text = got != null && got.Count > 0 ? "보상을 받았다!\n" + string.Join("     ", got) : "";

        for (int i = 0; i < _rows.Length; i++)
        {
            Row row = _rows[i];
            bool used = i < run.quests.Count;
            row.frame.gameObject.SetActive(used);
            if (!used) continue;

            QuestState quest = run.quests[i];
            bool done = Quests.IsDone(quest);
            row.title.text = Quests.Title(quest);
            row.count.text = done ? "다 했다!" : $"{quest.progress}/{quest.target}";
            row.frame.Picked = done;
        }
    }

    // 우클릭한 퀘스트를 어떻게 하는지 아래에 한 줄로 알려 준다
    private void Explain(int index)
    {
        if (index >= GameManager.Run.quests.Count) return;
        _bottom.text = Quests.HowTo(GameManager.Run.quests[index]);
        SoundClips.Play(Sfx.Pick);
    }

    private void Update()
    {
        if (PauseMenu.IsOpen) return;
        if (Time.unscaledTime - _openedAt < 0.15f) return;     // 창을 연 Q 나 E 가 그대로 창을 닫지 않게

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            GameInput.MarkEscapeUsed();
            Close();
        }
        else if (Input.GetKeyDown(KeyCode.Q) || Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Tab)
            || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space))
        {
            Close();
        }
    }

    public void Close()
    {
        if (!gameObject.activeSelf) return;

        SoundClips.Play(Sfx.Close);
        _box.DOKill();
        gameObject.SetActive(false);
        ClosedFrame = Time.frameCount;

        if (PlayerBehave._playerState == PlayerBehave.PlayerState.INEVENT) PlayerBehave._playerState = PlayerBehave.PlayerState.IDLE;

        Action closed = _onClosed;
        _onClosed = null;
        if (closed != null) closed();
    }
}
