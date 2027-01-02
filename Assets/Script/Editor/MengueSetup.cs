using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// 에디터 도구 (메뉴: Mengue).
///  - MainGame 씬 연결 맞추기: 스크립트가 쓰는 참조 중 씬에서 비어 있는 것을 채운다. 여러 번 실행해도 결과가 같다.
///  - 밸런스 수치를 기본값으로: 데이터 에셋(Assets/So)의 수치를 기본값으로 되돌린다.
///  - UI 글씨 한 단계 작게 / 크게: MainGame 씬의 UI 글씨 크기를 한꺼번에 바꾼다.
///  - UI 그림의 픽셀 크기 맞추기: Assets/Image 의 그림(Sprite)을 모두 Pixels Per Unit 64 로 맞춘다.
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

    // 집과 동굴의 음악. 비어 있을 때만 넣는다 (인스펙터에서 바꾼 음악은 그대로 둔다)
    private static readonly string[] HomeSongs =
    {
        "Assets/Sound/home-repairs-hammer-saw-and-drill-by-prettysleepy-art-12354.mp3",
        "Assets/Sound/intro-01-chiptune-c64-6581.mp3",
    };
    private static readonly string[] CaveSongs =
    {
        "Assets/Sound/neonon-109616.mp3",
        "Assets/Sound/pixel-perfect-112527.mp3",
    };

    /// <summary>
    /// 코드가 실행 중에 재질을 만들어 쓰는 셰이더 (Fx). 씬의 어떤 재질도 쓰지 않는 조합(소프트 파티클 끔)이
    /// 빌드에서 빠지지 않도록 "Always Included Shaders" 에 넣는다.
    /// </summary>
    private static readonly string[] RuntimeShaders =
    {
        "Mengue/Particles/Additive",
        "Mengue/Particles/Alpha Blended",
    };

    /// <summary>"UI 글씨 한 단계 작게"가 곱하는 값.</summary>
    private const float TextStep = 0.86f;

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

    [MenuItem("Mengue/플레이 기록 폴더 열기")]
    public static void OpenPlayLog()
    {
        System.IO.Directory.CreateDirectory(PlayLog.Folder);
        EditorUtility.OpenWithDefaultApp(PlayLog.Folder);
    }

    [MenuItem("Mengue/저장된 진행 상황 지우기")]
    public static void DeleteSaveMenu()
    {
        SaveGame.Delete();
        Debug.Log("[Mengue] 저장된 진행 상황을 지웠습니다.");
    }

    [MenuItem("Mengue/캐릭터, 필살기, 집의 건물 모두 열기 (시험용)")]
    public static void OpenAllCharactersMenu()
    {
        if (!EditorUtility.DisplayDialog("Mengue", "캐릭터 7명과 필살기, 집의 건물(대자보, 훈련장, 대장간, 도감, 오락실)을 모두 엽니다. 시험할 때만 쓰세요.\n('캐릭터 기록 지우기'를 누르면 처음 상태로 돌아갑니다)", "열기", "취소")) return;
        Profile.OpenAll();
        Debug.Log("[Mengue] 캐릭터와 필살기, 집의 건물을 모두 열었습니다.");
    }

    private const string OpenFloorsMenuName = "Mengue/지금 판의 동굴 층 모두 열기 (시험용, 플레이 중에)";

    [MenuItem(OpenFloorsMenuName)]
    public static void OpenFloorsMenu()
    {
        GameManager.Run.bestMoney = Mathf.Max(GameManager.Run.bestMoney, GameBalance.FloorMoney(GameBalance.FloorCount));
        GameManager.Run.bossKills = Mathf.Max(GameManager.Run.bossKills, GameBalance.FloorBosses(GameBalance.FloorCount));
        Debug.Log("[Mengue] 이번 판의 동굴 층을 모두 열었습니다. 집의 계단에서 층을 고를 수 있습니다.");
    }

    [MenuItem(OpenFloorsMenuName, true)]
    private static bool CanOpenFloors()
    {
        return Application.isPlaying && GameManager.instance != null && GameManager.Run != null;
    }

    [MenuItem("Mengue/캐릭터 기록 지우기")]
    public static void ClearProfileMenu()
    {
        if (!EditorUtility.DisplayDialog("Mengue", "캐릭터 해금, 필살기의 숙련, 집의 건물, 도감, 누적 기록을 모두 지웁니다. 되돌릴 수 없습니다.", "지우기", "취소")) return;
        Profile.Clear();
        Debug.Log("[Mengue] 캐릭터 기록을 지웠습니다.");
    }

    [MenuItem("Mengue/UI 글씨 한 단계 작게 (MainGame)")]
    public static void ShrinkUiTextMenu()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        ScaleUiText(TextStep);
    }

    [MenuItem("Mengue/UI 글씨 한 단계 크게 (MainGame)")]
    public static void GrowUiTextMenu()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        ScaleUiText(1f / TextStep);
    }

    /// <summary>배치 모드용: -executeMethod MengueSetup.ShrinkUiTextBatch (실행할 때마다 한 단계씩 작아진다)</summary>
    public static void ShrinkUiTextBatch()
    {
        EditorApplication.Exit(ScaleUiText(TextStep) ? 0 : 1);
    }

    [MenuItem("Mengue/UI 그림의 픽셀 크기 맞추기 (PPU 64)")]
    public static void UnifySpritePixels()
    {
        int changed = 0;
        string[] guids = AssetDatabase.FindAssets("t:Sprite", new[] { "Assets/Image" });
        for (int i = 0; i < guids.Length; i++)
        {
            TextureImporter importer = AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(guids[i])) as TextureImporter;
            if (importer == null || Mathf.Approximately(importer.spritePixelsPerUnit, UiKit.SpritePixelsPerUnit)) continue;
            importer.spritePixelsPerUnit = UiKit.SpritePixelsPerUnit;
            importer.SaveAndReimport();
            changed++;
        }
        Debug.Log($"[Mengue] UI 그림의 Pixels Per Unit 을 {UiKit.SpritePixelsPerUnit} 로 맞췄습니다. ({changed}개 바꿈)");
    }

    /// <summary>배치 모드용: -executeMethod MengueSetup.RunAll</summary>
    public static void RunAll()
    {
        ApplyDefaultBalance();
        SfxBankEditor.Fill(false);
        FillUiArt();
        bool ok = ConnectScene();
        EditorApplication.Exit(ok ? 0 : 1);
    }
    #endregion

    #region 단추의 그림
    private const string UiArtPath = "Assets/Resources/" + UiArt.ResourceName + ".asset";

    // 단추와 창에 쓰는 그림 표(UiArt)의 빈칸을 직접 그린 그림으로 채운다. 이미 끼워 둔 것은 그대로 둔다
    private static void FillUiArt()
    {
        UiArt art = AssetDatabase.LoadAssetAtPath<UiArt>(UiArtPath);
        if (art == null)
        {
            art = ScriptableObject.CreateInstance<UiArt>();
            AssetDatabase.CreateAsset(art, UiArtPath);
        }

        Put(ref art.frame, "UI_BackGround");
        Put(ref art.button, "UI_StartButton");
        Put(ref art.skill, "AttackSkill");
        Put(ref art.gauge, "UI_SoundSettingImageBackground");
        Put(ref art.close, "UI_BackImage_Store");
        Put(ref art.bag, "UI_Inventory");
        Put(ref art.quest, "ExclamationMark");
        Put(ref art.attack, "UI_AttackUp");
        Put(ref art.heal, "UI_Health");
        Put(ref art.defence, "UI_Defence");
        Put(ref art.empty, "UI_QuestionMark");
        Put(ref art.special, "ExclamationMark");
        EditorUtility.SetDirty(art);
        AssetDatabase.SaveAssets();
    }

    private static void Put(ref Sprite slot, string picture)
    {
        if (slot == null) slot = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Image/Mengue_" + picture + ".png");
        if (slot == null) Debug.LogError("[Mengue] 단추에 쓸 그림이 없다: Mengue_" + picture);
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
        player.playerSpeed = 10;
        player.currentMoney = 30;
        player.moneyValue = 1;

        // 적의 공격력은 패링(막으면 절반, 완벽하면 0)을 넣으면서 20% 올렸고,
        // 전투 연출이 짧아진 만큼 체력을 올려 한 전투의 턴 수(= 패링할 기회)를 늘렸다
        common.enemyHealth = 10;
        common.enemyAttack = 5;
        common.enemyDefence = 0;
        common.enemyMoney = 10;
        common.enemyMoveDeley = 3;
        common.enemySpeed = 10;
        common.healthPerLevel = 6.5f;
        common.attackPerLevel = 2.8f;
        common.defencePerLevel = 0.75f;
        common.speedPerLevel = 0.4f;
        common.moneyGrowth = 1.22f;
        common.displayName = "흐헹헹";
        common.attackName = "폭발펀치";

        boss.enemyHealth = 26;
        boss.enemyAttack = 7;
        boss.enemyDefence = 2;
        boss.enemyMoney = 80;
        boss.enemyMoveDeley = 5;
        boss.enemySpeed = 8;
        boss.healthPerLevel = 9.5f;
        boss.attackPerLevel = 3.3f;
        boss.defencePerLevel = 0.75f;
        boss.speedPerLevel = 0.4f;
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

        // 집과 동굴의 음악
        SoundClips soundClips = Find<SoundClips>();
        if (soundClips != null)
        {
            FillEmptyArray(soundClips, "_homeSound", HomeSongs);
            FillEmptyArray(soundClips, "_caveSound", CaveSongs);
        }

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

        int shaders = IncludeRuntimeShaders();

        Debug.Log("[Mengue] MainGame 씬 연결 완료: 바뀐 곳 " + _changes + "개, 빌드에 넣은 셰이더 " + shaders + "개");
        return true;
    }

    // 코드가 재질을 만들어 쓰는 셰이더를 Graphics 설정의 "Always Included Shaders" 에 넣는다. 새로 넣은 수를 돌려준다
    private static int IncludeRuntimeShaders()
    {
        Object[] settings = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset");
        if (settings == null || settings.Length == 0) return 0;

        SerializedObject serialized = new SerializedObject(settings[0]);
        SerializedProperty list = serialized.FindProperty("m_AlwaysIncludedShaders");
        if (list == null) return 0;

        int added = 0;
        for (int i = 0; i < RuntimeShaders.Length; i++)
        {
            Shader shader = Shader.Find(RuntimeShaders[i]);
            if (shader == null)
            {
                Debug.LogError("[Mengue] 셰이더 " + RuntimeShaders[i] + " 를 찾지 못했습니다.");
                continue;
            }

            bool found = false;
            for (int j = 0; j < list.arraySize; j++)
            {
                if (list.GetArrayElementAtIndex(j).objectReferenceValue == shader) found = true;
            }
            if (found) continue;

            list.InsertArrayElementAtIndex(list.arraySize);
            list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = shader;
            added++;
        }

        if (added > 0)
        {
            serialized.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
        }
        return added;
    }
    #endregion

    #region UI 글씨 크기
    /// <summary>
    /// MainGame 씬의 UI 글씨(TextMeshPro UI, 레거시 Text) 크기에 factor 를 곱하고 저장한다.
    /// 화면 전환의 V·S 글자와 월드에 놓인 글자(3D TextMeshPro)는 그대로 둔다.
    /// </summary>
    public static bool ScaleUiText(float factor)
    {
        Scene scene = EditorSceneManager.OpenScene(MainScene, OpenSceneMode.Single);

        BattleEffect battleEffect = Find<BattleEffect>();
        int changed = 0;

        foreach (TextMeshProUGUI text in Object.FindObjectsByType<TextMeshProUGUI>(FindObjectsInactive.Include))
        {
            if (battleEffect != null && battleEffect._vs != null && System.Array.IndexOf(battleEffect._vs, text) >= 0) continue;

            SerializedObject serialized = new SerializedObject(text);
            changed += Multiply(serialized, "m_fontSize", factor);
            changed += Multiply(serialized, "m_fontSizeBase", factor);
            changed += Multiply(serialized, "m_fontSizeMin", factor);
            changed += Multiply(serialized, "m_fontSizeMax", factor);
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        foreach (Text text in Object.FindObjectsByType<Text>(FindObjectsInactive.Include))
        {
            SerializedObject serialized = new SerializedObject(text);
            SerializedProperty size = serialized.FindProperty("m_FontData.m_FontSize");
            if (size == null) continue;

            int next = Mathf.Max(1, Mathf.RoundToInt(size.intValue * factor));
            if (next == size.intValue) continue;

            size.intValue = next;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            changed++;
        }

        if (changed > 0)
        {
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        Debug.Log("[Mengue] UI 글씨 크기 x" + factor.ToString("0.###") + ": 바뀐 값 " + changed + "개");
        return true;
    }

    private static int Multiply(SerializedObject serialized, string field, float factor)
    {
        SerializedProperty property = serialized.FindProperty(field);
        if (property == null || property.propertyType != SerializedPropertyType.Float) return 0;

        // 소수 둘째 자리까지만 남긴다 (작게 → 크게를 되풀이해도 값이 지저분해지지 않게)
        float next = Mathf.Round(property.floatValue * factor * 100f) / 100f;
        if (Mathf.Approximately(next, property.floatValue)) return 0;

        property.floatValue = next;
        return 1;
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

    // 배열 필드가 비어 있으면 에셋들을 순서대로 넣는다. 이미 들어 있으면 그대로 둔다
    private static void FillEmptyArray(Object target, string field, string[] paths)
    {
        SerializedObject serialized = new SerializedObject(target);
        SerializedProperty property = serialized.FindProperty(field);
        if (property == null || !property.isArray)
        {
            Debug.LogError("[Mengue] " + target.GetType().Name + " 에 " + field + " 배열이 없습니다.");
            return;
        }
        if (property.arraySize > 0) return;

        property.arraySize = paths.Length;
        for (int i = 0; i < paths.Length; i++)
        {
            Object asset = AssetDatabase.LoadAssetAtPath<Object>(paths[i]);
            if (asset == null) Debug.LogError("[Mengue] " + paths[i] + " 를 찾지 못했습니다.");
            property.GetArrayElementAtIndex(i).objectReferenceValue = asset;
        }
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
