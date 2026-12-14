# -*- coding: utf-8 -*-
"""Колода «Времена года» для Extreme Texas Hold'em.

Каждая масть = свой сезон и свой символ вместо классического значка:
  ♠ пики   = ЗИМА  — снежинка (ледяной синий)
  ♥ червы  = ВЕСНА — цветок   (розовый)
  ♦ бубны  = ЛЕТО  — солнце   (золотой)
  ♣ трефы  = ОСЕНЬ — лист     (терракотовый)

Формат файлов совпадает с классической колодой: <ранг><масть>.png + back.png,
212x288 (2x от 106x144), скруглённые углы через альфа-канал.
"""
import math
import os
from PIL import Image, ImageDraw, ImageFont

SS = 2                       # суперсэмплинг (рисуем 2x, потом уменьшаем)
FW, FH = 212, 288            # итоговый размер
W, H = FW * SS, FH * SS
RADIUS = 20                  # радиус скругления (в итоговых пикселях)

OUT = '/home/z/my-project/ExtremeTexasHoldem/ExtremeTexasHoldem/Resources/CardsSeasons'
FONT_BOLD = '/usr/share/fonts/truetype/dejavu/DejaVuSerif-Bold.ttf'

# ---------------- палитра сезонов ----------------
SEASONS = {
    'S': dict(name='Зима',  main=(43, 108, 163),  dark=(24, 72, 111),
              tint=(236, 244, 251), motif='snowflake'),
    'H': dict(name='Весна', main=(198, 58, 113),  dark=(150, 33, 80),
              tint=(253, 240, 246), motif='flower'),
    'D': dict(name='Лето',  main=(212, 143, 8),   dark=(158, 104, 0),
              tint=(254, 246, 230), motif='sun'),
    'C': dict(name='Осень', main=(186, 80, 26),   dark=(138, 57, 12),
              tint=(253, 242, 233), motif='leaf'),
}
GOLD = (218, 165, 32)
IVORY = (247, 240, 224)
NAVY = (30, 61, 92)


def mix(c1, c2, t):
    return tuple(int(round(a + (b - a) * t)) for a, b in zip(c1, c2))


# ---------------- символы сезонов ----------------

def draw_snowflake(d, cx, cy, r, color):
    lw = max(2, int(r * 0.14))
    for i in range(6):
        a = math.radians(i * 60)
        dx, dy = math.cos(a), math.sin(a)
        x2, y2 = cx + dx * r, cy + dy * r
        d.line((cx, cy, x2, y2), fill=color, width=lw)
        for f in (0.52, 0.80):
            bx, by = cx + dx * r * f, cy + dy * r * f
            bl = r * 0.20
            for s in (-1, 1):
                ba = a + s * math.radians(40)
                d.line((bx, by, bx + math.cos(ba) * bl, by + math.sin(ba) * bl),
                       fill=color, width=lw)
        tr = r * 0.06
        d.ellipse((x2 - tr, y2 - tr, x2 + tr, y2 + tr), fill=color)
    cr = r * 0.11
    d.ellipse((cx - cr, cy - cr, cx + cr, cy + cr), fill=color)


def draw_flower(d, cx, cy, r, petal, center):
    pr = r * 0.42
    dist = r * 0.56
    for i in range(6):
        a = math.radians(i * 60 + 30)
        px, py = cx + math.cos(a) * dist, cy + math.sin(a) * dist
        d.ellipse((px - pr, py - pr, px + pr, py + pr), fill=petal)
    cr = r * 0.30
    d.ellipse((cx - cr, cy - cr, cx + cr, cy + cr), fill=center)


def draw_sun(d, cx, cy, r, color, light=None):
    for i in range(12):
        a = math.radians(i * 30)
        tip = (cx + math.cos(a) * r, cy + math.sin(a) * r)
        hw = math.radians(8)
        b1 = (cx + math.cos(a - hw) * r * 0.56, cy + math.sin(a - hw) * r * 0.56)
        b2 = (cx + math.cos(a + hw) * r * 0.56, cy + math.sin(a + hw) * r * 0.56)
        d.polygon([b1, tip, b2], fill=color)
    d.ellipse((cx - r * 0.58, cy - r * 0.58, cx + r * 0.58, cy + r * 0.58), fill=color)
    if light:
        d.ellipse((cx - r * 0.38, cy - r * 0.38, cx + r * 0.38, cy + r * 0.38), fill=light)


