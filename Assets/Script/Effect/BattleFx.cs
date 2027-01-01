using UnityEngine;

/// <summary>
/// 전투에 쓰는 이펙트 묶음. Fx 의 기본 모양(불똥, 고리, 번쩍임, 베는 자국...)을 조합해서 상황마다 다른 모습을 만든다.
/// 무엇을 썼는지(기본 공격, 치명타, 회복)와 어떤 아이템이 발동했는지(미다스, 흡혈, 독, 가시, 비눗방울...)에 따라 색과 모양이 다르다.
/// 위치는 전부 월드 좌표다.
/// </summary>
public static class BattleFx
{
    private static readonly Color _white = new Color(1f, 1f, 1f, 1f);
    private static readonly Color _gold = new Color(1f, 0.8f, 0.2f, 1f);
    private static readonly Color _hot = new Color(1f, 0.42f, 0.12f, 1f);
    private static readonly Color _red = new Color(1f, 0.2f, 0.22f, 1f);
    private static readonly Color _green = new Color(0.4f, 1f, 0.5f, 1f);
    private static readonly Color _cyan = new Color(0.45f, 0.9f, 1f, 1f);
    private static readonly Color _purple = new Color(0.75f, 0.4f, 1f, 1f);
    private static readonly Color _blue = new Color(0.4f, 0.6f, 1f, 1f);

    private static Vector3 Direction(Vector3 from, Vector3 to)
    {
        Vector3 direction = to - from;
        return direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector3.forward;
    }

    #region 내 공격
    /// <summary>뛰어오르는 순간: 발밑에서 먼지가 인다.</summary>
    public static void Jump(Vector3 feet)
    {
        Fx.Dust(feet, new Color(1f, 1f, 1f, 0.3f), 6, 2.2f, 0.4f, 0.4f);
        Fx.Ring(feet, new Color(1f, 1f, 1f, 0.5f), 1.6f, 0.25f, true);
    }

    /// <summary>내려찍는 순간: 바닥에 충격파가 퍼지고, 빛줄기가 적에게 날아간다.</summary>
    public static void Slam(Vector3 feet, Vector3 target, Color color, float travelTime)
    {
        Fx.Ring(feet, color, 3.4f, 0.35f, true);
        Fx.Ring(feet, _white, 2f, 0.22f, true);
        Fx.Dust(feet, new Color(1f, 1f, 1f, 0.35f), 10, 3.6f, 0.5f, 0.5f);
        Fx.Sparks(feet, color, 10, 4.5f, 0.14f, 0.35f, Vector3.up, 80f);
        Fx.Bolt(feet + Vector3.up * 0.3f, target, color, 9, travelTime, 0.3f, 0.2f);
        Fx.Bolt(feet + Vector3.up * 0.3f, target, _white, 3, travelTime, 0.42f, 0.05f);
    }

    /// <summary>기본 공격이 맞았다.</summary>
    public static void Hit(Vector3 at, Vector3 from, float size)
    {
        Vector3 direction = Direction(from, at);
        Fx.Flash(at, _white, 1.5f * size, 0.1f);
        Fx.Slash(at, _gold, 2f * size, Random.Range(20f, 70f), 0.2f);
        Fx.Ring(at, _gold, 2.3f * size, 0.3f);
        Fx.Sparks(at, _gold, 16, 7.5f, 0.16f * size, 0.4f, direction, 80f);
        Fx.Dots(at, _white, 6, 2.5f, 0.2f * size, 0.4f);
    }

    /// <summary>치명타: 붉은 십자 베기와 큰 폭발.</summary>
    public static void Critical(Vector3 at, Vector3 from, float size)
    {
        Vector3 direction = Direction(from, at);
        Fx.Flash(at, _white, 3.2f * size, 0.14f);
        Fx.Slash(at, _hot, 3f * size, 45f, 0.26f);
        Fx.Slash(at, _red, 3f * size, 135f, 0.26f);
        Fx.Ring(at, _hot, 3.6f * size, 0.4f);
        Fx.Ring(at, _white, 2.2f * size, 0.25f);
        Fx.Sparks(at, _hot, 34, 11f, 0.2f * size, 0.55f, direction, 110f);
        Fx.Stars(at, _gold, 12, 5f, 0.5f * size, 0.6f, 0.3f * size);
    }

