using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 죽은 뒤의 결과 화면. 어디서 누구에게 죽었는지, 이번 판에 무엇을 했는지, 다음에 무엇이 열리는지 보여 주고 다시 할지 묻는다.
/// (죽어도 남는 것이 있다는 것을 보여 주려고 있다. 바로 새 판으로 넘어가면 모두 사라진 것처럼 보인다)
/// 퀘스트 창처럼 투박하게 둔다. 떠 있는 동안 PlayerState.INEVENT 다. 씬에는 없고 StateUI 가 실행 중에 만든다.
/// </summary>
public class ResultPanel : MonoBehaviour
{
    public static ResultPanel Instance { get; private set; }

    public static bool IsShown
    {
        get { return Instance != null && Instance.gameObject.activeSelf; }
    }

    #region 크기
    private const float Width = 900f;
    private const float Height = 780f;
    private const float Pad = 42f;
    private const float Inner = Width - Pad * 2f;
    private const float FaceSize = 16 * UiKit.BigDot;
    private const float FactTop = 158f;
    private const float FactHeight = 40f;
    private const float FactLabel = 250f;           // 왼쪽의 이름이 차지하는 너비
    private const float NextTop = FactTop + 4f * FactHeight + 20f;
    private const float RowTop = NextTop + 42f;
    private const float RowHeight = 66f;            // 작은 그림(48)과 테두리가 꼭 맞는다
    private const float RowGap = 6f;
    private const float ButtonHeight = 66f;
    private const float ButtonGap = 18f;
    #endregion

    private const int Rows = 3;
    /// <summary>뜬 뒤 이만큼은 아무것도 받지 않는다(초). 죽는 장면을 넘기려고 누르던 것이 그대로 새 판을 시작하지 않게.</summary>
    private const float GuardTime = 0.7f;

    // 열리는 것 한 줄: 그림, 이름, 조건 (열렸으면 뒤집힌다)
    private class Row
    {
        public InkButton frame;
        public Image icon;
        public TextMeshProUGUI name, right;
    }

    private struct Goal
    {
        public Sprite icon;
        public Color tint;
        public string name, text;
        public bool opened;         // 방금 열렸다
        public float near;          // 얼마나 가까운지 (클수록 먼저 나온다)
        public int order;           // 똑같이 가까우면 먼저 넣은 것(건물)이 먼저다
    }

