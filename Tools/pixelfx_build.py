# 픽셀 이펙트 띠 만들기 (Unity 와 무관한 파이썬 스크립트. Pillow 가 필요하다)
#
# pixelfx.io 의 스프라이트 시트(sheet.png + sheet.json)나 00gamedevs.com 의 2D Atlas(PNG)를
# 게임용 띠로 깎는다: 프레임을 골라내고, 빛 번짐을 자르고, 픽셀을 굵게 키우고, 밝기 3단계의 단색으로 만든다.
# 결과는 정사각형 칸이 가로로 늘어선 그림이고, 색은 게임에서 입힌다 (Assets/Script/Effect/Fx.cs 의 Fx.Play).
#
# 쓰는 법:
#   python Tools/pixelfx_build.py Tools/pixelfx_clips.py <받은 그림 폴더> Assets/Resources/PixelFx <미리보기.png> [이름,이름...]
#   받은 그림 폴더 안의 이름은 pixelfx_clips.py 의 src 와 같아야 한다 (예: pixelfx/melee_sword-slash.png + .json, 00gd/fire-explosion_8x1_64.png)
#   00gamedevs 는 그 사이트의 2D Atlas 에서 Pixel style 2, Color bands 4, Strip 8x1, Cell 64 로 내보낸 것을 쓴다 (한 칸이 21x21 화소)
# 새 띠를 넣으면 Fx.Clip 과 Fx.ClipFiles 에 이름을 추가하고, 출처를 Assets/Resources/PixelFx/NOTICE.txt 에 적는다.
import sys, json, os
from PIL import Image

LEVELS = [(0.72, 255), (0.40, 178), (0.0, 110)]      # 밝기 → 3단계

def load_frames(src, grid=None):
    im = Image.open(src + '.png').convert('RGBA')
    if grid:
        cols, rows = grid
        w, h = im.width // cols, im.height // rows
        return [im.crop((c * w, r * h, c * w + w, r * h + h)) for r in range(rows) for c in range(cols)]
    meta = json.load(open(src + '.json', encoding='utf-8'))
    frames = meta['frames']
    if isinstance(frames, dict): frames = list(frames.values())
    return [im.crop((f['frame']['x'], f['frame']['y'], f['frame']['x'] + f['frame']['w'], f['frame']['y'] + f['frame']['h'])) for f in frames]

def sample(frame, n, a_thr, l_thr):
    """이미 굵은 픽셀(n x n 칸)인 그림: 칸 가운데를 읽는다. 밝기는 사람 눈 기준"""
    px = frame.load(); W, H = frame.size
    out = {}
    for by in range(n):
        for bx in range(n):
            r, g, b, a = px[min(W - 1, int((bx + 0.5) * W / n)), min(H - 1, int((by + 0.5) * H / n))]
            l = (0.299 * r + 0.587 * g + 0.114 * b) / 255.0
            if a >= a_thr and l >= l_thr: out[(bx, by)] = l
    return out

