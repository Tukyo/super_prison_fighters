"""Shows everything in furniture.py: one picture per slot with every item and every variant, and whole cells drawn on a real screenshot.
python Tools/run.py Art/Cell/cell_gallery.py           writes cell_slots.png, cell_furnished.png and cell_gallery/
python Tools/run.py Art/Cell/cell_gallery.py table     prints the table for Cell_TODO.md"""
import os, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFont
from furniture import SLOTS

ROOM = np.array(Image.open('room_bare.png').convert('RGB').resize((160, 90), 0)).astype(float)
MAN = (88, 40, 108, 85)
# The room every slot has: widest and highest piece
SIZE = {1: (15, 17), 2: (42, 14), 3: (28, 22), 4: (18, 14), 5: (15, 21), 6: (15, 15), 7: (18, 6), 8: (14, 14), 9: (21, 16), 10: (15, 17), 11: (15, 21), 12: (15, 24), 13: (8, 10), 14: (24, 20), 15: (18, 18), 16: (46, 24), 17: (40, 11), 18: (12, 8), 19: (16, 9), 20: (32, 7), 21: (54, 6)}
WRITING = {'BACK': (5, 21, 26, 31), 'HOST': (50, 9, 81, 25), 'JOIN': (54, 31, 76, 43), 'CUSTOMIZE': (112, 49, 156, 60)}
ORDER = (4, 3, 1, 2, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 20, 16, 17, 18, 19, 21)   # back to front
FONT = ImageFont.truetype('C:/Windows/Fonts/segoeuib.ttf', 26); SMALL = ImageFont.truetype('C:/Windows/Fonts/segoeui.ttf', 19); BIG = ImageFont.truetype('C:/Windows/Fonts/segoeuib.ttf', 40)
BG, WALL, INK, DIM, MARK = (20, 22, 28), (34, 36, 42), (236, 232, 220), (160, 160, 168), (255, 150, 60)


