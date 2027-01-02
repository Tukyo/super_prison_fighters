"""Concept for the blood rocket and the acid rocket, painted over frames filmed in the game.
python blood_rocket.py <folder with br_00.png and ba_00.png up to 69>"""
import sys, math, pathlib
import numpy as np
from PIL import Image

FILM = pathlib.Path(sys.argv[1]); OUT = pathlib.Path(__file__).resolve().parents[2] / 'Output' / 'Synergies'
MUZZLE, CHEST, FLOOR = np.array([102., 207.]), np.array([90., 221.]), 243
LOAD, FIRE, BURST, FRAMES, STEP = 6, 18, 36, 70, .04
VX, VY, FALL = 307., -215., 700.
RED = [(74, 8, 15), (104, 10, 18), (138, 14, 22), (172, 20, 28), (214, 52, 54)]
ACID = [(22, 104, 18), (38, 150, 26), (51, 190, 38), (77, 225, 64), (170, 255, 140)]
BOX = (62, 118, 480, 268)

def noise(a, t): return .5 * math.sin(a * 3 + t * 9) + .3 * math.sin(a * 5 - t * 14 + 2) + .2 * math.sin(a * 8 + t * 21)
def put(img, x, y, c):
    x, y = int(math.floor(x)), int(math.floor(y))
    if 0 <= x < 480 and 0 <= y < FLOOR: img[y, x] = c
def blob(img, mid, r, way, t, pal):
    """Stretched along its way, wobbling, lit from above left"""
    ux, uy = way
    for y in range(int(mid[1] - r * 2), int(mid[1] + r * 2) + 1):
        for x in range(int(mid[0] - r * 2), int(mid[0] + r * 2) + 1):
            dx, dy = x + .5 - mid[0], y + .5 - mid[1]
            along, across = dx * ux + dy * uy, -dx * uy + dy * ux
            edge = r * (1 + .17 * noise(math.atan2(across, along), t))
            d = math.hypot(along / 1.25, across / .88) / edge
            if d > 1: continue
            lit = (-dx * .5 - dy) / r
            put(img, x, y, pal[0] if d > .84 else pal[4] if lit > .48 and d < .72 and dx < 0 else pal[3] if lit > .2 else pal[2] if lit > -.35 else pal[1])
def flight(t): return MUZZLE + np.array([VX * t, VY * t + FALL * t * t / 2])

def blur(a, r):
    """A box around every pixel, three times over, which is nearly round"""
    for _ in range(3):
        for axis in (0, 1):
            c = np.cumsum(np.pad(a, [(r + 1, r) if k == axis else (0, 0) for k in (0, 1)]), axis)
            a = (np.take(c, range(2 * r + 1, c.shape[axis]), axis) - np.take(c, range(c.shape[axis] - 2 * r - 1), axis)) / (2 * r + 1)
    return a

class Wave:
    """Thousands of drops thrown out in a shell. Where they're dense they are one body of liquid, otherwise they fly alone"""
    def __init__(self, seed):
        g = self.g = np.random.default_rng(seed); n = 5200
        low = np.arange(n) < n * .62   # Most of it goes along the floor and becomes the two waves
        angle = np.where(low, g.beta(1.3, 3.2, n) * .95, g.uniform(.3, math.pi / 2, n))
        side = np.where(g.random(n) < .5, -1, 1)
        lumps = 1 + .13 * np.sin(angle * 9 + side) + .1 * np.sin(angle * 17 + 2 * side)
        speed = np.where(low, g.normal(455, 42, n), g.normal(295, 34, n)) * lumps
        late = g.random(n) < .2; speed[late] *= g.uniform(.25, .9, late.sum())
        self.p = np.stack([flight((BURST - FIRE) * STEP)[0] + g.normal(0, 4, n), FLOOR - 4 - np.abs(g.normal(0, 4, n))], 1)
        self.v = np.stack([side * np.cos(angle) * speed, -np.sin(angle) * speed * .8], 1)
        self.shade = g.integers(1, 4, n); self.dries = g.uniform(.16, .62, n); self.age = 0.
    def step(self, time):
        for _ in range(8):
            d = time / 8; self.age += d
            self.v[:, 1] += FALL * d; self.v *= math.exp(-1.5 * d); self.p += self.v * d
            down = self.p[:, 1] > FLOOR - 1
            self.p[down, 1] = FLOOR - 1 - self.g.random(down.sum()) * 1.5
            self.v[down, 1] *= -.24; self.v[down, 0] *= math.exp(-2.6 * d)
    def draw(self, img, pal):
        here = (self.dries > self.age - .1) & (self.p[:, 0] > 1) & (self.p[:, 0] < 478) & (self.p[:, 1] > 1)
        p = self.p[here].astype(int); grid = np.zeros((270, 480)); np.add.at(grid, (p[:, 1], p[:, 0]), 1)
        thick = blur(grid, 1); body = thick > .3; body[FLOOR:] = False; body[:, 479] = False
        for x in np.nonzero(body[FLOOR - 7:FLOOR].any(0))[0]: body[FLOOR - 7 + np.argmax(body[FLOOR - 7:FLOOR, x]):FLOOR, x] = True   # Nothing floats just above the floor
        for (x, y), s in zip(p, self.shade[here]): put(img, x, y, pal[s])
        soft = blur(np.pad(grid, 0), 2); up = np.roll(soft, 2, 0) - np.roll(soft, -2, 0)   # Less above than below is a top
        for y, x in zip(*np.nonzero(body)):
            above = body[y - 1, x]; higher = body[y - 3, x]; rim = not (body[y, x - 1] and body[y, x + 1] and (y + 1 >= FLOOR or body[y + 1, x]))
            c = 4 if not above and (x * 5 + y * 3) % 7 < 3 else 3 if not higher else 0 if rim else 1 if up[y, x] > .12 or soft[y, x] < .5 else 2
            put(img, x, y, pal[c])

