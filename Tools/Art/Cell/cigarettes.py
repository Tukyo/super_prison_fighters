# The money in your cell: loose cigarettes, a pack and a carton, as arena pieces. Run from the project folder
import numpy as np

COLORS = {
    'W': 'f4ecd8', 'w': 'cfc6b2', 'g': 'a39a8a',                 # Paper
    'O': 'd8934a', 'o': 'a5662f',                                # Filter
    'R': 'b8323a', 'r': '8a222e', 'd': '5c1622', 'H': 'd8565a',  # Print
    'S': 'c4c8cc', 's': '8a9098', 'Y': 'd8a83c',                 # Foil and gold
}

DRAWINGS = {
    'Cigarette_Flat': ['OWWW'],
    'Cigarette_Shaded': ['owww'],
    'Cigarette_Slanted': ['..WW',
                          'OW..'],
    'Cigarette_Pack': ['SsSs',
                       'HRRr',
                       'RYRr',
                       'WWWg',
                       'wwwg'],
    'Cigarette_Carton': ['HHHHHHHHr',
                         'WWYWWWWWg',
                         'rrrrrrrrd'],
}
# In front of the furniture, but behind the blur of Customize (-53)
ORDERS = {'Cigarette_Flat': -54, 'Cigarette_Shaded': -54, 'Cigarette_Slanted': -54, 'Cigarette_Pack': -55, 'Cigarette_Carton': -56}

lines = []
for name, rows in DRAWINGS.items():
    used = sorted(set(''.join(rows)) - {'.'})
    pixels = np.array([[0 if c == '.' else 1 + used.index(c) for c in row] for row in rows], np.uint8)
    lines.append('|'.join(map(str, (name, pixels.shape[1], pixels.shape[0], ORDERS[name], ''.join(COLORS[c] for c in used), pixels[::-1].tobytes().hex()))))
open('Tools/Output/cigarettes_export.txt', 'w').write('\n'.join(lines))
