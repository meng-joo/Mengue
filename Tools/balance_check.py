# -*- coding: utf-8 -*-
# 게임의 수치와 시뮬레이터(balance_sim.py)의 수치가 같은지 대조한다.
#
#   python Tools/balance_check.py
#
# 밸런스를 고친 뒤에 돌린다. 다른 것이 있으면 이름과 두 값을 보여 준다. 게임 쪽(GameBalance.cs, EnemyKinds.cs, MengueSetup.cs)이 기준이다.
import importlib.util, io, os, re, sys

HERE = os.path.dirname(os.path.abspath(__file__)); SCRIPT = os.path.join(os.path.dirname(HERE), "Assets", "Script")
spec = importlib.util.spec_from_file_location("balance_sim", os.path.join(HERE, "balance_sim.py"))
sim = importlib.util.module_from_spec(spec); spec.loader.exec_module(sim); B = sim.B

def read(*path):
    with io.open(os.path.join(SCRIPT, *path), encoding="utf-8-sig") as f: return f.read()

balance, kinds, setup = read("Data", "GameBalance.cs"), read("Data", "EnemyKinds.cs"), read("Editor", "MengueSetup.cs")
wrong, count = [], 0

def same(name, game, mine):
    global count
    count += 1
    if game is None: wrong.append("%s: 게임에서 찾지 못했다" % name)
    elif [float(x) for x in game] != [float(x) for x in mine]: wrong.append("%s: 게임 %s / 시뮬레이터 %s" % (name, game, list(mine)))

def const(name):
    m = re.search(r"const (?:int|float) %s = ([-\d.]+)f?;" % name, balance)
    return [float(m.group(1))] if m else None

def table(name):
    m = re.search(name + r" = \{([^}]+)\}", balance)
    return [float(x.strip().rstrip("f")) for x in m.group(1).split(",")] if m else None

for name, mine in [
    ("AttackPerLevel", B.ATK_PER), ("HealthPerLevel", B.HP_PER), ("DefencePerLevel", B.DEF_PER), ("MoneyValuePerLevel", B.MV_PER), ("SpeedPerLevel", B.SPD_PER),
    ("StartAttackSkill", B.SK_ATK0), ("StartHealSkill", B.SK_HEAL0), ("SkillLimit", B.SK_LIMIT), ("SkillLimitWithBag", B.SK_LIMIT_BAG),
    ("FloorLevels", B.FLOOR_LEVELS), ("FloorRewardPerFloor", B.FLOOR_PAY),
    ("CaveChestCount", B.TILE_MAX[0]), ("CaveLuckCount", B.TILE_MAX[1]), ("CaveEventCount", B.TILE_MAX[2]), ("SpecialTileInterval", B.TILE_INTERVAL),
    ("BossTileDanger", B.BOSS_DANGER), ("BossTileFirstDelay", B.BOSS_DELAY), ("BossTileLifetime", B.BOSS_LIFE), ("BossTileInterval", B.BOSS_INTERVAL),
    ("BossWarnRatio", B.BOSS_WARN), ("BossWarnSkills", B.BOSS_WARN_SKILL),
    ("ChestMoney", B.CHEST_MONEY), ("ChestJackpot", B.CHEST_JACKPOT), ("ChestAttackSkill", B.CHEST_ATK), ("ChestHealSkill", B.CHEST_HEAL),
    ("LuckJackpot", B.LUCK_JACKPOT), ("LuckMoney", B.LUCK_MONEY), ("LuckLoseRatio", B.LUCK_LOSE), ("LuckHurtRatio", B.LUCK_HURT), ("LuckHealRatio", B.LUCK_HEAL),
    ("EventTinyMoney", B.EV_TINY), ("EventSmallMoney", B.EV_SMALL), ("EventGoodMoney", B.EV_GOOD), ("EventBigMoney", B.EV_BIG), ("EventPrice", B.EV_PRICE), ("EventGearPrice", B.EV_GEAR),
    ("EventScratchRatio", B.EV_SCRATCH), ("EventHurtRatio", B.EV_HURT), ("EventHealRatio", B.EV_HEAL), ("EventBigHealRatio", B.EV_BIGHEAL), ("EventLikely", B.EV_LIKELY),
    ("SleepChance", B.SLEEP), ("ShellCut", B.SHELL_CUT), ("ShellRegrow", B.SHELL_AGAIN), ("CowardTurns", B.COWARD), ("ThiefScale", B.THIEF), ("ThornRatio", B.THORN), ("RegenRatio", B.REGEN),
    ("TwiceScale", B.TWICE[0]), ("BossTwiceFirst", B.TWICE_BOSS[0]), ("BossTwiceSecond", B.TWICE_BOSS[1]), ("DrainRatio", B.DRAIN), ("HopChance", B.HOP), ("VenomTurns", B.VENOM_N), ("VenomRatio", B.VENOM),
    ("ChargeScale", B.CHARGE), ("BombFuse", B.FUSE), ("BombScale", B.BLAST), ("RageBonus", B.FURY), ("CopyHealRatio", B.COPY_HEAL), ("CopyCommandScale", B.COPY_CMD),
    ("MimicFloor", B.MIMIC_FLOOR), ("MimicChance", B.MIMIC),
    ("GearDropChance", B.GEAR_DROP), ("GearDropChanceBoss", B.GEAR_DROP_BOSS), ("GearLevelsPerTier", B.GEAR_TIER_LEVELS), ("GearSellRatio", B.GEAR_SELL),
    ("GearPlusMax", B.FORGE_MAX), ("GearPlusRatio", B.FORGE_RATIO), ("ForgePrice", B.FORGE_PRICE), ("ForgeGrowth", B.FORGE_GROW), ("GearSellPerPlus", B.FORGE_SELL),
    ("GachaBasePrice", B.GACHA_BASE), ("GachaPriceGrowth", B.GACHA_GROW), ("CoinSpawnDelay", B.COIN_TIME), ("CoinSpawnDelayGoldRush", B.COIN_TIME_RUSH), ("RunDivisor", B.RUN_DIV),
    ("DangerMax", B.DANGER_MAX), ("DangerPointsPerLevel", B.DANGER_PTS), ("DangerPointsBoss", B.DANGER_PTS_BOSS), ("DangerStatPerLevel", B.DANGER_STAT), ("DangerRewardPerLevel", B.DANGER_REWARD),
    ("ExamRings", B.EXAM_RINGS), ("OpenBoardKills", B.OPEN_BOARD), ("OpenTrainingKills", B.OPEN_TRAIN), ("OpenForgeGears", B.OPEN_FORGE),
]: same(name, const(name), [mine])