def place(slot, p, corner):
    w, h = p.w, p.h
    return {1: (89 - w // 2, 7), 2: (6, 6), 3: (115, 7), 4: (120, 11), 5: (98, 9), 6: (151 - w // 2, 10), 7: (150 - w // 2, 43), 8: (150 - w // 2, 43 - h), 9: (39 - w // 2, 32 + (16 - h) // 2), 10: (13 - w // 2, 52 - h),
        11: (13 - w // 2, 84 - h), 12: (34 - w // 2, 84 - h), 13: (43, 59), 14: (65 - w // 2, 84 - h), 15: (65 - w // 2, 84 - corner - h), 16: (109, 84 - h), 17: (111, 69), 18: (112, 70 - h), 19: (137 - w // 2, 70 - h), 20: (114, 84 - h), 21: (108 - w // 2, 84)}[slot]


def find(slot, item, variant): return dict(dict(SLOTS[slot - 1][3])[item])[variant]


def put(a, p, x, y):
    h, w = p.a.shape[:2]; x0, y0, x1, y1 = max(x, 0), max(y, 0), min(x + w, 160), min(y + h, 90); q = p.a[y0 - y:y1 - y, x0 - x:x1 - x].astype(float)
    yy, xx = np.mgrid[y0:y1, x0:x1]; light = np.clip(1.12 - np.hypot((xx - 80) / 95, (yy + 6) / 120) * .62, .45, 1)[..., None]; m = q[..., 3] > 0; a[y0:y1, x0:x1][m] = (q[..., :3] * light)[m]


def furnish(picks):
    a = ROOM.copy()
    for slot, (x0, y0, x1, y1) in {11: (7, 62, 21, 84), 12: (27, 65, 42, 84), 13: (42, 58, 50, 69), 16: (108, 59, 155, 84)}.items(): a[y0:y1, x0:x1] = ROOM[y0:y1, 84:85] * .96   # what's there now makes room
    corner = find(14, *picks[14]).h if 14 in picks else 0
    for slot in ORDER:
        if slot in picks: p = find(slot, *picks[slot]); put(a, p, *place(slot, p, corner))
    m = ROOM[MAN[1]:MAN[3], MAN[0]:MAN[2]]; who = m.max(2) > 62; who[-4:] |= m[-4:].max(2) > 24; a[MAN[1]:MAN[3], MAN[0]:MAN[2]][who] = m[who]   # he stands in front
    a[84:90, 53:60] = ROOM[84:90, 53:60]
    return Image.fromarray(np.clip(a, 0, 255).astype(np.uint8))


def cell(*picks): return furnish({i + 1: tuple(t.split('/')) for i, t in enumerate(picks) if t})


CELLS = [
    ('First week', 'the cheap things', cell('Bulb/Yellow', 'Laundry/Worn', 'Plain frame/Steel', 'Moon/Full', 'Wanted/Bad', '', '', '', 'Tally marks/Worn', 'Cracked/Steel', 'Sink/White', 'Bucket/Steel', 'Newspaper/White', 'Crate/Wood', 'Radio/Steel', 'Plain/Steel', 'Plain/Green', 'Rolled jacket/Orange', '', 'Boots/Black', '')),
    ('Settled in', 'a bit of everything', cell('Lampshade/Orange', 'String lights/Mixed', 'Curtains/Red', 'City/Night', 'Summer girl/Blue', 'Dartboard/Green', 'Plank/Wood', 'Books/Red', 'Words/FREE ME', 'Mirror/Wood', 'Sink/White', 'Toilet/White', 'Roll/White', 'Table/Wood', 'TV/Wood', 'Plain/Wood', 'Patterns/Plaid', 'Pillow/Worn', 'Cat/Orange', 'Acoustic guitar/Wood', 'Patterned rug/Persian')),
    ('Biker', 'bikes, leather and a mad dog', cell('Caged lamp/Red', 'Chains/Steel', 'Plain frame/Black', 'Open road/Sunset', 'Biker girl/Orange', 'Bike wheel/Red', 'Metal/Steel', 'Model bike/Red', 'Sprayed skull/Red', 'Cracked/Red', 'Oil drum/Red', 'Toilet/Black', 'Sandpaper/Wood', 'Tool chest/Red', 'Tattoo machine/Red', 'Motorcycle/Orange', 'Hardcore/Skulls', 'Rolled jacket/Black', 'Mad dog/Brown', '', 'Tyre marks/Black')),
    ('Hell', 'flames and sick stuff', cell('Skull lamp/Orange', 'Bats/Red', 'Fire/Red', 'Volcano/Night', 'Burning skull/Red', 'Crossed knives/Red', 'Bone/Bone', 'Jar/Eye', 'Sprayed fire/Red', 'Coffin/Black', 'Skull/Bone', 'Electric chair/Wood', 'Barbed wire/Steel', 'Oil drum/Flames', 'Tank/Snake', 'Bones/Bone', 'Hardcore/Flames', 'Skull/Bone', 'Snake/Red', 'Something alive/Red', 'Ritual/Red')),
    ('Sweetheart', 'the softest man on the block', cell('Paper lantern/Pink', 'String lights/Pink', 'Curtains/Purple', 'Beach/Sunset', 'Muscle man/Pink', 'Photos/Purple', 'Glass/Pink', 'Piggy bank/Pink', 'Stabbed heart/Pink', 'Heart/Pink', 'Sink/Pink', 'Toilet/Pink', 'Roll/Pink', 'Table/Red', 'Lava lamp/Purple', 'Carved/White', 'Soft/Hearts', 'Heart/Red', 'Teddy/Pink', 'Suitcase/Red', 'Rug/Purple')),
    ('Runs the place', 'gold and showpieces', cell('Chandelier/Gold', 'Pennants/Gold', 'Curtains/Gold', 'Beach/Day', 'Painting/King', 'Antlers/Gold', 'Plank/Gold', 'Trophy/Gold', 'Crown/Gold', 'Round/Gold', 'Marble/Black', 'Throne/Gold', 'Money/Green', 'Fridge/Black', 'Tank/Piranhas in gold', 'Carved/Gold', 'Animal/Purple leopard', 'Heart/Gold', 'Mad dog/Gold', 'Bars of loot/Gold', 'Tiger skin/White tiger')),
]


def check():
    """Every piece fits its slot, and none of them covers the writing"""
    for n, name, _, items in SLOTS:
        for item, variants in items:
            for variant, p in variants:
                if p.w > SIZE[n][0] or p.h > SIZE[n][1]: print('TOO BIG', n, item, variant, p.w, p.h)
                for corner in ({q.h for _, v in SLOTS[13][3] for _, q in v} if n == 15 else {0}):
                    x, y = place(n, p, corner)
                    for t, (x0, y0, x1, y1) in WRITING.items():
                        part = p.a[max(y0 - y, 0):max(y1 - y, 0), max(x0 - x, 0):max(x1 - x, 0), 3]
                        if part.any(): print('COVERS', t, n, item, variant)


def slots():
    z = 10; s = Image.new('RGB', (160 * z + 40, 90 * z + 330), BG); d = ImageDraw.Draw(s); d.text((20, 12), 'The 21 slots', INK, BIG)
    picks = CELLS[1][2]; s.paste(picks.resize((160 * z, 90 * z), 0).point(lambda v: int(v * .72)), (20, 76))
    boxes = {1: (82, 7, 97, 24), 2: (6, 6, 49, 20), 3: (115, 7, 143, 29), 4: (120, 11, 138, 25), 5: (98, 9, 113, 30), 6: (144, 10, 159, 25), 7: (141, 43, 159, 49), 8: (143, 29, 157, 43), 9: (28, 32, 50, 48), 10: (6, 35, 20, 52), 11: (6, 63, 21, 84), 12: (27, 60, 42, 84), 13: (43, 58, 51, 69), 14: (53, 64, 77, 84), 15: (56, 46, 74, 64), 16: (108, 60, 155, 84), 17: (111, 69, 151, 79), 18: (112, 62, 123, 70), 19: (129, 61, 145, 70), 20: (114, 77, 146, 84), 21: (81, 84, 135, 90)}
    for n, b in boxes.items():
        a = (20 + b[0] * z, 76 + b[1] * z, 20 + b[2] * z, 76 + b[3] * z); d.rectangle(a, outline=MARK, width=3); w = d.textlength(str(n), FONT) + 14; d.rectangle((a[0], a[1], a[0] + w, a[1] + 32), fill=MARK); d.text((a[0] + 7, a[1] - 2), str(n), (20, 14, 8), FONT)
    for i, (n, name, needs, _) in enumerate(SLOTS):
        x, y = 30 + i // 6 * 405, 76 + 90 * z + 18 + i % 6 * 38; d.text((x, y), str(n), MARK, FONT); d.text((x + 44, y), name, INK, FONT); d.text((x + 52 + d.textlength(name, FONT), y + 5), needs, DIM, SMALL)
    s.save('cell_slots.png')


def furnished():
    z = 6; w, h = 160 * z + 24, 90 * z + 74; s = Image.new('RGB', (w * 2 + 24, h * 3 + 10), BG); d = ImageDraw.Draw(s)
    for i, (t, c, im) in enumerate(CELLS):
        x, y = 24 + i % 2 * w, 10 + i // 2 * h; d.text((x, y - 4), t, INK, BIG); d.text((x + 16 + d.textlength(t, BIG), y + 16), c, DIM, SMALL); s.paste(im.resize((160 * z, 90 * z), 0), (x, y + 54))
    s.save('cell_furnished.png')


def draw_item(d, s, n, k, item, variants, x0, y, width, z):
    """Draws one item with its variants, or only measures it without a picture. Gives back where the next one starts"""
    if s: d.text((x0, y), f'{n}.{k + 1}', MARK, FONT); d.text((x0 + 84, y), item, INK, FONT)
    y += 42; x = x0; h = max(p.h for _, p in variants) * z + 16
    for label, p in variants:
        w = max(p.w * z + 16, int(d.textlength(label, SMALL)) + 8)
        if x > x0 and x + w > x0 + width: x = x0; y += h + 38
        if s:
            at = (x + (w - p.w * z) // 2, y + 8 + (0 if n < 3 else h - 16 - p.h * z)); d.rectangle((x, y, x + w - 1, y + h - 1), fill=WALL)   # ceiling and pipe hang, the rest stands
            if n == 3: s.paste(Image.fromarray(find(4, 'Moon', 'Full').a).convert('RGB').resize((18 * z, 14 * z), 0), (at[0] + 5 * z, at[1] + 4 * z))
            im = Image.fromarray(p.a).resize((p.w * z, p.h * z), 0); s.paste(im, at, im); d.text((x + (w - d.textlength(label, SMALL)) / 2, y + h + 3), label, DIM, SMALL)
        x += w + 14
    return y + h + 46


def gallery():
    os.makedirs('cell_gallery', exist_ok=True); W = 1700; measure = ImageDraw.Draw(Image.new('RGB', (1, 1)))
    for n, name, needs, items in SLOTS:
        wide = n in (2, 16, 17, 21); z = 5 if wide else 7; width = W - 48 if wide else W // 2 - 44
        heights = [draw_item(measure, None, n, k, *i, 0, 0, width, z) for k, i in enumerate(items)]
        split = len(items) if wide else min(range(1, len(items) + 1), key=lambda c: max(sum(heights[:c]), sum(heights[c:])))
        s = Image.new('RGB', (W, 94 + max(sum(heights[:split]), sum(heights[split:]))), BG); d = ImageDraw.Draw(s); t = f'{n}. {name}'; d.text((24, 12), t, INK, BIG)
        d.text((44 + d.textlength(t, BIG), 30), f'{len(items)} items, {sum(len(v) for _, v in items)} variants' + (', ' + needs if needs else ''), DIM, SMALL)
        for k, i in enumerate(items): draw_item(d, s, n, k, *i, 24 if k < split else W // 2 + 20, 84 + sum(heights[0 if k < split else split:k]), width, z)
        s.save(f"cell_gallery/cell_{n:02}_{name.replace(' ', '_')}.png")


if 'table' in sys.argv:
    for n, name, needs, items in SLOTS:
        print(f"\n### {n}. {name}{' (' + needs + ')' if needs else ''}\n\n| Yes | No | Nr. | Item | Variants | Notes |\n| --- | --- | --- | --- | --- | --- |")
        for k, (item, variants) in enumerate(items): print(f"| [ ] | [ ] | {n}.{k + 1} | {item} | {', '.join(v for v, _ in variants)} |  |")
else:
    check(); slots(); furnished(); gallery(); print(len(SLOTS), 'slots,', sum(len(s[3]) for s in SLOTS), 'items,', sum(len(v) for s in SLOTS for _, v in s[3]), 'variants')
