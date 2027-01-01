using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 전투 화면 아래, 대사 상자와 버튼 사이에 놓이는 상자: 지금의 콤보와 이 캐릭터의 전용 커맨드 둘.
/// 커맨드는 콤보를 써서 쓴다 (클릭 또는 숫자 키 1·2). 아직 익히지 못한 커맨드는 조건과 진행이 보인다.
/// 씬에는 없고 <see cref="SkillUI"/> 가 자기 밑에 만든다 (전투 화면과 함께 오르내린다).
/// </summary>
public class CommandBar : MonoBehaviour
{
    private const float Width = 560f;
    private const float Height = 296f;
    private const float CenterX = 10f;          // 대사 상자(오른쪽 끝 -294)와 도망 비용 글자(왼쪽 끝 310 쯤) 사이
    private const float Pad = 18f;
    private const float RowTop = 64f;
    private const float RowHeight = 100f;
    private const float RowGap = 10f;

    private static readonly Color Border = new Color(0.8f, 0.8f, 0.85f, 1f);
    private static readonly Color Dim = new Color(0.45f, 0.45f, 0.5f, 1f);
    private static readonly Color Pale = new Color(0.75f, 0.75f, 0.78f, 1f);
    private static readonly Color RowFill = new Color(0.09f, 0.09f, 0.12f, 1f);
    private static readonly Color Short = new Color(1f, 0.45f, 0.4f, 1f);
    private static readonly Color Frenzy = new Color(1f, 0.4f, 0.2f, 1f);

    private SkillUI _owner;
    private TextMeshProUGUI _title;
    private TextMeshProUGUI _combo;
    private readonly Image[] _rowBorders = new Image[GameBalance.CommandCount];
    private readonly Image[] _rowFills = new Image[GameBalance.CommandCount];
    private readonly TextMeshProUGUI[] _names = new TextMeshProUGUI[GameBalance.CommandCount];
    private readonly TextMeshProUGUI[] _costs = new TextMeshProUGUI[GameBalance.CommandCount];
    private readonly TextMeshProUGUI[] _notes = new TextMeshProUGUI[GameBalance.CommandCount];

    private long _shownKey = -1;
    private int _comboSerial = -1;

    public static CommandBar Create(Transform parent, SkillUI owner)
    {
        RectTransform inside;
        Image frame = UiKit.NewBox("CommandBar", parent, Border, new Color(0.03f, 0.03f, 0.05f, 0.95f), 3f, out inside);
        RectTransform rect = frame.rectTransform;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(CenterX, 0f);
        rect.sizeDelta = new Vector2(Width, Height);

        CommandBar bar = frame.gameObject.AddComponent<CommandBar>();
        bar._owner = owner;
        bar.Build(inside);
        return bar;
    }

    private void Build(RectTransform root)
    {
        float inner = Width - 6f - Pad * 2f;

        _title = UiKit.NewText("Title", root, "전용 커맨드", 21f, Pale);
        UiKit.PlaceTopLeft(_title.rectTransform, Pad, 12f, inner, 34f);

        _combo = UiKit.NewText("Combo", root, "", 28f, Color.white, TextAlignmentOptions.Right);
        _combo.richText = true;
        // 오른쪽 끝을 축으로 커졌다 작아지게
        RectTransform comboRect = _combo.rectTransform;
        comboRect.anchorMin = comboRect.anchorMax = new Vector2(0f, 1f);
        comboRect.pivot = new Vector2(1f, 0.5f);
        comboRect.anchoredPosition = new Vector2(Pad + inner, -29f);
        comboRect.sizeDelta = new Vector2(inner * 0.7f, 40f);

        Image line = UiKit.NewImage("Line", root, new Color(1f, 1f, 1f, 0.2f));
        UiKit.PlaceTopLeft(line.rectTransform, Pad - 4f, 54f, inner + 8f, 2f);

        for (int i = 0; i < GameBalance.CommandCount; i++)
        {
            RectTransform rowInside;
            Image border = UiKit.NewBox("Command" + i, root, Dim, RowFill, 3f, out rowInside);
            border.raycastTarget = true;
            UiKit.PlaceTopLeft(border.rectTransform, Pad, RowTop + i * (RowHeight + RowGap), inner, RowHeight);

            Button button = border.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            Navigation navigation = button.navigation;
            navigation.mode = Navigation.Mode.None;
            button.navigation = navigation;
            int slot = i;
            button.onClick.AddListener(() => _owner.UseCommand(slot));
            UiJuice.Attach(button);

            float rowWidth = inner - 6f;
            TextMeshProUGUI key = UiKit.NewText("Key", rowInside, (i + 1).ToString(), 22f, Dim, TextAlignmentOptions.Center);
            UiKit.PlaceTopLeft(key.rectTransform, 8f, 10f, 30f, 36f);

            _names[i] = UiKit.NewText("Name", rowInside, "", 30f, Color.white);
            UiKit.PlaceTopLeft(_names[i].rectTransform, 46f, 8f, rowWidth - 200f, 40f);

            _costs[i] = UiKit.NewText("Cost", rowInside, "", 24f, Pale, TextAlignmentOptions.Right);
            UiKit.PlaceTopLeft(_costs[i].rectTransform, rowWidth - 276f, 10f, 260f, 36f);

            _notes[i] = UiKit.NewText("Note", rowInside, "", 21f, Pale);
            UiKit.PlaceTopLeft(_notes[i].rectTransform, 46f, 52f, rowWidth - 60f, 32f);

            _rowBorders[i] = border;
            _rowFills[i] = rowInside.GetComponent<Image>();
        }
    }

