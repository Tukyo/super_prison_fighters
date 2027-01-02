"""The guns, and what gets thrown, drawn at game size and pointing right. One letter is one pixel. Writes two sheets next to where it runs."""
import os
import sys
import numpy as np
from PIL import Image, ImageDraw, ImageFont

HERE = os.path.dirname(os.path.abspath(__file__))
for folder in ('Prisoner', 'Arena', 'Inventory', 'Font', 'Cell'): sys.path.insert(0, os.path.join(HERE, '..', folder))
import prisoner as P, parts2 as Q

H = lambda s: tuple(int(s[i:i + 2], 16) for i in (0, 2, 4))
COLORS = {k: H(v) for k, v in dict(
    k='14161c', d='2a2e38', m='474d5b', l='7f8899', h='aab4c4',  # Steel
    a='4a2412', b='7a3d1c', c='a65a2a',                          # Wood
    g='1a1512', G='3f342b', q='544639',                          # Grips
    n='1d2b16', N='35502a', e='55783c', E='86a85c',              # Green
    y='6e4716', Y='c08a30', Z='f2c75c',                          # Brass
    o='b8330f', O='ff7a1e', F='ffd257', r='8a8272', R='cfc6ae').items()}

GUNS = {
    'SMG': ['...l.......l...',
            '..hhhhhhhhhhl..',
            'kdmmmmmmmmmmlll',
            'k.ddmmmmddddd..',
            'k....GGg.......',
            'k....qGg.......',
            '.....lmm.......',
            '.....lmm.......'],
    'AK': ['.......l............l...',
           'ccccc.hhhhhhhcccclllllll',
           'bbbbbbmmmmmmmbbbbmmddd..',
           'aabbbbmmdmmmmaaaa.......',
           'aaa....Gg.lm............',
           '.......qg.lmm...........',
           '......Ggg..lmm..........',
           '............lmm.........'],
    'Shotgun': ['......................l.',
                '......hhhhhhllllllllllll',
                'cccccbmmmmmmmmmmmmmmmmm.',
                'bbbbbbmmddmdccccccdddd..',
                'aabbbb.g...bbbbbb.......',
                'aaa....g................'],
    'Sniper': ['........ll....lll..............',
               '........mmllllmmm..............',
               '..........mmmm..............hhh',
               '.ccccccbhhhhhhhhhhlllllllllllll',
               'cccccccbmmmhmmmmccccccc.....ddd',
               'bbbbbbbbGGdh.lm.bbbbbb.........',
               'aaabbb..Gg...lm................',
               'aaa....qGg...lm................'],
    'Minigun': ['.......hhhhhhhhh...............',
                '.......l.......l...............',
                '.......l.......l...............',
                '....dlllllllllllmhm........hm..',
                '..dmmmmmmmmmmmmmmhmhhhhhhhhhmhh',
                '.kdmllmmmmmmmmmmmhmddddddddhmdd',
                '.kdmlddmmdmdmdmmmhmllllllllhmll',
                '.kdmlddmmmmmmmmmmhmddddddddhmdd',
                '..dmmmmmmmmmmmmmmhmmmmmmmmmhmmm',
                '...dddddddddddddmhm........hm..',
                '......qGg.eNNNNNYZ.............',
                '......qGg.eNNNNNyY.............',
                '......qGg.nnnnnn...............'],
    'RPG': ['.............l.................',
            '............dmd......nNNN......',
            'kl..........ldl....nNNEEENn....',
            'klllhhhcccccchhhhhhEEEEEEEENn..',
            'kmmmmmmbbbbbbmmmmmmeeeeeeeeNNkk',
            'kd.....aaaaaa.d..d.nNNeeeNn....',
            '............qG.qG....nnnn......',
            '...........qGg.Gg..............'],
    'Rocket': ['N.........nNNN......',
              'nN.......NNEEENn....',
              '.nmlllllhEEEEEEENn..',
              '.ndmmmmmmeeeeeeeNNkk',
              'nN.......NNeeeNn....',
              'N.........nnnn......'],
    'Grenade': ['.lhh.', '.mml.', 'nNeN.', 'NEeNn', 'NeeNn', '.nNn.'],
    'Molotov': ['..F.', '.OF.', '.oO.', '.Rr.', '.ee.', 'NEeN', 'NEeN', 'NeeN', 'nNNn'],
}
# Example paint: old letters, new colors dark to light
METAL = 'dmlh'; WOOD = 'abcc'; GRIP = 'gGqq'
GOLD = ('6a4410', 'b07a1c', 'e8b434', 'fff0a0'); BLACK = ('101014', '1c1c22', '2e2e36', '4e4e5a'); RED = ('4a0c10', '861a1c', 'c4302a', 'ec5c48'); WHITE = ('8e8c88', 'c0beb8', 'e4e2dc', 'ffffff'); BLUE = ('10224a', '1e4486', '3070c4', '5ea0ee')
PAINTED = {'SMG': ((METAL, WHITE), (GRIP, RED)), 'AK': ((METAL, GOLD), (WOOD, BLACK), (GRIP, BLACK)), 'Shotgun': ((METAL, BLACK), (WOOD, RED)), 'Sniper': ((METAL, WHITE), (WOOD, BLUE)), 'Minigun': ((METAL, GOLD),), 'RPG': ((METAL, BLACK), ('nNeE', RED), (WOOD, WHITE))}


