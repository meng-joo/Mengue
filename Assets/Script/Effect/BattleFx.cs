using UnityEngine;

/// <summary>
/// 전투에 쓰는 이펙트 묶음. 하나하나가 "클립 한 장 + 무슨 일인지 알려 주는 아이콘 + 네모 조각 몇 개" 로만 이루어진다.
/// (겹겹이 쌓인 고리·불똥·번쩍임은 걷어 냈다. 조잡한 옛날 게임의 느낌)
/// 무엇을 썼는지(기본 공격, 치명타, 회복)와 어떤 아이템이 발동했는지(미다스, 흡혈, 독, 가시, 비눗방울...)에 따라 그림과 색이 다르다.
/// 위치는 전부 월드 좌표다.
/// </summary>
public static class BattleFx
{
    private static readonly Color _white = new Color(1f, 1f, 1f, 1f);
    private static readonly Color _gold = new Color(1f, 0.8f, 0.2f, 1f);
    private static readonly Color _red = new Color(1f, 0.2f, 0.22f, 1f);
    private static readonly Color _green = new Color(0.4f, 1f, 0.5f, 1f);
    private static readonly Color _cyan = new Color(0.45f, 0.9f, 1f, 1f);
    private static readonly Color _purple = new Color(0.75f, 0.4f, 1f, 1f);
    private static readonly Color _blue = new Color(0.4f, 0.6f, 1f, 1f);
    private static readonly Color _dust = new Color(0.8f, 0.8f, 0.85f, 1f);

    private static Vector3 Direction(Vector3 from, Vector3 to)
    {
        Vector3 direction = to - from;
        return direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector3.forward;
    }

    private const float Foe = 1f;       // 적에게 일어난 일의 아이콘은 화면 오른쪽에
    private const float Me = -1f;       // 나에게 일어난 일의 아이콘은 화면 왼쪽에 (둘이 붙어 있어도 누구의 것인지 헷갈리지 않게)

    // 아이콘 자리: 몸의 옆. 머리 위에는 숫자가 뜬다
    private static Vector3 Beside(Vector3 at, float size, float side)
    {
        Camera view = FloatingText.ViewCamera;
        Vector3 right = view != null ? view.transform.right : Vector3.right;
        return at + Vector3.up * (0.45f * size) + right * (side * size);
    }

    // 클립 자리: 몸에 가려지지 않게 카메라 쪽으로 몸의 반만큼 당긴 곳
    private static Vector3 Front(Vector3 at, float size)
    {
        Camera view = FloatingText.ViewCamera;
        if (view == null) return at;
        return at + (view.transform.position - at).normalized * (0.75f * size);
    }

    #region 내 공격
    /// <summary>뛰어오르는 순간: 발밑에서 먼지가 퐁.</summary>
    public static void Jump(Vector3 feet)
    {
        Fx.Play(Fx.Clip.Poof, Front(feet + Vector3.up * 0.25f, 1f), _dust, 0.8f);
    }

    /// <summary>내려찍는 순간: 바닥에 먼지가 일고, 조각이 줄지어 적에게 날아간다.</summary>
    public static void Slam(Vector3 feet, Vector3 target, Color color, float travelTime)
    {
        Fx.Play(Fx.Clip.Land, Front(feet + Vector3.up * 0.15f, 1f), _dust, 1f);
        Fx.Bolt(feet + Vector3.up * 0.3f, target, color, 4, travelTime, 0.3f, 0.05f);
    }

    /// <summary>기본 공격이 맞았다.</summary>
    public static void Hit(Vector3 at, Vector3 from, float size)
    {
        Fx.Play(Fx.Clip.Slash, Front(at, size), _gold, 1.5f * size, Random.Range(-25f, 25f));
        Fx.Chips(at, _gold, 5, 6f, 0.15f, 0.35f, Direction(from, at), 80f);
    }

