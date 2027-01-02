using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>적의 특징. 한 종류가 여러 개를 가질 수 있다 (보스). 무엇을 하는지는 EnemyTactics, 수치는 GameBalance 의 "적의 특징" 구역.</summary>
[Flags]
public enum EnemyTrait
{
    None = 0,
    /// <summary>가끔 졸아서 차례를 쉰다.</summary>
    Sleepy = 1 << 0,
    /// <summary>처음 맞는 공격을 껍질이 거의 막는다.</summary>
    Shell = 1 << 1,
    /// <summary>깨진 껍질이 몇 차례 뒤에 다시 생긴다.</summary>
    ShellAgain = 1 << 2,
    /// <summary>필드에서는 나를 보면 도망치고, 전투에서도 몇 차례 뒤에 도망친다.</summary>
    Coward = 1 << 3,
    /// <summary>그대로 맞으면 돈을 훔쳐 간다. 잡으면 돌려받는다.</summary>
    Thief = 1 << 4,
    /// <summary>필드에서 멀리까지 본다.</summary>
    WideEye = 1 << 5,
    /// <summary>때리면 가시에 나도 찔린다.</summary>
    Thorns = 1 << 6,
    /// <summary>자기 차례마다 조금 회복한다.</summary>
    Regen = 1 << 7,
    /// <summary>한 차례에 두 번 때린다.</summary>
    Twice = 1 << 8,
    /// <summary>그대로 맞으면 그만큼 회복한다.</summary>
    Drain = 1 << 9,
    /// <summary>기본 공격을 가끔 피한다 (필살기는 못 피한다).</summary>
    Hop = 1 << 10,
    /// <summary>그대로 맞으면 독에 걸려서 몇 차례 동안 체력이 준다.</summary>
    Venom = 1 << 11,
    /// <summary>한 차례 힘을 모으고 다음 차례에 크게 때린다.</summary>
    Charge = 1 << 12,
    /// <summary>몇 차례 뒤에 터진다. 터지면 돈을 주지 않는다.</summary>
    Bomb = 1 << 13,
    /// <summary>그대로 맞으면 얼어서 다음 내 차례에 회복하지 못한다.</summary>
    Freeze = 1 << 14,
    /// <summary>그대로 맞으면 공격 스킬을 하나 먹어 버린다.</summary>
    Eat = 1 << 15,
    /// <summary>막기 고리가 빠르고, 늘 갑자기 줄어든다.</summary>
    QuickRing = 1 << 16,
    /// <summary>막기 고리가 줄어들다가 중간에 사라진다.</summary>
    HideRing = 1 << 17,
    /// <summary>체력이 줄수록 세게 때린다.</summary>
    Rage = 1 << 18,
    /// <summary>나를 따라 한다: 내가 회복하면 회복하고, 필살기를 쓰면 더 세게 때린다.</summary>
    Copy = 1 << 19,
    /// <summary>위기에 몰리면 회복한다 (보스).</summary>
    Heal = 1 << 20,
    /// <summary>늘 아이템을 떨어뜨린다.</summary>
    Loot = 1 << 21,
}

/// <summary>적 한 종류. 능력치는 모두 "같은 레벨의 흐헹헹(보스는 뽀스)"에 대한 배율이다.</summary>
public class EnemyKind
{
    /// <summary>번호 (<see cref="EnemyKinds.All"/> 에서의 자리). 기록(Profile)에 저장된다.</summary>
    public int id;
    /// <summary>화면에 나오는 이름. 마음대로 바꿔도 된다.</summary>
    public string name;
    /// <summary>얼굴 그림의 이름 (<see cref="EnemyArt"/>). 이름을 바꿔도 이것은 그대로 둔다.</summary>
    public string face;
    /// <summary>공격의 이름.</summary>
    public string attack;
    /// <summary>어떤 적인지 한두 마디 (처음 만났을 때의 대사, 적 정보, 도감). 정확한 수치는 쓰지 않는다.</summary>
    public string hint;
    public EnemyTrait traits;
    public bool boss;

    /// <summary>처음 나오는 층 (지하 몇 층). 보스는 그 층의 보스다.</summary>
    public int floor = 1;
    /// <summary>적 레벨이 이만큼은 되어야 나온다 (처음 몇 분은 단순한 적만 나오게).</summary>
    public int level;
    /// <summary>얼마나 자주 나오는지. 0 이면 돌아다니지 않는다 (상자에 숨은 적).</summary>
    public int weight = 3;
    /// <summary>깊은 층에서도 처음과 똑같이 나온다.</summary>
    public bool everywhere;

