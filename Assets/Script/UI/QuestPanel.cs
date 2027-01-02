using System;
using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 퀘스트 창: 게임의 목표(모을 돈)와 지금 걸린 퀘스트 세 개를 보여 준다.
/// 걸어 다니다가 Q 를 누르거나 Tab 창의 "퀘스트" 단추로 열고(<see cref="StateUI"/>), 집의 퀘스트 게시판(<see cref="SpecialTiles"/>)에서도 열린다.
/// 보상은 게시판에서만 받는다. 게시판에서 열면 맨 위에 방금 받은 보상이 나온다.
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

    #region 크기와 색
    private const float Width = 880f;
    private const float Height = 560f;
    private const float Pad = 34f;
    private const float Inner = Width - Pad * 2f;
    private const float RowTop = 178f;
    private const float RowHeight = 90f;
    private const float RowGap = 10f;

    private static readonly Color Gold = new Color(1f, 0.82f, 0.32f, 1f);
    private static readonly Color Pale = new Color(0.72f, 0.72f, 0.78f, 1f);
    private static readonly Color Border = new Color(0.8f, 0.8f, 0.85f, 1f);
    private static readonly Color RowBorder = new Color(0.4f, 0.4f, 0.46f, 1f);
    private static readonly Color RowFill = new Color(0.09f, 0.09f, 0.12f, 1f);
    private static readonly Color RowDone = new Color(0.2f, 0.17f, 0.08f, 1f);
    private static readonly Color BarBack = new Color(0.2f, 0.2f, 0.25f, 1f);
    #endregion

    // 퀘스트 한 줄
    private class Row
    {
        public GameObject root;
        public Image border;
        public Image fill;
        public TextMeshProUGUI title;
        public TextMeshProUGUI reward;
        public TextMeshProUGUI count;
        public RectTransform bar;
        public Image barImage;
    }

    private RectTransform _box;
    private GameObject _goalArea;
    private TextMeshProUGUI _goalCount;
    private RectTransform _goalBar;
    private TextMeshProUGUI _gotText;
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
        // 화면 전체를 살짝 어둡게 덮는다 (뒤의 단추가 눌리지 않게 클릭도 막는다)
        Image dim = UiKit.NewImage("QuestPanel", canvas, new Color(0f, 0f, 0f, 0.6f));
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
        RectTransform inside;
        Image frame = UiKit.NewBox("Box", transform, Border, new Color(0.03f, 0.03f, 0.05f, 0.98f), UiKit.Dot, out inside);
        _box = frame.rectTransform;
        _box.anchorMin = _box.anchorMax = _box.pivot = new Vector2(0.5f, 0.5f);
        _box.sizeDelta = new Vector2(Width, Height);
        _box.anchoredPosition = new Vector2(0f, 20f);

        Image icon = UiKit.NewImage("Icon", inside, Color.white, PixelArt.Scroll);
        UiKit.SizeByDots(icon, UiKit.Dot);
        icon.rectTransform.anchorMin = icon.rectTransform.anchorMax = new Vector2(0f, 1f);
        icon.rectTransform.anchoredPosition = new Vector2(Pad + 18f, -41f);
        TextMeshProUGUI title = UiKit.NewText("Title", inside, "퀘스트", 29f, Gold);
        UiKit.PlaceTopLeft(title.rectTransform, Pad + 48f, 20f, 300f, 42f);

        Image line = UiKit.NewImage("Line", inside, new Color(1f, 1f, 1f, 0.2f));
        UiKit.PlaceTopLeft(line.rectTransform, Pad, 72f, Inner, UiKit.Dot);

        // 게임의 목표
        RectTransform goal = UiKit.NewRect("Goal", inside);
        UiKit.PlaceTopLeft(goal, Pad, 86f, Inner, 76f);
        _goalArea = goal.gameObject;
        UiKit.PlaceTopLeft(UiKit.NewText("Text", goal, $"목표: ${GameBalance.GoalMoney:N0} 모아서 탈출하기", 23f, Color.white).rectTransform, 0f, 0f, Inner, 34f);
        _goalCount = UiKit.NewText("Count", goal, "", 20f, Gold, TextAlignmentOptions.Right);
        UiKit.PlaceTopLeft(_goalCount.rectTransform, Inner - 300f, 0f, 300f, 34f);
        Image goalImage;
        _goalBar = NewBar(goal, 0f, 44f, Inner, out goalImage);
        goalImage.color = Gold;

        // 게시판에서 방금 받은 보상 (목표 자리에 대신 나온다)
        _gotText = UiKit.NewText("Got", inside, "", 23f, Gold, TextAlignmentOptions.TopLeft);
        _gotText.textWrappingMode = TextWrappingModes.Normal;
        _gotText.enableAutoSizing = true;
        _gotText.fontSizeMax = 23f;
        _gotText.fontSizeMin = 16f;
        UiKit.PlaceTopLeft(_gotText.rectTransform, Pad, 86f, Inner, 80f);

        for (int i = 0; i < _rows.Length; i++) _rows[i] = NewRow(inside, i);

        // 닫기
        RectTransform closeInside;
        Image close = UiKit.NewBox("Close", inside, Border, RowFill, UiKit.Dot, out closeInside);
        UiKit.PlaceTopLeft(close.rectTransform, Width - Pad - 190f, Height - 68f, 190f, 46f);
        close.raycastTarget = true;
        TextMeshProUGUI label = UiKit.NewText("Text", closeInside, "닫기 (Q)", 20f, Color.white, TextAlignmentOptions.Center);
        UiKit.Stretch(label.rectTransform);
        Button button = close.gameObject.AddComponent<Button>();
        button.transition = Selectable.Transition.None;
        Navigation navigation = button.navigation;
        navigation.mode = Navigation.Mode.None;
        button.navigation = navigation;
        button.onClick.AddListener(Close);
        UiJuice.Attach(button);

        UiKit.PlaceTopLeft(UiKit.NewText("Hint", inside, "보상은 집에 있는 퀘스트 게시판에서 받는다", 18f, Pale).rectTransform, Pad, Height - 60f, 560f, 30f);
    }

    private static Row NewRow(Transform parent, int index)
    {
        Row row = new Row();
        RectTransform inside;
        row.border = UiKit.NewBox("Quest" + index, parent, RowBorder, RowFill, UiKit.Dot, out inside);
        row.root = row.border.gameObject;
        row.fill = inside.GetComponent<Image>();
        UiKit.PlaceTopLeft(row.border.rectTransform, Pad, RowTop + index * (RowHeight + RowGap), Inner, RowHeight);

        row.title = UiKit.NewText("Title", inside, "", 23f, Color.white);
        UiKit.PlaceTopLeft(row.title.rectTransform, 20f, 9f, 470f, 34f);
        row.reward = UiKit.NewText("Reward", inside, "", 20f, Gold, TextAlignmentOptions.Right);
        UiKit.PlaceTopLeft(row.reward.rectTransform, Inner - 26f - 300f, 9f, 300f, 34f);

        row.bar = NewBar(inside, 20f, 53f, Inner - 46f - 110f, out row.barImage);
        row.count = UiKit.NewText("Count", inside, "", 20f, Color.white, TextAlignmentOptions.Right);
        UiKit.PlaceTopLeft(row.count.rectTransform, Inner - 26f - 100f, 44f, 100f, 34f);
        return row;
    }

    // 얼마나 했는지 보여 주는 막대. 돌려주는 것은 차오르는 부분이다 (anchorMax.x 가 비율)
    private static RectTransform NewBar(Transform parent, float x, float y, float width, out Image image)
    {
        Image back = UiKit.NewImage("Bar", parent, BarBack);
        UiKit.PlaceTopLeft(back.rectTransform, x, y, width, UiKit.Dot * 5f);
        image = UiKit.NewImage("Fill", back.transform, Color.white);
        RectTransform fill = image.rectTransform;
        fill.anchorMin = Vector2.zero;
        fill.anchorMax = Vector2.one;
        fill.pivot = new Vector2(0f, 0.5f);
        fill.offsetMin = fill.offsetMax = Vector2.zero;
        return fill;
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

        bool received = got != null && got.Count > 0;
        _goalArea.SetActive(!received);
        _gotText.gameObject.SetActive(received);
        if (received) _gotText.text = "보상을 받았다!\n<color=#FFFFFF>" + string.Join("     ", got) + "</color>";

        _goalCount.text = $"지금 ${run.money:N0}";
        _goalBar.anchorMax = new Vector2(Mathf.Clamp01((float)run.money / GameBalance.GoalMoney), 1f);

        for (int i = 0; i < _rows.Length; i++)
        {
            Row row = _rows[i];
            bool used = i < run.quests.Count;
            row.root.SetActive(used);
            if (!used) continue;

            QuestState quest = run.quests[i];
            bool done = Quests.IsDone(quest);
            row.border.color = done ? Gold : RowBorder;
            row.fill.color = done ? RowDone : RowFill;
            row.title.text = Quests.Title(quest);
            row.reward.text = (done ? "<color=#FFFFFF>다 했다!</color>  " : "") + "보상 " + Quests.RewardText(quest);
            row.count.text = $"{quest.progress} / {quest.target}";
            row.count.color = done ? Gold : Color.white;
            row.bar.anchorMax = new Vector2(Mathf.Clamp01((float)quest.progress / Mathf.Max(1, quest.target)), 1f);
            row.barImage.color = done ? Gold : Border;
        }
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
