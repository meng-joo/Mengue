# MENGUE (리메이크 · URP, `main` 브랜치)

Unity로 만든 그리드 기반 3D 턴제 게임. 씬 흐름: Start → MainGame → END
(씬 전환은 `SceneManager.LoadScene("씬이름")` 문자열 방식이므로 씬 이름을 바꾸지 말 것)

2022년 9월 당시의 main(집 ↔ 동굴 구조, 상점 주인, 인벤토리 버튼)을 뼈대로, 2022년 8월 완성본의 전투·상점·뽑기 연출을 옮기고
로직·밸런스·편의 기능을 새로 짠 브랜치다. **완성본과 똑같이 동작해야 한다는 제약은 이 브랜치에 없다.**
(그 제약이 있는 것은 `optimize/complete-2022` 브랜치다)

이 브랜치는 Built-in Render Pipeline 으로 만든 리메이크(커밋 `3697bb9`, 예전 `remake/home-cave` 브랜치)를 URP 로 옮긴 것이다. 게임 코드는 같고 렌더링 설정만 다르다.
**화면은 Built-in 때와 같게 나와야 한다** — 아래 "렌더링 (URP)"의 전용 셰이더·후처리가 그 역할을 한다.

## 게임 흐름
- 집(11x11): 상점 블록(위 가운데), 설정 블록(왼쪽 위), 의뢰 게시판(오른쪽 위), 계단(아래 가운데). 적과 코인이 없다
- 동굴(41x41): 일반 적이 돌아다니고 코인이 생긴다. 계단에서 E 를 누르면 집으로. 오른쪽 위에 미니맵
- 동굴의 특수 칸 (E 로 쓴다. 쓰면 사라지고 시간이 지나면 다른 곳에 다시 생긴다): **상자**(돈·스킬), **행운**(좋거나 나쁜 것 중 하나), **이벤트**(짧은 글 + 선택지)
- **위험도**(0~5): 동굴에서 적을 잡을 때마다 오른다. 일반 적이 강해지고 모든 보상이 커진다. 집에 돌아가면 0
- **보스는 돌아다니지 않는다.** 위험도 2부터 보스 칸이 나타나고(60초 뒤 사라진다), 그 위에서 E 를 누르면 보스가 나와 내 차례부터 싸운다("도전!")
- **의뢰**: 게시판에 늘 3개 ("적 5마리 처치" 등). 조건을 채우고 게시판에서 E 를 누르면 보상(돈·스킬)을 받고 새 의뢰로 바뀐다. 죽으면 사라진다
- 상점·설정·계단 칸은 밟기만 해서는 아무 일도 없다. 칸 위에 이름이 떠 있고, 올라서면 "[E] 상점 들어가기" 같은 안내가 나온다. **E 를 눌러야 쓴다**
- 적은 실시간으로 순찰한다. 바닥에 보이는 부채꼴이 시야다. 시야에 들어가면 "!" 를 띄우고 잠깐 뒤 쫓아온다 (곧게 달리면 따돌릴 수 있다)
- 적과 닿으면 전투. 쫓기다 잡히면 적이 먼저 공격하고("들켰다!"), 눈치채지 못한 적에게 내가 먼저 부딪치면 내 차례부터다("기습!")
- 적의 차례에는 줄어드는 고리에 맞춰 클릭/Space 로 막는다 (패링). 딱 맞추면 피해 0 + 반격 기회, 조금 이르면 피해 절반, 놓치면 그대로 맞는다
- 이기면 돈, 도망치면 가진 돈의 1/3을 잃는다
- 죽으면 모든 것을 잃고 처음부터. 100만 원을 모으면 END

## 기술 스택
- Unity 6000.7.1f1 (6.7 LTS). 다른 버전으로 열지 말 것
- Universal Render Pipeline 17.7 (Forward, RenderGraph). Built-in 전용 셰이더(`Standard`, `Legacy Shaders/...`, Surface Shader,
  `OnRenderImage`, `GrabPass`)는 분홍색으로 나오거나 동작하지 않는다 → 아래 "렌더링 (URP)" 참고
- 색 공간은 Gamma (2022년부터 그대로). Linear 로 바꾸면 모든 색과 빛의 밝기가 달라진다
- 입력: 레거시 Input Manager (`Input.GetAxisRaw`, `Input.GetKeyDown`). 새 Input System 아님
- 후처리: URP Volume (`Assets/Settings/Mengue_PostProcess.asset`) + 전용 효과 `MengueBloom`, `MengueVignette`,
  `MengueDepthOfField`, `MengueMotionBlur` (Post Processing Stack v2 와 같은 식. 패키지 `com.unity.postprocessing` 은 옛 프로필을 읽기 위해 남겨 두었다)
- UI 텍스트: TextMeshPro (`com.unity.ugui`에 포함, 네임스페이스 `TMPro`) + 일부 레거시 `Text`
- 트윈: DOTween (`Assets/Plugins/Demigiant`, DLL)

## 검증
스크립트를 고친 뒤에는 반드시 배치 모드로 컴파일을 확인한다. 로그에 `error CS`가 없어야 한다.
단, 에디터가 이 프로젝트를 열고 있으면 배치 실행이 불가하므로 사용자에게 콘솔 확인을 요청한다.

```powershell
& "C:\Program Files\Unity\Hub\Editor\6000.7.1f1\Editor\Unity.exe" -batchmode -quit -projectPath . -logFile Logs/compile.log
```

