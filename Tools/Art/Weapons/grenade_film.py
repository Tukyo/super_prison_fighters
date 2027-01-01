"""Draws the grenade, its pin and lever into the frames that grenade_film.cs took. Writes grenade_throw.gif, grenade_hold.gif and grenade_poses.png to Output."""
import glob, math, os, sys
import numpy as np
from PIL import Image, ImageDraw
HERE = os.path.dirname(os.path.abspath(__file__)); OUT = os.path.join(HERE, '..', '..', 'Output'); IN = sys.argv[1]
for folder in ('Prisoner', 'Arena', 'Inventory', 'Font', 'Cell'): sys.path.insert(0, os.path.join(HERE, '..', folder))
from guns import art
from inventory import F
NADE = art('Grenade'); W, H, CX, CY, PIN, FUSE = 300, 124, 12, -211.5 + 38, 9, 125
OPEN = NADE.copy(); OPEN[0, 3] = 0      # the lever is gone
films, rows = {}, None
for line in open(IN + '/log.txt'):
    if line.startswith('FILM'): rows = films.setdefault('throw' if '0' in line else 'hold', []); continue
    if line.strip(): rows.append([float(x) for x in line.split(',')])
def spot(x, y): return int(round(x - CX + W / 2)), int(round(H / 2 - (y - CY)))
def put(im, a, x, y):
    for j, i in zip(*np.nonzero(a[..., 3])):
        if 0 <= x + i < W and 0 <= y + j < H: im[y + j, x + i] = a[j, i, :3]
def dot(im, x, y, c):
    if 0 <= x < W and 0 <= y < H: im[y, x] = c
for name, rows in films.items():
    frames = []
    for i, r in enumerate(rows):
        im = np.array(Image.open(f'{IN}/{name}_{i:03d}.png').convert('RGB')); x, y = spot(r[1], r[2]); left = PIN + FUSE - i
        if not r[4]:
            a = NADE if i < PIN else OPEN
            if r[8]: a = np.rot90(a, -(i // 3) % 4)
            put(im, a, x - a.shape[1] // 2, y - a.shape[0] // 2 - (0 if r[8] else 1))
            if i >= PIN:      # burns faster and faster
                share = 1 - left / FUSE; period = max(4, int(26 * (1 - share) ** 1.1))
                if left % period < max(2, period // 3): dot(im, x, y - (4 if not r[8] else 0), (255, 70, 40)); dot(im, x, y - (5 if not r[8] else 1), (255, 210, 120))
        if i >= PIN:
            for vx, vy, px, start, hand in ((70, 120, ((0, 0), (1, 0), (0, 1), (1, 1)), PIN + 5, 6), (-50, 210, ((0, 0), (1, 0), (2, 0), (2, 1)), PIN, 1)):      # the pin out of his other hand, and the lever
                t = max(0, i - start) * .02; x0, y0 = spot(*rows[min(i, start)][hand:hand + 2])
                fx, fy = x0 + vx * t, min(spot(0, -234)[1] - 2, y0 - vy * t + 810 * t * t)
                if y0 - vy * t + 810 * t * t > fy + 2: land = (vy + math.sqrt(vy * vy + 3240 * max(0, spot(0, -234)[1] - 2 - y0))) / 1620; fx = x0 + vx * land
                for a, b in px: dot(im, int(fx) + a, int(fy) + b, (170, 180, 196) if a < 2 else (127, 136, 153))
        frames.append(Image.fromarray(im))
    films[name] = frames; big = [f.resize((W * 4, H * 4), 0).quantize(256, method=Image.Quantize.MAXCOVERAGE, dither=0) for f in frames]
    big[0].save(os.path.join(OUT, f'grenade_{name}.gif'), save_all=True, append_images=big[1:], duration=[20] * (len(big) - 1) + [900], loop=0)
at = [('throw', 2, 'Carrying it'), ('throw', 8, 'Grabs the pin'), ('throw', 14, 'Pin is out'), ('throw', 60, 'Holding, aiming'), ('throw', 109, 'Throws'), ('throw', 112, 'Lets go'), ('throw', 120, 'Follows through'), ('hold', 130, 'Held too long')]
Z = 5; w, h = 74, 74; o = Image.new('RGB', (4 * (w * Z + 10) + 10, 2 * (h * Z + 40) + 6), (24, 25, 31)); d = ImageDraw.Draw(o)
for k, (name, i, label) in enumerate(at): x, y = 10 + k % 4 * (w * Z + 10), 34 + k // 4 * (h * Z + 40); cx = spot(-90, 0)[0]; o.paste(films[name][i].crop((cx - 32, H - h, cx + 42, H)).resize((w * Z, h * Z), 0), (x, y)); d.text((x + 2, y - 28), label, font=F(20, True), fill=(255, 190, 110))
o.save(os.path.join(OUT, 'grenade_poses.png'))
o = Image.new('RGB', (4 * (W * 2 + 6), 8 * (H * 2 + 6)))
for k in range(32): n = 'throw' if k < 16 else 'hold'; i = (104 + k * 3) if k < 16 else (100 + (k - 16) * 5); o.paste(films[n][min(i, len(films[n]) - 1)].resize((W * 2, H * 2), 0), (k % 4 * (W * 2 + 6), k // 4 * (H * 2 + 6)))
o.save(IN + '/check.png')
