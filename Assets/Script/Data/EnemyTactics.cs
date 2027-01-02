using UnityEngine;

/// <summary>
/// 전투 하나에서 적의 특징(<see cref="EnemyTrait"/>)이 쓰는 상태와 판단. 전투마다 새로 만든다.
/// 무엇을 할지(<see cref="Next"/>)와 얼마나 세게 할지만 정하고, 화면에 보여 주는 것은 SkillUI 가 한다.
/// </summary>
public class EnemyTactics
{
    public enum Move
    {
        /// <summary>때린다.</summary>
        Attack,
        /// <summary>졸아서 쉰다.</summary>
        Sleep,
        /// <summary>힘을 모은다. 다음에 크게 때린다.</summary>
        Charge,
        /// <summary>심지가 타들어 간다.</summary>
        Fuse,
        /// <summary>터진다.</summary>
        Explode,
        /// <summary>도망친다.</summary>
        Flee,
        /// <summary>위기에 몰려 회복한다 (보스).</summary>
        Heal,
        /// <summary>나를 따라 회복한다.</summary>
        CopyHeal,
    }

    private readonly Enemy _enemy;
    private int _turns;             // 지금까지의 적의 차례
    private bool _slept;            // 바로 앞 차례에 졸았다 (이어서 졸지는 않는다)
    private int _shellIn;           // 껍질이 다시 생기기까지 남은 적의 차례
    private bool _hopped;           // 바로 앞 공격을 피했다 (이어서 피하지는 않는다)
    private bool _freshVenom;       // 이번 차례에 막 독에 걸렸다 (다음 차례부터 아프다)

    /// <summary>껍질이 아직 깨지지 않았다.</summary>
    public bool Shell { get; private set; }
    /// <summary>힘을 모아 두었다. 이번 공격이 크다.</summary>
    public bool Charged { get; private set; }
    /// <summary>터지기까지 남은 적의 차례.</summary>
    public int Fuse { get; private set; }
    /// <summary>나에게서 훔쳐 간 돈.</summary>
    public int Stolen { get; set; }
    /// <summary>내가 독에 걸려 있는 남은 차례.</summary>
    public int Venom { get; private set; }
    /// <summary>손이 얼어서 이번 내 차례에는 회복할 수 없다.</summary>
    public bool Frozen { get; set; }
    /// <summary>바로 앞의 내 차례에 회복했다 / 필살기를 썼다 (따라쟁이가 본다).</summary>
    public bool PlayerHealed { get; private set; }
    public bool PlayerCommanded { get; private set; }

    public EnemyTactics(Enemy enemy)
    {
        _enemy = enemy;
        Shell = Has(EnemyTrait.Shell);
        Fuse = GameBalance.BombFuse;
    }

    public bool Has(EnemyTrait trait)
    {
        return _enemy.Kind.Has(trait);
    }

    #region 내 차례에 일어난 일
    /// <summary>내가 행동을 시작했다. 얼었던 손은 이 차례가 지나면 녹는다.</summary>
    public void OnPlayerAct(bool healed, bool commanded)
    {
        PlayerHealed = healed;
        PlayerCommanded = commanded;
        Frozen = false;
    }

    /// <summary>이 공격을 폴짝 피하는지. 필살기와 전투의 첫 공격은 피하지 못하고, 이어서 두 번 피하지도 않는다.</summary>
    public bool Hops(bool command, bool first)
    {
        _hopped = !_hopped && !command && !first && Has(EnemyTrait.Hop) && Random.value < GameBalance.HopChance;
        return _hopped;
    }

    /// <summary>껍질이 있으면 그 공격의 피해를 줄이고 껍질은 깨진다. 깨졌으면 true. pierce: 방어를 무시하는 공격이라 껍질도 뚫는다.</summary>
    public bool BreakShell(ref int damage, bool pierce = false)
    {
        if (!Shell) return false;

        Shell = false;
        _shellIn = GameBalance.ShellRegrow;
        if (!pierce) damage = Mathf.Max(1, Mathf.RoundToInt(damage * GameBalance.ShellCut));
        return true;
    }
    #endregion

    #region 적의 차례
    /// <summary>이번 적의 차례에 무엇을 할지.</summary>
    public Move Next()
    {
        _turns++;
        if (_enemy is Boss boss && Has(EnemyTrait.Heal) && boss.WantsToHeal()) return Move.Heal;
        if (Has(EnemyTrait.Coward) && _turns > GameBalance.CowardTurns) return Move.Flee;
        if (Has(EnemyTrait.Copy) && PlayerHealed && _enemy.Health < _enemy.MaxHealth) return Move.CopyHeal;

        if (Has(EnemyTrait.Bomb))
        {
            Fuse--;
            return Fuse > 0 ? Move.Fuse : Move.Explode;
        }
        if (Has(EnemyTrait.Charge))
        {
            Charged = !Charged;
            return Charged ? Move.Charge : Move.Attack;
        }
        if (Has(EnemyTrait.Sleepy))
        {
            _slept = !_slept && Random.value < GameBalance.SleepChance;
            if (_slept) return Move.Sleep;
        }
        return Move.Attack;
    }

    /// <summary>한 차례에 몇 번 때리는지.</summary>
    public int Hits
    {
        get { return Has(EnemyTrait.Twice) ? 2 : 1; }
    }

    /// <summary>이번 공격의 피해에 곱하는 값. hit: 이번 차례의 몇 번째인지 (0부터).</summary>
    public float Scale(int hit)
    {
        float scale = 1f;
        if (Has(EnemyTrait.Twice)) scale *= _enemy.IsBoss ? (hit == 0 ? GameBalance.BossTwiceFirst : GameBalance.BossTwiceSecond) : GameBalance.TwiceScale;
        if (Has(EnemyTrait.Charge)) scale *= GameBalance.ChargeScale;
        if (Has(EnemyTrait.Bomb)) scale *= GameBalance.BombScale;
        if (Has(EnemyTrait.Copy) && PlayerCommanded) scale *= GameBalance.CopyCommandScale;
        if (Has(EnemyTrait.Rage)) scale *= 1f + GameBalance.RageBonus * (1f - Mathf.Clamp01(_enemy.Health / (float)Mathf.Max(1, _enemy.MaxHealth)));
        return scale;
    }

    /// <summary>나를 독에 걸리게 한다.</summary>
    public void Poison()
    {
        if (Venom == 0) _freshVenom = true;
        Venom = GameBalance.VenomTurns;
    }

    /// <summary>적의 차례가 끝날 때: 내 몸의 독이 한 번 돌았으면 true.</summary>
    public bool VenomTick()
    {
        if (Venom <= 0) return false;
        if (_freshVenom)
        {
            _freshVenom = false;
            return false;
        }
        Venom--;
        return true;
    }

    /// <summary>적의 차례가 끝날 때: 깨진 껍질이 다시 생겼으면 true.</summary>
    public bool RegrowShell()
    {
        if (Shell || !Has(EnemyTrait.ShellAgain) || --_shellIn > 0) return false;
        Shell = true;
        return true;
    }
    #endregion
}
