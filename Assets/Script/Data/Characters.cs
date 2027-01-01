using UnityEngine;

/// <summary>
/// 캐릭터 7명의 이름·색·설명과 전용 커맨드의 이름. 수치는 전부 <see cref="GameBalance"/> 의 "캐릭터"·"전용 커맨드" 구역에 있다.
/// 누가 풀려 있는지와 숙련(그 캐릭터로 잡은 적 수)은 <see cref="Profile"/>, 이번 판의 캐릭터는 RunData.character 다.
/// 얼굴 그림은 <see cref="PixelArt.Face"/>.
/// </summary>
public static class Characters
{
    public const int Count = GameBalance.CharacterCount;

    private static readonly string[] _names = { "맹그", "돌맹", "날쌩이", "부자맨", "레이첼 모건", "파괴하는 자", "검은 맹그" };
    private static readonly string[] _titles =
    {
        "무난한 기본기", "단단한 방패", "치고 빠지기", "돈이 곧 힘", "운도 실력", "벼랑 끝의 한 방", "끝없는 콤보",
    };

    /// <summary>몸의 선과 이펙트의 색.</summary>
    private static readonly Color[] _colors =
    {
        new Color(1f, 0.78f, 0.15f, 1f),        // 맹그: 노랑
        new Color(0.62f, 0.78f, 0.95f, 1f),     // 돌맹: 회청색
        new Color(0.3f, 0.95f, 0.85f, 1f),      // 날쌩이: 청록
        new Color(0.5f, 0.95f, 0.4f, 1f),       // 부자맨: 초록
        new Color(1f, 0.55f, 0.8f, 1f),         // 레이첼 모건: 분홍
        new Color(1f, 0.45f, 0.12f, 1f),        // 파괴하는 자: 주황
        new Color(0.9f, 0.9f, 1f, 1f),          // 검은 맹그: 흰 선
    };

    private static readonly string[,] _commands =
    {
        { "박치기", "맹그러시" },
        { "밀치기", "철벽" },
        { "연속 찌르기", "그림자 베기" },
        { "동전 던지기", "황금 폭탄" },
        { "주사위", "잭팟" },
        { "분노", "폭주" },
        { "암흑 박치기", "종말" },
    };

    public static bool IsValid(int character)
    {
        return character >= 0 && character < Count;
    }

    public static string Name(int character) { return _names[character]; }
    public static string Title(int character) { return _titles[character]; }
    public static Color Color(int character) { return _colors[character]; }
    public static string CommandName(int character, int slot) { return _commands[character, slot]; }

    /// <summary>지금 하고 있는 판의 캐릭터 (판이 없으면 맹그).</summary>
    public static int Current
    {
        get
        {
            RunData run = GameManager.Run;
            return run != null && IsValid(run.character) ? run.character : GameBalance.CharMeng;
        }
    }

    #region 설명 글 (수치는 GameBalance 에서 읽어 온다)
    /// <summary>맹그와 다른 능력치. 같으면 "기준".</summary>
    public static string StatText(int character)
    {
        string text = "";
        text = Join(text, Percent("체력", GameBalance.CharHealth(character)));
        text = Join(text, Percent("공격", GameBalance.CharAttack(character)));
        text = Join(text, Signed("방어", GameBalance.CharDefence(character)));
        text = Join(text, Signed("돈가치", GameBalance.CharMoneyValue(character)));
        return text.Length > 0 ? text : "기준";
    }

    public static string TraitText(int character)
    {
        switch (character)
        {
            case GameBalance.CharStone:
                return $"막기의 피해 {Whole(GameBalance.ParryGoodDamageRatio)}% → {Whole(GameBalance.StoneGuardRatio)}%";
            case GameBalance.CharSwift:
                return $"기습의 첫 공격 {Times(GameBalance.SwiftAmbushMultiplier)}배 · 도망 손실 절반";
            case GameBalance.CharRich:
                return $"코인 값 +{Whole(GameBalance.RichCoinMultiplier - 1f)}%";
            case GameBalance.CharLucky:
                return "행운 칸의 나쁜 결과 절반 · 상자의 큰돈 2배";
            case GameBalance.CharBreaker:
                return $"체력이 낮을수록 공격력 최대 +{Whole(GameBalance.BreakerLowHealthBonus)}%";
            case GameBalance.CharDark:
                return $"콤보 상한 {GameBalance.ComboMax} → {GameBalance.DarkComboMax} · 맞아도 콤보가 절반 남는다";
            default:
                return "없음";
        }
    }