def draw_leaf(d, cx, cy, r, color, vein, ang_deg=-45):
    a = math.radians(ang_deg)
    ax, ay = math.cos(a), math.sin(a)
    nx, ny = -ay, ax
    up, dn = [], []
    n = 28
    for i in range(n + 1):
        t = i / n
        along = (t * 2 - 1) * r
        wdt = 0.40 * r * (math.sin(math.pi * t) ** 0.85)
        bx, by = cx + ax * along, cy + ay * along
        up.append((bx + nx * wdt, by + ny * wdt))
        dn.append((bx - nx * wdt, by - ny * wdt))
    d.polygon(up + dn[::-1], fill=color)
    d.line((cx - ax * r * 0.90, cy - ay * r * 0.90,
            cx + ax * r * 0.90, cy + ay * r * 0.90), fill=vein,
           width=max(2, int(r * 0.07)))


def make_motif(season):
    m = season['motif']

    def render(d, cx, cy, r, main, dark):
        if m == 'snowflake':
            draw_snowflake(d, cx, cy, r, main)
        elif m == 'flower':
            draw_flower(d, cx, cy, r, main, mix(GOLD, (255, 255, 255), 0.15))
        elif m == 'sun':
            draw_sun(d, cx, cy, r, main, mix(main, (255, 255, 255), 0.38))
        else:
            draw_leaf(d, cx, cy, r, main, dark)
    return render


# ---------------- корона для фигур ----------------

def draw_crown(d, cx, cy, w, h, gold, dark, gem, cross=False):
    """cy — низ ободка короны."""
    band_h = h * 0.30
    d.rounded_rectangle((cx - w / 2, cy - band_h, cx + w / 2, cy),
                        radius=band_h * 0.45, fill=gold, outline=dark, width=2)
    pearls = []
    for fx, fh in ((-0.40, 0.62), (0.0, 0.95), (0.40, 0.62)):
        ax_, ay_ = cx + fx * w, cy - band_h - fh * h
        d.polygon([(cx + fx * w - w * 0.14, cy - band_h),
                   (ax_, ay_),
                   (cx + fx * w + w * 0.14, cy - band_h)], fill=gold, outline=dark)
        pr = h * 0.11
        d.ellipse((ax_ - pr, ay_ - pr, ax_ + pr, ay_ + pr), fill=gold, outline=dark, width=2)
        pearls.append((ax_, ay_, pr))
    for gx in (-0.28, 0.0, 0.28):
        gr = band_h * 0.26
        d.ellipse((cx + gx * w - gr, cy - band_h / 2 - gr,
                   cx + gx * w + gr, cy - band_h / 2 + gr), fill=gem)
    if cross:
        px, py, pr = pearls[1]
        yc = py - pr - h * 0.16
        s = h * 0.20
        d.line((px, yc - s, px, yc + s), fill=dark, width=max(3, int(s * 0.5)))
        d.line((px - s * 0.7, yc - s * 0.35, px + s * 0.7, yc - s * 0.35),
               fill=dark, width=max(3, int(s * 0.5)))


# ---------------- раскладка пипсов (как в CardRenderer) ----------------

PIPS = {
    2:  [(1, 0.0, 0), (1, 1.0, 1)],
    3:  [(1, 0.0, 0), (1, 0.5, 0), (1, 1.0, 1)],
    4:  [(0, 0.0, 0), (2, 0.0, 0), (0, 1.0, 1), (2, 1.0, 1)],
    5:  [(0, 0.0, 0), (2, 0.0, 0), (1, 0.5, 0), (0, 1.0, 1), (2, 1.0, 1)],
    6:  [(0, 0.0, 0), (2, 0.0, 0), (0, 0.5, 0), (2, 0.5, 0), (0, 1.0, 1), (2, 1.0, 1)],
    7:  [(0, 0.0, 0), (2, 0.0, 0), (1, 0.25, 0), (0, 0.5, 0), (2, 0.5, 0),
         (0, 1.0, 1), (2, 1.0, 1)],
    8:  [(0, 0.0, 0), (2, 0.0, 0), (1, 0.25, 0), (0, 0.5, 0), (2, 0.5, 0),
         (1, 0.75, 1), (0, 1.0, 1), (2, 1.0, 1)],
    9:  [(0, 0.0, 0), (2, 0.0, 0), (0, 0.33, 0), (2, 0.33, 0), (1, 0.5, 0),
         (0, 0.67, 1), (2, 0.67, 1), (0, 1.0, 1), (2, 1.0, 1)],
    10: [(0, 0.0, 0), (2, 0.0, 0), (1, 0.25, 0), (0, 0.33, 0), (2, 0.33, 0),
         (0, 0.67, 1), (2, 0.67, 1), (1, 0.75, 1), (0, 1.0, 1), (2, 1.0, 1)],
}
COL_X = (76, 106, 136)          # x колонок пипсов (итоговые px)
PIP_R = 19                      # радиус пипса
ROW0, ROW1 = 0.22, 0.84         # диапазон рядов от высоты