    private void Update()
    {
        if (GameManager.Run == null) return;

        Refresh();

        if (PauseMenu.IsOpen || !_owner.IsPlayerTurn) return;

        if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1)) _owner.UseCommand(0);
        else if (Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2)) _owner.UseCommand(1);
    }

    // 보이는 내용이 달라졌을 때만 다시 쓴다
    private void Refresh()
    {
        int who = Characters.Current;
        int kills = Mathf.Min(Profile.Kills(who), GameBalance.CommandKills(GameBalance.CommandCount - 1));
        bool turn = _owner.IsPlayerTurn;
        int afford = 0;
        for (int i = 0; i < GameBalance.CommandCount; i++)
        {
            if (GameManager.Run.money >= GameManager.CommandPrice(i)) afford |= 1 << i;
        }
        long key = who + Combo.Count * 10 + kills * 1000 + (turn ? 100000 : 0) + _owner.FrenzyTurns * 1000000
            + afford * 10000000L + GameManager.CommandPrice(GameBalance.CommandCount - 1) * 100000000L;

        if (_comboSerial != Combo.Serial)
        {
            // 콤보가 바뀌면 숫자가 톡 튄다
            bool first = _comboSerial < 0;
            _comboSerial = Combo.Serial;
            if (!first)
            {
                _combo.rectTransform.DOKill();
                _combo.rectTransform.localScale = Vector3.one * (Combo.Rose ? 1.35f : 0.8f);
                _combo.rectTransform.DOScale(1f, 0.22f).SetEase(Ease.OutBack).SetLink(gameObject);
            }
        }

        if (key == _shownKey) return;
        _shownKey = key;

        Color mine = Characters.Color(who);
        int frenzy = _owner.FrenzyTurns;
        _title.text = frenzy > 0 ? $"전용 커맨드   <color=#{ColorUtility.ToHtmlStringRGB(Frenzy)}>폭주 {frenzy}턴</color>" : "전용 커맨드";

        int combo = Combo.Count;
        int percent = Mathf.RoundToInt((Combo.Scale - 1f) * 100f);
        _combo.color = combo > 0 ? mine : Dim;
        _combo.text = combo > 0 ? $"COMBO x{combo}  <size=62%>피해 +{percent}%</size>" : "COMBO x0";

        for (int i = 0; i < GameBalance.CommandCount; i++)
        {
            int cost = GameBalance.CommandCost(who, i);
            bool open = Characters.CommandOpen(who, i);
            int price = GameManager.CommandPrice(i);
            bool enough = combo >= cost && (afford & (1 << i)) != 0;
            bool ready = open && enough && turn;

            _names[i].text = Characters.CommandName(who, i);
            _costs[i].text = price > 0 ? $"콤보 {cost} · ${price:N0}" : "콤보 " + cost;

            // 내 차례가 아닐 때는 클릭을 받지 않는다. 대사를 넘기거나 패링을 하려고 이 위에서 누른 것이 커맨드로 들어가지 않게
            _rowBorders[i].raycastTarget = turn;

            if (!open)
            {
                int need = GameBalance.CommandKills(i);
                _names[i].color = Dim;
                _costs[i].color = Dim;
                _notes[i].color = Dim;
                _notes[i].text = $"{Josa.Attach(Characters.Name(who), "으로", "로")} 적 {need}마리 처치 ({Mathf.Min(Profile.Kills(who), need)}/{need})";
            }
            else
            {
                _names[i].color = ready ? Color.white : Pale;
                _costs[i].color = enough ? mine : Short;
                _notes[i].color = Pale;
                _notes[i].text = Characters.CommandText(who, i);
            }

            _rowBorders[i].color = ready ? mine : Dim;
            _rowFills[i].color = ready ? Color.Lerp(RowFill, mine, 0.16f) : RowFill;
        }
    }
}