    private RectTransform _box;
    private Image _face;
    private TextMeshProUGUI _title, _values, _next, _tip;
    private readonly Row[] _rows = new Row[Rows];
    private float _openedAt;
    private bool _chosen;           // 골랐다. 씬이 바뀔 때까지 아무것도 받지 않는다

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Instance = null;
    }

    public static ResultPanel Create(Transform canvas)
    {
        // 화면 전체를 덮는 보이지 않는 판 (뒤의 단추가 눌리지 않게 클릭을 막는다)
        Image dim = UiKit.NewImage("ResultPanel", canvas, Color.clear);
        UiKit.Stretch(dim.rectTransform);
        dim.raycastTarget = true;

        ResultPanel panel = dim.gameObject.AddComponent<ResultPanel>();
        dim.gameObject.SetActive(false);
        Instance = panel;
        return panel;
    }

    #region 만들기
    private void Build()
    {
        RectTransform content;
        _box = UiKit.NewWindow("Box", transform, Width, Height, out content);
        _box.anchoredPosition = new Vector2(0f, -10f);

        _face = UiKit.NewImage("Face", content, Color.white);
        UiKit.PlaceTopLeft(_face.rectTransform, Pad, Pad, FaceSize, FaceSize);
        _title = UiKit.NewText("Title", content, "", 34f, Color.white);
        _title.lineSpacing = 8f;
        UiKit.PlaceTopLeft(_title.rectTransform, Pad + FaceSize + 28f, Pad, Inner - FaceSize - 28f, FaceSize);

        TextMeshProUGUI names = UiKit.NewText("Names", content, "버틴 시간\n잡은 적\n가장 많았던 돈\n막기", 25f, Color.white, TextAlignmentOptions.TopLeft);
        _values = UiKit.NewText("Values", content, "", 25f, Color.white, TextAlignmentOptions.TopLeft);
        PlaceFacts(names, 0f);
        PlaceFacts(_values, FactLabel);

        _next = UiKit.NewText("Next", content, "곧 열리는 것 (죽어도 이어서 센다)", 25f, Color.white);
        UiKit.PlaceTopLeft(_next.rectTransform, Pad, NextTop, Inner, 36f);
        for (int i = 0; i < Rows; i++) _rows[i] = NewRow(i, content);

        _tip = UiKit.NewText("Tip", content, "", 21f, Color.white, TextAlignmentOptions.Center);
        UiKit.PlaceTopLeft(_tip.rectTransform, Pad, RowTop + Rows * (RowHeight + RowGap) + 2f, Inner, 34f);

        NewChoice("Again", content, "[E] 다시 하기", 0, Again);
        NewChoice("Menu", content, "[Esc] 시작 메뉴로", 1, ToMenu);
    }

    private static void PlaceFacts(TextMeshProUGUI text, float x)
    {
        // 네 줄이 한 글자판에 있어서 왼쪽의 이름과 오른쪽의 값이 늘 나란하다
        text.lineSpacing = 42f;
        UiKit.PlaceTopLeft(text.rectTransform, Pad + x, FactTop, Inner - x, FactHeight * 4f);
    }

    private static Row NewRow(int index, Transform parent)
    {
        Row row = new Row();
        RectTransform inside;
        Image frame = UiKit.NewFrame("Goal" + index, parent, UiArt.Instance.button, Color.white, out inside);
        UiKit.PlaceTopLeft(frame.rectTransform, Pad, RowTop + index * (RowHeight + RowGap), Inner, RowHeight);

        row.icon = UiKit.NewImage("Icon", inside, Color.white);
        UiKit.PlaceTopLeft(row.icon.rectTransform, 9f, 0f, 16 * UiKit.Dot, 16 * UiKit.Dot);
        row.name = UiKit.NewText("Name", inside, "", 24f, Color.white);
        UiKit.Stretch(row.name.rectTransform);
        row.name.margin = new Vector4(72f, 0f, 0f, 0f);
        row.right = UiKit.NewText("Right", inside, "", 22f, Color.white, TextAlignmentOptions.Right);
        UiKit.Stretch(row.right.rectTransform);
        row.right.margin = new Vector4(0f, 0f, 16f, 0f);
        row.frame = InkButton.Attach(frame);
        row.frame.PickedOnly = true;        // 누르는 것이 아니다. 방금 열린 것만 뒤집힌다
        return row;
    }

    private static void NewChoice(string objectName, Transform parent, string label, int index, UnityEngine.Events.UnityAction onClick)
    {
        RectTransform inside;
        InkButton button = UiKit.NewButton(objectName, parent, UiArt.Instance.button, onClick, out inside);
        float width = (Inner - ButtonGap) * 0.5f;
        UiKit.PlaceTopLeft((RectTransform)button.transform, Pad + index * (width + ButtonGap), Height - Pad - ButtonHeight, width, ButtonHeight);
        UiKit.Stretch(UiKit.NewText("Label", inside, label, 26f, Color.white, TextAlignmentOptions.Center).rectTransform);
        button.Collect();
    }
    #endregion

    /// <summary>창을 연다. killer: 나를 죽인 적.</summary>
    public void Open(Enemy killer)
    {
        if (gameObject.activeSelf) return;
        if (_box == null) Build();

        _openedAt = Time.unscaledTime;
        _chosen = false;
        Fill(killer);

        PlayerBehave._playerState = PlayerBehave.PlayerState.INEVENT;
        transform.SetAsLastSibling();
        gameObject.SetActive(true);

        _box.DOKill();
        _box.localScale = Vector3.one * 0.86f;
        _box.DOScale(1f, 0.25f).SetEase(Ease.OutBack).SetLink(gameObject);
        SoundClips.Play(Sfx.EventOpen);
    }

    #region 내용
    private void Fill(Enemy killer)
    {
        RunData run = GameManager.Run;
        RunStats stats = run.stats;

        _face.sprite = killer != null ? EnemyArt.Face(killer.Kind) : EnemyArt.Unknown;
        _face.color = killer != null ? EnemyArt.Tint(killer.Kind) : Color.white;
        string who = killer == null ? "누군가" : killer.IsBoss ? "보스 " + killer.Name : killer.Name;
        _title.text = $"지하 {Mathf.Max(1, GameManager.Floor)}층에서\n{who}에게 죽었다";

        int rings = stats.perfect + stats.guarded + stats.missed;
        string kills = run.bossKills > 0 ? $"{run.kills}마리 + 보스 {run.bossKills}마리" : $"{run.kills}마리";
        string guards = rings > 0 ? $"완벽 {stats.perfect}    막기 {stats.guarded}    놓침 {stats.missed}" : "한 번도 안 맞았다";
        _values.text = $"{TimeText(run.playTime)}\n{kills}\n${run.bestMoney:N0}\n{guards}";

        // 절반 넘게 놓쳤으면 연습할 곳이 있다는 것을 알려 준다
        _tip.text = rings >= 3 && stats.missed * 2 > rings ? "막기는 집의 훈련장에서 연습할 수 있다" : "";

        List<Goal> goals = Goals();
        _next.gameObject.SetActive(goals.Count > 0);
        for (int i = 0; i < Rows; i++)
        {
            Row row = _rows[i];
            bool used = i < goals.Count;
            row.frame.gameObject.SetActive(used);
            if (!used) continue;

            row.icon.sprite = goals[i].icon;
            row.icon.color = goals[i].tint;
            row.name.text = goals[i].name;
            row.right.text = goals[i].text;
            row.frame.Picked = goals[i].opened;
        }
    }

    // 이번 판에 열린 것이 먼저, 그다음은 가까운 것부터
    private static List<Goal> Goals()
    {
        List<Goal> goals = new List<Goal>();

        List<Building> opened = Buildings.OpenNew();        // 싸우다가 조건을 채웠지만 아직 알려 주지 못한 것
        for (int i = 0; i < Buildings.Count; i++)
        {
            Building building = Buildings.All[i];
            bool now = opened != null && opened.Contains(building);
            if (Buildings.IsOpen(i) && !now) continue;

            int done, goal;
            Buildings.Progress(i, out done, out goal);
            goals.Add(new Goal
            {
                icon = SpecialTiles.IconOf(building.kind), tint = SpecialTiles.ColorOf(building.kind), name = Buildings.OpenName(i),
                text = now ? "열렸다!" : Buildings.Condition(i), opened = now, order = goals.Count,
                // 반 걸음을 더해서, 아직 하나도 못 했어도 목표가 작은 것이 먼저 나오게 한다
                near = i == Buildings.Arcade ? NearMoney(done, goal) : (done + 0.5f) / (goal + 0.5f),
            });
        }

        for (int i = 0; i < Characters.Count; i++)
        {
            bool now = Profile.IsFresh(i);      // 열렸지만 아직 선택 화면에서 보지 않았다
            if (Profile.IsUnlocked(i) && !now) continue;

            int done, goal;
            Profile.Progress(i, out done, out goal);
            bool counted = goal > 1 && i != GameBalance.CharRich;
            goals.Add(new Goal
            {
                icon = now ? PixelArt.Face(i) : PixelArt.PaleFace(i), tint = Color.white, name = Characters.Name(i),
                text = now ? "열렸다!" : Characters.UnlockText(i) + (counted ? $" ({done}/{goal})" : ""), opened = now, order = goals.Count,
                near = i == GameBalance.CharRich ? NearMoney(done, goal) : done / (float)goal,
            });
        }

        goals.Sort((a, b) =>
        {
            if (a.opened != b.opened) return a.opened ? -1 : 1;
            return a.near != b.near ? b.near.CompareTo(a.near) : a.order.CompareTo(b.order);
        });
        return goals;
    }

    // 돈은 갈수록 빨리 불어나므로 자릿수로 잰다 ($1,000 은 $50,000 의 1/50 이 아니라 절반쯤 온 것이다)
    private static float NearMoney(int done, int goal)
    {
        float start = Mathf.Max(1f, GameManager.instance.playerData.currentMoney);
        return Mathf.Log(1f + done / start) / Mathf.Log(1f + goal / start);
    }

    private static string TimeText(float seconds)
    {
        int all = Mathf.RoundToInt(seconds);
        int hours = all / 3600, minutes = all / 60 % 60;
        if (hours > 0) return $"{hours}시간 {minutes}분";
        return minutes > 0 ? $"{minutes}분 {all % 60}초" : $"{all}초";
    }
    #endregion

    #region 고르기
    private void Update()
    {
        if (PauseMenu.IsOpen || !Ready) return;

        // Space 는 받지 않는다 (싸움에서 막고 넘기던 키라서 저도 모르게 눌린다)
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            GameInput.MarkEscapeUsed();
            ToMenu();
        }
        else if (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) Again();
    }

    private bool Ready
    {
        get { return !_chosen && Time.unscaledTime - _openedAt >= GuardTime; }
    }

    private void Again()
    {
        if (!Ready) return;
        _chosen = true;
        RetroDesktop.Instance.PlaySound(Sfx.Confirm);
        RetroDesktop.Instance.Restart();
    }

    private void ToMenu()
    {
        if (!Ready) return;
        _chosen = true;
        RetroDesktop.Instance.PlaySound(Sfx.Confirm);
        RetroDesktop.Instance.BackToMenu();
    }
    #endregion
}
