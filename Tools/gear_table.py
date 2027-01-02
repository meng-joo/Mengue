# -*- coding: utf-8 -*-
# 아이템(무기, 투구, 갑옷) 표를 만들고, 엑셀에서 고친 것을 게임으로 옮기는 도구.
#
#   python Tools/gear_table.py read      기획/MENGUE_아이템표.xlsx 를 읽어 게임이 쓰는 Assets/Resources/Gear.txt 를 새로 쓴다
#   python Tools/gear_table.py check     엑셀에 잘못 쓴 곳이 있는지만 본다
#   python Tools/gear_table.py make      아래의 규칙으로 600개를 처음부터 만든다. 엑셀이 이미 있으면 멈춘다 (고친 것이 지워지므로)
#   python Tools/gear_table.py make --force   그래도 새로 만든다
#
# 엑셀을 읽는 데 openpyxl, 만드는 데 xlsxwriter 가 필요하다 (pip install openpyxl xlsxwriter).
# 특수 능력이 실제로 무슨 일을 하는지는 표가 아니라 코드에 있다 (Assets/Script/Data/Gear.cs 의 GearPower 를 쓰는 곳).
import io, os, sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
TEXT = os.path.join(ROOT, "Assets", "Resources", "Gear.txt")
BOOK = os.path.join(ROOT, "기획", "MENGUE_아이템표.xlsx")

SLOTS = ["무기", "투구", "갑옷"]
STATS = ["공격력", "체력", "방어력", "이속"]

# 단계: 재질, 그림에 입히는 색
TIERS = [("나무", "C48246"), ("돌", "9696A0"), ("구리", "F08C50"), ("쇠", "C8D7F0"), ("은", "FFFFFF"), ("금", "FFD232"), ("다이아", "6EF0FF"), ("맹", "FF5A3C")]

# 모양: 칸마다 (이름, 무게). 가벼운 것(-1)은 능력치가 낮은 대신 이속이 오르고, 무거운 것(1)은 그 반대다. 그림은 Assets/Script/Effect/GearArt.cs
SHAPES = [
    [("단검", -1), ("검", 0), ("도끼", 1), ("망치", 1), ("창", 0), ("몽둥이", 0), ("낫", 0), ("지팡이", -1), ("포크", -1), ("프라이팬", 1)],
    [("모자", -1), ("투구", 0), ("왕관", -1), ("냄비", 1), ("뿔투구", 0), ("고깔", -1), ("가면", 0), ("바가지", 1)],
    [("갑옷", 0), ("조끼", -1), ("망토", -1), ("코트", 0), ("앞치마", 0), ("등딱지", 1), ("드럼통", 1), ("잠옷", -1)],
]

# 칸마다 단계별 능력치. 무게 순서는 가벼움, 보통, 무거움
ATTACK = [[1, 2, 3, 4, 6, 8, 10, 13], [2, 3, 4, 6, 8, 11, 14, 18], [3, 4, 6, 8, 11, 15, 19, 24]]
HELMET_HEALTH = [[3, 5, 10, 14, 20, 26, 34, 44], [5, 8, 14, 20, 28, 36, 46, 60], [7, 11, 18, 26, 36, 47, 60, 78]]
HELMET_DEFENCE = [[0, 0, 0, 1, 1, 1, 2, 2], [0, 0, 1, 1, 1, 2, 2, 3], [0, 1, 1, 1, 2, 2, 3, 4]]
ARMOR_DEFENCE = [[1, 1, 1, 2, 3, 4, 5, 6], [1, 1, 2, 3, 4, 5, 6, 8], [1, 2, 3, 4, 5, 7, 8, 10]]
ARMOR_HEALTH = [[0, 2, 4, 7, 10, 13, 17, 22], [0, 4, 6, 10, 14, 18, 24, 30], [3, 6, 9, 13, 18, 24, 31, 39]]
SPEED = [[1, 1, 1, 1, 2, 2, 2, 3], [0] * 8, [-1] * 8]

