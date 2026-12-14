"""Фоны сезонов в стиле колоды. Запуск из папки проекта: python make_scene_assets.py"""
import math, os, random
from PIL import Image, ImageDraw, ImageFilter

W, H, SS = 900, 640, 2
OUT = os.path.join('Resources', 'Scene')
#        небо верх        небо низ          холмы: дальний, средний, ближний        светило
THEMES = [((86, 150, 200), (250, 214, 224), [(150, 190, 150), (92, 150, 100), (48, 104, 70)], (255, 244, 214)),
          ((232, 120, 60), (255, 216, 130), [(196, 140, 70), (160, 106, 40), (104, 70, 26)], (255, 250, 190)),
          ((120, 140, 170), (240, 190, 130), [(176, 120, 60), (140, 82, 40), (92, 56, 30)], (255, 230, 190)),
          ((14, 28, 62), (96, 130, 176), [(150, 174, 206), (110, 138, 176), (62, 90, 132)], (232, 242, 255))]

def mix(a, b, t):
    return tuple(int(x + (y - x) * t) for x, y in zip(a, b))

def tree(d, x, y, s, season):
    if season == 3:  # ель в снегу
        for i in range(3):
            top, half = y - s * (2.2 - i * 0.5), s * (0.45 + i * 0.2)
            d.polygon([(x, top), (x - half, top + s), (x + half, top + s)], fill=(30, 62, 80))
            d.polygon([(x, top), (x - half * .4, top + s * .4), (x + half * .4, top + s * .4)], fill=(235, 242, 250))
        return
    d.line((x, y, x, y - s), fill=(84, 56, 40), width=int(s * .16))
    crown = [(244, 160, 190), (255, 196, 214), (232, 128, 170)] if season == 0 else [(90, 130, 40), (120, 160, 46), (70, 110, 36)] if season == 1 else [(200, 90, 30), (224, 140, 30), (160, 50, 30)]
    for _ in range(26):
        px, py = x + random.uniform(-.6, .6) * s, y - s * 1.3 + random.uniform(-.5, .5) * s
        r = random.uniform(.16, .3) * s
        d.ellipse((px - r, py - r, px + r, py + r), fill=random.choice(crown))

def background(n):
    random.seed(n)
    top, bottom, hills, light = THEMES[n]
    im = Image.new('RGB', (W * SS, H * SS))
    d = ImageDraw.Draw(im)
    for y in range(H * SS):
        d.line((0, y, W * SS, y), fill=mix(top, bottom, y / (H * SS)))
    glow = Image.new('L', im.size, 0)
    ImageDraw.Draw(glow).ellipse((1180, 260, 1560, 640), fill=150)
    im.paste(light, (0, 0), glow.filter(ImageFilter.GaussianBlur(70)))
    d.ellipse((1300, 380, 1440, 520), fill=light)
    for layer, color in enumerate(hills):
        base = (340 + layer * 100) * SS
        ridge = lambda x: base + math.sin(x / (210 - layer * 30) + n + layer * 2) * 36 * SS / (1 + layer * .3)
        d.polygon([(0, H * SS)] + [(x, ridge(x)) for x in range(0, W * SS + 20, 20)] + [(W * SS, H * SS)], fill=color)
        for side in (random.uniform(20, 260), random.uniform(1540, 1780), random.uniform(20, 1780)):
            tree(d, side, ridge(side) + 8, (24 + layer * 14) * SS, n)
    im = Image.blend(im, Image.new('RGB', im.size, (0, 0, 0)), 0.18)  # чтобы карты читались
    return im.resize((W, H), Image.LANCZOS)

os.makedirs(OUT, exist_ok=True)
for n in range(4):
    background(n).save(os.path.join(OUT, f'bg{n}.png'))
print('фоны сохранены в', OUT)
