# -*- coding: utf-8 -*-
# MENGUE 밸런스 시뮬레이터.
# 코드의 실제 대기 시간과 아이템 효과를 넣고, "적당히 합리적인 플레이어"가 100만 원을 모을 때까지의 시간·전투 수를 본다.
#
#   python Tools/balance_sim.py                  기본 (아이템·보스 활용, 전투 속도 x1, 40판)
#   python Tools/balance_sim.py SPEED=2 N=60     전투 속도 x2 로 60판
#   python Tools/balance_sim.py ITEMS=0 BOSS=0   뽑기를 안 하고 보스를 피하는 플레이어
#   python Tools/balance_sim.py VERBOSE=1        한 판의 진행 과정 출력
#   python Tools/balance_sim.py TABLE=1          단계별 수치표
#   python Tools/balance_sim.py GACHA_GROW=1.4   class B 의 값을 바꿔서 실험
#   python Tools/balance_sim.py WHO=1            처음 하는 사람 / 보통 / 잘하는 사람이 각각 몇 판이나 깨는지 (난이도는 이것으로 본다)
#   python Tools/balance_sim.py NOVICE=1 PERFECT=0.1 GUARD=0.2   처음 하는 사람: 강화를 아무거나 사고, 위험해도 싸운다
#   python Tools/balance_sim.py PERFECT=0 GUARD=0 막기를 전혀 못 하는 플레이어 (PERFECT/GUARD/CAUGHT 는 플레이어의 솜씨)
#   python Tools/balance_sim.py TILES=0 QUESTS=0 특수 칸(상자·행운·이벤트)을 쓰지 않고 의뢰 보상도 받지 않는 플레이어
#   python Tools/balance_sim.py CHAR=5           캐릭터 바꾸기 (0 맹그, 1 돌맹, 2 날쌩이, 3 부자맨, 4 레이첼 모건, 5 파괴하는 자, 6 검은 맹그)
#   python Tools/balance_sim.py CHARS=1          캐릭터 일곱을 차례로 돌려 표로 비교
#   python Tools/balance_sim.py GEAR=0           아이템(무기·투구·갑옷)을 줍지 않는 플레이어
#   python Tools/balance_sim.py COMMANDS=0       전용 커맨드를 쓰지 않는 플레이어 (MASTERY=12 는 처음부터 둘 다 열린 상태, COMBO=0 은 콤보를 뺀 계산)
#
# class B 의 값은 Assets/Script/Data/GameBalance.cs 와 MengueSetup.ApplyDefaultBalance() 와 같아야 한다.
# 반올림 방식이 달라 0.5 경계에서 게임과 1 차이가 날 수 있다 (게임 쪽이 기준).
# 아이템의 능력치는 게임과 같은 표(Assets/Resources/Gear.txt)에서 읽는다.
import math, random, sys, io, os
sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding='utf-8')

class B:  # GameBalance.cs / 데이터 에셋과 같은 값이어야 한다
    GOAL = 1000000
    START_MONEY = 30
    P_ATK, P_HP, P_DEF = 3, 20, 3
    UP_BASE, UP_GROW, UP_MAX = [10, 10, 20, 10, 15, 15], [1.24, 1.24, 1.5, 1.24, 1.24, 1.6], [60, 60, 30, 60, 60, 30]
    ATK_PER, HP_PER, DEF_PER, MV_PER = 2, 10, 1, 1
    # 이속: 동굴에서 걷는 빠르기와 누가 먼저 때리는지 (GameBalance 의 "이속")
    P_SPD, SPD_PER, E_SPD, BO_SPD, E_SPD_PER = 10, 1, 10, 8, 0.4
    WALK_BASE, WALK_PER = 10, 0.05
    E_HP, E_HP_PER = 10, 6.5
    E_ATK, E_ATK_PER = 5, 2.8
    E_DEF, E_DEF_PER = 0, 0.75
    E_MONEY, E_MONEY_GROW = 10, 1.22
    BO_HP, BO_HP_PER = 26, 9.5
    BO_ATK, BO_ATK_PER = 7, 3.3
    BO_DEF, BO_DEF_PER = 2, 0.75
    BO_MONEY_MUL = 8
    BO_HEALS, BO_HEAL_RATIO = 2, 0.15
    SK_ATK0, SK_HEAL0, SK_LIMIT, SK_LIMIT_BAG = 10, 2, 14, 24
    HEAL_LIMIT, HEAL_LIMIT_BAG = 5, 8     # 회복 스킬은 따로 센다
    HEAL_RATIO, POTION_RATIO = 0.25, 0.35
    WOBBLE = 0.1                            # 모든 피해와 회복이 이만큼 위아래로 흔들린다
    E_POWER, BO_POWER = 1.05, 1.15          # 적의 공격 세기 = 공격력 x 이 값
    COIN_RATIO = 0.08
    RUN_DIV = 3
    GACHA_BASE, GACHA_GROW = 20000, 1.25      # 맹파워 뽑기
    # 아이템 (GameBalance 의 "아이템"): 떨어뜨릴 확률(일반, 보스), 적의 레벨 몇마다 한 단계, 단계가 -1 / 0 / +1 이 될 가중치, 되파는 값(그 단계의 적이 주는 돈의 배수)
    GEAR_DROP, GEAR_DROP_BOSS, GEAR_TIER_LEVELS, GEAR_TIER_W = 0.35, 1.0, 4, [25, 60, 15]
    GEAR_SELL = 0.4
    GEAR_CHEST = 20                                # 상자에서 아이템이 나올 가중치 (CHEST_W 에 더해진다)
    GEAR_SALE_MAX, GEAR_LUCK_MAX, GEAR_DODGE_MAX, GEAR_PIERCE_MAX = 40, 90, 30, 80     # 여러 개를 껴도 이보다 커지지 않는다 (%)
    ATKSK_RATIO, HEALSK_RATIO, POTION_PRICE = 0.06, 0.3, 1.0
    # 아이템
    DAGGER, FATE, CRIT_P, CRIT_M, HPUP, SHIELD = 0.15, 0.2, 0.25, 2.0, 0.2, 0.15
    MIDAS_FULL, POISON_P, POISON_M, REFLECT, DODGE, GIANT, STEAL, TRINITY = 100000, 0.4, 0.5, 0.25, 0.35, 2.0, 0.15, 0.4
    # 막기 (GameBalance 의 "막기"). COUNTER_RATIO 는 돌맹의 철벽이 되받아치는 피해
    PARRY_GOOD_RATIO, COUNTER_RATIO = 0.6, 0.6
    PARRY_RING = 1.25                 # 고리가 줄어드는 시간의 평균(초). 전투 속도와 상관없다
    # 위험도 (GameBalance 의 "위험도")
    DANGER_MAX, DANGER_PTS, DANGER_PTS_BOSS = 5, 1, 2
    DANGER_STAT, DANGER_REWARD = 0.1, 0.15
    # 동굴의 특수 칸 (GameBalance 의 "동굴의 특수 칸"): 상자, 행운, 이벤트
    TILE_MAX, TILE_INTERVAL = [4, 2, 2], 50.0
    BOSS_DANGER, BOSS_DELAY, BOSS_LIFE, BOSS_INTERVAL = 2, 6.0, 60.0, 45.0
    CHEST_W, CHEST_MONEY, CHEST_JACKPOT, CHEST_ATK, CHEST_HEAL = [55, 10, 20, 15], 1.1, 3.0, 3, 1
    LUCK_W, LUCK_JACKPOT, LUCK_MONEY, LUCK_LOSE, LUCK_HURT, LUCK_HEAL = [12, 30, 20, 18, 12, 8], 4.0, 1.5, 0.12, 0.25, 0.5
    EV_SMALL, EV_BIG, EV_PRICE, EV_HURT, EV_HEAL = 1.0, 2.5, 0.6, 0.3, 0.25
    EV_BET, EV_BET_WIN, EV_BET_PAY, EV_STEAL, EV_ATKSK, EV_HEALSK = 0.2, 0.45, 2.2, 0.6, 2, 1
    # 의뢰 (GameBalance 의 "의뢰"): 목표 최소, 최대, 보상 종류(0 돈, 1 공격 스킬, 2 회복 스킬), 양(돈은 적 보상의 배수 x10)
    QUEST_TABLE = [(4, 6, 0, 15), (1, 1, 0, 40), (2, 3, 1, 4), (2, 3, 2, 2), (10, 16, 0, 12), (2, 3, 0, 15), (4, 5, 0, 20), (2, 2, 1, 3)]
    QUEST_BOARD = 3
    # 캐릭터 (GameBalance 의 "캐릭터"). 순서는 NAMES_CH 와 같다
    CH_ATK, CH_HP = [1, 0.8, 1, 0.9, 1, 1.3, 1.2], [1, 1.3, 0.8, 1, 1, 1, 0.7]
    CH_DEF, CH_MV, CH_SPD = [0, 2, 0, 0, 0, -2, 0], [0, 0, 0, 1, 0, 0, 0], [0, -2, 3, 0, 0, 0, 0]
    STONE_GUARD, SWIFT_AMBUSH, SWIFT_RUN, RICH_COIN = 0.35, 2.0, 2, 1.5
    LUCKY_BAD, LUCKY_CHEST, BREAKER_LOW, DARK_MAX, DARK_KEEP = 0.5, 2, 0.5, 15, 0.5
    # 콤보 (GameBalance 의 "콤보")
    COMBO_MAX, COMBO_STACK, COMBO_TIME = 10, 0.05, 30.0
    # 전용 커맨드 (GameBalance 의 "전용 커맨드")
    CMD_KILLS, CMD_COST = [2, 12], [[2, 5], [2, 4], [2, 5], [2, 5], [2, 5], [2, 6], [3, 8]]
    HEADBUTT, RUSH_N, RUSH = 1.6, 3, 0.7
    SHOVE, SHOVE_WEAK = 1.0, 0.5
    TWIN_N, TWIN, SHADOW = 2, 0.6, 2.0
    TOSS_COST, TOSS, BOMB_COST, BOMB = 0.3, 1.5, 1.0, 3.0
    DICE_MIN, DICE_MAX, JACKPOT_P, JACKPOT_M = 0.5, 2.5, 1 / 3.0, 4.0
    RAGE_HP, RAGE, FRENZY_N, FRENZY = 0.1, 2.0, 3, 0.5
    DARKBUTT, DARK_HEAL, DOOM = 2.0, 0.25, 4.0

