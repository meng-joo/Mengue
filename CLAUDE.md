# MENGUE (리메이크 · URP, `main` 브랜치)

Unity로 만든 그리드 기반 3D 턴제 게임. 씬 흐름: Start → MainGame → END
(씬 전환은 `SceneManager.LoadScene("씬이름")` 문자열 방식이므로 씬 이름을 바꾸지 말 것)

2022년 9월 당시의 main(집 ↔ 동굴 구조, 상점 주인, 인벤토리 버튼)을 뼈대로, 2022년 8월 완성본의 전투·상점·뽑기 연출을 옮기고
로직·밸런스·편의 기능을 새로 짠 브랜치다. **완성본과 똑같이 동작해야 한다는 제약은 이 브랜치에 없다.**
(그 제약이 있는 것은 `optimize/complete-2022` 브랜치다)

이 브랜치는 Built-in Render Pipeline 으로 만든 리메이크(커밋 `3697bb9`, 예전 `remake/home-cave` 브랜치)를 URP 로 옮긴 것이다. 게임 코드는 같고 렌더링 설정만 다르다.
**화면은 Built-in 때와 같게 나와야 한다** — 아래 "렌더링 (URP)"의 전용 셰이더·후처리가 그 역할을 한다.
사용자가 일부러 바꾼 값은 셋이다 (2027-01): 렌즈 왜곡 0.2 → 0.07, 색수차 0.11 → 0.04, MainGame 의 Directional Light 3 → 2. 되돌리지 말 것.
그리고 바닥과 벽을 뺀 것(주인공·적·코인·특별한 칸)은 은은하게 빛난다 (2027-01 사용자의 요청. 아래 "은은한 빛"). 이것도 되돌리지 말 것.

## 게임 흐름
- 시작 화면: 옛날 PC 가 켜진다 (부팅 글자 → 로고 → 바탕화면). 바탕화면의 MENGUE.exe 를 두 번 누르거나 Enter → 새 게임 / 이어하기 / 끝내기
- **게임은 바탕화면의 MENGUE.exe 창 안에서 돌아간다.** 창의 □ 나 F11 로 화면 가득 키우고(다시 누르면 창으로) 고른 것은 다음에도 남는다.
  창의 X 는 끝낼지 묻고, 저장한 뒤 바탕화면으로 돌아간다 (싸우는 중이면 도망친 것이 된다고 알려 준다). 바탕화면이나 다른 창을 누르면 게임이 멈추고("일시정지"), 게임 화면을 누르면 이어진다
- 새 게임: **로딩창 → 캐릭터 선택 → 로딩창 → 집**. 캐릭터를 고르는 동안 게임은 아직 시작되지 않는다 (집도 음악도 없고 시간도 멈춰 있다. 2027-01 사용자의 요청). 이어하기: 로딩창 → 집. 죽은 뒤 결과 화면에서 "다시 하기" 를 눌러도 새 게임과 같다
- 새 게임이면 **캐릭터 선택**부터 한다. 7명이고 처음에는 맹그만 쓸 수 있다. 나머지는 도전 과제로 하나씩 풀리고, 죽어도 풀린 채로 남는다.
  고른 캐릭터는 그 판이 끝날 때까지 바꿀 수 없다
- 집(11x11): 상점(위 가운데), 설정(왼쪽 위), 계단(아래 가운데)은 처음부터 쓸 수 있다. 적과 코인이 없다
- **집의 건물은 잠겨 있다가 열린다** (2027-01 사용자의 요청). 다섯이다. 자물쇠와 조건이 보이고, 조건은 지금까지의 모든 판을 합쳐서 세며, 한 번 열리면 **죽어도 열려 있다**
  - **대자보**(오른쪽 위, 적 3마리): 퀘스트를 보고 보상을 받는다. 열리기 전에는 퀘스트 창(Q)도 열리지 않고 그동안 한 일도 세지 않는다
  - **훈련장**(오른쪽 가운데): 허수아비가 덤비고 전투와 같은 고리로 막는 연습을 한다. 다치지 않는다. **연습은 처음부터 할 수 있고, 적 10마리에 열리는 것은 시험이다** (연습이 가장 필요한 때는 처음이다)
    **시험**은 여덟 단계이고, 통과할 때마다 그 판의 능력치 하나가 상점의 한 단계만큼 오른다 (공격력 → 체력 → 방어력 → 이속, 두 바퀴). 한 번 보면 동굴에서 적을 잡고 와야 다시 볼 수 있다
  - **대장간**(왼쪽 가운데, 아이템 5개 줍기): 낀 아이템을 돈을 내고 +5 까지 두드린다
  - **도감**(왼쪽 아래, 적 6종류 만나기): 만난 적의 얼굴·특징·잡은 수와, 주워 본 아이템의 이름
  - **오락실**(오른쪽 아래, 한 번에 $1,000): 카드 한 장을 보고 다음 카드가 높을지 낮을지 맞힌다. 적을 잡고 올 때마다 세 판. 오래 하면 조금씩 잃는다
- 동굴(55x55, 지하 1층~5층): 일반 적이 돌아다니고 코인이 생긴다. 계단에서 E 를 누르면 집으로. 오른쪽 위에 미니맵 (평소에는 작고, Tab 창이 열려 있는 동안 커진다)
- **층** (2027-01 사용자의 요청): 처음에는 지하 1층만 갈 수 있고, 조건(이번 판에 한 번에 가지고 있던 돈 + 잡은 보스)을 채우면 그 판이 끝날 때까지 열려 있다 (돈을 써도 다시 잠기지 않는다).
  한 층 내려갈 때마다 적의 레벨이 2 높고, 돈은 그 레벨의 것에 30%를 더 준다 (아이템도 레벨만큼 좋다). 층마다 바닥과 벽의 색이 다르다. 동굴 안의 **아래층 계단**(1~4층에 하나씩. 잠겨 있으면 자물쇠와 조건이 보인다)으로 내려가거나,
  집의 계단에서 갈 층을 고른다 (1층만 열려 있으면 묻지 않고 바로 간다). 위험도는 집에 가면 0 이 되고, 아래층으로 내려갈 때는 따라온다
- **층을 옮기는 데 0.5초쯤 걸린다** (2027-01 사용자의 요청으로 4~5초에서 줄였다. 있던 곳이 위에서 아래로 걷히고 새 곳이 위에서 아래로 깔린다). 나타나자마자 걸을 수 있다
- 동굴의 특수 칸 (E 로 쓴다. 쓰면 사라지고 시간이 지나면 다른 곳에 다시 생긴다): **상자**(돈·스킬·아이템. 지하 2층부터는 가끔 상자가 아니라 적이다), **행운**(좋거나 나쁜 것 중 하나),
  **이벤트**(짧은 글 + 선택지. 33가지이고, 얼마 전에 나온 12가지는 다시 나오지 않는다)
- **적의 종류** (2027-01 사용자의 요청): 돌아다니는 적 23가지 + 상자에 숨은 적 1가지 + 보스 5가지(층마다 하나). 저마다 얼굴·색·공격의 이름·능력치가 다르고 **특징을 하나씩** 갖는다
  ("가끔 졸아서 차례를 쉰다", "돈을 훔친다", "세 번째 차례에 터진다" ...). 층이 깊어질수록 새 종류가 나오고, 처음 몇 분은 단순한 적만 나온다.
  처음 만난 종류는 싸움이 시작될 때 어떤 적인지 한마디로 알려 주고, 그 뒤에는 "적 정보" 에서 볼 수 있다
- **위험도**(0~5): 동굴에서 적을 잡을 때마다 오른다. 일반 적이 강해지고 모든 보상이 커진다. 집에 돌아가면 0
- **보스는 돌아다니지 않는다.** 위험도 2부터 보스 칸이 나타나고(60초 뒤 사라진다), 그 위에서 E 를 누르면 보스가 나와 싸운다("도전!". 누가 먼저인지는 이속이 정한다).
  지금의 나로 이기기 어려우면 칸의 이름표에 "지금은 너무 세다", 공격 스킬이 모자라면 "공격 스킬이 모자라다" 가 붙는다. 알려 주기만 하고 막지는 않는다
- **퀘스트**: 대자보에 늘 3개 ("적 5마리 잡기" 등). 창에는 할 일과 진행만 있고, 우클릭하면 어떻게 하는지 한 줄로 나온다. **Q** 로 언제든 볼 수 있고, 조건을 채우고 대자보에서 E 를 누르면 보상(돈·스킬)을 받고 새 퀘스트로 바뀐다. 죽으면 사라진다
- 상점·설정·계단 칸은 밟기만 해서는 아무 일도 없다. 칸 위에 이름이 떠 있고, 올라서면 "[E] 상점 들어가기" 같은 안내가 나온다. **E 를 눌러야 쓴다**
- 적은 실시간으로 순찰한다. 바닥에 보이는 부채꼴이 시야다. 시야에 들어가면 "!" 를 띄우고 잠깐 뒤 쫓아온다.
  계속 보여도 3.5초 동안 못 잡으면 지쳐서 포기하고("...") 3초 쉰 뒤 돌아선다. 쉬는 동안에는 눈앞에 있어도 쫓지 않고, 그때 내가 부딪치면 기습이 된다
- 전투가 시작되면 싸우는 적 말고는 모두 사라지고(끝나면 그 자리에 돌아온다), 멀어질수록 검게 사라져서 싸우는 자리만 보인다 (2027-01 사용자의 요청)
- 적과 닿으면 전투. **누가 먼저 때리는지는 이속이 정한다** (2027-01 사용자의 요청): 들킨 적과 부딪치면 이속이 높은 쪽이 먼저이고(적이면 "들켰다!", 나면 "내가 먼저!"), 같으면 적이 먼저다.
  보스 칸의 도전도 이속이 높은 쪽이 먼저이고, 같으면 내가 먼저다("도전!"). 눈치채지 못한 적에게 내가 부딪치면 이속과 상관없이 내 차례부터다("기습!")
- **이속**(걷는 빠르기)은 나와 적이 모두 갖는다. 동굴에서만 걸음이 달라지고, 집에서는 늘 가볍게 걷는다. 처음 이속일 때 동굴의 걸음은 이속이 생기기 전보다 약 35% 느리다 (너무 빠르다는 사용자의 요청)
- 적의 차례에는 줄어드는 고리에 맞춰 클릭/Space 로 막는다 (패링). 딱 맞추면 피해 0 + 콤보, 조금 이르면 피해가 60%, 놓치면 그대로 맞는다.
  고리는 같은 빠르기로 줄기도 하고, 멈칫했다가 줄기도 하고, 갑자기 빨라지기도 한다. **누를 때가 됐다고 미리 알려 주지 않는다**
  (2027-01 사용자의 요청: 막기가 너무 쉬웠다. 막은 뒤에 한 번 더 누르던 "반격" 도 이때 없앴다. 되살리지 말 것. 반격은 돌맹의 철벽에만 남아 있다)
- **모든 피해와 회복은 계산된 값에서 ±10% 흔들린다** (2027-01 사용자의 요청. `GameBalance.Vary`)
- **아이템과 맹파워는 따로다** (2027-01 사용자의 요청)
  - **아이템**: 무기·투구·갑옷을 하나씩 낀다. 적을 잡거나(일반 35%, 보스는 늘) 상자에서 나온다. 능력치를 조금 올려 주고 **특수한 능력을 하나씩** 갖는다 ("줍는 돈 +15%" 등 28가지).
    200개씩 모두 600개이고 여덟 단계(나무 → 돌 → 구리 → 쇠 → 은 → 금 → 다이아 → 맹)로 나뉜다. 적의 레벨이 높을수록 좋은 것이 나온다.
    빈 자리가 있으면 바로 끼고, 아니면 가방으로 간다. 가방이 가득 차면 가장 나쁜 것을 판다
  - **맹파워**: 예전의 "아이템" 20종 (단검, 미다스, 흡혈 ...). 다섯 개까지 낀다. **상점의 뽑기로만 얻고, 뽑기는 $20,000 에서 시작한다** (처음부터 뽑지 못하게)
- **콤보**: 때리기·완벽한 패링마다 +1 (1마다 피해 +5%, 최대 10). 그대로 맞으면 0 이 되고, 막으면(조금 이른 패링) 남는다.
  전투가 끝나도 남지만 30초쯤 걸어 다니면 사라진다 (걸음이 느려진 만큼 20초에서 늘렸다)
- **전용 커맨드**: 캐릭터마다 2개. 그 캐릭터로 적을 2마리·12마리 잡으면 열린다 (숙련. 죽어도 남는다). 콤보를 써서 쓴다 (전투 중 3·4 키나 클릭)
- 능력치는 넷이다: **공격력, 방어력, 체력, 이속** (2027-01 사용자가 정했다. 처음에는 셋이었고 이속은 나중에 더했다. 돈가치는 능력치가 아니라 상점의 강화로만 보인다)
- **전투 메뉴**는 셋이다: 스킬(왼쪽 줄 공격·회복 = 1·2, 오른쪽 줄 전용기 둘 = 3·4) / 적 정보 / 도망치기! ("아이템" 단추는 2027-01 사용자의 요청으로 뺐다. 낀 것은 Tab 창에서 본다)
  스킬에는 이름과 개수(전용기는 드는 콤보)만 있다. **설명은 우클릭했을 때만 대사 칸에 나오고, 정확한 수치는 쓰지 않는다** (2027-01 사용자의 요청)
- **Tab**: 왼쪽 끝에 붙어 나오는 정보창. **능력치, 스킬의 수, 끼고 있는 아이템 셋과 맹파워 다섯만 있다** (이름 아래에 가진 돈. 걸어 다니는 동안 돈을 보는 곳이 여기와 퀘스트 창뿐이라 남겼다).
  콤보·필살기·퀘스트 같은 것을 여기에 다시 넣지 말 것 (2027-01 사용자의 요청). **Tab 을 눌러야만 나온다. 평소에는 왼쪽에 아무것도 없다.** 전투 중에도 열린다.
  아래의 단추 둘이 가방(아이템과 맹파워의 두 쪽. 끌어다 놓거나 눌러서 끼고 뺀다. 뺀 것은 가방의 맨 뒤로 가고 나머지는 제자리에 남는다. 아이템은 팔 수도 있다)과 퀘스트 창을 연다
- **게임 안의 창과 단추는 사용자가 그린 그림으로만 만든다** (2027-01 사용자의 요청. 아래 `UiArt`). 바탕화면의 98풍 회색 창은 따로다
- **게임 안의 UI 는 흰색과 검은색 둘뿐이다** (2027-01 사용자의 요청). 색이 있는 것은 아이콘과 얼굴뿐이고, 회색도 반투명도 쓰지 않는다. 아래 "UI 의 흑백"
- **처음 하는 사람은 깨지 못하는 어려움**이 목표다 (2027-01 사용자의 요청. 아래 "밸런스")
- 집의 설정 칸은 바탕화면의 "설정" 과 같은 회색 창을 연다 (2022년의 설정창·도움말창은 쓰지 않는다. 되살리지 말 것)
- 코인은 짤랑 소리와 함께 한 바퀴 돌며 커지고, 놓인 크기가 값어치를 따른다 ($1 이면 0.35배, $1,000 이상이면 원래 크기)
- **전투는 빠르다** (2027-01 사용자의 요청: 지루하지 않게). 일반 적 한 마리에 10~16초, 보스 20초쯤이고 그중 막기 고리가 적의 차례마다 1초쯤이다.
  결과를 보여 주는 동안(내 공격 뒤, 막은 뒤, 이긴 뒤 …)에는 클릭이나 Space 로 바로 넘어간다