씬 연결이나 데이터 에셋(`Assets/So`)을 바꿔야 하면 YAML을 손으로 고치지 말고 `MengueSetup`(아래)에 넣은 뒤 실행한다.

```powershell
& "C:\Program Files\Unity\Hub\Editor\6000.7.1f1\Editor\Unity.exe" -batchmode -quit -projectPath . -logFile Logs/setup.log -executeMethod MengueSetup.RunAll
```

컴파일만으로는 "재미있는지, 화면이 괜찮은지"를 알 수 없다. 연출·밸런스를 건드렸다면 무엇이 달라지는지 설명하고
사용자가 직접 플레이로 확인하도록 안내한다.

## 폴더
- `Assets/Script/` — 직접 작성한 코드 (폴더명이 단수형 `Script`임에 주의)
  - `Data/` — `GameBalance`(공식·상수), `RunData`(한 판의 상태), `ItemInfo`(아이템 번호), `EnemyDataSO`,
    `Quests`(의뢰), `CaveEvents`(이벤트 칸의 글과 선택지)
  - `Player/`, `Enemy/`, `UI/`, `Sound/` — 게임 본체. `GameManager`, `Setting`, `SpecialTiles`, `RandomGacha`는 `Script/` 바로 아래
  - `Effect/` — 연출. `Fx`(픽셀 이펙트: 클립·아이콘·조각), `BattleFx`(전투 이펙트 묶음), `PixelArt`(글자로 그린 아이콘),
    `FloatingText`(떠오르는 글자), `BattleActor`(전투 중 캐릭터의 몸짓), `TileTrail`(지나간 칸의 빛)
  - `System/` — 편의 기능 (일시정지, 화면 옵션, 전투 속도, 저장·이어하기)
  - `Util/` — `Waits`, `Pace`, `Josa`(을/를 붙이기)
  - `Rendering/` — URP 용 후처리 (`MengueBloom`, `MengueVignette`, `MenguePostFeature`)
  - `Editor/` — `MengueSetup` (에디터 메뉴 "Mengue"), `PixelFxImport` (픽셀 이펙트 그림의 들여오기 설정)
- `Assets/So/` — 플레이어·적의 처음 값과 성장 값 (ScriptableObject)
- `Assets/Scenes/` — Start, MainGame, END
- `Assets/Settings/` — URP 에셋(`Mengue_URP`), 렌더러(`Mengue_URP_Renderer`), 후처리 프로필(`Mengue_PostProcess`)
- `Assets/Shader/` — Built-in 때와 같은 화면을 내기 위한 전용 셰이더
- `Assets/Prefab/`, `Assets/Mat/`, `Assets/Font/`, `Assets/Sound/`, `Assets/Image/` — 직접 만든 에셋
- `Assets/Resources/PixelFx/` — 픽셀 이펙트의 프레임 띠 14장 + `NOTICE.txt` (출처와 MIT 라이선스 글. **게임을 배포할 때 함께 나가야 한다**)
- `Tools/balance_sim.py` — 밸런스 시뮬레이터 (Unity와 무관한 파이썬 스크립트)
- `Tools/pixelfx_build.py`, `pixelfx_clips.py` — 받은 이펙트 그림을 게임용 띠로 깎는 도구 (Pillow 필요. 쓰는 법은 파일 머리말)
- 수정 금지(에셋 스토어 원본): `48 Particle Effect Pack`, `DavePixel`, `DinV`, `Hovl Studio`, `SimpleFX`,
  `Travis Game Assets`, `TextMesh Pro`, `Plugins/Demigiant`

## 렌더링 (URP)
Built-in 에서 옮길 때 Unity 의 자동 변환(`Universal Render Pipeline/Lit` 등)을 그대로 쓰면 Gamma 색 공간에서 밝기가 크게 달라진다
(블록이 0.44배로 어두워지고 검의 반짝임이 50배 밝아졌다). 그래서 게임에 쓰이는 재질은 아래 전용 셰이더를 쓴다.

- `Mengue/Standard (Built-in Look)` (`MengueStandard.shader`): Built-in `Standard` 와 같은 밝기. 속성 이름도 같다
  (`_Color`, `_MainTex`, `_EmissionColor` ...) → `material.color`, `SetColor("_EmissionColor")` 가 그대로 동작한다.
  `Assets/Mat` 의 재질과 `Hovl Studio/MoonSword` 재질이 쓴다. **새 재질을 만들 때도 이 셰이더를 쓴다** (URP/Lit 을 쓰면 혼자 밝기가 다르다)
