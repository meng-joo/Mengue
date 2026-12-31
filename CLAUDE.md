# MENGUE

Unity로 만든 그리드 기반 3D 턴제 게임 (2022년 작). 씬 흐름: Start → MainGame → END
(씬 전환은 `SceneManager.LoadScene("씬이름")` 문자열 방식이므로 씬 이름을 바꾸지 말 것)

## 가장 중요한 규칙
- **연출과 로직은 2022년 완성본과 같아야 한다.** 대기 시간, 진행 순서, `Random.Range` 호출 횟수·순서를 바꾸지 않는다.
  최적화·정리는 "결과가 같은 범위"에서만 한다.
- 원본의 버그도 "동작"의 일부다. 아래 "알려진 문제"는 허락 없이 고치지 않는다.
- 편의 기능은 **키를 누르지 않고 저장이 없으면 원본과 완전히 같게** 동작해야 한다.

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

컴파일만으로는 "연출이 같은지"를 알 수 없다. 타이밍·순서를 건드렸다면 무엇이 달라질 수 있는지 설명하고
사용자가 직접 플레이로 확인하도록 안내한다.

## 폴더
- `Assets/Script/` — 직접 작성한 코드 (폴더명이 단수형 `Script`임에 주의)
  - `Player/`, `Enemy/`, `UI/`, `Sound/`, `Data/`, `Store/` — 게임 본체
  - `System/` — 편의 기능 (일시정지, 화면 옵션, 저장·이어하기)
  - `Util/` — `Waits`, `Pace`
- `Assets/Scenes/` — Start, MainGame, END
- `Assets/Prefab/`, `Assets/Mat/`, `Assets/Font/`, `Assets/Sound/`, `Assets/Image/` — 직접 만든 에셋
- 수정 금지(에셋 스토어 원본): `48 Particle Effect Pack`, `DavePixel`, `DinV`, `Hovl Studio`,
  `Travis Game Assets`, `SkySeries Freebie`, `Plugins/Demigiant`

## Unity 작업 규칙
- `.meta` 파일을 직접 편집·삭제하지 않는다. 에셋을 옮기거나 지울 때는 `.meta`도 함께 처리한다 (GUID가 깨지면 씬 참조가 끊김)
- `.unity` / `.prefab` / `.asset` YAML을 손으로 고치지 않는다. 씬 변경이 필요하면 무엇을 바꿔야 하는지 설명하고 사용자가 에디터에서 하도록 한다
- public 필드나 `[SerializeField]` 필드의 이름을 바꾸지 않는다 (인스펙터에 연결된 값이 사라짐). 꼭 필요하면 `[FormerlySerializedAs]` 사용
- 씬의 버튼이 이름으로 부르는 public 메서드(`OnClick...`, `BuySkills`, `SelectUpgradePanel` 등)의 이름·인자를 바꾸지 않는다
- `Library/`, `Temp/`, `Logs/`, `UserSettings/`는 건드리지 않는다

## 코드 컨벤션
- 스크립트 인코딩은 UTF-8(BOM) + CRLF. 한글 문자열 리터럴이 있으므로 인코딩을 바꾸면 게임 내 텍스트가 깨진다
- private 필드: `_camelCase`
- 주석은 한국어, 구역 구분은 `#region`
- MonoBehaviour 하나당 파일 하나, 파일명 = 클래스명

## 아키텍처
- `Moving` (abstract): 플레이어·적·보스의 공통 부모이면서, **게임 전체가 공유하는 static 값**(돈, 능력치, 적·보스 수치,
  패시브 플래그, `_playerState`, `_isPlayerTurn`)을 들고 있다. 처음 값은 `Moving.ResetStatics()` 한 곳에서만 관리한다.
  씬을 다시 불러와도 static은 남는다 (원본 동작).
- 싱글턴: `PlayerBehave.instance`, `SoundClips.instance`.
  MainGame을 불러온 뒤 맵을 까는 약 5초 동안은 Player가 꺼져 있어 `PlayerBehave.instance`가 null이다.
- `BackGround`: 맵 블록 생성, 코인(풀링: `PlaceCoin` / `ReleaseCoin`), 적·보스 생성
- `SkillUI`(전투 UI·턴 진행), `StoreUI`(상점), `RandomGacha`(패시브 뽑기), `StateUI`(상태창), `SettingUI`(도움말·볼륨),
  `BattleEffect`(VS 연출), `BattleCamera`, `CameraMoving`
- **문자열 코루틴에 의존하는 곳**: `"WriteText"`(SkillUI), `"ShowStoreBehave"`(StoreUI), `"SpawnCoin"`(BackGround).
  `StopCoroutine("이름")`으로 멈추는 동작이 로직의 일부이므로 메서드 이름을 바꾸거나 직접 호출 방식으로 바꾸지 않는다
