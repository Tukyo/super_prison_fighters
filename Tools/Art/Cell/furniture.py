"""The proposal for furnishing the cell: slots, example cells and variants, drawn on a real screenshot (room_bare.png, 12 times as big).
python Tools/run.py Art/Cell/furniture.py   writes cell_slots.png, cell_furnished.png and cell_variants.png"""
import numpy as np
from PIL import Image, ImageDraw, ImageFont
from prison import Piece as Base, R, IRON, STEEL, RUST, CLOTH, WHITE, WARM, text


class Piece(Base):
    def px(s, x, y, c):
        Base.px(s, x, y, c); return s


ROOM = np.array(Image.open('room_bare.png').convert('RGB').resize((160, 90), 0)).astype(float)
# Shades from dark to light, then an accent
LOOKS = {
    'Wood': (*R('4a2a18', '7a4526', 'a8683a'), (212, 198, 166)), 'Steel': (*R('2c323e', '4c5564', '7c8494'), (180, 188, 200)), 'Worn': (*R('3a3a34', '6a6656', '948c74'), (196, 188, 162)),
    'Orange': (*R('7a2e0c', 'c8541a', 'f08a3a'), (250, 214, 150)), 'Green': (*R('24382c', '45603f', '6f8f5c'), (190, 206, 150)), 'Blue': (*R('1e2f4e', '34588a', '5c8ec4'), (190, 214, 236)),
    'Red': (*R('5a1420', '9c2632', 'd0484a'), (240, 200, 170)), 'Pink': (*R('7a2450', 'c44a86', 'f08cb8'), (255, 220, 236)), 'Purple': (*R('3a1e5c', '6a3a9c', '9c6ad0'), (224, 200, 250)),
    'Gold': (*R('7a4e10', 'd09a26', 'ffe07a'), (255, 250, 214)), 'Black': (*R('101216', '23262e', '3e434e'), (150, 156, 168)),
}


def leopard(p, x, y, w, h, c):
    for j in range(h):
        for i in range(w):
            if (i * 3 + j * 5) % 11 in (0, 1) and (i + j * 2) % 3: p.px(x + i, y + j, c)