def art(name, paints=()):
    rows = GUNS[name]; out = np.zeros((len(rows), len(rows[0]), 4), np.uint8)
    colors = dict(COLORS)
    for old, new in paints:
        for letter, color in zip(old, new): colors[letter] = H(color)
    for y, row in enumerate(rows):
        assert len(row) == len(rows[0]), (name, y, len(row))
        for x, letter in enumerate(row):
            if letter != '.': out[y, x] = (*colors[letter], 255)
    return out


# For the game: where each gun lies on a body's canvas (its first column), the row that is the barrel, and which part a pixel belongs to
STEEL, WOODS, GRIPS, GREENS, BRASSES = 'kdmlh', 'abc', 'gGq', 'nNeE', 'yYZ'
SHADES = dict(k=0, d=0, m=1, l=2, h=3, a=0, b=1, c=2, g=0, G=1, q=2, n=0, N=1, e=2, E=3, y=0, Y=1, Z=2)
BUILT = {
    'AK': (10, 1, lambda x, y, c: 'Handle' if c in GRIPS else ('Stock' if x < 7 else 'Fore_End') if c in WOODS else 'Magazine' if y >= 4 else 'Frame'),
    'SMG': (18, 2, lambda x, y, c: 'Handle' if c in GRIPS else 'Magazine' if y >= 6 else 'Frame'),
    'Shotgun': (10, 1, lambda x, y, c: 'Stock' if c in GRIPS else ('Stock' if x < 7 else 'Fore_End') if c in WOODS else 'Frame'),
    'Sniper': (2, 3, lambda x, y, c: 'Scope' if y < 2 or y == 2 and x < 20 else 'Handle' if c in GRIPS else ('Stock' if x < 9 else 'Fore_End') if c in WOODS else 'Slide' if x == 11 and y > 3 else 'Magazine' if y > 4 and 12 < x < 16 else 'Frame'),
    'Minigun': (3, 6, lambda x, y, c: 'Handle' if y < 3 or c in GRIPS else 'Magazine' if y >= 10 else 'Barrel' if x > 18 else 'Frame'),
    'RPG': (1, 3, lambda x, y, c: 'Head' if x > 18 else 'Handle' if c in GRIPS else 'Stock' if c in WOODS else 'Frame'),
    'Rocket': (7, 3, lambda x, y, c: 'Head'),
}
BEHIND = {'Sniper': {(11, 4): 'm'}}  # What shows once a part moved away