- 이기면 돈, 도망치면 가진 돈의 1/3을 잃는다. **싸우다가 게임을 끄면 도망친 것으로 친다** (강제로 꺼도 같다). 이어하면 집에서 얼마를 잃었는지 알려 준다
- 죽으면 모든 것을 잃고 처음부터. 쓰러지는 장면 뒤에 **결과 화면**이 나온다: 어디서 누구에게 죽었는지, 이번 판에 한 것, 곧 열리는 것 셋(건물과 캐릭터 중 가장 가까운 것. 싸우다가 열린 것이 있으면 먼저), "다시 하기"(E) / "시작 메뉴로"(Esc)
- 100만 원을 모으면 END

### 게임 안의 말 (2027-01 사용자의 요청: 최대한 쉬운 말로)
화면에 나오는 글은 처음 하는 사람도 아는 말로 쓴다. 코드와 이 문서는 예전 말을 쓰는 곳이 있다.

| 화면의 말 | 코드·문서의 말 |
|---|---|
| 완벽 막기 / 막기 | 완벽한 패링 / 패링 (`Parry`) |
| 필살기 | 전용 커맨드, 전용기 (`Command`) |
| 퀘스트 | `Quests` |
| 대자보 | 게시판 (`HomeQuest`, `is_Quest`) |
| 버는 돈 | 돈가치 (`MoneyValue`) |
| 가방 / 낀다 | 보관함, 인벤토리 / 장착 (`equipped`, `gearWorn`) |
| 아이템 (무기, 투구, 갑옷) | `Gear` |
| 맹파워 | `ItemInfo`, `passive_...`, `equipped`, `ownedItems` (2027-01 전에는 이것을 아이템이라고 했다) |
| 모은 캐릭터, 열렸다 | 해금 (`Unlock`) |
| 잡기, 레벨 3, 차례, 피했다, 음악, 화면 크기 | 처치, Lv.3, 턴, 회피, 배경음, 해상도 |

콤보·반격(철벽)·기습·치명타·위험도·보스·이벤트는 그대로 쓴다. 캐릭터와 스킬·맹파워의 이름, 캐릭터의 한 줄 설명은 사용자가 지은 것이라 바꾸지 않는다.
아이템 600개의 이름은 표를 만들 때 지어 둔 것이라 사용자가 `기획/MENGUE_아이템표.xlsx` 에서 마음대로 바꾼다.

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
- 시간을 두고 이어지는 일: UniTask 2.5.12 (`Packages/manifest.json` 의 `com.cysharp.unitask`. MIT). **코루틴은 쓰지 않는다** (아래 "비동기 (UniTask)").
  깃허브 주소로 받는 패키지라서, 처음 여는 컴퓨터에는 git 이 깔려 있고 인터넷이 되어야 한다 (한 번 받으면 `Library` 에 남는다)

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
  - `Data/` — `GameBalance`(공식·상수), `RunData`(한 판의 상태), `ItemInfo`(맹파워의 번호와 글), `Gear`(아이템: 표 읽기, 줍기·끼기·팔기, 능력의 글), `EnemyDataSO`,
    `EnemyKinds`(적의 종류 표와 특징의 목록), `EnemyTactics`(전투 중 적이 이번 차례에 무엇을 할지), `Quests`(퀘스트), `Floors`(동굴의 층: 이름·색·열렸는지), `Buildings`(집의 건물: 자리·이름·열리는 조건),
    `ParryRing`(막기 고리 하나가 줄어드는 모양), `CaveEvents`(이벤트 칸의 글과 선택지), `Characters`(캐릭터 7명의 이름·색·설명), `Combo`(콤보),
    `BossCheck`(지금의 나로 보스를 이길 만한지. 보스 칸의 "지금은 너무 세다")
  - `Player/`, `Enemy/`, `UI/`, `Sound/` — 게임 본체. `GameManager`, `Setting`, `SpecialTiles`, `RandomGacha`는 `Script/` 바로 아래.
    바탕화면과 게임 창은 `UI/RetroDesktop` (모양은 `RetroKit`, 게임을 창 안에 그리는 것은 `GameView`, 마우스는 `DesktopRaycaster`·`CurvedInput`),
    로딩창은 `UI/LoadingScreen`, 캐릭터 선택은 `UI/CharacterSelect`, 전투 메뉴는 `UI/BattleMenu`,
    Tab 정보창은 `UI/StateUI`, 퀘스트 창은 `UI/QuestPanel`, 죽은 뒤의 결과 화면은 `UI/ResultPanel`, 가방은 `UI/InventoryUI` 와 칸 하나인 `UI/ItemSlot`,
    줄을 골라 누르는 창은 `UI/ListPanel`(갈 층 고르기, 집의 건물), 집의 건물에서 하는 일(훈련장·대장간·오락실)은 `UI/HomeMenus`, 도감은 `UI/BookPanel`, 코드로 만드는 창이 쓰는 그림 표는 `UI/UiArt`, 우클릭은 `UI/RightClick`, 마우스를 올렸을 때의 일은 `UI/HoverAction`
  - `Effect/` — 연출. `Fx`(픽셀 이펙트: 클립·아이콘·조각), `FxIcon`(튀어나온 아이콘 하나), `BattleFx`(전투 이펙트 묶음),
    `PixelArt`(글자로 그린 아이콘과 캐릭터 얼굴), `EnemyArt`(적의 얼굴 29가지), `GearArt`(아이템의 그림 26가지), `FloatingText`(떠오르는 글자), `BattleActor`(전투 중 캐릭터의 몸짓), `TileTrail`(지나간 칸의 빛),
    `BattleStage`(전투에서 먼 곳이 검게 사라지는 것)
  - `System/` — 편의 기능 (일시정지·설정, 화면 옵션, 소리 크기, 전투 속도, 저장·이어하기), `Profile`(판이 끝나도 남는 기록: 해금·숙련·만난 적·주운 아이템·열린 건물·막는 솜씨),
    `PlayLog`(싸움과 판마다 한 줄씩 남기는 플레이 기록)
  - `Util/` — `Waits`(기다리기), `TaskSlot`(한 번에 하나만 도는 일), `Pace`, `Josa`(을/를 붙이기)
  - `Rendering/` — URP 용 후처리 (`MengueBloom`, `MengueVignette`, `MenguePostFeature`)
  - `Editor/` — `MengueSetup` (에디터 메뉴 "Mengue"), `PixelFxImport` (픽셀 이펙트와 아이템·적 그림의 들여오기 설정),
    `MengueStandardGUI` (Mengue/Standard 재질의 인스펙터. "은은한 빛" 막대 + 유니티의 Standard 인스펙터 그대로),
    `InspectorGuard` (씬의 Volume 을 고른 채 씬이 바뀌면 콘솔에 뜨던 `MissingReferenceException ... VolumeEditor.cs` 를 막는다. 에디터의 문제라 게임과는 상관없다)
- `Assets/So/` — 플레이어·적의 처음 값과 성장 값 (ScriptableObject)
- `Assets/Scenes/` — Start, MainGame, END
- `Assets/Settings/` — URP 에셋(`Mengue_URP`), 렌더러(`Mengue_URP_Renderer`), 후처리 프로필(`Mengue_PostProcess`)
- `Assets/Shader/` — Built-in 때와 같은 화면을 내기 위한 전용 셰이더
- `Assets/Prefab/`, `Assets/Mat/`, `Assets/Font/`, `Assets/Sound/`, `Assets/Image/` — 직접 만든 에셋
- `Assets/Resources/PixelFx/` — 픽셀 이펙트의 프레임 띠 14장 + `NOTICE.txt` (출처와 MIT 라이선스 글. **게임을 배포할 때 함께 나가야 한다**)
- `Assets/Resources/UniTask_LICENSE.txt` — UniTask 의 MIT 라이선스 글 (이것도 함께 나가야 한다. 패키지 안에는 들어 있지 않다)
- `Assets/Resources/SfxBank.asset` — 효과음 표. 소리 이름마다 어떤 클립을 얼마나 크게 낼지 정해 둔다 (인스펙터에서 ▶ 로 들어 보고 바꿔 끼운다)
- `Assets/Resources/UiArt.asset` — 코드로 만드는 창과 단추가 쓰는 그림 표 (모두 `Assets/Image` 의 사용자가 그린 그림이다. 인스펙터에서 바꿔 끼울 수 있다)
- `Assets/Resources/Gear.txt` — 아이템 600개의 표 (탭으로 나눈 글. 게임이 이것을 읽는다). **손으로 고치지 않고** 아래의 엑셀에서 만든다
- `Assets/Resources/GearArt/` — (아직 없다) 사용자가 그린 아이템 그림을 넣는 곳. `<모양 이름>.png` 이 있으면 코드로 찍은 그림 대신 쓴다 (흰 선, 투명한 바탕, 16x16)
- `Assets/Resources/EnemyArt/` — (아직 없다) 사용자가 그린 적의 얼굴을 넣는 곳. `<얼굴 이름>.png`(`EnemyKind.face`. 예: `쿨쿨이.png`)이 있으면 코드로 찍은 그림 대신 쓴다 (16x16, 검은 바탕에 흰 선. 색은 적마다의 색으로 물든다)
- `기획/MENGUE_아이템표.xlsx` — 아이템 600개의 이름·능력치·특수 능력. 사용자가 고치면 `python Tools/gear_table.py read` 로 `Gear.txt` 를 다시 만든다 (`check` 는 빠지거나 틀린 것 찾기)
- `기획/MENGUE_기획표.xlsx` — 사용자가 채우는 표 (그릴 것, 캐릭터, 아이템, 스킬, 적, 이벤트). 노란 칸이 사용자의 글이고 회색 칸은 만들 때의 게임 내용이다.
  읽을 때는 openpyxl 로 읽고, 사용자가 쓴 칸을 덮어쓰지 않는다. 그림은 `기획/그림/` 에 표의 파일 이름으로 들어온다
- `Tools/balance_sim.py` — 밸런스 시뮬레이터 (Unity와 무관한 파이썬 스크립트. 아이템은 `Gear.txt` 를 그대로 읽는다)
- `Tools/balance_check.py` — 게임의 수치와 시뮬레이터의 수치가 같은지 대조 (밸런스를 고친 뒤에 돌린다)
- `Tools/play_report.py` — 플레이 기록(`기록/*.csv`)을 모아서 보여 준다: 죽은 때와 곳, 막은 비율, 누른 때, 들킨 비율, 보스를 이긴 비율. 맨 아래에 그 솜씨로 시뮬레이터를 돌리는 명령이 나온다
- `기록/` — 플레이 기록. 에디터에서 플레이하면 여기에, 빌드한 게임은 실행 파일 옆에 쌓인다. **커밋하지 않는다** (`.gitignore`)
- `Tools/gear_table.py` — 아이템 표: 엑셀 ↔ `Gear.txt` (openpyxl 필요). `make` 는 처음 만들 때만 쓴 것이라 사용자가 고친 표를 덮어쓴다 (`--force` 가 있어야 한다)
- `Tools/pixelfx_build.py`, `pixelfx_clips.py` — 받은 이펙트 그림을 게임용 띠로 깎는 도구 (Pillow 필요. 쓰는 법은 파일 머리말)
- 수정 금지(에셋 스토어 원본): `48 Particle Effect Pack`, `DavePixel`, `DinV`, `Hovl Studio`, `SimpleFX`,
  `Travis Game Assets`, `TextMesh Pro`, `Plugins/Demigiant`,
  `Casual Game Sounds U6` (효과음 50개. Dustyroom 의 FREE Casual Game SFX Pack, CC0 — 함께 배포해도 되고 출처 표시도 의무가 아니다. `license.pdf`)

## 렌더링 (URP)
Built-in 에서 옮길 때 Unity 의 자동 변환(`Universal Render Pipeline/Lit` 등)을 그대로 쓰면 Gamma 색 공간에서 밝기가 크게 달라진다
(블록이 0.44배로 어두워지고 검의 반짝임이 50배 밝아졌다). 그래서 게임에 쓰이는 재질은 아래 전용 셰이더를 쓴다.

- `Mengue/Standard (Built-in Look)` (`MengueStandard.shader`): Built-in `Standard` 와 같은 밝기. 속성 이름도 같다
  (`_Color`, `_MainTex`, `_EmissionColor` ...) → `material.color`, `SetColor("_EmissionColor")` 가 그대로 동작한다.
  `Assets/Mat` 의 재질과 `Hovl Studio/MoonSword` 재질이 쓴다. **새 재질을 만들 때도 이 셰이더를 쓴다** (URP/Lit 을 쓰면 혼자 밝기가 다르다)
- **은은한 빛 (`_SelfGlow`, 인스펙터의 맨 위 막대 "은은한 빛 (에미션)")**: Standard 에 없던 값을 하나 더했다. 그림(`_MainTex` x `_Color`)이 제 색 그대로 스스로 빛난다. 0 이면 Standard 와 똑같다.
  주인공 `Player2` 0.2, `Enemy` 0.3, `Boss` 0.4, `Coin` 0.3, `Stair` 0.5, `StoreBlock` 0.35, `Setting` 0.25 (원래 그림이 어두운 것일수록 크게 주어 눈에 보이는 밝기를 맞췄다).
  **바닥(`GroundBlock`)과 벽(`Wall`)은 0 이다.** 더 올리면 빨강·노랑이 먼저 꽉 차서 색이 달라진다 (노란 선은 레몬색, 돌맹과 검은 맹그는 흰색이 된다)
  - `_EmissionColor` 를 쓰지 않은 까닭: 그 값은 맞았을 때의 번쩍임(`BattleActor`)과 나타날 때의 번쩍임(`ActiveEffect`)이 덮어쓴다. 얼굴 그림도 캐릭터마다 바뀌어서 그림을 따로 넣을 수 없다
  - 상자·행운·이벤트·보스·퀘스트 칸은 재질이 아니라 코드로 만든다. 판과 테두리는 원래 빛나고, 아이콘의 빛은 `SpecialTiles.IconGlow` 다
