"""Духи, карты наград и значки меток. Запуск из папки проекта: python make_sprites.py"""
import math, os
from PIL import Image, ImageDraw

OUT = os.path.join('Resources', 'Scene')
S = 4  # суперсэмплинг
INK, IVORY, GOLD = (45, 30, 40), (250, 244, 230), (230, 175, 40)
# тело, тень, румянец
SPIRITS = [((244, 140, 180), (190, 60, 115), (230, 80, 130)),
           ((255, 190, 50), (205, 120, 10), (240, 110, 40)),
           ((214, 105, 40), (140, 58, 16), (240, 150, 60)),
           ((150, 205, 245), (50, 110, 170), (120, 150, 230))]

def new(w, h):
    im = Image.new('RGBA', (w * S, h * S))
    return im, ImageDraw.Draw(im)

def save(im, name):
    im.resize((im.width // S, im.height // S), Image.LANCZOS).save(os.path.join(OUT, name + '.png'))

def circle(d, x, y, r, **kw):
    d.ellipse(((x - r) * S, (y - r) * S, (x + r) * S, (y + r) * S), **kw)

def poly(d, pts, **kw):
    d.polygon([(x * S, y * S) for x, y in pts], **kw)

def line(d, pts, color, width):
    d.line([(x * S, y * S) for x, y in pts], fill=color, width=width * S, joint='curve')

def at(angle, r, c=80):
    a = math.radians(angle)
    return c + math.cos(a) * r, c + math.sin(a) * r

def spirit(n, pose):
    body, dark, blush = SPIRITS[n]
    im, d = new(160, 160)
    if n == 0:    # весна: лепестки
        for a in range(0, 360, 60):
            circle(d, *at(a, 48), 27, fill=body, outline=dark, width=3 * S)
    elif n == 1:  # лето: лучи
        for a in range(0, 360, 30):
            poly(d, [at(a - 13, 46), at(a, 78), at(a + 13, 46)], fill=body, outline=dark)
    elif n == 2:  # осень: кленовый лист
        radii = [76, 46, 66, 40, 70, 46, 56, 40, 56, 46, 70, 40, 66, 46]
        poly(d, [at(-90 + i * 360 / 14, r) for i, r in enumerate(radii)], fill=body, outline=dark)
    else:         # зима: снежинка
        for a in range(-90, 270, 60):
            line(d, [at(a, 30), at(a, 74)], dark, 9)
            for side in (-1, 1):
                line(d, [at(a, 56), at(a + side * 15, 70)], dark, 6)
    circle(d, 80, 80, 46, fill=body, outline=dark, width=4 * S)
    circle(d, 66, 62, 13, fill=tuple(min(255, c + 45) for c in body))
    for x in (62, 98):
        if pose == 'hurt':
            line(d, [(x - 8, 68), (x + 8, 80)], INK, 4)
            line(d, [(x - 8, 80), (x + 8, 68)], INK, 4)
        else:
            circle(d, x, 75, 9, fill=INK)
            circle(d, x + 3, 71, 3, fill='white')
        circle(d, x + (-9 if x < 80 else 9), 91, 7, fill=blush)
    if pose == 'laugh':
        d.pieslice((60 * S, 76 * S, 100 * S, 116 * S), 0, 180, fill=INK)
    else:
        box = (66 * S, 94 * S, 94 * S, 114 * S)
        d.arc(box, *((180, 360) if pose == 'hurt' else (0, 180)), fill=INK, width=4 * S)
    save(im, f'spirit{n}_{pose}')

def perk(n):
    main, dark = [((186, 60, 40), (120, 30, 20)), ((43, 108, 163), (24, 72, 111))][n]
    im, d = new(200, 150)
    d.rounded_rectangle((0, 0, 200 * S - 1, 150 * S - 1), 16 * S, fill=IVORY, outline=main, width=5 * S)
    circle(d, 100, 50, 40, fill=main)
    if n == 0:  # меч
        poly(d, [(100, 14), (108, 28), (108, 62), (92, 62), (92, 28)], fill=IVORY, outline=dark)
        line(d, [(80, 64), (120, 64)], GOLD, 7)
        line(d, [(100, 66), (100, 84)], GOLD, 8)
    else:       # щит
        poly(d, [(74, 24), (100, 16), (126, 24), (122, 62), (100, 86), (78, 62)], fill=IVORY, outline=dark)
        poly(d, [(100, 28), (114, 50), (100, 72), (86, 50)], fill=GOLD)
    save(im, f'perk{n}')

def mark(n):
    color = [(214, 60, 30), (40, 120, 215), (225, 165, 20)][n - 1]
    im, d = new(36, 36)
    circle(d, 18, 18, 17, fill=color, outline=IVORY, width=2 * S)
    shapes = {1: [(19, 5), (27, 19), (24, 29), (13, 30), (9, 20), (15, 22)],   # пламя
              2: [(18, 6), (26, 21), (23, 28), (13, 28), (10, 21)],            # капля
              3: [(21, 5), (10, 20), (17, 20), (14, 31), (26, 15), (19, 15)]}  # молния
    poly(d, shapes[n], fill=IVORY)
    save(im, f'mark{n}')

os.makedirs(OUT, exist_ok=True)
for n in range(4):
    for pose in ('idle', 'hurt', 'laugh'):
        spirit(n, pose)
perk(0); perk(1)
for n in (1, 2, 3):
    mark(n)
print('спрайты сохранены в', OUT)
