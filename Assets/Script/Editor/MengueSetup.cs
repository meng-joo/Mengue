using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// 에디터 도구 (메뉴: Mengue).
///  - MainGame 씬 연결 맞추기: 스크립트가 쓰는 참조 중 씬에서 비어 있는 것을 채운다. 여러 번 실행해도 결과가 같다.
///  - 밸런스 수치를 기본값으로: 데이터 에셋(Assets/So)의 수치를 기본값으로 되돌린다.
/// </summary>
public static class MengueSetup
{
    private const string MainScene = "Assets/Scenes/MainGame.unity";
    private const string PlayerDataPath = "Assets/So/PlayerDataSO.asset";
    private const string CommonEnemyPath = "Assets/So/CommonEnemyData.asset";
    private const string BossEnemyPath = "Assets/So/BossEnemyData.asset";
    private const string EnemyPrefabPath = "Assets/Prefab/Enemy.prefab";
    private const string BossPrefabPath = "Assets/Prefab/Boss.prefab";
    private const string BattleSkyboxPath = "Assets/Mat/SkyBox.mat";

    private static int _changes;

    #region 메뉴
    [MenuItem("Mengue/MainGame 씬 연결 맞추기")]
    public static void ConnectSceneMenu()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        ConnectScene();
    }

    [MenuItem("Mengue/밸런스 수치를 기본값으로")]
    public static void ApplyDefaultBalanceMenu()
    {
        if (!EditorUtility.DisplayDialog("Mengue", "플레이어·적·보스 데이터(Assets/So)의 수치를 기본값으로 되돌립니다.", "되돌리기", "취소")) return;
        ApplyDefaultBalance();
    }

    [MenuItem("Mengue/저장된 진행 상황 지우기")]
    public static void DeleteSaveMenu()
    {
        SaveGame.Delete();
        Debug.Log("[Mengue] 저장된 진행 상황을 지웠습니다.");
    }

    /// <summary>배치 모드용: -executeMethod MengueSetup.RunAll</summary>
    public static void RunAll()
    {
        ApplyDefaultBalance();
        bool ok = ConnectScene();
        EditorApplication.Exit(ok ? 0 : 1);
    }
    #endregion

    #region 밸런스 기본값
    public static void ApplyDefaultBalance()
    {
        PlayerDataSO player = AssetDatabase.LoadAssetAtPath<PlayerDataSO>(PlayerDataPath);
        EnemyDataSO common = AssetDatabase.LoadAssetAtPath<EnemyDataSO>(CommonEnemyPath);
        EnemyDataSO boss = AssetDatabase.LoadAssetAtPath<EnemyDataSO>(BossEnemyPath);
        if (player == null || common == null || boss == null)
        {
            Debug.LogError("[Mengue] Assets/So 의 데이터 에셋을 찾지 못했습니다.");
            return;
        }

        player.playerAttack = 3;
        player.playerHealth = 20;
        player.playerDefence = 3;
        player.currentMoney = 30;
        player.moneyValue = 1;

        common.enemyHealth = 8;
        common.enemyAttack = 4;
        common.enemyDefence = 0;
        common.enemyMoney = 10;
        common.enemyMoveDeley = 3;
        common.healthPerLevel = 5f;
        common.attackPerLevel = 2f;
        common.defencePerLevel = 0.75f;
        common.moneyGrowth = 1.22f;
        common.displayName = "흐헹헹";
        common.attackName = "폭발펀치";

        boss.enemyHealth = 20;
        boss.enemyAttack = 6;
        boss.enemyDefence = 2;
        boss.enemyMoney = 80;
        boss.enemyMoveDeley = 5;
        boss.healthPerLevel = 7.5f;
        boss.attackPerLevel = 2.3f;
        boss.defencePerLevel = 0.75f;
        boss.moneyGrowth = 1.22f;
        boss.displayName = "뽀스";
        boss.attackName = "전기찌릿";

        EditorUtility.SetDirty(player);
        EditorUtility.SetDirty(common);
        EditorUtility.SetDirty(boss);
        AssetDatabase.SaveAssets();
        Debug.Log("[Mengue] 밸런스 수치를 기본값으로 맞췄습니다.");
    }
    #endregion

    #region 씬 연결
    public static bool ConnectScene()
    {
        _changes = 0;
        Scene scene = EditorSceneManager.OpenScene(MainScene, OpenSceneMode.Single);

        GameManager gameManager = Find<GameManager>();
        Setting setting = Find<Setting>();
        PlayerBehave player = Find<PlayerBehave>();
        StoreUI storeUI = Find<StoreUI>();
        SkillUI skillUI = Find<SkillUI>();
        StateUI stateUI = Find<StateUI>();
        RandomGacha gacha = Find<RandomGacha>();
        SettingUI settingUI = Find<SettingUI>();
        BattleEffect battleEffect = Find<BattleEffect>();

        if (gameManager == null || setting == null || player == null || storeUI == null || skillUI == null || stateUI == null || gacha == null)
        {
            Debug.LogError("[Mengue] MainGame 씬에서 필요한 오브젝트를 찾지 못했습니다.");
            return false;
        }

        PlayerDataSO playerData = AssetDatabase.LoadAssetAtPath<PlayerDataSO>(PlayerDataPath);
        EnemyDataSO common = AssetDatabase.LoadAssetAtPath<EnemyDataSO>(CommonEnemyPath);
        EnemyDataSO boss = AssetDatabase.LoadAssetAtPath<EnemyDataSO>(BossEnemyPath);
        GameObject enemyPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(EnemyPrefabPath);
        GameObject bossPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(BossPrefabPath);

        // 데이터
        SetReference(gameManager, "playerData", playerData);
        SetReference(gameManager, "commonEnemyData", common);
        SetReference(gameManager, "bossEnemyData", boss);
        SetReference(player, "_playerDataSo", playerData);

        // 맵: 적 프리팹과 처음 적 수
        SetReference(setting, "enemyPrefab", enemyPrefab);
        SetReference(setting, "bossPrefab", bossPrefab);
        SetInt(setting, "enemycount", 5);
        SetInt(setting, "bosscount", 1);

        // 플레이어
        SetReference(player, "_setting", setting);
        SetReference(player, "_skillUI", skillUI);
        SetReference(player, "_storeUI", storeUI);
        SetReference(player, "_stateUI", stateUI);
        SetReference(player, "ani", player.GetComponent<Animator>());
        if (battleEffect != null) SetReference(player, "_battleEffect", battleEffect);

        // 상점
        SetReference(storeUI, "_setting", setting);
        SetReference(storeUI, "_randomGacha", gacha);
        SetReference(storeUI, "commonEnemyData", common);
        SetReference(storeUI, "bossEnemyData", boss);
        SetReference(storeUI, "_playerBehave", player);

        // 전투 UI
        SetReference(skillUI, "_storeUI", storeUI);
        SetReference(skillUI, "_stateUI", stateUI);

        // 상태창 → 설정 창
        if (settingUI != null) SetReference(stateUI, "settingBackGround", settingUI.GetComponent<Image>());

        // 전투 화면 배경 하늘 (직접 만든 SkyBox 재질)
        BattleCamera battleCamera = Find<BattleCamera>();
        Material battleSkybox = AssetDatabase.LoadAssetAtPath<Material>(BattleSkyboxPath);
        if (battleCamera != null && battleSkybox != null) SetReference(battleCamera, "battleSkybox", battleSkybox);

        // 꺼져 있던 매니저 오브젝트 (VS 연출, 효과음)
        Activate(scene, "Manager/EffectManager");
        Activate(scene, "Manager/EffectSoundManager");

        // 인벤토리 판이 있는 캔버스만 고정 픽셀 크기로 돼 있다. 다른 캔버스처럼 1920x1080 기준으로 맞춘다
        GameObject homeCanvas = FindRoot(scene, "HomeCanvas", true);
        if (homeCanvas != null)
        {
            CanvasScaler scaler = homeCanvas.GetComponent<CanvasScaler>();
            if (scaler != null && (scaler.uiScaleMode != CanvasScaler.ScaleMode.ScaleWithScreenSize || scaler.referenceResolution != new Vector2(1920f, 1080f)))
            {
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920f, 1080f);
                scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
                scaler.matchWidthOrHeight = 0f;
                EditorUtility.SetDirty(scaler);
                _changes++;
            }
        }

        if (_changes > 0)
        {
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        Debug.Log("[Mengue] MainGame 씬 연결 완료: 바뀐 곳 " + _changes + "개");
        return true;
    }

    private static T Find<T>() where T : Object
    {
        return Object.FindAnyObjectByType<T>(FindObjectsInactive.Include);
    }

    private static GameObject FindRoot(Scene scene, string rootName, bool activeOnly)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (root.name == rootName && (!activeOnly || root.activeSelf)) return root;
        }
        return null;
    }

    private static void Activate(Scene scene, string path)
    {
        int slash = path.IndexOf('/');
        GameObject root = FindRoot(scene, slash < 0 ? path : path.Substring(0, slash), false);
        Transform target = root == null ? null : (slash < 0 ? root.transform : root.transform.Find(path.Substring(slash + 1)));
        if (target == null)
        {
            Debug.LogWarning("[Mengue] 씬에 " + path + " 가 없습니다.");
            return;
        }

        if (!target.gameObject.activeSelf)
        {
            target.gameObject.SetActive(true);
            EditorUtility.SetDirty(target.gameObject);
            _changes++;
        }
    }

    private static void SetReference(Object target, string field, Object value)
    {
        SerializedObject serialized = new SerializedObject(target);
        SerializedProperty property = serialized.FindProperty(field);
        if (property == null)
        {
            Debug.LogError("[Mengue] " + target.GetType().Name + " 에 " + field + " 필드가 없습니다.");
            return;
        }
        if (value == null)
        {
            Debug.LogError("[Mengue] " + target.GetType().Name + "." + field + " 에 넣을 대상을 찾지 못했습니다.");
            return;
        }
        if (property.objectReferenceValue == value) return;

        property.objectReferenceValue = value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        _changes++;
    }

    private static void SetInt(Object target, string field, int value)
    {
        SerializedObject serialized = new SerializedObject(target);
        SerializedProperty property = serialized.FindProperty(field);
        if (property == null)
        {
            Debug.LogError("[Mengue] " + target.GetType().Name + " 에 " + field + " 필드가 없습니다.");
            return;
        }
        if (property.intValue == value) return;

        property.intValue = value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        _changes++;
    }
    #endregion
}
