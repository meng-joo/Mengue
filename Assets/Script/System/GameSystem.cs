using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

/// <summary>
/// 씬이 바뀌어도 살아 있는 게임 공용 오브젝트. 게임을 켤 때 자동으로 하나 만들어진다. (씬 파일에는 없다)
/// 저장된 화면 설정 적용, 일시정지 메뉴, 이어하기, 끌 때 자동 저장을 맡는다.
/// </summary>
public class GameSystem : MonoBehaviour
{
    public static GameSystem Instance { get; private set; }

    private PauseMenu _pauseMenu;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Instance = null;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Boot()
    {
        DisplaySettings.ApplySaved();
        // 한글도 낱말 사이(빈칸)에서만 줄을 바꾼다. 끄면 "없습 / 니다" 처럼 낱말 가운데서 끊긴다
        TMPro.TMP_Settings.useModernHangulLineBreakingRules = true;

        GameObject go = new GameObject("__GameSystem");
        DontDestroyOnLoad(go);
        go.AddComponent<GameSystem>();
    }

    private void Awake()
    {
        Instance = this;
        _pauseMenu = gameObject.AddComponent<PauseMenu>();
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
        Application.quitting += OnQuitting;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        Application.quitting -= OnQuitting;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name != "MainGame") BattleSpeed.Apply(false);

        // 옛날 PC 의 바탕화면은 씬에 없다. 처음 열린 씬에서 만들어져 끝까지 살아 있고, 게임은 그 안의 창에서 돈다
        RetroDesktop.OnSceneLoaded(scene);

        // 그림의 점 하나가 모든 화면에서 같은 크기가 되게 한다
        UiKit.UnifyDots();

        // 2022년의 엔딩은 글자가 무지개색이다. 다른 화면처럼 흰색으로 맞춘다
        if (scene.name == "END") UiKit.WhitenTexts(scene);

        // 씬의 모든 버튼에 손맛(올리면 커지고 누르면 튕긴다)을 붙인다
        UiJuice.AttachAll();
        InkButton.AttachAll();
    }

    private void OnQuitting()
    {
        PlayLog.Quit();
        SaveGame.Save();
    }

    /// <summary>Esc 를 누른 것처럼 설정 창을 연다. (바탕화면의 "설정")</summary>
    public void OpenSettings()
    {
        _pauseMenu.Open();
    }

    /// <summary>설정 창이 떠 있으면 내용을 지금 값에 맞춘다.</summary>
    public void RefreshSettings()
    {
        _pauseMenu.Refresh();
    }

    private void Update()
    {
        BattleSpeed.Tick();
    }

    private void LateUpdate()
    {
        // 마우스로 누른 버튼이 "선택된" 채로 남아 있으면 Space·Enter 가 그 버튼을 다시 누른다.
        // 키보드로 고르는 화면은 설정 창뿐이므로, 그 밖에서는 선택을 바로 풀어 둔다.
        if (PauseMenu.HasFocus) return;
        EventSystem eventSystem = EventSystem.current;
        if (eventSystem != null && eventSystem.currentSelectedGameObject != null) eventSystem.SetSelectedGameObject(null);
    }

    #region 이어하기
    /// <summary>저장된 진행 상황으로 메인 게임을 시작한다. 저장이 없으면 새 게임과 같다.</summary>
    public void ContinueGame()
    {
        // 씬이 열리면 GameManager 가 이 값을 받아 이번 판으로 쓴다 (null 이면 새 판)
        GameManager.PendingRun = SaveGame.Load();
        SaveGame.Suspended = false;
        SceneManager.LoadScene("MainGame");
    }
    #endregion
}
