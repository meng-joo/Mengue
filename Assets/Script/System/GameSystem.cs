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
        // 씬이 바뀌는 순간에는 일시정지가 열려 있을 수 없다 (시간이 멈춘 채로 다음 씬이 시작되지 않게)
        _pauseMenu.Close();
        if (scene.name != "MainGame") BattleSpeed.Apply(false);

        // 시작 화면(옛날 PC 의 바탕화면)은 씬에 없고 여기서 만든다
        if (scene.name == "Start") RetroDesktop.Create(scene);

        // 씬의 모든 버튼에 손맛(올리면 커지고 누르면 튕긴다)을 붙인다
        UiJuice.AttachAll();
    }

    private void OnQuitting()
    {
        SaveGame.Save();
    }

    /// <summary>Esc 를 누른 것처럼 설정(일시정지 메뉴)을 연다. (시작 화면의 "설정")</summary>
    public void OpenSettings()
    {
        _pauseMenu.Open();
    }

    private void Update()
    {
        BattleSpeed.Tick();
    }

    private void LateUpdate()
    {
        // 마우스로 누른 버튼이 "선택된" 채로 남아 있으면 Space·Enter 가 그 버튼을 다시 누른다.
        // 키보드로 고르는 화면은 일시정지 메뉴뿐이므로, 그 밖에서는 선택을 바로 풀어 둔다.
        if (PauseMenu.IsOpen) return;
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