- **전투의 어둠 (`MengueStage.hlsl`)**: 싸우는 자리에서 먼 바닥·벽·코인·칸을 검게 만든다. `Mengue/Standard` 와 `Mengue/Particles/...` 가 이 값을 곱한다.
  값(`_MengueStage`)은 `BattleStage` 가 전투 카메라가 켜져 있는 동안에만 넣고, 0 이면 아무 일도 하지 않는다 (필드의 화면은 그대로다).
  하늘은 셰이더가 아니라 무대를 둘러싼 검은 띠(`BattleStage` 의 원통)가 덮는다. 얼마나 가까이까지 어두울지는 `BattleStage` 맨 위의 `Clear`(그대로 보이는 칸 수)와 `Dark`(완전히 검은 칸 수)로 정한다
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
- **창 안에서 돌 때의 그림 (`GameView`)**: 게임 씬의 카메라 전부가 화면과 같은 크기의 그림 한 장(`RenderTexture`, HDR)에 **창이 있는 바로 그 자리**(`Camera.rect`)에 그리고,
  게임 창의 `RawImage` 가 그 그림에서 자기 자리를 오려 보여 준다. 화면의 좌표와 그림의 좌표가 같아서 게임의 캔버스·버튼·`WorldToScreenPoint` 가 고치지 않아도 맞는다.
  화면 가득일 때도 같은 창이 커진 것일 뿐이라 똑같이 그린다 (2027-01 전에는 화면에 바로 그렸다. Built-in 과 비교하려면 `GameView` 를 거치지 않고 씬의 카메라로 따로 찍는다)
  - 번진 빛·비네트·렌즈 왜곡·색수차는 바탕화면의 카메라가 화면 전체에 한 번만 건다. 게임 쪽의 것은 끈다 (씬의 프로필 복사본을 고친다. 에셋은 그대로다).
    이 네 가지에 해당하는 효과를 프로필에 더하면 `GameView.ShareEffects` 도 함께 고친다
  - 바탕화면의 카메라(`__DesktopCamera`, depth 50, y −3000)와 그 후처리(13번 층)는 게임의 것(12번 `Post`)과 섞이지 않는다
  - 게임 씬에 카메라나 Overlay 캔버스를 더할 때: 카메라는 씬이 열릴 때 있던 것만 맡는다(`GameView.Adopt`). Overlay 캔버스는 창 밖의 화면 전체에 그려지므로 쓰지 않는다
    (`ParryUI` 만 Overlay 로 만들어지는데, 나올 때 카메라 방식으로 바꾼다. `FollowView`)

## Unity 작업 규칙
- `.meta` 파일을 직접 편집·삭제하지 않는다. 에셋을 옮기거나 지울 때는 `.meta`도 함께 처리한다 (GUID가 깨지면 씬 참조가 끊김)
- `.unity` / `.prefab` / `.asset` YAML을 손으로 고치지 않는다. 씬 연결은 `MengueSetup.ConnectScene`에 추가한다
- public 필드나 `[SerializeField]` 필드의 이름을 바꾸지 않는다 (인스펙터에 연결된 값이 사라짐). 꼭 필요하면 `[FormerlySerializedAs]` 사용
- 씬의 버튼이 이름으로 부르는 public 메서드의 이름·인자를 바꾸지 않는다:
  `StoreUI.SelectUpgradePanel(0~4)`, `StoreUI.BuySkills(2=뽑기, 3=회복약)`, `SkillUI.BuySkills(0=공격, 1=회복)`,
  `SkillUI.InputSkillButton/BackButton/EnemyStateButton/AttackButton/HealButton/RunAwayButton`,
  `PlayerBehave.ExitStoreButton/PassiveApply`, `RandomGacha.GachaExitButton`, `StateUI.OnClickSettingButton`, `SettingUI.OnClick...`
- `Library/`, `Temp/`, `Logs/`, `UserSettings/`는 건드리지 않는다
- 에디터에서 플레이하면 동적 폰트인 `Assets/Font/Sam3KRFont SDF 1.asset` 과 `Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset`
  (본 글꼴에 없는 `·` `−` `›` 를 여기서 빌려 쓴다)이 저절로 바뀐다. 일부러 고친 게 아니면 커밋하지 않는다

## 코드 컨벤션
- 스크립트 인코딩은 UTF-8(BOM) + CRLF. 한글 문자열 리터럴이 있으므로 인코딩을 바꾸면 게임 내 텍스트가 깨진다
- private 필드: `_camelCase`
- 주석은 한국어, 구역 구분은 `#region`
- MonoBehaviour 하나당 파일 하나, 파일명 = 클래스명

## 아키텍처
- **한 판의 상태는 `GameManager.Run`(`RunData`) 하나다.** 돈, 체력, 강화 단계 6종, 스킬 수, 맹파워(가진 것과 낀 것 5칸), 아이템(가방과 낀 것 3칸), 캐릭터 등.
  저장 파일도 이 객체를 그대로 JSON으로 쓴다. 씬을 다시 부르면 새 `RunData`가 만들어진다 (이어하기는 `GameManager.PendingRun`)
- **판이 끝나도 남는 것은 `Profile` 하나다** (캐릭터 해금, 해금 조건의 진행, 캐릭터별 처치 수, 만난 적과 종류마다 잡은 수, 주워 본 아이템, 열린 집의 건물, 막는 솜씨 = 막을 때마다 3%씩 섞은 완벽·막기의 비율). 일이 일어난 곳에서 `Profile.Report...` 를 부른다
  (완벽한 패링·처치·보스 → `SkillUI` / 기습 → `PlayerBehave` / 돈·클리어 → `GameManager`, `PlayerBehave` / 행운 칸의 대박 → `SpecialTiles` / 아이템 → `Gear.Take`).
  값만 바꿔 두고 실제로 쓰는 것은 `Profile.Flush()` (`SaveGame.Save`, 죽음, 클리어, 해금 때). 누적 기록은 풀린 뒤에도 계속 센다
  (시작 화면의 "시스템 정보" 가 보여 준다)
- 공격력·최대 체력·방어력·이속·돈가치와 맹파워의 효과 플래그(`GameManager.passive_...`), 아이템의 특수 능력(`GameManager.GearBonus(능력)`)은 저장하지 않는다.
  `GameManager.Recalculate()`가 `RunData`(캐릭터 + 강화 단계 + 통과한 시험 + 낀 아이템·맹파워)에서 다시 계산한다. 순서: (기본 + 강화) x 캐릭터의 배율 → + 아이템 → x 맹파워의 %
  강화·장착을 바꾼 뒤에는 `PlayerBehave.PassiveApply()`를 부른다 (계산 + 화면 갱신)
- **수치와 공식은 `GameBalance` 한 곳에 있다.** 스크립트에 숫자를 직접 쓰지 않는다.
  플레이어·적의 처음 값과 성장 값은 `Assets/So` 에셋에 있고, 그 기본값은 `MengueSetup.ApplyDefaultBalance()`가 넣는다
- 위치는 격자 좌표다. 플레이어는 `PlayerBehave.TryStep(dx, dz)`로 한 칸씩 움직이고, 물리 충돌을 쓰지 않는다.
  상점·계단·설정 블록은 `GameManager.blockInfo`의 좌표로 찾고 `PlayerBehave.Interact()`(E 키)가 쓴다. 안내 글자는 `InteractPrompt`
- 특수 칸(집의 건물·상자·행운·이벤트·보스·아래층 계단)도 같은 `blockInfo` 에 들어 있다 (`BlockInformation.is_Quest / is_Chest / is_Luck / is_Event / is_Boss`. 새로 만드는 칸은 이런 칸을 늘리지 않고
  `tile`(= `SpecialTiles.Kind` 의 번호)만 쓴다. `note` 는 안내 글자 뒤에 붙는 말 — 보스 칸의 남은 시간. `locked` 는 잠긴 칸이 열리는 조건이고, 열려 있으면 null 이다). 만들고 지우는 것은 `GameManager.SetSpecialBlock / RemoveSpecialBlock`,
  칸의 모습·다시 채우기·쓰는 일은 전부 `SpecialTiles` (`Setting.Tiles`. `Use(block)` 을 `Interact()` 가 부른다).
  칸은 바닥에 깔린 빛나는 판 + 픽셀 아이콘이고 종류마다 색이 다르다 (`SpecialTiles.ColorOf`. 미니맵도 같은 색을 쓴다).
  칸은 층마다 따로 기억한다 (`FloorTiles`. 내려갔다 올라와도 남은 상자가 그대로 있다. 보스 칸만 사라진다). 잠긴 칸은 `SetLock` 이 자물쇠를 씌우고 `RefreshLocks` 가 조건을 다시 본다
- 층: 지금 층은 `GameManager.Floor` (0 이면 집), 그 층의 적 레벨은 `GameManager.FieldLevel` (= 상점에서 산 적 레벨 + (층 − 1) x 2), 돈의 덤은 `GameBalance.FloorReward(층)`.
  동굴 안의 것(적, 코인, 상자·이벤트의 돈, 아이템의 단계)은 `FieldLevel` 을, **상점의 값은 `EnemyLevel`** 을 본다 (집에서는 둘이 같다).
  열리는 조건은 `GameBalance` 의 "동굴의 층" 구역, 열렸는지는 `Floors.IsOpen(run, 층)`. `RunData` 에는 `bestMoney`(가장 많았던 돈), `floor`(마지막으로 간 층), `floorTold`(열렸다고 알려 준 층)를 저장한다.
  계단을 쓰는 길은 `PlayerBehave.UseStairs(갈 층)` 하나다 (0 이면 집). 층마다의 색은 바닥과 벽의 재질을 실행 중에 베껴서 입힌다 (`Setting.TintCave`. 에셋과 집은 그대로다)
- 집의 건물: 자리·이름·조건의 표는 `Buildings.All`, 수치는 `GameBalance` 의 "집의 건물" 구역이다. 번호(표에서의 자리)가 `Profile.homeOpen` 에 저장되므로 **새 건물은 표의 끝에만 더한다**.
  조건을 채웠는지는 걸어 다니는 동안 `PlayerBehave.TellNewBuilding` 이 보고, 열린 것을 알려 준다. 훈련장만은 처음부터 들어갈 수 있고(`Buildings.CanEnter`) 열리는 것은 시험이다(`OpenName`). 칸은 `SpecialTiles._home`(집에 올 때 켜진다), 하는 일은 `HomeMenus`(훈련장 `Train`, 대장간 `Hammer`, 오락실 `PlayCard`).
  **건물을 늘리려면**: `Buildings` 의 표와 `Progress`·`Condition` → `SpecialTiles.Kind` 의 끝, 색, `_blockNames`, `IconOf`, `Use` → `Minimap` 의 그림·범례·`BlockArt` → `PixelArt` 의 아이콘
  - 시험을 통과한 수는 `RunData.training` 이고 `GameManager.Recalculate` 가 `GameBalance.ExamSteps` 로 강화 단계에 더한다 (상점의 값은 오르지 않는다). 연습과 시험은 `Profile` 과 퀘스트에 세지 않는다
- `ListPanel.Instance.Open(제목, 줄들, 골랐을 때)`: 줄을 골라 누르는 흑백 창 (W/S·숫자·E·마우스·Esc). `pick` 이 null 을 돌려주면 닫히고, `ListPanel.Denied` 면 거절하는 소리만 나고, 글을 돌려주면 그 글을 보여 주고 줄을 다시 읽는다.
  `describe(번호)` 를 주면 다른 줄로 옮길 때마다 위의 글이 그 줄의 설명으로 바뀐다.
  글 위에 그림을 놓으려면 `shelf`(높이)를 주고, 연 뒤에 `Shelf` 안에 그린다 (오락실의 카드). `Bump(줄 번호)` 는 그 줄의 아이콘을 톡 튀게 한다 (대장간의 망치질).
  떠 있는 동안 플레이어 상태는 `INEVENT` 다
- 이벤트 칸: `CaveEvents.Draw()` 가 이벤트 하나(글, 선택지, 고른 뒤의 결과)를 만들고 `ChoicePanel` 이 띄운다 (W/S·숫자·E·Esc. Esc 는 맨 아래 선택지다).
  새 이벤트는 메서드 하나를 쓰고 `_all` 에 넣으면 된다. 지금 맞지 않으면 null 을 돌려주면 다른 것이 뽑힌다. 결과는 도우미(`Gain` 돈, `Healed`, `Wounded`, `Learned` 스킬, `Found` 아이템, `Fight` 싸움)로 만들고,
  값과 확률은 `GameBalance` 의 `Event...` 에 있다. 결과가 전투면 바로 옆 칸에 임시 적을 만들어 싸운다 (적의 종류를 정할 수 있다). 행운 칸의 룰렛과 선택 창이 떠 있는 동안 플레이어 상태는 `PlayerState.INEVENT` 다
  (이동·적·일시정지가 멈춘다. 적은 `IDLE` 일 때만 움직인다)
- 퀘스트: `RunData.quests`(지금 걸린 3개) / `questsDone`. 진행은 일이 일어난 곳에서 `Quests.Report(종류)` 로 알린다
  (적·보스 처치, 완벽한 패링 → `SkillUI` / 코인, 기습 → `PlayerBehave` / 상자·행운 → `SpecialTiles` / 위험도 → `Setting`).
  보는 창은 `QuestPanel` 하나다 (걸어 다닐 때 Q, Tab 창의 단추, 집의 대자보. 대자보에서 열면 방금 받은 보상이 위에 나온다). 떠 있는 동안 `INEVENT` 다.
  사용자가 그린 창처럼 투박하게 둔다: 할 일과 진행("2/5", 다 하면 "다 했다!")만 있고 보상과 설명은 쓰지 않는다. 우클릭하면 `Quests.HowTo` 가 아래에 나온다 (2027-01 사용자의 요청).
  예전의 "반격" 퀘스트는 "기습" 으로 바뀌었다 (번호가 같아서 저장된 것도 그대로 기습이 된다).
  보상은 집의 대자보에서 `Quests.ClaimAll` 이 주고 빈자리를 새로 채운다. 종류·목표·보상 표는 `GameBalance` 의 "퀘스트" 구역.
  **퀘스트 종류를 늘리면** `GameBalance` 의 퀘스트 표(`_quests`)와 `Quests` 의 제목·보상 글, 알리는 곳, `balance_sim.py` 의 `QUEST_TABLE` 을 함께 고친다
- 보스 칸의 말(`BossCheck`): 보스를 쓰러뜨리는 동안 맞을 피해와, 지금의 체력과 회복 스킬로 버틸 수 있는 피해를 견준다. 막는 솜씨는 실제로 막아 온 비율(`Profile`)이라 잘 막는 사람에게는 덜 나온다.
  콤보와 필살기는 넣지 않는다. 1초마다 다시 본다 (강화하거나 회복하면 바로 사라진다). **식을 고치면 `balance_sim.py` 의 `boss_odds` 도 함께 고친다** (둘은 같은 답을 내야 한다)
- 위험도: `Setting.Danger` (점수는 `AddDanger`, 이벤트로 오르내릴 때는 `ChangeDanger`). 저장하지 않고 집에 드나들 때 0 이 된다 (아래층으로 내려갈 때는 따라온다).
  바뀌면 필드에 있는 적 모두에게 바로 적용된다 (`Enemy.SetDanger`. 체력·공격력·보상을 다시 정한다. 보스는 보상만 커진다)