- `Mengue/Particles/Additive`, `Alpha Blended`, `Additive (Soft)`: Built-in `Legacy Shaders/Particles/...` 와 같은 계산 (`_TintColor`, 소프트 파티클)
- 소프트 파티클이 깊이를 읽으려면 렌더러의 Depth Texture Mode 가 **After Opaques** 여야 한다 (기본값 After Transparents 로는 안 된다)
- 후처리 프로필 `Mengue_PostProcess` 에는 여섯 가지가 들어 있다
  - `MengueBloom`, `MengueVignette`, `MengueDepthOfField`, `MengueMotionBlur`: Post Processing Stack v2 와 **같은 식**으로 계산하는 전용 효과.
    값의 뜻도 PPv2 와 같다. URP 의 기본 효과로는 같은 화면이 나오지 않아서 따로 만들었다.
    같은 일을 하는 URP 기본 효과(Bloom, Vignette, Depth Of Field, Motion Blur)를 프로필에 함께 넣으면 두 번 걸린다
  - `Lens Distortion`, `Chromatic Aberration`: URP 기본 효과
  - `MengueBloom` 은 PPv2 처럼 화면 해상도에 따라 번지는 단계 수가 달라진다 (720p 1단계, 1080p 2단계, 4K 3단계)
  - `MengueDepthOfField`: 필드 카메라는 직교인데 PPv2 가 원근 카메라용 식으로 거리를 구해서 맵 전체가 항상 살짝 흐렸다.
    그 흐림이 2022년 화면의 일부라서 식을 그대로 옮겼다 (`MengueDepthOfField.hlsl`). "직교 카메라에 맞게" 고치면 화면이 선명해져서 원본과 달라진다
  - `MengueMotionBlur`: 카메라나 오브젝트가 한 프레임에 크게 움직일 때만 그 방향으로 번진다 (집↔동굴↔상점으로 넘어갈 때, 전투 카메라가 튀거나
    시야각이 한 번에 바뀔 때). 번지는 길이가 2화소보다 짧으면 아무것도 하지 않으므로 평소 걸어 다닐 때는 그대로다 (`MengueMotionBlur.hlsl`).
    카메라가 (다시) 켜진 뒤 첫 프레임은 건너뛴다. PPv2 가 그랬고, 이 덕분에 전투 카메라가 켜지는 순간 화면이 길게 번지지 않는다
- `MenguePostFeature` (렌더러의 Renderer Feature) 가 위 네 전용 효과를 그린다. 순서는 PPv2 와 같다:
  URP 후처리 전에 피사계 심도 → 모션 블러 → 번진 빛 만들기, URP 후처리(렌즈 왜곡·색수차) 뒤에 번진 빛을 더하고 비네트를 곱한다.
  셰이더는 `Hidden/Mengue/Post` (`MenguePost.shader`). 패스 순서를 바꾸면 `MenguePostFeature` 의 `Pass...` 번호도 바꿔야 한다
- 모션 블러는 URP 의 모션 벡터 그림을 읽는다. 움직이는 오브젝트가 번지려면 그 재질의 셰이더에 `MotionVectors` 패스가 있어야 한다
  (`Mengue/Standard` 에 있다). 파티클·UI 같은 반투명은 Built-in 때와 같이 그 뒤에 있는 불투명 화면의 움직임을 따라 번진다
- URP 에셋에서 바꾸면 화면이 달라지는 값: **Color Grading Mode = HDR** (LDR 이면 Bloom 을 더한 직후에 밝기를 잘라서 가장자리의 밝은 부분이 어두워진다),
  **HDR Precision = 64 Bits** (32 Bits 는 Gamma 색 공간에서 밝은 쪽 단계가 거칠다), HDR 켜짐, MSAA 2x
- 씬의 카메라에는 `UniversalAdditionalCameraData`(후처리 켜짐, MainGame 의 Main Camera 는 SMAA), `Post`/`PostVolume` 오브젝트에는 `Volume` 이 붙어 있다.
  예전 `PostProcessLayer` / `PostProcessVolume` 컴포넌트는 꺼진 채 남아 있다 (URP 에서는 아무 일도 하지 않는다. 옛 프로필 `Assets/Scenes/MainGame_Profiles` 도 참고용)
- 쓰지 않는 에셋 스토어 재질은 Unity 의 자동 변환 결과 그대로다 (밝기가 Built-in 과 다를 수 있다). 게임에 쓰게 되면 위 전용 셰이더로 바꾼다
- SRP Batcher 를 쓴다. 블록 재질은 GPU 인스턴싱 설정도 그대로 두었다

## Unity 작업 규칙
- `.meta` 파일을 직접 편집·삭제하지 않는다. 에셋을 옮기거나 지울 때는 `.meta`도 함께 처리한다 (GUID가 깨지면 씬 참조가 끊김)
- `.unity` / `.prefab` / `.asset` YAML을 손으로 고치지 않는다. 씬 연결은 `MengueSetup.ConnectScene`에 추가한다
- public 필드나 `[SerializeField]` 필드의 이름을 바꾸지 않는다 (인스펙터에 연결된 값이 사라짐). 꼭 필요하면 `[FormerlySerializedAs]` 사용
- 씬의 버튼이 이름으로 부르는 public 메서드의 이름·인자를 바꾸지 않는다:
  `StoreUI.SelectUpgradePanel(0~4)`, `StoreUI.BuySkills(2=뽑기, 3=회복약)`, `SkillUI.BuySkills(0=공격, 1=회복)`,
  `SkillUI.InputSkillButton/BackButton/EnemyStateButton/AttackButton/HealButton/RunAwayButton`,
  `PlayerBehave.ExitStoreButton/PassiveApply`, `RandomGacha.GachaExitButton`, `StateUI.OnClickSettingButton`, `SettingUI.OnClick...`
- `Library/`, `Temp/`, `Logs/`, `UserSettings/`는 건드리지 않는다
- 에디터에서 플레이하면 `Assets/Font/Sam3KRFont SDF 1.asset`(동적 폰트)이 저절로 바뀐다. 일부러 고친 게 아니면 커밋하지 않는다

## 코드 컨벤션
- 스크립트 인코딩은 UTF-8(BOM) + CRLF. 한글 문자열 리터럴이 있으므로 인코딩을 바꾸면 게임 내 텍스트가 깨진다
- private 필드: `_camelCase`
- 주석은 한국어, 구역 구분은 `#region`
- MonoBehaviour 하나당 파일 하나, 파일명 = 클래스명