def pip_tile(season, r_px):
    s = 2 * r_px + 6
    tile = Image.new('RGBA', (s * SS, s * SS), (0, 0, 0, 0))
    td = ImageDraw.Draw(tile)
    make_motif(season)(td, s * SS / 2, s * SS / 2, r_px * SS,
                       season['main'], season['dark'])
    return tile


def corner_tile(rank_text, season):
    tw, th = 70 * SS, 100 * SS
    tile = Image.new('RGBA', (tw, th), (0, 0, 0, 0))
    td = ImageDraw.Draw(tile)
    f = ImageFont.truetype(FONT_BOLD, 40 * SS)
    td.text((34 * SS, 33 * SS), rank_text, font=f, fill=season['dark'] + (255,),
            anchor='mm')
    make_motif(season)(td, 34 * SS, 72 * SS, 12 * SS, season['main'], season['dark'])
    return tile


def build_face(rank_text, suit):
    season = SEASONS[suit]
    main, dark, tint = season['main'], season['dark'], season['tint']

    # фон — лёгкий вертикальный градиент белый -> оттенок сезона
    bg = Image.new('RGB', (W, H))
    bd = ImageDraw.Draw(bg)
    for y in range(H):
        t = y / (H - 1)
        bd.line((0, y, W, y), fill=mix((255, 255, 255), tint, 0.10 + 0.55 * t))
    im = bg.convert('RGBA')

    # слой 1: рамки и декор с прозрачностью
    ov = Image.new('RGBA', (W, H), (0, 0, 0, 0))
    od = ImageDraw.Draw(ov)
    od.rounded_rectangle((SS // 2, SS // 2, W - SS, H - SS), radius=RADIUS * SS - SS,
                         outline=(178, 178, 178, 255), width=SS)
    od.rounded_rectangle((8 * SS, 8 * SS, W - 8 * SS, H - 8 * SS), radius=14 * SS,
                         outline=main + (215,), width=2 * SS)
    od.rounded_rectangle((13 * SS, 13 * SS, W - 13 * SS, H - 13 * SS), radius=11 * SS,
                         outline=main + (120,), width=SS)
    im = Image.alpha_composite(im, ov)

    # слой 2: содержимое
    ov2 = Image.new('RGBA', (W, H), (0, 0, 0, 0))
    d = ImageDraw.Draw(ov2)

    # угловые индексы (левый верх + повёрнутый правый низ)
    ct = corner_tile(rank_text, season)
    ov2.paste(ct, (0, 0), ct)
    ct2 = ct.rotate(180)
    ov2.paste(ct2, (W - ct2.width, H - ct2.height), ct2)

    motif = make_motif(season)

    if rank_text == 'A':
        cx, cy = 106 * SS, 134 * SS
        rr = 82 * SS
        d.ellipse((cx - rr, cy - rr, cx + rr, cy + rr), outline=main + (130,), width=2 * SS)
        for ang in (45, 135, 225, 315):
            a = math.radians(ang)
            px, py = cx + math.cos(a) * rr, cy + math.sin(a) * rr
            s = 5 * SS
            d.polygon([(px, py - s), (px + s, py), (px, py + s), (px - s, py)],
                      fill=main + (210,))
        motif(d, cx, cy, 58 * SS, main, dark)

    elif rank_text in ('J', 'Q', 'K'):
        # медальон с короной и большим символом сезона
        mx0, my0, mx1, my1 = 49 * SS, 55 * SS, 163 * SS, 205 * SS
        d.rounded_rectangle((mx0, my0, mx1, my1), radius=10 * SS,
                            fill=mix(tint, (255, 255, 255), 0.45) + (255,),
                            outline=main + (255,), width=3 * SS)
        d.rounded_rectangle((mx0 + 5 * SS, my0 + 5 * SS, mx1 - 5 * SS, my1 - 5 * SS),
                            radius=8 * SS, outline=main + (130,), width=SS)
        cw, ch = {'J': (44, 21), 'Q': (48, 24), 'K': (52, 26)}[rank_text]
        draw_crown(d, 106 * SS, 99 * SS, cw * SS, ch * SS, GOLD,
                   mix(GOLD, (90, 60, 0), 0.55), main, cross=(rank_text == 'K'))
        motif(d, 106 * SS, 139 * SS, 29 * SS, main, dark)
        f = ImageFont.truetype(FONT_BOLD, 30 * SS)
        d.text((106 * SS, 186 * SS), rank_text, font=f, fill=dark + (255,), anchor='mm')

    else:
        # числовые карты: классическая раскладка пипсов
        n = int(rank_text)
        tile = pip_tile(season, PIP_R)
        for col, rowf, flip in PIPS[n]:
            x = COL_X[col] * SS
            y = (ROW0 + (ROW1 - ROW0) * rowf) * FH * SS / FH  # = H * (...)
            y = H * (ROW0 + (ROW1 - ROW0) * rowf)
            t = tile.rotate(180) if flip else tile
            ov2.paste(t, (int(x - t.width / 2), int(y - t.height / 2)), t)

    im = Image.alpha_composite(im, ov2)

    mask = Image.new('L', (W, H), 0)
    ImageDraw.Draw(mask).rounded_rectangle((0, 0, W - 1, H - 1), radius=RADIUS * SS, fill=255)
    im.putalpha(mask)
    return im.resize((FW, FH), Image.LANCZOS)


# ---------------- рубашка «четыре сезона» ----------------

def grad_tile(size, c_top, c_bot, radius):
    w, h = size
    t = Image.new('RGB', (w, h))
    td = ImageDraw.Draw(t)
    for y in range(h):
        td.line((0, y, w, y), fill=mix(c_top, c_bot, y / (h - 1)))
    mask = Image.new('L', (w, h), 0)
    ImageDraw.Draw(mask).rounded_rectangle((0, 0, w - 1, h - 1), radius=radius, fill=255)
    out = Image.new('RGBA', (w, h), (0, 0, 0, 0))
    out.paste(t, (0, 0), mask)
    return out


def build_back():
    im = Image.new('RGBA', (W, H), (0, 0, 0, 0))
    base = Image.new('RGB', (W, H), IVORY)
    im.paste(base, (0, 0))
    ov = Image.new('RGBA', (W, H), (0, 0, 0, 0))
    od = ImageDraw.Draw(ov)
    od.rounded_rectangle((SS // 2, SS // 2, W - SS, H - SS), radius=RADIUS * SS - SS,
                         outline=(120, 110, 90, 255), width=SS)
    od.rounded_rectangle((6 * SS, 6 * SS, W - 6 * SS, H - 6 * SS), radius=16 * SS,
                         outline=NAVY + (255,), width=3 * SS)
    im = Image.alpha_composite(im, ov)

    ov2 = Image.new('RGBA', (W, H), (0, 0, 0, 0))
    # 4 плитки: зима TL, весна TR, лето BR, осень BL (по часовой стрелке)
    x0, y0, x1, y1 = 12 * SS, 12 * SS, W - 12 * SS, H - 12 * SS
    gap = 6 * SS
    tw, th = ((x1 - x0) - gap) // 2, ((y1 - y0) - gap) // 2
    tiles = [
        ((x0, y0), ((46, 109, 164), (23, 66, 105)), 'snowflake'),
        ((x0 + tw + gap, y0), ((222, 110, 151), (185, 52, 100)), 'flower'),
        ((x0 + tw + gap, y0 + th + gap), ((231, 178, 60), (196, 134, 0)), 'sun'),
        ((x0, y0 + th + gap), ((199, 94, 32), (152, 64, 15)), 'leaf'),
    ]
    for (tx, ty), (c_top, c_bot), m in tiles:
        tile = grad_tile((tw, th), c_top, c_bot, 9 * SS)
        ov2.paste(tile, (tx, ty), tile)
        td = ImageDraw.Draw(ov2)
        td.rounded_rectangle((tx, ty, tx + tw - SS, ty + th - SS), radius=9 * SS,
                             outline=IVORY + (230,), width=2 * SS)
        cx, cy = tx + tw / 2, ty + th / 2
        r = th * 0.30
        if m == 'snowflake':
            draw_snowflake(td, cx, cy, r, IVORY + (255,))
        elif m == 'flower':
            draw_flower(td, cx, cy, r, IVORY + (255,), mix(GOLD, (255, 255, 255), 0.2) + (255,))
        elif m == 'sun':
            draw_sun(td, cx, cy, r, IVORY + (255,), mix(IVORY, (255, 255, 255), 0.4) + (255,))
        else:
            draw_leaf(td, cx, cy, r, IVORY + (255,), mix(c_bot, (255, 255, 255), 0.45) + (255,))

    # центральный медальон
    cx, cy = W / 2, H / 2
    mr = 22 * SS
    od3 = ImageDraw.Draw(ov2)
    od3.ellipse((cx - mr, cy - mr, cx + mr, cy + mr), fill=IVORY + (255,),
                outline=NAVY + (255,), width=2 * SS)
    for ang, col in ((225, (43, 108, 163)), (315, (198, 58, 113)),
                     (135, (212, 143, 8)), (45, (186, 80, 26))):
        a = math.radians(ang)
        px, py = cx + math.cos(a) * mr * 0.52, cy + math.sin(a) * mr * 0.52
        dr = mr * 0.20
        od3.ellipse((px - dr, py - dr, px + dr, py + dr), fill=col + (255,))
    cdr = mr * 0.16
    od3.ellipse((cx - cdr, cy - cdr, cx + cdr, cy + cdr), fill=NAVY + (255,))

    im = Image.alpha_composite(im, ov2)
    mask = Image.new('L', (W, H), 0)
    ImageDraw.Draw(mask).rounded_rectangle((0, 0, W - 1, H - 1), radius=RADIUS * SS, fill=255)
    im.putalpha(mask)
    return im.resize((FW, FH), Image.LANCZOS)


# ---------------- генерация ----------------

def main():
    os.makedirs(OUT, exist_ok=True)
    ranks = ['2', '3', '4', '5', '6', '7', '8', '9', '10', 'J', 'Q', 'K', 'A']
    count = 0
    for suit in ('S', 'H', 'D', 'C'):
        for rank in ranks:
            face = build_face(rank, suit)
            face.save(os.path.join(OUT, f'{rank}{suit}.png'))
            count += 1
    build_back().save(os.path.join(OUT, 'back.png'))
    print('сгенерировано карт:', count, '+ рубашка ->', OUT)

    # контактный лист для проверки
    cols, rows = 13, 5
    cw, ch = 106, 144
    pad, top = 8, 22
    sheet = Image.new('RGB', (cols * (cw + pad) + pad, rows * (ch + top) + pad), (238, 238, 238))
    sd = ImageDraw.Draw(sheet)
    lbl = ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf', 11)
    names = [f'{r}{s}.png' for s in ('S', 'H', 'D', 'C') for r in ranks] + ['back.png']
    for i, name in enumerate(names):
        im = Image.open(os.path.join(OUT, name)).convert('RGBA').resize((cw, ch), Image.LANCZOS)
        x = pad + (i % cols) * (cw + pad)
        y = pad + (i // cols) * (ch + top)
        sheet.paste(im, (x, y), im)
        sd.text((x + cw // 2, y + ch + 3), name, font=lbl, fill=(0, 0, 0), anchor='ma')
    os.makedirs('/tmp/render', exist_ok=True)
    sheet.save('/tmp/render/seasons_contact.png')

    # крупный фрагмент: 8 показательных карт в натуральную величину
    detail_names = ['AS.png', '10H.png', 'KD.png', '7C.png', 'QS.png', 'JD.png', 'KC.png', 'back.png']
    det = Image.new('RGB', (len(detail_names) * (FW + 10) + 10, FH + 20), (240, 240, 240))
    for i, name in enumerate(detail_names):
        im = Image.open(os.path.join(OUT, name)).convert('RGBA')
        det.paste(im, (10 + i * (FW + 10), 10), im)
    det.save('/tmp/render/seasons_detail.png')
    print('контактные листы: /tmp/render/seasons_contact.png, /tmp/render/seasons_detail.png')


if __name__ == '__main__':
    main()