    public static string UnlockText(int character)
    {
        switch (character)
        {
            case GameBalance.CharStone: return $"완벽한 패링 누적 {GameBalance.UnlockParries}번";
            case GameBalance.CharSwift: return $"기습으로 전투 시작 누적 {GameBalance.UnlockAmbushes}번";
            case GameBalance.CharRich: return $"한 판에서 ${GameBalance.UnlockMoney:N0} 보유";
            case GameBalance.CharLucky: return $"행운 칸 대박 누적 {GameBalance.UnlockLuckJackpots}번";
            case GameBalance.CharBreaker: return $"위험도 {GameBalance.UnlockBossDanger}에서 보스 처치";
            case GameBalance.CharDark: return $"게임 클리어 {GameBalance.UnlockClears}번";
            default: return "처음부터";
        }
    }

    /// <summary>커맨드가 하는 일.</summary>
    public static string CommandText(int character, int slot)
    {
        switch (character * GameBalance.CommandCount + slot)
        {
            case 0: return $"피해 {Times(GameBalance.HeadbuttMultiplier)}배";
            case 1: return $"{Times(GameBalance.RushMultiplier)}배 {GameBalance.RushHits}연타";
            case 2: return "피해 + 다음 적 공격 절반";
            case 3: return "다음 적 공격을 막고 자동 반격";
            case 4: return $"{Times(GameBalance.TwinMultiplier)}배 {GameBalance.TwinHits}연타";
            case 5: return $"방어 무시 {Times(GameBalance.ShadowMultiplier)}배";
            case 6: return $"돈을 조금 쓰고 {Times(GameBalance.CoinTossMultiplier)}배";
            case 7: return $"돈을 더 쓰고 {Times(GameBalance.GoldBombMultiplier)}배";
            case 8: return $"{Times(GameBalance.DiceMin)}~{Times(GameBalance.DiceMax)}배 무작위";
            case 9: return $"1/{Mathf.RoundToInt(1f / GameBalance.JackpotChance)} 확률로 {Times(GameBalance.JackpotMultiplier)}배, 아니면 1배";
            case 10: return $"체력 {Whole(GameBalance.RageHealthCost)}%를 쓰고 {Times(GameBalance.RageMultiplier)}배";
            case 11: return $"{GameBalance.FrenzyTurns}턴 동안 피해 +{Whole(GameBalance.FrenzyBonus)}%, 맞아도 콤보 유지";
            case 12: return $"{Times(GameBalance.DarkButtMultiplier)}배 + 준 피해의 {Whole(GameBalance.DarkButtHeal)}% 회복";
            default: return $"피해 {Times(GameBalance.DoomMultiplier)}배";
        }
    }

    private static string Join(string text, string part)
    {
        if (part == null) return text;
        return text.Length > 0 ? text + " · " + part : part;
    }

    private static string Percent(string label, float ratio)
    {
        int percent = Mathf.RoundToInt((ratio - 1f) * 100f);
        if (percent == 0) return null;
        return label + (percent > 0 ? " +" : " −") + Mathf.Abs(percent) + "%";
    }

    private static string Signed(string label, int amount)
    {
        if (amount == 0) return null;
        return label + (amount > 0 ? " +" : " −") + Mathf.Abs(amount);
    }

    private static int Whole(float ratio)
    {
        return Mathf.RoundToInt(ratio * 100f);
    }

    private static string Times(float multiplier)
    {
        return multiplier.ToString("0.#");
    }
    #endregion

    #region 커맨드를 쓸 수 있는지
    /// <summary>숙련이 차서 열렸는지 (그 캐릭터로 잡은 적 수).</summary>
    public static bool CommandOpen(int character, int slot)
    {
        return Profile.Kills(character) >= GameBalance.CommandKills(slot);
    }
    #endregion
}
