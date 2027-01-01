"""The grenade in the paints that weapons have, and how small it is in the game. Writes grenades.png to Output."""
import os
import sys
import numpy as np
from PIL import Image, ImageDraw

HERE = os.path.dirname(os.path.abspath(__file__)); OUT = os.path.join(HERE, '..', '..', 'Output')
for folder in ('Prisoner', 'Arena', 'Inventory', 'Font', 'Cell'): sys.path.insert(0, os.path.join(HERE, '..', folder))
import parts2 as Q, prisoner as P
from hatches import BASE
from inventory import F, belt
from guns import GUNS, COLORS, H

BODY, TOP = 'nNeE', 'dmlh'
RAMP = {k: [H(c) for c in v.split()] for k, v in dict(Black='0c0c10 1c1c22 2e2e36 4e4e5a', White='8e8c88 c0beb8 e4e2dc ffffff', Red='4a0c10 861a1c c4302a ec5c48', Blue='10224a 1e4486 3070c4 5ea0ee', Purple='2a1244 4c2280 7e40c4 b47cf0', Yellow='7a5c08 c49a12 f0c824 ffe974',
    Gold='6a4410 b07a1c e8b434 fff0a0', Orange='7a3208 c05a12 f08a24 ffbe5c', Ember='7a1e08 c83c0c f87020 ffb850', Coal='100c0a 201814 322620 483a32').items()}
# name, price, body, accent and where it goes, top
LOOKS = [('Plain', 0, None, None, None, None), ('Black', 5, 'Black', None, None, None), ('Red', 5, 'Red', None, None, 'Black'), ('Blue', 5, 'Blue', None, None, 'White'), ('Purple', 5, 'Purple', None, None, None),
         ('Tiger', 25, 'Orange', 'Black', lambda x, y: (x + y) % 4 < 2, 'Black'), ('Hazard', 25, 'Yellow', 'Black', lambda x, y: y % 4 < 2, None), ('Charred', 25, 'Coal', 'Ember', lambda x, y: (np.sin(x * 12.9898 + y * 78.233) * 43758.5453) % 1 < .3, 'Black'),
         ('Gold', 100, 'Gold', None, None, 'Gold'), ('Holographic', 250, 'White', None, None, 'Gold')]


def grenade(look):
    name, _, body, accent, where, top = look; rows = GUNS['Grenade']; a = np.zeros((6, 5, 4), np.uint8)
    for y, row in enumerate(rows):
        for x, c in enumerate(row):
            if c == '.': continue
            color = COLORS[c]
            if c in BODY and body: color = RAMP[accent if where and where(x, 5 - y) else body][BODY.index(c)]
            if c in TOP and top: color = RAMP[top][TOP.index(c)]
            if c in BODY and name == 'Holographic': k = (x + y * .8) / 7; color = tuple(int((.62 + .38 * np.cos(6.283 * (k + o))) * (110 + 48 * BODY.index(c))) for o in (0, .33, .67))
            a[y, x] = (*np.clip(color, 0, 255), 255)
    return a


def put(im, a, x, y):
    for j, i in zip(*np.nonzero(a[..., 3])): im[y + j, x + i] = a[j, i, :3]


if __name__ == '__main__':
    Z = 22; cw, ch = 5 * Z + 64, 6 * Z + 86; o = Image.new('RGB', (1260, 2 * (ch + 10) + 560), (24, 25, 31)); d = ImageDraw.Draw(o)
    for i, look in enumerate(LOOKS):
        x, y = 10 + i % 5 * 249, 10 + i // 5 * (ch + 10); d.rectangle((x, y, x + 239, y + ch - 1), fill=(44, 48, 60)); d.text((x + 10, y + 8), look[0], font=F(20, True), fill=(255, 190, 110)); d.text((x + 10, y + ch - 30), '%d cigs' % look[1] if look[1] else 'free', font=F(16), fill=(160, 165, 180))
        g = Image.fromarray(grenade(look)).resize((5 * Z, 6 * Z), 0); o.paste(g, (x + 65, y + 42), g)
    X0, Y0, W, HH = 232, 430, 248, 100; im = BASE[Y0:Y0 + HH, X0:X0 + W].copy(); floor = 504 - Y0
    men = [(22, dict(hair=0, hc='green', top='zipped', suit='orange', skin='tan'), 8, 'In his hand'), (78, dict(hair=3, hc='pink', top='zipped', suit='blue', skin='pale'), 2, 'On his belt')]
    for x, look, which, _ in men:
        a = Q.build(shirt='tank', shoe='combat', gun=False, **look); b = a.copy(); g = grenade(LOOKS[which])
        if which == 2:
            b = belt(a, ('9',), 'grenade', 2); old = belt(a, ('9',), None, 2); tone = {}
            green = {(44, 74, 40), (28, 46, 28)}; diff = (b[..., :3] != a[..., :3]).any(-1); ramp = RAMP['Red']
            for j, i in zip(*np.nonzero(diff)):
                c = b[j, i, :3].astype(int)
                if c[1] > c[0] and c[1] > c[2]: b[j, i, :3] = ramp[min(3, int(c[1]) // 42)]
        ys, xs = np.nonzero(b[..., 3]); top, left = floor - 1 - ys.max(), x - xs.min(); put(im, b, left, top)
        if which == 8: hx = np.nonzero(a[:, :, 3].any(0))[0].max(); hy = int(np.nonzero(a[:, hx, 3])[0].mean()); put(im, g, left + hx - 3, top + hy - 5)
    for k, i in enumerate((0, 2, 5, 9)): put(im, grenade(LOOKS[i]), 122 + k * 12, floor - 6)
    rng = np.random.default_rng(3); gold = grenade(LOOKS[8]); bits = [gold[j, i, :3] for j, i in zip(*np.nonzero(gold[..., 3]))]
    for n, c in enumerate(bits): x = int(np.clip(212 + rng.normal(0, 11), 180, W - 2)); y = floor - 1; y -= (im[y, x] > 0).all() and tuple(im[y, x]) in {tuple(map(float, q)) for q in bits}; im[y, x] = c
    z = 5; top = 2 * (ch + 10) + 42; o.paste(Image.fromarray(np.clip(im, 0, 255).astype(np.uint8)).resize((W * z, HH * z), 0), (10, top))
    for x, t in ((22, 'Gold, in his hand'), (78, 'Red, on his belt'), (122, 'On the floor'), (190, 'A gold one, after the blast')): d.text((10 + x * z - 30, top - 30), t, font=F(18, True), fill=(255, 190, 110))
    o.save(os.path.join(OUT, 'grenades.png'))