## 아키텍처
- **한 판의 상태는 `GameManager.Run`(`RunData`) 하나다.** 돈, 체력, 강화 단계 5종, 스킬 수, 가진 아이템, 장착 칸 5개 등.
  저장 파일도 이 객체를 그대로 JSON으로 쓴다. 씬을 다시 부르면 새 `RunData`가 만들어진다 (이어하기는 `GameManager.PendingRun`)
- 공격력·최대 체력·방어력·돈가치와 아이템 효과 플래그(`GameManager.passive_...`)는 저장하지 않는다.
  `GameManager.Recalculate()`가 `RunData`(강화 단계 + 장착 아이템)에서 다시 계산한다.
  강화·장착을 바꾼 뒤에는 `PlayerBehave.PassiveApply()`를 부른다 (계산 + 화면 갱신)
- **수치와 공식은 `GameBalance` 한 곳에 있다.** 스크립트에 숫자를 직접 쓰지 않는다.
  플레이어·적의 처음 값과 성장 값은 `Assets/So` 에셋에 있고, 그 기본값은 `MengueSetup.ApplyDefaultBalance()`가 넣는다
- 위치는 격자 좌표다. 플레이어는 `PlayerBehave.TryStep(dx, dz)`로 한 칸씩 움직이고, 물리 충돌을 쓰지 않는다.
  상점·계단·설정 블록은 `GameManager.blockInfo`의 좌표로 찾고 `PlayerBehave.Interact()`(E 키)가 쓴다. 안내 글자는 `InteractPrompt`
- 특수 칸(게시판·상자·행운·이벤트·보스)도 같은 `blockInfo` 에 들어 있다 (`BlockInformation.is_Quest / is_Chest / is_Luck / is_Event / is_Boss`,
  `note` 는 안내 글자 뒤에 붙는 말 — 보스 칸의 남은 시간). 만들고 지우는 것은 `GameManager.SetSpecialBlock / RemoveSpecialBlock`,
  칸의 모습·다시 채우기·쓰는 일은 전부 `SpecialTiles` (`Setting.Tiles`. `Use(block)` 을 `Interact()` 가 부른다).
  칸은 바닥에 깔린 빛나는 판 + 픽셀 아이콘이고 종류마다 색이 다르다 (`SpecialTiles.ColorOf`. 미니맵도 같은 색을 쓴다)
- 이벤트 칸: `CaveEvents.Draw()` 가 이벤트 하나(글, 선택지, 고른 뒤의 결과)를 만들고 `ChoicePanel` 이 띄운다 (W/S·숫자·E·Esc).
  결과가 전투면 그 자리에 임시 적을 만들어 싸운다. 행운 칸의 룰렛과 선택 창이 떠 있는 동안 플레이어 상태는 `PlayerState.INEVENT` 다
  (이동·적·일시정지가 멈춘다. 적은 `IDLE` 일 때만 움직인다)
- 의뢰: `RunData.quests`(지금 걸린 3개) / `questsDone`. 진행은 일이 일어난 곳에서 `Quests.Report(종류)` 로 알린다
  (적·보스 처치, 완벽한 패링, 반격 → `SkillUI` / 코인 → `PlayerBehave` / 상자·행운 → `SpecialTiles` / 위험도 → `Setting`).
  보상은 집의 게시판에서 `Quests.ClaimAll` 이 주고 빈자리를 새로 채운다. 종류·목표·보상 표는 `GameBalance` 의 "의뢰" 구역.
  **의뢰 종류를 늘리면** `GameBalance` 의 의뢰 표(`_quests`)와 `Quests` 의 제목·보상 글, 알리는 곳, `balance_sim.py` 의 `QUEST_TABLE` 을 함께 고친다
- 위험도: `Setting.Danger` (점수는 `AddDanger`, 이벤트로 오르내릴 때는 `ChangeDanger`). 저장하지 않고 동굴을 드나들 때 0 이 된다.
  바뀌면 필드에 있는 적 모두에게 바로 적용된다 (`Enemy.SetDanger`. 체력·공격력·보상을 다시 정한다. 보스는 보상만 커진다)
- `Setting`: 집·동굴 블록 생성과 전환, 코인(동굴 칸마다 미리 만들어 두고 켜고 끈다. `TryPickCoin`, `HasCoin`),
  적 생성·배치(`SpawnEnemy`, `SpawnEnemyAt`, `ReplaceEnemy`, `CanEnemyEnter`, `FindEnemyTouching`, `CalmEnemies`), 위험도.
  `SetEnemy` 는 일반 적만 놓는다. 보스와 이벤트의 적은 `SpawnEnemyAt(..., temporary: true)` 로 만든 임시 적이고, 잡아도 다시 나오지 않는다
- 적은 스스로 움직인다 (`Enemy.Update`: 순찰 → 발견 → 추격 → 놓침). 간격·시야·추격 시간은 `GameBalance`의 "필드의 적" 구역.
  `Enemy._canEnemyMove` 가 false 면 멈춘다 (전투·상점·연출 중). 시야 표시는 `EnemySight`. 전투는 플레이어나 적이 움직여 서로 닿았을 때
  `PlayerBehave.BeginEncounter(enemy)` 로 시작하고, 그때 적이 플레이어를 알고 있었는지(`Enemy.IsAware`)가 선공을 정한다.
  칸에서 시작하는 전투는 `BeginEncounter(enemy, Encounter.Challenge / Ambush / Caught)` 로 선공을 직접 정한다.
  적 한 마리의 능력치는 생성될 때의 적 강화 단계와 지금의 위험도로 정해진다