def icons():
    from inventory import ak, ST, WOOD, GRIP
    from prison import Piece
    s = Piece(28, 16); s.rect(3, 1, 20, 6, ST[2]).rect(3, 1, 20, 1, ST[4]).rect(3, 2, 20, 1, ST[3]).rect(3, 6, 20, 1, ST[1]).rect(23, 3, 5, 2, ST[3]).rect(23, 4, 5, 1, ST[1]).rect(5, 0, 1, 1, ST[3]).rect(20, 0, 1, 1, ST[3])
    s.rect(12, 3, 5, 2, ST[0]).rect(0, 2, 1, 8, ST[0]).rect(0, 2, 3, 1, ST[1]).rect(10, 7, 5, 5, GRIP[1]).rect(11, 7, 1, 5, GRIP[2]).rect(14, 7, 1, 5, GRIP[0]).rect(11, 12, 3, 4, ST[2]).rect(11, 12, 1, 4, ST[3]).rect(15, 7, 3, 1, ST[1]).rect(17, 7, 1, 2, ST[1])
    g = Piece(44, 11); g.rect(13, 1, 31, 2, ST[3]).rect(13, 1, 31, 1, ST[4]).rect(13, 3, 29, 2, ST[2]).rect(13, 4, 29, 1, ST[1]).rect(11, 1, 11, 5, ST[2]).rect(11, 1, 11, 1, ST[4]).rect(14, 3, 5, 1, ST[0]).rect(42, 0, 1, 1, ST[3])
    g.rect(0, 4, 8, 5, WOOD[1]).rect(0, 4, 11, 1, WOOD[2]).rect(8, 4, 4, 3, WOOD[1]).rect(0, 8, 6, 2, WOOD[0]).rect(12, 6, 2, 3, WOOD[0]).rect(14, 6, 3, 1, ST[1]).rect(16, 6, 1, 2, ST[1]).rect(23, 4, 12, 4, WOOD[1]).rect(23, 4, 12, 1, WOOD[2]); [g.rect(x, 5, 1, 3, WOOD[0]) for x in (25, 28, 31, 34)]
    n = Piece(46, 14); n.rect(24, 4, 22, 2, ST[3]).rect(24, 4, 22, 1, ST[4]).rect(12, 4, 13, 4, ST[2]).rect(12, 4, 13, 1, ST[4]).rect(12, 7, 13, 1, ST[1]).rect(44, 3, 2, 4, ST[2])
    n.rect(10, 0, 14, 3, ST[1]).rect(10, 0, 14, 1, ST[3]).rect(9, 0, 2, 3, ST[0]).rect(23, 0, 2, 3, ST[0]).rect(13, 3, 2, 1, ST[2]).rect(20, 3, 2, 1, ST[2]).rect(18, 6, 4, 1, ST[4]).rect(21, 6, 1, 3, ST[3])
    n.rect(0, 6, 12, 1, WOOD[2]).rect(0, 7, 12, 2, WOOD[1]).rect(0, 9, 8, 2, WOOD[1]).rect(0, 11, 6, 2, WOOD[0]).rect(23, 6, 14, 3, WOOD[1]).rect(23, 6, 14, 1, WOOD[2]).rect(23, 9, 9, 1, WOOD[0]).rect(13, 8, 3, 5, GRIP[1]).rect(13, 8, 1, 5, GRIP[2]).rect(17, 8, 4, 4, ST[2]).rect(17, 8, 1, 4, ST[3])
    m = Piece(46, 17); GREEN, SHINE = (H('1d2b16'), H('35502a'), H('55783c')), (H('6e4716'), H('c08a30'), H('f2c75c'))
    m.rect(9, 0, 12, 2, ST[3]).rect(9, 0, 12, 1, ST[4]).rect(9, 2, 2, 2, ST[2]).rect(19, 2, 2, 2, ST[2]).rect(2, 4, 18, 10, ST[2]).rect(4, 4, 15, 1, ST[4]).rect(4, 13, 15, 1, ST[1]).rect(1, 6, 1, 6, ST[1]).rect(0, 8, 2, 2, ST[0]).rect(7, 8, 3, 3, ST[3]).rect(7, 10, 3, 1, ST[1]).rect(20, 3, 2, 12, ST[3]).rect(21, 3, 1, 12, ST[1])
    for y in (4, 8, 12): m.rect(22, y, 23, 2, ST[3]).rect(22, y, 23, 1, ST[4]).rect(22, y + 2, 21, 1, ST[1]).rect(45, y, 1, 2, ST[0])
    m.rect(41, 3, 2, 12, ST[2]).rect(5, 14, 9, 3, GREEN[1]).rect(5, 14, 9, 1, GREEN[2]).rect(5, 16, 9, 1, GREEN[0]).rect(14, 14, 3, 3, SHINE[1]).rect(14, 14, 3, 1, SHINE[2]).rect(14, 16, 3, 1, SHINE[0])
    r = Piece(46, 16); r.rect(0, 4, 2, 7, ST[0]).rect(2, 5, 28, 4, ST[2]).rect(2, 5, 28, 1, ST[4]).rect(2, 8, 28, 1, ST[1]).rect(2, 4, 3, 6, ST[2]).rect(2, 4, 3, 1, ST[3]).rect(9, 4, 11, 6, WOOD[1]).rect(9, 4, 11, 1, WOOD[2]).rect(9, 9, 11, 1, WOOD[0])
    r.rect(20, 3, 5, 2, ST[2]).rect(21, 1, 3, 2, ST[2]).rect(21, 0, 2, 1, ST[4]).rect(21, 1, 1, 2, ST[3]).rect(18, 10, 3, 5, GRIP[1]).rect(18, 10, 1, 5, GRIP[2]).rect(24, 9, 3, 5, GRIP[1]).rect(24, 9, 1, 5, GRIP[2])
    r.rect(30, 4, 2, 6, GREEN[1]).rect(32, 3, 2, 8, GREEN[1]).rect(34, 2, 5, 10, GREEN[1]).rect(39, 3, 2, 8, GREEN[1]).rect(41, 5, 2, 4, GREEN[1]).rect(31, 4, 9, 3, GREEN[2]).rect(34, 2, 5, 2, GREEN[2]).rect(32, 9, 8, 1, GREEN[0]).rect(34, 11, 5, 1, GREEN[0]).rect(43, 6, 3, 2, ST[0])
    return {'RPG': r.a, 'Minigun': m.a, 'Sniper': n.a, 'AK': ak().a, 'SMG': s.a, 'Shotgun': g.a}


