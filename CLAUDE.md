# MENGUE

Unity로 만든 그리드 기반 3D 게임. 씬 흐름: Start → MainGame → END
(씬 전환은 `SceneManager.LoadScene("씬이름")` 문자열 방식이므로 씬 이름을 바꾸지 말 것)

## 기술 스택
- Unity 6000.7.1f1 (6.7 LTS). 다른 버전으로 열지 말 것
- Built-in Render Pipeline. URP/HDRP 아님 → URP 전용 셰이더·API 사용 금지
- 입력: 레거시 Input Manager (`Input.GetAxisRaw`, `Input.GetKeyDown`). 새 Input System 아님
- 후처리: Post Processing Stack v2 (`PostProcessVolume` / `PostProcessLayer`)
- UI 텍스트: TextMeshPro (`com.unity.ugui`에 포함, 네임스페이스 `TMPro`)
- 트윈: DOTween (`Assets/Plugins/Demigiant`, DLL)

## 검증
스크립트를 고친 뒤에는 반드시 배치 모드로 컴파일을 확인한다. 로그에 `error CS`가 없어야 한다.
단, 에디터가 이 프로젝트를 열고 있으면 배치 실행이 불가하므로 사용자에게 콘솔 확인을 요청한다.

```powershell
& "C:\Program Files\Unity\Hub\Editor\6000.7.1f1\Editor\Unity.exe" -batchmode -quit -projectPath . -logFile Logs/compile.log
```

## 폴더
- `Assets/Script/` — 직접 작성한 코드 (폴더명이 단수형 `Script`임에 주의)
- `Assets/So/` — ScriptableObject 데이터 (PlayerDataSO, 적 데이터)
- `Assets/Prefab/` — 직접 만든 프리팹
- 수정 금지(에셋 스토어 원본): `48 Particle Effect Pack`, `DavePixel`, `DinV`,
  `Hovl Studio`, `SimpleFX`, `Travis Game Assets`, `TextMesh Pro`, `Plugins/Demigiant`

## Unity 작업 규칙
- `.meta` 파일을 직접 편집·삭제하지 않는다. 에셋을 옮기거나 지울 때는 `.meta`도 함께 처리한다 (GUID가 깨지면 씬 참조가 끊김)
- `.unity` / `.prefab` / `.asset` YAML을 손으로 고치지 않는다. 씬 변경이 필요하면 무엇을 바꿔야 하는지 설명하고 사용자가 에디터에서 하도록 한다
- public 필드나 `[SerializeField]` 필드의 이름을 바꾸지 않는다 (인스펙터에 연결된 값이 사라짐). 꼭 필요하면 `[FormerlySerializedAs]` 사용
- `Library/`, `Temp/`, `Logs/`, `UserSettings/`는 건드리지 않는다

## 코드 컨벤션
- 파일 인코딩은 UTF-8(BOM) + CRLF. 한글 문자열 리터럴이 있으므로 인코딩을 바꾸면 게임 내 텍스트가 깨진다
- private 필드: `_camelCase` (`_setting`, `_isCave`)
- 주석은 한국어, 구역 구분은 `#region`
- MonoBehaviour 하나당 파일 하나, 파일명 = 클래스명

## 아키텍처 주의점
- 싱글턴: `GameManager.instance`, `PlayerBehave.instance`, `SoundClips.instance` (Awake에서 할당)
- `GameManager`의 패시브 플래그(`passive_Critical` 등)는 static이라 씬을 다시 로드해도 초기화되지 않는다
- 코루틴을 문자열로 시작/중지한다: `StartCoroutine("SpawnCoin")`, `SoundClips.instance.StartCoroutine("SetStoreSound")` 등.
  메서드 이름을 바꾸면 컴파일 오류 없이 조용히 동작이 멈춘다
- 맵은 `Setting.cs`가 런타임에 생성한다. 집: x,z -5~5 / 동굴: x,z -12~12
- 상점·적·보스·계단 같은 특수 블록은 태그가 아니라 `GameManager.blockInfo`의 좌표로 판정한다.
  등록은 `SetSpecialBlock(pos, "Store" | "Common_Enemy" | "Boss" | "Stair" | "Setting")` 문자열로 한다
- `Boss.cs`, `CommonEnemy.cs`, `SkillUI.cs`, `PlayerBehave.cs`에 주석 처리된 옛 코드가 많다.
  검색 결과를 볼 때 주석인지 실제 동작 코드인지 확인할 것

## 진행 중 / 알려진 문제
- 코인 풀링 미완성: `Setting.cs`의 `SpawnCoin()`에 TODO. `SaveCoin()`이 만든 `allCoin` 풀에서
  코인을 활성화하는 로직이 없어 현재 동굴에 코인이 나오지 않는다

## 작업 방식
- 요청한 범위만 수정한다. 관련 없는 리팩터링·이름 변경 금지
- 응답은 한국어로