    public float health = 1f;
    public float power = 1f;
    public float defence = 1f;
    public float money = 1f;
    public int speed;
    /// <summary>몸의 크기.</summary>
    public float size = 1f;

    public Color color = Color.white;
    public Color accent = Color.white;

    /// <summary>이 적에게 그대로 맞았을 때의 그림과 크기, 색. 아이콘은 없어도 된다.</summary>
    public Fx.Clip clip = Fx.Clip.Burst;
    public float clipSize = 3.4f;
    public Color clipColor;
    public Func<Sprite> icon;

    /// <summary>프리팹의 그림과 재질을 그대로 쓴다 (2022년부터 있던 흐헹헹과 뽀스). 이름과 공격의 이름도 데이터 에셋(Assets/So)의 것이다.</summary>
    public bool original;

    public bool Has(EnemyTrait trait)
    {
        return (traits & trait) != 0;
    }
}

/// <summary>
/// 적의 종류 모음. 층이 깊어질수록 새 종류가 나온다 (<see cref="Roll"/>).
/// 종류를 늘리려면: 아래 표의 끝에 더하고(번호가 기록에 저장되므로 순서를 바꾸지 않는다) → EnemyArt 에 얼굴 → balance_sim.py 의 KINDS.
/// 새 특징이 필요하면 EnemyTrait 에 더하고 EnemyTactics 와 SkillUI 에서 쓴다.
/// </summary>
public static class EnemyKinds
{
    private static Color Hex(int rgb)
    {
        return new Color((rgb >> 16 & 255) / 255f, (rgb >> 8 & 255) / 255f, (rgb & 255) / 255f, 1f);
    }

