using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

/// <summary>
/// 실제로 어떻게 싸웠는지의 기록. 어려움을 어림이 아니라 진짜 숫자로 맞추려고 남긴다.
///  - 싸움.csv: 싸움 하나가 한 줄 (누구와, 어떻게 시작했는지, 어떻게 막았는지, 어떻게 끝났는지)
///  - 한판.csv: 끝난 판 하나가 한 줄 (죽었거나 깼을 때)
/// 엑셀로 바로 열리고, python Tools/play_report.py 가 모아서 보여 준다 (막은 비율, 들킨 비율, 죽은 곳, 걸린 시간).
/// 게임이 있는 폴더의 "기록" 에 쌓이고 어디로도 보내지 않는다. 사람을 알 수 있는 것은 적지 않는다.
/// 파일을 쓰지 못해도 (엑셀이 열어 두었거나 쓸 수 없는 폴더) 게임은 그대로 이어진다. 훈련장의 연습과 시험은 적지 않는다.
/// </summary>
public static class PlayLog
{
    #region 싸움이 끝난 까닭
    public const string Won = "이김";
    public const string Fled = "도망";
    public const string Died = "죽음";
    public const string Escaped = "적이 도망";
    public const string Burst = "터짐";
    public const string Left = "끔";
    #endregion

    private const string FightFile = "싸움";
    private const string RunFile = "한판";

    // 칸을 바꾸면 그동안의 파일은 날짜를 붙인 이름으로 남고 새 파일이 시작된다. Tools/play_report.py 는 칸의 이름으로 읽는다
    private static readonly string[] _fightHeads =
    {
        "때", "판", "판 시간(초)", "캐릭터", "층", "적", "보스", "적 레벨", "위험도", "시작", "먼저", "보스 칸의 말",
        "공격력", "방어력", "이속", "최대 체력", "시작 체력", "끝 체력", "공격 스킬", "회복 스킬",
        "내 차례", "완벽", "막기", "놓침", "결과", "초", "번 돈", "고리",
    };
    private static readonly string[] _runHeads =
    {
        "때", "판", "결과", "시간(초)", "캐릭터", "층", "누구에게", "보스", "적 레벨", "위험도", "잡은 적", "잡은 보스", "가장 많았던 돈",
        "싸움", "기습", "들킴", "도전", "도망", "완벽", "막기", "놓침",
        "강화 공격", "강화 체력", "강화 돈", "강화 방어", "강화 적", "강화 이속", "시험", "공격력", "최대 체력", "방어력", "이속", "아이템", "맹파워",
    };

    // 지금 하고 있는 싸움
    private class Fight
    {
        public Enemy enemy;
        public string start, warning;
        public bool enemyFirst;
        public int danger, attack, defence, speed, maxHealth, health, money, attackSkill, healSkill;
        public int turns, perfect, guarded, missed;
        public float time;
        public readonly StringBuilder rings = new StringBuilder();
    }