SPEED = 1.0       # 전투 속도 옵션
# 플레이어의 솜씨 (게임 수치가 아니다)
PERFECT = 0.25    # 적의 공격 중 완벽하게 막는 비율 (피해 0)
GUARD = 0.25      # 조금 일러서 덜 아프게 막는 비율. 나머지는 그대로 맞는다
NOVICE = 0        # 1: 처음 하는 사람. 얼마나 아플지 몰라서 위험해도 싸우고, 강화를 아무거나 산다
SLIP = 0.1        # 다음 공격에 쓰러질 수 있는데도 알아채지 못하고 계속 싸우는 비율
# WHO=1 로 비교하는 사람들: (이름, 완벽, 막기, 들키는 비율, 처음 하는 사람인지, 위험을 못 알아채는 비율)
PLAYERS = [("처음, 무리한다", 0.10, 0.20, 0.5, 1, 0.6), ("처음, 조심한다", 0.10, 0.20, 0.5, 0, 0.35), ("몇 판 해 본 사람", 0.25, 0.25, 0.3, 0, 0.12), ("잘하는 사람", 0.50, 0.20, 0.15, 0, 0.04)]
CAUGHT = 0.3      # 적에게 들켜서 전투가 시작되는 비율 (이속이 같을 때. 적이 빠르면 더 자주 잡힌다). 들킨 싸움은 이속이 높은 쪽이 먼저 때린다
TRUST = 0.5       # 강화를 고르거나 싸울지 정할 때 자기 패링 솜씨를 얼마나 믿는지 (0: 전혀 안 믿고 다 맞는다고 본다)
ITEMS = 1         # 0: 뽑기를 하지 않는 플레이어
GEAR = 1          # 0: 아이템을 줍지 않는 플레이어
BOSS = 1          # 0: 보스를 피하는 플레이어
TILES = 0.7       # 전투 사이에 남아 있는 특수 칸을 찾아가는 비율 (0: 쓰지 않는다)
QUESTS = 1        # 0: 게시판에서 보상을 받지 않는 플레이어
CHAR = 0          # 캐릭터 번호
COMBO = 1         # 0: 콤보를 빼고 계산한다 (커맨드도 쓸 수 없다)
COMMANDS = 1      # 0: 전용 커맨드를 쓰지 않는 플레이어
MASTERY = 0       # 이 판을 시작하기 전에 그 캐릭터로 잡아 둔 적의 수 (숙련)
PLAN_COMBO = 2    # 강화를 고르거나 싸울지 정할 때 콤보가 이만큼은 쌓인다고 본다
MV_PAYBACK = 8
HITS = 4          # 일반 적을 몇 타 안에 잡을 수 있을 때 "사냥 가능"으로 보는지
VERBOSE = 0
CAUTIOUS = 1    # 죽을 것 같으면 도망치는 플레이어
DEATHS = {'boss': 0, 'common': 0}

NAMES_CH = ["맹그", "돌맹", "날쌩이", "부자맨", "레이첼 모건", "파괴하는 자", "검은 맹그"]
MENG, STONE, SWIFT, RICH, LUCKY, BREAKER, DARK = range(7)
NAMES = ["단검", "운명", "치명타", "체력증가", "신속함", "방패피부", "가방", "버블", "독수리눈", "미다스", "독", "가시", "골드러쉬", "전방100m", "강강약약", "흡혈", "Trinity", "바겐세일", "데미갓", "지배자"]
WEIGHT = [500] * 6 + [250] * 6 + [100] * 4 + [40] * 2 + [5] * 2
PRIORITY = [16, 9, 2, 0, 15, 14, 5, 3, 1, 17, 13, 7, 10, 11, 18, 19, 12, 6, 4, 8]

# 아이템: [번호, 칸, 단계, 모양, 이름, 공격력, 체력, 방어력, 이속, 능력, 값]. GEARS[칸][단계]
def load_gear():
    path = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), "Assets", "Resources", "Gear.txt")
    table = [[[] for _ in range(9)] for _ in range(3)]
    with io.open(path, encoding="utf-8") as f:
        for line in f:
            c = line.rstrip("\n").split("\t")
            if c[0] == "I": table[int(c[2])][int(c[3])].append([int(c[1]), int(c[2]), int(c[3]), c[4], c[5]] + [int(v) for v in c[6:]])
    return table