# 특수 능력: 번호, 이름의 앞말, 게임에 나오는 설명({0} 이 값), 단계별 값, 들어가지 않는 칸
ALL = ()
POWERS = [
    (1, "욕심 많은", "줍는 돈 +{0}%", [20, 30, 40, 55, 70, 85, 100, 130], ALL),
    (2, "사냥꾼의", "싸워서 번 돈 +{0}%", [4, 6, 8, 10, 12, 15, 18, 22], ALL),
    (3, "보물 찾는", "상자에서 나온 돈 +{0}%", [20, 30, 40, 50, 60, 75, 90, 120], ALL),
    (4, "심부름꾼의", "퀘스트로 받는 돈 +{0}%", [10, 15, 20, 25, 30, 35, 40, 50], ALL),
    (5, "값 깎는", "상점 값 -{0}%", [3, 4, 5, 6, 8, 10, 12, 15], ALL),
    (6, "운 좋은", "행운 칸의 나쁜 일 -{0}%", [15, 20, 25, 30, 35, 45, 55, 70], ALL),
    (7, "알뜰한", "아이템이 {0}% 더 잘 나온다", [10, 15, 20, 25, 30, 40, 50, 65], ALL),
    (8, "반짝이는", "코인이 {0}% 더 자주 나온다", [10, 15, 20, 25, 30, 40, 50, 60], ALL),
    (9, "날카로운", "치명타 확률 +{0}%", [4, 5, 6, 8, 10, 12, 14, 18], (2,)),
    (10, "뾰족한", "적의 방어력을 {0}% 무시한다", [10, 14, 18, 22, 26, 32, 38, 50], (1,)),
    (11, "도둑의", "기습한 첫 공격 +{0}%", [20, 28, 36, 45, 55, 70, 85, 110], (2,)),
    (12, "성질 급한", "싸움의 첫 공격 +{0}%", [10, 14, 18, 22, 27, 33, 40, 50], (2,)),
    (13, "용감한", "보스에게 주는 피해 +{0}%", [8, 11, 14, 17, 20, 25, 30, 40], ALL),
    (14, "신난", "콤보 1마다 피해 +{0}%", [1, 1, 1, 2, 2, 2, 3, 3], ALL),
    (15, "필살의", "필살기 피해 +{0}%", [8, 11, 14, 18, 22, 27, 33, 42], (1,)),
    (16, "화난", "체력이 절반 아래면 피해 +{0}%", [10, 14, 18, 22, 27, 33, 40, 50], ALL),
    (17, "건강한", "체력이 가득하면 피해 +{0}%", [8, 11, 14, 18, 22, 27, 33, 42], ALL),
    (18, "뒤끝 있는", "완벽 막기를 한 다음 공격 +{0}%", [15, 20, 26, 32, 40, 50, 60, 80], ALL),
    (19, "단단한", "막았을 때 받는 피해 -{0}%", [8, 11, 14, 17, 20, 25, 30, 40], (0,)),
    (20, "겁 없는", "보스에게 받는 피해 -{0}%", [5, 7, 9, 11, 13, 16, 20, 25], ALL),
    (21, "날렵한", "{0}% 확률로 공격을 피한다", [2, 3, 4, 5, 6, 7, 8, 10], ALL),
    (22, "가시 돋친", "맞으면 받은 피해의 {0}%를 돌려준다", [10, 14, 18, 22, 27, 33, 40, 50], (1,)),
    (23, "흡혈귀의", "준 피해의 {0}%만큼 체력 회복", [2, 3, 4, 5, 6, 7, 8, 10], ALL),
    (24, "배부른", "적을 잡으면 체력 {0}% 회복", [2, 3, 4, 5, 6, 7, 8, 10], ALL),
    (25, "약초 바른", "회복하는 양 +{0}%", [8, 11, 14, 18, 22, 27, 33, 42], ALL),
    (26, "조용한", "적이 {0}% 늦게 알아챈다", [20, 30, 40, 50, 60, 75, 90, 120], (0,)),
    (27, "미끄러운", "적이 {0}% 빨리 지친다", [8, 11, 14, 18, 22, 26, 30, 40], (0,)),
    (28, "겁 많은", "도망칠 때 잃는 돈 -{0}%", [15, 20, 25, 30, 40, 50, 60, 75], ALL),
]


