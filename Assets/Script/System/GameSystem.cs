using System.Collections;
using UnityEngine;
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
    }

    private void OnQuitting()
    {
        SaveGame.Save();
    }

    #region 이어하기
    /// <summary>저장된 진행 상황으로 메인 게임을 시작한다. 저장이 없으면 새 게임과 같다.</summary>
    public void ContinueGame()
    {
        SaveData data = SaveGame.Load();
        if (data == null)
        {
            SaveGame.Suspended = false;
            SceneManager.LoadScene("MainGame");
            return;
        }

        StartCoroutine(ContinueRoutine(data));
    }

    private IEnumerator ContinueRoutine(SaveData data)
    {
        SaveGame.Suspended = true;   // 되돌리는 동안에는 덮어쓰지 않는다

        // 1) 씬이 올라오기 전에: 게임 전체가 공유하는 값
        Moving.ReadFrom(data);
        SceneManager.LoadScene("MainGame");

        // 2) 씬이 올라오고 각 스크립트의 Start가 끝난 다음 프레임에: 씬 오브젝트가 들고 있는 값
        yield return null;
        while (SceneManager.GetActiveScene().name != "MainGame") yield return null;
        yield return null;

        PlayerBehave player = FindAnyObjectByType<PlayerBehave>(FindObjectsInactive.Include);
        BackGround backGround = FindAnyObjectByType<BackGround>();
        if (player != null && backGround != null) SaveGame.ApplyToScene(data, player, backGround);
        SaveGame.Suspended = false;

        // 3) 처음 적·보스가 다 놓인 뒤에: 상점 강화로 늘어나 있던 적·보스
        while (backGround != null && !backGround.IsWorldReady) yield return null;
        if (backGround == null) yield break;

        int extraEnemies = SaveGame.ExtraEnemies(data);
        int extraBosses = SaveGame.ExtraBosses(data);
        for (int i = 0; i < extraEnemies; i++) backGround.CreateEnemy();
        for (int i = 0; i < extraBosses; i++) backGround.CreateBoss();
    }
    #endregion
}
