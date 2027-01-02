"""The RPG on his shoulder, its rocket in flight and how big it goes off. Writes rpg_sheet.png and rpg.gif to Output."""
import os
import numpy as np
from PIL import Image, ImageDraw, ImageFont
import guns
from guns import COLORS, P, Q, METAL, BLACK, RED, WHITE, WOOD, GOLD
from blast import BASE, hot, rough, BAYER

OUT = os.path.join(guns.HERE, '..', '..', 'Output')
# 33 wide, so it fits the canvas. He holds it around column 11, and the tube goes on behind his shoulder
RPG, ROCKET = guns.GUNS['RPG'], guns.GUNS['Rocket']
EMPTY = [row[:19] + '.' * 12 for row in RPG]
GRENADE_REACH, REACH = 80, 120   # Pixels the blast travels
TEAR = 70


def pixels(rows, paints=()):
    guns.GUNS['_'] = [r.ljust(max(map(len, rows)), '.') for r in rows]; return guns.art('_', paints)


def stamp(im, a, x, y):
    for j, i in zip(*np.nonzero(a[..., 3])):
        if 0 <= x + i < im.shape[1] and 0 <= y + j < im.shape[0]: im[int(y + j), int(x + i)] = a[j, i, :3]


def man(rows, look, paints=(), flip=False):
    """The grip lies in his front hand, and the tube on his shoulder"""
    guns.GUNS['_'] = [('.' * 0) + r for r in rows]; big = np.pad(Q.build(**dict(dict(shirt='tank', shoe='combat', gun=False), **look)), ((4, 0), (14, 20), (0, 0))); base = big.copy()
    gun = guns.art('_', paints); hx, hy = 14 + P.OX + 11, 4 + P.HT - 3 - 31; x0, y0 = hx - 17, hy - 6
    stamp4 = [(j, i) for j, i in zip(*np.nonzero(gun[..., 3]))]
    for j, i in stamp4: big[y0 + j, x0 + i] = gun[j, i]
    yy, xx = np.mgrid[:big.shape[0], :big.shape[1]]; hand = ((xx + .5 - hx - .4) ** 2 + (yy + .5 - hy - .8) ** 2 < 2.1 ** 2) & (base[..., 3] > 0); big[hand] = base[hand]
    muzzle = (x0 + 30, y0 + 4); back = (x0, y0 + 4)
    if flip: big = big[:, ::-1]; muzzle = (big.shape[1] - 1 - muzzle[0], muzzle[1]); back = (big.shape[1] - 1 - back[0], back[1])
    return big, muzzle, back


class Puff:
    def __init__(s, x, y, vx, vy, size, life, r): s.x, s.y, s.vx, s.vy, s.size, s.life, s.age, s.seed = x, y, vx, vy, size, life, 0., r.uniform(0, 99)
    def step(s, dt): s.age += dt; s.x += s.vx * dt; s.y += s.vy * dt; s.vx *= .93; s.vy = s.vy * .93 - .5
    def draw(s, im):
        k = s.age / s.life; size = s.size * (.5 + .9 * min(1, k * 3)); n = int(size) + 2
        for j in range(-n, n + 1):
            for i in range(-n, n + 1):
                x, y = int(s.x + i), int(s.y + j)
                if not (0 <= x < im.shape[1] and 0 <= y < im.shape[0]): continue
                thick = (1 - np.hypot(i, j) / size) * 1.6 + (rough(np.array((x + s.seed * 9) / 5.), np.array(y / 5.)) - .5) * .9 - k * 1.25
                if thick > BAYER[y % 4, x % 4] * .55: im[y, x] = (94, 88, 94) if thick > .8 else (66, 61, 69) if thick > .4 else (44, 41, 50)