    /// <summary>강강약약(나보다 체력이 많은 적): 파란 충격이 한 겹 더 퍼진다.</summary>
    public static void GiantSlayer(Vector3 at, float size)
    {
        Fx.Ring(at, _blue, 4.2f * size, 0.45f);
        Fx.Sparks(at, _blue, 14, 8f, 0.16f * size, 0.5f);
    }

    /// <summary>미다스의 손: 금화가 튄다.</summary>
    public static void Midas(Vector3 at, float size)
    {
        Fx.Stars(at, _gold, 14, 4.5f, 0.42f, 0.7f, 0.4f * size);
        Fx.Dots(at, _gold, 12, 4f, 0.24f, 0.7f, Vector3.up, 70f);
    }

    /// <summary>피의 갈망: 적에게서 붉은 빛이 빨려 온다.</summary>
    public static void LifeSteal(Vector3 enemy, Vector3 player, float travelTime)
    {
        Fx.Bolt(enemy, player, _red, 12, travelTime, 0.26f, 0.5f);
    }

    /// <summary>빨려 온 피가 몸에 닿았다.</summary>
    public static void LifeStealArrive(Vector3 player)
    {
        Fx.Ring(player, _red, 1.8f, 0.3f);
        Fx.Pluses(player, _red, 5, 0.45f, 0.26f, 0.7f);
    }

    /// <summary>반격: 푸른 베기.</summary>
    public static void Counter(Vector3 at, Vector3 from, float size)
    {
        Vector3 direction = Direction(from, at);
        Fx.Flash(at, _white, 2.4f * size, 0.12f);
        Fx.Slash(at, _cyan, 2.8f * size, Random.Range(-30f, 30f), 0.24f);
        Fx.Ring(at, _cyan, 3f * size, 0.35f);
        Fx.Sparks(at, _cyan, 24, 10f, 0.18f * size, 0.5f, direction, 70f);
    }
    #endregion

    #region 회복
    public static void Heal(Vector3 center)
    {
        Vector3 feet = center + Vector3.down * 0.45f;
        Fx.Ring(feet, _green, 3f, 0.5f, true);
        Fx.Pluses(center, _green, 12, 0.6f, 0.3f, 1f);
        Fx.Dots(center, _green, 14, 1.6f, 0.18f, 0.9f, Vector3.up, 50f);
    }

    /// <summary>보스의 회복.</summary>
    public static void BossHeal(Vector3 center, float size)
    {
        Fx.Ring(center + Vector3.down * 0.4f * size, _green, 3f * size, 0.6f, true);
        Fx.Pluses(center, _green, 18, 0.5f * size, 0.42f, 1.2f);
        Fx.Dots(center, _green, 20, 2.2f, 0.22f, 1f, Vector3.up, 60f);
    }
    #endregion

    #region 적의 차례
    /// <summary>적이 힘을 모은다. (공격 준비 동안 몇 번 부른다)</summary>
    public static void Charge(Vector3 at, Color color, float size)
    {
        // 바깥에서 안으로 모여드는 빛
        for (int i = 0; i < 4; i++)
        {
            Vector3 from = at + Random.onUnitSphere * (1.3f * size);
            Fx.Bolt(from, at, color, 1, 0.22f, 0.2f * size, 0f);
        }
    }

    /// <summary>적의 공격을 그대로 맞았다.</summary>
    public static void PlayerHit(Vector3 at, Vector3 from, Color color, bool heavy)
    {
        Vector3 direction = Direction(from, at);
        float scale = heavy ? 1.5f : 1f;
        Fx.Flash(at, _white, 2f * scale, 0.1f);
        Fx.Slash(at, _red, 2.4f * scale, Random.Range(100f, 160f), 0.22f);
        Fx.Ring(at, color, 2.8f * scale, 0.35f);
        Fx.Sparks(at, _red, heavy ? 30 : 18, 9f, 0.18f, 0.5f, direction, 90f);
    }

    /// <summary>완벽한 패링: 쨍 하고 튕겨 낸다.</summary>
    public static void ParryPerfect(Vector3 at, Vector3 from)
    {
        Vector3 back = Direction(at, from);
        Fx.Flash(at, _white, 3.4f, 0.14f);
        Fx.Stars(at, _white, 3, 0.4f, 2.2f, 0.3f);
        Fx.Ring(at, _cyan, 3.6f, 0.4f);
        Fx.Ring(at, _white, 2f, 0.22f);
        Fx.Sparks(at, _cyan, 28, 12f, 0.2f, 0.5f, back, 75f);
        Fx.Stars(at, _gold, 8, 5f, 0.4f, 0.55f);
    }

