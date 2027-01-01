using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Esc 일시정지 메뉴. 씬 파일을 건드리지 않도록 화면은 처음 열 때 코드로 만든다.
/// 열려 있는 동안 게임 시간(Time.timeScale)과 소리를 멈춘다.
/// </summary>
public class PauseMenu : MonoBehaviour
{
    public static bool IsOpen { get; private set; }

    private const int UiLayer = 5;

    private GameObject _root;
    private TMP_FontAsset _font;
    private Button _resumeButton;
    private TextMeshProUGUI _fullScreenValue;
    private TextMeshProUGUI _resolutionValue;
    private TextMeshProUGUI _vSyncValue;
    private TextMeshProUGUI _battleSpeedValue;

    private GameObject _previousSelected;
    private bool _closeRequested;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        IsOpen = false;
    }

    // 다른 스크립트들의 Update(설정 닫기, 상점 나가기, 연출 건너뛰기)가 Esc를 먼저 쓸 수 있도록 LateUpdate에서 본다
    private void LateUpdate()
    {
        if (_closeRequested)
        {
            Close();
            return;
        }

        if (GameInput.TakeEscape())
        {
            if (IsOpen) Close();
            else if (CanOpen()) Open();
            return;
        }

        if (IsOpen) KeepSelectionInside();
    }

    /// <summary>지금 Esc로 일시정지를 열 수 있는지. 상점·설정 창과 이벤트·게시판 창에서는 Esc가 "닫기"라서 열지 않는다.</summary>
    public static bool CanOpen()
    {
        if (PlayerBehave.instance == null) return true;   // 시작·엔딩 화면, 맵을 까는 중

        PlayerBehave.PlayerState state = PlayerBehave._playerState;
        return state != PlayerBehave.PlayerState.INSTORE && state != PlayerBehave.PlayerState.INSETTING && state != PlayerBehave.PlayerState.INEVENT;
    }

    public void Open()
    {
        if (IsOpen) return;
        IsOpen = true;

        BattleSpeed.Refresh();
        AudioListener.pause = true;

        if (_root == null) Build();
        Refresh();
        _root.SetActive(true);

        // 스페이스·엔터가 뒤에 있는 게임 버튼을 누르지 않도록 선택을 "계속하기"로 옮겨 둔다
        EventSystem eventSystem = EventSystem.current;
        if (eventSystem != null)
        {
            _previousSelected = eventSystem.currentSelectedGameObject;
            eventSystem.SetSelectedGameObject(_resumeButton.gameObject);
        }
    }

    // "계속하기"와 "게임 종료". 그 자리에서 닫으면 같은 프레임에 뒤이어 도는 Update 들이 방금 누른 Enter·Space 를 또 받는다
    // (캐릭터가 바로 확정되거나 패링이 눌린다). 그래서 모든 Update 가 끝난 뒤(LateUpdate)에 닫는다
    private void RequestClose()
    {
        _closeRequested = true;
    }

    public void Close()
    {
        _closeRequested = false;
        if (!IsOpen) return;
        IsOpen = false;

        BattleSpeed.Refresh();
        AudioListener.pause = false;
        if (_root != null) _root.SetActive(false);

        // 열기 전에 선택돼 있던 것을 그대로 돌려놓는다
        EventSystem eventSystem = EventSystem.current;
        if (eventSystem != null) eventSystem.SetSelectedGameObject(_previousSelected);
        _previousSelected = null;
    }

    // 열려 있는 동안에는 키보드 선택이 메뉴 밖(뒤에 있는 게임 버튼)으로 나가지 않게 한다
    private void KeepSelectionInside()
    {
        EventSystem eventSystem = EventSystem.current;
        if (eventSystem == null) return;

        GameObject selected = eventSystem.currentSelectedGameObject;
        if (selected == null || !selected.transform.IsChildOf(_root.transform))
        {
            eventSystem.SetSelectedGameObject(_resumeButton.gameObject);
        }
    }

    private void QuitGame()
    {
        RequestClose();
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }

    private void Refresh()
    {
        Vector2Int resolution = DisplaySettings.Resolution;
        _fullScreenValue.text = DisplaySettings.FullScreen ? "켜짐" : "꺼짐";
        _resolutionValue.text = resolution.x + " x " + resolution.y;
        _vSyncValue.text = DisplaySettings.VSync ? "켜짐" : "꺼짐";
        _battleSpeedValue.text = BattleSpeed.Label;
    }

    #region 화면 만들기
    private void Build()
    {
        _font = FindFont();

        GameObject canvasObject = new GameObject("PauseCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasObject.layer = UiLayer;
        canvasObject.transform.SetParent(transform, false);
        _root = canvasObject;

        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 30000;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        // 뒤의 게임 화면을 어둡게 가리고 클릭도 막는다
        Image dim = NewImage("Dim", canvasObject.transform, new Color(0f, 0f, 0f, 0.8f));
        dim.rectTransform.anchorMin = Vector2.zero;
        dim.rectTransform.anchorMax = Vector2.one;
        dim.rectTransform.offsetMin = Vector2.zero;
        dim.rectTransform.offsetMax = Vector2.zero;
        dim.raycastTarget = true;

        Image frame = NewImage("Frame", canvasObject.transform, Color.white);
        Place(frame.rectTransform, Vector2.zero, new Vector2(868f, 888f));
        Image panel = NewImage("Panel", frame.transform, new Color(0.04f, 0.04f, 0.04f, 1f));
        Place(panel.rectTransform, Vector2.zero, new Vector2(860f, 880f));
        Transform parent = panel.transform;

        TextMeshProUGUI title = NewText("Title", parent, "일시정지", 64f, TextAlignmentOptions.Center);
        Place(title.rectTransform, new Vector2(0f, 350f), new Vector2(700f, 90f));

        _resumeButton = NewButton("ResumeButton", parent, "계속하기", new Vector2(0f, 240f), new Vector2(560f, 84f), RequestClose, out _);

        NewRowLabel(parent, "전체화면", 135f);
        Button fullScreen = NewButton("FullScreenButton", parent, "", new Vector2(170f, 135f), new Vector2(320f, 70f), () =>
        {
            DisplaySettings.SetFullScreen(!DisplaySettings.FullScreen);
            Refresh();
        }, out _fullScreenValue);

        NewRowLabel(parent, "해상도", 40f);
        Button resolutionDown = NewButton("ResolutionDownButton", parent, "◀", new Vector2(45f, 40f), new Vector2(70f, 70f), () =>
        {
            DisplaySettings.StepResolution(-1);
            Refresh();
        }, out _);
        _resolutionValue = NewText("ResolutionValue", parent, "", 36f, TextAlignmentOptions.Center);
        Place(_resolutionValue.rectTransform, new Vector2(170f, 40f), new Vector2(180f, 70f));
        Button resolutionUp = NewButton("ResolutionUpButton", parent, "▶", new Vector2(295f, 40f), new Vector2(70f, 70f), () =>
        {
            DisplaySettings.StepResolution(1);
            Refresh();
        }, out _);

        NewRowLabel(parent, "수직동기화", -55f);
        Button vSync = NewButton("VSyncButton", parent, "", new Vector2(170f, -55f), new Vector2(320f, 70f), () =>
        {
            DisplaySettings.SetVSync(!DisplaySettings.VSync);
            Refresh();
        }, out _vSyncValue);

        NewRowLabel(parent, "전투 속도", -150f);
        Button battleSpeed = NewButton("BattleSpeedButton", parent, "", new Vector2(170f, -150f), new Vector2(320f, 70f), () =>
        {
            // 전투 중에 바꿨으면 메뉴를 닫을 때 새 속도로 돌아간다 (시간 배율은 BattleSpeed 가 정한다)
            BattleSpeed.Step();
            Refresh();
        }, out _battleSpeedValue);

        Button quit = NewButton("QuitButton", parent, "게임 종료", new Vector2(0f, -260f), new Vector2(560f, 84f), QuitGame, out _);

        TextMeshProUGUI hint = NewText("Hint", parent, "Esc : 닫기 / 연출 건너뛰기     클릭 : 대사 바로 보기\nTab : 상태창 접기     Shift+클릭 : 스킬 가득 채우기", 26f, TextAlignmentOptions.Center);
        hint.color = new Color(1f, 1f, 1f, 0.6f);
        Place(hint.rectTransform, new Vector2(0f, -370f), new Vector2(820f, 84f));

        // 방향키로는 이 메뉴의 버튼 사이에서만 움직인다
        Link(_resumeButton, quit, fullScreen, null, null);
        Link(fullScreen, _resumeButton, resolutionDown, null, null);
        Link(resolutionDown, fullScreen, vSync, null, resolutionUp);
        Link(resolutionUp, fullScreen, vSync, resolutionDown, null);
        Link(vSync, resolutionDown, battleSpeed, null, null);
        Link(battleSpeed, vSync, quit, null, null);
        Link(quit, battleSpeed, _resumeButton, null, null);
    }

    /// <summary>게임이 쓰는 한글 폰트를 찾아 쓴다 (씬을 수정하지 않으려고 이미 불러와진 에셋에서 찾는다). 코드로 글자를 만드는 다른 곳도 함께 쓴다.</summary>
    public static TMP_FontAsset FindFont()
    {
        TMP_FontAsset[] loaded = Resources.FindObjectsOfTypeAll<TMP_FontAsset>();
        TMP_FontAsset best = null;
        for (int i = 0; i < loaded.Length; i++)
        {
            if (loaded[i].name == "Sam3KRFont SDF") return loaded[i];
            if (best == null && loaded[i].HasCharacter('일')) best = loaded[i];
        }
        return best != null ? best : TMP_Settings.defaultFontAsset;
    }

    private static void Place(RectTransform rect, Vector2 position, Vector2 size)
    {
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }

    private static void Link(Button button, Button up, Button down, Button left, Button right)
    {
        Navigation navigation = new Navigation();
        navigation.mode = Navigation.Mode.Explicit;
        navigation.selectOnUp = up;
        navigation.selectOnDown = down;
        navigation.selectOnLeft = left;
        navigation.selectOnRight = right;
        button.navigation = navigation;
    }

    private static Image NewImage(string objectName, Transform parent, Color color)
    {
        GameObject go = new GameObject(objectName, typeof(RectTransform));
        go.layer = UiLayer;
        go.transform.SetParent(parent, false);
        Image image = go.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private TextMeshProUGUI NewText(string objectName, Transform parent, string content, float size, TextAlignmentOptions alignment)
    {
        GameObject go = new GameObject(objectName, typeof(RectTransform));
        go.layer = UiLayer;
        go.transform.SetParent(parent, false);
        TextMeshProUGUI text = go.AddComponent<TextMeshProUGUI>();
        if (_font != null) text.font = _font;
        text.fontSize = size;
        text.alignment = alignment;
        text.color = Color.white;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.raycastTarget = false;
        text.text = content;
        return text;
    }

    private void NewRowLabel(Transform parent, string content, float y)
    {
        TextMeshProUGUI label = NewText(content, parent, content, 40f, TextAlignmentOptions.Left);
        Place(label.rectTransform, new Vector2(-200f, y), new Vector2(300f, 70f));
    }

    private Button NewButton(string objectName, Transform parent, string label, Vector2 position, Vector2 size, UnityAction onClick, out TextMeshProUGUI labelText)
    {
        Image image = NewImage(objectName, parent, Color.white);
        Place(image.rectTransform, position, size);
        image.raycastTarget = true;

        Button button = image.gameObject.AddComponent<Button>();
        ColorBlock colors = button.colors;
        colors.normalColor = new Color(1f, 1f, 1f, 0.12f);
        colors.highlightedColor = new Color(1f, 1f, 1f, 0.32f);
        colors.selectedColor = new Color(1f, 1f, 1f, 0.32f);
        colors.pressedColor = new Color(1f, 1f, 1f, 0.5f);
        colors.fadeDuration = 0.08f;
        button.colors = colors;
        button.targetGraphic = image;
        button.onClick.AddListener(onClick);
        UiJuice.Attach(button);

        labelText = NewText("Label", image.transform, label, 40f, TextAlignmentOptions.Center);
        labelText.rectTransform.anchorMin = Vector2.zero;
        labelText.rectTransform.anchorMax = Vector2.one;
        labelText.rectTransform.offsetMin = Vector2.zero;
        labelText.rectTransform.offsetMax = Vector2.zero;
        return button;
    }
    #endregion
}