def export(path):
    """PART|gun|part|x|y|w|h|pixels for the game, ICON|gun|w|h|colors|pixels for the sign. Both row by row from the bottom"""
    lines = []
    for name, (left, barrel, find) in BUILT.items():
        rows = GUNS[name]; parts = {}
        for y, row in enumerate(rows):
            for x, letter in enumerate(row):
                if letter == '.': continue
                color = next(i for i, kind in enumerate((STEEL, WOODS, GRIPS, GREENS, BRASSES)) if letter in kind)
                parts.setdefault(find(x, y, letter), []).append((left + x, 35 + barrel - y, 1 + color * 4 + SHADES[letter]))
                if (x, y) in BEHIND.get(name, {}): parts['Frame'].append((left + x, 35 + barrel - y, 1 + SHADES[BEHIND[name][x, y]]))
        for part, cells in parts.items():
            x0, y0 = min(c[0] for c in cells), min(c[1] for c in cells); w, h = max(c[0] for c in cells) - x0 + 1, max(c[1] for c in cells) - y0 + 1
            grid = np.zeros((h, w), np.uint8)
            for x, y, value in cells: grid[y - y0, x - x0] = value
            lines.append('|'.join(map(str, ('PART', name, part, x0, y0, w, h, grid.tobytes().hex()))))
        if name == 'Minigun':  # The barrels half a turn later
            swap = {4: 3, 3: 2, 2: 3}; cells = [(x, y, swap.get(v, v)) for x, y, v in parts['Barrel'] if 33 <= y <= 37 and x not in (30, 31)]; x0 = min(c[0] for c in cells); w = max(c[0] for c in cells) - x0 + 1
            grid = np.zeros((5, w), np.uint8)
            for x, y, v in cells: grid[y - 33, x - x0] = v
            lines.append('|'.join(map(str, ('PART', name, 'Barrel_Open', x0, 33, w, 5, grid.tobytes().hex()))))
    for name, a in icons().items():
        flat = a[::-1].reshape(-1, 4); there = flat[:, 3] > 0; colors, index = np.unique(flat[there][:, :3], axis=0, return_inverse=True)
        pixels = np.zeros(len(flat), np.uint8); pixels[there] = index.reshape(-1) + 1
        lines.append('|'.join(('ICON', name, str(a.shape[1]), str(a.shape[0]), ''.join('%02x%02x%02x' % tuple(c) for c in colors), pixels.tobytes().hex())))
    open(path, 'w').write('\n'.join(lines))