- `Setting`: 집·동굴 블록 생성과 전환(`MoveTo` → `Sweep` 이 한 줄씩 켜고 끈다: 화면에 보이는 줄은 위에서 아래로, 안 보이는 줄은 그동안 몰래 나눠서), 코인(300개를 만들어 두고 놓을 칸으로 옮긴다. `TryPickCoin`, `HasCoin`.
  나오는 모습은 `PopCoin`, 놓인 크기는 `RestCoin` 과 `GameBalance.CoinScale`),
  적 생성·배치(`SpawnEnemy`, `SpawnEnemyAt`, `ReplaceEnemy`, `CanEnemyEnter`, `FindEnemyTouching`, `CalmEnemies`), 위험도.
  `SetEnemy` 는 일반 적만 놓는다. 보스와 이벤트의 적은 `SpawnEnemyAt(..., temporary: true)` 로 만든 임시 적이고, 잡아도 다시 나오지 않는다
- **적의 종류**: 표는 `EnemyKinds.All` 하나다 (이름, 얼굴, 공격의 이름, 한마디, 특징, 나오는 층과 레벨, 능력치의 배율, 색, 맞았을 때의 그림). 무엇이 나올지는 `EnemyKinds.Roll(층, 레벨)`, 보스는 `Boss(층)` 이 정한다.
  번호(표에서의 자리)가 기록(`Profile.foeSeen / foeKills`)에 저장되므로 **새 종류는 표의 끝에만 더한다**. 이름은 바꿔도 되지만 `face` 는 그대로 둔다 (그림의 이름이다).
  흐헹헹과 뽀스(`original`)만 프리팹의 그림과 `Assets/So` 의 이름을 그대로 쓰고, 나머지는 `EnemyArt` 의 얼굴을 몸의 재질에 입힌다 (`Enemy.ApplyLook`)
  - 특징은 `EnemyTrait` 이고 수치는 `GameBalance` 의 "적의 특징" 구역이다. 전투마다 `EnemyTactics` 하나가 만들어져 이번 차례에 할 일(`Next()`: 공격·졸기·힘 모으기·터지기·도망·회복)과
    껍질·독·얼음·훔친 돈을 들고 있고, 그것을 화면에 옮기는 것은 `SkillUI` 다 (`EnemyAttack`, `EnemyHeal`, `EnemyWait`, `EnemyFlee`, `Afflict`, `EndEnemyTurn`).
    독과 가시로는 죽지 않는다 (1은 남는다). 필드에서만 다른 것(쫄쫄이의 도망, 부릅이의 시야, 쿨쿨이의 걸음)은 `Enemy` 에 있다
  - 겁쟁이(쫄쫄이)는 쫓아오지 않고 나를 보면 도망친다. `IsAware` 가 늘 false 라서 부딪치면 기습이다. 미니맵에서는 노란색이다
  - **새 특징을 만들려면** `EnemyTrait` → 표 → `EnemyTactics`(무엇을 할지)와 `SkillUI`(보여 주기) → `GameBalance` 의 수치 → `balance_sim.py` 의 `KINDS`
  - 에디터에서 한 종류만 나오게 하려면 코드에서 `EnemyKinds.Only = EnemyKinds.Find("쿨쿨이")` (에디터에만 있다)
- 적은 스스로 움직인다 (`Enemy.Update`: 순찰 → 발견 → 추격 → 놓침이나 지침). 추격이 끝나는 길은 둘이다: 안 보인 지 `EnemyChaseTime` 이 지나거나(놓침 "?"),
  보이든 안 보이든 `EnemyChaseLimit` 이 지나거나(지침 "...". `EnemyTiredTime` 동안 쫓지 않다가 돌아선다). 간격·시야·추격 시간은 `GameBalance`의 "필드의 적" 구역.
  `Enemy._canEnemyMove` 가 false 면 멈춘다 (전투·상점·연출 중). 시야 표시는 `EnemySight`. 전투는 플레이어나 적이 움직여 서로 닿았을 때
  `PlayerBehave.BeginEncounter(enemy)` 로 시작하고, 그때 적이 플레이어를 알고 있었으면(`Enemy.IsAware`) 들킨 것(`Caught`), 아니면 기습(`Ambush`)이다.
  칸에서 시작하는 전투는 `BeginEncounter(enemy, Encounter.Challenge / Ambush / Caught)` 로 어떻게 시작했는지를 직접 정한다.
  누가 먼저 때리는지는 기습이면 나, 그 밖에는 `GameBalance.EnemyStrikesFirst(적이 덤볐는지, 적의 이속, 내 이속)` 이 정한다
- 걸음: 한 칸 가는 시간은 `GameBalance.PlayerStep(이속, 동굴인지)`, `EnemyPatrolInterval / EnemyChaseInterval(보스인지, 이속)` 이 정한다. 이속 10 이 기준이고 1마다 5% 빨라진다 (`WalkScale`. 나와 적이 같은 식이다).
  화면이 1초에 몇 장이든 같은 빠르기로 걷도록, 지나친 시간을 다음 칸에서 뺀다 (`PlayerBehave.TryStep`). 씬의 `moveDelay` 는 쓰지 않는다
- 적 한 마리의 능력치는 생성될 때의 적 레벨(`GameManager.FieldLevel`)과 지금의 위험도로 정해진다
- 캐릭터: 번호는 `RunData.character` (지금 판은 `Characters.Current`). 이름·색·설명은 `Characters`, 배율·특성·해금 조건·커맨드의 수치는
  `GameBalance` 의 "캐릭터"·"전용 커맨드" 구역, 얼굴은 `PixelArt.Face(번호)`
  (돌맹은 사용자가 그린 `Assets/Image/Mengue_Player_DolMeng.png` 을 점 그대로 옮긴 것이다. 그림을 고치면 `_faceRows` 도 다시 옮긴다. 선의 색은 `Characters` 가 정한다). 몸은 모두 같은 판이고 얼굴 그림과 선의 색만
  `MaterialPropertyBlock` 으로 바꾼다 (`PlayerBehave.ApplyCharacter`. 재질 에셋은 건드리지 않는다).
  VS 화면(`BattleEffect`)과 인벤토리(`InventoryUI`)의 얼굴도 고른 캐릭터를 따라간다 (맹그만 씬에 있는 원래 그림을 쓴다).
  새 판이면 `Setting.FirstHome` 이 집을 깔지 않은 채 `CharacterSelect` 를 열고 닫힐 때까지 기다린다 (`GameManager.PickPending`. 그동안은 저장하지 않는다).
  고르는 동안(`CharacterSelect.IsPicking`)에는 게임의 시간이 멈춰 있고(`BattleSpeed.Refresh`) 음악도 없다. 고르면 둘째 로딩창 뒤에서 음악을 틀고 집을 깐다.
  그래서 선택 화면의 움직임은 실제 시간으로 한다 (`SetUpdate(true)`, `Time.unscaledDeltaTime`)
- 플레이어 판은 뒤집힌 면(바닥 쪽)이 전투 카메라를 본다. 그 면의 그림이 거꾸로 나오지 않게 시작할 때 메시를 한 벌 복사해
  그 면의 UV 만 돌린다 (`PlayerBehave.TurnBackFace`)
- 콤보(`Combo`)는 저장하지 않는다. 더하고 끊는 곳은 `SkillUI`, 필드에서 시간이 흐르는 곳은 `PlayerBehave` 다
- 전용 커맨드: `SkillUI.UseCommand(slot)` 이 콤보(부자맨은 돈도. `GameManager.CommandPrice`)를 쓰고 `AttackPlan`(배율·타수·방어 무시·회복)을 만들어
  기본 공격과 같은 `PlayerAttack(plan)` 으로 보낸다. 철벽만 때리지 않아서 `PlayerWall` 이 따로 있다.
  다음 적의 차례에 걸리는 것(`_weakenReady`, `_wallReady`)과 폭주(`_frenzyTurns`)는 `SkillUI` 가 들고 있고 전투마다 지운다.
  피해 계산 순서: 기본 피해 → 강강약약 → 치명타 → 커맨드 x 콤보 x 폭주 x 기습 → 한 대마다 ±10% → 미다스.
  맞을 때는 공격 세기 − 방어력 → 독 → 밀치기 → 막기 → ±10%. 회복은 모두 `GameManager.HealByRatio` 를 거친다 (±10%).
  피해나 회복을 새로 만들면 마지막에 `GameBalance.Vary` 를 한 번만 거친다
  **캐릭터나 커맨드를 늘리거나 고치면** `GameBalance`, `Characters` 의 글, `SkillUI.UseCommand`, `balance_sim.py` 를 함께 고친다.
  캐릭터를 늘릴 때는 `PixelArt` 의 얼굴(`_faceRows`, `_faceAccents`. 빠지면 선택 화면에서 예외가 난다)과
  `Profile` 의 해금(`Progress`, 그리고 `Report...` 안의 `Unlock`. 빠지면 영영 잠겨 있다)도 더한다
- 내 차례를 열고 닫는 것은 `SkillUI.SetTurn` 뿐이다. 전투 메뉴는 내 차례에만 마우스와 숫자 키를 받고, 그 밖에는 모두 점선이 된다 (`BattleMenu.SetTurn`. 패링이나 대사를 넘기는 클릭이 단추를 누르지 않게).
  내가 먼저인 전투에서도 버튼은 소개가 끝나고 내 차례가 열릴 때 나온다.
  (씬의 스킬 창 `SkillPanel` 은 쓰지 않고 감춘다. 씬의 단추가 부르는 `SkillUI` 의 메서드는 메뉴의 쪽을 바꾸는 일로 이어진다)
- 전투 진행은 `SkillUI`의 async 메서드 한 줄기다 (플레이어 행동 → 적 차례 → 다음 턴). 턴 여부는 `SkillUI`가 들고 있다.
  **얼마나 기다리는지는 `SkillUI` 맨 위의 "전투의 박자" 에 모여 있다.** 보여 주기만 하는 기다림은 `Rest(초, stop)` 로 쓴다: 클릭이나 Space 로 바로 넘어간다
  (대사가 아직 찍히는 중이면 첫 클릭은 대사를 다 보여 준다). 움직임이 끝나야 하는 기다림(주먹이 닿기까지, 쓰러지는 동안)만 `Waits.Seconds` 다.
  시작하는 연출은 `BattleEffect`(Cover·Slam·Hold·Leave) 와 `BattleCamera.PlayIntro(덮이는 시간, 보스인지)`, 끝나고 돌아가는 시간은 `PlayerBehave.EndBattleSettting`.
  이 값들을 바꾸면 `balance_sim.py` 의 `T_...` 도 맞춘다 (깨는 데 걸리는 시간이 달라진다)
  적의 차례에는 `ParryUI`(고리)가 입력을 받고 결과(Perfect/Good/Miss)에 따라 피해가 정해진다.
  고리의 움직임은 `ParryRing`(그대로·멈칫·갑자기, 그리고 적의 특징: 빠른 고리·도중에 사라지는 고리)이 정하고, 적이 닿는 때는 `ring.duration` 에 맞춘다. 마지막에 줄어드는 시간은 늘 0.34초 이상이다 (더 짧으면 사람이 보고 누를 수 없다)
- 싸우는 중인지는 `PlayerBehave.IsFighting` 으로 본다: 싸움이 시작된 때부터 승부가 날 때까지다 (이긴 뒤의 연출 동안은 false). 싸움을 끝내는 길을 새로 만들면 그 순간에 `SkillUI._decided = true` 로 하고 `PlayLog.EndFight(까닭)` 을 부른다
- 죽음: 체력이 0 이 된 그 순간 `SkillUI` 가 `SaveGame.End()` 로 저장부터 지운다 (쓰러지는 장면에서 꺼도 살아나지 않게) → 쓰러지는 장면과 대사 → `PlayerBehave.PlayerDead()` → `ResultPanel.Open(나를 죽인 적)`.
  결과 화면은 Space 를 받지 않고, 뜬 뒤 0.7초 동안은 아무것도 받지 않는다 (싸움에서 막고 넘기던 키라서 저도 모르게 눌린다). 떠 있는 동안 `INEVENT` 다
- **플레이 기록(`PlayLog`)**: 싸움 하나가 `싸움.csv` 한 줄(누구와, 어떻게 시작했는지, 막은 수와 고리마다 겹치기 몇 밀리초 전에 눌렀는지, 어떻게 끝났는지), 끝난 판 하나가 `한판.csv` 한 줄이다. 판의 합계는 `RunData.stats` 에 세고 결과 화면도 이것을 쓴다.
  사람을 알 수 있는 것은 적지 않고 어디로도 보내지 않는다. 쓰지 못해도(엑셀이 열어 두었거나 막힌 폴더) 게임은 그대로 이어진다. 연습과 시험은 적지 않는다.
  칸을 바꾸면 그동안의 파일은 날짜를 붙인 이름으로 남는다. `play_report.py` 는 칸의 이름으로 읽으므로 이름을 바꾸면 그쪽도 고친다
- 전투 연출: 플레이어 공격은 칼 없이 제자리 점프 → 내려찍기(`BattleActor.JumpSlam`) + `BattleFx` 의 이펙트
  (기본·치명타·아이템 효과마다 다르다)
- **픽셀 이펙트 (`Fx`)**: 조잡한 옛날 게임의 느낌. 규칙 네 가지 — 굵은 픽셀(흐리게 늘리지 않는다), 서서히 사라지지 않는다,
  크기는 계단처럼 바뀐다, 움직이는 그림은 1초에 12장. 화소 하나의 굵기는 `Fx.Pixel`(0.075) 로 맞춘다. 재료는 세 가지다
  - 클립 `Fx.Play(Fx.Clip.X, 위치, 색, 배율, 각도, 바닥에 눕힘)`: `Resources/PixelFx` 의 띠(정사각형 칸이 가로로 늘어선 그림)를 한 번 튼다.
    띠는 밝기 3단계의 단색이고 색은 부를 때 입힌다. 원본은 pixelfx.io 10종 + 00gamedevs.com 4종 (둘 다 MIT. `NOTICE.txt`)
  - 아이콘 `Fx.Icon(PixelArt.X, 위치, 배율)`: 무슨 일인지 알려 주는 작은 그림이 톡 튀어나온다. 어느 카메라에서든 화면에서 같은 크기다
    (`FxIcon` 이 매 프레임 카메라를 보고 크기를 다시 맞춘다. 카메라가 바뀌는 순간에 나와도 커지거나 작아지지 않는다)
  - 조각 `Fx.Chips / Floaters / Bolt / Ring / Stars / Pluses / Dust`: 네모난 픽셀 몇 개, 픽셀 고리·별·십자
  - `BattleFx` 의 이펙트 하나는 **클립 한 장 + 아이콘 + 조각 몇 개**로만 만든다 (고리·불똥·번쩍임을 겹겹이 쌓지 않는다).
    적을 때리는 클립은 몸에 가려지지 않게 카메라 쪽으로 당겨 놓고(`Front`), 캐릭터가 보여야 하는 장면의 클립은 몸을 덮지 않게 뒤에 놓는다
    (`Behind`: 점프·커맨드·회복·보상·쓰러짐·내가 그대로 맞았을 때). 아이콘은 적의 것은 화면 오른쪽·내 것은 왼쪽에 둔다(`Beside`. 머리 위는 숫자 자리).
    앞뒤·좌우는 카메라가 **도착할 자리**를 기준으로 한다 (`BattleCamera.ViewPoint / ViewRight`).
    철벽(`Wall`)은 클립 없이 큰 방패 아이콘이다 (반구 모양 클립은 가까이서 보면 덩어리로 보인다).
    다른 이펙트와 함께 나오는 보조 이펙트(`Midas`, `Poison`, `LifeSteal`, `Thorns`, `Charge`)도 클립 없이 아이콘이나 조각만 쓴다.
    그대로 맞으면 공격의 이름대로 보인다 (`PlayerHit`. 클립·색·아이콘은 `EnemyKinds` 의 표에 있다: 흐헹헹의 "폭발펀치" = 주황 폭발, 뽀스의 "전기찌릿" = 노란 불꽃 + 번개 아이콘 ...)
  - **전투에는 에셋 스토어의 이펙트를 쓰지 않는다.** 실사풍 폭발과 부드러운 빛줄기가 섞이면 그림체가 깨지고 화면을 덮는다
  - 클립을 늘리려면: 띠를 만들어 `Resources/PixelFx` 에 넣고(`Tools/pixelfx_build.py`) → `Fx.Clip` 과 `Fx.ClipFiles` 에 같은 순서로 추가 → `NOTICE.txt` 에 출처.
    그 폴더의 그림은 `PixelFxImport` 가 설정을 맞춘다 (Point, 압축 없음, 밉맵 없음, 크기 그대로. 이 중 하나라도 어긋나면 프레임이 뭉개지거나 밀린다)
  - `Fx.Shape` 의 Dot·Ring·Star·Slash·Plus 도 굵은 픽셀이다 (패링의 가운데 빛 `ParryUI` 가 Dot 을 쓴다. 한 칸 걸러 칠한 원이다. 패링의 고리 둘은 `ParryUI` 가 점으로 직접 찍는다: 크기가 달라져도 선의 굵기가 같고 검은 테두리가 있다).
    Square·Frame 은 바닥 칸의 빛이라 부드러운 그대로다
