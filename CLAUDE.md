# MENGUE (리메이크 브랜치 `remake/home-cave`)

Unity로 만든 그리드 기반 3D 턴제 게임. 씬 흐름: Start → MainGame → END
(씬 전환은 `SceneManager.LoadScene("씬이름")` 문자열 방식이므로 씬 이름을 바꾸지 말 것)

2022년 9월의 main(집 ↔ 동굴 구조, 상점 주인, 인벤토리 버튼)을 뼈대로, 2022년 8월 완성본의 전투·상점·뽑기 연출을 옮기고
로직·밸런스·편의 기능을 새로 짠 브랜치다. **완성본과 똑같이 동작해야 한다는 제약은 이 브랜치에 없다.**
(그 제약이 있는 것은 `optimize/complete-2022` 브랜치다)

## 게임 흐름
- 집(11x11): 상점 블록(위 가운데), 설정 블록(왼쪽 위), 계단(아래 가운데). 적과 코인이 없다
- 동굴(25x25): 적·보스가 돌아다니고 코인이 생긴다. 계단을 밟으면 집으로
- 적의 시야(바닥에 보이는 범위)에 들어가면 전투. 이기면 돈, 도망치면 가진 돈의 1/3을 잃는다
- 죽으면 모든 것을 잃고 처음부터. 100만 원을 모으면 END

## 기술 스택
- Unity 6000.7.1f1 (6.7 LTS). 다른 버전으로 열지 말 것
- Built-in Render Pipeline. URP/HDRP 아님 → URP 전용 셰이더·API 사용 금지
- 입력: 레거시 Input Manager (`Input.GetAxisRaw`, `Input.GetKeyDown`). 새 Input System 아님
- 후처리: Post Processing Stack v2 (`PostProcessVolume` / `PostProcessLayer`)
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
  - `Data/` — `GameBalance`(공식·상수), `RunData`(한 판의 상태), `ItemInfo`(아이템 번호), `EnemyDataSO`
  - `Player/`, `Enemy/`, `UI/`, `Sound/` — 게임 본체. `GameManager`, `Setting`, `RandomGacha`는 `Script/` 바로 아래
  - `System/` — 편의 기능 (일시정지, 화면 옵션, 전투 속도, 저장·이어하기)
  - `Util/` — `Waits`, `Pace`, `Josa`(을/를 붙이기)
  - `Editor/` — `MengueSetup` (에디터 메뉴 "Mengue")
- `Assets/So/` — 플레이어·적의 처음 값과 성장 값 (ScriptableObject)
- `Assets/Scenes/` — Start, MainGame, END
- `Assets/Prefab/`, `Assets/Mat/`, `Assets/Font/`, `Assets/Sound/`, `Assets/Image/` — 직접 만든 에셋
- `Tools/balance_sim.py` — 밸런스 시뮬레이터 (Unity와 무관한 파이썬 스크립트)
- 수정 금지(에셋 스토어 원본): `48 Particle Effect Pack`, `DavePixel`, `DinV`, `Hovl Studio`, `SimpleFX`,
  `Travis Game Assets`, `TextMesh Pro`, `Plugins/Demigiant`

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
  상점·계단·설정 블록은 `GameManager.blockInfo`의 좌표로, 적과의 만남은 `Setting.FindEnemySeeing(x, z)`(적의 시야 범위)로 판정한다
- `Setting`: 집·동굴 블록 생성과 전환, 코인(동굴 칸마다 미리 만들어 두고 켜고 끈다. `TryPickCoin`), 적 생성·이동(`SpawnEnemy`, `StepEnemies`, `ReplaceEnemy`)
- 적은 플레이어가 `MoveInterval` 걸음 걸을 때마다 한 칸 움직인다. 적 한 마리의 능력치는 생성될 때의 적 강화 단계로 정해진다
- 전투 진행은 `SkillUI`의 코루틴 한 줄기다 (플레이어 행동 → 적 차례 → 다음 턴). 턴 여부는 `SkillUI`가 들고 있다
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
- 볼륨(`SettingUI`): 8칸, 한 칸에 5dB. 0칸이면 완전히 끈다(-80dB). 칸 표시 값을 저장하고 시작할 때 믹서에 다시 적용한다
- 상점 미리 보기: 버튼에 마우스를 올리면 사기 전의 효과가 말풍선에 나온다 (`StoreUI.UpgradeHint/SkillHint`). Shift+클릭은 스킬 가득 채우기
- 상태창: Tab으로 접고 편다(저장됨). 장착 칸에 마우스를 올리면 아이템 설명. `StateUI.ShowInfo(text)`는 오른쪽 위 안내 문구
- 자동 저장·이어하기: `SaveGame` (`RunData` → JSON → `GamePrefs`)
  - 저장: 집·동굴에 도착했을 때, 상점에서 나올 때, 아이템을 뽑았을 때, 인벤토리를 닫을 때, 전투가 끝났을 때, 게임을 끌 때. 전투 중에는 저장하지 않는다
  - 삭제: 죽었을 때, 클리어했을 때 (`SaveGame.Suspended`가 true인 동안에는 다시 저장하지 않는다)
  - 맵 위의 위치는 저장하지 않는다. 이어하면 집에서 시작한다
  - 저장 키는 `Mengue.save.remake`. 원본 보존 브랜치와 PlayerPrefs 위치(회사·제품 이름)가 같아서, 서로의 저장을 덮어쓰지 않게 키를 따로 쓴다.
    화면·볼륨 설정 키는 두 브랜치가 함께 쓴다
  - **진행에 영향을 주는 값을 새로 만들면** `RunData`에 필드를 추가하고(`IsValid`도 확인) `SaveGame.Version`을 올린다