def fireball(im, cx, cy, a, reach, floor):
    H, W = im.shape[:2]; gy, gx = np.mgrid[:H, :W]; d = np.hypot(gx - cx, (gy - cy) * 1.05); R = reach * .62 * (1 - np.exp(-a * 15)); up = a * 24
    n = rough(gx / 11., (gy + up) / 11., 3); body = 1 - d / max(R, 1) + (n - .5) * .9; heat = np.clip(body * 1.5 + .35, 0, 1.2) * np.exp(-a * 2.3) + (n - .5) * .25; solid = gy >= floor
    glow = np.clip(1 - d / (reach * 1.9), 0, 1) ** 1.6 * np.exp(-a * 7); im = im * (1 + glow[..., None] * 2.4) + np.array((255, 128, 40.)) * (glow * .3)[..., None]
    dither = np.tile(BAYER, (H // 4 + 1, W // 4 + 1))[:H, :W]; smoke = np.clip(body * 1.4, 0, 1) * np.clip(1.7 - a, 0, 1); gas = (smoke > dither * .9 + .05) & ~solid
    for low, c in ((0, (34, 32, 40)), (.35, (50, 46, 53)), (.7, (70, 63, 68))): im[gas & (smoke > low)] = c
    for low, v in ((.14, .38), (.3, .58), (.48, .74), (.66, .88), (.84, 1.)): im[(body > 0) & (heat > low) & ~solid] = hot(v)
    return im


def film():
    X0, Y0, W, H = 150, 376, 480, 140; floor = 504 - Y0; dt = .02; r = np.random.default_rng(4); frames = []; puffs = []
    look = dict(hair=0, hc='green', top='zipped', suit='orange', skin='tan'); loaded, muzzle, back = man(RPG, look); empty, _, _ = man(EMPTY, look); foe = Q.build(shirt='tank', shoe='combat', gun=False, hair=3, hc='pink', top='zipped', suit='blue', skin='pale')[:, ::-1]
    low = lambda a: np.nonzero(a[..., 3].any(1))[0].max(); mx, my = 30, floor - 1 - low(loaded); fx, fy = 385, floor - 1 - low(foe); rocket = pixels(ROCKET)
    x, y, v = mx + muzzle[0] - 19., my + muzzle[1] - 3., 0.; shot, boom = .7, None
    for k in range(150):
        t = k * dt; im = BASE[Y0:Y0 + H, X0:X0 + W].astype(float).copy()
        kicked = 0 if t < shot else 3 * np.exp(-(t - shot) * 7); stamp(im, loaded if t < shot else empty, int(mx - kicked), my)
        if boom is None or t < boom + .04: stamp(im, foe, fx, fy)
        if abs(t - shot) < dt / 2:
            for _ in range(13): puffs.append(Puff(mx + back[0], my + back[1], -r.uniform(40, 330), r.uniform(-45, 45), r.uniform(4, 8), r.uniform(.5, 1.1), r))
        if t >= shot and boom is None:
            since = t - shot; v = 430 if since < .12 else min(1000, v + 2600 * dt); x += v * dt; y += (0 if since < .12 else 2.) * dt
            if since >= .12: puffs.extend(Puff(x - q, y + 3, r.uniform(-12, 12), r.uniform(-9, 5), r.uniform(2.6, 4.6), r.uniform(.7, 1.3), r) for q in range(0, int(v * dt), 5))
            if x + 19 > fx + 14: boom = t
        for p in puffs: p.draw(im)
        if t >= shot and boom is None:
            if t - shot >= .12:
                for q in range(r.integers(9, 15)):
                    w = max(0, 2.4 - q * .2)
                    for j in range(-3, 4):
                        if abs(j) <= w and 0 <= x - q < W: im[int(y + 2.5 + j), int(x - q)] = hot(1 - q * .06 - abs(j) * .13)
            stamp(im, rocket, int(x), int(y))
        if boom is not None and t - boom < 1.7: im = fireball(im, fx + 12, fy + 22, t - boom + .02, REACH, floor)
        for p in puffs: p.step(dt)
        puffs = [p for p in puffs if p.age < p.life]
        frames.append(Image.fromarray(np.clip(im, 0, 255).astype(np.uint8)).resize((W * 3, H * 3), 0))
    return frames, shot, boom


if __name__ == '__main__':
    frames, shot, boom = film(); frames[0].save(os.path.join(OUT, 'rpg.gif'), save_all=True, append_images=frames[1:], duration=40, loop=0)   # Half speed
    font = lambda s: ImageFont.truetype('arialbd.ttf', s); BG, CARD = (30, 33, 42), (44, 48, 60); o = Image.new('RGB', (1456, 1290), BG); d = ImageDraw.Draw(o)
    def card(x, y, w, h, name): d.rectangle((x, y, x + w, y + h), fill=CARD); d.text((x + 10, y + 7), name, (255, 170, 70), font(20))
    def paste(a, x, y, k): i = Image.fromarray(a); i = i.resize((i.width * k, i.height * k), 0); o.paste(i, (int(x - i.width / 2), int(y - i.height / 2)), i)
    card(8, 8, 716, 170, 'Loaded'); paste(pixels(RPG), 366, 104, 17); card(732, 8, 350, 170, 'Empty'); paste(pixels(EMPTY)[:, :19], 907, 104, 14); card(1090, 8, 358, 170, 'The rocket'); paste(pixels(ROCKET), 1269, 104, 14)
    looks = [(RPG, dict(hair=0, hc='green', top='zipped', suit='orange', skin='tan'), (), 'On his shoulder'), (EMPTY, dict(hair=None, top='ripped', skin='brown'), (), 'After the shot'), (RPG, dict(hair=3, hc='black', top='zipped', suit='orange', skin='pale'), ((METAL, BLACK), ('nNeE', RED), (WOOD, WHITE)), 'Painted')]
    for i, (rows, look, paints, name) in enumerate(looks): card(8 + i * 482, 186, 474, 420, name); paste(man(rows, look, paints)[0], 245 + i * 482, 408, 7)
    for i, (t, name) in enumerate(((shot + .1, 'It leaves the tube'), (shot + .32, 'The engine burns, and the smoke stays'), )): y = 614 + i * 0; 
    for i, t in enumerate((shot + .28, boom + .08)): f = frames[int(t / .02)]; o.paste(f.resize((1440, 420), 0).crop((0, 90, 1440, 420)), (8, 614 + i * 338))
    o.save(os.path.join(OUT, 'rpg_sheet.png')); print(shot, boom)
