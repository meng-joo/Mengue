# -*- coding: utf-8 -*-
# 실제로 플레이한 기록을 모아서 보여 주는 도구. 밸런스를 어림이 아니라 진짜 숫자로 맞추려고 쓴다.
#
#   python Tools/play_report.py                 프로젝트의 "기록" 폴더를 모두 읽는다 (에디터에서 플레이한 것)
#   python Tools/play_report.py C:/게임/기록    다른 폴더의 기록 (빌드한 게임은 실행 파일 옆에 쌓인다. 여러 폴더를 나란히 쓸 수 있다)
#   python Tools/play_report.py LAST=5          가장 최근의 5판만
#   python Tools/play_report.py CHAR=맹그       그 캐릭터로 한 것만
#
# 기록은 Assets/Script/System/PlayLog.cs 가 쓴다: 싸움 하나가 한 줄(싸움.csv), 끝난 판 하나가 한 줄(한판.csv). 엑셀로도 열린다.
# 칸은 이름으로 찾으므로 순서가 바뀌거나 칸이 늘어도 읽는다. 맨 아래에 이 사람의 솜씨로 시뮬레이터를 돌리는 명령이 나온다.
import csv, glob, io, os, sys
sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding='utf-8')

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
ENOUGH = 100        # 고리가 이만큼은 모여야 막는 비율을 믿을 만하다 (100개면 ±10% 안팎)


def read(folders, name):
    rows = []
    for folder in folders:
        for path in sorted(glob.glob(os.path.join(glob.escape(folder), name + "*.csv"))):
            with io.open(path, encoding='utf-8-sig', newline='') as f: rows += list(csv.DictReader(f))
    return sorted(rows, key=lambda r: r["때"])

def num(row, key):
    try: return float(row.get(key) or 0)
    except ValueError: return 0.0

def total(rows, key): return int(sum(num(r, key) for r in rows))
def part(n, whole): return "%.0f%%" % (100.0 * n / whole) if whole else "-"
def middle(values, at=0.5):
    values = sorted(values)
    return values[min(len(values) - 1, int(len(values) * at))] if values else 0