- 전투 진행은 `SkillUI`의 코루틴 한 줄기다 (플레이어 행동 → 적 차례 → 다음 턴). 턴 여부는 `SkillUI`가 들고 있다.
  적의 차례에는 `ParryUI`(고리)가 입력을 받고 결과(Perfect/Good/Miss)에 따라 피해와 반격이 정해진다
- 전투 연출: 플레이어 공격은 칼 없이 제자리 점프 → 내려찍기(`BattleActor.JumpSlam`) + `BattleFx` 의 이펙트
  (기본·치명타·아이템 효과마다 다르다)
- **픽셀 이펙트 (`Fx`)**: 조잡한 옛날 게임의 느낌. 규칙 네 가지 — 굵은 픽셀(흐리게 늘리지 않는다), 서서히 사라지지 않는다,
  크기는 계단처럼 바뀐다, 움직이는 그림은 1초에 12장. 화소 하나의 굵기는 `Fx.Pixel`(0.075) 로 맞춘다. 재료는 세 가지다
  - 클립 `Fx.Play(Fx.Clip.X, 위치, 색, 배율, 각도, 바닥에 눕힘)`: `Resources/PixelFx` 의 띠(정사각형 칸이 가로로 늘어선 그림)를 한 번 튼다.
    띠는 밝기 3단계의 단색이고 색은 부를 때 입힌다. 원본은 pixelfx.io 10종 + 00gamedevs.com 4종 (둘 다 MIT. `NOTICE.txt`)
  - 아이콘 `Fx.Icon(PixelArt.X, 위치, 배율)`: 무슨 일인지 알려 주는 작은 그림이 톡 튀어나온다. 어느 카메라에서든 화면에서 같은 크기다
  - 조각 `Fx.Chips / Floaters / Bolt / Ring / Stars / Pluses / Dust`: 네모난 픽셀 몇 개, 픽셀 고리·별·십자
  - `BattleFx` 의 이펙트 하나는 **클립 한 장 + 아이콘 + 조각 몇 개**로만 만든다 (고리·불똥·번쩍임을 겹겹이 쌓지 않는다).
    클립은 몸에 가려지지 않게 카메라 쪽으로 당겨 놓고(`Front`), 아이콘은 적의 것은 화면 오른쪽·내 것은 왼쪽에 둔다(`Beside`. 머리 위는 숫자 자리)
  - 클립을 늘리려면: 띠를 만들어 `Resources/PixelFx` 에 넣고(`Tools/pixelfx_build.py`) → `Fx.Clip` 과 `Fx.ClipFiles` 에 같은 순서로 추가 → `NOTICE.txt` 에 출처.
    그 폴더의 그림은 `PixelFxImport` 가 설정을 맞춘다 (Point, 압축 없음, 밉맵 없음, 크기 그대로. 이 중 하나라도 어긋나면 프레임이 뭉개지거나 밀린다)
  - `Fx.Shape` 의 Dot·Ring·Star·Slash·Plus 도 굵은 픽셀이다 (패링의 고리와 가운데 빛 `ParryUI` 가 이 그림을 쓴다. Dot 은 한 칸 걸러 칠한 원).
    Square·Frame 은 바닥 칸의 빛이라 부드러운 그대로다
- `BattleCamera`: 각도는 `Shot`(Wide 어깨 너머 / High 위 / Side 옆 / EnemyFocus / PlayerFocus / Clash 적의 차례) 으로 고른다 (`Cut`, `Blend`).
  전투 화면은 위(적의 체력)와 아래(대사·스킬 창)가 UI 로 덮여서, 바라보는 곳이 화면 한가운데가 아니라 **남은 부분(무대)의 가운데**에 오도록
  카메라를 돌린다 (`StageCenterX/Y`). 둘을 함께 보는 각도는 정해 둔 자리에서 `WideDistance` 배만큼 물러나 있다 (캐릭터가 작게, 맵이 넓게).
  한쪽을 가까이 보는 각도는 물러나면 상대가 카메라 앞을 가리므로 따로 잡는다. 각도를 새로 만들거나 UI 배치를 바꾸면 캡처로 구도를 확인한다.
  서 있는 판의 앞면에는 필드의 빛이 닿지 않아서 카메라에 전투용 빛(`BattleLight`)이 붙어 있다
- `Time.timeScale` 은 `BattleSpeed.Refresh()` 만 바꾼다 (일시정지 0 → 타격 멈춤 → 전투 속도. 패링 고리가 도는 동안은 전투 속도를 적용하지 않는다)
- `FloatingText` 는 어느 카메라에서 보든 화면에서 같은 크기로 나온다 (`ViewScale`). 크기 값은 "화면 높이의 몇 %"에 가깝다
- 게임 오브젝트에 `TextMeshPro` 를 붙이면 그 오브젝트의 `Transform` 이 `RectTransform` 으로 **바뀐다**.
  붙이기 전에 잡아 둔 `transform` 은 파괴된 것이 되므로, 붙인 뒤에 `text.transform` 을 잡는다
- `RandomGacha`: 아직 없는 아이템 중에서 가중치로 뽑는다(중복 없음). 빈 장착 칸이 있으면 바로 장착, 없으면 보관함으로
- `InventoryUI`: 씬의 `HomeCanvas/HomeImage` 위에 코드로 칸을 만들어 쓴다 (씬에는 칸이 없다)
- 싱글턴: `GameManager.instance`, `PlayerBehave.instance`, `SoundClips.instance`
- **문자열 코루틴에 의존하는 곳**: `"WriteText"`(SkillUI), `"ShowStoreBehave"`(StoreUI), `"SpawnCoin"`(Setting).
  `StopCoroutine("이름")`으로 멈추는 것이 로직의 일부이므로 메서드 이름을 바꾸지 않는다