- `BattleCamera`: 각도는 `Shot`(Wide 어깨 너머 / High 위 / Side 옆 / EnemyFocus / PlayerFocus / Clash 적의 차례) 으로 고른다 (`Cut`, `Blend`).
  `Cut` 은 그 자리에서 카메라를 옮긴다 (바로 뒤에 만드는 이펙트와 글자가 새 화면을 기준으로 놓인다).
  `Blend` 는 미끄러지듯 옮겨 가지만, 가는 길에 캐릭터를 뚫고 지나가거나 보는 쪽이 120도 넘게 돌아가면(쓰러진 적 → 나, 회복한 나 → 어깨 너머)
  `Cut` 처럼 바로 바꾼다. 그대로 미끄러지면 바닥을 내려다보며 화면이 휙 돈다
  가까이 비추는 장면에서는 머리 위가 적의 체력 상자에 가리므로 글자는 몸의 옆(`cam.ViewRight`)에 띄운다.
  전투는 적이 있던 쪽(±x 나 ±z)을 보고 서므로 "화면 오른쪽"에 `Vector3.right` 를 쓰지 않는다
  전투 화면은 위(적의 체력)와 아래(대사·스킬 창)가 UI 로 덮여서, 바라보는 곳이 화면 한가운데가 아니라 **남은 부분(무대)의 가운데**에 오도록
  카메라를 돌린다 (`StageCenterX/Y`). 둘을 함께 보는 각도는 정해 둔 자리에서 `WideDistance` 배만큼 물러나 있다 (캐릭터가 작게, 맵이 넓게).
  한쪽을 가까이 보는 각도는 물러나면 상대가 카메라 앞을 가리므로 따로 잡는다. 각도를 새로 만들거나 UI 배치를 바꾸면 캡처로 구도를 확인한다.
  전투에 들어가면 `Setting.ShowOnlyEnemy(적)` 이 다른 적의 몸을 감추고 `DimFar` 가 어둠(`BattleStage`)을 부른다. 끝나면 `ShowOnlyEnemy(null)` 로 모두 되돌린다
  (적은 꺼지지 않고 보이지만 않는다. 전투 중에는 어차피 움직이지 않는다)
  서 있는 판의 앞면에는 필드의 빛이 닿지 않아서 카메라에 전투용 빛(`BattleLight`)이 붙어 있다
- `Time.timeScale` 은 `BattleSpeed.Refresh()` 만 바꾼다 (멈춤(`RetroDesktop.GameHeld`)과 캐릭터를 고르는 동안 0 → 타격 멈춤 → 전투 속도. 패링 고리가 도는 동안은 전투 속도를 적용하지 않는다)
- `FloatingText` 는 어느 카메라에서 보든 화면에서 같은 크기로 나온다 (`ViewScale`). 크기 값은 "화면 높이의 몇 %"에 가깝다. 늘 검은 테두리를 두른 흰 글자다 (`UiKit.OutlinedFont`. 색을 받지 않는다)
- 게임 오브젝트에 `TextMeshPro` 를 붙이면 그 오브젝트의 `Transform` 이 `RectTransform` 으로 **바뀐다**.
  붙이기 전에 잡아 둔 `transform` 은 파괴된 것이 되므로, 붙인 뒤에 `text.transform` 을 잡는다
- **아이템 (`Gear`)**: 저장되는 것은 번호 하나(`code` = 표의 번호 x 10 + 강화 단계)다. 얻는 곳은 모두 `Gear.Take(run, code)` 를 거친다 (빈 자리면 끼고, 가방이 가득하면 가장 나쁜 것을 판다).
  싸움 밖에서는 `SpecialTiles.GiveGear(player, code)` 를 부르면 그림과 이름, 안내까지 나온다. 낀 것이 바뀌면 `PassiveApply()`.
  특수 능력 28가지는 `GearPower` 이고, 값을 쓰는 곳마다 `GameManager.GearBonus(GearPower.X)` (0.2 = 20%)를 읽는다. 여러 개를 낀 합의 한도는 `GameBalance.GearPowerMax`.
  **능력을 늘리려면**: `GearPower` 의 끝에 더하고(번호는 표에 저장돼 있으니 바꾸지 않는다) → `Gear.txt` 의 `P` 줄과 엑셀 → 효과를 내는 곳 → `balance_sim.py`
- `RandomGacha`: **맹파워 뽑기.** 아직 없는 맹파워 중에서 가중치로 뽑는다(중복 없음). 빈 칸이 있으면 바로 끼고, 없으면 가방으로
- `InventoryUI`: 씬의 `HomeCanvas/HomeImage` 위에 코드로 칸을 만들어 쓴다 (씬에는 칸이 없다). 상점의 가방 단추와 Tab 정보창의 가방 단추가 같은 창을 연다 (`Open(닫힌 뒤에 할 일)`).
  쪽이 둘이다: 아이템(낀 칸 3 + 가방 21칸 + "팔기" 칸)과 맹파워(낀 칸 5 + 21칸). 칸(`ItemSlot`)을 끌어다 놓거나(바꾸기·빼기 포함) 눌러서 끼우고 뺀다. 아이템은 Shift+클릭으로도 판다. 전투 중에는 열리지 않는다.
  지금 낀 것보다 좋은 아이템에는 ▲ 이 붙는다. 보관함의 순서는 `RunData.gearBag`, `RunData.ownedItems` 의 순서다. 빠진 아이템은 `SendToEnd` 로 맨 뒤에 보낸다 (제자리로 돌아가면 나머지가 밀려서 늘 자리가 바뀐다)
- `UiArt`(`Resources/UiArt.asset`): 창과 단추의 테두리(`frame`), 스킬 줄(`skill`), 닫기, 가방, 퀘스트, 스킬의 아이콘. 코드로 만들 때는 단색 상자 대신 이 그림들을 쓴다:
  창은 `UiKit.NewWindow`(테두리 + 바깥의 검은 띠), 단추는 `UiKit.NewButton`(글자와 그림을 안에 넣고 `Collect()`), 닫기는 `UiKit.NewCloseButton`, 그 밖의 상자는 `UiKit.NewFrame`
- **UI 의 흑백 (`InkButton`, `UiKit.Dash`, `UiKit.Stripe`)**: 상태를 색이나 흐림 대신 이렇게 보여 준다
  - 고른 것·마우스를 올린 것·다 한 것: 흰 바탕에 검은 글자 / 지금 쓸 수 없는 것: 점선 테두리 / 방금 잃은 체력, 여기에 넣을 수 있는 칸: 줄무늬
  - 단추의 모습은 `InkButton` 이 정한다 (`Picked`, `Off`, `PickedOnly`. 단추의 옆에 놓인 글자는 `Leave` 로 뺀다). 안의 글자 색도 이것이 맡으므로 다른 곳에서 `color` 를 바꾸지 않는다. 씬의 단추에는 씬이 열릴 때 붙는다 (`InkButton.AttachAll`)
  - 창 뒤를 어둡게 덮지 않는다 (뒤의 단추를 막는 상자는 보이지 않는다). 글자의 중요함은 색이 아니라 크기로 나타낸다
  - 그림 중 가방·공격·회복·방어·닫기·빈 칸은 바탕이 검게 칠해져 있어서 뒤집힌 단추 위에서도 그대로 두고, 느낌표(퀘스트·필살기)는 바탕이 비어 있어서 `InkButton.Add` 로 함께 뒤집는다
  - 색이 남아 있는 것: 아이콘(`UiArt` 의 `...Tint`, `PixelArt`), 캐릭터와 적의 얼굴, 적의 머리 위 표시("!", "?", "..."), 이펙트, 뽑기의 등급 번쩍임, 전투 시작의 VS 줄무늬
  - 무늬는 두 점씩만 쓴다 (한 점씩 번갈아 찍으면 창의 굴곡 때문에 물결무늬가 생긴다)
- 싱글턴: `GameManager.instance`, `PlayerBehave.instance`, `SoundClips.instance`
- **비동기 (UniTask)**: 시간을 두고 이어지는 일은 `async UniTaskVoid`(시작만 하고 둔다. 끝에 `.Forget()`)나 `async UniTask`(끝을 기다린다. `await X(stop)`)로 쓴다. 코루틴(`IEnumerator`, `StartCoroutine`)은 새로 만들지 않는다
  - 기다리기는 `Waits` 로만 한다: `await Waits.Frame(stop)`(다음 프레임), `Waits.Seconds(초, stop)`(게임의 시간), `Waits.RealSeconds(초, stop)`(실제 시간).
    `UniTask.Yield / Delay` 를 바로 부르면 `Update` 앞에서 이어져서 키 입력·카메라와의 순서가 달라진다 (`Waits` 는 코루틴과 같은 `Update` 뒤다)
  - **"그만" 신호(`CancellationToken stop`)를 반드시 넘긴다.** 오브젝트가 사라질 때까지 도는 일은 `destroyCancellationToken`, 도중에 멈추거나 다시 시작하는 일은 `TaskSlot`.
    넘기지 않으면 씬이 바뀐 뒤에도 계속 돌면서 사라진 오브젝트를 건드린다
  - `TaskSlot`: `X(_slot.Begin(this)).Forget()` 은 하던 것을 멈추고 새로 시작, `_slot.Stop()` 은 그만두기, 일의 끝에서 `_slot.End(stop)`. 도는 중인지는 `_slot.IsRunning`.
    쓰는 곳: 대사 찍기(`SkillUI`, `StoreUI`), 배경음·들려주기(`SoundClips`), 코인 놓기(`Setting`), 전투 소개(`PlayerBehave`), 부팅·로딩·제목(`RetroDesktop`), 번쩍임(`BattleCamera`, `ActiveEffect`)
  - 코루틴과 다른 점: **오브젝트를 꺼도(`SetActive(false)`) 멈추지 않는다.** 꺼질 때 멈춰야 하면 `OnDisable` 에서 `Stop()` (`ActiveEffect` 가 그렇다)
- 배경음은 `SoundClips.PlayFieldBgm()` / `PlayStoreBgm()` / `PlayBattleBgm()` / `PlayBossBattleBgm()`으로만 바꾼다.
  **집과 동굴은 음악이 다르다**: 씬의 `SoundClips` 에 있는 `_homeSound`(집)와 `_caveSound`(동굴). 여러 곡을 넣으면 한 곡씩 골라 튼다 (같은 곡이 잇달아 나오지 않는다).
  `PlayFieldBgm` 은 지금 있는 곳의 음악을 튼다 (전투가 끝났을 때, 상점에서 나올 때). 계단을 쓰면 `FadeOutBgm` 으로 잦아들고, 도착하면 `EnterField(동굴인가)` 가 새 음악을 튼다. 새 판의 첫 음악은 캐릭터를 고른 뒤 `Setting.FirstHome` 이 튼다.
  두 칸이 비어 있으면 2022년의 음악(`_backgroundSound` 의 0·1 은 동굴, 2·3 은 집)을 쓴다
  음악은 사용자가 직접 만든다 (2027-01). 뽑기의 두구두구(`_backgroundSound[4]` 좋은 등급, `[5]` 보통)도 음악 쪽이다
- **효과음은 `SoundClips.Play(Sfx.이름)` 으로만 낸다** (정적 메서드. 뒤의 두 값은 표의 크기·높이에 곱한다). 게임 씬이 아니거나 멈춰 있으면 아무 일도 하지 않는다.
  무슨 소리가 나는지는 코드가 아니라 효과음 표(`SfxBank`)에 있다: 클립, 크기, 높이, 높이의 흔들림, 앞을 건너뛰는 시간(타격에 맞추려고)
  - 바탕화면의 소리(번호 90 이상)는 `RetroDesktop.PlaySound` 가 낸다. 믹서를 거치지 않고, 게임이 멈춰 있어도 난다.
    **로딩창이 덮이는 순간의 소리는 이쪽으로 낸다** (`Sfx.Confirm`. `SoundClips` 로 내면 로딩이 끝난 뒤에야 나머지가 들린다)
  - 소리를 늘리려면: `Sfx` 에 이름을 더하고(이미 있는 번호는 표에 저장돼 있으니 바꾸지 않는다) → `SfxBankEditor.Defaults` 에 한 줄 → `SfxBankEditor.Fill(false)` (`MengueSetup.RunAll` 이 부른다. 표에 없는 것만 채운다) → 부를 곳에서 `Play`
  - 표의 크기는 귀에 들리는 세기(A 가중)를 재서 맞춘 값이다. 게임 안의 기준 크기는 씬의 `_effectAudio.volume`(0.16), 바탕화면은 `RetroDesktop.SoundVolume`(0.4)
  - 씬의 단추 20여 개는 `SoundClips.EffectSound(1)` 을 부른다. 번호와 상관없이 `Sfx.Click` 이 난다
- "한 프레임에 한 칸"씩 진행하는 연출은 `Pace`로 60프레임 속도에 고정돼 있다
- DOTween 트윈에는 `SetLink(gameObject)`를 붙인다 (오브젝트가 사라지면 트윈도 정리되게)
- 전투 화면의 배경 하늘은 `BattleCamera.battleSkybox`(`Assets/Mat/SkyBox`)를 그 카메라에만 씌운 것이다. 보스전은 더 붉고 밝다

## 편의 기능 (`Assets/Script/System/`)
씬 파일에는 아무것도 없다. 전부 실행 중에 코드로 만들어진다.