def clock(sec): return "%d분 %02d초" % (sec // 60, sec % 60)
def count(rows, name):
    seen = {}
    for r in rows: seen[name(r)] = seen.get(name(r), 0) + 1
    return sorted(seen.items(), key=lambda s: -s[1])

def shares(rows):
    a, b, c = (total(rows, k) for k in ("완벽", "막기", "놓침"))
    return a, b, c, a + b + c

def ring_text(a, b, c): return "완벽 %s, 막기 %s, 놓침 %s" % tuple(part(v, a + b + c) for v in (a, b, c))

def rings_of(rows):
    """고리마다 (움직임, 겹치기 몇 밀리초 전에 눌렀는지. 안 눌렀으면 None)"""
    out = []
    for r in rows:
        for token in (r.get("고리") or "").split():
            if token.endswith("x"): out.append((token[:-1], None)); continue
            at = max(token.rfind("+"), token.rfind("-"))
            if at > 0: out.append((token[:at], int(token[at:])))
    return out


def report_runs(fights, runs):
    dead = [r for r in runs if r["결과"] == "죽음"]; won = [r for r in runs if r["결과"] == "깸"]
    left = {r["판"] for r in fights} - {r["판"] for r in runs}
    print("\n판")
    print("  끝난 판 %d개: 깬 판 %d, 죽은 판 %d (하는 중이거나 그만둔 판 %d)" % (len(runs), len(won), len(dead), len(left)))
    for name, rows in (("깬 때", won), ("죽은 때", dead)):
        times = [num(r, "시간(초)") for r in rows]
        if times: print("  %s: 중간 %s (%s ~ %s)" % (name, clock(middle(times)), clock(min(times)), clock(max(times))))
    if not dead: return
    print("  죽은 곳: " + ", ".join("지하 %s층 %d판" % s for s in sorted(count(dead, lambda r: r["층"]))))
    print("  죽인 적: " + ", ".join("%s %d판" % s for s in count(dead, lambda r: r["누구에게"] + (" (보스)" if num(r, "보스") else ""))[:6]))
    print("  죽을 때까지: 잡은 적 %d마리, 가장 많았던 돈 $%s (가운데 값)" % (middle([num(r, "잡은 적") + num(r, "잡은 보스") for r in dead]), format(int(middle([num(r, "가장 많았던 돈") for r in dead])), ",")))

def report_rings(fights):
    a, b, c, n = shares(fights)
    print("\n막기 (적의 공격 %d번)" % n)
    if not n: return
    print("  " + ring_text(a, b, c))
    for name, rows in (("일반 적", [r for r in fights if not num(r, "보스")]), ("보스", [r for r in fights if num(r, "보스")])):
        x, y, z, m = shares(rows)
        if m: print("    %s %d번: %s" % (name, m, ring_text(x, y, z)))
    half = len(fights) // 2
    if n >= ENOUGH // 2:
        before, after = shares(fights[:half]), shares(fights[half:])
        if before[3] and after[3]: print("    처음 절반의 싸움: %s → 나중 절반: %s" % (ring_text(*before[:3]), ring_text(*after[:3])))

    rings = rings_of(fights); pressed = [at for _, at in rings if at is not None]
    if pressed: print("  누른 때: 겹치기 %.3f초 전이 가운데이고, 절반이 %.3f ~ %.3f초 전이다 (늦게 누름 %s, 누르지 않음 %s)" % (
        middle(pressed) / 1000.0, middle(pressed, 0.25) / 1000.0, middle(pressed, 0.75) / 1000.0, part(sum(at < 0 for at in pressed), len(rings)), part(len(rings) - len(pressed), len(rings))))
    for move, _ in count(rings, lambda r: r[0]):
        own = [at for m, at in rings if m == move and at is not None]; n = sum(m == move for m, _ in rings)
        if own: print("    %s 줄어드는 고리 %d번: 가운데 %.3f초 전, 누르지 않음 %s" % ({"그대로": "똑같이", "멈칫": "멈칫했다가", "갑자기": "갑자기"}.get(move, move), n, middle(own) / 1000.0, part(n - len(own), n)))

def report_fights(fights):
    print("\n싸움")
    for name, rows in (("일반 적", [r for r in fights if not num(r, "보스")]), ("보스", [r for r in fights if num(r, "보스")])):
        if rows: print("  %s %d번: %s. 한 번에 %.0f초, 잃은 체력은 최대 체력의 %.0f%% (가운데 값)" % (name, len(rows), ", ".join("%s %s" % (k, part(v, len(rows))) for k, v in count(rows, lambda r: r["결과"])),
            middle([num(r, "초") for r in rows]), 100 * middle([(num(r, "시작 체력") - num(r, "끝 체력")) / max(1.0, num(r, "최대 체력")) for r in rows])))
    caught = sum(r["시작"] == "들킴" for r in fights); ambush = sum(r["시작"] == "기습" for r in fights)
    if caught + ambush: print("  들킨 채로 시작한 싸움 %d번, 기습 %d번 (들킨 비율 %s)" % (caught, ambush, part(caught, caught + ambush)))
    for word, rows in sorted(((w, [r for r in fights if num(r, "보스") and (r.get("보스 칸의 말") or "") == w]) for w in {r.get("보스 칸의 말") or "" for r in fights if num(r, "보스")}), key=lambda s: s[0]):
        print("  보스 칸에 %s: %d번 덤벼서 %d번 이김" % ('"%s"' % word if word else "아무 말이 없을 때", len(rows), sum(r["결과"] == "이김" for r in rows)))


if __name__ == '__main__':
    options = dict(a.split("=", 1) for a in sys.argv[1:] if "=" in a and not os.path.isdir(a))
    folders = [a for a in sys.argv[1:] if "=" not in a or os.path.isdir(a)] or [os.path.join(ROOT, "기록")]
    fights, runs = read(folders, "싸움"), read(folders, "한판")
    if "CHAR" in options: fights, runs = ([r for r in rows if r["캐릭터"] == options["CHAR"]] for rows in (fights, runs))
    if "LAST" in options:
        last = sorted({r["판"] for r in fights + runs})[-int(options["LAST"]):]
        fights, runs = ([r for r in rows if r["판"] in last] for rows in (fights, runs))
    print("기록: " + ", ".join(os.path.abspath(f) for f in folders) + " (싸움 %d번)" % len(fights))
    if not fights and not runs:
        print("아직 기록이 없다. 게임을 하면 싸움이 끝날 때마다 쌓인다 (빌드한 게임은 실행 파일 옆의 기록 폴더).")
        sys.exit()

    report_runs(fights, runs)
    report_rings(fights)
    report_fights(fights)

    a, b, c, n = shares(fights); caught = sum(r["시작"] == "들킴" for r in fights); ambush = sum(r["시작"] == "기습" for r in fights)
    if n and caught + ambush:
        print("\n이 솜씨로 몇 판이나 깨는지 (강화를 아무거나 사고 무리하는 사람이면 NOVICE=1 을 붙인다)")
        print("  python Tools/balance_sim.py N=300 PERFECT=%.2f GUARD=%.2f CAUGHT=%.2f" % (a / float(n), b / float(n), caught / float(caught + ambush)))
        if n < ENOUGH: print("  아직 적의 공격이 %d번뿐이라 숫자를 믿기 어렵다. %d번쯤은 모여야 한다." % (n, ENOUGH))
