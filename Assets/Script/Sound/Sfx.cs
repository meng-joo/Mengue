/// <summary>
/// 게임에서 나는 효과음의 이름. 어떤 소리가 얼마나 크게 나는지는 효과음 표(Assets/Resources/SfxBank.asset)에 있다.
/// 내는 곳에서는 SoundClips.Play(Sfx.이름) 만 부른다. 번호는 표에 저장되므로 이미 있는 것은 바꾸지 않는다.
/// </summary>
public enum Sfx
{
    // 단추와 창
    /// <summary>단추에 마우스를 올림, 선택지를 옮김</summary>
    Hover = 0,
    /// <summary>단추를 누름</summary>
    Click = 1,
    /// <summary>창이 열림 (정보창, 인벤토리, 상점)</summary>
    Open = 2,
    /// <summary>창이 닫힘</summary>
    Close = 3,
    /// <summary>안 된다 (돈 부족, 잠김, 가득 참)</summary>
    Denied = 4,
    /// <summary>캐릭터 카드를 넘김</summary>
    Card = 5,

    // 상점과 아이템
    /// <summary>스킬·회복약을 삼</summary>
    Buy = 10,
    /// <summary>강화를 삼</summary>
    Upgrade = 11,
    /// <summary>아이템을 낌</summary>
    Equip = 12,
    /// <summary>아이템을 뺌</summary>
    Unequip = 13,
    /// <summary>아이템을 집음, 바꿀 것을 고름</summary>
    Pick = 14,
    /// <summary>뽑은 아이템의 이름이 나옴</summary>
    ItemReveal = 15,

    // 동굴과 집
    /// <summary>한 칸 걸음</summary>
    Step = 20,
    /// <summary>코인을 주움</summary>
    Coin = 21,
    /// <summary>코인이 나타남 (짤랑)</summary>
    CoinAppear = 22,
    /// <summary>적이 나를 발견함 (!)</summary>
    Notice = 23,
    /// <summary>집과 동굴을 오감</summary>
    Stairs = 24,
    /// <summary>적과 맞닥뜨림</summary>
    Encounter = 25,
    /// <summary>상자를 엶</summary>
    Chest = 26,
    /// <summary>행운 칸의 글자가 돎</summary>
    Roulette = 27,
    /// <summary>대박</summary>
    Jackpot = 28,
    /// <summary>꽝, 반격을 놓침</summary>
    Nothing = 29,
    /// <summary>돈을 잃음</summary>
    Lose = 30,
    /// <summary>전투 밖에서 다침</summary>
    Trap = 31,
    /// <summary>이벤트 칸, 퀘스트 게시판이 열림</summary>
    EventOpen = 32,
    /// <summary>보스 칸이 나타남</summary>
    BossAppear = 33,
    /// <summary>퀘스트의 조건을 채움</summary>
    QuestDone = 34,
    /// <summary>퀘스트의 보상을 받음</summary>
    QuestReward = 35,
    /// <summary>새 캐릭터·새 커맨드가 열림</summary>
    Unlock = 36,
    /// <summary>돈을 얻음 (상자, 행운, 이벤트)</summary>
    Money = 37,
    /// <summary>스킬을 얻음</summary>
    SkillGain = 38,

    // 전투
    /// <summary>VS 화면에서 부딪침</summary>
    VsClash = 50,
    /// <summary>내 차례가 됨</summary>
    Turn = 51,
    /// <summary>뛰어오름, 튀어 나감</summary>
    Jump = 52,
    /// <summary>내려찍음</summary>
    Slam = 53,
    /// <summary>내가 때림</summary>
    Hit = 54,
    /// <summary>치명타·강한 커맨드 (때리는 소리와 함께)</summary>
    Critical = 55,
    /// <summary>회복</summary>
    Heal = 56,
    /// <summary>철벽 자세</summary>
    Wall = 57,
    /// <summary>분노·폭주</summary>
    Power = 58,
    /// <summary>적이 공격을 준비함</summary>
    Windup = 59,
    /// <summary>적이 달려듦</summary>
    Swing = 60,
    /// <summary>완벽한 패링, 철벽으로 받아 냄</summary>
    Parry = 61,
    /// <summary>막음</summary>
    Guard = 62,
    /// <summary>그대로 맞음</summary>
    Hurt = 63,
    /// <summary>보스에게 그대로 맞음</summary>
    BossHurt = 64,
    /// <summary>피함</summary>
    Dodge = 65,
    /// <summary>비눗방울이 터짐</summary>
    Bubble = 66,
    /// <summary>신은 죽지 않는다</summary>
    Revive = 67,
    /// <summary>가시에 찔림</summary>
    Thorns = 68,
    /// <summary>적이 독에 걸림 (맥이 풀림)</summary>
    Poison = 69,
    /// <summary>적이 쓰러짐 (휘잉 쿵)</summary>
    EnemyDown = 70,
    /// <summary>보스가 쓰러짐 (적이 쓰러지는 소리와 함께)</summary>
    BossDown = 71,
    /// <summary>이겨서 돈을 받음</summary>
    Victory = 72,
    /// <summary>도망침</summary>
    Flee = 73,
    /// <summary>내가 쓰러짐</summary>
    PlayerDown = 74,
    /// <summary>모든 것을 잃음</summary>
    GameOver = 75,

    // 바탕화면 (MENGUE.exe 밖)
    /// <summary>바탕화면: 딸깍</summary>
    DeskClick = 90,
    /// <summary>바탕화면: 부팅 글자가 찍힘, 줄을 옮김</summary>
    DeskTick = 91,
    /// <summary>바탕화면: 부팅 삑</summary>
    DeskBeep = 92,
    /// <summary>바탕화면: 운영체제가 뜸</summary>
    DeskStartup = 93,
    /// <summary>바탕화면: 아이콘이 놓임, 제목 글자가 찍힘</summary>
    DeskIcon = 94,
    /// <summary>바탕화면: 창이 열림</summary>
    WindowOpen = 95,
    /// <summary>바탕화면: 창이 닫힘</summary>
    WindowClose = 96,
    /// <summary>바탕화면: 창을 키우거나 줄임</summary>
    WindowSize = 97,
    /// <summary>바탕화면: 게임을 시작함</summary>
    Launch = 98,
    /// <summary>바탕화면: 캐릭터를 골라 시작함 (게임은 로딩으로 멈춰 있어서 바탕화면이 낸다)</summary>
    Confirm = 99,
}