def reduce(frame, k, a_thr, l_thr, cover, region=None):
    """k x k 화소를 한 칸으로. 돌려주는 것: {(x, y): 밝기 0~1}"""
    px = frame.load(); W, H = frame.size
    out = {}
    x0, y0, x1, y1 = region if region else (0, 0, W, H)
    for by in range(y0 // k, (y1 + k - 1) // k):
        for bx in range(x0 // k, (x1 + k - 1) // k):
            on = 0; total = 0.0
            for yy in range(by * k, min(H, by * k + k)):
                for xx in range(bx * k, min(W, bx * k + k)):
                    r, g, b, a = px[xx, yy]
                    l = max(r, g, b) / 255.0
                    if a >= a_thr and l >= l_thr:
                        on += 1; total += l
            if on >= max(1, cover * k * k):
                out[(bx, by)] = total / on
    return out

def despeckle(cells, keep):
    """이웃이 keep 개보다 적은 칸(잔 불똥)을 지운다"""
    if keep <= 0: return cells
    res = {}
    for (x, y), v in cells.items():
        n = sum(1 for dx in (-1, 0, 1) for dy in (-1, 0, 1) if (dx or dy) and (x + dx, y + dy) in cells)
        if n >= keep: res[(x, y)] = v
    return res

def build(cfg, srcdir, outdir):
    frames = load_frames(os.path.join(srcdir, cfg['src']), cfg.get('grid'))
    picks = cfg['frames']
    k = cfg.get('k', 2)
    if 'cells' in cfg:
        k = 1
        cells = [despeckle(sample(frames[i], cfg['cells'], cfg.get('a', 150), cfg.get('l', 0.15)), cfg.get('keep', 0)) for i in picks]
    else:
        cells = [despeckle(reduce(frames[i], k, cfg.get('a', 150), cfg.get('l', 0.3), cfg.get('cover', 0.3), cfg.get('region')), cfg.get('keep', 1)) for i in picks]
    lv_table = cfg.get('levels', LEVELS)
    xs = [x for c in cells for (x, y) in c]; ys = [y for c in cells for (x, y) in c]
    if not xs: raise SystemExit('empty: ' + cfg['name'])
    x0, x1, y0, y1 = min(xs), max(xs), min(ys), max(ys)
    if 'pivot' in cfg:                                   # 이 점이 칸의 가운데에 오게
        px, py = cfg['pivot'][0] / k, cfg['pivot'][1] / k
        half = max(px - x0, x1 + 1 - px, py - y0, y1 + 1 - py)
        size = int(half * 2 + 0.999) + 2
        ox, oy = int(round(size / 2 - px)), int(round(size / 2 - py))
    else:
        size = max(x1 - x0 + 1, y1 - y0 + 1) + 2
        ox = (size - (x1 - x0 + 1)) // 2 - x0
        oy = (size - (y1 - y0 + 1)) // 2 - y0
        if cfg.get('bottom'): oy = size - 1 - y1 - 1      # 바닥에 붙인다
    strip = Image.new('RGBA', (size * len(picks), size), (0, 0, 0, 0))
    sp = strip.load()
    flat = cfg.get('flat', False)
    for i, c in enumerate(cells):
        for (x, y), v in c.items():
            lv = 255 if flat else next(g for t, g in lv_table if v >= t)
            X, Y = x + ox, y + oy
            if 0 <= X < size and 0 <= Y < size: sp[i * size + X, Y] = (lv, lv, lv, 255)
    strip.save(os.path.join(outdir, cfg['name'] + '.png'))
    return cfg['name'], len(picks), size

def preview(outdir, items, out, tints):
    Z = 4; rows = []
    for (name, n, size) in items:
        im = Image.open(os.path.join(outdir, name + '.png')).convert('RGBA')
        t = tints.get(name, (255, 214, 60))
        col = Image.new('RGBA', im.size, (0, 0, 0, 255)); p = im.load(); q = col.load()
        for y in range(im.height):
            for x in range(im.width):
                r, g, b, a = p[x, y]
                if a: q[x, y] = (t[0] * r // 255, t[1] * r // 255, t[2] * r // 255, 255)
                else: q[x, y] = (14, 14, 18, 255)
        rows.append(col.resize((im.width * Z, im.height * Z), Image.NEAREST))
    W = max(r.width for r in rows); H = sum(r.height + 6 for r in rows)
    sheet = Image.new('RGB', (W, H), (40, 40, 48)); y = 0
    for r in rows:
        sheet.paste(r.convert('RGB'), (0, y)); y += r.height + 6
    sheet.save(out)

if __name__ == '__main__':
    cfgfile, srcdir, outdir, prev = sys.argv[1:5]
    only = sys.argv[5].split(',') if len(sys.argv) > 5 else None
    ns = {}; exec(open(cfgfile, encoding='utf-8').read(), ns)
    os.makedirs(outdir, exist_ok=True)
    items = [build(c, srcdir, outdir) for c in ns['CLIPS'] if not only or c['name'] in only]
    for it in items: print('%-10s frames=%d cell=%d' % it)
    preview(outdir, items, prev, ns.get('TINTS', {}))