- `GameSystem`: 게임을 켤 때 자동 생성되는 공용 오브젝트 `__GameSystem` (DontDestroyOnLoad). 일시정지 메뉴, 씬이 열릴 때마다 바탕화면에 알리기(`RetroDesktop.OnSceneLoaded`), 종료 시 저장.
  일시정지 메뉴 밖에서는 UI 선택을 매 프레임 풀어서 Space·Enter가 방금 누른 버튼을 다시 누르지 않게 한다
- `GamePrefs`: PlayerPrefs 래퍼 (접두어 `Mengue.`). `PlayerPrefs`를 직접 쓰지 말고 여기에 키를 추가해서 쓴다
- `GameInput`: Esc 한 번이 한 프레임에 두 가지 일을 하지 않게 한다.
  우선순위: 설정 닫기·인벤토리 닫기·상점 나가기 → 연출 건너뛰기(`Update`) → 일시정지(`LateUpdate`)
- `PauseMenu`: 일시정지 메뉴이자 설정 창 (소리, 게임 창 화면 가득, 모니터 전체화면·해상도, 전투 속도). **바탕화면의 다른 창과 같은 회색 창이다** (`RetroDesktop.Open` 으로 연다).
  Esc 로도, 바탕화면의 "설정" 아이콘과 시작 메뉴로도 열린다. 게임 중에는 제목이 "일시정지", 아니면 "설정"이다. 상점·인벤토리에서는 Esc 로 열리지 않는다.
  게임 창이 화면을 가득 채웠을 때도 그 위에 똑같이 뜬다. 줄의 모양은 `RetroKit` 의 것만 쓴다
  - `PauseMenu.IsOpen` 은 "게임이 키를 받으면 안 된다"는 뜻이다: 설정 창이 떠 있거나(`IsShown`) **게임 창이 아닌 곳을 보고 있어서 게임이 멈췄을 때**(`RetroDesktop.GameHeld`) true.
    설정 창이 키보드를 받고 있는지는 `HasFocus` 다
  "계속하기"와 "게임 종료"를 누르면 그 프레임의 `LateUpdate` 에서 닫힌다 (`RequestClose`). 버튼의 콜백은 다른 `Update` 보다 먼저 불리므로,
  그 자리에서 `Close()` 하면 방금 누른 Enter·Space 가 같은 프레임에 뒤쪽 화면까지 누른다 (캐릭터가 확정되고 예전 저장이 덮인다)
  키 입력을 읽는 `Update`를 새로 만들면 맨 위에 `if (PauseMenu.IsOpen) return;`을 넣는다
- `BattleSpeed`: 전투 속도 x1 / x1.5 / x2 (일시정지 메뉴에서 바꾸고 저장된다). 전투 중에만 `Time.timeScale`에 적용된다
- `DisplaySettings`: 모니터의 전체화면·해상도(16:9)·수직동기화. 저장된 값이 있을 때만 적용한다. 게임 창을 화면 가득 키우는 것(`GamePrefs.GameFull`, □·F11)과는 다른 것이다
- `SoundSettings`: 배경음·효과음 크기. 8칸, 한 칸에 5dB, 0칸이면 완전히 끈다(-80dB). 설정 창이 쓰고, 바꿀 때마다 저장한다. MainGame 의 소리는 믹서로(`SettingUI.Start` 가 믹서를 넘긴다), 믹서를 거치지 않는 Start 씬의 소리는 `Gain` 을 곱해서 맞춘다.
  일시정지 중에는 소리가 모두 멈춰 있어서, 바꾼 크기는 멈추지 않는 소리를 따로 내서 들려준다 (`SoundClips.PlaySample`, 시작 화면은 `RetroDesktop.PlaySample`).
  일시정지 중에 보통 소리를 내면 메뉴를 닫는 순간 한꺼번에 나므로 `SoundClips.Play` 는 멈춘 동안의 것을 버린다
- 바탕화면(`RetroDesktop`, `__RetroDesktop`): 처음 열린 씬에서 만들어지고 **씬이 바뀌어도 사라지지 않는다** (DontDestroyOnLoad). 그래서 `RetroDesktop.Instance` 는 늘 있다.
  게임이 돌고 있는지는 `IsRunning`, 게임이 키보드·마우스를 받는지는 `IsPlaying`, 게임이 화면을 가득 채워 바탕화면이 안 보이는지는 `IsCovered` 로 본다
  - 씬의 흐름은 그대로다: `SceneManager.LoadScene` 으로 씬이 바뀌면 `OnSceneLoaded` 가 새 씬의 카메라를 게임 창에 잇는다 (`EnterGame`), Start 로 돌아오면 바탕화면으로 (`EnterStart`)
  - 로딩창(`LoadingScreen`): 캐릭터가 뛰고 "로딩 중" 과 막대가 나온다. 늘 게임 창 안에 뜬다 (`PlaceLoading`).
    띄울 때마다 새로 만든다 (`NewLoading`. 하나를 돌려쓰면 게임 창을 닫았다 연 뒤로 그려지지 않는다).
    새 게임·이어하기·죽음(`Restart`)은 `LoadGame` 이 씬을 읽고, 캐릭터를 고른 뒤(`CharacterSelect.Confirm`)에는 `ShowLoading` 으로 덮기만 한다.
    떠 있는 동안(`RetroDesktop.IsLoading`) 게임은 멈춰 있고(`timeScale` 0) 키와 클릭을 받지 않는다. 그래서 **로딩창 뒤에서 준비하는 일은 시간을 기다리면 안 된다** (`Waits.Seconds` 가 끝나지 않는다. `Waits.Frame` 만 쓴다).
    걷히기 전에 모든 것이 제자리에 있어야 한다 (필드 카메라도 이때는 미끄러지지 않는다)
  - 게임을 끝내는 길은 `LeaveGame()` 하나다 (창의 X. 엔딩의 단추는 `GoHome`). 물어보고 저장한 뒤 바탕화면으로 간다. 엔딩에서는 묻지 않고 시작 메뉴로 간다
  - 멈추기: 게임 창이 아닌 곳에 초점이 가면 그 자리에서 멈추고(`Hold`), 다시 돌리는 것은 `LateUpdate` 에서만 한다 (창을 닫은 Enter 나 게임 창을 누른 클릭을 같은 프레임에 게임이 또 받지 않게).
    제목 줄을 잡고 있는 동안에도 멈춘다
  - MainGame 의 위쪽에는 2022년의 제목 줄("명령 프롬프트")이 그려져 있다. 늘 잘라 낸다(`GameBar`). 화면 가득일 때도 제목 줄은 MENGUE.exe 창의 것 그대로다 (사용자가 바뀌는 것을 싫어했다. 되돌리지 말 것)
  - 바탕화면은 렌즈 왜곡으로 휘어 보이므로 마우스 좌표를 편다 (`Straighten` → 씬마다 입력 모듈에 `CurvedInput`). 게임 코드에서 마우스 자리가 필요하면 `Input.mousePosition` 대신
    `EventSystem.current.currentInputModule.input.mousePosition` 을 쓴다
  - 창을 더하려면 `Open(id, 제목, 아이콘, 크기, 자리, out window)` 이 true 일 때 `window.body` 에 내용을 놓는다. 게임 위에도 떠야 하는 창은 `overGame: true`.
    게임을 멈춘 채로도 움직여야 하므로 바탕화면의 움직임은 실제 시간(`Time.unscaledDeltaTime`)으로 한다
  - 에디터에서 MainGame 씬을 바로 플레이하면 바탕화면을 거치지 않고 화면 가득으로 시작한다 (F11 로 창)
- 시작 화면: 부팅 글자 → 로고 → 바탕화면 → MENGUE.exe 창의 시작 메뉴. Start 씬에 있던 2022년의 시작 화면은 실행 중에만 끈다 (씬 파일은 그대로다).
  그림은 단색 상자의 도드라진 테두리와 `PixelArt` 아이콘뿐이고, **실제 Windows 의 로고·배경·소리·이름은 쓰지 않는다** (가짜 이름 "MENG OS 98").
  부팅은 아무 키나 누르면 건너뛴다. 한 번 본 뒤(`GamePrefs.BootSeen`)에는 빠르게 지나가고, 게임에서 돌아왔을 때는 켜져 있던 바탕화면이 그대로 이어진다.
  저장이 있을 때 새 게임을 고르면 지워도 되는지 묻는다. 새로 풀린 캐릭터는 게임 창 아래의 기록 줄에 NEW 로 나온다
  (클리어로 풀린 것은 바로 엔딩으로 넘어가서 게임 안의 안내를 볼 수 없다). 화면 가장자리의 색 번짐과 어둠은 이 화면에서만 줄인다 (후처리 프로필의 복사본).
  아이콘은 한 번 누르면 골라지고, 0.5초 안에 한 번 더 누르면 열린다 (`ClickIcon`). 빈 바탕을 누르면 고른 것이 풀린다 (`_selectedIcon` = -1).
  열린 직후의 셋째 클릭은 아무 일도 하지 않는다 (`IsSecondClick`. 시작 메뉴의 줄을 두 번 누르면
  둘째 클릭은 메뉴가 닫힌 자리의 아이콘에 떨어진다). 바탕화면에서 누르면 열리는 것을 더하면 `MarkOpened()` 를 부른다
  메뉴의 줄은 마우스가 **움직일 때만** 골라진다 (멈춰 있는 마우스 밑에 창이 나타나는 것만으로 "예"가 골라지지 않게)
- 연출 건너뛰기(Esc): `RetroDesktop.SkipBoot()`, `PlayerBehave.SkipBattleIntro()` + `BattleEffect.Skip()`
- 대사 즉시 완성(클릭): `SkillUI.CompleteTyping()`, `StoreUI.CompleteTyping()`
- 버튼 반응: `UiJuice` (마우스를 올리면 커지고 소리, 누르면 눌림). 씬이 열릴 때 모든 `Button` 에 붙는다 (`UiJuice.AttachAll`).
  코드로 버튼을 만들면 `UiJuice.Attach(button)` 을 부른다. 자기가 만든 크기 트윈만 끈다
  (`transform.DOKill()` 로 끄면 그 버튼을 옮기는 움직임까지 멈춰서, 마우스가 벗어나는 순간 버튼이 중간에 선다)
- 상점 미리 보기: 버튼에 마우스를 올리면 사기 전의 효과가 말풍선에 나온다 (`StoreUI.UpgradeHint/SkillHint`). Shift+클릭은 스킬 가득 채우기
- Tab 정보창(`StateUI`, 씬의 `StateBackGround`): 접힌 채로 시작하고 Tab 으로만 여닫는다. 게임 화면의 왼쪽 끝과 위아래에 빈틈없이 붙는다 (`OpenX`, `Height`).
  체력·공격력·방어력·이속, 공격·회복 스킬의 수, 끼고 있는 아이템 세 칸(옆에 올려 주는 능력치)과 맹파워 다섯 칸만 보인다. 마우스를 올리면 무엇인지 아래에 나온다.
  씬의 오브젝트를 `StateUI.BuildPanel` 이 실행 중에 다시 놓고 모자란 것을 더한다 (씬에서 옮겨도 소용없다). 값은 열려 있는 동안 매 프레임 `GameManager.Run` 에서 읽는다.
  공격력은 지금 이 순간의 값(`GameManager.AttackNow`)이라 파괴하는 자는 체력에 따라 바뀐다.
  전투·이벤트·상점이 시작되면 저절로 닫히고, 전투 중에는 다시 열 수 있다 (상점·이벤트에서는 열리지 않는다). 열려 있는 동안(`StateUI.IsPanelOpen`)
  적의 체력 상자는 창의 오른쪽으로 비켜난다. 전투 창과 겹쳐도 마우스를 받게 `StateCanvas` 의 순서를 실행 중에 1 로 올린다 (전투 창은 0)
  `StateUI.ShowInfo(text)`는 오른쪽 위 안내 문구 (캐릭터가 풀린 것도 여기로 알린다). 겹치면 먼저 온 것부터 차례로 보여 준다. 도착한 곳의 이름은 `ShowPlace` 로 낸다 (아직 안 나온 지난 층의 이름을 밀어낸다)
  (자리는 늘 미니맵 바로 아래. 미니맵의 크기가 바뀌면 `PlaceInfo` 가 따라 내린다)
- 캐릭터 선택(`CharacterSelect`): 가운데 카드 한 장을 화살표·점·A/D·방향키로 넘기고 Play·E·Enter·Space 로 시작. 잠긴 캐릭터는 카드가 점선이 되고 얼굴의 색이 빠지며(`PixelArt.PaleFace`), 특성 자리에 조건과 진행이 보이고 시작할 수 없다.
  Back 은 묻지 않고 시작 메뉴로 (`RetroDesktop.BackToMenu`). 이름 아래의 한 줄 설명은 `Characters` 의 `_titles` 다 (사용자가 기획표에 써서 준다)
- 전투 메뉴(`BattleMenu`, `SkillUI` 가 만든다): 위의 띠(내 얼굴, 체력, 콤보)와 쪽 하나(스킬 / 적 정보), 오른쪽의 단추 셋 (씬의 것을 다시 놓은 것이다).
  스킬 줄에는 이름과 개수(전용기는 드는 콤보, 아직이면 "잠김")만 있다. 우클릭하면 `Explain` 이 대사 칸에 말로 설명한다 (전용기의 글은 `Characters.CommandText`. 수치를 쓰지 않는다).
  적 정보에는 능력치 넷과 이기면 버는 돈만 있다
- 체력 막대는 `HpBar` (사용자가 그린 막대 `UiArt.gauge` 안이 흰색으로 찬다. 깎이면 그만큼 줄무늬로 남았다 줄고 흔들린다, 차면 부푼다, 30% 아래면 깜빡인다). 값만 `Set(value, max)` 로 알려 주면 된다.
  전투 중 적의 체력은 화면 위 가운데의 `EnemyHpBox` (전투 화면이 열릴 때 띄우고, 전투가 끝나면 스스로 내려간다)
- 미니맵(`Minimap`, 오른쪽 위): 나를 가운데에 둔다 (집은 집 전체). 평소에는 11x11칸(`SmallView`)만 작게 보이고, Tab 창이 열려 있는 동안 17x17칸(`LargeView`)으로 커지면서
  아래에 그림마다의 이름이 나온다 (2027-01 사용자의 요청. 이름은 Tab 을 눌렀을 때만). 한 칸이 7x7 점이고 점 하나가 `UiKit.Dot` 이며 종류마다 그림이 다르다 (`...Art`).
  상점은 집에 깔린 상점 칸(`Mengue_ShopBlock.png`, 사용자가 그린 쇼핑백)과 같은 모양이다. 그 재질(`StoreBlock.mat`)은 그림이 바로 서도록 180도 돌려 두었다 (타일링 −1).
  0.1초마다, 그리고 내가 칸을 넘을 때 다시 그리고 그 사이는 `uvRect` 로 민다. 지도 밖의 계단(집 그림)·아래층 계단·보스 칸은 가장자리에 표시한다. 나를 본 적은 깜빡인다.
  칸의 종류를 늘리면 `BlockArt` 와 범례(`NewLegend`)를 함께 고친다. 잠긴 건물은 하얀 자물쇠다.
  걸어 다닐 때만 보인다. 그 아래가 오른쪽 위 안내 문구(`StateUI.ShowInfo`) 자리다 — `Minimap.Bottom` 이 지금의 아랫변이다
