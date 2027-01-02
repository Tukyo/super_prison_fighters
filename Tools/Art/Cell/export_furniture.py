"""Everything in furniture.py as text, for cell_furniture_assets.cs: places, prices and pixels.
python Tools/run.py Art/Cell/export_furniture.py     writes cell_furniture.txt"""
import numpy as np
import furniture as F

SLOTS = F.SLOTS
IDS = 'Ceiling Pipe Window_Frame Window_View Big_Wall Small_Wall Shelf On_The_Shelf Writing Mirror Sink Toilet Paper Corner On_The_Corner Bed_Frame Blanket Pillow On_The_Bed Under_The_Bed Floor'.split()
COLORS = set(F.L) | set(F.NAMES.values())

# What each item costs. Zero is what everyone starts with
PRICES = {1: [1, 2, 5, 20, 100, 10, 5, 5, 20], 2: [1, 5, 5, 5, 2, 2, 5, 10], 3: [5, 10, 5, 5, 20, 20], 4: [0, 5, 10, 10, 10, 5, 20, 20, 1], 5: [5, 10, 5, 5, 5, 5, 5, 5, 5, 10, 2, 20], 6: [2, 5, 10, 5, 5, 2, 10, 5, 2, 5],
    7: [2, 2, 2, 5, 5, 10], 8: [2, 5, 2, 10, 2, 2, 10, 10, 5, 5], 9: [1, 5, 2, 5, 5, 10, 2], 10: [5, 1, 5, 5, 10, 10], 11: [0, 1, 20, 5, 20], 12: [0, 1, 100, 20, 20], 13: [0, 1, 20, 2, 5], 14: [2, 5, 20, 20, 20, 5, 10, 20],
    15: [5, 10, 10, 5, 20, 20, 10, 10, 5, 5], 16: [0, 10, 20, 20, 20, 20, 20], 17: [0, 5, 5, 5, 5], 18: [0, 5, 1, 10, 1, 5], 19: [10, 20, 5, 10, 2, 2, 2, 10], 20: [1, 5, 10, 20, 100, 20, 100, 5, 10], 21: [5, 5, 5, 5, 20, 20, 10, 2, 1, 1, 1]}
OLD = {11: 'Room_Sink', 12: 'Room_Toilet', 13: 'Room_Paper'}   # Drawn long before, and already in the game

# Place in your cell and in the lobby, in pixels from the left end of the floor, and which point of the drawing goes there.
# Then how close to you it is, and how much light it gets from lamps and from everything else
PLACES = {1: ((89, 77), (68, 90), (.5, 1), -57), 2: ((6, 78), (2, 84), (0, 1), -57), 3: ((115, 77), (77, 87), (0, 1), -57), 4: ((120, 73), (82, 83), (0, 1), -58), 5: ((98, 75), (46, 82), (0, 1), -57), 6: ((151, 74), (68, 70), (.5, 1), -57),
    7: ((150, 41), (54, 47), (.5, 1), -57), 8: ((150, 41), (54, 47), (.5, 0), -57), 9: ((39, 44), (32, 48), (.5, .5), -57), 10: ((13, 32), (10, 35), (.5, 0), -57), 11: ((13, 0), (9, 0), (.5, 0), -56), 12: ((34, 0), (24, 0), (.5, 0), -56),
    13: ((43, 25), (31, 36), (0, 1), -55), 14: ((65, 0), (45, 0), (.5, 0), -56), 15: ((65, 0), (45, 0), (.5, 0), -56), 16: ((109, 0), (59, 0), (0, 0), -56), 17: ((111, 4), (61, 4), (0, 0), -55), 18: ((112, 14), (62, 14), (0, 0), -54),
    19: ((137, 14), (87, 14), (.5, 0), -54), 20: ((114, 0), (64, 0), (0, 0), -57), 21: ((108, 0), (50, 6), (.5, 1), -58)}
LIGHT = {n: (.7, .85) if n in (2, 3, 5, 6, 7, 9, 10) else (.9, 1.1) if n in (1, 4) else (.8, .9) for n in range(1, 22)}
PART_OF = {4: 3, 8: 7, 15: 14, 17: 16, 18: 16, 19: 16, 20: 16}
NEEDS = (4, 8, 15)
PHOTO = {1: (.5, 0), 2: (0, 1), 5: (.5, .7), 12: (.5, 1), 16: (0, .5), 17: (.8, .5), 20: (0, 0), 21: (1, .5)}

GOLD = 192   # Alpha of the colors that shine, ArenaPieceData.Gold
out = []


def price_of(label, number, first):
    if number == 0: return first
    if 'gold' in label.lower(): return 100
    return 2 if label in COLORS else 5


def piece(name, p, order, light, is_gold):
    m = p.a[..., 3] > 0; colors, index = np.unique(p.a[m][:, :3], axis=0, return_inverse=True); assert len(colors) < 250, name
    pixels = np.zeros(m.shape, np.uint8); pixels[m] = index.reshape(-1) + 1
    return '|'.join(map(str, (name, p.w, p.h, order, *light, ''.join('%02x%02x%02x%02x' % (*c, GOLD if is_gold and tuple(c) in F.L['Gold'] else 255) for c in colors), pixels[::-1].tobytes().hex())))


for n, name, _, items in SLOTS:
    room, block, pivot, order = PLACES[n]; assert len(PRICES[n]) == len(items), name
    out.append('|'.join(map(str, ('SLOT', IDS[n - 1], name.upper(), int(PRICES[n][0] == 0), IDS[PART_OF.get(n, n) - 1], int(n in NEEDS), int(n == 15), *room, *block, *pivot, *PHOTO.get(n, (.5, .5))))))
    for (item, variants), first in zip(items, PRICES[n]):
        out.append(f'ITEM|{item.upper()}'); start = 0
        if n in OLD and first == 0: out.append(f'OLD|RUSTY|0|{OLD[n]}' if n != 13 else f'OLD|PLAIN|0|{OLD[n]}'); start = 1
        for i, (label, p) in enumerate(variants): out.append(f'LOOK|{label.upper()}|{price_of(label, i + start, first)}|' + piece(label, p, order, LIGHT[n], 'gold' in label.lower()))
open('cell_furniture.txt', 'w').write('\n'.join(out))
looks = [l.split('|') for l in out if l[:4] in ('LOOK', 'OLD|')]; total = sum(int(l[2]) for l in looks)
shiny = [l for l in looks if 'GOLD' in l[1]]; assert all('c0' in [l[9][i + 6:i + 8] for i in range(0, len(l[9]), 8)] for l in shiny); print(len(shiny), 'of them in gold')
print(len(looks), 'looks, everything together costs', total)