def powers_of(slot):
    return [p for p in POWERS if slot not in p[4]]


def build():
    """규칙으로 만든 아이템들: [번호, 칸, 단계(1~8), 모양, 이름, 공격력, 체력, 방어력, 이속, 능력 번호, 값]"""
    items = []
    for slot in range(len(SLOTS)):
        powers = powers_of(slot)
        for tier in range(len(TIERS)):
            for k, (power, word, text, values, _) in enumerate(powers):
                shape, weight = SHAPES[slot][(k + 3 * tier) % len(SHAPES[slot])]
                w = weight + 1
                attack = ATTACK[w][tier] if slot == 0 else 0
                health = [0, HELMET_HEALTH[w][tier], ARMOR_HEALTH[w][tier]][slot]
                defence = [0, HELMET_DEFENCE[w][tier], ARMOR_DEFENCE[w][tier]][slot]
                items.append([len(items) + 1, slot, tier + 1, shape, "%s %s %s" % (word, TIERS[tier][0], shape), attack, health, defence, SPEED[w][tier], power, values[tier]])
    return items


def write_text(items, words, tiers):
    lines = ["# MENGUE 아이템 표. 손으로 고치지 말고, 기획/MENGUE_아이템표.xlsx 를 고친 뒤 python Tools/gear_table.py read 를 돌린다.",
             "# T 단계: 번호, 재질, 색 / P 특수 능력: 번호, 앞말, 설명 / I 아이템: 번호, 칸(0 무기 1 투구 2 갑옷), 단계, 모양, 이름, 공격력, 체력, 방어력, 이속, 능력, 값"]
    lines += ["T\t%d\t%s\t%s" % (i + 1, name, color) for i, (name, color) in enumerate(tiers)]
    lines += ["P\t%d\t%s\t%s" % (number, word, text) for number, word, text in words]
    lines += ["I\t" + "\t".join(str(v) for v in item) for item in items]
    os.makedirs(os.path.dirname(TEXT), exist_ok=True)
    with io.open(TEXT, "w", encoding="utf-8", newline="\n") as f: f.write("\n".join(lines) + "\n")
    print("썼다: Assets/Resources/Gear.txt (아이템 %d개)" % len(items))