- 배경음은 `SoundClips.PlayFieldBgm()` / `PlayStoreBgm()` / `PlayBattleBgm()` / `PlayBossBattleBgm()`으로만 바꾼다
- 대기는 `Waits.Seconds(x)` (WaitForSeconds 캐시). "한 프레임에 한 칸"씩 진행하는 연출은 `Pace`로 60프레임 속도에 고정돼 있다
- DOTween 트윈에는 `SetLink(gameObject)`를 붙인다 (오브젝트가 사라지면 트윈도 정리되게)
- 전투 화면의 배경 하늘은 `BattleCamera.battleSkybox`(`Assets/Mat/SkyBox`)를 그 카메라에만 씌운 것이다. 보스전은 더 붉고 밝다

## 편의 기능 (`Assets/Script/System/`)
씬 파일에는 아무것도 없다. 전부 실행 중에 코드로 만들어진다.

- `GameSystem`: 게임을 켤 때 자동 생성되는 공용 오브젝트 `__GameSystem` (DontDestroyOnLoad). 일시정지 메뉴, 이어하기, 종료 시 저장.
  일시정지 메뉴 밖에서는 UI 선택을 매 프레임 풀어서 Space·Enter가 방금 누른 버튼을 다시 누르지 않게 한다
- `GamePrefs`: PlayerPrefs 래퍼 (접두어 `Mengue.`). `PlayerPrefs`를 직접 쓰지 말고 여기에 키를 추가해서 쓴다
- `GameInput`: Esc 한 번이 한 프레임에 두 가지 일을 하지 않게 한다.
  우선순위: 설정 닫기·인벤토리 닫기·상점 나가기 → 연출 건너뛰기(`Update`) → 일시정지(`LateUpdate`)
- `PauseMenu`: 열려 있는 동안 `Time.timeScale = 0`, `AudioListener.pause = true`. 상점·설정 창에서는 열리지 않는다.
  키 입력을 읽는 `Update`를 새로 만들면 맨 위에 `if (PauseMenu.IsOpen) return;`을 넣는다
- `BattleSpeed`: 전투 속도 x1 / x1.5 / x2 (일시정지 메뉴에서 바꾸고 저장된다). 전투 중에만 `Time.timeScale`에 적용된다
- `DisplaySettings`: 전체화면·해상도(16:9)·수직동기화. 저장된 값이 있을 때만 적용한다
- 연출 건너뛰기(Esc): `StartMengueTitle.SkipTitle()`, `GameClient.SkipIntro()`, `PlayerBehave.SkipBattleIntro()` + `BattleEffect.Skip()`
- 대사 즉시 완성(클릭): `SkillUI.CompleteTyping()`, `StoreUI.CompleteTyping()`
- 버튼 반응: `UiJuice` (마우스를 올리면 커지고 소리, 누르면 눌림). 씬이 열릴 때 모든 `Button` 에 붙는다 (`UiJuice.AttachAll`).
  코드로 버튼을 만들면 `UiJuice.Attach(button)` 을 부른다
- 볼륨(`SettingUI`): 8칸, 한 칸에 5dB. 0칸이면 완전히 끈다(-80dB). 칸 표시 값을 저장하고 시작할 때 믹서에 다시 적용한다
- 상점 미리 보기: 버튼에 마우스를 올리면 사기 전의 효과가 말풍선에 나온다 (`StoreUI.UpgradeHint/SkillHint`). Shift+클릭은 스킬 가득 채우기
- 왼쪽 위의 작은 상태 표시(`PlayerHud`): 돈, 체력 막대, 능력치, 장착한 아이템, 있는 곳·위험도·플레이 시간. 늘 보이고, 값은 매 프레임 `GameManager.Run` 에서 읽는다
- 자세한 상태창(`StateUI`, 씬의 `StateBackGround`): 접힌 채로 시작하고 Tab 으로 여닫는다. 장착 칸에 마우스를 올리면 아이템 설명.
  `StateUI.ShowInfo(text)`는 오른쪽 위 안내 문구
- 체력 막대는 `HpBar` (깎이면 흰 조각이 남았다 줄고 흔들린다, 차면 부푼다, 30% 아래면 깜빡인다). 값만 `Set(value, max)` 로 알려 주면 된다.
  전투 중 적의 체력은 화면 위 가운데의 `EnemyHpBox` (전투 화면이 열릴 때 띄우고, 전투가 끝나면 스스로 내려간다)
- 미니맵(`Minimap`, 오른쪽 위): 한 칸이 한 화소인 그림을 0.1초마다 다시 그린다. 나(흰 점), 계단·특수 칸(칸의 색), 적(빨강. 나를 본 적은 깜빡인다), 코인.
  걸어 다닐 때만 보인다. 그 아래가 오른쪽 위 안내 문구(`StateUI.ShowInfo`) 자리다 — 미니맵 크기를 바꾸면 `Minimap.Bottom` 을 따라 함께 내려간다
- 의뢰 표시(`QuestTracker`, `PlayerHud` 아래): 지금 걸린 의뢰와 진행. 전투·상점·설정에서는 숨는다
- 이 셋과 `ChoicePanel` 은 `StateUI.Awake` 가 만든다. 캔버스가 화면 카메라 방식이라 위치는 **앵커로** 잡는다
  (`Awake` 때는 캔버스 크기가 아직 정해지지 않아서, 캔버스 높이로 계산한 좌표는 어긋난다)