def held(name, look, hand, paints=()):
    """In both hands. Hand is the column and row of the gun that lies in the front one."""
    body = np.pad(Q.build(**dict(dict(shirt='tank', shoe='combat', gun=False), **look)), ((2, 0), (0, 8), (0, 0))); base = body.copy()
    gun = art(name, paints); x0, y0 = P.OX + 11 - hand[0], P.HT - 3 - 31 + 2 - hand[1]
    for y in range(gun.shape[0]):
        for x in range(gun.shape[1]):
            if gun[y, x, 3] and 0 <= x0 + x < body.shape[1] and 0 <= y0 + y < body.shape[0]: body[y0 + y, x0 + x] = gun[y, x]
    hx, hy = P.OX + 11.4, P.HT - 3 - 30.2 + 2
    for y in range(body.shape[0]):
        for x in range(body.shape[1]):
            if (x + .5 - hx) ** 2 + (y + .5 - hy) ** 2 < 1.9 ** 2 and base[y, x, 3]: body[y, x] = base[y, x]
    return body


if __name__ == '__main__':
    export(os.path.join(HERE, '..', '..', 'Output', 'guns_export.txt'))
    font = lambda s: ImageFont.truetype('arialbd.ttf', s); BG, CARD = (30, 33, 42), (44, 48, 60)
    def paste(o, a, cx, cy, k): im = Image.fromarray(a); im = im.resize((im.width * k, im.height * k), 0); o.paste(im, (cx - im.width // 2, cy - im.height // 2), im)
    o = Image.new('RGB', (1500, 1290), BG); d = ImageDraw.Draw(o); notes = {'SMG': 'Light', 'AK': 'Heavy', 'Shotgun': 'Heavy', 'Sniper': 'Heavy', 'Minigun': 'Special', 'RPG': 'Special'}
    for i, name in enumerate(notes):
        y = 16 + i * 180; d.rectangle((16, y, 740, y + 168), fill=CARD); d.rectangle((756, y, 1484, y + 168), fill=CARD); d.text((28, y + 8), name, (255, 170, 70), font(24)); d.text((28, y + 138), notes[name], (150, 155, 170), font(16))
        paste(o, art(name), 400, y + 88, 15); paste(o, art(name, PAINTED[name]), 1120, y + 88, 15); d.text((768, y + 138), 'painted', (150, 155, 170), font(16))
    for i, name in enumerate(('Grenade', 'Molotov')): x = 16 + i * 370; d.rectangle((x, 1096, x + 354, 1274), fill=CARD); d.text((x + 12, 1104), name, (255, 170, 70), font(24)); paste(o, art(name), x + 200, 1188, 15)
    o.save('guns.png')
    men = [('SMG', dict(hair=3, hc='black', top='ripped', skin='pale'), (6, 4)), ('AK', dict(hair=0, hc='blue', top='zipped'), (14, 2)), ('Shotgun', dict(hair=None, top='down', skin='brown'), (14, 3)), ('Sniper', dict(hair=3, hc='black', top='zipped', suit='orange'), (14, 3)), ('Minigun', dict(hair=0, hc='green', top='ripped'), (7, 1)), ('RPG', dict(hair=None, top='zipped', skin='brown'), (9, 4))]
    K = 9; o = Image.new('RGB', (3 * 400 + 32, 2 * 520 + 20), BG); d = ImageDraw.Draw(o)
    for i, (name, look, hand) in enumerate(men):
        x, y = 16 + i % 3 * 400, 12 + i // 3 * 520; d.rectangle((x, y, x + 388, y + 508), fill=CARD); d.text((x + 12, y + 8), name, (255, 170, 70), font(24)); m = Image.fromarray(held(name, look, hand)); m = m.resize((m.width * K, m.height * K), 0); o.paste(m, (x + 8, y + 508 - m.height - 8), m)
    o.save('guns_held.png')