# ---------------------------------------------------------------- 엑셀
def make_book(items):
    import xlsxwriter
    os.makedirs(os.path.dirname(BOOK), exist_ok=True)
    book = xlsxwriter.Workbook(BOOK)
    base = {"font_name": "맑은 고딕", "font_size": 10, "valign": "vcenter"}
    def fmt(**more): return book.add_format(dict(base, **more))
    head = fmt(bold=True, font_color="#FFFFFF", bg_color="#333333", border=1, border_color="#BFBFBF", align="center", text_wrap=True)
    edit = fmt(bg_color="#FFF9D6", border=1, border_color="#D9D9D9")
    edit_num = fmt(bg_color="#FFF9D6", border=1, border_color="#D9D9D9", align="center", num_format="0;-0;-")
    fixed = fmt(bg_color="#EDEDED", border=1, border_color="#D9D9D9", align="center")
    fixed_left = fmt(bg_color="#EDEDED", border=1, border_color="#D9D9D9")
    title, body, note = fmt(bold=True, font_size=14), fmt(text_wrap=True, valign="top"), fmt(font_color="#666666", text_wrap=True)
    key = fmt(bold=True, valign="top")
    words = {number: (word, text) for number, word, text, _, _ in POWERS}

    sheet = book.add_worksheet("읽어보기")
    sheet.hide_gridlines(2); sheet.set_column(0, 0, 24); sheet.set_column(1, 1, 96)
    sheet.write(0, 0, "MENGUE 아이템 표", title)
    rows = [("무엇인가요", "적을 잡거나 상자·이벤트에서 나오는 아이템 %d개입니다. 무기, 투구, 갑옷이 200개씩이고 하나씩 낄 수 있습니다." % len(items)),
            ("고치는 법", "노란 칸을 고치고 저장하면 됩니다. 회색 칸은 그대로 두세요. '게임에 나오는 설명'은 저절로 바뀝니다."),
            ("게임에 넣기", "저장한 뒤 python Tools/gear_table.py read 를 돌리면 게임에 들어갑니다. Claude 에게 '아이템표 고쳤어'라고 말해도 됩니다."),
            ("새로 더하기", "아이템 시트의 맨 아래에 다음 번호(%d부터)로 한 줄을 더 쓰면 됩니다. 칸·단계·모양·특수 능력은 목록에서 고르세요." % (len(items) + 1)),
            ("빼기", "줄을 통째로 지우면 됩니다. 다른 아이템의 번호는 바꾸지 마세요 (저장된 게임이 번호로 기억합니다)."),
            ("새로운 특수 능력", "'능력' 시트에 없는 것은 코드를 만들어야 합니다. 이름과 무슨 일이 일어나는지만 적어 주세요."),
            ("그림", "지금은 모양마다 임시 그림 한 장이고, 단계의 색이 입혀집니다. 직접 그리려면 '모양' 시트를 보세요."),
            ("예시 한 줄", "번호 1 / 무기 / 나무 / 단검 / 욕심 많은 나무 단검 / 공격력 1, 이속 1 / 욕심 많은 / 20 → 게임에는 '줍는 돈 +20%' 로 나옵니다.")]
    for i, (a, b) in enumerate(rows): sheet.write(i + 2, 0, a, key); sheet.write(i + 2, 1, b, body)
    count = len(rows) + 3
    sheet.write(count, 0, "지금 몇 개", key)
    for s, name in enumerate(SLOTS):
        sheet.write(count + 1 + s, 0, name, body)
        sheet.write_formula(count + 1 + s, 1, '=COUNTIF(아이템!$B$2:$B$2000,A%d)' % (count + 2 + s), fmt(align="left"), sum(1 for it in items if it[1] == s))

    sheet = book.add_worksheet("아이템")
    columns = [("번호", 7), ("칸", 8), ("단계", 9), ("모양", 11), ("이름", 30), ("공격력", 8), ("체력", 8), ("방어력", 8), ("이속", 8), ("특수 능력", 14), ("값", 7), ("게임에 나오는 설명", 42), ("메모", 30)]
    for c, (name, width) in enumerate(columns): sheet.write(0, c, name, head); sheet.set_column(c, c, width)
    for r, it in enumerate(items, 1):
        sheet.write(r, 0, it[0], fixed)
        for c, v in ((1, SLOTS[it[1]]), (2, TIERS[it[2] - 1][0]), (3, it[3]), (4, it[4])): sheet.write(r, c, v, edit)
        for c in range(4): sheet.write(r, 5 + c, it[5 + c], edit_num)
        word, text = words[it[9]]
        sheet.write(r, 9, word, edit); sheet.write(r, 10, it[10], edit_num)
        sheet.write_formula(r, 11, '=IFERROR(SUBSTITUTE(INDEX(능력!$C$2:$C$100,MATCH(J%d,능력!$B$2:$B$100,0)),"{0}",K%d),"?")' % (r + 1, r + 1), fixed_left, text.replace("{0}", str(it[10])))
        sheet.write_blank(r, 12, None, edit)
    last = len(items) + 200
    sheet.data_validation(1, 1, last, 1, {"validate": "list", "source": SLOTS})
    sheet.data_validation(1, 2, last, 2, {"validate": "list", "source": [t[0] for t in TIERS]})
    sheet.data_validation(1, 3, last, 3, {"validate": "list", "source": "=모양!$B$2:$B$%d" % (1 + sum(len(s) for s in SHAPES))})
    sheet.data_validation(1, 9, last, 9, {"validate": "list", "source": "=능력!$B$2:$B$%d" % (1 + len(POWERS))})
    sheet.freeze_panes(1, 5); sheet.autofilter(0, 0, len(items), len(columns) - 1)

    sheet = book.add_worksheet("능력")
    columns = [("번호", 7), ("앞말 (이름의 첫 부분)", 20), ("게임에 나오는 설명 ({0} 자리에 값이 들어간다)", 46)] + [(t[0], 8) for t in TIERS] + [("들어가는 칸", 20)]
    for c, (name, width) in enumerate(columns): sheet.write(0, c, name, head); sheet.set_column(c, c, width)
    for r, (number, word, text, values, without) in enumerate(POWERS, 1):
        sheet.write(r, 0, number, fixed); sheet.write(r, 1, word, edit); sheet.write(r, 2, text, edit)
        for c, v in enumerate(values): sheet.write(r, 3 + c, v, fixed)
        sheet.write(r, 11, ", ".join(n for s, n in enumerate(SLOTS) if s not in without), fixed)
    sheet.write(len(POWERS) + 2, 1, "단계마다의 값은 처음 만들 때 쓴 것입니다. 바꾸려면 '아이템' 시트의 '값'을 고치세요. 앞말을 바꿔도 아이템 이름은 저절로 바뀌지 않습니다.", fmt(font_color="#666666"))
    sheet.freeze_panes(1, 2)

    sheet = book.add_worksheet("단계")
    columns = [("단계", 8), ("재질", 12), ("색 (RRGGBB)", 14), ("보기", 8), ("주로 나오는 적 레벨", 20), ("무기 공격력", 13), ("투구 체력", 12), ("투구 방어력", 13), ("갑옷 방어력", 13), ("갑옷 체력", 12)]
    for c, (name, width) in enumerate(columns): sheet.write(0, c, name, head); sheet.set_column(c, c, width)
    for r, (name, color) in enumerate(TIERS, 1):
        t = r - 1
        sheet.write(r, 0, r, fixed); sheet.write(r, 1, name, edit); sheet.write(r, 2, color, edit); sheet.write_blank(r, 3, None, fmt(bg_color="#" + color, border=1, border_color="#D9D9D9"))
        sheet.write(r, 4, "%d ~ %d" % (t * 4, t * 4 + 3) if r < len(TIERS) else "%d부터" % (t * 4), fixed)
        for c, table in enumerate((ATTACK, HELMET_HEALTH, HELMET_DEFENCE, ARMOR_DEFENCE, ARMOR_HEALTH)): sheet.write(r, 5 + c, table[1][t], fixed)
    sheet.write(len(TIERS) + 2, 1, "능력치는 보통 무게의 값입니다. 가벼운 것은 낮은 대신 이속이 오르고, 무거운 것은 높은 대신 이속이 1 줄어듭니다.", fmt(font_color="#666666"))

    sheet = book.add_worksheet("모양")
    columns = [("칸", 8), ("모양", 12), ("무게", 10), ("그림 파일 이름", 20), ("그림", 24), ("메모", 40)]
    for c, (name, width) in enumerate(columns): sheet.write(0, c, name, head); sheet.set_column(c, c, width)
    r = 1
    for s, shapes in enumerate(SHAPES):
        for name, weight in shapes:
            sheet.write(r, 0, SLOTS[s], fixed); sheet.write(r, 1, name, fixed); sheet.write(r, 2, ["가벼움", "보통", "무거움"][weight + 1], fixed)
            sheet.write(r, 3, name + ".png", fixed); sheet.write(r, 4, "코드로 찍은 임시 그림", fixed); sheet.write_blank(r, 5, None, edit); r += 1
    sheet.merge_range(r + 1, 0, r + 1, 5, "직접 그리려면 16 x 16, 투명한 바탕에 흰 선으로 그려 Assets/Resources/GearArt 폴더에 위의 파일 이름으로 넣으면 됩니다. 단계의 색은 게임이 입힙니다.", note)
    sheet.set_row(r + 1, 32)
    book.close()
    print("썼다: 기획/MENGUE_아이템표.xlsx")


