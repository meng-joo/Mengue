using System.Collections.Generic;

/// <summary>집의 건물 하나.</summary>
public class Building
{
    /// <summary>번호 (<see cref="Buildings.All"/> 에서의 자리). 열렸는지가 이 번호로 기록(Profile)에 저장된다.</summary>
    public int id;
    public string name;
    /// <summary>그 칸에 섰을 때의 안내. "[E] 대장간 들어가기"</summary>
    public string action;
    /// <summary>열렸을 때 알려 주는 말 (무엇을 하는 곳인지).</summary>
    public string use;
    public SpecialTiles.Kind kind;
    public int x, z;
}

/// <summary>
/// 집의 건물들. 상점·설정·계단은 처음부터 쓸 수 있고, 여기 있는 것들은 자물쇠가 걸려 있다가 조건을 채우면 열린다.
/// 훈련장만은 처음부터 들어가서 연습할 수 있고, 조건을 채우면 열리는 것은 그 안의 시험이다 (연습이 가장 필요한 때는 처음이다).
/// 조건은 지금까지의 모든 판을 합쳐서 세고, 한 번 열린 건물은 죽어도 열려 있다 (<see cref="Profile"/>).
/// 칸의 모습은 <see cref="SpecialTiles"/>, 안에서 하는 일은 <see cref="HomeMenus"/>, 수치는 GameBalance 의 "집의 건물" 구역.
/// 건물을 늘리려면: 아래 표의 끝에 더하고(순서를 바꾸지 않는다) → Condition 의 조건 → SpecialTiles.Kind 와 색·아이콘 → Minimap 의 그림과 이름 → SpecialTiles.Use 에서 하는 일
/// </summary>
public static class Buildings
{
    public const int Board = 0;
    public const int Training = 1;
    public const int Forge = 2;
    public const int Book = 3;
    public const int Arcade = 4;

    public static readonly Building[] All = Number(new[]
    {
        new Building { name = "대자보", action = "보기", use = "집에서 퀘스트를 볼 수 있다", kind = SpecialTiles.Kind.Quest, x = Setting.HomeQuestX, z = Setting.HomeQuestZ },
        new Building { name = "훈련장", action = "들어가기", use = "통과하면 더 강해진다", kind = SpecialTiles.Kind.Training, x = Setting.MaxX - 1, z = 0 },
        new Building { name = "대장간", action = "들어가기", use = "집에서 아이템을 두드린다", kind = SpecialTiles.Kind.Forge, x = Setting.MinX + 1, z = 0 },
        new Building { name = "도감", action = "펼치기", use = "집에서 만난 적을 다시 본다", kind = SpecialTiles.Kind.Book, x = Setting.MinX + 1, z = Setting.MinZ + 1 },
        new Building { name = "오락실", action = "들어가기", use = "집에서 카드놀이를 한다", kind = SpecialTiles.Kind.Arcade, x = Setting.MaxX - 1, z = Setting.MinZ + 1 },
    });

    public static int Count
    {
        get { return All.Length; }
    }

    private static Building[] Number(Building[] all)
    {
        for (int i = 0; i < all.Length; i++) all[i].id = i;
        return all;
    }

    /// <summary>그 종류의 칸이 어느 건물인지. 건물이 아니면 null.</summary>
    public static Building Of(SpecialTiles.Kind kind)
    {
        for (int i = 0; i < All.Length; i++)
        {
            if (All[i].kind == kind) return All[i];
        }
        return null;
    }

    public static bool IsOpen(int id)
    {
        return Profile.Data.homeOpen[id];
    }

    /// <summary>들어갈 수 있는지. 훈련장은 시험이 아직 열리지 않았어도 연습하러 들어갈 수 있다.</summary>
    public static bool CanEnter(int id)
    {
        return id == Training || IsOpen(id);
    }

    /// <summary>조건을 채우면 열리는 것의 이름. 훈련장은 건물이 아니라 시험이 열린다.</summary>
    public static string OpenName(int id)
    {
        return id == Training ? "훈련장의 시험" : All[id].name;
    }

    /// <summary>열리는 조건이 얼마나 찼는지.</summary>
    public static void Progress(int id, out int now, out int goal)
    {
        switch (id)
        {
            case Board: now = Profile.TotalKills; goal = GameBalance.OpenBoardKills; break;
            case Training: now = Profile.TotalKills; goal = GameBalance.OpenTrainingKills; break;
            case Forge: now = Profile.Data.gears; goal = GameBalance.OpenForgeGears; break;
            case Book: now = Profile.FoesMet; goal = GameBalance.OpenBookFoes; break;
            default: now = Profile.Data.bestMoney; goal = GameBalance.OpenArcadeMoney; break;
        }
    }

    /// <summary>열리는 조건과 지금까지 한 것. "적 10마리 잡기 (3/10)"</summary>
    public static string Condition(int id)
    {
        int now, goal;
        Progress(id, out now, out goal);
        switch (id)
        {
            case Board:
            case Training: return $"적 {goal}마리 잡기 ({now}/{goal})";
            case Forge: return $"아이템 {goal}개 줍기 ({now}/{goal})";
            case Book: return $"적 {goal}종류 만나기 ({now}/{goal})";
        }
        return $"한 번에 ${goal:N0} 모으기";
    }

    /// <summary>조건을 채웠는데 아직 잠겨 있던 건물을 모두 연다. 새로 연 것들을 돌려준다 (없으면 null).</summary>
    public static List<Building> OpenNew()
    {
        List<Building> opened = null;
        for (int i = 0; i < All.Length; i++)
        {
            if (IsOpen(i)) continue;

            int now, goal;
            Progress(i, out now, out goal);
            if (now < goal) continue;

            Profile.OpenHome(i);
            if (opened == null) opened = new List<Building>();
            opened.Add(All[i]);
        }
        return opened;
    }
}