    private static Fight _fight;
    private static readonly HashSet<string> _checked = new HashSet<string>();      // 첫 줄을 확인한 파일

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        _fight = null;
        _checked.Clear();
    }

    public static string Now
    {
        get { return DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture); }
    }

    /// <summary>기록이 쌓이는 폴더. 에디터에서는 프로젝트 폴더, 빌드에서는 실행 파일 옆이다.</summary>
    public static string Folder
    {
        get { return Path.Combine(Path.GetDirectoryName(Application.dataPath), "기록"); }
    }

    #region 일이 일어난 곳에서 부른다
    public static void BeginFight(Enemy enemy, PlayerBehave.Encounter start, bool enemyFirst)
    {
        RunData run = GameManager.Run;
        RunStats stats = run.stats;
        stats.fights++;
        if (start == PlayerBehave.Encounter.Ambush) stats.ambushes++;
        else if (start == PlayerBehave.Encounter.Challenge) stats.challenges++;
        else stats.caught++;

        _fight = new Fight
        {
            enemy = enemy,
            start = start == PlayerBehave.Encounter.Ambush ? "기습" : start == PlayerBehave.Encounter.Challenge ? "도전" : "들킴",
            warning = enemy.IsBoss ? BossCheck.Warning() : null,
            enemyFirst = enemyFirst,
            danger = Danger,
            attack = GameManager.AttackNow,
            defence = GameManager.Defence,
            speed = GameManager.Speed,
            maxHealth = GameManager.MaxHealth,
            health = run.health,
            money = run.money,
            attackSkill = run.skillCount[GameBalance.SkillAttack],
            healSkill = run.skillCount[GameBalance.SkillHeal],
            time = run.playTime,
        };
    }

    /// <summary>내 차례가 열렸다.</summary>
    public static void Turn()
    {
        if (_fight != null) _fight.turns++;
    }

    /// <summary>적의 공격 하나를 막았거나 놓쳤다. 고리마다 "멈칫+35" 처럼 적는다: 움직임과, 겹치기 몇 밀리초 전에 눌렀는지 (늦었으면 -, 누르지 않았으면 x).</summary>
    public static void Ring(ParryRing ring, ParryUI parry)
    {
        RunStats stats = GameManager.Run.stats;
        ParryUI.Result result = parry.Outcome;
        if (result == ParryUI.Result.Perfect) stats.perfect++;
        else if (result == ParryUI.Result.Good) stats.guarded++;
        else stats.missed++;
        if (_fight == null) return;

        if (result == ParryUI.Result.Perfect) _fight.perfect++;
        else if (result == ParryUI.Result.Good) _fight.guarded++;
        else _fight.missed++;

        float early;
        string press = parry.WasPressed(out early) ? Mathf.RoundToInt(early * 1000f).ToString("+0;-0;+0", CultureInfo.InvariantCulture) : "x";
        if (_fight.rings.Length > 0) _fight.rings.Append(' ');
        _fight.rings.Append(ring.move == ParryRing.Move.Pause ? "멈칫" : ring.move == ParryRing.Move.Rush ? "갑자기" : "그대로").Append(press);
    }

    /// <summary>싸움이 끝났다. 이미 적은 싸움이면 아무 일도 하지 않는다.</summary>
    public static void EndFight(string result)
    {
        Fight fight = _fight;
        if (fight == null) return;
        _fight = null;

        RunData run = GameManager.Run;
        if (result == Fled || result == Left) run.stats.flees++;

        Append(FightFile, _fightHeads, new object[]
        {
            Now, run.started, Mathf.RoundToInt(run.playTime), Characters.Name(run.character), GameManager.Floor, fight.enemy.Name, fight.enemy.IsBoss ? 1 : 0, fight.enemy.Level, fight.danger,
            fight.start, fight.enemyFirst ? "적" : "나", fight.warning,
            fight.attack, fight.defence, fight.speed, fight.maxHealth, fight.health, Mathf.Max(0, run.health), fight.attackSkill, fight.healSkill,
            fight.turns, fight.perfect, fight.guarded, fight.missed, result, run.playTime - fight.time, run.money - fight.money, fight.rings,
        });
    }

    /// <summary>판이 끝났다. killer: 나를 죽인 적 (깼으면 null).</summary>
    public static void EndRun(bool cleared, Enemy killer)
    {
        RunData run = GameManager.Run;
        RunStats stats = run.stats;
        List<string> worn = new List<string>();
        for (int i = 0; i < run.gearWorn.Length; i++)
        {
            if (run.gearWorn[i] != 0) worn.Add(Gear.Name(run.gearWorn[i]));
        }

        int[] level = run.upgradeLevel;
        Append(RunFile, _runHeads, new object[]
        {
            Now, run.started, cleared ? "깸" : Died, Mathf.RoundToInt(run.playTime), Characters.Name(run.character), GameManager.Floor,
            killer != null ? killer.Name : "", killer != null && killer.IsBoss ? 1 : 0, GameManager.FieldLevel, Danger, run.kills, run.bossKills, run.bestMoney,
            stats.fights, stats.ambushes, stats.caught, stats.challenges, stats.flees, stats.perfect, stats.guarded, stats.missed,
            level[GameBalance.UpgradeAttack], level[GameBalance.UpgradeHealth], level[GameBalance.UpgradeMoney], level[GameBalance.UpgradeDefence], level[GameBalance.UpgradeEnemy], level[GameBalance.UpgradeSpeed],
            run.training, GameManager.Attack, GameManager.MaxHealth, GameManager.Defence, GameManager.Speed, string.Join(" / ", worn), run.ownedItems.Count,
        });
    }

    /// <summary>게임을 끈다 (저장하기 전에 부른다). 싸우는 중이었으면 그 싸움을 "끔" 으로 적는다.</summary>
    public static void Quit()
    {
        if (PlayerBehave.IsFighting) EndFight(Left);
    }

    private static int Danger
    {
        get { return PlayerBehave.instance != null ? PlayerBehave.instance._setting.Danger : 0; }
    }
    #endregion

    #region 파일
    private static void Append(string file, string[] heads, object[] cells)
    {
        string head = Line(heads);
        string line = Line(cells);

        // 엑셀이 열어 둔 파일에는 쓸 수 없다. 그러면 옆에 하나 더 만들고, 이 폴더에 쓸 수 없으면 저장이 있는 폴더에 남긴다
        string spare = Path.Combine(Application.persistentDataPath, "기록");
        if (TryWrite(Path.Combine(Folder, file + ".csv"), head, line)) return;
        if (TryWrite(Path.Combine(Folder, file + "_2.csv"), head, line)) return;
        TryWrite(Path.Combine(spare, file + ".csv"), head, line);
    }

    private static bool TryWrite(string path, string head, string line)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            bool made = File.Exists(path);
            if (made && !_checked.Contains(path))
            {
                string first;
                using (StreamReader reader = new StreamReader(path, Encoding.UTF8)) first = reader.ReadLine();
                if (first != head)
                {
                    // 칸이 다른 예전 기록이다. 이름에 날짜를 붙여 남겨 두고 새로 시작한다
                    string old = Path.GetFileNameWithoutExtension(path) + DateTime.Now.ToString("_yyyyMMdd_HHmmss", CultureInfo.InvariantCulture) + ".csv";
                    File.Move(path, Path.Combine(Path.GetDirectoryName(path), old));
                    made = false;
                }
            }

            // 엑셀이 한글을 알아보게 맨 앞에 BOM 이 있어야 한다 (새 파일의 첫 줄에만 붙는다)
            using (StreamWriter writer = new StreamWriter(path, true, new UTF8Encoding(true)))
            {
                if (!made) writer.WriteLine(head);
                writer.WriteLine(line);
            }
            _checked.Add(path);
            return true;
        }
        catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
        {
            return false;
        }
    }

    private static string Line(IList<object> cells)
    {
        StringBuilder line = new StringBuilder();
        for (int i = 0; i < cells.Count; i++)
        {
            if (i > 0) line.Append(',');
            string text = cells[i] is float number ? number.ToString("0.0", CultureInfo.InvariantCulture) : Convert.ToString(cells[i], CultureInfo.InvariantCulture);
            if (text.IndexOfAny(_special) >= 0) text = "\"" + text.Replace("\"", "\"\"") + "\"";
            line.Append(text);
        }
        return line.ToString();
    }

    private static readonly char[] _special = { ',', '"', '\n', '\r' };
    #endregion
}