def load(img, i, pal):
    p = (i - LOAD) / (FIRE - LOAD); g = np.random.default_rng(4)
    for _ in range(70):   # Out of his chest and arm, around, and into the tube
        start = g.uniform(0, 1); s = (start + p * 2.2) % 1
        if p * 2.2 < s: continue
        a = CHEST + g.uniform(-5, 5, 2); swing = g.uniform(-16, 20)
        mid = (a + MUZZLE) / 2 + np.array([swing * .5 + 6, swing])
        for k in range(3):
            q = max(0, s - k * .025); at = (1 - q) ** 2 * a + 2 * q * (1 - q) * mid + q * q * MUZZLE
            put(img, *at, pal[3 if k == 0 else 2])
    blob(img, MUZZLE + np.array([2.5, -1.5]) * p, 1.5 + 5.5 * p, (.82, -.57), i * STEP, pal)

def drips(img, i, pal):
    g = np.random.default_rng(9); now = (i - FIRE) * STEP
    for k in range(95):
        born = k / 95 * (BURST - FIRE) * STEP; age = now - born; off = g.uniform(-4, 4, 2); push = g.uniform(.05, .35); n = g.integers(1, 4); c = pal[g.integers(1, 4)]
        if age < 0: continue
        at = flight(born) + off + np.array([VX * push * age, FALL * .8 * age * age / 2 + 10 * age])
        for h in range(n): put(img, at[0], at[1] - h, c)

def film(name, pal):
    shots = []; burst = Wave(3)
    for i in range(FRAMES):
        img = np.array(Image.open(FILM / f'{name}_{i:02d}.png').convert('RGB').resize((480, 270), 0))
        if LOAD <= i < FIRE: load(img, i, pal)
        if i >= FIRE: drips(img, i, pal)
        if FIRE <= i < BURST:
            t = (i - FIRE) * STEP; v = np.array([VX, VY + FALL * t]); blob(img, flight(t), 8.2, v / np.linalg.norm(v), t, pal)
            if i < FIRE + 3:
                g = np.random.default_rng(i)
                for _ in range(40): a = g.uniform(-1.1, -.1); r = g.uniform(3, 20 + 8 * (i - FIRE)); put(img, MUZZLE[0] + math.cos(a) * r, MUZZLE[1] + math.sin(a) * r, pal[g.integers(1, 5)])
        if i >= BURST: burst.step(STEP * (.6 if i == BURST else 1)); burst.draw(img, pal)
        shots.append(Image.fromarray(img).crop(BOX))
    return shots

red, acid = film('br', RED), film('ba', ACID)
w, h = red[0].size; frames = []
for a, b in zip(red, acid):
    page = Image.new('RGB', (w, h * 2 + 3), (10, 10, 14)); page.paste(a, (0, 0)); page.paste(b, (0, h + 3)); frames.append(page.resize((page.width * 3, page.height * 3), 0))
shared = Image.new('RGB', (w * 3, h * 3 * 4))
for n, i in enumerate((14, 30, 39, 60)): shared.paste(frames[i].resize((w * 3, h * 3), 0), (0, n * h * 3))
shared = shared.quantize(256, method=Image.Quantize.MAXCOVERAGE); frames = [f.quantize(palette=shared, dither=0) for f in frames]
for name, time in (('blood_rocket', 40), ('blood_rocket_slow', 130)): frames[0].save(OUT / f'{name}.gif', save_all=True, append_images=frames[1:], duration=[time] * (FRAMES - 1) + [1200], loop=0, disposal=1)
picks = [(red, 14), (red, 27), (red, 38), (red, 42), (acid, 40), (acid, 60)]
sheet = Image.new('RGB', (w * 2 * 2 + 6, (h * 2 + 6) * 3), (10, 10, 14))
for n, (s, i) in enumerate(picks): sheet.paste(s[i].resize((w * 2, h * 2), 0), (n % 2 * (w * 2 + 6), n // 2 * (h * 2 + 6)))
sheet.save(OUT / 'blood_rocket.png')
