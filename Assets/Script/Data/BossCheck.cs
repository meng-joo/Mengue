using UnityEngine;

/// <summary>
/// 지금의 나로 이 층의 보스를 이길 만한지 어림한다 (보스 칸의 "지금은 너무 세다").
/// 보스를 쓰러뜨리는 동안 맞을 피해와, 지금의 체력과 회복 스킬로 버틸 수 있는 피해를 견준다. 막는 솜씨는 실제로 막아 온 비율이다 (<see cref="Profile.ReportRing"/>).
/// 콤보와 필살기는 넣지 않는다 (잘 막아야 쌓이는 것이라 처음 하는 사람에게는 없는 것과 같다). 그래서 조금 박하게 본다.
/// 알려 주기만 하고 막지는 않는다. 화면에 수치는 쓰지 않는다.
/// 식을 고치면 Tools/balance_sim.py 의 boss_odds 도 함께 고친다.
/// </summary>
public static class BossCheck
{
    /// <summary>보스 칸에 붙일 말. 해볼 만하면 null 이다.</summary>
    public static string Warning()
    {
        int needed;
        if (Ratio(out needed) < GameBalance.BossWarnRatio) return "지금은 너무 세다";
        if (GameManager.Run.skillCount[GameBalance.SkillAttack] < needed * GameBalance.BossWarnSkills) return "공격 스킬이 모자라다";
        return null;
    }

    /// <summary>버틸 수 있는 피해 / 맞을 피해. 클수록 쉽다. needed: 기본 공격만으로 쓰러뜨리는 데 드는 공격의 수.</summary>
    public static float Ratio(out int needed)
    {
        RunData run = GameManager.Run;
        ProfileData skill = Profile.Data;
        EnemyDataSO data = GameManager.instance.bossEnemyData;
        EnemyKind kind = EnemyKinds.Boss(GameManager.Floor);
        int level = GameManager.FieldLevel;
        float health = Mathf.RoundToInt(data.Health(level) * kind.health);

        // 내가 한 번 때리는 피해
        int defence = Mathf.RoundToInt(Mathf.RoundToInt(data.Defence(level) * kind.defence) * (1f - GameManager.GearBonus(GearPower.Pierce)));
        float hit = GameBalance.PlayerHit(GameManager.AttackNow, defence);
        if (GameManager.passive_David && GameManager.MaxHealth < health) hit *= GameBalance.GiantSlayerMultiplier;
        hit *= 1f + GameManager.CriticalChance * (GameBalance.CriticalMultiplier - 1f);
        hit *= 1f + GameManager.GearBonus(GearPower.BossHit);
        if (GameManager.passive_Midas) hit *= 1f + GameBalance.MidasRatio(run.money);

        // 보스가 한 차례에 주는 피해
        float open = 1f - skill.perfectRate - skill.guardRate;      // 그대로 맞는 비율
        float hurt = GameBalance.EnemyHit(GameBalance.EnemyPower(Mathf.RoundToInt(data.Attack(level) * kind.power), true), GameManager.Defence, true);
        if (kind.Has(EnemyTrait.Twice)) hurt *= GameBalance.BossTwiceFirst + GameBalance.BossTwiceSecond;
        if (kind.Has(EnemyTrait.Rage)) hurt *= 1f + GameBalance.RageBonus * 0.5f;
        if (GameManager.passive_Poison) hurt *= 1f - GameBalance.PoisonChance * (1f - GameBalance.PoisonDamageMultiplier);
        hurt *= (1f - GameManager.GearBonus(GearPower.BossArmor)) * (1f - GameManager.DodgeChance) * (open + skill.guardRate * GameManager.GuardRatio);
        if (kind.Has(EnemyTrait.Venom)) hurt += GameManager.MaxHealth * GameBalance.VenomRatio * open;

        // 보스가 회복하거나 껍질로 버티는 만큼 더 때려야 한다. 가시는 맞을 때마다 조금 돕는다
        if (kind.Has(EnemyTrait.Heal)) health *= 1f + GameBalance.BossMaxHeal * GameBalance.BossHealRatio;
        if (kind.Has(EnemyTrait.Regen)) hit -= health * GameBalance.RegenRatio;
        if (kind.Has(EnemyTrait.Shell)) health += hit * (1f - GameBalance.ShellCut);
        if (kind.Has(EnemyTrait.ShellAgain)) hit *= 1f - (1f - GameBalance.ShellCut) / (GameBalance.ShellRegrow + 1f);
        hit += hurt * GameManager.ReflectRatio;
        needed = hit > 0f ? Mathf.CeilToInt(health / hit) : 999;

        // 버틸 수 있는 피해. 회복 스킬은 한 차례를 쓰므로 그동안 맞는 것을 뺀다
        hurt = Mathf.Max(hurt * 0.1f, hurt - hit * ((GameManager.passive_Boold ? GameBalance.LifeStealRatio : 0f) + GameManager.GearBonus(GearPower.LifeSteal)));
        float heal = GameManager.MaxHealth * GameBalance.HealSkillRatio * (1f + GameManager.GearBonus(GearPower.HealUp));
        float life = run.health + run.skillCount[GameBalance.SkillHeal] * Mathf.Max(0f, heal - hurt);
        if (GameManager.passive_DemiGod) life += hurt;

        float turns = needed - 1;       // 마지막 공격 뒤에는 보스의 차례가 오지 않는다
        if (GameBalance.EnemyStrikesFirst(false, Mathf.Max(1, data.Speed(level) + kind.speed), GameManager.Speed)) turns += 1f;
        if (GameManager.passive_Bouble) turns -= 1f;
        return life / Mathf.Max(0.01f, hurt * Mathf.Max(0.5f, turns));
    }
}