    public static readonly EnemyKind[] All = Number(new[]
    {
        #region 지하 1층
        new EnemyKind
        {
            name = "흐헹헹", attack = "폭발펀치", hint = "흔한 적입니다. 특별한 재주는 없습니다. ",
            weight = 5, original = true, color = Hex(0xff4650), clipColor = new Color(1f, 0.55f, 0.15f, 1f),
        },
        new EnemyKind
        {
            name = "쿨쿨이", attack = "잠꼬대 박치기", hint = "자주 좁니다. 대신 한 방이 아픕니다. ",
            traits = EnemyTrait.Sleepy, health = 1.1f, power = 1.2f, speed = -3,
            color = Hex(0x8f9bff), clip = Fx.Clip.Land, clipSize = 2f, icon = () => PixelArt.Sleep,
        },
        new EnemyKind
        {
            name = "쫄쫄이", attack = "눈 감고 주먹질", hint = "겁이 많아 금방 도망칩니다. 대신 돈이 많습니다. ",
            traits = EnemyTrait.Coward, weight = 1, everywhere = true, health = 0.85f, power = 0.8f, defence = 0.5f, money = 2.5f, speed = -2, size = 0.85f,
            color = Hex(0xf4f4f4), accent = Hex(0xffd23d), clip = Fx.Clip.Poof, clipSize = 2.6f,
        },
        new EnemyKind
        {
            name = "딱딱이", attack = "딱딱 박치기", hint = "처음 맞는 공격은 껍질이 막아 줍니다. ",
            traits = EnemyTrait.Shell, level = 1, health = 0.85f, defence = 1.2f, money = 1.1f, speed = -2,
            color = Hex(0xc98a4b), clip = Fx.Clip.Dust, clipSize = 2.8f,
        },
        new EnemyKind
        {
            name = "쌩쌩이", attack = "쌩쌩 돌진", hint = "아주 빠릅니다. 대신 약합니다. ",
            level = 1, health = 0.75f, power = 0.95f, defence = 0.7f, money = 1.05f, speed = 5,
            color = Hex(0x59d8ff), clip = Fx.Clip.Thrust, clipSize = 2.2f, icon = () => PixelArt.Dash,
        },
        new EnemyKind
        {
            name = "슬쩍이", attack = "슬쩍하기", hint = "그대로 맞으면 돈을 훔쳐 갑니다. 잡으면 돌려받습니다. ",
            traits = EnemyTrait.Thief, level = 2, health = 0.85f, power = 0.92f, defence = 0.8f, money = 1.15f, speed = 2,
            color = Hex(0xa8a8b8), accent = Hex(0xffe14d), clip = Fx.Clip.Slash, clipSize = 2.8f,
        },
        #endregion

        #region 지하 2층
        new EnemyKind
        {
            name = "부릅이", attack = "째려보기", hint = "눈이 좋아서 멀리서도 알아봅니다. ",
            traits = EnemyTrait.WideEye, floor = 2, money = 1.1f,
            color = Hex(0xff9a3d), clip = Fx.Clip.Spark, clipSize = 3.2f,
        },
        new EnemyKind
        {
            name = "따끔이", attack = "가시 찌르기", hint = "때리면 가시에 당신도 찔립니다. ",
            traits = EnemyTrait.Thorns, floor = 2, health = 0.85f, power = 0.95f, money = 1.15f, speed = -1,
            color = Hex(0xff7ab8), clip = Fx.Clip.Thrust, clipSize = 2.2f, icon = () => PixelArt.Spike,
        },
        new EnemyKind
        {
            name = "말랑이", attack = "철퍼덕", hint = "자기 차례마다 상처가 조금 아뭅니다. ",
            traits = EnemyTrait.Regen, floor = 2, power = 0.95f, defence = 0.6f, money = 1.1f, speed = -2,
            color = Hex(0x4fd6a8), clip = Fx.Clip.Land, clipSize = 2f,
        },
        new EnemyKind
        {
            name = "두두둥", attack = "두두둥 북 치기", hint = "한 차례에 두 번 때립니다. ",
            traits = EnemyTrait.Twice, floor = 2, health = 0.95f, money = 1.2f,
            color = Hex(0xff7f2a), accent = Hex(0xffd24d), clip = Fx.Clip.Burst, clipSize = 2.6f,
        },
        #endregion

        #region 지하 3층
        new EnemyKind
        {
            name = "쪽쪽이", attack = "쪽쪽 빨기", hint = "당신을 때리면 자기 체력을 채웁니다. ",
            traits = EnemyTrait.Drain, floor = 3, health = 0.9f, power = 0.95f, defence = 0.8f, money = 1.2f, speed = 1,
            color = Hex(0xd6335c), clip = Fx.Clip.Claw, clipSize = 3.2f, icon = () => PixelArt.Drop,
        },
        new EnemyKind
        {
            name = "폴짝이", attack = "뒷발차기", hint = "공격을 가끔 피합니다. 필살기는 못 피합니다. ",
            traits = EnemyTrait.Hop, floor = 3, health = 0.8f, defence = 0.7f, money = 1.15f, speed = 3, size = 0.95f,
            color = Hex(0x8ee04e), accent = Hex(0xffb3cf), clip = Fx.Clip.Dust, clipSize = 2.8f,
        },
        new EnemyKind
        {
            name = "독독이", attack = "독침 뱉기", hint = "그대로 맞으면 독에 걸립니다. ",
            traits = EnemyTrait.Venom, floor = 3, health = 0.9f, power = 0.92f, defence = 0.8f, money = 1.2f,
            color = Hex(0xb86bff), accent = Hex(0x9dff57), clip = Fx.Clip.Poof, clipSize = 3f, icon = () => PixelArt.Poison,
        },
        new EnemyKind
        {
            name = "씩씩이", attack = "콧김 돌진", hint = "한 차례 힘을 모으고, 다음에 크게 때립니다. ",
            traits = EnemyTrait.Charge, floor = 3, health = 1.1f, power = 1.05f, money = 1.2f, speed = 1,
            color = Hex(0xe0573a), clip = Fx.Clip.Dust, clipSize = 3.2f, icon = () => PixelArt.Zap,
        },
        new EnemyKind
        {
            name = "펑펑이", attack = "펑", hint = "곧 터집니다. 터지기 전에 잡아야 돈을 줍니다. ",
            traits = EnemyTrait.Bomb, floor = 3, weight = 2, health = 0.95f, power = 1.1f, defence = 0.8f, money = 1.35f, speed = -1,
            color = Hex(0x8d8d99), accent = Hex(0xff7a2a), clipSize = 4.2f, clipColor = new Color(1f, 0.5f, 0.12f, 1f),
        },
        #endregion

        #region 지하 4층
        new EnemyKind
        {
            name = "꽁꽁이", attack = "꽁꽁 눈덩이", hint = "그대로 맞으면 손이 얼어 회복을 못 합니다. ",
            traits = EnemyTrait.Freeze, floor = 4, defence = 1.1f, money = 1.2f, speed = -1,
            color = Hex(0x9fe8ff), clip = Fx.Clip.Sparkle, clipSize = 3.2f, icon = () => PixelArt.Snow,
        },
        new EnemyKind
        {
            name = "뚱땡이", attack = "배치기", hint = "느리지만 체력이 아주 많습니다. ",
            floor = 4, health = 1.5f, power = 0.95f, defence = 0.9f, money = 1.5f, speed = -5, size = 1.15f,
            color = Hex(0xd98fd0), accent = Hex(0xff6f91), clip = Fx.Clip.Land, clipSize = 2.2f,
        },
        new EnemyKind
        {
            name = "냠냠이", attack = "한입에 냠", hint = "그대로 맞으면 공격 스킬을 먹어 버립니다. ",
            traits = EnemyTrait.Eat, floor = 4, power = 0.95f, money = 1.2f,
            color = Hex(0x5fbf6a), accent = Hex(0xff5f7a), clip = Fx.Clip.Claw, clipSize = 3.2f,
        },
        new EnemyKind
        {
            name = "번쩍이", attack = "번쩍 눈부심", hint = "막기 고리가 아주 빠릅니다. ",
            traits = EnemyTrait.QuickRing, floor = 4, health = 0.9f, power = 0.95f, money = 1.25f, speed = 2,
            color = Hex(0xffd84a), accent = Hex(0xfff7c2), clip = Fx.Clip.Bolt, clipSize = 3.2f, icon = () => PixelArt.Star,
        },
        new EnemyKind
        {
            name = "으스스", attack = "으스스한 손길", hint = "막기 고리가 도중에 사라집니다. ",
            traits = EnemyTrait.HideRing, floor = 4, health = 0.9f, power = 0.95f, defence = 0.8f, money = 1.25f, speed = -1,
            color = Hex(0xcfd6e6), clip = Fx.Clip.Poof, clipSize = 3f, icon = () => PixelArt.Skull,
        },
        #endregion

        #region 지하 5층
        new EnemyKind
        {
            name = "부글이", attack = "부글부글 화내기", hint = "체력이 줄어들수록 세게 때립니다. ",
            traits = EnemyTrait.Rage, floor = 5, power = 0.9f, money = 1.3f, speed = 1,
            color = Hex(0xff5a1f), accent = Hex(0xffc23d), clip = Fx.Clip.Burst, clipSize = 3.6f,
        },
        new EnemyKind
        {
            name = "앙앙이", attack = "앙 물기", hint = "아주 세게 뭅니다. 대신 금방 쓰러집니다. ",
            floor = 5, health = 0.6f, power = 1.3f, defence = 0.6f, money = 1.25f, speed = 2,
            color = Hex(0xff3d7f), clip = Fx.Clip.Claw, clipSize = 3.8f,
        },
        new EnemyKind
        {
            name = "따라쟁이", attack = "따라 하기", hint = "당신이 회복하면 따라서 회복하고, 필살기를 쓰면 더 세게 때립니다. ",
            traits = EnemyTrait.Copy, floor = 5, money = 1.3f,
            color = Hex(0xffc12e), clip = Fx.Clip.Slash, clipSize = 3f,
        },
        #endregion

        #region 상자에 숨은 적
        new EnemyKind
        {
            name = "꿀꺽이", attack = "꿀꺽 삼키기", hint = "상자인 척하고 있었습니다. 아이템을 꼭 떨어뜨립니다. ",
            traits = EnemyTrait.Loot, floor = 2, weight = 0, health = 1.1f, power = 0.95f, money = 1.5f,
            color = Hex(0xc9822e), accent = Hex(0xff4d6a), clip = Fx.Clip.Claw, clipSize = 3.4f,
        },
        #endregion

        #region 보스 (층마다 하나)
        new EnemyKind
        {
            name = "뽀스", attack = "전기찌릿", hint = "위험해지면 체력을 채웁니다. ",
            boss = true, traits = EnemyTrait.Heal, original = true,
            color = Hex(0xad52ff), clip = Fx.Clip.Spark, clipColor = new Color(1f, 0.9f, 0.3f, 1f), icon = () => PixelArt.Zap,
        },
        new EnemyKind
        {
            name = "왕딱딱", attack = "왕 박치기", hint = "껍질이 공격을 막아 줍니다. 깨져도 자꾸 다시 생깁니다. ",
            boss = true, traits = EnemyTrait.Shell | EnemyTrait.ShellAgain, floor = 2, health = 0.8f, power = 0.95f, defence = 1.1f, money = 1.2f, speed = -1,
            color = Hex(0xb5793c), accent = Hex(0xffd23d), clip = Fx.Clip.Dust, clipSize = 3.4f,
        },
        new EnemyKind
        {
            name = "쿵쾅대장", attack = "쿵쾅 두 방", hint = "한 차례에 두 번 때립니다. 두 번째가 더 아픕니다. ",
            boss = true, traits = EnemyTrait.Twice, floor = 3, health = 0.95f, money = 1.3f, speed = 1,
            color = Hex(0xe8452f), accent = Hex(0xffd9a0), clip = Fx.Clip.Burst, clipSize = 3.6f,
        },
        new EnemyKind
        {
            name = "독버섯여왕", attack = "독가루 뿌리기", hint = "그대로 맞으면 독에 걸립니다. 상처도 조금씩 아뭅니다. ",
            boss = true, traits = EnemyTrait.Venom | EnemyTrait.Regen, floor = 4, health = 0.95f, power = 0.88f, money = 1.4f,
            color = Hex(0xe9dcc4), accent = Hex(0xc04bff), clip = Fx.Clip.Poof, clipSize = 3.6f, clipColor = Hex(0xc04bff), icon = () => PixelArt.Poison,
        },
        new EnemyKind
        {
            name = "대왕뽀스", attack = "왕전기찌릿", hint = "위험해지면 체력을 채우고 더 세게 때립니다. ",
            boss = true, traits = EnemyTrait.Heal | EnemyTrait.Rage, floor = 5, health = 1.05f, money = 1.6f, speed = 2,
            color = Hex(0xff2f4f), accent = Hex(0xffd23d), clip = Fx.Clip.Spark, clipSize = 3.8f, icon = () => PixelArt.Zap,
        },
        #endregion
    });

