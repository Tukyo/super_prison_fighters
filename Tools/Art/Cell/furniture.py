"""Everything a cell can be furnished with: 21 slots, their items, and every variant of each. Only drawings, cell_gallery.py makes the pictures."""
import numpy as np
from prison import Piece as Base, R, IRON, STEEL, RUST, CLOTH, WHITE, WARM


class Piece(Base):
    def px(s, x, y, c):
        Base.px(s, x, y, c); return s


# Shades from dark to light, then an accent
L = {
    'Wood': (*R('4a2a18', '7a4526', 'a8683a'), (212, 198, 166)), 'Steel': (*R('3c4554', '566072', '868f9f'), (180, 188, 200)), 'Worn': (*R('3a3a34', '6a6656', '948c74'), (196, 188, 162)),
    'Orange': (*R('7a2e0c', 'c8541a', 'f08a3a'), (250, 214, 150)), 'Green': (*R('24382c', '45603f', '6f8f5c'), (190, 206, 150)), 'Blue': (*R('1e2f4e', '34588a', '5c8ec4'), (190, 214, 236)),
    'Red': (*R('5a1420', '9c2632', 'd0484a'), (240, 200, 170)), 'Pink': (*R('7a2450', 'c44a86', 'f08cb8'), (255, 220, 236)), 'Purple': (*R('3a1e5c', '6a3a9c', '9c6ad0'), (224, 200, 250)),
    'Gold': (*R('7a4e10', 'd09a26', 'ffe07a'), (255, 250, 214)), 'Black': (*R('262b37', '3d4454', '687183'), (160, 168, 182)), 'Bone': (*R('6e6450', 'b8ac8c', 'ddd4b8'), (246, 240, 222)),
    'White': (*R('71777d', 'bcc1c4', 'dfe2e2'), (255, 255, 255)), 'Toxic': (*R('2c5a10', '5cae1c', 'a4f03c'), (230, 255, 170)),
}
FIXED = {'k': (18, 20, 26), 'd': (74, 80, 94), 'i': (150, 158, 172), 'w': (226, 226, 220), 's': (232, 184, 140), 't': (176, 122, 84), 'r': (200, 44, 48), 'o': (236, 120, 40), 'y': (250, 208, 80),
    'g': (84, 150, 72), 'b': (62, 98, 158), 'n': (110, 64, 36), 'p': (236, 130, 170), 'u': (96, 56, 150), 'c': (90, 170, 200), 'm': (128, 14, 24)}


def art(rows, l=None):
    p = Piece(max(map(len, rows)), len(rows)); return stamp(p, rows, 0, 0, l)


def stamp(p, rows, x, y, l=None, only=False):   # only: just where something is already
    for j, row in enumerate(rows):
        for i, k in enumerate(row):
            if k in '. ': continue
            if only and not (0 <= x + i < p.w and 0 <= y + j < p.h and p.a[y + j, x + i, 3]): continue
            p.px(x + i, y + j, l[int(k)] if k.isdigit() else FIXED[k])
    return p


def many(f, names): return [(NAMES.get((f.__name__, n), n), f(L[n])) for n in names.split()]
NAMES = {(f, 'Wood'): 'Brown' for f in ('sausages', 'dog', 'teddy', 'rat', 'skin', 'bottles', 'boots', 'jacket')} | {(f, 'Steel'): 'Grey' for f in ('dog', 'teddy', 'rat')} | {('bulb', 'Gold'): 'Yellow', ('sausages', 'Red'): 'Raw', ('still', 'Orange'): 'Copper', ('trophy', 'Orange'): 'Bronze', ('trophy', 'Steel'): 'Silver', ('loot', 'Steel'): 'Silver', ('eyes', 'Gold'): 'Yellow'}


def bony(l): return l if l is L['Bone'] else (l[0], l[0], l[1], l[2])


SKULL = ['.3333333.', '333333333', '3kk333kk3', '3kk333kk3', '3333k3333', '.3333333.', '..3k3k3..', '..33333..']
BIKE = ['.........ii...', '...........i..', '.222.1111.3i..', '..22211111.i..', '.ddd1iii1ddd..', 'dd.ddiiidd.dd.', 'd.i.dii.d.i.d.', 'dd.dd...dd.dd.', '.ddd.....ddd..']
BIKE = [row[:13] for row in BIKE]
DOG = ['1.1............', '1111..........1', '1k1k1........1.', '11111.222222.1.', 'kk111r1111111..', 'w1w11y11111111.', '.111.r11111111.', '...1.11111.111.', '...11.111..1111']
TINY = {'A': '25755', 'B': '65656', 'C': '34443', 'D': '65556', 'E': '74647', 'F': '74644', 'G': '34553', 'H': '55755', 'I': '72227', 'K': '55655', 'L': '44447', 'M': '57755', 'N': '65555', 'O': '75557', 'P': '65644', 'R': '65655', 'S': '34216', 'T': '72222', 'U': '55557', 'V': '55552', 'W': '55775', 'X': '55255', 'Y': '55222', '1': '26227', '3': '61216', '6': '74757', '7': '71244', '9': '75717'}


def word(p, t, x, y, c):
    for k in t:
        if k in TINY: [p.px(x + i, y + j, c) for j, n in enumerate(TINY[k]) for i in range(3) if int(n) >> (2 - i) & 1]
        x += 4
    return p


def flames(p, x, y, w, h, colors='roy', only=False):
    up = (.45, .7, 1, .6, .35, .55, .85, .5, .3, .75, .95, .5)
    for i in range(w):
        t = up[(x + i) % 12] * h
        for j in range(h):
            if j < t and (not only or p.a[y + h - 1 - j, x + i, 3]): p.px(x + i, y + h - 1 - j, FIXED[colors[2 if j < t * .34 else 1 if j < t * .7 else 0]])
    return p


# ------- cloth, for blankets, rugs, curtains and sheets
TILES = {'Skulls': ['.333.', '3k3k3', '33333', '.3k3.'], 'Hearts': ['3.3', '333', '.3.'], 'Bones': ['3....3', '.3333.', '3....3'], 'Stars': ['.3.', '333', '3.3'], 'Lightning': ['.33', '33.', '.33', '.3.'], 'Crosses': ['.3.', '333', '.3.', '.3.'], 'Eight balls': ['.kk.', 'kwkk', 'kkkk', '.kk.'], 'Cash': ['33333', '3.3.3', '33333']}