- 배경음은 `SoundClips.PlayFieldBgm()` / `PlayStoreBgm()` / `PlayBattleBgm()` / `PlayBossBattleBgm()`으로만 바꾼다
  (배경음 코루틴은 항상 하나만 돈다)
- 대기는 `Waits.Seconds(x)` (WaitForSeconds 캐시). 원본이 "한 프레임에 한 칸"씩 진행하던 연출은 `Pace`로
  60프레임 때의 속도에 고정돼 있다 (주사율이 달라도 같은 속도)
- DOTween 트윈에는 `SetLink(gameObject)`를 붙인다 (오브젝트가 사라지면 트윈도 정리되게)
- 블록 재질(`GroundBlock`, `StoreBlock`, `Wall`)은 GPU 인스턴싱을 쓴다. 블록마다 재질을 복제하는 코드를 넣지 말 것

## 편의 기능 (`Assets/Script/System/`)
씬 파일에는 아무것도 없다. 전부 실행 중에 코드로 만들어진다.

- `GameSystem`: 게임을 켤 때 자동 생성되는 공용 오브젝트 `__GameSystem` (DontDestroyOnLoad). 일시정지 메뉴, 이어하기, 종료 시 저장
- `GamePrefs`: PlayerPrefs 래퍼 (접두어 `Mengue.`). `PlayerPrefs`를 직접 쓰지 말고 여기에 키를 추가해서 쓴다
- `GameInput`: Esc 한 번이 한 프레임에 두 가지 일을 하지 않게 한다.
  우선순위: 설정 닫기·상점 나가기(원본) → 연출 건너뛰기(`Update`) → 일시정지(`LateUpdate`)
- `PauseMenu`: 열려 있는 동안 `Time.timeScale = 0`, `AudioListener.pause = true`. 상점·설정 창에서는 열리지 않는다.
  키 입력을 읽는 `Update`를 새로 만들면 맨 위에 `if (PauseMenu.IsOpen) return;`을 넣는다
- `DisplaySettings`: 전체화면·해상도(16:9)·수직동기화. 저장된 값이 있을 때만 적용한다
- 연출 건너뛰기(Esc): `StartMengueTitle.SkipTitle()`, `GameClient.SkipIntro()`, `PlayerBehave.SkipBattleIntro()` + `BattleEffect.Skip()`.
  건너뛴 뒤의 상태는 "끝까지 봤을 때"와 같아야 한다. 연출을 고치면 건너뛰기 쪽도 같이 맞춘다
- 대사 즉시 완성(클릭): `SkillUI.CompleteTyping()`, `StoreUI.CompleteTyping()`
- 볼륨 저장: `SettingUI` (칸 표시 값을 저장하고 시작할 때 믹서에 다시 적용)
- 자동 저장·이어하기: `SaveGame` / `SaveData`
  - 저장: 코인을 주웠을 때, 상점에서 나올 때, 전투가 끝났을 때, 게임을 끌 때. 전투 중·뽑기 결과가 정해지기 전에는 저장하지 않는다
  - 삭제: 죽었을 때, 클리어했을 때 (`SaveGame.Suspended`가 true인 동안에는 다시 저장하지 않는다)
  - 맵 위의 위치는 저장하지 않는다. 이어하면 맵은 새 게임처럼 다시 깔린다
  - **진행에 영향을 주는 값을 새로 만들면** `SaveData`에 필드를 추가하고 `Moving.WriteTo/ReadFrom` 또는
    `SaveGame.Save/ApplyToScene`에 함께 넣는다. 저장 형식이 바뀌면 `SaveGame.Version`을 올린다

## 알려진 문제 (원본 동작이라 그대로 둠 — 고치려면 먼저 물어볼 것)
- 시작 돈이 200000 (테스트용 값으로 보임)
- 죽은 뒤 `_isPlayerTurn`·`_playerState`가 되돌아가지 않아 다음 전투가 멈출 수 있고, static 값이 초기화되지 않는다
- 엔딩 후 Start로 돌아가 새로 시작해도 static 값이 남아 있다
- `SpawnCoin` 코루틴이 겹쳐 돌아 코인이 두 배로 나올 수 있다
- 대사의 마지막 글자가 표시되지 않는다. 대사가 겹쳐 시작되면 글자가 섞인다
- 뽑기에서 아이템이 정해지지 않으면(null) 뽑기 화면에서 멈춘다
- 치명타 판정, 보스 독 피해, 반사 피해, 음소거 조건 등 일부 전투·설정 로직이 의도와 다르게 동작한다
- Space·Enter가 마지막으로 누른 UI 버튼을 다시 누른다 (Unity UI 기본 동작)

## 작업 방식
- 요청한 범위만 수정한다. 관련 없는 리팩터링·이름 변경 금지
- 응답은 한국어로
