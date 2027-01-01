"""The blast of a grenade, in four looks on the same spot of the arena. Every pixel of the grenade and of whoever stands there flies off and lands. Writes blast_A to D.png and blast.gif to Output."""
import os
import sys
from multiprocessing import Pool
import numpy as np
from PIL import Image, ImageDraw

HERE = os.path.dirname(os.path.abspath(__file__)); OUT = os.path.join(HERE, '..', '..', 'Output')
for folder in ('Prisoner', 'Arena', 'Inventory', 'Font', 'Cell'): sys.path.insert(0, os.path.join(HERE, '..', folder))
import parts2 as Q
from hatches import BASE
from inventory import F
from guns import art

X0, Y0, W, H = 232, 388, 204, 132      # the part of the arena we look at
FL, CX = 504 - Y0, 337 - X0            # floor and middle of the blast
STEP, BOOM, END = 1 / 50, .8, 3.6
NAMES = ('A  Fireball', 'B  Shrapnel', 'C  Molten', 'D  Fireball and molten')
HEAT = [(0, (46, 42, 46)), (.35, (150, 44, 18)), (.6, (236, 102, 20)), (.8, (255, 186, 70)), (1, (255, 250, 226))]      # as in Burn_Include
BAYER = np.array([[0, 8, 2, 10], [12, 4, 14, 6], [3, 11, 1, 9], [15, 7, 13, 5]]) / 16.
GX, GY = np.meshgrid(np.arange(W), np.arange(H)); DITHER = np.tile(BAYER, (H // 4 + 1, W // 4 + 1))[:H, :W]
SOLID = (GY + Y0 >= 396) & (GY + Y0 < 413) & (GX + X0 < 336) | (GY >= FL)


def hot(v):
    for (a, p), (b, q) in zip(HEAT, HEAT[1:]):
        if v <= b: k = max(0, v - a) / (b - a); return np.array(p) * (1 - k) + np.array(q) * k
    return np.array(HEAT[-1][1], float)


def noise(x, y, seed=0):
    def grid(i, j): v = np.sin(i * 12.9898 + j * 78.233 + seed * 37.719) * 43758.5453; return v - np.floor(v)
    i, j = np.floor(x), np.floor(y); u, v = x - i, y - j; u, v = u * u * (3 - 2 * u), v * v * (3 - 2 * v)
    return (grid(i, j) * (1 - u) + grid(i + 1, j) * u) * (1 - v) + (grid(i, j + 1) * (1 - u) + grid(i + 1, j + 1) * u) * v


def rough(x, y, seed=0): return noise(x, y, seed) * .6 + noise(x * 2.1, y * 2.1, seed + 1) * .28 + noise(x * 4.3, y * 4.3, seed + 2) * .12


def cells(a): return [(i, j, a[j, i, :3].astype(float)) for j, i in zip(*np.nonzero(a[..., 3]))]


class Piece:
    """A torn off part, flying and turning as one"""
    def __init__(s, px, v, spin):
        x, y = np.array([p[0] for p in px], float), np.array([p[1] for p in px], float); s.at = np.array([x.mean(), y.mean()]); s.x, s.y = x - s.at[0], y - s.at[1]
        s.color = np.array([p[2] for p in px]); s.v = np.array(v, float); s.spin = spin; s.turn = 0.; c = np.cov(s.x, s.y); s.long = -.5 * np.arctan2(2 * c[0, 1], c[0, 0] - c[1, 1])

    def step(s):
        s.v[1] += 420 * STEP; s.at += s.v * STEP; s.turn += s.spin * STEP; high = (s.at[1] + np.sin(s.turn) * s.x + np.cos(s.turn) * s.y).min(); under = 413 - Y0
        if s.at[0] < 336 - X0 and high < under and s.v[1] < 0: s.at[1] += under - high; s.v[1] *= -.3
        low = (s.at[1] + np.sin(s.turn) * s.x + np.cos(s.turn) * s.y).max()
        if low > FL - 1:
            s.at[1] -= low - FL + 1; s.v[1] *= -.25; s.v[0] *= .7; s.spin *= .6
            if abs(s.v[1]) < 25: s.v[1] = 0; s.spin = 9 * np.sin(2 * (s.long - s.turn)); s.v[0] *= .9

    def draw(s, im):
        r = int(np.hypot(s.x, s.y).max()) + 2; yy, xx = np.mgrid[-r:r + 1, -r:r + 1]; c, n = np.cos(-s.turn), np.sin(-s.turn)
        lookup = {(int(round(x)), int(round(y))): k for x, y, k in zip(s.x, s.y, s.color)}
        for dx, dy in zip(xx.ravel(), yy.ravel()):
            k = lookup.get((int(round(dx * c - dy * n)), int(round(dx * n + dy * c)))); x, y = int(round(s.at[0] + dx)), int(round(s.at[1] + dy))
            if k is not None and 0 <= x < W and 0 <= y < FL: im[y, x] = k


class Blast:
    def __init__(s, style):
        s.style = style; s.r = np.random.default_rng(11); s.pieces = []; s.bits = []; s.ground = np.zeros(W, int); s.lying = {}; s.burning = []; s.scorch = np.zeros((16, W))
        a = Q.build(shirt='tank', shoe='combat', gun=False, hair=0, hc='green', top='zipped', suit='orange', skin='tan'); b = Q.build(shirt='tank', shoe='combat', gun=False, hair=3, hc='pink', top='zipped', suit='blue', skin='pale')[:, ::-1]
        s.near = s.stand(a, CX - 21); s.far = s.stand(b, CX + 62); s.nade = [(i - 2, j - 5, c) for i, j, c in cells(art('Grenade'))]

    def stand(s, a, x):
        px = cells(a); mid = (min(p[0] for p in px) + max(p[0] for p in px)) // 2; low = max(p[1] for p in px); return [(x + i - mid, FL - 1 + j - low, c) for i, j, c in px]

    def bit(s, x, y, v, color, heat=0., cool=1.5): s.bits.append([x, y, v[0], v[1], np.array(color, float), heat, cool])

    def away(s, x, y, power, mess=.35):
        d = np.array([x - CX, y - FL - 6.]); n = max(6, np.hypot(*d)); d = d / n; d[1] -= .35; a = s.r.normal(0, mess); c, k = np.cos(a), np.sin(a); return np.array([d[0] * c - d[1] * k, d[0] * k + d[1] * c]) * power / (1 + n / 26)

    def explode(s):
        groups = {'head': [], 'body': [], 'arm': [], 'leg': []}; top = min(p[1] for p in s.near)
        for x, y, c in s.near:
            reach = np.hypot(x - CX, (y - FL) * .8); up = y - top
            if reach < 23 + s.r.normal(0, 3): s.bit(x, y, s.away(x, y, s.r.uniform(260, 620)), c if s.r.random() < .55 else ((142, 24, 28), (176, 36, 38), (214, 198, 170))[s.r.integers(3)])
            else: groups['head' if up < 16 else 'arm' if x < CX - 26 and up < 32 else 'body' if up < 32 else 'leg'].append((x, y, c))
        for name, px in groups.items():
            if len(px) < 8: [s.bit(x, y, s.away(x, y, 400), c) for x, y, c in px]; continue
            x, y = np.mean([p[0] for p in px]), np.mean([p[1] for p in px]); v = s.away(x, y, dict(head=560, body=400, arm=520, leg=330)[name], .15); s.pieces.append(Piece(px, v, dict(head=-9, body=-5, arm=-11, leg=7)[name]))
        for _ in range(120): x, y = CX - 20 + s.r.uniform(-5, 5), FL - s.r.uniform(6, 34); s.bit(x, y, s.away(x, y, s.r.uniform(160, 560), .6), ((120, 18, 24), (150, 26, 30), (184, 36, 36))[s.r.integers(3)])
        s.near = []
        for p in [p for p in s.far if s.r.random() < .035]: s.far.remove(p); s.bit(p[0], p[1], (s.r.uniform(-10, 150), s.r.uniform(-130, 10)), (160, 28, 32))
        s.pieces.append(Piece(s.far, (150, -95), 1.5)); s.far = []
        for i, j, c in s.nade: a = s.r.uniform(-np.pi * .97, -np.pi * .03); s.bit(CX + i, FL - 4, np.array((np.cos(a), np.sin(a))) * s.r.uniform(230, 520), c, 1.25, .9)
        if s.style >= 2:
            for _ in range((95, 85)[s.style - 2]): a = s.r.uniform(-np.pi * .98, -np.pi * .02); s.burning.append([CX, FL - 4., *(np.array((np.cos(a), np.sin(a))) * s.r.uniform(40, 330)), s.r.uniform(.8, 1.25), s.r.uniform(.5, 1.1), []])
        for x in range(W):
            e = np.clip(1.15 - abs(x - CX) / 26, 0, 1) * s.r.uniform(.8, 1)
            for j in range(16): s.scorch[j, x] = max(0, e * (1 - j / (3 + 9 * e)))

    def land(s, x, color, heat, cool):
        x = int(np.clip(x, 1, W - 2))
        for _ in range(20):
            a, b = s.ground[x - 1], s.ground[x + 1]
            if min(a, b) < s.ground[x] and 1 < x < W - 2: x += -1 if a < b else 1
            else: break
        s.lying[(x, FL - 1 - s.ground[x])] = [color, heat, cool]; s.ground[x] += 1

    def step(s, t):
        if t < BOOM <= t + STEP: s.explode()
        for p in s.pieces: p.step()
        for b in list(s.bits):
            b[3] += 420 * STEP; b[2] *= .985; b[3] *= .985; b[0] += b[2] * STEP; b[1] += b[3] * STEP; b[5] = max(0, b[5] - STEP * b[6])
            if not 0 <= b[0] < W: s.bits.remove(b)
            elif b[1] >= FL - 1 - s.ground[int(b[0])]: s.bits.remove(b); s.land(b[0], b[4], b[5], b[6])
        for q in s.lying.values(): q[1] = max(0, q[1] - STEP * q[2])
        for b in s.burning:
            b[6] = (b[6] + [(b[0], b[1])])[-5:]
            if b[1] < FL - 1: b[3] += 420 * STEP; b[2] *= .97; b[3] *= .97; b[0] += b[2] * STEP; b[1] = min(FL - 1, b[1] + b[3] * STEP)
            b[4] -= STEP * b[5] * (.55 if b[1] < FL - 1 else .42)
        s.burning = [b for b in s.burning if b[4] > .05 and 0 <= b[0] < W]

    def paint(s, im, density, heat, smoke, warm):
        """Gas: hard steps of heat, then smoke that thins out in dots"""
        fire = (density > 0) & (heat > .12) & ~SOLID
        for low, high, v in ((.12, .3, .38), (.3, .48, .58), (.48, .68, .74), (.68, .86, .88), (.86, 9, 1.)): im[fire & (heat >= low) & (heat < high)] = hot(v)
        gas = (smoke > DITHER * .9 + .05) & ~fire & ~SOLID; shade = np.clip(smoke * 1.5 + (density > .3) * .2, 0, 1)
        for low, c in ((0, (34, 32, 40)), (.5, (50, 46, 53)), (.85, (70, 63, 68))): k = gas & (shade >= low); im[k] = np.array(c) + warm[k][:, None] * np.array((120, 46, 12))

    def draw(s, t):
        im = BASE[Y0:Y0 + H, X0:X0 + W].copy(); a = t - BOOM; im[FL:FL + 16] *= (1 - .86 * s.scorch[:H - FL])[..., None]
        for x, y, c in s.near + s.far: 0 <= x < W and im.__setitem__((int(y), int(x)), c)
        for (x, y), (c, v, _) in s.lying.items(): im[y, x] = hot(v) if v > .3 else c * .9
        for p in s.pieces: p.draw(im)
        for b in s.bits:
            if b[1] >= 0 and b[5] <= .3: im[int(b[1]), int(b[0])] = b[4]
        if a < 0:
            k = min(1, t / .62); x = CX + (1 - k) * 92; y = FL - 1 - abs(np.cos(k * np.pi * 1.5)) * 42 * (1 - k) ** .8
            for i, j, c in s.nade: 0 <= int(x + i) < W and im.__setitem__((int(y + j), int(x + i)), c)
            return im
        flash = np.exp(-a * (7, 13, 9, 8)[s.style]); embers = sum(b[4] for b in s.burning) / 95 * .8 if s.style >= 2 else 0; d = np.hypot(GX - CX, (GY - FL + 12) * 1.1)
        glow = np.clip(1 - d / 130, 0, 1) ** 1.6 * (flash + embers * .5); im = im * (1 + glow[..., None] * 2.6) + np.array((255, 128, 40.)) * (glow * .30)[..., None]
        R = (46, 36, 30, 40)[s.style] * (1 - np.exp(-a * 17)) + 7 * min(a, 1.4) + .01; rise = (26, 15, 20, 26)[s.style] * a; cy = FL - 11 - rise - R * .22
        n = rough((GX - CX) / 13 + 50, (GY + rise * 1.6) / 13 + 50 + a, 3); dx, dy = (GX - CX) / 1.08, GY - cy
        if s.style == 0:
            dens = 1 - np.hypot(dx, dy) / R + (n - .5) * 1.15; heat = dens * 1.15 + .62 - a * 2.1 + (n - .5) * .5; smoke = np.clip(dens * 1.5 + .25, 0, 1) * np.clip(1.45 - a * .68, 0, 1)
        elif s.style == 3: dens = 1 - np.hypot(dx, dy) / R + (n - .5) * 1.25; heat = dens * 1.15 + .62 - a * 2.4 + (n - .5) * .6; smoke = np.clip(dens * 1.5 + .2, 0, 1) * np.clip(1.25 - a * .68, 0, 1)
        elif s.style == 1:
            low = np.hypot(dx / 1.75, (GY - FL + 5 + rise * .7) / .72); dens = 1 - low / R + (n - .5) * 1.2; heat = np.where(a < .1, 1.5 - np.hypot(dx, GY - FL + 5) / (26 - a * 130), 0); smoke = np.clip(dens * 1.2 + .1, 0, 1) * np.clip(1.15 - a * .62, 0, 1)
        else: dens = 1 - np.hypot(dx, dy) / R + (n - .5) * 1.1; heat = dens * 1.2 + .6 - a * 4; smoke = np.clip(dens * 1.2, 0, 1) * np.clip(.95 - a * .6, 0, 1)
        s.paint(im, np.where(heat > .12, 1, dens), heat, smoke, np.clip((GY - cy) / R + .3, 0, 1) * min(1, flash * 1.4 + embers * .5))
        if s.style == 1 and a < .17:      # spikes, and the air it pushes away
            angle = np.arctan2(GY - FL + 5, GX - CX); far = np.hypot(GX - CX, GY - FL + 5)
            for i in range(17):
                to = -np.pi * (i + .5 + s_rand(i) * .7) / 17.6; size = (38 + 48 * s_rand(i + 40)) * min(1, a / .035 + .35); off = abs(angle - to) * far; thick = 3.6 * (1 - far / size) * (1 - a / .2); k = (off < thick) & (far < size) & (far > a * 330 - 10) & ~SOLID
                im[k] = hot(1.); edge = (off < thick + 1) & ~k & (far < size) & (far > a * 330 - 10) & ~SOLID; im[edge] = hot(.75)
        if s.style == 1 and a < .3: far = np.hypot(GX - CX, GY - FL + 5); ring = (abs(far - 300 * a - 12) < 1) & ~SOLID; im[ring] = im[ring] * .55 + np.array((235, 228, 215)) * .45 * (1 - a / .32)
        burns = im.sum(-1) * (im[..., 0] > 140) * (im[..., 0] > im[..., 2] * 1.1); cooler = lambda x, y, v: hot(v).sum() < burns[int(y), int(x)]      # nothing cooler shows in front of the fire
        for b in s.burning:
            size = b[4] > .95 and a < .5
            for i, (x, y) in enumerate(b[6]):
                v = b[4] - (len(b[6]) - 1 - i) * .14
                if v > .2 and 0 <= int(x) < W - 1 and 1 <= int(y) < FL and not cooler(x, y, min(1, v)): im[int(y), int(x)] = hot(min(1, v)); size and i > 2 and im.__setitem__((int(y) - 1, slice(int(x), int(x) + 2)), hot(min(1, v)))
            if b[1] >= FL - 1 and 0 <= int(b[0]) < W:      # small flames where it lies
                for j in range(int(1 + b[4] * 5 * noise(np.array(t * 11 + b[0] * 3.1), np.array(b[0]), 5))): im[FL - 1 - j, int(b[0])] = hot(max(.4, min(1, b[4] + .35) - j * .14))
        for b in s.bits:      # the grenade itself, with a hot line behind it
            if b[5] <= .3: continue
            for i in range((5, 9, 4, 4)[s.style]):
                x, y = b[0] - b[2] * i * .0035, b[1] - b[3] * i * .0035
                if 0 <= int(x) < W and 0 <= int(y) < FL and not SOLID[int(y), int(x)] and not cooler(x, y, min(1, max(.35, b[5] - i * .09))): im[int(y), int(x)] = hot(min(1, max(.35, b[5] - i * .09)))
        return im * (1 - .8 * max(0, 1 - a / .03)) + np.array((255, 246, 222.)) * .8 * max(0, 1 - a / .03) * np.clip(1 - d / 150, 0, 1)[..., None] if a < .03 else im


def s_rand(i): v = np.sin(i * 91.17 + 3.3) * 43758.5453; return v - np.floor(v)


def run(style):
    b = Blast(style); frames = []
    for n in range(int(END / STEP)): b.step(n * STEP); frames.append(np.clip(b.draw(n * STEP), 0, 255).astype(np.uint8))
    return frames


if __name__ == '__main__':
    only = ['ABCD'.index(k) for k in sys.argv[1:]] or range(4)      # 'blast.py D' draws only that one, with its own film
    with Pool(4) as pool: runs = dict(zip(only, [[Image.fromarray(f) for f in frames] for frames in pool.map(run, only)]))
    at = ((.76, 'Before'), (.84, '0.04 s'), (.92, '0.12 s'), (1.1, '0.3 s'), (1.5, '0.7 s'), (3.5, 'After')); Z = 3; cols = 3
    for style in only:
        o = Image.new('RGB', (cols * (W * Z + 10) + 10, 2 * (H * Z + 40) + 10), (24, 25, 31)); d = ImageDraw.Draw(o)
        for i, (t, name) in enumerate(at): x, y = 10 + i % cols * (W * Z + 10), 38 + i // cols * (H * Z + 40); d.text((x, y - 30), (NAMES[style] + '   ' if i == 0 else '') + name, font=F(20, True), fill=(255, 190, 110)); o.paste(runs[style][round(t / STEP)].resize((W * Z, H * Z), 0), (x, y))
        o.save(os.path.join(OUT, 'blast_%s.png' % 'ABCD'[style]))
    order = [(n, 40) for n in range(0, len(runs[only[0]]), 2)] + [(n, 100) for n in range(36, 92)] + [(len(runs[only[0]]) - 1, 900)]; film = []      # once at full speed, then slowly
    for n, _ in order:
        k = 3 if len(only) == 4 else 5; wide = 2 if len(only) == 4 else 1; o = Image.new('RGB', (wide * (W * k + 8) + 8, -(-len(only) // wide) * (H * k + 34) + 4), (24, 25, 31)); d = ImageDraw.Draw(o)
        for i, style in enumerate(only): x, y = 8 + i % wide * (W * k + 8), 30 + i // wide * (H * k + 34); o.paste(runs[style][n].resize((W * k, H * k), 0), (x, y)); d.text((x + 2, y - 26), NAMES[style], font=F(18, True), fill=(255, 190, 110))
        film.append(o.quantize(256, method=Image.Quantize.MAXCOVERAGE, dither=0))
    film[0].save(os.path.join(OUT, 'blast%s.gif' % ('' if len(only) == 4 else '_' + ''.join(sys.argv[1:]))), save_all=True, append_images=film[1:], duration=[t for _, t in order], loop=0)