    private static EnemyKind[] Number(EnemyKind[] kinds)
    {
        for (int i = 0; i < kinds.Length; i++)
        {
            kinds[i].id = i;
            if (kinds[i].face == null) kinds[i].face = kinds[i].name;
            if (kinds[i].clipColor.a == 0f) kinds[i].clipColor = kinds[i].color;
        }
        return kinds;
    }

    public static int Count
    {
        get { return All.Length; }
    }

    /// <summary>아무 재주도 없는 보통 적.</summary>
    public static EnemyKind Plain
    {
        get { return All[0]; }
    }

    /// <summary>이름이 아니라 얼굴의 이름으로 찾는다. 없으면 보통 적.</summary>
    public static EnemyKind Find(string face)
    {
        for (int i = 0; i < All.Length; i++)
        {
            if (All[i].face == face) return All[i];
        }
        return Plain;
    }

    /// <summary>그 층의 보스.</summary>
    public static EnemyKind Boss(int floor)
    {
        EnemyKind best = null;
        for (int i = 0; i < All.Length; i++)
        {
            if (All[i].boss && All[i].floor <= Mathf.Max(1, floor) && (best == null || All[i].floor > best.floor)) best = All[i];
        }
        return best;
    }

    /// <summary>그 층에서 그 종류가 나오는 정도. 그 층에서 처음 나오는 종류가 가장 흔하고, 얕은 층의 것은 점점 드물어진다.</summary>
    public static int Weight(EnemyKind kind, int floor, int level)
    {
        if (kind.boss || kind.weight <= 0 || kind.floor > Mathf.Max(1, floor) || level < kind.level) return 0;
        int above = kind.everywhere ? 0 : Mathf.Max(1, floor) - kind.floor;
        return kind.weight * (above == 0 ? 4 : (above == 1 ? 2 : 1));
    }

#if UNITY_EDITOR
    /// <summary>시험할 때만 쓴다: 일반 적이 모두 이 종류로 나온다.</summary>
    public static EnemyKind Only;
#endif

    /// <summary>그 층에 놓을 일반 적 하나를 고른다.</summary>
    public static EnemyKind Roll(int floor, int level)
    {
#if UNITY_EDITOR
        if (Only != null) return Only;
#endif
        int total = 0;
        for (int i = 0; i < All.Length; i++) total += Weight(All[i], floor, level);

        int left = UnityEngine.Random.Range(0, total);
        for (int i = 0; i < All.Length; i++)
        {
            left -= Weight(All[i], floor, level);
            if (left < 0) return All[i];
        }
        return Plain;
    }
}