def pattern(p, kind, l, x=0, y=0, w=None, h=None):
    w, h = w or p.w, h or p.h; before = p.a.copy()
    for j in range(h):
        for i in range(w):
            c = None
            if kind == 'Checks' and (i // 2 + j // 2) % 2: c = l[0]
            if kind == 'Plaid': c = l[3] if i % 8 == 3 or j % 5 == 2 else l[0] if i % 8 in (0, 1) else None
            if kind == 'Leopard' and (i * 3 + j * 5) % 11 in (0, 1) and (i + j * 2) % 3: c = l[0]
            if kind == 'Tiger' and (i + j // 2 + (j % 3)) % 6 in (0, 1) and (i // 6 + j // 3) % 4: c = FIXED['k']
            if kind == 'Zebra': c = FIXED['k'] if (i + int(1.6 * np.sin(j * .9 + i * .3))) % 5 < 2 else FIXED['w']
            if kind == 'Camo': v = np.sin(i * .7 + j * .4) + np.sin(i * .31 - j * 1.1); c = l[0] if v > .7 else l[2] if v < -.7 else None
            if kind == 'Prison stripes': c = FIXED['k'] if i // 2 % 2 else FIXED['w']
            if kind == 'Racing': c = FIXED['w'] if (i + j) % 2 else FIXED['k']
            if kind == 'Patches': c = (l[0], l[2], l[3], l[1], FIXED['n'])[(i // 5 * 2 + j // 4 * 3) % 5]
            if kind == 'Blood' and np.sin(i * .55) + np.sin(i * .23 + j * .8) > .9: c = FIXED['m']
            if kind == 'Persian': c = l[3] if j in (1, h - 2) else FIXED['y'] if (i + j * 2) % 6 == 0 else l[0] if (i - j * 2) % 6 == 0 else None
            if kind == 'Web' and (i % 7 == 0 or (i % 7 + j) % 7 == 0 or j % 4 == 1): c = l[3]
            if c is not None and before[y + j, x + i, 3]: p.px(x + i, y + j, c)
    if kind == 'Flames': flames(p, x, y, w, h, only=True)
    if kind in TILES:
        t = TILES[kind]; step = len(t[0]) + 2
        for j in range(0, max(h - len(t), 1), len(t) + 3):
            for n, i in enumerate(range(1, w - 1, step)): stamp(p, t, x + i, y + j + (0 if h <= len(t) else 1 + (n % 2) * min(2, max(h - len(t) - 1, 0))), l, True)
    return p


# ------- 1 ceiling, up to 15 x 17
def cord(w, h, n=7): return Piece(w, h).rect(w // 2, 0, 1, n, IRON[4])
def bulb(l): return cord(9, 15).rect(3, 7, 3, 2, STEEL[3]).rect(2, 9, 5, 4, l[2]).rect(3, 9, 3, 3, l[3]).rect(3, 13, 3, 1, l[1])
def caged(l): p = cord(9, 15, 4).rect(1, 4, 7, 2, l[1]).rect(2, 6, 5, 7, WARM[3]).rect(3, 7, 3, 4, WARM[4]); [p.rect(x, 6, 1, 8, l[2]) for x in (1, 4, 7)]; return p.rect(1, 9, 7, 1, l[2]).rect(2, 14, 5, 1, l[1])
def shade(l): return cord(15, 15).rect(5, 7, 5, 1, l[2]).rect(3, 8, 9, 2, l[1]).rect(1, 10, 13, 2, l[1]).rect(1, 12, 13, 1, l[0]).rect(5, 13, 5, 1, WARM[4])
def disco(l):
    p = cord(11, 17).rect(3, 7, 5, 9, l[1]).rect(2, 8, 7, 7, l[1]).rect(1, 9, 9, 5, l[1])
    [p.px(x, y, l[2 if (x + y) % 2 else 3]) for y in range(7, 16) for x in range(1, 10) if (x + y * 2) % 3 == 0 and p.a[y, x, 3]]; return p
def chandelier(l):
    p = Piece(15, 17).rect(7, 0, 1, 9, l[1]).rect(1, 10, 13, 1, l[1]).rect(3, 11, 9, 1, l[0]); [p.rect(x, 7, 1, 3, WHITE[4]).rect(x, 5, 1, 2, WARM[3]).px(x, 12, l[3]) for x in (1, 4, 10, 13)]; return p.rect(6, 11, 3, 3, l[2]).px(7, 15, l[3])
def fan(l): return cord(15, 13, 6).rect(6, 6, 3, 4, l[1]).rect(0, 7, 6, 2, l[2]).rect(9, 7, 6, 2, l[2]).rect(0, 8, 6, 1, l[1]).rect(9, 8, 6, 1, l[1]).rect(6, 10, 3, 2, WARM[4])
def lantern(l): p = cord(11, 17, 5).rect(3, 5, 5, 1, IRON[4]).rect(1, 6, 9, 7, l[1]).rect(2, 6, 7, 7, l[2]); [p.rect(1, y, 9, 1, l[1]) for y in (8, 10)]; return p.rect(4, 7, 3, 5, WARM[3]).rect(3, 13, 5, 1, IRON[4]).rect(5, 14, 1, 3, l[3])
def hook(l): p = Piece(11, 17); [p.rect(5, y, 2, 1, l[2]).px(5 + (y // 2) % 2, y + 1, l[1]) for y in range(0, 8, 2)]; return p.rect(5, 8, 2, 4, l[2]).rect(6, 12, 2, 1, l[2]).rect(7, 13, 2, 2, l[2]).rect(3, 15, 5, 2, l[2]).rect(2, 13, 2, 3, l[2]).px(2, 12, l[3]).px(5, 8, l[3]).px(2, 13, FIXED['r']).px(3, 14, FIXED['r']).px(4, 15, FIXED['r']).px(4, 16, FIXED['r'])
def skull_lamp(l): p = cord(9, 16, 7); stamp(p, SKULL, 0, 7, L['Bone']); [p.rect(x, 9, 2, 2, l[2]) for x in (1, 6)]; return p.px(4, 11, l[2]).px(3, 13, l[3]).px(5, 13, l[3])
# ------- 2 pipe, up to 42 x 14
def rope(h, c=IRON[4]): return Piece(42, h).line(0, 0, 20, 3, c).line(20, 3, 41, 0, c)
def laundry(l): p = rope(13); [p.rect(x, y, 3, 6, c).rect(x, y + 5, 5, 2, c).rect(x, y, 3, 1, l[3]) for x, y, c in ((3, 1, l[1]), (10, 2, l[2]), (33, 1, l[1]))]; return p.rect(17, 3, 7, 3, l[3]).rect(17, 6, 3, 2, l[3]).rect(21, 6, 3, 2, l[3]).rect(26, 3, 5, 8, l[2]).rect(25, 3, 7, 2, l[2])
def lights(cs):
    p = Piece(42, 9); [p.px(x, int(4 * abs(np.sin(x * .15))), IRON[4]) for x in range(42)]
    [p.rect(x, int(4 * abs(np.sin(x * .15))) + 1, 2, 3, FIXED[cs[i % len(cs)]]).px(x, int(4 * abs(np.sin(x * .15))) + 2, (255, 250, 230)) for i, x in enumerate(range(3, 41, 5))]; return p
def pennants(l): p = rope(11); [p.rect(x, y, 5, 2, c).rect(x + 1, y + 2, 3, 2, c).rect(x + 2, y + 4, 1, 2, c) for x, y, c in ((1, 1, l[1]), (8, 2, l[3]), (15, 3, l[2]), (22, 3, l[1]), (29, 2, l[3]), (36, 1, l[2]))]; return p
def chains(l):
    p = Piece(42, 14)
    for x, n in ((2, 12), (9, 8), (16, 13), (24, 7), (31, 13), (38, 10)): [p.rect(x, y, 2, 1, l[2]).px(x + (y // 2) % 2, y + 1, l[1]) for y in range(0, n, 2)]
    return p.rect(15, 12, 4, 2, l[3]).rect(30, 12, 4, 2, l[3])
def barbed(l): p = Piece(42, 8); [p.px(x, 3 + int(round(np.sin(x * .3))), l[1 if x % 2 else 2]) for x in range(42)]; [stamp(p, ['3...3', '.3.3.', '..2..', '.3.3.', '3...3'], x - 2, 1 + int(round(np.sin(x * .3))), l) for x in range(4, 42, 8)]; return p
def sneakers(l): p = Piece(42, 14); [p.line(x + 4, 0, x + 1, 6, WHITE[3]).line(x + 4, 0, x + 7, 7, WHITE[3]).rect(x, 6, 3, 3, l[1]).rect(x, 8, 5, 2, l[2]).rect(x, 10, 5, 1, WHITE[4]).rect(x + 6, 7, 3, 3, l[1]).rect(x + 6, 9, 5, 2, l[2]).rect(x + 6, 11, 5, 1, WHITE[4]) for x in (1, 16, 30)]; return p
def sausages(l): p = Piece(42, 12); [p.line(x, 0, x + 1, 2, CLOTH[4]).rect(x, 2, 3, h, l[1]).rect(x, 2, 1, h, l[2]).px(x + 1, 2 + h, CLOTH[4]) for x, h in ((2, 7), (7, 5), (13, 8), (19, 6), (25, 8), (31, 5), (37, 7))]; return p
def bats(l): p = Piece(42, 11); [stamp(p, ['.1.1.', '.111.', '01210', '01210', '01110', '01110', '.111.', '.r1r.', '.1.1.'], x, y, l) for x, y in ((2, 0), (10, 1), (17, 0), (28, 1), (36, 0))]; return p
# ------- 3 window frame, 28 x 22 around a hole of 18 x 14 at 5, 4. Always in front of the view
def framed(l, t=2): p = Piece(28, 22).rect(5 - t, 4 - t, 18 + 2 * t, 14 + 2 * t, l[1]).rect(5 - t, 4 - t, 18 + 2 * t, 1, l[2]).rect(5 - t, 17 + t, 18 + 2 * t, 1, l[0]); return p.cut(5, 4, 18, 14)
def curtains(l, kind=None):
    p = framed(L['Steel']); c = Piece(28, 22); [c.rect(x, 1, 1, 19 + x % 3, l[1 + (i % 2)]) for i, x in enumerate((*range(1, 9), *range(19, 27)))]
    if kind: pattern(c, kind, l, 1, 1, 8, 21); pattern(c, kind, l, 19, 1, 8, 21)
    m = c.a[..., 3] > 0; p.a[m] = c.a[m]; return p.rect(0, 0, 28, 1, l[3]).px(0, 1, l[3]).px(27, 1, l[3])
def blinds(l): p = framed(l); [p.rect(5, y, 18, 1, l[2 if y % 4 else 3]) for y in range(4, 13, 2)]; return p.rect(21, 4, 1, 12, l[3])
def shutters(l): p = framed(l); [p.rect(x, 2, 5, 18, l[1]).rect(x, 2, 5, 1, l[2]) for x in (0, 23)]; [p.rect(x + 1, y, 3, 1, l[0]) for x in (0, 23) for y in range(4, 19, 2)]; return p
def fire_frame(c): p = framed(L['Black']); flames(p, 2, 9, 3, 12, c); flames(p, 23, 9, 3, 12, c); flames(p, 2, 17, 24, 5, c); flames(p, 3, 0, 22, 4, c); return p
def bone_frame(l): p = Piece(28, 22); [p.rect(3, y, 22, 2, l[2]).rect(3, y + 1, 22, 1, l[1]) for y in (2, 18)]; [p.rect(x, 2, 2, 18, l[2]).rect(x + 1, 2, 1, 18, l[1]) for x in (3, 23)]; [p.rect(x, y, 3, 2, l[3]).rect(x + 1, y - 1, 2, 4, l[3]) for x in (1, 23) for y in (1, 18)]; return stamp(p, TILES['Skulls'], 11, 0, l)
# ------- 4 view, 18 x 14
def view(top, low, ground, rows, l=None, bars=True, sun=None):
    p = Piece(18, 14).rect(0, 0, 18, 5, top).rect(0, 5, 18, 6, low).rect(0, 11, 18, 3, ground)
    if sun: p.rect(sun[0], sun[1], 4, 4, sun[2])
    stamp(p, rows, 0, 14 - len(rows), l or L['Black'])
    if bars: [p.rect(x, 0, 1, 14, IRON[1]) for x in (4, 9, 14)]
    return p
NIGHT, DUSK = (22, 32, 58), (34, 46, 78)
CITY = ['....kkk...........', '....kyk......kkk..', '....kkk......kyk..', 'kkk.kyk.kkk..kkk..', 'kyk.kkk.kkk..kyk..', 'kkk.kyk.kyk..kkkkk', 'kkkkkkkkkkkkkkyykk', 'kykkkkykkkkykkkkkk', 'kkkkkkkkkkkkkkkkkk']
PALM = ['.ggg..............', 'ggggg.............', 'g.n.g.............', '..n...............', '..n...............', '..n...............', '..n...............']
GRAVES = ['............n.....', '.....i.....nn.n...', '.....i......nn....', '...iiiii....n..ii.', '.....i......n.iiii', '.ii..i..iii.n.ikki', 'iiii.i..iii.n.iiii', 'iiii.i..iii.n.iiii']
ROAD = ['........dd........', '.......dddd.......', '.......dyyd.......', '......dddddd......', '.....ddyyyydd.....', '....dddddddddd....']
TOWER = ['....kkkkk.........', '....kyyykyyyy.....', '....kyyyk..yyyyyy.', '....kkkkk.....yyyy', '.....k.k..........', '.....k.k..........', '.....kkk..........', '.....k.k..........', 'i.i.i.i.i.i.i.i.i.', 'kkkkkkkkkkkkkkkkkk', 'kkkkkkkkkkkkkkkkkk']
UFO = ['......cccc........', '....iiiiiiii......', '.....yryryr.......', '......yyyy........', '......yyyy........', '.....yyyyyy.......', '.....yywwyy.......', '....yyywwyyy......', 'gggggggggggggggggg']
VOLCANO = ['.......oyo........', '......roor........', '......krrk........', '.....kkrokk.......', '....kkkrkkkk......', '...kkkrokkkkk.....', '..kkkkrkkkokkk....', '.kkkkrokkkrkkkk...', 'kkkkkrkkkkrokkkk..']
def boards(l): p = Piece(18, 14).rect(0, 0, 18, 14, (14, 16, 22)); [p.rect(0, y, 18, 3, l[1]).rect(0, y, 18, 1, l[2]).px(1, y + 1, IRON[0]).px(16, y + 1, IRON[0]) for y in (1, 6, 10)]; return p
# ------- 5 big wall, 15 x 21
GIRL = ['....nnn....', '...nsssn...', '...nsssn...', '...n.s.n...', '...33333...', '..s33333s..', '..s33333s..', '..s33333s..', '..s33333s..', '..3333333..', '..3333333..', '....s.s....', '....s.s....', '....r.r....']
BIKER = ['....yyy....', '...ysssy...', '...ysssy...', '...y.s.y...', '...kkwkk...', '..kkkwkkk..', '..k.kwk.k..', '..k.kkk.k..', '..s.bbb.s..', '....bbb....', '....b.b....', '....b.b....', '....k.k....', '....k.k....']
MUSCLE = ['....kkk....', '....sss....', 'ss..sss..ss', 's....s....s', 'sssswwwssss', '.ssswwwsss.', '...swwws...', '....www....', '....bbb....', '...bbbbb...', '...bb.bb...', '...bb.bb...', '...bb.bb...', '...kk.kk...']
FIREMAN = ['....rrr....', '...rrrrr...', '....sss....', '....sss....', '..yyyyyyy..', '.yykyyykyy.', '.yykyyykyy.', '.yykwwwkyy.', '.sskyyykss.', '...yyyyy...', '...yy.yy...', '...yy.yy...', '...ww.ww...', '...kk.kk...']
BULLDOG = ['.nn.....nn.', '.nnnnnnnnn.', '.nnwwwwwnn.', '.nkkwwwkkn.', '.nnwwwwwnn.', '.nwwkkkwwn.', '.wwwwkwwww.', '.wkkkkkkkw.', '.wwkwkwkww.', '..wwwwwww..', '.irririrri.', '..nnwwwnn..', '.nnnwwwnnn.']
BAND = ['.k..kkk..k.', '.k..kkk..k.', '.kk.sss.kk.', '..kkkkkkk..', '....kkk.iii', '..rrrkiii..', '.rryrr.....', '.rrrr......', '...kkk.....', '..kk.kk....', '..k...k....']
REAPER = ['....kkk..ii', '...kkkkk.ni', '..kkwwwk.n.', '..kwkwkw.n.', '..kkwwwk.n.', '...kkkkkkn.', '..kkkkkkww.', '..kkkkkkkn.', '..kkkkkk.n.', '.kkkkkkk.n.', '.kkkkkkkkn.', '.kkkkkkkkn.', 'kkkkkkkkkn.']
def sheet_of(l): return Piece(15, 21).rect(0, 0, 15, 21, CLOTH[4]).rect(1, 1, 13, 19, l[1]).rect(1, 15, 13, 5, l[0])
def poster(rows, l, y=4, t='', extra=None, paper=None):
    p = sheet_of(paper or l)
    if extra: extra(p)
    stamp(p, rows, 1 + (13 - max(map(len, rows))) // 2, y, l)
    if t: word(p, t, 1 + (14 - len(t) * 4) // 2, 14 if len(rows) < 11 else 2, l[3])
    return p
def wanted(l, t='DEAD'): p = Piece(15, 21).rect(0, 0, 15, 21, CLOTH[2]).rect(1, 1, 13, 19, CLOTH[4]).rect(2, 2, 11, 2, l[0]).rect(4, 6, 7, 7, CLOTH[2]).rect(6, 7, 3, 3, FIXED['s']).rect(6, 6, 3, 1, FIXED['k']).rect(5, 10, 5, 3, l[2]); return word(p, '999' if t == 'CASH' else 'RAT' if t == 'RAT' else 'BAD', 2, 15, l[0])
def painting(l, kind):
    p = Piece(15, 21).rect(0, 0, 15, 21, l[1]).rect(0, 0, 15, 1, l[3]).rect(0, 0, 1, 21, l[2]).rect(2, 2, 11, 17, l[0]).rect(3, 3, 9, 15, (34, 44, 50))
    if kind == 'Warden': p.rect(5, 5, 5, 2, (30, 40, 90)).rect(5, 7, 5, 4, FIXED['s']).rect(5, 9, 5, 1, FIXED['n']).rect(3, 11, 9, 7, (30, 40, 90)).rect(7, 11, 1, 7, FIXED['y'])
    if kind == 'King': p.rect(5, 5, 5, 2, FIXED['y']).px(5, 4, FIXED['y']).px(7, 4, FIXED['y']).px(9, 4, FIXED['y']).rect(5, 7, 5, 4, FIXED['s']).rect(3, 11, 9, 7, FIXED['o']).rect(3, 11, 9, 1, FIXED['w'])
    if kind == 'Sea': p.rect(3, 3, 9, 8, (236, 150, 90)).rect(3, 11, 9, 7, (40, 92, 130)).rect(6, 6, 3, 3, FIXED['y']).rect(5, 12, 5, 1, (240, 190, 120)).rect(6, 14, 3, 1, (240, 190, 120))
    if kind == 'Rat': stamp(p, ['.ii...ii.', '.ipi.ipi.', '..iiiii..', '..ikiki..', '..iiiii..', '...ipi...', '.rrrrrrr.', 'rrrryrrrr', 'rrrryrrrr', 'rrrryrrrr'], 3, 8)
    return p
# ------- 6 small wall, 15 x 15
def photos(l): p = Piece(15, 15); [p.rect(x, y, 6, 7, l[3]).rect(x + 1, y + 1, 4, 4, c).rect(x + 2, y + 2, 2, 2, FIXED['s']) for x, y, c in ((0, 0, l[1]), (8, 2, l[0]), (3, 8, l[2]))]; return p
def clock(l): return Piece(11, 11).rect(2, 0, 7, 11, l[1]).rect(0, 2, 11, 7, l[1]).rect(2, 2, 7, 7, WHITE[4]).rect(5, 3, 1, 3, IRON[0]).rect(5, 5, 3, 1, IRON[0])
def antlers(l): p = Piece(15, 14).rect(5, 6, 5, 7, l[1]).rect(6, 11, 3, 2, l[2]).px(6, 8, IRON[0]).px(8, 8, IRON[0]); [p.line(5 + 4 * k, 6, 1 + 12 * k, 2, l[3]).line(3 + 8 * k, 4, 4 + 6 * k, 0, l[3]).px(13 * k + (1 - k), 0, l[3]) for k in (0, 1)]; return p
def darts(l):
    p = Piece(13, 13); yy, xx = np.mgrid[0:13, 0:13]; r = np.hypot(xx - 6, yy - 6)
    for y in range(13):
        for x in range(13):
            if r[y, x] < 6.6: p.px(x, y, l[1] if r[y, x] > 5.5 or 2.6 < r[y, x] < 3.6 else FIXED['r'] if r[y, x] < 1.2 else FIXED['k'] if (x > 6) ^ (y > 6) else FIXED['w'])
    return p.line(8, 3, 11, 0, l[3]).line(4, 8, 1, 11, l[3])
def calendar(l): p = Piece(13, 15).rect(0, 0, 13, 15, WHITE[4]).rect(0, 0, 13, 6, l[1]).rect(5, 1, 3, 4, l[3]); [p.px(x, y, l[0]) for y in (7, 9, 11, 13) for x in range(1, 13, 2)]; return p.line(1, 7, 4, 9, FIXED['r']).line(4, 7, 1, 9, FIXED['r'])
def knives(l): p = Piece(15, 15); [p.line(a, 0, b, 9, STEEL[4], 2).line(b, 10, c, 13, l[1], 2).px(c, 14, l[2]) for a, b, c in ((1, 9, 12), (13, 5, 2))]; return p.line(7, 10, 12, 8, l[2]).line(2, 8, 7, 10, l[2])
def gloves(l): return art(['......k........', '.....k.k.......', '....k...k......', '...k.....k.....', '..www...www....', '..www...www....', '.11111..11111..', '.122111.122111.', '1122111112211.1', '111111111111111', '1111111.1111111', '.11111...11111.', '..111.....111..'], l)
def plate(l, t): return word(Piece(15, 9).rect(0, 0, 15, 9, l[3]).rect(1, 1, 13, 7, l[2]).px(1, 1, IRON[0]).px(13, 1, IRON[0]), t, 2, 2, l[0])
def mounted_rat(l): return art(['.1111111.', '122222221', '12ii2ii21', '12pi2pi21', '12iiiii21', '12ikiki21', '12iiiii21', '122ipi221', '122www221', '.1222221.', '..11111..'], l)
def wheel(l): return art(['....ddddd....', '..ddkkkkkdd..', '.dkk.222.kkd.', '.dk2..1..2kd.', 'dk.22.1.22.kd', 'dk2..212..2kd', 'dk2111311112d'[:13], 'dk2..212..2kd', 'dk.22.1.22.kd', '.dk2..1..2kd.', '.dkk.222.kkd.', '..ddkkkkkdd..', '....ddddd....'], l)
# ------- 7 shelf, 18 x 5
def plank(l): return Piece(18, 5).rect(0, 0, 18, 2, l[1]).rect(0, 0, 18, 1, l[2]).rect(2, 2, 1, 2, l[0]).rect(15, 2, 1, 2, l[0])
def box_shelf(l): return Piece(18, 6).rect(0, 0, 18, 6, l[1]).rect(0, 0, 18, 1, l[2]).rect(1, 2, 7, 3, l[0]).rect(10, 2, 7, 3, l[0])
def metal_shelf(l): p = Piece(18, 5).rect(0, 0, 18, 2, l[1]).rect(0, 0, 18, 1, l[3]); [p.px(x, 1, l[0]) for x in range(1, 18, 2)]; return p.line(1, 2, 3, 4, l[2]).line(16, 2, 14, 4, l[2])
def glass_shelf(l): return Piece(18, 4).rect(0, 0, 18, 1, l[3]).rect(0, 1, 18, 1, l[2]).rect(2, 2, 2, 2, STEEL[3]).rect(14, 2, 2, 2, STEEL[3])
def skateboard(l): return art(['2................2', '.2222222222222222.', '..11111111111111..', '...ww........ww...', '...ww........ww...'], l)
def bone_shelf(l): return art(['.33............33.', '333222222222222333', '.3322222222222233.', '333111111111111333', '.33............33.'], l)
# ------- 8 on the shelf, up to 14 x 14
def books(l): p = Piece(14, 7); [p.rect(x, 7 - h, w, h, c).rect(x, 7 - h + 1, w, 1, l[3]) for x, w, h, c in ((0, 2, 6, l[1]), (2, 3, 7, l[2]), (5, 2, 5, l[0]), (7, 2, 6, l[2]))]; return p.line(10, 6, 12, 1, l[1], 2)
def skull(l): return art(SKULL, bony(l))
def cactus(l): g = (78, 142, 70); return Piece(8, 11).rect(1, 8, 6, 3, l[1]).rect(1, 8, 6, 1, l[2]).rect(3, 1, 2, 7, g).rect(0, 3, 1, 3, g).rect(1, 5, 2, 1, g).rect(7, 2, 1, 3, g).rect(5, 4, 2, 1, g).px(3, 0, l[2])
def trophy(l): return Piece(10, 9).rect(2, 0, 6, 4, l[1]).rect(2, 0, 6, 1, l[3]).rect(0, 1, 1, 2, l[1]).rect(1, 1, 1, 1, l[1]).rect(9, 1, 1, 2, l[1]).rect(8, 1, 1, 1, l[1]).rect(3, 4, 4, 1, l[1]).rect(4, 5, 2, 2, l[0]).rect(2, 7, 6, 2, IRON[3])
def candles(l): p = Piece(13, 10); [p.rect(x, 10 - h, 3, h, l[2]).rect(x + 2, 10 - h, 1, h, l[1]).px(x + 1, 9 - h, WARM[3]).px(x + 1, 8 - h, FIXED['o']).px(x, 11 - h, l[3]) for x, h in ((0, 5), (5, 8), (10, 4))]; return p
def bottles(l): p = Piece(13, 10); [p.rect(x, 10 - h, 3, h, c).rect(x + 1, 7 - h, 1, 3, c).rect(x, 12 - h, 3, 2, WHITE[4]).px(x, 10 - h, l[3]) for x, h, c in ((0, 6, l[1]), (5, 7, l[2]), (10, 5, l[1]))]; return p
def bike(l): return art(BIKE, l)
def jar(l, rows): p = Piece(8, 11).rect(1, 0, 6, 2, IRON[4]).rect(0, 2, 8, 9, l[1]).rect(0, 2, 1, 9, l[3]).rect(1, 2, 6, 1, l[2]); return stamp(p, rows, 1, 4, l)
def rat(l): return art(['.........11...', '........1p11..', '...11111111k1.', '..1111111111p.', '.1111111111...', 'p.111..111....', '.pp1....1.....'], l)
def pig(l): return art(['...2.......', '..22222k22.', '.1222222222', '2.2222222k2', '..222222222', '..1222222..', '..11...11..'], l)
# ------- 9 writing, up to 21 x 16
def tally(l): p = Piece(21, 9); [p.line(x + g * 11, 0, x + g * 11, 8, l[2]) for g in (0, 1) for x in (1, 3, 5, 7)]; [p.line(g * 11, 7, g * 11 + 8, 2, l[2]) for g in (0, 1)]; return p
def spray(l):
    p = Piece(19, 16); [p.line(x0, 9, x1, 15, l[1], 2) for x0, x1 in ((1, 17), (17, 1))]; [p.rect(x, y, 2, 2, l[1]) for x in (0, 17) for y in (8, 14)]; [p.px(x, y, l[1]) for x in (2, 16) for y in (8, 15)]
    p.cut(4, 0, 11, 12); return stamp(p, ['.222222222.', '22222222222', '22222222222', '2...222...2', '2...222...2', '22222.22222', '.222...222.', '..2222222..', '..2.2.2.2..', '..2222222..'], 4, 1, l)
def names(l, a, b): return word(word(Piece(21, 13), a, 1, 0, l[2]), b, 4, 7, l[1]).line(0, 12, 18, 12, l[1])
def crack(l): p = Piece(21, 16, 5).line(10, 0, 8, 4, l[0], 2).line(8, 4, 12, 9, l[0], 2).line(12, 9, 9, 15, l[0], 2).line(8, 4, 2, 7, l[0]).line(2, 7, 0, 12, l[0]).line(12, 9, 19, 7, l[0]).line(16, 8, 18, 13, l[0]).line(10, 4, 16, 1, l[0]); return p.px(9, 5, l[2]).px(13, 10, l[2]).px(11, 1, l[2])
def wall_fire(c): return flames(Piece(21, 15), 0, 0, 21, 15, c)
def heart_knife(l): p = art(['..222...222..', '.22222.22222.', '2222222222222', '2222222222222', '.22222222222.', '..222222222..', '...2222222...', '....22222....', '.....222.....', '......2......'], l); q = Piece(19, 13); q.a[1:11, 3:16] = p.a; return q.line(1, 11, 13, 3, STEEL[4]).line(14, 2, 17, 0, L['Wood'][2], 2).rect(3, 11, 1, 2, FIXED['r'])
def crown(l): return art(['2......2......2', '22....222....22', '222..22222..222', '222222222222222', '121212121212121', '222222222222222', '.2..2....2...2.', '....2........2.'], l)
# ------- 10 mirror, up to 15 x 17
GLASS = (74, 92, 110)
def shine(p, x, y): return p.line(x, y + 6, x + 5, y, (140, 160, 178)).line(x + 2, y + 8, x + 6, y + 3, (108, 128, 146))
def mirror(l): return shine(Piece(13, 16).rect(0, 0, 13, 16, l[1]).rect(0, 0, 13, 1, l[2]).rect(1, 1, 11, 14, GLASS), 3, 4)
def cracked(l): return mirror(l).line(8, 14, 11, 8, IRON[0]).line(8, 10, 5, 2, IRON[0]).line(8, 10, 2, 13, IRON[0])
def cabinet(l): return Piece(15, 15).rect(0, 0, 15, 15, l[1]).rect(0, 0, 15, 1, l[3]).rect(1, 1, 6, 13, l[2]).rect(8, 1, 6, 13, l[2]).rect(3, 4, 1, 3, FIXED['r']).rect(2, 5, 3, 1, FIXED['r']).rect(6, 8, 1, 2, l[0]).rect(8, 8, 1, 2, l[0])
def round_mirror(l):
    p = Piece(15, 15); yy, xx = np.mgrid[0:15, 0:15]; r = np.hypot(xx - 7, yy - 7); [p.px(x, y, l[2 if y < 7 else 1] if r[y, x] > 5.6 else GLASS) for y in range(15) for x in range(15) if r[y, x] < 7.5]; return shine(p, 4, 3)
def heart_mirror(l): p = art(['..222...222..', '.22222.22222.', '2222222222222', '2222222222222', '2222222222222', '.22222222222.', '..222222222..', '...2222222...', '....22222....', '.....222.....', '......2......'], l); q = [(x, y) for y in range(1, 9) for x in range(1, 12) if p.a[y, x - 1, 3] and p.a[y, x + 1, 3] and p.a[y + 1, x, 3] and p.a[y - 1, x, 3]]; [p.px(x, y, GLASS) for x, y in q]; return p.line(3, 5, 5, 2, (140, 160, 178))
def coffin_mirror(l): p = Piece(11, 17); [p.rect(5 - w, y, w * 2 + 1, 1, l[2 if y < 2 else 1]) for y, w in enumerate((3, 4, 4, 5, 5, 5, 5, 5, 4, 4, 4, 4, 3, 3, 3, 3, 2))]; [p.rect(6 - w, y + 1, w * 2 - 1, 1, GLASS) for y, w in enumerate((3, 4, 4, 5, 5, 5, 5, 4, 4, 4, 4, 3, 3, 3, 2))]; return p.line(3, 8, 7, 3, (140, 160, 178))
# ------- 11 sink, 12 toilet, 13 paper
def tap(w, h, l): return Piece(w, h).rect(5, 0, 2, 5, l[1]).rect(7, 0, 3, 1, l[2])
def sink(l): return tap(13, 21, l).rect(0, 5, 13, 2, l[2]).rect(1, 7, 11, 4, l[1]).rect(5, 11, 2, 10, l[0])
def sink_bucket(l): return tap(13, 21, L['Steel']).rect(2, 11, 9, 10, l[1]).rect(2, 11, 9, 1, l[2]).rect(3, 11, 7, 1, (70, 120, 160)).rect(2, 15, 9, 1, l[0]).px(9, 3, (110, 170, 210)).px(9, 7, (110, 170, 210))
def marble(l): p = tap(15, 21, L['Gold']).rect(0, 5, 15, 2, l[3]).rect(1, 7, 13, 4, l[2]).rect(4, 11, 7, 10, l[1]).rect(3, 19, 9, 2, l[2]); return p.line(2, 10, 6, 7, l[0]).line(6, 18, 9, 12, l[0])
def drum_sink(l): return tap(13, 21, L['Steel']).rect(1, 6, 11, 15, l[1]).rect(1, 6, 11, 1, l[3]).rect(1, 10, 11, 1, l[2]).rect(1, 16, 11, 1, l[2]).rect(1, 7, 1, 14, l[2]).rect(11, 7, 1, 14, l[0])
def skull_sink(l): p = tap(13, 21, L['Steel']); [p.rect(5, y, 3, 1, l[2 if y % 2 else 1]) for y in range(13, 21)]; p.rect(1, 5, 11, 1, l[3]).rect(2, 6, 9, 1, (90, 20, 30)); return stamp(p, SKULL[1:], 2, 7, bony(l))
def toilet(l): return Piece(13, 18).rect(8, 0, 5, 10, l[1]).rect(8, 0, 5, 1, l[2]).rect(0, 8, 10, 3, l[2]).rect(1, 11, 8, 3, l[1]).rect(3, 14, 5, 4, l[0])
def bucket(l): return Piece(13, 15).line(2, 5, 6, 0, IRON[4]).line(6, 0, 10, 5, IRON[4]).rect(2, 5, 9, 10, l[1]).rect(1, 5, 11, 1, l[2]).rect(2, 9, 9, 1, l[0])
def throne(l): p = Piece(15, 24).rect(8, 3, 7, 21, l[1]).rect(9, 5, 4, 9, FIXED['r']).rect(0, 14, 10, 2, l[2]).rect(1, 16, 8, 8, l[1]).rect(2, 18, 5, 4, l[0]).rect(0, 22, 15, 2, l[2]); [p.rect(x, y, 1, 3, l[2]).px(x, y - 1, l[3]) for x, y in ((8, 1), (11, 1), (14, 1))]; return p
def old_sparky(l): return Piece(14, 24).rect(8, 0, 2, 24, l[1]).rect(12, 0, 2, 24, l[1]).rect(8, 4, 6, 2, l[2]).rect(8, 8, 6, 2, l[2]).rect(1, 14, 12, 2, l[2]).rect(2, 16, 9, 3, l[1]).rect(1, 16, 2, 8, l[0]).rect(1, 10, 8, 1, l[2]).rect(1, 10, 1, 4, l[1]).rect(5, 1, 3, 2, STEEL[4]).line(10, 0, 13, 0, FIXED['y']).px(5, 11, FIXED['w']).px(3, 15, FIXED['k'])
def outhouse(l): p = Piece(15, 24); [p.rect(7 - w, w // 2, w * 2 + 1, 1, l[2]) for w in range(0, 8, 2)]; p.rect(1, 4, 13, 20, l[1]).rect(3, 6, 9, 18, l[0]); [p.rect(x, 6, 1, 18, l[1]) for x in (5, 9)]; return p.rect(7, 9, 2, 3, FIXED['y']).px(8, 10, l[0]).px(11, 15, l[3])
def paper(l): return Piece(7, 9).rect(0, 0, 7, 1, IRON[4]).rect(1, 1, 4, 4, l[3]).rect(1, 5, 2, 4, l[2])
def news(l): p = Piece(7, 9).rect(0, 0, 7, 1, IRON[4]).rect(1, 1, 5, 7, l[3]); [p.rect(2, y, 3, 1, l[0]) for y in (2, 4, 6)]; return p
def money(l): p = Piece(7, 10).rect(0, 0, 7, 1, IRON[4]); [p.rect(1, y, 5, 2, l[2]).rect(3, y, 1, 2, l[3]).px(1, y + 1, l[0]) for y in (1, 4, 7)]; return p
def sandpaper(l): p = Piece(7, 9).rect(0, 0, 7, 1, IRON[4]).rect(1, 1, 5, 8, l[1]); [p.px(x, y, l[2 if x % 2 else 0]) for y in range(1, 9) for x in range(1, 6) if (x * 2 + y * 3) % 4 == 0]; return p
def wire_roll(l): return art(['iiiiiii.', '.3.1.3..', '..111...', '31...13.', '.1...1..', '31...13.', '..111...', '.3...3..'], l)
# ------- 14 corner, up to 24 x 20
def crate(l): return Piece(24, 13).rect(0, 0, 24, 13, l[1]).rect(0, 0, 24, 1, l[2]).rect(0, 6, 24, 1, l[0]).rect(1, 0, 1, 13, l[0]).rect(22, 0, 1, 13, l[0])
def table(l): return Piece(24, 13).rect(0, 0, 24, 2, l[1]).rect(0, 0, 24, 1, l[2]).rect(2, 2, 2, 11, l[0]).rect(20, 2, 2, 11, l[0])
def fridge(l, sticker=None):
    p = Piece(20, 20).rect(0, 0, 20, 20, l[1]).rect(0, 0, 20, 1, l[2]).rect(0, 7, 20, 1, l[0]).rect(3, 3, 1, 3, l[3]).rect(3, 9, 1, 5, l[3]).rect(0, 0, 1, 20, l[2])
    if sticker == 'Flames': flames(p, 1, 9, 19, 11)
    elif sticker: stamp(p, sticker, 8, 10, L['Bone'])
    return p if sticker else p.rect(12, 10, 4, 3, (220, 190, 80))
def safe(l): return Piece(20, 17).rect(0, 0, 20, 15, l[1]).rect(0, 0, 20, 1, l[2]).rect(2, 2, 16, 11, l[0]).rect(3, 3, 14, 9, l[1]).rect(8, 5, 4, 4, l[3]).rect(9, 6, 2, 2, l[0]).rect(14, 5, 1, 4, l[2]).rect(1, 15, 3, 2, l[0]).rect(16, 15, 3, 2, l[0])
def bench(l): return Piece(24, 15).rect(0, 2, 24, 1, STEEL[4]).rect(1, 0, 2, 5, l[1]).rect(21, 0, 2, 5, l[1]).rect(3, 0, 1, 5, l[2]).rect(20, 0, 1, 5, l[2]).rect(6, 3, 1, 12, STEEL[3]).rect(17, 3, 1, 12, STEEL[3]).rect(4, 8, 16, 2, l[1]).rect(4, 8, 16, 1, l[2])
def drum(l, fire=False): p = Piece(18, 18).rect(1, 0, 16, 18, l[1]).rect(0, 0, 18, 1, l[3]).rect(0, 5, 18, 1, l[2]).rect(0, 12, 18, 1, l[2]).rect(1, 0, 2, 18, l[2]).rect(15, 1, 2, 17, l[0]).rect(0, 17, 18, 1, l[0]); return flames(p, 1, 6, 16, 12) if fire else p
def tools(l): p = Piece(22, 18).rect(0, 0, 22, 16, l[1]).rect(0, 0, 22, 1, l[3]); [p.rect(1, y, 20, 1, l[0]).rect(8, y + 2, 6, 1, l[3]) for y in (4, 8, 12)]; return p.rect(2, 16, 3, 2, FIXED['k']).rect(17, 16, 3, 2, FIXED['k'])
def amp(l): p = Piece(20, 20).rect(0, 0, 20, 20, l[0]).rect(0, 0, 20, 5, l[1]).rect(0, 0, 20, 1, l[2]); [p.px(x, 2, l[3]) for x in range(3, 15, 2)]; p.rect(16, 2, 2, 1, FIXED['r']); [p.rect(x + 1, y, 4, 5, IRON[4]).rect(x, y + 1, 6, 3, IRON[4]).rect(x + 1, y + 1, 4, 3, IRON[2]).rect(x + 2, y + 2, 2, 1, l[3]) for x in (3, 11) for y in (7, 14)]; return p
# ------- 15 on the corner, up to 18 x 18
def radio(l): return Piece(16, 12).line(12, 0, 9, 4, IRON[4]).rect(0, 4, 16, 8, l[1]).rect(0, 4, 16, 1, l[2]).rect(2, 6, 5, 5, l[0]).rect(3, 7, 3, 3, IRON[4]).rect(9, 6, 5, 2, WARM[3]).px(9, 10, l[3]).px(12, 10, l[3])
def boombox(l): p = Piece(18, 11).rect(3, 0, 12, 1, l[2]).rect(3, 0, 1, 3, l[2]).rect(14, 0, 1, 3, l[2]).rect(0, 3, 18, 8, l[1]).rect(0, 3, 18, 1, l[3]).rect(7, 5, 4, 3, IRON[1]).rect(7, 9, 4, 1, l[3]); [p.rect(x, 5, 5, 5, IRON[0]).rect(x + 1, 6, 3, 3, IRON[3]).px(x + 2, 7, l[3]) for x in (1, 12)]; return p
def tv(l): return Piece(17, 15).line(8, 4, 4, 0, IRON[4]).line(8, 4, 12, 0, IRON[4]).rect(0, 4, 17, 11, l[1]).rect(0, 4, 17, 1, l[2]).rect(2, 6, 10, 7, (70, 110, 150)).rect(4, 8, 3, 5, (30, 44, 66)).rect(8, 9, 3, 4, (30, 44, 66)).px(14, 7, l[3]).px(14, 9, l[3])
def chess(l): p = Piece(18, 10).rect(0, 7, 18, 3, l[1]); [p.rect(x, 7, 2, 1, l[3]) for x in range(0, 18, 4)]; [stamp(p, r, x, 7 - len(r), L[c]) for x, r, c in ((1, ['.2.', '222', '.2.', '222'], 'White'), (5, ['2.2', '222', '.2.', '.2.', '222'], 'White'), (10, ['.2.', '222', '.2.', '.2.', '.2.', '222'], 'Black'), (14, ['22.', '222', '.22', '222'], 'Black'))]; return p
def aquarium(l, kind='Fish'):
    p = Piece(18, 13).rect(0, 0, 18, 13, l[1]).rect(1, 1, 16, 11, (40, 96, 130)).rect(1, 1, 16, 1, (110, 170, 200)).rect(1, 10, 16, 2, (190, 160, 100))
    if kind == 'Piranhas': [stamp(p, ['.rrr.r', 'kwrrrr', '.rrr.r'], x, y) for x, y in ((2, 3), (9, 6))]
    elif kind == 'Snake': p.rect(1, 1, 16, 9, (60, 50, 40)); stamp(p, ['..........gg..', '.........gkg..', '.gggg...gg..r.', 'gg..ggggg.....', 'ggggggggggg...'], 2, 5)
    else: p.rect(5, 4, 3, 2, FIXED['o']).px(4, 4, FIXED['o']).rect(11, 6, 3, 2, FIXED['y']).px(14, 7, FIXED['y']).rect(8, 7, 1, 3, FIXED['g'])
    return p
def still(l): return Piece(18, 17).rect(1, 5, 9, 8, l[1]).rect(2, 4, 7, 1, l[2]).rect(1, 5, 2, 8, l[2]).rect(4, 1, 3, 3, l[2]).line(7, 1, 14, 3, l[3]).line(14, 3, 14, 9, l[3]).rect(12, 10, 5, 7, (150, 190, 200)).rect(12, 13, 5, 4, (236, 226, 170)).rect(2, 13, 7, 1, IRON[4]).rect(3, 14, 5, 2, FIXED['o']).rect(4, 15, 3, 2, FIXED['y'])
def records(l): return Piece(18, 13).rect(0, 7, 18, 6, l[1]).rect(0, 7, 18, 1, l[2]).rect(1, 5, 12, 2, IRON[3]).rect(6, 5, 2, 1, FIXED['r']).line(15, 3, 11, 5, STEEL[4]).rect(15, 2, 2, 5, l[3]).rect(3, 9, 5, 3, l[0]).px(14, 10, l[3])
def tattoo(l): return art(['...........dd...', '..........d..d..', '......1111....d.', '.....122221...d.', '.....1iii1...d..', '......1ii11dd...', '.....i.1........', '....i...........', '...i....r..b..g.', '..k....rrrbbbggg', '.......rrrbbbggg', '.......rrrbbbggg'], l)
def lava(l): return Piece(9, 17).rect(3, 0, 3, 2, IRON[4]).rect(2, 2, 5, 4, l[0]).rect(1, 6, 7, 6, l[0]).rect(3, 3, 2, 2, l[2]).rect(4, 7, 3, 3, l[2]).rect(2, 10, 4, 2, l[2]).px(5, 7, l[3]).rect(2, 12, 5, 1, IRON[4]).rect(1, 13, 7, 4, IRON[3]).rect(1, 13, 7, 1, IRON[4])
def rat_cage(l): p = Piece(18, 14).rect(0, 1, 18, 1, l[2]).rect(7, 0, 4, 1, l[2]).rect(0, 12, 18, 2, l[1]); stamp(p, ['.........i...', '........ipi..', '..iiiiiiiiki.', '.iiiiiiiiiip.', 'p.iii..iii...'], 2, 7); [p.rect(x, 1, 1, 11, l[2]) for x in range(0, 18, 3)]; return p.rect(17, 1, 1, 11, l[2])
# ------- 16 bed frame, 46 wide. The mattress lies 15 above the floor
def bedframe(l): return Piece(44, 24).rect(0, 0, 2, 24, l[1]).rect(0, 0, 1, 24, l[2]).rect(42, 6, 2, 18, l[1]).rect(2, 14, 40, 2, l[1]).rect(2, 14, 40, 1, l[2])
def carved(l): return Piece(46, 24).rect(0, 0, 3, 24, l[1]).rect(0, 0, 3, 1, l[3]).rect(43, 5, 3, 19, l[1]).rect(43, 5, 3, 1, l[3]).rect(3, 13, 40, 4, l[1]).rect(3, 13, 40, 1, l[2]).rect(5, 15, 36, 1, l[0])
def racecar(l, fire=False):
    p = Piece(46, 20).rect(0, 9, 46, 7, l[1]).rect(0, 9, 46, 1, l[2]).rect(38, 6, 8, 3, l[1]).rect(0, 2, 2, 7, l[0]).rect(0, 2, 7, 1, l[2]).rect(44, 11, 2, 2, WARM[3])
    if fire: [p.line(40, y, 40 - n, y, FIXED[c]) for y, n, c in ((11, 22, 'r'), (12, 30, 'o'), (13, 25, 'y'), (14, 14, 'o'))]
    else: p.rect(4, 12, 34, 1, l[3])
    [p.rect(x, 13, 7, 7, IRON[1]).rect(x + 2, 15, 3, 3, IRON[4]) for x in (5, 33)]; return p
def bike_bed(l): p = Piece(46, 24).rect(4, 14, 34, 3, l[1]).rect(4, 14, 34, 1, l[2]).rect(0, 4, 2, 11, l[1]).line(37, 14, 43, 2, STEEL[4], 2).rect(39, 1, 5, 1, STEEL[4]).rect(42, 4, 3, 3, WARM[3]).rect(14, 17, 12, 4, STEEL[3]); [p.rect(14, y, 12, 1, STEEL[2]) for y in (18, 20)]; p.rect(4, 21, 14, 1, STEEL[4]); [p.rect(x + 2, 14, 6, 10, IRON[3]).rect(x, 16, 10, 6, IRON[3]).rect(x + 2, 16, 6, 6, IRON[1]).rect(x + 4, 18, 2, 2, l[3]) for x in (1, 36)]; return p
def coffin(l): p = Piece(46, 15).rect(0, 4, 46, 7, l[1]).rect(0, 4, 46, 1, l[2]).rect(3, 11, 40, 3, l[0]); [p.rect(x, 7, 5, 1, l[3]) for x in (6, 34)]; p.rect(22, 6, 1, 6, l[3]).rect(20, 8, 5, 1, l[3]); return p.rect(5, 14, 4, 1, l[1]).rect(37, 14, 4, 1, l[1])
def bone_bed(l): p = Piece(46, 24); [p.rect(x, y, 2, 24 - y, l[2]).rect(x - 1, y, 4, 2, l[3]).rect(x - 1, 22, 4, 2, l[3]) for x, y in ((1, 7), (43, 10))]; stamp(p, SKULL, 0, 0, bony(l)); p.rect(3, 14, 40, 2, l[2]); [p.rect(x, 16, 1, 3, l[1]) for x in range(6, 42, 4)]; return p
def fire_bed(c): p = bedframe(L['Black']); flames(p, 0, 0, 3, 24, c); flames(p, 41, 8, 3, 16, c); return flames(p, 2, 14, 40, 4, c)
# ------- 17 blanket, 40 x 11
def blanket(l, kind=None):
    p = Piece(40, 11).rect(0, 0, 40, 5, l[1]).rect(14, 0, 26, 9, l[1])
    if kind: pattern(p, kind, l, 0, 0, 40, 9)
    return p.rect(0, 0, 40, 1, l[2]).rect(13, 1, 1, 4, l[0]) if kind not in ('Zebra', 'Prison stripes', 'Racing') else p
# ------- 18 pillow, up to 12 x 8
def pillow(l, kind=None): p = Piece(11, 5).rect(0, 1, 11, 4, l[2]).rect(1, 0, 9, 1, l[3]).rect(0, 4, 11, 1, l[1]); return pattern(p, kind, l) if kind else p
def heart(l): return Piece(10, 7).rect(1, 0, 3, 2, l[2]).rect(6, 0, 3, 2, l[2]).rect(0, 1, 10, 3, l[2]).rect(2, 4, 6, 1, l[1]).rect(3, 5, 4, 1, l[1]).rect(4, 6, 2, 1, l[1]).px(2, 1, l[3])
def jacket(l): return Piece(11, 5).rect(0, 1, 11, 4, l[1]).rect(1, 0, 9, 1, l[2]).rect(3, 1, 1, 4, l[0]).rect(7, 1, 1, 4, l[0]).rect(5, 2, 1, 2, STEEL[4])
def skull_pillow(l): return art(['.3333333.', '333333333', '3kk333kk3', '3kk333kk3', '3333k3333', '.33k3k33.'], bony(l))
def cinder(l): return Piece(11, 5).rect(0, 0, 11, 5, l[1]).rect(0, 0, 11, 1, l[2]).rect(2, 2, 3, 2, l[0]).rect(6, 2, 3, 2, l[0])
def tusk(l): return art(['33.......33', '33322222333', '.332222233.', '33322222333', '33.......33'], l)
# ------- 19 on the bed, up to 16 x 9
def cat(l): p = Piece(15, 9).rect(3, 4, 10, 5, l[1]).rect(3, 4, 10, 1, l[2]).rect(0, 2, 5, 5, l[1]).px(0, 1, l[1]).px(4, 1, l[1]).px(1, 4, WARM[3]).px(3, 4, WARM[3]).line(13, 7, 14, 2, l[1]); [p.rect(x, 5, 1, 3, l[0]) for x in (7, 10)]; return p
def dog(l): return art(DOG, l)
def teddy(l): return art(['.1.....1.', '.1222221.', '.12k2k21.', '..22k22..', '.1111111.', '211222112', '.1122211.', '.1111111.', '222...222'], l)
def magazine(l, rows): p = Piece(14, 8).rect(0, 1, 14, 7, WHITE[4]).rect(0, 0, 7, 7, l[1]).rect(7, 0, 7, 7, l[2]).rect(7, 0, 1, 8, l[0]); [p.rect(9, y, 4, 1, l[3]) for y in (2, 4)]; return stamp(p, rows, 1, 1, l)
def pizza(l): return art(['22222222222222', '21111111111112', '21111rrrr11112', '22222222222222', '.nnnnnnnnnnnn.', 'nyyryyyryygyyn', 'nyryygyyyryyyn', '22222222222222'], l)
def cards(l):
    p = Piece(16, 9)
    for x, y, c in ((0, 2, 'r'), (4, 1, 'k'), (8, 2, 'r')): p.rect(x, y, 5, 7, IRON[2]).rect(x, y, 4, 7, FIXED['w']).rect(x + 1, y + 2, 2, 2, FIXED[c]).px(x + 1, y + 5, FIXED[c])
    [p.rect(12, y, 4, 1, l[1 + y % 2]) for y in range(4, 9)]; return p
def snake(l): return art(['......22......', '.....2k22.....', '...r.2222.....', '......122.....', '..22222122222.', '.2111111111122', '.1222222222221', '..11111111111.'], l)
def revolver(l): return art(['.iiiiiiiiii...', 'iiiiidddiiii..', '.....dddi111..', '......i..1111.', '..........111.'], l)
# ------- 20 under the bed, up to 32 x 7
def boots(l): p = Piece(16, 7); [p.rect(x, 0, 3, 5, l[1]).rect(x, 0, 3, 1, l[2]).rect(x, 4, 6, 2, l[1]).rect(x + 3, 4, 3, 1, l[2]).rect(x, 6, 6, 1, l[0]).px(x + 2, 2, l[3]) for x in (0, 8)]; return p
def suitcase(l): return Piece(20, 7).rect(0, 1, 20, 6, l[1]).rect(0, 1, 20, 1, l[2]).rect(8, 0, 4, 1, l[2]).rect(4, 1, 1, 6, l[0]).rect(15, 1, 1, 6, l[0]).rect(9, 3, 2, 2, l[3])
def guitar(l): return Piece(30, 7).rect(0, 1, 9, 6, l[1]).rect(1, 0, 7, 1, l[2]).rect(8, 1, 4, 5, l[1]).rect(3, 2, 3, 3, IRON[0]).rect(9, 3, 18, 1, l[0]).rect(9, 2, 18, 1, l[3]).rect(26, 2, 4, 3, l[2])
def axe(l, fire=False): p = art(['111..111.................i.i..', '.1111111................222222', '..1333111iiiiiiiiiiiiiii222222', '..1333111kkkkkkkkkkkkkkk222222', '.1111111................222222', '111..111.................i.i..'], l); return flames(p, 0, 0, 9, 6, 'roy', True) if fire else p
def tunnel(l): return Piece(20, 7).rect(1, 2, 18, 5, (6, 7, 10)).rect(3, 1, 14, 1, l[0]).rect(0, 5, 4, 2, l[1]).rect(16, 4, 4, 3, l[1]).px(17, 4, l[2]).rect(8, 3, 1, 4, FIXED['n']).rect(7, 2, 3, 1, FIXED['i'])
def eyes(l): p = Piece(24, 7).rect(1, 1, 22, 6, (6, 7, 10)).rect(3, 0, 18, 1, (6, 7, 10)); [p.rect(x, 2, 3, 2, l[2]).px(x + 1, 3, IRON[0]) for x in (6, 14)]; [p.px(x, 5 + x % 2, l[3]) for x in range(6, 18)]; return p
def loot(l): p = Piece(20, 7); [p.rect(x, y, 6, 3, l[1]).rect(x, y, 6, 1, l[2]).px(x + 1, y, l[3]) for x, y in ((0, 4), (7, 4), (14, 4), (3, 1), (10, 1))]; return p
def dumbbells(l): p = Piece(22, 6); [p.rect(x, 0, 2, 6, l[1]).rect(x + 2, 1, 1, 4, l[2]).rect(x + 3, 2, 3, 2, STEEL[4]).rect(x + 6, 1, 1, 4, l[2]).rect(x + 7, 0, 2, 6, l[1]) for x in (0, 12)]; return p
def skeleton(l): p = Piece(30, 7); stamp(p, ['.333...', '33333..', '3k3k3..', '33k33..', '.3k3...'], 0, 1, l); p.rect(6, 3, 13, 1, l[2]); [p.rect(x, 1, 1, 5, l[2]) for x in (8, 10, 12, 14)]; p.rect(18, 2, 2, 3, l[2]).rect(20, 2, 9, 1, l[3]).rect(20, 5, 9, 1, l[3]).rect(28, 1, 1, 2, l[3]).rect(28, 4, 1, 2, l[3]); return p
# ------- 21 floor, up to 56 x 6
def rug(l, kind=None):
    p = Piece(54, 6).rect(2, 0, 50, 1, l[1]).rect(1, 1, 52, 4, l[1]).rect(0, 5, 54, 1, l[0])
    if kind: pattern(p, kind, l, 1, 1 if kind != 'Flames' else 0, 52, 4 if kind != 'Flames' else 5)
    else: p.rect(4, 2, 46, 1, l[3]).rect(4, 3, 46, 1, l[2])
    [p.px(x, y, l[3]) for x in (0, 53) for y in (2, 4)]; return p
def skin(l, kind=None):
    p = Piece(54, 6).rect(8, 0, 34, 5, l[1]).rect(8, 0, 34, 1, l[2]).rect(2, 0, 8, 2, l[1]).rect(1, 4, 10, 2, l[1]).rect(34, 4, 8, 2, l[1])
    if kind: pattern(p, kind, l)
    p.rect(42, 0, 9, 6, l[2]).rect(50, 2, 4, 3, l[3]).px(53, 2, IRON[0]).px(47, 2, IRON[0]).px(48, 2, IRON[0]).rect(42, 0, 2, 2, l[0]); [p.px(x, 5, FIXED['w']) for x in (50, 52)]; return p
def drain(l): p = Piece(18, 5).rect(2, 0, 14, 5, l[1]).rect(0, 1, 18, 3, l[1]).rect(2, 0, 14, 1, l[2]); [p.rect(x, 1, 1, 3, IRON[0]) for x in range(3, 16, 2)]; return p
def chalk(l): return Piece(44, 6).rect(1, 1, 6, 1, l[2]).rect(1, 4, 6, 1, l[2]).rect(0, 2, 1, 2, l[2]).line(7, 1, 12, 0, l[2]).line(7, 4, 12, 5, l[2]).rect(12, 0, 12, 1, l[2]).rect(12, 5, 8, 1, l[2]).line(24, 0, 28, 1, l[2]).rect(28, 1, 14, 1, l[2]).rect(20, 4, 20, 1, l[2]).rect(30, 2, 12, 1, l[1]).rect(42, 0, 1, 3, l[2]).rect(40, 3, 1, 2, l[2])
def stain(l): return Piece(34, 6).rect(8, 0, 16, 6, l[1]).rect(3, 1, 26, 4, l[1]).rect(1, 2, 6, 2, l[1]).rect(10, 1, 9, 1, l[2]).rect(31, 3, 2, 1, l[1]).rect(0, 5, 2, 1, l[1]).px(26, 0, l[1])
def ritual(l):
    p = Piece(50, 6); p.rect(8, 0, 34, 1, l[2]).rect(8, 5, 34, 1, l[2]).rect(4, 1, 4, 1, l[2]).rect(42, 1, 4, 1, l[2]).rect(4, 4, 4, 1, l[2]).rect(42, 4, 4, 1, l[2]).rect(3, 2, 1, 2, l[2]).rect(46, 2, 1, 2, l[2])
    p.line(8, 1, 36, 4, l[1]).line(41, 1, 13, 4, l[1]).line(7, 3, 42, 3, l[1]); [p.rect(x, 2, 2, 4, WHITE[4]).px(x, 1, FIXED['y']).px(x, 0, FIXED['o']) for x in (0, 14, 34, 48)]; return p
def tyres(l): p = Piece(54, 6); [p.px(x, y + int(round(np.sin(x * .09))), l[1 if (x + k) % 2 else 0]) for y in (1, 4) for k in (0, 1) for x in range(54)]; return p

def posters(rows, names, y=4, t='', extra=None): return [(n, poster(rows, L[n], y, t, extra)) for n in names.split()]


HOT = [('Red', 'roy'), ('Blue', 'ubc'), ('Green', 'ggy'), ('Pink', 'upw')]
EYE, HAND, BRAIN = ['.wwww.', 'wwbbww', 'wwkbww', '.wwww.', '..rr..'], ['.s.s..', '.s.ss.', 's.sss.', 'ssssss', '.ssss.', '..ww..'], ['.pppp.', 'ppmppp', 'pmppmp', 'pppmpp', '..pp..']
SLOTS = [   # number, name, what it needs, items with their variants
    (1, 'Ceiling', '', [('Bulb', many(bulb, 'Gold Red Green Blue Purple')), ('Caged lamp', many(caged, 'Steel Red Green Gold')), ('Lampshade', many(shade, 'Worn Orange Green Red Purple Gold')), ('Disco ball', many(disco, 'Steel Blue Pink Purple Gold')), ('Chandelier', many(chandelier, 'Steel Bone Red Purple Gold')), ('Fan', many(fan, 'Wood Steel Black Gold')), ('Paper lantern', many(lantern, 'Red Orange Blue Pink Toxic')), ('Meat hook', many(hook, 'Steel Black Gold')), ('Skull lamp', many(skull_lamp, 'Red Orange Blue Purple Toxic'))]),
    (2, 'Pipe', '', [('Laundry', many(laundry, 'Worn Orange Pink Black Blue')), ('String lights', [(n, lights(c)) for n, c in (('Mixed', 'rgby'), ('Warm', 'yo'), ('Red', 'r'), ('Blue', 'bc'), ('Pink', 'pu'))]), ('Pennants', many(pennants, 'Red Blue Green Purple Gold')), ('Chains', many(chains, 'Steel Black Red Gold')), ('Barbed wire', many(barbed, 'Steel Orange Toxic Gold')), ('Sneakers', many(sneakers, 'Red Blue Green Pink Gold')), ('Smuggled sausages', many(sausages, 'Red Wood Gold')), ('Bats', many(bats, 'Black Purple Red White'))]),
    (3, 'Window frame', '', [('Plain frame', many(framed, 'Steel Wood White Black Red Gold')), ('Curtains', many(curtains, 'Worn Red Green Blue Purple Gold') + [(k, curtains(L[c], k)) for k, c in (('Leopard', 'Orange'), ('Skulls', 'Black'), ('Flames', 'Black'))]), ('Blinds', many(blinds, 'Worn Wood White Red Gold')), ('Shutters', many(shutters, 'Wood Green Blue Black Gold')), ('Fire', [(n, fire_frame(c)) for n, c in HOT]), ('Bones', many(bone_frame, 'Bone Black Red Gold'))]),
    (4, 'Window view', 'needs 3', [
        ('Moon', [('Full', view(NIGHT, DUSK, DUSK, [], sun=(11, 2, FIXED['w']))), ('Blood moon', view((40, 10, 20), (70, 16, 26), (30, 8, 14), [], sun=(11, 2, FIXED['r']))), ('Green', view((12, 36, 30), (20, 56, 44), (10, 28, 24), [], sun=(11, 2, L['Toxic'][2])))]),
        ('City', [('Night', view(NIGHT, DUSK, DUSK, CITY)), ('Sunrise', view((120, 90, 150), (240, 150, 110), (240, 180, 120), CITY)), ('On fire', flames(view((60, 16, 16), (190, 70, 30), (236, 120, 40), CITY), 0, 9, 18, 5))]),
        ('Beach', [('Sunset', view((244, 150, 84), (60, 130, 170), (226, 196, 130), PALM, sun=(10, 1, FIXED['y']))), ('Day', view((120, 190, 230), (50, 140, 190), (236, 212, 150), PALM, sun=(10, 1, FIXED['y']))), ('Night', view(NIGHT, (30, 60, 100), (90, 86, 90), PALM, sun=(10, 1, FIXED['w'])))]),
        ('Graveyard', [('Night', view(NIGHT, DUSK, (36, 48, 40), GRAVES)), ('Fog', view((40, 60, 50), (70, 110, 80), (50, 80, 60), GRAVES)), ('Blood', view((50, 10, 18), (110, 24, 30), (50, 14, 18), GRAVES, sun=(11, 1, FIXED['r'])))]),
        ('Open road', [('Sunset', view((120, 50, 90), (240, 120, 70), (150, 80, 50), ROAD, sun=(7, 4, FIXED['y']))), ('Night', view(NIGHT, DUSK, (40, 40, 50), ROAD, sun=(11, 1, FIXED['w']))), ('Day', view((110, 180, 220), (170, 210, 220), (200, 160, 100), ROAD))]),
        ('Guard tower', [('Night', view(NIGHT, DUSK, DUSK, TOWER)), ('Alarm', view((70, 14, 20), (120, 24, 28), (60, 12, 16), TOWER)), ('Dawn', view((110, 90, 140), (230, 150, 120), (200, 130, 100), TOWER))]),
        ('Visitors', [('Night', view(NIGHT, DUSK, DUSK, UFO)), ('Purple', view((50, 20, 80), (90, 40, 120), (50, 20, 70), UFO))]),
        ('Volcano', [('Night', view((30, 16, 26), (80, 26, 26), (40, 14, 16), VOLCANO)), ('Ash', view((70, 66, 70), (110, 96, 92), (60, 50, 50), VOLCANO))]),
        ('Boarded up', many(boards, 'Wood Worn Steel Gold'))]),
    (5, 'Big wall', '', [('Skull', posters(SKULL, 'Red Purple Black Toxic Gold', 5)), ('Burning skull', [(n, poster(SKULL, L['Bone'], 9, '', lambda p, c=c: flames(p, 1, 2, 13, 18, c), L['Black'])) for n, c in HOT]), ('Summer girl', posters(GIRL, 'Blue Pink Purple Green', 4)), ('Biker girl', posters(BIKER, 'Red Orange Purple Blue', 4)), ('Muscle man', posters(MUSCLE, 'Blue Red Gold Pink', 4)), ('Firefighter', posters(FIREMAN, 'Black Red Blue', 4)), ('Motorcycle', [(n, poster(BIKE, L[n], 3, 'HOG', None, L['Bone' if n == 'Black' else 'Black'])) for n in ('Red', 'Orange', 'Blue', 'Gold', 'Black')]), ('Mad dog', posters(BULLDOG, 'Red Blue Purple Gold', 4)), ('Metal band', posters(BAND, 'Red Purple Orange Toxic', 2, '', lambda p: flames(p, 1, 11, 13, 9))), ('Reaper', posters(REAPER, 'Red Steel Purple Toxic', 4)), ('Wanted', [(n, wanted(L[c], t)) for n, c, t in (('Bad', 'Orange', 'DEAD'), ('Rat', 'Steel', 'RAT'), ('Reward', 'Red', 'CASH'))]), ('Painting', [(k, painting(L['Gold'], k)) for k in ('Warden', 'King', 'Sea', 'Rat')])]),
    (6, 'Small wall', '', [('Photos', many(photos, 'Green Red Blue Purple')), ('Clock', many(clock, 'Steel Wood Red Gold')), ('Antlers', many(antlers, 'Worn Wood Black Blue Gold')), ('Mounted rat', many(mounted_rat, 'Wood Black Red Gold')), ('Dartboard', many(darts, 'Steel Green Red Gold')), ('Calendar', many(calendar, 'Red Blue Pink Black')), ('Crossed knives', many(knives, 'Wood Black Red Gold')), ('Boxing gloves', many(gloves, 'Red Blue Black Gold')), ('License plate', [(c, plate(L[c], t)) for c, t in (('White', '666'), ('Gold', 'HOG'), ('Blue', 'BAD'), ('Red', 'RUN'))]), ('Bike wheel', many(wheel, 'Steel Red Blue Gold'))]),
    (7, 'Shelf', '', [('Plank', many(plank, 'Wood Worn Black Red Gold')), ('Box', many(box_shelf, 'Wood Worn Steel Gold')), ('Metal', many(metal_shelf, 'Steel Black Orange Gold')), ('Glass', many(glass_shelf, 'Blue Green Purple Pink')), ('Skateboard', many(skateboard, 'Red Blue Toxic Purple Gold')), ('Bone', many(bone_shelf, 'Bone Black Red Gold'))]),
    (8, 'On the shelf', 'needs 7', [('Books', many(books, 'Red Green Blue Purple Gold')), ('Skull', many(skull, 'Bone Black Red Toxic Gold')), ('Cactus', many(cactus, 'Orange Blue Pink Gold')), ('Trophy', many(trophy, 'Steel Orange Gold')), ('Candles', many(candles, 'Bone Red Black Purple')), ('Bottles', many(bottles, 'Green Wood Blue Purple')), ('Model bike', many(bike, 'Red Orange Blue Black Gold')), ('Jar', [(n, jar(L[c], r)) for n, r, c in (('Eye', EYE, 'Toxic'), ('Hand', HAND, 'Green'), ('Brain', BRAIN, 'Blue'))]), ('Rat', many(rat, 'Steel Wood White Gold')), ('Piggy bank', many(pig, 'Pink Blue Black Gold'))]),
    (9, 'Writing', '', [('Tally marks', many(tally, 'Worn White Red Gold')), ('Sprayed skull', many(spray, 'Red Toxic Blue Purple Gold')), ('Words', [(a + ' ' + b, names(L[c], a, b)) for a, b, c in (('HELL', 'YES', 'Red'), ('MOM', 'DAD', 'Blue'), ('FREE', 'ME', 'White'), ('BAD', 'DOG', 'Orange'))]), ('Sprayed fire', [(n, wall_fire(c)) for n, c in HOT]), ('Stabbed heart', many(heart_knife, 'Red Pink Black Purple')), ('Crown', many(crown, 'Red White Purple Gold')), ('Big crack', [('Plain', crack(((10, 11, 14), 0, (70, 74, 84)))), ('Glowing red', crack((FIXED['r'], 0, FIXED['y']))), ('Glowing green', crack((L['Toxic'][1], 0, L['Toxic'][3])))])]),
    (10, 'Mirror', '', [('Mirror', many(mirror, 'Wood Steel Black Gold')), ('Cracked', many(cracked, 'Steel Wood Red')), ('Medicine cabinet', many(cabinet, 'White Steel Green Gold')), ('Round', many(round_mirror, 'Wood Red Blue Gold')), ('Heart', many(heart_mirror, 'Red Pink Purple Gold')), ('Coffin', many(coffin_mirror, 'Black Wood Purple Gold'))]),
    (11, 'Sink', '', [('Sink', many(sink, 'White Steel Pink Black Gold')), ('Bucket', many(sink_bucket, 'Steel Red Blue')), ('Marble', many(marble, 'White Black Green Pink')), ('Oil drum', many(drum_sink, 'Red Blue Toxic Black')), ('Skull', many(skull_sink, 'Bone Black Red Gold'))]),
    (12, 'Toilet', '', [('Toilet', many(toilet, 'White Steel Pink Black Gold')), ('Bucket', many(bucket, 'Steel Red Blue Gold')), ('Throne', many(throne, 'Steel Black Purple Gold')), ('Electric chair', many(old_sparky, 'Wood Black Gold')), ('Outhouse', many(outhouse, 'Wood Red Green'))]),
    (13, 'Paper', '', [('Roll', many(paper, 'White Pink Blue Gold')), ('Newspaper', many(news, 'White Worn Pink')), ('Money', many(money, 'Green Purple Gold')), ('Sandpaper', many(sandpaper, 'Wood Red Black')), ('Barbed wire', many(wire_roll, 'Steel Orange Gold'))]),
    (14, 'Corner', '', [('Crate', many(crate, 'Wood Worn Green Red Gold')), ('Table', many(table, 'Wood Steel Black Red Gold')), ('Fridge', many(fridge, 'White Black Red Gold') + [('Flames', fridge(L['Black'], 'Flames')), ('Skull', fridge(L['Red'], SKULL))]), ('Safe', many(safe, 'Steel Green Black Gold')), ('Weight bench', many(bench, 'Black Red Blue Gold')), ('Oil drum', many(drum, 'Red Blue Toxic Black') + [('Flames', drum(L['Black'], True))]), ('Tool chest', many(tools, 'Red Blue Black Gold')), ('Guitar amp', many(amp, 'Black Red Purple Gold'))]),
    (15, 'On the corner', 'needs 14', [('Radio', many(radio, 'Steel Wood Red Green Black Gold')), ('Boombox', many(boombox, 'Steel Red Pink Blue Gold')), ('TV', many(tv, 'Wood Steel Red Black Gold')), ('Chess board', many(chess, 'Wood Steel Red Gold')), ('Tank', [(k, aquarium(L[c], k.split()[0])) for k, c in (('Fish', 'Steel'), ('Piranhas', 'Black'), ('Snake', 'Wood'), ('Piranhas in gold', 'Gold'))]), ('Moonshine still', many(still, 'Orange Steel Toxic Gold')), ('Record player', many(records, 'Wood Red Black Gold')), ('Tattoo machine', many(tattoo, 'Steel Red Purple Gold')), ('Lava lamp', many(lava, 'Red Orange Blue Purple Toxic')), ('Rat cage', many(rat_cage, 'Steel Red Gold'))]),
    (16, 'Bed frame', '', [('Plain', many(bedframe, 'Steel Wood Black Red Gold')), ('Carved', many(carved, 'Wood White Black Gold')), ('Race car', many(racecar, 'Red Blue Toxic Gold') + [('Black with flames', racecar(L['Black'], True))]), ('Motorcycle', many(bike_bed, 'Red Orange Black Gold')), ('Coffin', many(coffin, 'Wood Black Red Gold')), ('Bones', many(bone_bed, 'Bone Black Red Gold')), ('Fire', [(n, fire_bed(c)) for n, c in HOT])]),
    (17, 'Blanket', '', [('Plain', many(blanket, 'Worn Green Blue Red Purple Black Gold')), ('Patterns', [(k, blanket(L[c], k)) for k, c in (('Checks', 'Blue'), ('Plaid', 'Red'), ('Patches', 'Green'), ('Camo', 'Green'), ('Prison stripes', 'White'), ('Racing', 'White'), ('Cash', 'Green'), ('Eight balls', 'Green'))]), ('Animal', [('Leopard', blanket(L['Orange'], 'Leopard')), ('Purple leopard', blanket(L['Purple'], 'Leopard')), ('Tiger', blanket(L['Orange'], 'Tiger')), ('White tiger', blanket(L['White'], 'Tiger')), ('Zebra', blanket(L['White'], 'Zebra'))]), ('Hardcore', [(k, blanket(L[c], k)) for k, c in (('Flames', 'Black'), ('Skulls', 'Black'), ('Bones', 'Red'), ('Lightning', 'Purple'), ('Crosses', 'Black'), ('Web', 'Black'), ('Blood', 'White'))]), ('Soft', [(k, blanket(L[c], k)) for k, c in (('Hearts', 'Pink'), ('Stars', 'Blue'))])]),
    (18, 'Pillow', '', [('Pillow', many(pillow, 'Worn White Red Blue Gold') + [(k, pillow(L[c], k)) for k, c in (('Leopard', 'Orange'), ('Tiger', 'Orange'), ('Flames', 'Black'))]), ('Heart', many(heart, 'Red Pink Purple Black Gold')), ('Rolled jacket', many(jacket, 'Black Wood Orange Blue')), ('Skull', many(skull_pillow, 'Bone Black Red Gold')), ('Cinder block', many(cinder, 'Steel Red Gold')), ('Bone', many(tusk, 'Bone Pink Black Gold'))]),
    (19, 'On the bed', '', [('Cat', many(cat, 'Orange Black Worn White Gold')), ('Mad dog', many(dog, 'Wood Steel Worn White Gold')), ('Teddy', many(teddy, 'Wood Pink Steel Purple Gold')), ('Snake', many(snake, 'Green Red Purple Gold')), ('Magazine', [(n, magazine(L[c], r)) for n, c, r in (('Dogs', 'Green', ['n..n.', 'nnnn.', 'nknk.', '.nn..']), ('Muscles', 'Blue', ['s.s.s', 'sswss', '..w..', '..k..']), ('Bikes', 'Red', ['...i.', '.yyy.', 'kk.kk', 'kk.kk']))]), ('Pizza', many(pizza, 'Worn Red White')), ('Poker', many(cards, 'Green Red Gold')), ('Revolver', many(revolver, 'Wood Black Bone Gold'))]),
    (20, 'Under the bed', '', [('Boots', many(boots, 'Black Wood Red Gold')), ('Suitcase', many(suitcase, 'Wood Steel Red Gold')), ('Acoustic guitar', many(guitar, 'Wood Black Red Blue')), ('Electric guitar', many(axe, 'Red Black Purple Gold') + [('Flames', axe(L['Black'], True))]), ('Escape tunnel', many(tunnel, 'Worn Steel Gold')), ('Something alive', many(eyes, 'Gold Red Toxic Blue')), ('Bars of loot', many(loot, 'Steel Toxic Gold')), ('Dumbbells', many(dumbbells, 'Black Red Blue Gold')), ('Skeleton', many(skeleton, 'Bone Steel Red Gold'))]),
    (21, 'Floor', '', [('Rug', many(rug, 'Red Green Blue Purple Black Gold')), ('Patterned rug', [(k, rug(L[c], k)) for k, c in (('Persian', 'Red'), ('Checks', 'Green'), ('Plaid', 'Blue'), ('Racing', 'White'), ('Camo', 'Green'), ('Prison stripes', 'White'))]), ('Animal rug', [(k, rug(L[c], k)) for k, c in (('Leopard', 'Orange'), ('Tiger', 'Orange'), ('Zebra', 'White'))]), ('Hardcore rug', [(k, rug(L[c], k)) for k, c in (('Flames', 'Black'), ('Skulls', 'Black'), ('Bones', 'Red'), ('Lightning', 'Purple'), ('Cash', 'Green'))]), ('Bear skin', many(skin, 'Wood White Black')), ('Tiger skin', [('Tiger', skin(L['Orange'], 'Tiger')), ('White tiger', skin(L['White'], 'Tiger')), ('Leopard', skin(L['Gold'], 'Leopard'))]), ('Ritual', many(ritual, 'Red White Purple Toxic')), ('Chalk outline', many(chalk, 'White Red Gold')), ('Stain', many(stain, 'Red Toxic Purple Black')), ('Tyre marks', many(tyres, 'Black Red Toxic')), ('Drain', many(drain, 'Steel Orange Gold'))]),
]