    /// <summary>치명타: 흰 십자 베기와 별.</summary>
    public static void Critical(Vector3 at, Vector3 from, float size)
    {
        Fx.Play(Fx.Clip.Cross, Front(at, size), _white, 2.2f * size);
        Fx.Icon(PixelArt.Star, Beside(at, size, Foe), 1.2f);
        Fx.Chips(at, _gold, 9, 8f, 0.22f, 0.45f, Direction(from, at), 110f);
    }

    /// <summary>강강약약(나보다 체력이 많은 적): 파란 번개가 내리꽂힌다.</summary>
    public static void GiantSlayer(Vector3 at, float size)
    {
        Fx.Play(Fx.Clip.Bolt, Front(at + Vector3.up * (0.7f * size), size), _blue, 1.7f * size);
        Fx.Icon(PixelArt.Up, Beside(at, size, Foe) + Vector3.up * (0.7f * size));
    }

    /// <summary>미다스의 손: 금화가 튄다.</summary>
    public static void Midas(Vector3 at, float size)
    {
        Fx.Icon(PixelArt.Coin, Beside(at, size, Foe) + Vector3.down * (0.6f * size));
        Fx.Chips(at, _gold, 4, 4.5f, 0.15f, 0.5f, Vector3.up, 50f);
    }

    /// <summary>피의 갈망: 적에게서 붉은 조각이 빨려 온다.</summary>
    public static void LifeSteal(Vector3 enemy, Vector3 player, float travelTime)
    {
        Fx.Bolt(enemy, player, _red, 4, travelTime, 0.22f, 0.15f);
    }

    /// <summary>빨려 온 피가 몸에 닿았다.</summary>
    public static void LifeStealArrive(Vector3 player)
    {
        Fx.Play(Fx.Clip.Pickup, Front(player, 1f), _red, 0.9f);
        Fx.Icon(PixelArt.Drop, Beside(player, 1f, Me));
    }

    /// <summary>반격: 푸른 찌르기.</summary>
    public static void Counter(Vector3 at, Vector3 from, float size)
    {
        Fx.Play(Fx.Clip.Thrust, Front(at, size), _cyan, 1.3f * size, Fx.ScreenAngle(from, at));
        Fx.Icon(PixelArt.Sword, Beside(at, size, Foe), 1.1f);
        Fx.Chips(at, _cyan, 6, 8f, 0.18f, 0.4f, Direction(from, at), 70f);
    }
    #endregion

    #region 회복
    public static void Heal(Vector3 center)
    {
        Fx.Play(Fx.Clip.Sparkle, Front(center, 1f), _green, 1.5f);
        Fx.Icon(PixelArt.Plus, Beside(center, 1f, Me), 1.1f);
        Fx.Pluses(center, _green, 4, 0.6f);
    }

    /// <summary>보스의 회복.</summary>
    public static void BossHeal(Vector3 center, float size)
    {
        Fx.Play(Fx.Clip.Sparkle, Front(center, size), _green, 1.5f * size);
        Fx.Icon(PixelArt.Plus, Beside(center, size, Foe), 1.3f);
        Fx.Pluses(center, _green, 6, 0.5f * size);
    }
    #endregion

    #region 적의 차례
    /// <summary>적이 힘을 모은다. (공격 준비 동안 몇 번 부른다)</summary>
    public static void Charge(Vector3 at, Color color, float size)
    {
        // 바깥에서 안으로 모여드는 조각
        for (int i = 0; i < 3; i++)
        {
            Vector3 from = at + Random.onUnitSphere * (1.4f * size);
            Fx.Bolt(from, at, color, 1, 0.22f, 0.2f * size, 0f);
        }
    }

    /// <summary>적의 공격을 그대로 맞았다: 붉은 할퀸 자국.</summary>
    public static void PlayerHit(Vector3 at, Vector3 from, Color color, bool heavy)
    {
        Fx.Play(Fx.Clip.Claw, Front(at, 1f), _red, heavy ? 2.1f : 1.6f);
        Fx.Chips(at, color, heavy ? 8 : 5, 7f, 0.18f, 0.4f, Direction(from, at), 90f);
    }

