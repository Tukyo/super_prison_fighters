# The pictures on the photos that Customize opens with: weapons, the cell and the cards. Run from the project folder, after looks.txt was exported
# from the real weapons (argument 1). Writes Tools/Output/customize_cards.txt: name|width|height|colors|pixels, row by row from the bottom
import sys
import numpy as np

W, H = 23, 32
weapons = {}
for line in open(sys.argv[1]):
    name, zone, paint, w, h, data = line.rstrip('\n').split('|')
    if zone == '-': weapons[name] = np.frombuffer(bytes.fromhex(data), np.uint8).reshape(int(h), int(w), 4)


class Picture:
    def __init__(self): self.a = np.zeros((H, W, 4), np.uint8)
    def rect(self, x, y, color, w=1, h=1):
        self.a[max(0, y):max(0, y + h), max(0, x):max(0, x + w)] = (*[int(c * .66) for c in color], 255); return self
    def put(self, art, x, y):
        for j in range(art.shape[0]):
            for i in range(art.shape[1]):
                if art[j, i, 3] and 0 <= x + i < W and 0 <= y + j < H: self.a[y + j, x + i] = art[j, i]
        return self


def draw_weapons():
    axe, katana = weapons['Fire_Axe'], weapons['Katana']
    return Picture().put(axe, 2, 4).put(katana, 16, 0)


def draw_cell():
    p = Picture().rect(0, 0, (40, 44, 54), W, H)
    for y in (7, 15, 23): p.rect(0, y, (30, 33, 42), W)
    for y, off in ((0, 5), (8, 12), (16, 5)):
        for x in (off, off + 13): p.rect(x, y, (30, 33, 42), 1, 7)
    for j in range(20): p.rect(W // 2 - 3 - j // 3, 2 + j, (62, 62, 62), 6 + 2 * (j // 3))  # The lamp's light
    p.rect(W // 2 - 3, 0, (122, 130, 146), 6).rect(W // 2 - 2, 1, (255, 226, 160), 4)
    p.rect(0, H - 5, (58, 64, 78), W, 5).rect(0, H - 5, (88, 96, 112), W)
    p.rect(9, H - 13, (122, 130, 146), 1, 9).rect(22, H - 11, (122, 130, 146), 1, 7)
    p.rect(10, H - 10, (158, 134, 100), 12, 3).rect(10, H - 11, (212, 198, 166), 4, 2).rect(10, H - 7, (98, 106, 122), 12)
    return p.rect(1, H - 9, (182, 178, 170), 5, 2).rect(2, H - 7, (146, 142, 136), 3, 3).rect(5, H - 14, (182, 178, 170), 2, 7)


def draw_cards():
    p = Picture()
    for x, y, tape in ((1, 11, (70, 160, 84)), (5, 8, (206, 58, 48)), (10, 4, (150, 84, 206))):
        p.rect(x + 1, y + 1, (20, 22, 28), 12, 18).rect(x, y, tape, 12, 18).rect(x + 1, y + 1, (236, 230, 210), 10, 16)
        for j in (4, 7, 10, 13): p.rect(x + 1, y + j, (186, 204, 224), 10)
    x, y, ink = 10, 4, (44, 44, 54)  # A stick man with a knife
    return p.rect(x + 4, y + 3, ink, 3, 3).rect(x + 5, y + 6, ink, 1, 4).rect(x + 3, y + 7, ink, 6).rect(x + 4, y + 10, ink, 1, 3).rect(x + 6, y + 10, ink, 1, 3).rect(x + 8, y + 4, (206, 58, 48), 1, 3)


lines = []
for name, picture in (('Customize_Weapons', draw_weapons()), ('Customize_Cell', draw_cell()), ('Customize_Cards', draw_cards())):
    flat = picture.a[::-1].reshape(-1, 4); there = flat[:, 3] > 0
    colors, index = np.unique(flat[there][:, :3], axis=0, return_inverse=True); pixels = np.zeros(W * H, np.uint8); pixels[there] = index.reshape(-1) + 1
    lines.append('|'.join((name, str(W), str(H), ''.join('%02x%02x%02x' % tuple(c) for c in colors), pixels.tobytes().hex())))
open('Tools/Output/customize_cards.txt', 'w').write('\n'.join(lines))