def checks(p, x, y, w, h, c):
    for j in range(h):
        for i in range(w):
            if (i // 2 + j // 2) % 2: p.px(x + i, y + j, c)


# ------- ceiling
def bulb(l): p = Piece(9, 15); p.rect(4, 0, 1, 7, IRON[3]).rect(3, 7, 3, 2, l[1]).rect(2, 9, 5, 4, WARM[3]).rect(3, 9, 3, 3, WARM[4]).rect(3, 13, 3, 1, WARM[2]); return p
def shade(l): p = Piece(15, 15); p.rect(7, 0, 1, 7, IRON[3]).rect(5, 7, 5, 1, l[2]).rect(3, 8, 9, 2, l[1]).rect(1, 10, 13, 2, l[1]).rect(1, 12, 13, 1, l[0]).rect(5, 13, 5, 1, WARM[4]); return p
def disco(l): p = Piece(11, 17); p.rect(5, 0, 1, 7, IRON[3]).rect(3, 7, 5, 9, l[1]).rect(1, 9, 9, 5, l[1]); [p.px(x, y, l[2 if (x + y) % 2 else 3]) for y in range(7, 16) for x in range(1, 10) if (x + y * 2) % 3 == 0 and p.a[y, x, 3]]; return p
def chandelier(l): p = Piece(21, 17); p.rect(10, 0, 1, 8, l[1]).rect(2, 10, 17, 1, l[1]).rect(4, 11, 13, 1, l[0]); [p.rect(x, 7, 1, 3, WHITE[4]).rect(x, 5, 1, 2, WARM[3]).px(x, 12, l[3]) for x in (2, 6, 14, 18)]; p.rect(9, 11, 3, 3, l[2]).px(10, 15, l[3]); return p
# ------- pipe
def socks(l): p = Piece(42, 13); p.line(0, 0, 20, 3, IRON[4]).line(20, 3, 41, 0, IRON[4]); [p.rect(x, y, 3, 6, c).rect(x, y + 5, 5, 2, c).rect(x, y, 3, 1, l[3]) for x, y, c in ((4, 1, l[1]), (11, 2, l[2]), (27, 2, l[1]))]; p.rect(18, 3, 6, 5, l[2]).rect(19, 8, 2, 2, l[2]).rect(22, 8, 2, 2, l[2]); return p
def lights(l):
    p = Piece(42, 9); cs = [(220, 60, 60), (80, 190, 90), (70, 130, 230), (240, 200, 70)]
    for x in range(42): p.px(x, int(4 * abs(np.sin(x * .15))), IRON[3])
    [p.rect(x, int(4 * abs(np.sin(x * .15))) + 1, 2, 2, cs[i % 4] if l is LOOKS['Red'] else l[2 + i % 2]) for i, x in enumerate(range(3, 41, 5))]; return p
# ------- window
def frame(l): p = Piece(22, 18); p.rect(0, 0, 22, 18, l[1]).rect(0, 0, 22, 1, l[2]).rect(0, 17, 22, 1, l[0]).rect(2, 2, 18, 14, (22, 32, 58)); return p
def curtains(l): p = Piece(28, 22); p.rect(0, 0, 28, 1, l[3]).rect(3, 2, 22, 18, STEEL[1]).rect(5, 4, 18, 14, (22, 32, 58)); [p.rect(x, 1, 1, 19 + x % 3, l[1 + (i % 2)]) for i, x in enumerate((*range(1, 8), *range(20, 27)))]; return p
def view(kind, w=18, h=14):
    p = Piece(w, h); p.rect(0, 0, w, h, (22, 32, 58)).rect(0, 8, w, 6, (34, 46, 78))
    if kind == 'Moon': p.rect(11, 2, 4, 4, WHITE[4]).px(3, 4, WHITE[3]).px(7, 2, WHITE[3])
    if kind == 'City': [p.rect(x, 14 - hh, 3, hh, (14, 18, 32)) for x, hh in ((0, 7), (4, 10), (8, 6), (12, 9), (15, 5))]; [p.px(x, y, WARM[3]) for x, y in ((1, 9), (5, 6), (5, 9), (9, 10), (13, 7), (13, 10), (16, 11))]
    if kind == 'Beach': p.rect(0, 0, w, 7, (244, 150, 84)).rect(0, 7, w, 4, (60, 130, 170)).rect(0, 11, w, 3, (226, 196, 130)).rect(8, 3, 4, 4, (255, 226, 140)).rect(3, 3, 1, 9, (70, 44, 26)).rect(1, 2, 5, 1, (50, 110, 60)).rect(0, 3, 2, 1, (50, 110, 60))
    if kind == 'Boards': p.rect(0, 0, w, h, (14, 16, 22)); [p.rect(0, y, w, 3, RUST[2]).rect(0, y, w, 1, RUST[3]).px(1, y + 1, IRON[1]).px(w - 2, y + 1, IRON[1]) for y in (1, 6, 10)]
    if kind != 'Boards': [p.rect(x, 0, 1, h, IRON[1]) for x in (4, 9, 14)]
    return p
# ------- walls
def poster(kind, l):
    p = Piece(15, 21); p.rect(0, 0, 15, 21, CLOTH[4]).rect(1, 1, 13, 19, l[1])
    if kind == 'Skull': p.rect(4, 5, 7, 6, CLOTH[4]).rect(5, 7, 2, 2, l[0]).rect(8, 7, 2, 2, l[0]).rect(5, 11, 5, 2, CLOTH[4])
    if kind == 'Pinup': p.rect(5, 3, 5, 4, l[0]).rect(6, 4, 3, 3, (232, 184, 140)).rect(5, 7, 5, 5, l[3]).rect(4, 12, 7, 3, l[3]).rect(5, 15, 2, 4, (232, 184, 140)).rect(8, 15, 2, 4, (232, 184, 140))
    if kind == 'Wanted': p.rect(1, 1, 13, 19, CLOTH[3]); text(p, 2, 3, 'DEAD', l[0]) if False else p.rect(3, 3, 9, 2, l[0]); p.rect(4, 7, 7, 7, CLOTH[1]).rect(6, 8, 3, 3, (232, 184, 140)).rect(5, 11, 5, 3, (216, 96, 30)).rect(3, 16, 9, 1, l[0])
    return p
def flag(l): p = Piece(19, 13); p.rect(0, 0, 19, 13, l[1]).rect(0, 4, 19, 4, l[3]).rect(0, 12, 19, 1, l[0]).px(0, 0, IRON[4]).px(18, 0, IRON[4]); return p
def photos(l): p = Piece(15, 15); [p.rect(x, y, 6, 7, l[3]).rect(x + 1, y + 1, 4, 4, c).rect(x + 2, y + 2, 2, 2, (232, 184, 140)) for x, y, c in ((0, 0, l[1]), (8, 2, l[0]), (3, 8, l[2]))]; return p
def clock(l): p = Piece(11, 11); p.rect(2, 0, 7, 11, l[1]).rect(0, 2, 11, 7, l[1]).rect(2, 2, 7, 7, WHITE[4]).rect(5, 3, 1, 3, IRON[0]).rect(5, 5, 3, 1, IRON[0]); return p
def antlers(l): p = Piece(15, 14); p.rect(5, 6, 5, 7, l[1]).rect(6, 11, 3, 2, l[2]).px(6, 8, IRON[0]).px(8, 8, IRON[0]); [p.line(5 + 4 * k, 6, 1 + 12 * k, 2, l[3]).line(3 + 8 * k, 4, 4 + 6 * k, 0, l[3]).px(13 * k + (1 - k), 0, l[3]) for k in (0, 1)]; return p
def tally(l): p = Piece(21, 9); [p.line(x + g * 11, 0, x + g * 11, 8, l[2]) for g in (0, 1) for x in (0, 2, 4, 6)]; [p.line(g * 11 - 1, 7, g * 11 + 8, 2, l[2]) for g in (0, 1)]; return p
def spray(l): p = Piece(19, 15); p.rect(4, 0, 11, 8, l[2]).rect(6, 8, 7, 4, l[2]).rect(6, 3, 3, 3, (28, 30, 36)).rect(10, 3, 3, 3, (28, 30, 36)).rect(9, 9, 1, 3, (28, 30, 36)).line(0, 9, 18, 14, l[1]).line(18, 9, 0, 14, l[1]); [p.drip(x, 12, 3, l[1]) for x in (7, 12)]; return p
# ------- shelf
def shelf(l): p = Piece(18, 5); p.rect(0, 0, 18, 2, l[1]).rect(0, 0, 18, 1, l[2]).rect(2, 2, 1, 2, l[0]).rect(15, 2, 1, 2, l[0]); return p
def books(l): p = Piece(14, 7); [p.rect(x, 7 - h, w, h, c).rect(x, 7 - h + 1, w, 1, l[3]) for x, w, h, c in ((0, 2, 6, l[1]), (2, 3, 7, l[2]), (5, 2, 5, l[0]), (7, 2, 6, l[2]))]; p.line(10, 6, 12, 1, l[1], 2); return p
def trophy(l): p = Piece(14, 9); p.rect(4, 0, 6, 4, l[1]).rect(4, 0, 6, 1, l[3]).rect(2, 1, 1, 2, l[1]).rect(11, 1, 1, 2, l[1]).rect(5, 4, 4, 1, l[1]).rect(6, 5, 2, 2, l[0]).rect(4, 7, 6, 2, IRON[2]); return p
def skull(l): p = Piece(14, 8); p.rect(3, 0, 7, 5, l[3]).rect(4, 5, 5, 2, l[3]).rect(4, 2, 2, 2, IRON[0]).rect(7, 2, 2, 2, IRON[0]).px(5, 6, l[1]).px(7, 6, l[1]); return p
def cactus(l): p = Piece(14, 10); p.rect(4, 7, 6, 3, l[1]).rect(4, 7, 6, 1, l[2]).rect(6, 0, 2, 7, (78, 142, 70)).rect(3, 2, 1, 3, (78, 142, 70)).rect(4, 4, 2, 1, (78, 142, 70)).rect(9, 1, 1, 3, (78, 142, 70)).rect(8, 3, 2, 1, (78, 142, 70)).px(6, 0, (240, 120, 170)); return p
# ------- washing
def mirror(l): p = Piece(13, 16); p.rect(0, 0, 13, 16, l[1]).rect(0, 0, 13, 1, l[2]).rect(1, 1, 11, 14, (74, 92, 110)).line(3, 10, 9, 3, (140, 160, 178)).line(5, 12, 11, 5, (108, 128, 146)); return p
def crackedmirror(l): p = mirror(l); p.line(8, 14, 11, 8, IRON[0]).line(8, 10, 5, 2, IRON[0]).line(8, 10, 2, 13, IRON[0]); return p
def cabinet(l): p = Piece(15, 15); p.rect(0, 0, 15, 15, l[1]).rect(0, 0, 15, 1, l[2]).rect(1, 1, 6, 13, l[2]).rect(8, 1, 6, 13, l[2]).rect(3, 6, 2, 1, (200, 50, 50)).rect(6, 7, 1, 2, l[0]).rect(8, 7, 1, 2, l[0]); return p
def sink(l): p = Piece(13, 21); p.rect(0, 5, 13, 2, l[2]).rect(1, 7, 11, 4, l[1]).rect(5, 11, 2, 10, l[0]).rect(5, 0, 2, 5, l[1]).rect(7, 0, 3, 1, l[2]); return p
def toilet(l): p = Piece(13, 18); p.rect(8, 0, 5, 10, l[1]).rect(8, 0, 5, 1, l[2]).rect(0, 8, 10, 3, l[2]).rect(1, 11, 8, 3, l[1]).rect(3, 14, 5, 4, l[0]); return p
def bucket(l): p = Piece(13, 18); p.rect(2, 8, 9, 10, l[1]).rect(2, 8, 9, 1, l[2]).rect(2, 12, 9, 1, l[0]).line(2, 8, 6, 3, IRON[4]).line(6, 3, 10, 8, IRON[4]); return p
def paper(l): p = Piece(7, 9); p.rect(0, 0, 7, 1, IRON[3]).rect(1, 1, 4, 4, l[3]).rect(1, 5, 2, 4, l[2]); return p
def newspaper(l): p = Piece(7, 9); p.rect(0, 0, 7, 1, IRON[3]).rect(1, 1, 5, 7, WHITE[3]); [p.rect(2, y, 3, 1, IRON[3]) for y in (2, 4, 6)]; return p
# ------- corner
def crate(l): p = Piece(24, 13); p.rect(0, 0, 24, 13, l[1]).rect(0, 0, 24, 1, l[2]).rect(0, 6, 24, 1, l[0]).rect(1, 0, 1, 13, l[0]).rect(22, 0, 1, 13, l[0]); return p
def table(l): p = Piece(24, 13); p.rect(0, 0, 24, 2, l[1]).rect(0, 0, 24, 1, l[2]).rect(2, 2, 2, 11, l[0]).rect(20, 2, 2, 11, l[0]); return p
def fridge(l): p = Piece(20, 20); p.rect(0, 0, 20, 20, l[1]).rect(0, 0, 20, 1, l[2]).rect(0, 7, 20, 1, l[0]).rect(3, 3, 1, 3, l[3]).rect(3, 9, 1, 5, l[3]).rect(0, 0, 1, 20, l[2]).rect(12, 10, 4, 3, (220, 190, 80)); return p
def radio(l): p = Piece(16, 12); p.line(12, 0, 9, 4, IRON[4]).rect(0, 4, 16, 8, l[1]).rect(0, 4, 16, 1, l[2]).rect(2, 6, 5, 5, l[0]).rect(3, 7, 3, 3, IRON[3]).rect(9, 6, 5, 2, WARM[3]).px(9, 10, l[3]).px(12, 10, l[3]); return p
def tv(l): p = Piece(17, 15); p.line(8, 4, 4, 0, IRON[4]).line(8, 4, 12, 0, IRON[4]).rect(0, 4, 17, 11, l[1]).rect(0, 4, 17, 1, l[2]).rect(2, 6, 10, 7, (70, 110, 150)).rect(4, 8, 3, 5, (30, 44, 66)).rect(8, 9, 3, 4, (30, 44, 66)).px(14, 7, l[3]).px(14, 9, l[3]); return p
def chess(l): p = Piece(14, 7); p.rect(0, 5, 14, 2, l[1]); [p.rect(x, 5, 1, 1, l[3]) for x in range(0, 14, 2)]; [p.rect(x, 5 - h, 1, h, c) for x, h, c in ((2, 3, l[3]), (4, 4, l[3]), (8, 3, IRON[0]), (10, 4, IRON[0]), (12, 2, IRON[0]))]; return p
def aquarium(l): p = Piece(18, 12); p.rect(0, 0, 18, 12, l[1]).rect(1, 1, 16, 10, (40, 96, 130)).rect(1, 1, 16, 1, (110, 170, 200)).rect(1, 9, 16, 2, (190, 160, 100)).rect(5, 4, 3, 2, (240, 130, 50)).px(4, 4, (240, 130, 50)).rect(11, 6, 3, 2, (250, 210, 80)).px(14, 7, (250, 210, 80)).rect(8, 6, 1, 3, (70, 150, 80)); return p
# ------- bed. It stands at 109, 60
def bedframe(l): p = Piece(44, 24); p.rect(0, 0, 2, 24, l[1]).rect(0, 0, 1, 24, l[2]).rect(42, 6, 2, 18, l[1]).rect(2, 14, 40, 2, l[1]).rect(2, 14, 40, 1, l[2]); return p
def racecar(l): p = Piece(46, 20); p.rect(0, 9, 46, 7, l[1]).rect(0, 9, 46, 1, l[2]).rect(38, 6, 8, 3, l[1]).rect(0, 2, 2, 7, l[0]).rect(0, 2, 7, 1, l[2]).rect(4, 12, 34, 1, l[3]).rect(44, 11, 2, 2, WARM[3]); [p.rect(x, 13, 7, 7, IRON[0]).rect(x + 2, 15, 3, 3, IRON[4]) for x in (5, 33)]; return p
def mattress(l, pattern=None):
    p = Piece(40, 11); p.rect(0, 0, 40, 5, l[1]).rect(0, 0, 40, 1, l[2]).rect(16, 0, 24, 8, l[1]).rect(16, 0, 24, 1, l[2])
    if pattern: pattern(p, 16, 1, 24, 7, l[0])
    [p.rect(x, 8, 1, 1 + x % 3, l[0]) for x in range(16, 40, 2)]; return p
def pillow(l): p = Piece(10, 5); p.rect(0, 1, 10, 4, l[2]).rect(1, 0, 8, 1, l[3]).rect(0, 4, 10, 1, l[1]); return p
def heart(l): p = Piece(10, 7); p.rect(1, 0, 3, 2, l[2]).rect(6, 0, 3, 2, l[2]).rect(0, 1, 10, 3, l[2]).rect(2, 4, 6, 1, l[1]).rect(3, 5, 4, 1, l[1]).rect(4, 6, 2, 1, l[1]).px(2, 1, l[3]); return p
def cat(l): p = Piece(15, 9); p.rect(3, 4, 10, 5, l[1]).rect(3, 4, 10, 1, l[2]).rect(0, 2, 5, 5, l[1]).px(0, 1, l[1]).px(4, 1, l[1]).px(1, 4, WARM[3]).px(3, 4, WARM[3]).line(13, 7, 14, 2, l[1]); [p.rect(x, 5, 1, 3, l[0]) for x in (7, 10)]; return p
def teddy(l): p = Piece(11, 12); p.rect(2, 0, 2, 2, l[1]).rect(7, 0, 2, 2, l[1]).rect(2, 1, 7, 5, l[2]).px(4, 3, IRON[0]).px(7, 3, IRON[0]).rect(5, 4, 2, 1, l[0]).rect(2, 6, 7, 5, l[1]).rect(0, 6, 2, 3, l[2]).rect(9, 6, 2, 3, l[2]).rect(1, 10, 3, 2, l[2]).rect(7, 10, 3, 2, l[2]); return p
def guitar(l): p = Piece(30, 8); p.rect(0, 1, 9, 7, l[1]).rect(1, 0, 7, 1, l[2]).rect(8, 2, 4, 5, l[1]).rect(3, 3, 3, 3, IRON[0]).rect(9, 4, 18, 1, l[0]).rect(26, 3, 4, 3, l[2]); return p
def boots(l): p = Piece(20, 6); [p.rect(x, 0, 3, 4, l[1]).rect(x, 3, 6, 3, l[1]).rect(x, 5, 6, 1, l[0]).px(x + 3, 3, l[3]) for x in (0, 8)]; return p
def suitcase(l): p = Piece(20, 7); p.rect(0, 1, 20, 6, l[1]).rect(0, 1, 20, 1, l[2]).rect(8, 0, 4, 1, l[0]).rect(4, 1, 1, 6, l[0]).rect(15, 1, 1, 6, l[0]).rect(9, 3, 2, 2, l[3]); return p
def tunnel(l): p = Piece(20, 7); p.rect(1, 2, 18, 5, (6, 7, 10)).rect(3, 1, 14, 1, (6, 7, 10)).rect(0, 5, 4, 2, l[1]).rect(16, 4, 4, 3, l[1]).rect(5, 5, 1, 2, l[3]).rect(4, 4, 3, 1, l[2]); return p
# ------- floor and bars
def rug(l, pattern=None):
    p = Piece(52, 5); p.rect(2, 0, 48, 1, l[2]).rect(1, 1, 50, 3, l[1]).rect(0, 4, 52, 1, l[0])
    if pattern: pattern(p, 2, 1, 48, 3, l[0])
    else: p.rect(4, 2, 44, 1, l[3])
    [p.px(x, y, l[3]) for x in (0, 51) for y in (1, 3)]; return p
def bear(l): p = Piece(52, 5); p.rect(8, 0, 34, 4, l[1]).rect(8, 0, 34, 1, l[2]).rect(2, 2, 8, 3, l[1]).rect(40, 2, 8, 3, l[1]).rect(42, 0, 8, 4, l[2]).px(45, 1, IRON[0]).px(48, 1, IRON[0]); return p
def sheet(l): p = Piece(20, 18); p.rect(0, 0, 20, 16, l[3]).rect(0, 0, 20, 2, l[2]).rect(6, 5, 8, 6, l[1]).rect(8, 7, 1, 2, l[3]).rect(11, 7, 1, 2, l[3]).rect(8, 11, 4, 2, l[1]); [p.rect(x, 16, 2, 1 + x % 2, l[3]) for x in range(0, 20, 3)]; return p

L = LOOKS
# number, name, box on the screen (None for outside), what it needs
SLOTS = [(1, 'Ceiling', (82, 7, 97, 24)), (2, 'Pipe', (6, 6, 49, 20)), (3, 'Window frame', (115, 7, 143, 29)), (4, 'Window view', (120, 11, 138, 25)), (5, 'Big wall', (98, 9, 113, 30)), (6, 'Small wall', (144, 10, 159, 25)),
    (7, 'Shelf', (141, 43, 159, 48)), (8, 'On the shelf', (143, 33, 157, 43)), (9, 'Writing', (28, 32, 50, 48)), (10, 'Mirror', (6, 36, 20, 52)), (11, 'Sink', (7, 62, 20, 84)), (12, 'Toilet', (28, 66, 41, 84)), (13, 'Paper', (43, 58, 50, 68)),
    (14, 'Corner', (53, 64, 77, 84)), (15, 'On the corner', (56, 50, 75, 64)), (16, 'Bed frame', (108, 60, 154, 84)), (17, 'Blanket', (126, 68, 151, 79)), (18, 'Pillow', (111, 63, 122, 69)), (19, 'On the bed', (126, 59, 141, 68)), (20, 'Under the bed', (114, 76, 137, 84)), (21, 'Floor', (82, 84, 134, 90))]


def light(x, y, w, h):
    yy, xx = np.mgrid[y:y + h, x:x + w]; d = np.hypot((xx - 80) / 95, (yy + 6) / 120); return np.clip(1.12 - d * .62, .45, 1)[..., None]


def put(a, p, x, y, tint=1.):
    h, w = p.a.shape[:2]; x0, y0, x1, y1 = max(x, 0), max(y, 0), min(x + w, 160), min(y + h, 90); q = p.a[y0 - y:y1 - y, x0 - x:x1 - x].astype(float); m = q[..., 3] > 0; new = q[..., :3] * light(x0, y0, x1 - x0, y1 - y0) * tint; a[y0:y1, x0:x1][m] = new[m]


MAN = (88, 40, 108, 85)


def clean(a, x0, y0, x1, y1):   # the wall behind something that's replaced
    a[y0:y1, x0:x1] = ROOM[y0:y1, 84:85] * .96


def furnish(items):
    a = ROOM.copy(); hands = {}
    for slot in items: hands[slot[0]] = slot
    if 'sink' in hands: clean(a, 7, 62, 21, 84)
    if 'toilet' in hands: clean(a, 27, 65, 42, 84)
    if 'paper' in hands: clean(a, 42, 58, 50, 69)
    if 'bed' in hands: clean(a, 108, 59, 155, 84)
    for name, piece, x, y in items: put(a, piece, x, y)
    m = ROOM[MAN[1]:MAN[3], MAN[0]:MAN[2]]; who = m.max(2) > 62; who[-4:] |= m[-4:].max(2) > 24; a[MAN[1]:MAN[3], MAN[0]:MAN[2]][who] = m[who]   # he stands in front
    a[84:90, 53:60] = ROOM[84:90, 53:60]
    return Image.fromarray(np.clip(a, 0, 255).astype(np.uint8))


BED = lambda f, m, p: [('bed', f, 109, 60 + 24 - f.h), ('', m, 111, 69), ('', p, 112, 69 - p.h + 1)]
CHEAP = furnish([('', bulb(L['Steel']), 84, 7), ('', socks(L['Worn']), 6, 6), ('', frame(L['Steel']), 118, 9), ('', view('Moon'), 120, 11), ('', poster('Wanted', L['Red']), 98, 9), ('', tally(L['Red']), 28, 36), ('', crackedmirror(L['Steel']), 7, 36), ('', crate(L['Wood']), 53, 71), ('', radio(L['Steel']), 57, 59), *BED(bedframe(L['Steel']), mattress(L['Green']), pillow(L['Worn'])), ('', boots(L['Black']), 115, 78), ('paper', newspaper(L['Worn']), 43, 59)])
HOME = furnish([('', shade(L['Orange']), 82, 7), ('', lights(L['Red']), 6, 6), ('', curtains(L['Red']), 115, 7), ('', view('City'), 120, 11), ('', poster('Pinup', L['Blue']), 98, 9), ('', photos(L['Green']), 144, 10), ('', shelf(L['Wood']), 141, 43), ('', books(L['Red']), 142, 36), ('', tally(L['Worn']), 28, 36), ('', mirror(L['Wood']), 7, 36), ('', table(L['Wood']), 53, 71), ('', tv(L['Wood']), 57, 56), *BED(bedframe(L['Wood']), mattress(L['Blue'], checks), pillow(L['Worn'])), ('', cat(L['Orange']), 129, 61), ('', guitar(L['Wood']), 113, 76), ('', rug(L['Red']), 82, 84)])
BOSS = furnish([('', chandelier(L['Gold']), 78, 7), ('', lights(L['Gold']), 6, 6), ('', curtains(L['Purple']), 115, 7), ('', view('Beach'), 120, 11), ('', poster('Skull', L['Purple']), 99, 9), ('', antlers(L['Gold']), 144, 10), ('', shelf(L['Gold']), 141, 43), ('', trophy(L['Gold']), 143, 34), ('', spray(L['Purple']), 29, 33), ('', cabinet(L['Gold']), 5, 37), ('sink', sink(L['Gold']), 7, 63), ('toilet', toilet(L['Gold']), 28, 66), ('paper', paper(L['Gold']), 43, 59), ('', fridge(L['Black']), 54, 64), ('', aquarium(L['Gold']), 55, 52), ('bed', bedframe(L['Gold']), 109, 60), ('', mattress(L['Purple'], leopard), 111, 69), ('', heart(L['Red']), 112, 64), ('', teddy(L['Worn']), 130, 58), ('', tunnel(L['Worn']), 114, 77), ('', bear(L['Worn']), 82, 84)])

FONT = ImageFont.truetype('C:/Windows/Fonts/segoeuib.ttf', 26); SMALL = ImageFont.truetype('C:/Windows/Fonts/segoeui.ttf', 22); BIG = ImageFont.truetype('C:/Windows/Fonts/segoeuib.ttf', 40)
BG, INK, DIM, MARK = (20, 22, 28), (236, 232, 220), (160, 160, 168), (255, 150, 60)


def slots():
    z = 10; s = Image.new('RGB', (160 * z + 40, 90 * z + 330), BG); d = ImageDraw.Draw(s); d.text((20, 12), 'The slots: 21 in the cell, and 1 on the bars', INK, BIG)
    s.paste(HOME.resize((160 * z, 90 * z), 0).point(lambda v: int(v * .72)), (20, 76))
    for n, name, (x0, y0, x1, y1) in SLOTS:
        a = (20 + x0 * z, 76 + y0 * z, 20 + x1 * z, 76 + y1 * z); d.rectangle(a, outline=MARK, width=3); t = str(n); w = d.textlength(t, FONT) + 14; d.rectangle((a[0], a[1], a[0] + w, a[1] + 32), fill=MARK); d.text((a[0] + 7, a[1] - 2), t, (20, 14, 8), FONT)
    needs = {4: 'needs 3', 8: 'needs 7', 15: 'needs 14'}
    rows = [(n, name) for n, name, _ in SLOTS] + [(22, 'Bars')]; needs[22] = 'only seen from outside'
    for i, (n, name) in enumerate(rows):
        x, y = 30 + i // 6 * 405, 76 + 90 * z + 18 + i % 6 * 38; d.text((x, y), '%d' % n, MARK, FONT); d.text((x + 44, y), name, INK, FONT)
        if n in needs: d.text((x + 52 + d.textlength(name, FONT), y + 4), needs[n], DIM, SMALL)
    s.save('cell_slots.png')


def furnished():
    z = 7; s = Image.new('RGB', (160 * z + 40, (90 * z + 64) * 3 + 20), BG); d = ImageDraw.Draw(s)
    for i, (im, t, c) in enumerate(((CHEAP, 'First week', 'cheap things, 1 to 5 cigarettes each'), (HOME, 'Settled in', 'mostly 5 to 20'), (BOSS, 'Runs the place', 'gold and showpieces, 100 each'))):
        y = 14 + i * (90 * z + 64); d.text((20, y - 4), t, INK, BIG); d.text((34 + d.textlength(t, BIG), y + 14), c, DIM, SMALL); s.paste(im.resize((160 * z, 90 * z), 0), (20, y + 52))
    s.save('cell_furnished.png')


def variants():
    rows = [('Ceiling: lampshade', [shade(L[c]) for c in ('Worn', 'Orange', 'Green', 'Purple', 'Gold')]), ('Ceiling: disco ball', [disco(L[c]) for c in ('Steel', 'Blue', 'Pink', 'Purple', 'Gold')]), ('Window: curtains', [curtains(L[c]) for c in ('Worn', 'Red', 'Green', 'Blue', 'Gold')]), ('Window view', [view(k) for k in ('Moon', 'City', 'Beach', 'Boards')]),
        ('Big wall: poster', [poster('Skull', L['Red']), poster('Skull', L['Purple']), poster('Pinup', L['Blue']), poster('Pinup', L['Pink']), poster('Wanted', L['Red'])]), ('Small wall: antlers', [antlers(L[c]) for c in ('Worn', 'Wood', 'Black', 'Blue', 'Gold')]), ('On the shelf', [books(L['Red']), skull(L['Worn']), cactus(L['Orange']), trophy(L['Steel']), trophy(L['Gold'])]), ('Writing: spray', [spray(L[c]) for c in ('Red', 'Green', 'Blue', 'Purple', 'Gold')]),
        ('Toilet', [toilet(L[c]) for c in ('Worn', 'Steel', 'Pink', 'Black', 'Gold')]), ('On the corner: TV', [tv(L[c]) for c in ('Wood', 'Steel', 'Red', 'Black', 'Gold')]), ('On the corner', [radio(L['Steel']), chess(L['Wood']), aquarium(L['Steel']), aquarium(L['Gold'])]), ('Blanket', [mattress(L['Green']), mattress(L['Blue'], checks), mattress(L['Orange'], leopard), mattress(L['Purple'], leopard)]),
        ('Bed frame', [bedframe(L['Steel']), bedframe(L['Wood']), racecar(L['Red']), racecar(L['Blue'])]), ('On the bed: cat', [cat(L[c]) for c in ('Orange', 'Black', 'Worn', 'Steel', 'Gold')]), ('Under the bed', [boots(L['Black']), suitcase(L['Wood']), guitar(L['Wood']), tunnel(L['Worn'])]), ('Floor: rug', [rug(L['Red']), rug(L['Green'], checks), rug(L['Orange'], leopard)]), ('Bars: bed sheet', [sheet(L[c]) for c in ('Red', 'Green', 'Blue', 'Purple', 'Gold')])]
    z = 5; half = (len(rows) + 1) // 2; hs = [max(p.h for p in ps) * z + 62 for _, ps in rows]; H_ = max(sum(hs[:half]), sum(hs[half:])) + 90; s = Image.new('RGB', (2080, H_), BG); d = ImageDraw.Draw(s); d.text((20, 12), 'Items and their variants. Every one is bought on its own', INK, BIG)
    for side in (0, 1):
        y = 80
        for name, ps in (rows[:half], rows[half:])[side]:
            x = 20 + side * 1040; d.text((x, y), name, DIM, FONT); h = max(p.h for p in ps)
            for p in ps:
                im = Image.fromarray(p.a); im = im.resize((p.w * z, p.h * z), 0); box = Image.new('RGB', (p.w * z + 16, h * z + 8), (44, 48, 58)); box.paste(im, (8, 4 + (h - p.h) * z), im); s.paste(box, (x, y + 38)); x += p.w * z + 28
            y += h * z + 62
    s.save('cell_variants.png')


slots(); furnished(); variants()