- `Minimap`, `ChoicePanel`, `ListPanel`, `BookPanel`, `QuestPanel`, `ResultPanel`, `CharacterSelect` 는 `StateUI.Awake` 가 만든다. 캔버스가 화면 카메라 방식이라 위치는 **앵커로** 잡는다
  (`Awake` 때는 캔버스 크기가 아직 정해지지 않아서, 캔버스 높이로 계산한 좌표는 어긋난다)
- **UI 의 점 크기는 하나다** (2027-01 사용자의 요청: Pixels Per Unit 64 로 통일). UI 그림은 모두 PPU 64 로 들여오고, 게임의 캔버스는 실행 중에 기준을 192 로 맞춘다
  (`UiKit.UnifyDots`, 씬이 열릴 때마다) → 그림의 점 하나가 화면 기준(1920x1080) 3칸(`UiKit.Dot`)이다. 테두리·줄의 굵기도 `UiKit.Dot` 을 쓰고,
  그림의 크기는 점 수의 3배(작은 아이콘)나 6배(`UiKit.BigDot`, 큰 그림)로 정한다 (`UiKit.SizeByDots`). 어중간한 크기로 늘리면 점의 굵기가 들쭉날쭉해진다.
  새 그림을 넣으면 에디터 메뉴 "UI 그림의 픽셀 크기 맞추기 (PPU 64)" 를 누른다
- 상점과 뽑기의 글씨 크기·그림 크기는 씬이 아니라 코드가 정한다 (`StoreUI.StyleScreen`, `RandomGacha.Awake`).
  상점의 이속 칸은 씬에 없다. `StoreUI.AddSpeedPanel` 이 방어력 칸을 베껴 만들고 여섯 칸을 다시 나란히 놓는다 (순서는 `_panelOrder`).
  그 그림은 사용자가 아직 그리지 않아서 코드로 찍은 장화(`PixelArt.BootUp`)가 나온다. 그린 그림은 `UiArt` 의 `speed` 칸에 끼운다
- 코드로 UI 를 만들 때는 `UiKit` (상자, 글자, 배치), 작은 픽셀 아이콘은 `PixelArt.Make` (글자로 그린 그림 → 스프라이트)
- 글꼴은 한글이 모두 든 `Sam3KRFont SDF` 를 쓴다 (`UiKit.Font`). 씬의 글자 여덟 개는 글자를 80여 개만 담는 `Sam3KRFont SDF 1`(동적 폰트)을 쓴다.
  거기에 실행 중에 새 글을 넣으면 없는 글자가 컴퓨터의 기본 글꼴로 나와서 한 줄에 두 글꼴이 섞이고 줄 높이도 달라진다.
  글을 바꿔 넣는 글자는 `UiKit.UseGameFont(text)` 를 먼저 부른다 (인벤토리의 이름·능력치, 오른쪽 위 안내 문구)
- 한글은 낱말 사이(빈칸)에서만 줄이 바뀐다 ("없습 / 니다" 처럼 끊기지 않게). `GameSystem.Boot` 이 TMP 의 `useModernHangulLineBreakingRules` 를 실행 중에 켠다 (`TMP Settings` 에셋은 그대로다)
- 돈은 `$1,234` 로 쓴다 (기호가 앞, 세 자리마다 쉼표. 전각 기호 `＄` 는 게임 글꼴에 없다). 전투의 대사만 2022년의 글대로 "1234원" 이다
- `EventTrigger` 를 붙인 상자 안에 단추를 두면, 누른 채 마우스가 10픽셀 넘게 움직였을 때 클릭이 취소된다 (부모가 끌기를 대신 받는다).
  단추에도 `EventTrigger` 를 붙이면 괜찮다 (`RetroDesktop.KeepClick`)
- 이동 키: 여러 방향키를 함께 누르면 가장 나중에 누른 쪽으로 간다. 그쪽이 벽이면 함께 누른 다른 쪽으로 간다.
  짧게 눌렀다 뗀 키도 0.16초 동안 기억해 한 칸 간다 (`PlayerBehave.TrackMoveKeys / PickMoveKeys`)
- 자동 저장·이어하기: `SaveGame` (`RunData` → JSON → `GamePrefs`)
  - 저장: 집·동굴에 도착했을 때, 상점에서 나올 때, 시험을 보거나 아이템을 두드리거나 오락실에서 나올 때, 맹파워를 뽑았을 때, 가방을 닫을 때, 전투가 시작될 때와 끝났을 때, 게임을 끌 때
  - 싸우는 중의 저장에는 그때 도망치면 잃을 돈(`RunData.fleeCost`)이 함께 적힌다. `SaveGame.Load` 가 그만큼 뺀 판을 돌려주고(`quitLoss`), 시작 메뉴에도 뺀 돈이 나온다
  - 삭제: 죽은 그 순간, 클리어했을 때 (`SaveGame.End`. `SaveGame.Suspended`가 true인 동안에는 다시 저장하지 않는다). 캐릭터 기록(`Profile`)은 지우지 않는다
  - 맵 위의 위치는 저장하지 않는다. 이어하면 집에서 시작한다
  - 저장 키는 `Mengue.save.remake`. 원본 보존 브랜치와 PlayerPrefs 위치(회사·제품 이름)가 같아서, 서로의 저장을 덮어쓰지 않게 키를 따로 쓴다.
    화면·볼륨 설정 키는 두 브랜치가 함께 쓴다. 캐릭터 해금·숙련은 `Mengue.profile.remake` 에 따로 저장한다
  - **진행에 영향을 주는 값을 새로 만들면** `RunData`에 필드를 추가하고(`IsValid`도 확인) `SaveGame.Version`을 올린다
  - 지금 버전은 9 (싸우다 끄면 도망친 것으로 치기, 판의 합계). 8 로 저장된 진행은 싸우는 중이 아니었던 것으로 이어받고, 7 로 저장된 진행은 시험을 하나도 보지 않은 것으로 이어받고, 6 으로 저장된 진행은 지하 1층까지 간 것으로 이어받고 (가진 돈을 가장 많았던 돈으로 본다), 5 로 저장된 진행은 빈 아이템 가방으로 이어받고 (예전의 "아이템" 은 그대로 맹파워가 된다), 4 로 저장된 진행은 이속 강화 0단계로 이어받고, 3 으로 저장된 진행은 맹그로 이어받고, 2 는 퀘스트도 비운 채 이어받아 시작할 때 `Quests.Fill` 이 채운다

## 에디터 메뉴 "Mengue" (`Assets/Script/Editor/MengueSetup.cs`)
- `MainGame 씬 연결 맞추기`: 스크립트 사이의 참조, 프리팹, 전투 배경 재질 등을 씬에 연결하고 저장한다 (여러 번 실행해도 같다).
  집과 동굴의 음악은 비어 있을 때만 넣는다 (직접 바꾼 음악은 그대로 둔다)
- `밸런스 수치를 기본값으로`: `Assets/So`의 세 에셋을 코드에 적힌 기본값으로 되돌린다
- `저장된 진행 상황 지우기`: 한 판의 저장만 지운다 (캐릭터 해금·숙련, 집의 건물, 도감은 남는다)
- `캐릭터, 필살기, 집의 건물 모두 열기 (시험용)`, `캐릭터 기록 지우기`: 캐릭터 7명과 집의 건물을 바로 시험해 볼 때 쓴다 (`Profile`. 에디터에만 있다)
- `지금 판의 동굴 층 모두 열기 (시험용, 플레이 중에)`: 지하 5층까지 바로 가 볼 때 쓴다 (플레이 중에만 눌린다)
- `플레이 기록 폴더 열기`: 싸움.csv 와 한판.csv 가 쌓이는 폴더를 탐색기로 연다
- `효과음 표를 기본값으로`: `Assets/Resources/SfxBank.asset` 을 처음 고른 소리와 크기로 되돌린다 (직접 바꿔 끼운 것이 사라지므로 묻는다). `SfxBankEditor.cs` 에 있다
- `UI 그림의 픽셀 크기 맞추기 (PPU 64)`: `Assets/Image` 의 그림을 모두 Pixels Per Unit 64 로 맞춘다 (여러 번 실행해도 같다)
- `UI 글씨 한 단계 작게 / 크게 (MainGame)`: MainGame 씬의 모든 UI 글씨 크기에 x0.86 (또는 그 반대)을 곱하고 저장한다 (상점·뽑기·전투 메뉴·정보창·인벤토리의 글씨는 코드가 정하므로 바뀌지 않는다).
  **누를 때마다 한 단계씩 더 바뀐다** (여러 번 실행해도 같은 메뉴가 아니다). 전투 시작의 VS 글자는 빼고 바꾼다
- 배치 모드에서는 `-executeMethod MengueSetup.RunAll` (위의 "씬 연결"과 "밸런스 기본값"을 함께 실행하고, 효과음 표에 없는 줄과 그림 표(`UiArt.asset`)의 빈 칸을 채운다)
- "씬 연결"은 코드로 만든 재질이 빌드에서도 나오게 하는 셰이더 목록
  (`ProjectSettings/GraphicsSettings.asset` 의 Always Included Shaders 에 `Mengue/Particles/...`)도 맞춘다

## 밸런스
공식은 `GameBalance.cs`, 처음 값·성장 값은 `MengueSetup.ApplyDefaultBalance()`가 원본이다. 아래는 요약.

| 항목 | 값 |
|---|---|
| 시작 | 돈 $30, 공격력 3, 체력 20, 방어력 3, 이속 10, 공격 스킬 10개, 회복 스킬 2개 |
| 강화 (1단계마다) | 공격력 +2, 체력 +10, 방어력 +1, 돈가치 +1, 이속 +1 |
| 강화 값 | 공격·체력·방어 $10 에서 시작해 단계마다 x1.24 / 적 레벨 $15 에서 x1.35 / 돈가치 $20 에서 x1.5 / 이속 $15 에서 x1.6 (둘은 최대 30단계) |
| 일반 적 (Lv.L) | 체력 10+6.5L, 공격력 5+2.8L, 방어력 0.75L, 보상 $10 x 1.22^L |
| 보스 (Lv.L) | 체력 26+9.5L, 공격력 7+3.3L, 방어력 2+0.75L, 보상 $80 x 1.22^L, 체력 1/3 아래에서 15% 회복(2번까지) |
| 패링 | 닿기 0.035초 전 ~ 0.015초 뒤 = 완벽(피해 0), 0.12초 전부터 = 막기(피해 60%), 그 밖 = 실패. 고리 0.75~1.25초이고 적의 레벨마다 1.5%씩 빨라진다(1.35배까지, 보스는 x1.1 더, 0.6초보다 짧아지지 않는다) |
| 고리의 움직임 | 멈칫: 일반 15%+레벨마다 3%(최대 35%), 보스 40%. 반에서 0.18~0.5초 멈춘다 / 갑자기 빨라짐: 일반 레벨마다 4%(최대 30%), 보스 30% / 나머지는 그대로 |
| 철벽의 반격 | 내 기본 공격 피해의 60% (돌맹만) |
| 흔들림 | 모든 피해와 회복 ±10%. 소수점 아래는 확률로 올리거나 버려서 평균은 그대로다 |
| 이속 | 나 10, 일반 적 10+0.4L, 보스 8+0.4L. 1마다 걷는 빠르기 +5%. 이속 10 이면 나는 동굴에서 0.22초/칸 (이속이 생기기 전에는 약 0.15초), 집에서는 늘 0.14초/칸. 이속이 높은 쪽이 먼저 때린다 (같으면 먼저 덤빈 쪽, 기습은 늘 나). 값이 x1.6 씩 비싸져서 적의 레벨 2~3마다 한 번 사면 뒤지지 않는다 |
| 층 | 2층 $300 / 3층 $2,000 + 보스 1 / 4층 $12,000 + 보스 2 / 5층 $80,000 + 보스 3 (돈은 이번 판에 한 번에 가지고 있던 가장 큰 돈, 보스는 이번 판에 잡은 수). 한 층마다 적의 레벨 +2, 버는 돈(적·코인·상자·이벤트) +30%. 아래층 계단은 처음 자리에서 14칸 넘게 떨어져 있다 |
| 필드의 적 | 일반 적 11마리에서 시작 (적 레벨 7마다 +1). 보스는 보스 칸에서만 나온다. 이속이 10일 때 순찰 0.93초/칸(보스 1.2), 추격 0.27초/칸(보스 0.36), 시야 3칸·양옆 1칸(보스 4칸), 발견 뒤 0.5초 움찔, 놓친 뒤 1.5초 더 쫓음. 보여도 3.5초(레벨 0 이면 약 13칸) 쫓으면 지쳐서 3초 쉰다 |
| 피해 | 내 공격 = 공격력 − 적 방어력 (최소 공격력의 15%) / 적 공격 = 공격력 x 1.05 (보스 1.15) − 내 방어력 (최소 10%, 보스 15%) |
| 스킬 | 가질 수 있는 수: 공격 14개(가방 24개), **회복 5개(가방 8개)**. 회복 스킬 = 최대 체력의 25%, 상점의 체력 회복 = 35%, 이벤트의 물약 = 25%, 흡혈 = 준 피해의 15% |
| 값 (적 보상 기준) | 공격 스킬 6%, 회복 스킬 30%, 체력 회복 100% |
| 코인 | 3.4초마다 1개(골드러쉬 1.4초), 한 층에 180개(골드러쉬 300개)까지. 층을 옮기면 사라진다. 값 = 돈가치 x 적 보상의 8%. 크기는 값이 10배가 될 때마다 같은 만큼 커진다 ($1 0.35배, $10 0.57, $100 0.78, $1,000 이상 1배) |
| 방어력 | 시작 3, 단계마다 +1 이 알맞다 (공격력 +2 의 절반, 체력 +10 과 같은 값어치). 같은 레벨의 일반 적에게 맞으면 최대 체력의 17~19% (약 5~6번 버틴다. 레벨 0 은 10%). +2 로 올리면 10번을 버텨서 체력 강화를 살 까닭이 없어진다 |
| 맹파워 뽑기 | $20,000 에서 시작해 뽑을 때마다 x1.25 (20종, 중복 없음) |
| 아이템 | 일반 적 35%, 보스 100%, 상자 17%. 단계 = 1 + 적의 레벨 / 4 에서 −1(25%) / 0(60%) / +1(15%), 보스는 +1 더. 파는 값 = 그 단계의 적이 주는 돈의 40%. 가방 21칸. 능력치와 특수 능력의 크기는 단계를 따라 커진다 (`Gear.txt`) |
| 특수 능력의 한도 | 할인 40%, 행운 90%, 방어 무시 80%, 피하기 30%, 막기 80%, 보스에게 덜 아픔 75%, 빨리 지치게 70%, 도망 90% (낀 셋의 합이 이보다 커지지 않는다) |
| 도망 | 가진 돈의 1/3 (신속함 1/12) |
| 위험도 | 일반 적 +1, 보스 +2 (최대 5). 1마다 일반 적의 체력·공격력 +10%, 적·상자·이벤트의 돈 +15%. 보스는 강해지지 않는다. 집에 가면 0 |
| 보스 칸 | 위험도 2부터, 6초 뒤 나타나 60초 동안 있다. 사라지거나 잡은 뒤 45초가 지나면 다시. 버틸 수 있는 피해가 맞을 피해의 1.2배에 못 미치면 "지금은 너무 세다", 공격 스킬이 드는 수의 70%에 못 미치면 "공격 스킬이 모자라다" |
| 특수 칸 | 상자 5 · 행운 2 · 이벤트 4. 빈자리는 40초마다 하나씩 다시 생긴다 (플레이어에게서 6칸 이상 떨어진 곳) |
| 상자 | 돈 46% (적 보상 x0.7) / 큰돈 8% (x2) / 공격 스킬 3개 17% / 회복 스킬 1개 12% / 아이템 17%. 스킬이 가득이면 돈. 지하 2층부터는 12% 가 상자가 아니라 꿀꺽이 (잡으면 아이템을 꼭 떨어뜨린다) |
| 이벤트 | 돈은 적 보상의 0.3 / 0.6 / 1 / 1.5배, 사는 값은 0.6배 (아이템 1.5배, 좋은 아이템 3.5배), 다치면 최대 체력의 12%나 30%, 나으면 25%나 50%. 이속으로 겨루는 것은 50% + (내 이속 − 그 층 적의 이속) x 6% (20~90%) |
| 행운 | 대박 12% (x2.5) / 돈 30% (x0.9) / 체력 절반 20% / 꽝 18% / 가진 돈 −12% 12% / 체력 −25% 8% |
| 퀘스트 | 3개. 적 4~6 / 보스 1 / 상자 2~3 / 완벽한 패링 2~3 / 코인 10~16 / 기습 2~3 / 위험도 4~5 / 행운 2. 돈은 적 보상의 1.2~4배, 그 밖에는 공격 스킬 3~4개나 회복 스킬 2개 |
| 콤보 | 1마다 내 피해 +5%, 최대 10. 필드에서 30초 뒤 사라진다 |
| 집의 건물 | 누적으로 적 3마리 대자보 / 적 10마리 훈련장의 시험 (연습은 처음부터) / 아이템 5개 대장간 / 적 6종류 도감 / 한 번에 $1,000 오락실 |
| 대장간 | 다섯 번까지. 한 번에 능력치 +25% (그 자리의 주된 능력치는 적어도 +1). 값 = 그 재질이 나오는 적이 주는 돈 x 0.3 x 1.4^(두드린 횟수). 두드린 것은 한 번마다 20% 비싸게 팔린다 |
| 훈련장 | 연습은 8번, 시험은 5번 중 1·1·2·2·3·3·4·4번을 완벽하게 막으면 통과. 시험의 고리는 레벨 1·4·7 … 22 의 적과 같고 6단계부터는 보스처럼 덤빈다 |
| 오락실 | 적 보상의 0.5 / 1 / 2배를 건다. 카드는 1~9, 같은 숫자는 진다. 맞히면 (이길 확률로 나눈 값 x 0.92)배, 5번까지 이어서. 적을 잡고 올 때마다 3판 |