## 에디터 메뉴 "Mengue" (`Assets/Script/Editor/MengueSetup.cs`)
- `MainGame 씬 연결 맞추기`: 스크립트 사이의 참조, 프리팹, 전투 배경 재질 등을 씬에 연결하고 저장한다 (여러 번 실행해도 같다)
- `밸런스 수치를 기본값으로`: `Assets/So`의 세 에셋을 코드에 적힌 기본값으로 되돌린다
- `저장된 진행 상황 지우기`
- 배치 모드에서는 `-executeMethod MengueSetup.RunAll` (위 두 가지를 함께 실행)

## 밸런스
공식은 `GameBalance.cs`, 처음 값·성장 값은 `MengueSetup.ApplyDefaultBalance()`가 원본이다. 아래는 요약.

| 항목 | 값 |
|---|---|
| 시작 | 돈 $30, 공격력 3, 체력 20, 방어력 3, 공격 스킬 10개, 회복 스킬 3개 |
| 강화 (1단계마다) | 공격력 +2, 체력 +10, 방어력 +1, 돈가치 +1 |
| 강화 값 | 공격·체력·방어 $10, 적 $15 에서 시작해 단계마다 x1.24 / 돈가치 $20 에서 x1.5 (최대 30단계) |
| 일반 적 (Lv.L) | 체력 8+5L, 공격력 4+2L, 방어력 0.75L, 보상 $10 x 1.22^L |
| 보스 (Lv.L) | 체력 20+7.5L, 공격력 6+2.3L, 방어력 2+0.75L, 보상 $80 x 1.22^L, 체력 1/3 아래에서 15% 회복(2번까지) |
| 피해 | 내 공격 = 공격력 − 적 방어력 (최소 공격력의 15%) / 적 공격 = 공격력 x 0.8~1.3 (보스 ~1.5) − 내 방어력 (최소 10%, 보스 15%) |
| 스킬 | 가질 수 있는 수 14개(가방 24개). 회복 스킬 = 최대 체력의 40%, 상점 회복약 = 50% |
| 값 (적 보상 기준) | 공격 스킬 6%, 회복 스킬 12%, 회복약 80% |
| 코인 | 6초마다 1개(골드러쉬 2.4초), 값 = 돈가치 x 적 보상의 8% |
| 뽑기 | $60 에서 시작해 뽑을 때마다 x1.48 (20종, 중복 없음) |
| 도망 | 가진 돈의 1/3 (신속함 1/12) |

수치를 바꾸면 `Tools/balance_sim.py`의 `class B`도 같이 맞추고 돌려 본다
(`python Tools/balance_sim.py` → 클리어까지의 시간·전투 수. `SPEED=2`, `ITEMS=0`, `BOSS=0` 같은 인자로 플레이 성향을 바꾼다).
확정 당시 결과: 아이템·보스를 활용하는 플레이어 기준 약 38분(전투 속도 x2에서 약 29분), 전투 38회 + 보스 6회.

## 알려진 한계
- 이어하기는 집에서 시작한다 (동굴 안의 위치, 적, 코인은 저장하지 않는다)
- 플레이어가 나타날 때의 번쩍임(`ActiveEffect`)은 재질 에셋의 색을 직접 바꾼다. 꺼질 때 끝난 값으로 되돌리지만,
  에디터가 강제로 종료되면 `Assets/Mat/Player2.mat`이 밝은 채로 남을 수 있다 (git으로 되돌리면 된다)
- `Store/Store.cs`, `Enemy/BlockInformation.cs`의 일부 필드는 2022년 코드의 흔적으로, 지금은 쓰이지 않는다

## 작업 방식
- 요청한 범위만 수정한다. 관련 없는 리팩터링·이름 변경 금지
- 큰 변경은 문제점과 방향을 먼저 제안하고 허락을 받은 뒤에 한다
- 응답은 한국어로