for name, mine in [("_upgradeBasePrice", B.UP_BASE), ("_upgradePriceGrowth", B.UP_GROW), ("_upgradeMaxLevel", B.UP_MAX), ("_floorMoney", B.FLOOR_MONEY), ("_floorBosses", B.FLOOR_BOSS),
                   ("_examNeeds", B.EXAM_NEED), ("GearTierWeights", B.GEAR_TIER_W), ("ChestWeights", B.CHEST_W + [B.GEAR_CHEST]), ("LuckWeights", B.LUCK_W)]: same(name, table(name), mine)

# 적의 종류
mine = {k[0]: k for k in sim.KINDS_ALL + [sim.MIMIC_KIND] + sim.BOSSES}; seen = 0
for m in re.finditer(r"new EnemyKind\s*\{(.*?)\n        \}", kinds[kinds.index("public static readonly EnemyKind[] All"):], re.S):
    text = m.group(1); name = re.search(r'name = "([^"]+)"', text).group(1); seen += 1
    def field(key, default):
        r = re.search(r"\b%s\s*=\s*([-\d.]+)f?" % key, text)
        return float(r.group(1)) if r else default
    if name not in mine: wrong.append("%s: 시뮬레이터에 없는 적이다" % name); continue
    k = mine[name]
    same(name, [field("floor", 1), field("level", 0), field("health", 1), field("power", 1), field("defence", 1), field("money", 1), field("speed", 0)], [k[2], k[3], k[6], k[7], k[8], k[9], k[10]])
if seen != len(mine): wrong.append("적의 종류: 게임 %d / 시뮬레이터 %d" % (seen, len(mine)))

# 적과 보스의 처음 값과 성장 값 (MengueSetup.ApplyDefaultBalance)
def asset(who, key):
    m = re.search(r"\b%s\.%s = ([-\d.]+)f?;" % (who, key), setup)
    return [float(m.group(1))] if m else None
for who, values in [
    ("player", {"currentMoney": B.START_MONEY}),
    ("common", {"enemyHealth": B.E_HP, "enemyAttack": B.E_ATK, "enemyDefence": B.E_DEF, "enemyMoney": B.E_MONEY, "enemySpeed": B.E_SPD, "healthPerLevel": B.E_HP_PER,
                "attackPerLevel": B.E_ATK_PER, "defencePerLevel": B.E_DEF_PER, "speedPerLevel": B.E_SPD_PER, "moneyGrowth": B.E_MONEY_GROW}),
    ("boss", {"enemyHealth": B.BO_HP, "enemyAttack": B.BO_ATK, "enemyDefence": B.BO_DEF, "enemyMoney": B.E_MONEY * B.BO_MONEY_MUL, "enemySpeed": B.BO_SPD, "healthPerLevel": B.BO_HP_PER,
              "attackPerLevel": B.BO_ATK_PER, "defencePerLevel": B.BO_DEF_PER, "speedPerLevel": B.E_SPD_PER, "moneyGrowth": B.E_MONEY_GROW}),
]:
    for key, value in values.items(): same(who + "." + key, asset(who, key), [value])

print("\n".join(wrong) if wrong else "모두 같다 (%d가지)" % count)
sys.exit(1 if wrong else 0)