def read_book():
    """엑셀의 내용. 잘못된 곳이 있으면 모두 모아서 알려 주고 멈춘다."""
    import openpyxl
    book = openpyxl.load_workbook(BOOK, data_only=True)
    bad = []
    tiers = [(str(r[1]).strip(), str(r[2]).strip().lstrip("#").upper()) for r in book["단계"].iter_rows(min_row=2, max_row=1 + len(TIERS), values_only=True)]
    for name, color in tiers:
        if len(color) != 6 or any(c not in "0123456789ABCDEF" for c in color): bad.append("단계 시트: '%s' 의 색 '%s' 은 RRGGBB 가 아니다" % (name, color))
    words = [(int(r[0]), str(r[1]).strip(), str(r[2]).strip()) for r in book["능력"].iter_rows(min_row=2, max_row=1 + len(POWERS), values_only=True)]
    tier_of = {name: i + 1 for i, (name, _) in enumerate(tiers)}
    power_of = {word: number for number, word, _ in words}
    shapes = [{name for name, _ in s} for s in SHAPES]
    items, seen = [], set()
    for row, r in enumerate(book["아이템"].iter_rows(min_row=2, values_only=True), 2):
        if r[0] is None and r[4] is None: continue
        def wrong(what): bad.append("아이템 시트 %d줄: %s" % (row, what))
        try: number = int(r[0])
        except (TypeError, ValueError): wrong("번호가 숫자가 아니다 (%s)" % r[0]); continue
        if number < 1 or number > 99999: wrong("번호는 1 ~ 99999 여야 한다")
        if number in seen: wrong("번호 %d 이 두 번 나온다" % number)
        seen.add(number)
        slot, tier, shape, name, power = (str(v).strip() if v is not None else "" for v in (r[1], r[2], r[3], r[4], r[9]))
        if slot not in SLOTS: wrong("칸 '%s' 은 무기, 투구, 갑옷 중 하나여야 한다" % slot); continue
        if tier not in tier_of: wrong("단계 '%s' 이 단계 시트에 없다" % tier); continue
        if shape not in shapes[SLOTS.index(slot)]: wrong("모양 '%s' 은 %s 의 모양이 아니다" % (shape, slot))
        if not name or "\t" in name: wrong("이름이 비어 있다")
        if power not in power_of: wrong("특수 능력 '%s' 이 능력 시트에 없다" % power); continue
        numbers = []
        for c, what in ((5, "공격력"), (6, "체력"), (7, "방어력"), (8, "이속"), (10, "값")):
            v = r[c] if r[c] is not None and r[c] != "" else 0
            try: n = int(round(float(v)))
            except ValueError: wrong("%s '%s' 이 숫자가 아니다" % (what, v)); n = 0
            if abs(n) > 9999: wrong("%s %d 이 너무 크다" % (what, n))
            numbers.append(n)
        items.append([number, SLOTS.index(slot), tier_of[tier], shape, name] + numbers[:4] + [power_of[power], numbers[4]])
    for slot, label in enumerate(SLOTS):
        for tier in range(1, len(tiers) + 1):
            if not any(it[1] == slot and it[2] == tier for it in items): bad.append("%s 의 '%s' 단계에 아이템이 하나도 없다 (적이 떨어뜨릴 것이 없다)" % (label, tiers[tier - 1][0]))
    if bad:
        print("고쳐야 할 곳이 %d군데 있다. 게임의 표는 바꾸지 않았다." % len(bad))
        for line in bad[:40]: print("  - " + line)
        sys.exit(1)
    return items, words, tiers


if __name__ == "__main__":
    sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding="utf-8")
    what = sys.argv[1] if len(sys.argv) > 1 else ""
    if what == "make":
        if os.path.exists(BOOK) and "--force" not in sys.argv: sys.exit("기획/MENGUE_아이템표.xlsx 가 이미 있다. 새로 만들면 고친 것이 지워진다. 그래도 하려면 --force 를 붙인다.")
        made = build()
        make_book(made)
        write_text(made, [p[:3] for p in POWERS], TIERS)
    elif what in ("read", "check"):
        items, words, tiers = read_book()
        if what == "read": write_text(items, words, tiers)
        else: print("괜찮다. 아이템 %d개" % len(items))
    else: print(__doc__ or "쓰는 법: python Tools/gear_table.py read | check | make")