    /// <summary>막기: 절반만 막았다.</summary>
    public static void ParryGood(Vector3 at, Vector3 from)
    {
        Vector3 back = Direction(at, from);
        Fx.Flash(at, _blue, 1.8f, 0.1f);
        Fx.Ring(at, _blue, 2.4f, 0.3f);
        Fx.Sparks(at, _blue, 12, 7f, 0.15f, 0.4f, back, 80f);
    }

    /// <summary>비눗방울이 공격을 막고 터졌다.</summary>
    public static void Bubble(Vector3 center)
    {
        Fx.Ring(center, _cyan, 3.4f, 0.5f);
        Fx.Ring(center, _white, 2.6f, 0.35f);
        for (int i = 0; i < 14; i++)
        {
            Vector3 at = center + Random.onUnitSphere * 0.9f;
            Fx.Ring(at, _cyan, Random.Range(0.25f, 0.6f), Random.Range(0.35f, 0.7f));
        }
        Fx.Dots(center, _cyan, 14, 3.5f, 0.16f, 0.6f);
    }

    /// <summary>뺀질이: 옆으로 피했다. 지나간 자리에 잔상이 남는다.</summary>
    public static void Dodge(Vector3 center, Vector3 side)
    {
        for (int i = 0; i < 6; i++)
        {
            Fx.Flash(center + side * (i * 0.12f), new Color(0.7f, 0.9f, 1f, 0.5f), 1.1f, 0.25f + i * 0.03f);
        }
        Fx.Dust(center + Vector3.down * 0.45f, new Color(1f, 1f, 1f, 0.3f), 6, 2.5f);
    }

    /// <summary>독: 적의 몸에서 보랏빛 방울이 올라온다.</summary>
    public static void Poison(Vector3 at, float size)
    {
        Fx.Dots(at, _purple, 12, 1.4f, 0.26f, 0.9f, Vector3.up, 60f);
        for (int i = 0; i < 5; i++)
        {
            Fx.Ring(at + Random.insideUnitSphere * (0.5f * size), _purple, Random.Range(0.2f, 0.45f), Random.Range(0.4f, 0.8f));
        }
    }

    /// <summary>가시 갑옷: 내 몸에서 가시가 튀어나와 적을 찌른다.</summary>
    public static void Thorns(Vector3 player, Vector3 enemy, float travelTime)
    {
        Vector3 direction = Direction(player, enemy);
        Fx.Sparks(player, _green, 18, 8f, 0.2f, 0.35f, direction, 55f);
        Fx.Bolt(player, enemy, _green, 6, travelTime, 0.24f, 0.3f);
    }

    /// <summary>가시에 찔렸다.</summary>
    public static void ThornsHit(Vector3 at, float size)
    {
        Fx.Ring(at, _green, 1.8f * size, 0.28f);
        Fx.Sparks(at, _green, 12, 6f, 0.15f * size, 0.4f);
    }

    /// <summary>데미갓: 죽지 않고 버텼다.</summary>
    public static void DemiGod(Vector3 center)
    {
        Fx.Flash(center, _gold, 4f, 0.3f);
        Fx.Ring(center, _gold, 4.5f, 0.6f);
        Fx.Ring(center, _white, 3f, 0.4f);
        Fx.Stars(center, _gold, 16, 4f, 0.5f, 0.9f, 0.4f);
    }
    #endregion

    #region 쓰러짐
    /// <summary>적이 쓰러졌다.</summary>
    public static void Defeat(Vector3 at, Color color, float size)
    {
        Fx.Flash(at, _white, 3f * size, 0.16f);
        Fx.Ring(at, color, 4f * size, 0.5f);
        Fx.Sparks(at, color, 30, 9f, 0.2f * size, 0.7f);
        Fx.Dots(at, color, 20, 4f, 0.3f * size, 0.8f);
        Fx.Stars(at, _gold, 10, 4f, 0.45f, 0.8f, 0.3f * size);
    }

    /// <summary>돈을 얻었다: 금화가 솟는다.</summary>
    public static void Reward(Vector3 at)
    {
        Fx.Stars(at, _gold, 12, 3.5f, 0.4f, 0.9f, 0.3f);
        Fx.Dots(at, _gold, 16, 4.5f, 0.24f, 0.9f, Vector3.up, 45f);
    }
    #endregion
}