    /// <summary>완벽한 패링: 쨍 하고 튕겨 낸다.</summary>
    public static void ParryPerfect(Vector3 at, Vector3 from)
    {
        Fx.Play(Fx.Clip.Parry, Front(at, 1f), _cyan, 2f);
        Fx.Icon(PixelArt.Shield, Beside(at, 1f, Me), 1.2f);
        Fx.Chips(at, _white, 6, 9f, 0.18f, 0.4f, Direction(at, from), 75f);
    }

    /// <summary>막기: 절반만 막았다.</summary>
    public static void ParryGood(Vector3 at, Vector3 from)
    {
        Fx.Play(Fx.Clip.Guard, Front(at, 1f), _blue, 1.5f);
        Fx.Chips(at, _blue, 3, 6f, 0.15f, 0.35f, Direction(at, from), 80f);
    }

    /// <summary>비눗방울이 공격을 막고 터졌다.</summary>
    public static void Bubble(Vector3 center)
    {
        Fx.Play(Fx.Clip.Parry, Front(center, 1f), _cyan, 1.8f);
        Fx.Icon(PixelArt.Bubble, Beside(center, 1f, Me), 1.2f);
        Fx.Chips(center, _cyan, 5, 3.5f, 0.15f, 0.5f);
    }

    /// <summary>뺀질이: 옆으로 피했다. 떠난 자리에 바람 줄과 먼지가 남는다.</summary>
    public static void Dodge(Vector3 center, Vector3 side)
    {
        Fx.Icon(PixelArt.Dash, center - side * 0.6f, 1.3f, 0.45f);
        Fx.Play(Fx.Clip.Poof, Front(center + Vector3.down * 0.25f, 1f), _dust, 0.7f);
    }

    /// <summary>독: 적의 몸에서 보랏빛 방울이 올라온다.</summary>
    public static void Poison(Vector3 at, float size)
    {
        Fx.Icon(PixelArt.Poison, Beside(at, size, Foe), 1.1f);
        Fx.Floaters(at, _purple, 5, 0.5f * size);
    }

    /// <summary>가시 갑옷: 내 몸에서 가시가 날아가 적을 찌른다.</summary>
    public static void Thorns(Vector3 player, Vector3 enemy, float travelTime)
    {
        Fx.Bolt(player, enemy, _green, 4, travelTime, 0.22f, 0.15f);
    }

    /// <summary>가시에 찔렸다.</summary>
    public static void ThornsHit(Vector3 at, float size)
    {
        Fx.Play(Fx.Clip.Spark, Front(at, size), _green, 1.2f * size);
        Fx.Icon(PixelArt.Spike, Beside(at, size, Foe), 1.1f);
    }

    /// <summary>데미갓: 죽지 않고 버텼다. 금빛 번개와 왕관.</summary>
    public static void DemiGod(Vector3 center)
    {
        Fx.Play(Fx.Clip.Bolt, Front(center + Vector3.up * 0.9f, 1f), _gold, 2.2f);
        Fx.Icon(PixelArt.Crown, Beside(center, 1f, Me), 1.3f, 1f);
        Fx.Chips(center, _gold, 8, 5f, 0.2f, 0.6f, Vector3.up, 70f);
    }
    #endregion

    #region 쓰러짐
    /// <summary>쓰러졌다: 그 색으로 펑.</summary>
    public static void Defeat(Vector3 at, Color color, float size)
    {
        Fx.Play(Fx.Clip.Burst, Front(at + Vector3.up * (0.2f * size), size), color, 2f * size);
        Fx.Icon(PixelArt.Skull, at + Vector3.up * (1.5f * size), 1.2f, 0.9f);
        Fx.Chips(at, color, 10, 7f, 0.22f, 0.6f);
    }

    /// <summary>돈을 얻었다: 금화가 솟는다.</summary>
    public static void Reward(Vector3 at)
    {
        Fx.Play(Fx.Clip.Pickup, Front(at, 1f), _gold, 1.4f);
        Fx.Icon(PixelArt.Coin, Beside(at, 1f, Me), 1.3f);
        Fx.Chips(at, _gold, 5, 4.5f, 0.15f, 0.6f, Vector3.up, 45f);
    }
    #endregion
}