GEARS = load_gear()
def gear_score(g): return 0 if g is None else g[5] * 5 + g[6] + g[7] * 10 + g[8] * 6 + 4 + 3 * g[2]
def gear_tier(level, boss, rng): return max(1, min(8, 1 + level // B.GEAR_TIER_LEVELS + pick(B.GEAR_TIER_W, rng) - 1 + (1 if boss else 0)))
def gear_price(tier, mv): return max(1, round(e_money((tier - 1) * B.GEAR_TIER_LEVELS) * B.GEAR_SELL * mv))

def up_price(lv, i=0): return round(B.UP_BASE[i] * B.UP_GROW[i] ** lv)
# dg: 위험도. 그만큼 일반 적의 체력·공격력과, 모든 적의 보상이 늘어난다 (방어력은 그대로)
def d_stat(dg): return 1 + B.DANGER_STAT * dg
def d_reward(dg): return 1 + B.DANGER_REWARD * dg
def danger_of(points): return max(0, min(B.DANGER_MAX, points // B.DANGER_PTS))
def e_hp(L, dg=0): return round((B.E_HP + round(B.E_HP_PER * L)) * d_stat(dg))
def e_atk(L, dg=0): return round((B.E_ATK + round(B.E_ATK_PER * L)) * d_stat(dg))
def e_def(L): return B.E_DEF + round(B.E_DEF_PER * L)
def e_money(L, dg=0): return min(B.GOAL, max(1, round(math.ceil(B.E_MONEY * B.E_MONEY_GROW ** L - 1e-6) * d_reward(dg))))
def b_hp(L, dg=0): return B.BO_HP + round(B.BO_HP_PER * L)      # 보스는 위험도로 강해지지 않는다 (보상만 커진다)
def b_atk(L, dg=0): return B.BO_ATK + round(B.BO_ATK_PER * L)
def b_def(L): return B.BO_DEF + round(B.BO_DEF_PER * L)
def b_money(L, dg=0): return min(B.GOAL, max(1, round(e_money(L) * B.BO_MONEY_MUL * d_reward(dg))))
def e_spd(L, boss=False): return (B.BO_SPD if boss else B.E_SPD) + round(B.E_SPD_PER * L)
def walk_scale(speed): return min(2.5, max(0.5, 1 + B.WALK_PER * (speed - B.WALK_BASE)))
def strikes_first(started, es, ps): return es >= ps if started else es > ps      # 적이 먼저 때리는지 (started: 적이 먼저 덤볐는지)
def pick(weights, rng):
    left = rng.random() * sum(weights)
    for i, w in enumerate(weights):
        left -= w
        if left < 0: return i
    return len(weights) - 1
def p_hit(atk, df): return max(max(2, round(atk * 0.15)), atk - df)
def e_power(atk, boss): return round(atk * (B.BO_POWER if boss else B.E_POWER))
# 값을 위아래로 흔든다. 소수점 아래는 확률로 올리거나 버린다 (작은 값도 평균이 그대로이게)
def vary(amount, rng): return max(1, int(amount * (1 + B.WOBBLE * (rng.random() * 2 - 1)) + rng.random()))
def most(amount): return int(math.ceil(amount * (1 + B.WOBBLE)))
def e_hit(power, df, boss): return max(max(1, round(power * (0.15 if boss else 0.1))), power - df)
def coin_value(mv, L, who=MENG):
    value = mv * max(1, round(e_money(L) * B.COIN_RATIO))
    return value * (B.RICH_COIN if who == RICH else 1)
def gacha_price(n): return round(B.GACHA_BASE * B.GACHA_GROW ** n)

class P:
    def __init__(s, who=None):
        s.who = CHAR if who is None else who
        s.lv = [0, 0, 0, 0, 0, 0]  # atk, hp, money, def, enemy, speed
        s.money = B.START_MONEY; s.sk = [B.SK_ATK0, B.SK_HEAL0]
        s.combo = 0; s.combo_left = 0.0; s.mastery = MASTERY; s.commands = 0; s.combo_sum = s.attacks = 0
        s.kills = s.bkills = s.trips = 0; s.t = 0.0; s.bt = 0.0; s.spent = 0; s.deaths = 0; s.ranaway = 0
        s.owned = []; s.eq = set(); s.fate = -1; s.draws = 0
        s.worn = [None, None, None]; s.found = 0; s.gear_money = 0      # 낀 아이템(무기, 투구, 갑옷), 주운 수, 되판 돈
        s.tiles = list(B.TILE_MAX); s.tile_timer = B.TILE_INTERVAL     # 동굴의 특수 칸은 집에 다녀와도 그대로다
        s.quests = []; s.quests_done = 0; s.quest_money = 0; s.tile_money = 0; s.tiles_used = 0
        s.hp = s.maxhp
    # 콤보
    combo_max = property(lambda s: B.DARK_MAX if s.who == DARK else B.COMBO_MAX)
    def add_combo(s):
        if COMBO: s.combo = min(s.combo_max, s.combo + 1)
    def break_combo(s): s.combo = int(s.combo * B.DARK_KEEP) if s.who == DARK else 0
    def tick_combo(s, sec):         # 걸어 다니는 동안 시간이 지나면 사라진다
        s.combo_left -= sec
        if s.combo_left <= 0: s.combo = 0
    def can_command(s, slot): return COMBO and COMMANDS and s.mastery >= B.CMD_KILLS[slot] and s.combo >= B.CMD_COST[s.who][slot]
    # 의뢰: [종류, 목표, 진행도, 보상 종류, 양]
    def fill_quests(s, rng):
        while len(s.quests) < B.QUEST_BOARD:
            kinds = [k for k in range(len(B.QUEST_TABLE)) if all(q[0] != k for q in s.quests)]
            k = rng.choice(kinds); lo, hi, reward, amount = B.QUEST_TABLE[k]
            target = rng.randint(lo, hi)
            if reward == 0: amount = max(1, round(amount * target / float(lo)))
            s.quests.append([k, target, 0, reward, amount])
    def report(s, kind, n=1):
        for q in s.quests:
            if q[0] == kind: q[2] = min(q[1], q[2] + n)
    def reached(s, kind, value):
        for q in s.quests:
            if q[0] == kind and value > q[2]: q[2] = min(q[1], value)
    def claim_quests(s, rng):
        if not QUESTS: return
        for q in list(s.quests):
            if q[2] < q[1]: continue
            if q[3] == 0:
                gain = max(1, round(s.unit() * q[4] / 10.0 * (1 + s.power(4)))); s.money += gain; s.quest_money += gain
            else: s.add_skill(q[3] - 1, q[4])
            s.quests.remove(q); s.quests_done += 1
        s.fill_quests(rng)
    def limit_of(s, i): return s.limit if i == 0 else (B.HEAL_LIMIT_BAG if s.has(6) else B.HEAL_LIMIT)
    def add_skill(s, i, n): s.sk[i] = min(s.limit_of(i), s.sk[i] + n) if s.sk[i] < s.limit_of(i) else s.sk[i]
    def unit(s): return s.mv * e_money(s.L)      # 지금 단계의 일반 적 한 마리가 주는 돈
    def has(s, i): return i in s.eq
    # 낀 아이템의 능력치 합과, 그 특수 능력의 합(0.2 = 20%)
    def gear_stat(s, k): return sum(g[k] for g in s.worn if g)
    def power(s, number, most_=10 ** 6): return min(most_, sum(g[10] for g in s.worn if g and g[9] == number)) / 100.0
    def take_gear(s, tier, rng):
        # 좋으면 끼고, 나머지는 판다
        if not GEAR: return
        g = rng.choice(GEARS[rng.randrange(3)][tier]); s.found += 1
        old = s.worn[g[1]]
        if gear_score(g) > gear_score(old): s.worn[g[1]] = g; g = old; s.hp = min(s.hp, s.maxhp)
        if g is not None: gain = gear_price(g[2], s.mv); s.money += gain; s.gear_money += gain
    def drop_gear(s, boss, rng):
        if not GEAR or rng.random() >= (B.GEAR_DROP_BOSS if boss else B.GEAR_DROP * (1 + s.power(7))): return False
        s.take_gear(gear_tier(s.L, boss, rng), rng); return True
    def heal(s, ratio, rng): s.hp = min(s.maxhp, s.hp + vary(s.maxhp * ratio * (1 + s.power(25)), rng))
    def bonus(s, kind):
        b = 0.0
        if kind == 'a': b += (B.DAGGER if s.has(0) else 0) + (B.FATE if s.has(1) and s.fate == 0 else 0)
        if kind == 'd': b += (B.SHIELD if s.has(5) else 0) + (B.FATE if s.has(1) and s.fate == 1 else 0)
        if kind == 'h': b += (B.HPUP if s.has(3) else 0) + (B.FATE if s.has(1) and s.fate == 2 else 0)
        if s.has(16): b += B.TRINITY
        return b
    def stats(s, lv=None):
        lv = lv or s.lv
        return (max(1, round(((B.P_ATK + B.ATK_PER * lv[0]) * B.CH_ATK[s.who] + s.gear_stat(5)) * (1 + s.bonus('a')))),
                max(1, round(((B.P_HP + B.HP_PER * lv[1]) * B.CH_HP[s.who] + s.gear_stat(6)) * (1 + s.bonus('h')))),
                round((max(0, B.P_DEF + B.DEF_PER * lv[3] + B.CH_DEF[s.who]) + s.gear_stat(7)) * (1 + s.bonus('d'))))
    atk = property(lambda s: s.stats()[0]); maxhp = property(lambda s: s.stats()[1]); df = property(lambda s: s.stats()[2])
    mv = property(lambda s: 1 + B.CH_MV[s.who] + B.MV_PER * s.lv[2])
    def speed_at(s, lv): return max(1, B.P_SPD + B.SPD_PER * lv[5] + B.CH_SPD[s.who] + s.gear_stat(8))
    speed = property(lambda s: s.speed_at(s.lv))
    # 늦게 알아채거나(26) 빨리 지치면(27) 덜 잡힌다고 본다 (어림)
    def caught_at(s, lv): return min(0.95, CAUGHT * walk_scale(e_spd(lv[4])) / walk_scale(s.speed_at(lv)) * (1 - min(0.6, 0.25 * s.power(26) + 0.5 * s.power(27))))
    # 도망칠 때 잃는 돈은 가진 돈의 이 수분의 1
    run_div = property(lambda s: (12 if s.has(4) else B.RUN_DIV) * (B.SWIFT_RUN if s.who == SWIFT else 1))
    L = property(lambda s: s.lv[4])
    limit = property(lambda s: B.SK_LIMIT_BAG if s.has(6) else B.SK_LIMIT)
    def disc(s, price): return max(1, round((price // 2 if s.has(17) else price) * (1 - s.power(5, B.GEAR_SALE_MAX)))) if s.has(17) or s.power(5) else price
    def skill_price(s, i):
        if s.has(19): return 0
        em = e_money(s.L)
        return s.disc(max(1, round(em * B.ATKSK_RATIO)) if i == 0 else max(3, round(em * B.HEALSK_RATIO)))
    def potion_price(s): return 0 if s.has(19) else s.disc(max(5, round(e_money(s.L) * B.POTION_PRICE)))
    def price(s, i): return s.disc(up_price(s.lv[i], i))

def avg_hit(p, lv, L, boss):
    """아이템 효과를 평균으로 넣은 한 번의 공격 피해"""
    atk = p.stats(lv)[0]; edf = round((b_def(L) if boss else e_def(L)) * (1 - p.power(10, B.GEAR_PIERCE_MAX)))
    d = p_hit(atk, edf)
    d *= 1 + ((B.CRIT_P if p.has(2) else 0) + p.power(9)) * (B.CRIT_M - 1)
    d *= 1 + (p.power(13) if boss else 0) + 0.3 * (p.power(12) + p.power(16) + p.power(17)) + 0.1 * p.power(11) + 0.3 * PERFECT * p.power(18)
    if p.has(9): d *= 1 + math.sqrt(min(1.0, p.money / B.MIDAS_FULL))
    if p.has(14) and boss: d *= 1.5
    if p.who == BREAKER: d *= 1 + B.BREAKER_LOW * 0.25      # 싸우는 동안 체력이 평균 1/4 쯤 깎여 있다고 본다
    if COMBO: d *= 1 + (B.COMBO_STACK + p.power(14)) * PLAN_COMBO
    return d

def guard_ratio(p): return (B.STONE_GUARD if p.who == STONE else B.PARRY_GOOD_RATIO) * (1 - p.power(19))

def expect(p, L, boss, lv=None, dg=0):
    """(죽이는 데 드는 공격 수, 적 한 턴의 평균 피해)"""
    lv = lv or p.lv
    _, _, df = p.stats(lv)
    hp = (b_hp(L, dg) if boss else e_hp(L, dg)); eatk = (b_atk(L, dg) if boss else e_atk(L, dg))
    if boss: hp = hp * (1 + B.BO_HEALS * B.BO_HEAL_RATIO)
    hits = math.ceil(hp / avg_hit(p, lv, L, boss))
    dmg = e_hit(e_power(eatk, boss), df, boss)
    dmg *= 1 - ((B.DODGE if p.has(13) else 0) + p.power(21, B.GEAR_DODGE_MAX))
    if boss: dmg *= 1 - p.power(20)
    if p.has(10): dmg *= 1 - B.POISON_P * (1 - B.POISON_M)
    dmg *= 1 - TRUST * (PERFECT + GUARD * (1 - guard_ratio(p)))
    return hits, dmg

# 연출 시간(초): 코드의 대기 시간 + 사람이 버튼을 누르는 시간
# 실제로 돌려서 잰 값이다 (2027-01. 결과를 클릭으로 넘기지 않았을 때): 들어가기 1.9 (보스 2.9), 내 공격 1.06, 적의 차례 0.75 + 고리, 이긴 뒤 2.4 (보스 2.8)
# T_INTRO: 필드에서 마주친 순간 + 화면이 덮이는 시간. T_UI: 전투 카메라의 소개와 창이 올라오는 시간
T_INPUT, T_INTRO, T_UI, T_UI_BOSS = 0.7, 0.65, 1.25, 2.25
T_HIT, T_COMBO, T_REST, T_DRAIN = 0.51, 0.13, 0.55, 0.45     # 내 공격: 점프해서 닿기까지 / 여러 번 때릴 때의 사이 / 맞힌 뒤 / 피를 빤 뒤
T_HEAL, T_WALL, T_GUARD, T_HURT, T_EHEAL = 1.0, 0.9, 0.72, 0.77, 1.3    # 회복, 철벽 자세, 막은 뒤, 맞은 뒤, 보스의 회복
T_WIN, T_WIN_BOSS = 2.4, 2.8         # 쓰러짐 → 보상 → 필드로
T_LOOT = 0.6        # 아이템도 얻었을 때 더 보여 주는 시간
T_RUN = 1.2
# 커맨드마다: (배율, 타수, 방어력을 무시하는지, 가장 나쁠 때의 배율). 철벽(돌맹의 둘째)은 때리지 않는다
def command_of(who, slot):
    return [[(B.HEADBUTT, 1, False, B.HEADBUTT), (B.RUSH, B.RUSH_N, False, B.RUSH)],
            [(B.SHOVE, 1, False, B.SHOVE), None],
            [(B.TWIN, B.TWIN_N, False, B.TWIN), (B.SHADOW, 1, True, B.SHADOW)],
            [(B.TOSS, 1, False, B.TOSS), (B.BOMB, 1, False, B.BOMB)],
            [((B.DICE_MIN + B.DICE_MAX) / 2, 1, False, B.DICE_MIN), (B.JACKPOT_P * B.JACKPOT_M + (1 - B.JACKPOT_P), 1, False, 1.0)],
            [(B.RAGE, 1, False, B.RAGE), (1.0, 1, False, 1.0)],
            [(B.DARKBUTT, 1, False, B.DARKBUTT), (B.DOOM, 1, False, B.DOOM)]][who][slot]

def fight(p, boss, rng, dg=0, first=None):
    """first: None 이면 들키는 비율(CAUGHT)로 정한다. True 들킨 싸움, False 기습 (이벤트). 보스는 도전이라 이속으로만 정한다"""
    L = p.L
    hp = b_hp(L, dg) if boss else e_hp(L, dg); maxhp = hp; heals = 0
    edf = round((b_def(L) if boss else e_def(L)) * (1 - p.power(10, B.GEAR_PIERCE_MAX))); eatk = b_atk(L, dg) if boss else e_atk(L, dg)
    bubble = p.has(7); demigod = p.has(18)
    opening = True; payback = False        # 싸움의 첫 공격인지, 완벽 막기를 한 다음인지 (아이템의 능력)
    atk, myhp, mydf = p.stats(); unit = p.unit()
    bt = T_UI_BOSS if boss else T_UI
    t_win = T_WIN_BOSS if boss else T_WIN
    fixed = [0.0]    # 전투 속도와 상관없이 걸리는 시간 (패링·반격 고리)
    ring = B.PARRY_RING
    noticed = (rng.random() < p.caught_at(p.lv)) if first is None else first
    sneak = not boss and not noticed                                    # 기습: 이속과 상관없이 내가 먼저
    enemy_first = not sneak and strikes_first(noticed and not boss, e_spd(L, boss), p.speed)
    ambush = p.who == SWIFT and sneak                                   # 날쌩이: 기습으로 시작한 전투의 첫 공격
    weak = wall = False; frenzy = 0                                    # 밀치기, 철벽, 폭주(남은 내 차례)
    armor = 1 - p.power(20) if boss else 1.0
    maxhit = most(e_hit(e_power(eatk, boss), mydf, boss) * armor)
    if sneak: p.report(5)
    def done(result):
        p.t += T_INTRO + fixed[0] + bt / SPEED; p.bt += T_INTRO + fixed[0] + bt / SPEED
        p.combo_left = B.COMBO_TIME
        return result
    def win():
        gain = round((b_money(L, dg) if boss else e_money(L, dg)) * p.mv * (1 + p.power(2)))
        p.money += gain; p.mastery += 1
        if p.power(24): p.heal(p.power(24), rng)
        if boss: p.bkills += 1
        else: p.kills += 1
        p.report(1 if boss else 0)
        return T_LOOT if p.drop_gear(boss, rng) else 0.0
    def attack_now(health): return round(atk * (1 + B.BREAKER_LOW * (1 - max(0.0, min(1.0, health / float(myhp)))))) if p.who == BREAKER else atk
    def scale_of(combo, frenzied, command=False): return (1 + (B.COMBO_STACK + p.power(14)) * combo) * (1 + B.FRENZY if frenzied else 1) * gear_scale(command)
    # 아이템이 지금 이 공격에 더하는 것. 서로 더하고, 나머지에는 곱한다
    def gear_scale(command):
        s = 1 + (p.power(13) if boss else 0) + (p.power(15) if command else 0)
        if opening: s += p.power(12) + (p.power(11) if sneak else 0)
        if payback: s += p.power(18)
        if p.hp < myhp * 0.5: s += p.power(16)
        if p.hp >= myhp: s += p.power(17)
        return s
    # 한 번 때린 피해. 계산 순서는 SkillUI.PlayerAttack 과 같다: 기본 → 강강약약 → 치명타 → 배율(커맨드·콤보·폭주·기습) → 미다스
    def strike(scale, ignore=False, crit=False, health=None):
        d = p_hit(attack_now(p.hp if health is None else health), 0 if ignore else edf)
        if p.has(14) and myhp < maxhp: d = round(d * B.GIANT)
        if crit: d = round(d * B.CRIT_M)
        d = max(1, round(d * scale))
        if p.has(9): d += round(d * math.sqrt(min(1.0, p.money / B.MIDAS_FULL)))
        return d
    # 그만큼 남은 적을 기본 공격만으로 잡는 데 걸리는 내 차례의 수
    def turns(left, combo, frenzied, first_scale=1.0):
        n = 0
        while left > 0 and n < 15:
            left -= strike(scale_of(combo, frenzied > 0) * first_scale); first_scale = 1.0
            combo = min(p.combo_max, combo + 1) if COMBO else 0; frenzied -= 1; n += 1
        return n
    def price_of(slot): return max(1, round(unit * (B.TOSS_COST if slot == 0 else B.BOMB_COST))) if p.who == RICH else 0
    # 무엇을 할지: 'attack', 0·1(커맨드), 'heal', 'run'
    def choose():
        if NOVICE:      # 얼마나 아플지 모른다. 체력이 꽤 줄면 회복하고, 바닥이 보이면 가끔 도망친다
            usable = [i for i in (0, 1) if p.can_command(i) and p.money >= price_of(i)]
            if p.hp < myhp * 0.45 and p.sk[1] > 0: return 'heal'
            if p.hp < myhp * 0.25 and rng.random() >= SLIP: return 'run'
            if usable and rng.random() < 0.6: return usable[-1]
            return 'attack' if p.sk[0] > 0 else (usable[0] if usable else 'run')
        bonus = B.SWIFT_AMBUSH if ambush else 1.0
        usable = [i for i in (0, 1) if p.can_command(i) and p.money >= price_of(i)]
        hitters = [i for i in usable if command_of(p.who, i)]
        if p.sk[0] > 0 and strike(scale_of(p.combo, frenzy > 0) * bonus) >= hp: return 'attack'
        options = []
        for i in hitters:       # 이 커맨드를 쓰면 몇 차례 만에 잡는지. 확실히 잡을 수 있으면 그것부터
            mult, n, ignore, worst = command_of(p.who, i); left = p.combo - B.CMD_COST[p.who][i]
            angry = B.FRENZY_N if p.who == BREAKER and i == 1 else frenzy
            health = max(1, p.hp - round(myhp * B.RAGE_HP)) if p.who == BREAKER and i == 0 else p.hp
            scale = scale_of(left, angry > 0, True) * bonus
            if strike(scale * worst, ignore, health=health) * n >= hp: return i
            options.append((1 + turns(hp - strike(scale * mult, ignore, health=health) * n, left, angry - 1), i, health))
        if p.hp <= maxhit and not (bubble or demigod) and rng.random() >= SLIP:      # 다음 공격에 쓰러질 수 있다
            if p.who == STONE and 1 in usable: return 1
            # 회복해도 한 방에 쓰러질 체력이면 회복하지 않고 도망친다 (위험도가 오른 적은 세게 때린다)
            if p.sk[1] > 0 and p.hp < myhp * 0.9 and min(myhp, p.hp + round(myhp * B.HEAL_RATIO * (1 + p.power(25)))) > maxhit: return 'heal'
            if CAUTIOUS: return 'run'
        plain = turns(hp, p.combo, frenzy, bonus) if p.sk[0] > 0 else 99
        for n, i, health in sorted(options):
            if n >= plain: break
            if p.who == RICH and i == 1 and not boss: continue          # 일반 적 한 마리 값이라 보스에게만 쓴다
            if health != p.hp and health <= maxhit: continue            # 체력을 쓰고 나면 위험하다
            return i
        if p.who == STONE and 0 in hitters and maxhit > myhp * 0.15 and p.hp < myhp * 0.7: return 0
        return 'attack' if p.sk[0] > 0 else (options[0][1] if options else 'run')
    while True:
      if enemy_first: enemy_first = False
      else:
            bt += T_INPUT
            act = choose()
            if act == 'heal':
                p.sk[1] -= 1; p.heal(B.HEAL_RATIO, rng); bt += T_HEAL
            elif act == 'run':
                p.money -= round(p.money // p.run_div * (1 - p.power(28, 90))); p.ranaway += 1; bt += T_RUN
                return done('run')
            elif p.who == STONE and act == 1:
                p.combo -= B.CMD_COST[STONE][1]; p.commands += 1; wall = True; bt += T_WALL
            else:
                mult, n, ignore, steal = 1.0, 1, False, (B.STEAL if p.has(15) else 0.0) + p.power(23)
                p.combo_sum += p.combo; p.attacks += 1
                if act == 'attack': p.sk[0] -= 1
                else:
                    mult, n, ignore, _ = command_of(p.who, act)
                    p.combo -= B.CMD_COST[p.who][act]; p.commands += 1; p.money -= price_of(act)
                    if p.who == STONE: weak = True
                    elif p.who == LUCKY: mult = round(rng.uniform(B.DICE_MIN, B.DICE_MAX), 1) if act == 0 else (B.JACKPOT_M if rng.random() < B.JACKPOT_P else 1.0)
                    elif p.who == BREAKER and act == 0: p.hp = max(1, p.hp - round(myhp * B.RAGE_HP))
                    elif p.who == BREAKER: frenzy = B.FRENZY_N
                    elif p.who == DARK and act == 0: steal += B.DARK_HEAL
                crit = rng.random() < (B.CRIT_P if p.has(2) else 0) + p.power(9)
                dmg = strike(mult * scale_of(p.combo, frenzy > 0, act != 'attack') * (B.SWIFT_AMBUSH if ambush else 1.0), ignore, crit)
                dmg = sum(vary(dmg, rng) for _ in range(n))
                ambush = opening = payback = False
                if act == 'attack': p.add_combo()
                hp -= dmg; bt += T_HIT + T_COMBO * (n - 1)
                if steal > 0:
                    before = p.hp; p.hp = min(myhp, p.hp + vary(dmg * steal * (1 + p.power(25)), rng))
                    if p.hp > before and steal > p.power(23): bt += T_DRAIN      # 아이템이 조금 빠는 것은 기다리지 않는다
                if hp <= 0:
                    bt += win() + t_win
                    return done('win')
                bt += T_REST
      # 적 차례
      if boss and hp < maxhp / 3 and heals < B.BO_HEALS:
          heals += 1; hp = min(maxhp, hp + vary(maxhp * B.BO_HEAL_RATIO, rng)); bt += T_EHEAL; frenzy = max(0, frenzy - 1); continue
      fixed[0] += ring
      weakened, walled = weak, wall; weak = wall = False
      def counter():      # 철벽이 되받아친다
          d = vary(max(1, round(p_hit(attack_now(p.hp), edf) * B.COUNTER_RATIO)) * scale_of(p.combo, frenzy > 0), rng)
          p.add_combo()
          return d
      if walled:
          hp -= counter(); bt += 0.3
          if hp <= 0:
              bt += win() + t_win
              return done('win')
          bt += T_GUARD; continue
      if rng.random() < (B.DODGE if p.has(13) else 0) + p.power(21, B.GEAR_DODGE_MAX): bt += T_GUARD; frenzy = max(0, frenzy - 1); continue
      if bubble: bubble = False; bt += T_GUARD; frenzy = max(0, frenzy - 1); continue
      dmg = vary(e_hit(e_power(eatk, boss), mydf, boss), rng)
      if p.has(10) and rng.random() < B.POISON_P: dmg = max(1, round(dmg * B.POISON_M))
      if weakened: dmg = max(1, round(dmg * B.SHOVE_WEAK))
      dmg = max(1, round(dmg * armor))
      roll = rng.random()
      if roll < PERFECT:
          # 완벽하게 막았다: 피해 없음, 콤보 +1
          p.report(3); p.add_combo(); payback = True
          bt += T_GUARD; frenzy = max(0, frenzy - 1)
          continue
      if roll < PERFECT + GUARD: dmg = max(1, round(dmg * guard_ratio(p)))
      elif frenzy <= 0: p.break_combo()       # 그대로 맞으면 콤보가 끊긴다 (폭주 중에는 남는다)
      p.hp -= dmg; bt += T_HURT
      if p.hp <= 0:
          if demigod: demigod = False; p.hp = 1; bt += 0.6
          else:
              p.deaths += 1; DEATHS['boss' if boss else 'common'] += 1
              return done('dead')
      thorns = (B.REFLECT if p.has(11) else 0) + p.power(22)
      if thorns > 0:
          hp -= max(1, round(dmg * thorns)); bt += 0.4
          if hp <= 0:
              bt += win() + t_win
              return done('win')
      frenzy = max(0, frenzy - 1)

def can_farm(p, L, lv=None, boss=False, dg=0):
    lv = lv or p.lv
    hits, d = expect(p, L, boss, lv, dg)
    maxhp = p.stats(lv)[1]
    if boss: return hits <= p.limit - 3 and (hits - 1) * d < maxhp * (0.7 + B.HEAL_RATIO * 3 * 0.8)
    return hits <= HITS and (hits - 1) * d <= maxhp * 0.45

def rate(p, lv):
    """이 강화 상태로 사냥할 때의 분당 수입(추정). 버틸 수 없는 상태면 0에 가깝다."""
    L = lv[4]
    hits, d = expect(p, L, False, lv)
    maxhp = p.stats(lv)[1]
    first = p.caught_at(lv) if strikes_first(True, e_spd(L), p.speed_at(lv)) else 0.0      # 적에게 한 대 먼저 맞는 비율
    per_fight = T_INTRO + T_UI + hits * (T_INPUT + T_HIT + T_REST) + (hits - 1 + first) * (B.PARRY_RING + T_HURT) + T_WIN + 6 / (WALK_SLOW * walk_scale(p.speed_at(lv)))
    by_skill = max(0.0, p.limit / float(hits))
    by_hp = (maxhp * (1 + 3 * B.HEAL_RATIO * (1 + p.power(25)))) / max(0.5, (hits - 1 + first) * d - maxhp * p.power(24) - p.power(23) * avg_hit(p, lv, L, False) * hits)
    fights = min(by_skill, by_hp)
    if fights < 1 or hits > 10: return 0.0
    mv = 1 + B.CH_MV[p.who] + B.MV_PER * lv[2]
    return fights * e_money(L) * mv / (fights * per_fight + 44.0) * 60.0

# 특수 칸 하나를 쓴다. kind: 0 상자, 1 행운, 2 이벤트. 돌려주는 값: (걸린 시간, 위험도 변화, 싸움: None / True 적이 먼저 / False 내가 먼저)
T_TILE_WALK = 5.0
def pace(p): return WALK_SLOW * walk_scale(p.speed)      # 이속이 생기기 전을 1 로 본 지금의 걷는 빠르기
def use_tile(p, kind, rng, dg):
    unit = p.unit(); scale = d_reward(dg); before = p.money
    t, ddg, fight_first = T_TILE_WALK / pace(p), 0, None
    def heal(ratio): p.heal(ratio, rng)
    def hurt(ratio): p.hp = max(1, p.hp - round(p.maxhp * ratio))
    if kind == 0:
        t += 0.8; p.report(2)
        k = pick([w * (B.LUCKY_CHEST if i == 1 and p.who == LUCKY else 1) for i, w in enumerate(B.CHEST_W)] + [B.GEAR_CHEST if GEAR else 0], rng)
        if k in (2, 3) and p.sk[k - 2] >= p.limit_of(k - 2): k = 0
        if k == 0: p.money += max(1, round(unit * B.CHEST_MONEY * rng.uniform(0.8, 1.3) * scale * (1 + p.power(3))))
        elif k == 1: p.money += max(1, round(unit * B.CHEST_JACKPOT * scale * (1 + p.power(3))))
        elif k == 4: p.take_gear(gear_tier(p.L, False, rng), rng)
        elif k == 2: p.add_skill(0, B.CHEST_ATK)
        else: p.add_skill(1, B.CHEST_HEAL)
    elif kind == 1:
        t += 2.5; p.report(7)
        k = pick([w * (B.LUCKY_BAD if p.who == LUCKY else 1) * (1 - p.power(6, B.GEAR_LUCK_MAX)) if i >= 4 else w for i, w in enumerate(B.LUCK_W)], rng)
        if k == 2 and p.hp >= p.maxhp: k = 1
        if k == 0: p.money += max(1, round(unit * B.LUCK_JACKPOT * scale))
        elif k == 1: p.money += max(1, round(unit * B.LUCK_MONEY * scale))
        elif k == 2: heal(B.LUCK_HEAL)
        elif k == 4: p.money -= round(p.money * B.LUCK_LOSE)
        elif k == 5: hurt(B.LUCK_HURT)
    else:
        t += 6.0
        price = p.disc(max(1, round(unit * B.EV_PRICE)))
        k = rng.randrange(7)
        if k == 0:      # 떠돌이 상인: 다쳤으면 물약, 아니면 공격 스킬
            if p.money >= price:
                if p.hp < p.maxhp * 0.6: p.money -= price; heal(B.EV_HEAL)
                elif p.sk[0] < p.limit: p.money -= price; p.add_skill(0, B.EV_ATKSK)
        elif k == 1:    # 제단: 체력이 넉넉하면 피를 바치고, 아니면 기도
            if p.hp > p.maxhp * 0.75: hurt(B.EV_HURT); p.money += max(1, round(unit * B.EV_BIG * scale))
            elif rng.random() < 0.5: heal(B.EV_HEAL)
        elif k == 2:    # 잠든 적: 싸울 만하면 돈주머니를 노린다
            if p.hp > p.maxhp * 0.6 and p.sk[0] >= 4:
                if rng.random() < B.EV_STEAL: p.money += max(1, round(unit * B.EV_BIG * scale))
                else: fight_first = True
        elif k == 3:    # 우물: 다쳤으면 마신다
            if p.hp < p.maxhp * 0.8: heal(B.EV_HEAL)
        elif k == 4:    # 도박꾼: 기대값이 0 에 가깝다. 절반쯤은 건다
            if rng.random() < 0.5:
                bet = round(p.money * B.EV_BET); p.money -= bet
                if rng.random() < B.EV_BET_WIN: p.money += round(bet * B.EV_BET_PAY)
        elif k == 5:    # 허수아비
            if p.sk[0] < p.limit - 1: p.add_skill(0, B.EV_ATKSK)
            else: p.add_skill(1, B.EV_HEALSK)
        else:           # 갈림길: 여유가 있으면 위험한 쪽
            if p.hp > p.maxhp * 0.6: ddg = 1; p.money += max(1, round(unit * B.EV_SMALL * d_reward(min(B.DANGER_MAX, dg + 1))))
            else: ddg = -1
    p.tile_money += p.money - before; p.tiles_used += 1
    return t, ddg, fight_first

def equip(p):
    p.eq = set(sorted(p.owned, key=lambda i: PRIORITY.index(i))[:5])

def shop(p, rng):
    L = p.L
    for i in (0, 1):
        lim = p.limit_of(i)
        while p.sk[i] < lim and p.money >= p.skill_price(i): p.money -= p.skill_price(i); p.sk[i] += 1; p.spent += p.skill_price(i)
    while p.hp < p.maxhp * 0.7 and p.money >= p.potion_price():
        p.money -= p.potion_price(); p.heal(B.POTION_RATIO, rng)
    if NOVICE:          # 살 수 있는 것 중 아무거나 산다
        for _ in range(300):
            can = [i for i in range(6) if p.lv[i] < B.UP_MAX[i] and p.money >= p.price(i)]
            if ITEMS and len(p.owned) < 20 and p.disc(gacha_price(p.draws)) <= p.money: can.append(6)      # 6: 뽑기
            if not can or rng.random() < 0.1: break
            i = rng.choice(can)
            if i == 6:
                p.money -= p.disc(gacha_price(p.draws)); p.draws += 1
                left = [k for k in range(20) if k not in p.owned]
                got = rng.choices(left, weights=[WEIGHT[k] for k in left])[0]
                p.owned.append(got)
                if got == 1: p.fate = rng.randrange(3)
                equip(p); p.hp = min(p.hp, p.maxhp)
                continue
            before = p.maxhp
            p.money -= p.price(i); p.lv[i] += 1
            if i == 1: p.hp = min(p.maxhp, p.hp + p.maxhp - before)
        p.t += 25
        return
    for _ in range(300):
        reward = e_money(L) * p.mv
        if p.money + reward * 10 >= B.GOAL: break
        # 뽑기: 값이 가진 돈의 1/4 이하면 뽑는다
        if ITEMS and len(p.owned) < 20 and p.disc(gacha_price(p.draws)) <= p.money * 0.25:
            p.money -= p.disc(gacha_price(p.draws)); p.draws += 1
            left = [i for i in range(20) if i not in p.owned]
            pick = rng.choices(left, weights=[WEIGHT[i] for i in left])[0]
            p.owned.append(pick)
            if pick == 1: p.fate = rng.randrange(3)
            oldmax = p.maxhp
            equip(p)
            if p.hp > p.maxhp: p.hp = p.maxhp
            continue
        # 사람처럼: "분당 수입이 가장 많이 느는 강화"를 값 대비로 고른다. 없으면 다음 레벨을 준비하는 능력치를 산다
        cur = rate(p, p.lv); best = None; bestv = 0.0
        for c in range(6):
            if p.lv[c] >= B.UP_MAX[c] or p.money < p.price(c): continue
            if c == 5 and p.speed > e_spd(L): continue       # 이속은 적에게 따라잡혔을 때만 산다
            nl = list(p.lv); nl[c] += 1
            v = (rate(p, nl) - cur) / max(1, p.price(c))
            if v > bestv: best, bestv = c, v
        if best is None:
            nl = list(p.lv); nl[4] += 1
            if can_farm(p, L + 1, nl): best = 4          # 다음 레벨 적도 무난히 잡을 수 있으면 올린다
            else:
                hits, d = expect(p, L + 1, False, nl)
                if hits > HITS: best = 0
                else: best = 3 if p.price(3) <= p.price(1) * 1.3 else 1
        i = best
        if p.lv[i] >= B.UP_MAX[i] or p.money < p.price(i): break
        before = p.maxhp
        p.money -= p.price(i); p.spent += p.price(i); p.lv[i] += 1
        if i == 1: p.hp = min(p.maxhp, p.hp + p.maxhp - before)     # 실제로 오른 만큼 회복한다 (캐릭터·아이템의 배율)
        L = p.L
    p.t += 14

BOSS_MARGIN = 0.75   # 보스에게 도전할 때 남겨 두는 여유 (예상 피해가 버틸 수 있는 양의 이만큼 아래일 때만)
WALK_SLOW = 0.65  # 이속 10 일 때 걷는 빠르기 (이속이 생기기 전을 1 로 본 것). 아래의 T_WALK, T_TILE_WALK, COIN_PICK 은 그때의 값이라 이것으로 늘리거나 줄인다
T_WALK = 8.0      # 다음 적을 찾아 걷는 시간 (동굴 41x41, 일반 적 6마리)
COIN_PICK = 0.3   # 동굴에 생긴 코인 중 줍는 비율

def run(seed=1):
    rng = random.Random(seed); p = P(); log = []
    next_mark = 0
    p.fill_quests(rng)
    while p.money < B.GOAL and p.t < 2 * 3600:
        p.claim_quests(rng)               # 집의 게시판
        shop(p, rng)
        p.combo = 0                       # 집에 다녀오는 동안 콤보는 사라진다
        p.trips += 1; p.t += 16           # 집 → 계단 → 동굴 (블록 깔리는 연출 포함)
        cave_t0 = p.t
        pts = 0                           # 위험도 점수: 동굴에 들어올 때마다 0
        idle = 0.0                        # 이번 동굴에서 걸어 다닌 시간 (칸이 채워지고 보스 칸이 뜨는 시간은 걷는 동안에만 흐른다)
        boss_timer = B.BOSS_DELAY; boss_left = 0.0; fought = False
        def walk(sec):
            nonlocal idle, boss_timer, boss_left
            idle += sec; p.t += sec; p.tick_combo(min(sec, T_WALK / pace(p)))      # 특수 칸의 연출이 나오는 동안에는 콤보의 시간이 멈춘다
            if sum(p.tiles) < sum(B.TILE_MAX):
                p.tile_timer -= sec
                if p.tile_timer <= 0:
                    p.tile_timer = B.TILE_INTERVAL
                    p.tiles[pick([B.TILE_MAX[i] - p.tiles[i] for i in range(3)], rng)] += 1
            if boss_left > 0:
                boss_left -= sec
                if boss_left <= 0: boss_timer = B.BOSS_INTERVAL
            elif danger_of(pts) >= B.BOSS_DANGER:
                boss_timer -= sec
                if boss_timer <= 0: boss_left = B.BOSS_LIFE
        while p.money < B.GOAL and p.t < 2 * 3600:
            L = p.L; dg = danger_of(pts)
            p.reached(6, dg)
            # 가는 길에 남아 있는 특수 칸을 쓴다
            if TILES and sum(p.tiles) > 0 and rng.random() < TILES:
                kind = pick(p.tiles, rng); p.tiles[kind] -= 1
                sec, ddg, first = use_tile(p, kind, rng, dg)
                walk(sec)
                if ddg: pts = max(0, min(B.DANGER_MAX, dg + ddg)) * B.DANGER_PTS; dg = danger_of(pts)
                if first is not None:
                    r = fight(p, False, rng, dg, first)
                    if r == 'dead': return p, log, False
                    if r == 'win': pts += 1
                    continue
            if NOVICE:      # 체력이 많이 줄거나 스킬이 떨어져야 집에 간다
                if p.hp < p.maxhp * 0.35 and p.sk[1] == 0 or p.sk[0] < 2: break
                big = BOSS and boss_left > 0 and rng.random() < 0.6
                r = fight(p, big, rng, dg, False if big else None)
                if big: boss_left = 0.0; boss_timer = B.BOSS_INTERVAL
                if r == 'win': pts += B.DANGER_PTS_BOSS if big else 1
                if r == 'dead': return p, log, False
                fought = True
                walk(T_WALK * 1.5 / pace(p))
                continue
            hits, d = expect(p, L, False, dg=dg)
            bh, bd = expect(p, L, True, dg=dg)
            # 한 방에 죽을 수 있는 체력이면 싸우지 않고 집으로 간다 (들키면 적이 먼저 때리므로 회복 스킬이 있어도 위험하다)
            if p.hp <= most(e_hit(e_power(e_atk(L, dg), False), p.df, False)) and (p.sk[1] == 0 or CAUGHT > 0): break
            # 보스 칸: 남은 스킬로 잡을 수 있고, 지금 체력과 회복 스킬로 버틸 수 있을 때만 도전한다
            boss_ok = p.sk[0] >= bh + 1 and bh <= p.limit - 3 and (bh - 1) * bd < (p.hp + min(p.sk[1], 3) * B.HEAL_RATIO * p.maxhp) * BOSS_MARGIN
            if BOSS and boss_left > 0 and boss_ok:
                r = fight(p, True, rng, dg, False)        # 보스 칸의 도전: 내가 먼저
                boss_left = 0.0; boss_timer = B.BOSS_INTERVAL
                if r == 'win': pts += B.DANGER_PTS_BOSS
            elif p.sk[0] >= hits and (p.hp > (hits - 1) * d * 1.3 or p.sk[1] > 0):
                r = fight(p, False, rng, dg)
                if r == 'win': pts += 1
            else: break
            if r == 'dead': return p, log, False
            fought = True
            walk(T_WALK / pace(p))
        if not fought: walk(40.0)          # 싸울 형편이 아니면 적을 피해 다니며 코인만 줍는다
        gap = (2.4 if p.has(12) else 6.0) / (1 + p.power(8))
        coins = int((p.t - cave_t0) / gap * min(0.9, COIN_PICK * pace(p)))
        p.money += round(coins * coin_value(p.mv, p.L, p.who) * (1 + p.power(1))); p.report(4, coins)
        p.t += 8 + 8 / pace(p)             # 계단으로 → 집 (절반은 동굴을 걷는 시간)
        if p.t >= next_mark:
            log.append((p.t, p.money, list(p.lv), p.kills, p.bkills, p.trips, len(p.owned))); next_mark += (120 if p.t < 900 else 300)
    log.append((p.t, p.money, list(p.lv), p.kills, p.bkills, p.trips, len(p.owned)))
    return p, log, p.money >= B.GOAL

def simulate(who, n):
    """그 캐릭터로 n판. 판마다의 결과와, 죽은 횟수(보스전, 일반전)"""
    global CHAR
    CHAR = who; DEATHS['boss'] = DEATHS['common'] = 0; res = []
    for seed in range(1, n + 1):
        p, log, ok = run(seed)
        res.append((ok, p.t / 60, p.kills, p.bkills, p.trips, p.lv, p.deaths, p.ranaway, len(p.owned), p.bt / 60, p.tiles_used, p.quests_done, p.tile_money, p.quest_money, p.commands, p.combo_sum / max(1.0, float(p.attacks)), max([m for _, m, *_ in log] + [p.money]), p.found, p.gear_money, [g[2] if g else 0 for g in p.worn]))
    return res, dict(DEATHS)

if __name__ == '__main__':
    real = ('SPEED', 'MV_PAYBACK', 'PERFECT', 'GUARD', 'CAUGHT', 'SLIP', 'TRUST', 'TILES', 'T_WALK', 'COIN_PICK', 'WALK_SLOW', 'BOSS_MARGIN', 'PLAN_COMBO')
    whole = ('ITEMS', 'GEAR', 'BOSS', 'HITS', 'VERBOSE', 'TABLE', 'CAUTIOUS', 'N', 'QUESTS', 'CHAR', 'CHARS', 'WHO', 'NOVICE', 'COMBO', 'COMMANDS', 'MASTERY')
    for a in sys.argv[1:]:
        k, v = a.split('=')
        if k in real: globals()[k] = float(v)
        elif k in whole: globals()[k] = int(v)
        else: setattr(B, k, eval(v))
    N = globals().get('N', 40)
    if globals().get('WHO'):
        print("사람마다 %d판: 깬 판 | 깬 시간(분) 중간 | 죽은 곳 | 죽은 때(분) 중간 | 그때까지 가장 많이 가진 돈 중간" % N)
        for name, PERFECT, GUARD, CAUGHT, NOVICE, SLIP in PLAYERS:
            res, dead = simulate(CHAR, N)
            oks = sorted(r[1] for r in res if r[0]); ends = sorted(r[1] for r in res if r[6]); rich = sorted(r[16] for r in res if not r[0]) or [0]
            print("  %-9s %5.1f%% | %4.0f | 보스 %d, 일반 %d, 시간 초과 %d | %4.1f | $%d" % (name, 100.0 * len(oks) / N, oks[len(oks) // 2] if oks else 0,
                dead['boss'], dead['common'], N - len(oks) - dead['boss'] - dead['common'], ends[len(ends) // 2] if ends else 0, rich[len(rich) // 2]))
        sys.exit()
    if globals().get('CHARS'):
        print("캐릭터마다 %d판: 시간(분) 평균 / 중간 | 전투 + 보스 | 왕복 | 커맨드 | 때릴 때의 콤보 | 도망 | 죽은 판" % N)
        for who in range(len(NAMES_CH)):
            res, dead = simulate(who, N)
            oks = [r for r in res if r[0]]; ts = sorted(r[1] for r in oks) or [0]
            def avg(i): return sum(r[i] for r in oks) / max(1, len(oks))
            print("%d %-7s %5.1f / %5.1f | %3.0f + %.1f | %2.0f | %3.0f | %.1f | %.1f | %d (보스 %d, 일반 %d)" % (
                who, NAMES_CH[who], avg(1), ts[len(ts) // 2], avg(2), avg(3), avg(4), avg(14), avg(15), sum(r[7] for r in res) / len(res), N - len(oks), dead['boss'], dead['common']))
        sys.exit()
    res, dead = simulate(CHAR, N)
    oks = [r for r in res if r[0]]
    ts = sorted(r[1] for r in oks)
    def avg(i): return sum(r[i] for r in oks) / max(1, len(oks))
    print("%s | 성공 %d/%d | 시간 평균 %.1f분 (최소 %.1f, 중간 %.1f, 최대 %.1f) | 전투 %.0f + 보스 %.0f | 왕복 %.0f | 맹파워 %.1f | 전투 시간 비중 %.0f%%" % (
        NAMES_CH[CHAR], len(oks), N, avg(1), ts[0] if ts else 0, ts[len(ts) // 2] if ts else 0, ts[-1] if ts else 0, avg(2), avg(3), avg(4), avg(8), 100 * avg(9) / max(0.01, avg(1))))
    print("   죽음: 보스전 %d, 일반전 %d | 도망 평균 %.1f회" % (dead['boss'], dead['common'], sum(r[7] for r in res) / len(res)))
    print("   아이템 %.1f개 주움 (되판 돈 %.0f), 끝날 때 낀 것의 단계 평균 %.1f" % (avg(17), avg(18), sum(sum(r[19]) / 3.0 for r in oks) / max(1, len(oks))))
    print("   특수 칸 %.0f개 (돈 %.0f) | 의뢰 %.0f개 (돈 %.0f) | 커맨드 %.0f번, 때릴 때의 콤보 평균 %.1f" % (avg(10), avg(12), avg(11), avg(13), avg(14), avg(15)))
    if VERBOSE:
        for r in res[:3]: print("  ok=%s %.1f분 kills=%d boss=%d trips=%d lv=%s deaths=%d run=%d items=%d" % r[:9])
        p, log, ok = run(1)
        print("시간(분)  돈      lv[공,체,돈,방,적,속]   전투 보스 왕복 아이템")
        for t, m, lv, k, bk, tr, it in log:
            q = P(); q.lv = lv; L = lv[4]
            h, d = expect(q, L, False); bh, bd = expect(q, L, True)
            print("%6.1f %8d  %-22s %4d %3d %4d %2d | 일반: %d타, 턴당 %.1f (체력 %d) | 보스: %d타, 턴당 %.1f" % (t / 60, m, lv, k, bk, tr, it, h, d, q.maxhp, bh, bd))
    if 'TABLE' in globals() and TABLE:
        print("L   적HP 공 방 보상 | 보스HP 공 방 보상 | 강화가(공) 스킬가 뽑기가(L번째)")
        for L in (0, 1, 2, 3, 5, 8, 10, 15, 20, 25, 30, 35, 40): print("%2d  %4d %3d %3d %6d | %5d %3d %3d %7d | %7d %5d %8d" % (L, e_hp(L), e_atk(L), e_def(L), e_money(L), b_hp(L), b_atk(L), b_def(L), b_money(L), up_price(L, 0), max(1, round(e_money(L) * B.ATKSK_RATIO)), gacha_price(min(L, 19))))