- 코드로 UI 를 만들 때는 `UiKit` (상자, 글자, 배치), 작은 픽셀 아이콘은 `PixelArt.Make` (글자로 그린 그림 → 스프라이트)
- 이동 키: 여러 방향키를 함께 누르면 가장 나중에 누른 쪽으로 간다. 그쪽이 벽이면 함께 누른 다른 쪽으로 간다.
  짧게 눌렀다 뗀 키도 0.16초 동안 기억해 한 칸 간다 (`PlayerBehave.TrackMoveKeys / PickMoveKeys`)
- 자동 저장·이어하기: `SaveGame` (`RunData` → JSON → `GamePrefs`)
  - 저장: 집·동굴에 도착했을 때, 상점에서 나올 때, 아이템을 뽑았을 때, 인벤토리를 닫을 때, 전투가 끝났을 때, 게임을 끌 때. 전투 중에는 저장하지 않는다
  - 삭제: 죽었을 때, 클리어했을 때 (`SaveGame.Suspended`가 true인 동안에는 다시 저장하지 않는다)
  - 맵 위의 위치는 저장하지 않는다. 이어하면 집에서 시작한다
  - 저장 키는 `Mengue.save.remake`. 원본 보존 브랜치와 PlayerPrefs 위치(회사·제품 이름)가 같아서, 서로의 저장을 덮어쓰지 않게 키를 따로 쓴다.
    화면·볼륨 설정 키는 두 브랜치가 함께 쓴다
  - **진행에 영향을 주는 값을 새로 만들면** `RunData`에 필드를 추가하고(`IsValid`도 확인) `SaveGame.Version`을 올린다
  - 지금 버전은 3 (의뢰 추가). 2 로 저장된 진행은 의뢰만 비운 채 이어받고, 시작할 때 `Quests.Fill` 이 채운다

## 에디터 메뉴 "Mengue" (`Assets/Script/Editor/MengueSetup.cs`)
- `MainGame 씬 연결 맞추기`: 스크립트 사이의 참조, 프리팹, 전투 배경 재질 등을 씬에 연결하고 저장한다 (여러 번 실행해도 같다)
- `밸런스 수치를 기본값으로`: `Assets/So`의 세 에셋을 코드에 적힌 기본값으로 되돌린다
- `저장된 진행 상황 지우기`
- `UI 글씨 한 단계 작게 / 크게 (MainGame)`: MainGame 씬의 모든 UI 글씨 크기에 x0.86 (또는 그 반대)을 곱하고 저장한다.
  **누를 때마다 한 단계씩 더 바뀐다** (여러 번 실행해도 같은 메뉴가 아니다). 전투 시작의 VS 글자는 빼고 바꾼다
- 배치 모드에서는 `-executeMethod MengueSetup.RunAll` (위의 "씬 연결"과 "밸런스 기본값" 두 가지를 함께 실행)
- "씬 연결"은 추가 효과음(`SoundClips._extraSound`)과, 코드로 만든 재질이 빌드에서도 나오게 하는 셰이더 목록
  (`ProjectSettings/GraphicsSettings.asset` 의 Always Included Shaders 에 `Mengue/Particles/...`)도 맞춘다

## 밸런스
공식은 `GameBalance.cs`, 처음 값·성장 값은 `MengueSetup.ApplyDefaultBalance()`가 원본이다. 아래는 요약.

| 항목 | 값 |
|---|---|
| 시작 | 돈 $30, 공격력 3, 체력 20, 방어력 3, 공격 스킬 10개, 회복 스킬 3개 |
| 강화 (1단계마다) | 공격력 +2, 체력 +10, 방어력 +1, 돈가치 +1 |
| 강화 값 | 공격·체력·방어 $10, 적 $15 에서 시작해 단계마다 x1.24 / 돈가치 $20 에서 x1.5 (최대 30단계) |
| 일반 적 (Lv.L) | 체력 10+6.5L, 공격력 5+2.4L, 방어력 0.75L, 보상 $10 x 1.22^L |
| 보스 (Lv.L) | 체력 26+9.5L, 공격력 7+2.8L, 방어력 2+0.75L, 보상 $80 x 1.22^L, 체력 1/3 아래에서 15% 회복(2번까지) |
| 패링 | 고리 0.8~1.35초(보스 x1.15 빠름). 닿기 0.09초 전부터 = 완벽(피해 0 + 반격 기회), 0.24초 전부터 = 막기(피해 50%), 그 밖 = 실패 |
| 반격 | 완벽한 패링 뒤 0.6초, 앞뒤 0.13초 안에 누르면 내 기본 공격 피해의 60% (스킬을 쓰지 않는다) |
| 필드의 적 | 일반 적 6마리에서 시작 (적 강화 11단계마다 +1). 보스는 보스 칸에서만 나온다. 순찰 0.6초/칸(보스 0.85), 추격 0.17초/칸(보스 0.26), 시야 3칸·양옆 1칸(보스 4칸), 발견 뒤 0.5초 움찔, 놓친 뒤 3초 더 쫓음 |
| 피해 | 내 공격 = 공격력 − 적 방어력 (최소 공격력의 15%) / 적 공격 = 공격력 x 0.8~1.3 (보스 ~1.5) − 내 방어력 (최소 10%, 보스 15%) |
| 스킬 | 가질 수 있는 수 14개(가방 24개). 회복 스킬 = 최대 체력의 40%, 상점 회복약 = 50% |
| 값 (적 보상 기준) | 공격 스킬 6%, 회복 스킬 12%, 회복약 80% |
| 코인 | 6초마다 1개(골드러쉬 2.4초), 값 = 돈가치 x 적 보상의 8% |
| 뽑기 | $60 에서 시작해 뽑을 때마다 x1.48 (20종, 중복 없음) |
| 도망 | 가진 돈의 1/3 (신속함 1/12) |
| 위험도 | 일반 적 +1, 보스 +2 (최대 5). 1마다 일반 적의 체력·공격력 +10%, 적·상자·이벤트의 돈 +15%. 보스는 강해지지 않는다. 집에 가면 0 |
| 보스 칸 | 위험도 2부터, 6초 뒤 나타나 60초 동안 있다. 사라지거나 잡은 뒤 45초가 지나면 다시 |
| 특수 칸 | 상자 4 · 행운 2 · 이벤트 2. 빈자리는 50초마다 하나씩 다시 생긴다 (플레이어에게서 6칸 이상 떨어진 곳) |
| 상자 | 돈 55% (적 보상 x1.1) / 큰돈 10% (x3) / 공격 스킬 3개 20% / 회복 스킬 1개 15%. 스킬이 가득이면 돈 |
| 행운 | 대박 12% (x4) / 돈 30% (x1.5) / 체력 가득 20% / 꽝 18% / 가진 돈 −12% 12% / 체력 −25% 8% |
| 의뢰 | 3개. 적 4~6 / 보스 1 / 상자 2~3 / 완벽한 패링 4~6 / 코인 10~16 / 반격 3~4 / 위험도 4~5 / 행운 2. 돈은 적 보상의 1.2~4배, 그 밖에는 공격 스킬 3~4개나 회복 스킬 2개 |

