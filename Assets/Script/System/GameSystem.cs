using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 씬이 바뀌어도 살아 있는 게임 공용 오브젝트. 게임을 켤 때 자동으로 하나 만들어진다. (씬 파일에는 없다)
/// 저장된 화면 설정 적용과 일시정지 메뉴를 맡는다.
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
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        // 씬이 바뀌는 순간에는 일시정지가 열려 있을 수 없다 (시간이 멈춘 채로 다음 씬이 시작되지 않게)
        _pauseMenu.Close();
    }
}