적의 종류 (능력치는 같은 레벨의 흐헹헹, 보스는 뽀스에 대한 배율: 체력/공격/방어/돈, 이속은 더하는 값). 지금 층의 종류가 4배, 한 층 아래의 종류가 2배로 잘 나온다. 이름과 얼굴은 임시라서 사용자가 바꿀 수 있다.

| 층 | 적 |
|---|---|
| 지하 1층 | 흐헹헹 (기준) / 쿨쿨이 1.1·1.2·1·1, −3: 45%로 졸아서 쉰다 / 쫄쫄이 0.85·0.8·0.5·2.5, −2: 도망친다 (전투에서도 세 차례 뒤. 어느 층에나 드물게) / 딱딱이(레벨 1부터) 0.85·1·1.2·1.1, −2: 첫 공격의 피해를 1/4로 / 쌩쌩이(레벨 1) 0.75·0.95·0.7·1.05, +5 / 슬쩍이(레벨 2) 0.85·0.92·0.8·1.15, +2: 맞으면 적 보상의 절반을 훔친다 (잡으면 돌려받는다) |
| 지하 2층 | 부릅이 1·1·1·1.1: 시야 +2칸 / 따끔이 0.85·0.95·1·1.15, −1: 준 피해의 15%를 나도 받는다 / 말랑이 1·0.95·0.6·1.1, −2: 차례마다 6% 회복 / 두두둥 0.95·1·1·1.2: 0.55배로 두 번 / 꿀꺽이 1.1·0.95·1·1.5: 상자에서만 |
| 지하 3층 | 쪽쪽이 0.9·0.95·0.8·1.2, +1: 준 피해의 60%를 회복 / 폴짝이 0.8·1·0.7·1.15, +3: 기본 공격을 25%로 피한다 / 독독이 0.9·0.92·0.8·1.2: 맞으면 세 차례 동안 5%씩 / 씩씩이 1.1·1.05·1·1.2, +1: 한 차례 모으고 1.75배 / 펑펑이 0.95·1.1·0.8·1.35, −1: 세 번째 차례에 2.2배로 터지고 돈을 주지 않는다 |
| 지하 4층 | 꽁꽁이 1·1·1.1·1.2, −1: 맞으면 다음 차례에 회복을 못 쓴다 / 뚱땡이 1.5·0.95·0.9·1.5, −5 / 냠냠이 1·0.95·1·1.2: 맞으면 공격 스킬 하나를 먹는다 / 번쩍이 0.9·0.95·1·1.25, +2: 고리가 1.2배 빠르고 늘 갑자기 / 으스스 0.9·0.95·0.8·1.25, −1: 고리가 55%에서 사라진다 |
| 지하 5층 | 부글이 1·0.9·1·1.3, +1: 체력이 줄수록 최대 +60% / 앙앙이 0.6·1.3·0.6·1.25, +2 / 따라쟁이 1·1·1·1.3: 내가 회복하면 20% 회복하고 필살기 다음에는 1.5배 |
| 보스 | 1층 뽀스: 위기에 회복 / 2층 왕딱딱 0.8·0.95·1.1·1.2, −1: 세 차례마다 껍질 / 3층 쿵쾅대장 0.95·1·1·1.3, +1: 0.45배 + 0.7배로 두 번 / 4층 독버섯여왕 0.95·0.88·1·1.4: 독 + 회복 / 5층 대왕뽀스 1.05·1·1·1.6, +2: 위기에 회복 + 화가 난다 |

캐릭터 (능력치는 맹그에 대한 배율. 강화로 오른 값까지 포함해서 곱한다). 커맨드의 괄호는 쓰는 콤보, 첫째는 2마리·둘째는 12마리를 잡으면 열린다.

| 캐릭터 | 해금 | 능력치 | 특성 | 전용 커맨드 |
|---|---|---|---|---|
| 맹그 | 처음부터 | 기준 | 없음 | 박치기(2) x1.6 / 맹그러시(5) x0.7 세 번 |
| 돌맹 | 완벽한 패링 누적 25번 | 체력 x1.3, 방어 +2, 공격 x0.8, 이속 −2 | 막기 피해 60% → 35% | 밀치기(2) x1 + 다음 적 공격 절반 / 철벽(4) 다음 적 공격 0 + 자동 반격 |
| 날쌩이 | 기습 누적 15번 | 체력 x0.8, 이속 +3 | 기습 첫 공격 x2, 도망 손실 절반 | 연속 찌르기(2) x0.6 두 번 / 그림자 베기(5) 방어 무시 x2 |
| 부자맨 | 한 판에서 $50,000 | 돈가치 +1, 공격 x0.9 | 코인 x1.5 | 동전 던지기(2) 적 보상의 30%를 쓰고 x1.5 / 황금 폭탄(5) 100%를 쓰고 x3 |
| 레이첼 모건 | 행운 칸 대박 누적 3번 | 같음 | 행운 칸의 나쁜 결과가 나올 가중치 절반, 상자의 큰돈이 나올 가중치 2배 (금액은 그대로) | 주사위(2) x0.5~2.5 / 잭팟(5) 1/3 로 x4, 아니면 x1 |
| 파괴하는 자 | 위험도 5에서 보스 처치 | 공격 x1.3, 방어 −2 | 체력이 낮을수록 공격력 최대 +50% | 분노(2) 체력 10%를 쓰고 x2 / 폭주(6) 내 차례 3번 동안 피해 +50%, 맞아도 콤보 유지 |
| 검은 맹그 | 클리어 1번 | 공격 x1.2, 체력 x0.7 | 콤보 최대 15, 맞으면 절반만 잃음 | 암흑 박치기(3) x2 + 피해의 25% 회복 / 종말(8) x4 |

수치를 바꾸면 `Tools/balance_sim.py`의 `class B`(적의 종류는 `KINDS_ALL`, `BOSSES`)도 같이 맞추고, `python Tools/balance_check.py` 로 둘이 같은지 본 뒤에 돌려 본다
(`python Tools/balance_sim.py` → 클리어까지의 시간·전투 수. `SPEED=2`, `ITEMS=0`(뽑기를 안 한다), `GEAR=0`(아이템을 안 줍는다), `BOSS=0` 같은 인자로 플레이 성향을 바꾼다.
**어려움은 `WHO=1` 로 본다** (처음 하는 사람 둘, 몇 판 해 본 사람, 잘하는 사람이 각각 몇 판이나 깨는지. `N=200`).
막는 솜씨는 `PERFECT=0.25 GUARD=0.25`(완벽·막기의 비율), 다음에 쓰러질 것을 못 알아채는 비율은 `SLIP=0.1`, 강화를 아무거나 사고 무리하는 사람은 `NOVICE=1`,
처음 하는 사람이 보스 칸의 "너무 세다" 를 보고 덤비지 않는 비율은 `HEED=0.7`, 쫓기다 잡히는 비율은 `CAUGHT=0.3`, 특수 칸을 쓰는 비율은 `TILES=0.7`, 퀘스트를 하지 않으면 `QUESTS=0`. 캐릭터는 `CHAR=5`(번호), 모두 비교하려면 `CHARS=1`,
1층에서만 사냥하면 `FLOORS=1`, 새 층이 열려도 적 레벨부터 올리면 `DIVE=0`, 적이 모두 흐헹헹이면 `KINDS=0`, 대장간과 훈련장을 안 쓰면 `FORGE=0 TRAIN=0`, 집의 건물이 잠긴 첫 판은 `VETERAN=0`,
커맨드를 쓰지 않으면 `COMMANDS=0`, 숙련을 쌓아 둔 상태는 `MASTERY=12`, 콤보가 없으면 `COMBO=0`.
`class B` 의 값도 `DANGER_STAT=0.12` 처럼 바꿔 볼 수 있다).

2027-01 에 "처음 하는 사람은 못 깼으면 좋겠다" 는 사용자의 요청으로 회복을 줄이고 적의 공격을 키웠다. 그 뒤 이속·아이템·층·적의 종류·집의 건물을 넣으면서 다시 맞췄다. 200~600판씩 돌린 결과 (깬 판의 비율):

| 사람 (완벽 / 막기 / 들킴) | 회복을 줄이기 전 | 지금 |
|---|---|---|
| 처음, 무리한다 (10% / 20% / 50%) | 47% | 5% (죽는 때는 16분쯤) |
| 처음, 조심한다 (10% / 20% / 50%) | 6% | 1% (11분쯤) |
| 몇 판 해 본 사람 (25% / 25% / 30%) | 55% | 28% (깨면 32분쯤. 아래층에 안 내려가면 33%) |
| 잘하는 사람 (50% / 20% / 15%) | 94% | 82% (깨면 27분쯤. 아래층에 안 내려가도 비슷하다) |

보스 칸의 말을 넣기 전에는 무리하는 사람이 3% 깼다. 그 말을 늘 들으면 8%, 한 번도 안 들으면 3%이고, 위의 값은 70%를 듣는다고 본 것이다 (어림). 시뮬레이터에서 아무 말이 없던 보스는 사람마다 81~96% 이겼고, 말이 붙은 보스는 처음 하는 사람이 14% 이겼다.

**사람마다의 막는 솜씨는 재 본 것이 아니라 누르는 시간의 폭에서 어림한 값이다.** 실제 사람이 더 잘 막으면 그만큼 쉬워진다.
**실제로 플레이한 기록이 모이면(막은 적의 공격 100번쯤) 그것으로 다시 맞춘다**: `python Tools/play_report.py` 가 그 사람의 완벽·막기·들킴 비율과 시뮬레이터를 돌릴 명령을 보여 준다.
이속도 어림이 섞여 있다: 적이 나보다 빠를수록 그 비율만큼 더 자주 들킨 채로 잡힌다고 보고, 이속은 적에게 따라잡혔을 때만 산다고 본다.
잘하는 사람이 층에 처음 내려가는 때는 2층 9분, 3층 15분, 4층 21분, 5층 26분쯤이다. 깊은 층은 더 위험하지만 그만큼 벌이가 좋아서, 내려가나 머무나 깨는 비율이 비슷하게 맞춰 두었다
(적 레벨의 값과 층의 덤이 그 저울이다. 적 레벨이 다시 싸지면 1층에만 있는 것이 가장 좋은 방법이 된다).
캐릭터별 깨는 시간 (기본 솜씨로 120판, 깬 판의 평균): 맹그 32, 돌맹 34, 날쌩이 30, 부자맨 32, 레이첼 모건 31, 파괴하는 자 23, 검은 맹그 30분.
깨는 비율은 29~62% 이고 파괴하는 자가 가장 쉽다

## 알려진 한계
- 이어하기는 집에서 시작한다 (동굴 안의 위치, 적, 코인, 특수 칸, 위험도, 콤보는 저장하지 않는다. 퀘스트와 캐릭터는 저장한다)
- 2022년의 시작 화면(`StartMengueTitle`, `GameClient` 등)은 씬과 코드에 남아 있지만 실행되지 않는다
- 2022년의 효과음 배열(`SoundClips._effectSound`)과 소리 하나(`_moveAudio`)는 씬에 연결된 채 남아 있지만 쓰지 않는다. 그때의 소리 중 코인을 줍는 소리만 효과음 표로 옮겨 쓴다
- 16:9 보다 넓은 화면(21:9 등)에서는 비네트(2022년 값 그대로)가 양옆을 어둡게 해서 시작 화면의 아이콘이 잘 보이지 않는다.
  게임은 16:9 그대로 나오고 남는 양옆은 검다
- 게임 창의 크기는 바꿀 수 없다 (옮기기와 화면 가득만). 게임의 그림은 화면 안에만 그릴 수 있어서 이 창은 화면 밖으로 끌리지 않는다
- 예전 전투 이펙트(에셋)의 연결(`PlayerBehave._hitEffect / _healEffect`, `Enemy._particleSystem`)은 씬과 프리팹에 남아 있지만 쓰지 않는다.
  에셋 이펙트가 나오는 곳은 집과 동굴을 오갈 때의 불꽃(`ActiveEffect`, SimpleFX)뿐이다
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