수치를 바꾸면 `Tools/balance_sim.py`의 `class B`도 같이 맞추고 돌려 본다
(`python Tools/balance_sim.py` → 클리어까지의 시간·전투 수. `SPEED=2`, `ITEMS=0`, `BOSS=0` 같은 인자로 플레이 성향을 바꾼다.
패링 실력은 `PERFECT=0.3 GUARD=0.4 COUNTER=0.7`(완벽·막기·반격 성공률), 쫓기다 잡히는 비율은 `CAUGHT=0.3`,
특수 칸을 쓰는 비율은 `TILES=0.7`, 의뢰를 하지 않으면 `QUESTS=0`. `class B` 의 값도 `DANGER_STAT=0.12` 처럼 바꿔 볼 수 있다).
적이 패링을 전제로 약 20% 강해졌다. 확정 당시 결과: 보통 실력(완벽 30%, 막기 40%) 기준 약 32분(전투 속도 x2에서 약 25분),
전투 31회 + 보스 3회, 특수 칸 14개, 의뢰 9개. 패링을 전혀 하지 않으면 약 38분, 잘하면(완벽 60%) 약 29분,
특수 칸과 의뢰를 쓰지 않으면 약 38분. 시뮬레이터의 플레이어는 조심스러워서(질 것 같으면 도망) 죽지 않는다.

## 알려진 한계
- 이어하기는 집에서 시작한다 (동굴 안의 위치, 적, 코인, 특수 칸, 위험도는 저장하지 않는다. 의뢰는 저장한다)
- 상자에서는 돈과 스킬만 나온다. 아이템은 뽑기 연출(`RandomGacha`)에 묶여 있어서 넣지 않았다
- `EnemyDataSO.enemyMoveDeley` 는 적이 걸음 수에 맞춰 움직이던 때의 값으로, 지금은 쓰이지 않는다 (간격은 `GameBalance.EnemyPatrolInterval`)
- 씬의 `Setting.enemycount / bosscount` 도 쓰이지 않는다 (적의 수는 `GameBalance.CaveEnemyCount`, 보스는 보스 칸에서만 나온다)
- 예전 전투의 칼(`MoonSword`)과 그 연출은 쓰지 않는다. 오브젝트와 재질은 씬에 남아 있고, 시작할 때 `PlayerBehave` 가 끈다
- 플레이어가 나타날 때의 번쩍임(`ActiveEffect`)은 재질 에셋의 색을 직접 바꾼다. 꺼질 때 끝난 값으로 되돌리지만,
  에디터가 강제로 종료되면 `Assets/Mat/Player2.mat`이 밝은 채로 남을 수 있다 (git으로 되돌리면 된다)
- `Store/Store.cs`, `Enemy/BlockInformation.cs`의 일부 필드는 2022년 코드의 흔적으로, 지금은 쓰이지 않는다
- Built-in 판(커밋 `3697bb9`)과 남아 있는 화면 차이 (같은 장면을 1280x720 으로 찍어 비교했을 때 화소 값 평균 약 1/255)
  - 색수차(Chromatic Aberration): URP 기본 효과는 3번, PPv2 는 더 여러 번 찍어서 화면 구석의 색 번짐이 조금 다르다
  - SMAA: PPv2 는 모든 후처리 뒤에, URP 는 렌즈 왜곡 앞에 건다. 멈춘 화면은 같고, 모션 블러가 걸린 프레임에서 URP 쪽이 조금 더 부드럽다

## 작업 방식
- 요청한 범위만 수정한다. 관련 없는 리팩터링·이름 변경 금지
- 큰 변경은 문제점과 방향을 먼저 제안하고 허락을 받은 뒤에 한다
- 응답은 한국어로
