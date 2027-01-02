"""Draws the trailer's captions as stamped license plates, like the title:

    python Tools/run.py Art/Trailer/captions.py            all of them
    python Tools/run.py Art/Trailer/captions.py Break      only the ones named

Each lands in Tools/Output/Trailer/Captions as a 1920x1080 picture with nothing around the plate, ready to lay over a clip.
The texts are in CAPTIONS below. A line is always as wide as the plate, so a short line gets big letters."""
import os, sys
import numpy as np
from PIL import Image
import steam

OUT = 'Trailer/Captions/'

# name: lines, width of the text in pixels of a 960x540 screen, tilt in degrees, middle from the top (0 to 1), seed, blood (0 to 1),
# and for one that isn't in the middle of the screen, its middle from the left (0 to 1)
CAPTIONS = {
    'Prisons':  (['THE PRISONS', 'ARE FULL'], 420, -1.5, .34, 11, .0),
    'Kill':     (['SO THEY LET US', 'KILL EACH OTHER'], 470, 1.2, .34, 12, .5),
    'Pixel':    (['EVERY PIXEL', 'IS REAL'], 430, -2.0, .32, 13, .9),
    'Wall':     (['GRAB WHATEVER COMES', 'OUT OF THE WALL'], 520, 1.4, .30, 14, .4),
    'Card':     (['LOSE A ROUND', 'PICK A CARD'], 380, -1.2, .87, 15, .3),
    'Break':    (['BREAK', 'THE GAME'], 380, 2.2, .32, 16, .8),
    'Yours':    (['MAKE IT', 'YOURS'], 330, -1.8, .30, 17, .2),
    'Friends':  (['BRING YOUR', 'FRIENDS'], 400, 1.6, .30, 18, .6),
    'Players':  (['8 PLAYERS', 'ONLINE'], 360, -1.0, .30, 19, .0),
    'Wishlist': (['WISHLIST NOW'], 330, 1.0, .79, 20, .0, .745),
    'Title':    (['SUPER PRISON', 'FIGHTERS'], 560, 3.0, .40, 5, 1.),
}


def draw(name):
    lines, width, tilt, middle, seed, blood = CAPTIONS[name][:6]
    across = CAPTIONS[name][6] if len(CAPTIONS[name]) > 6 else .5
    plate, _ = steam.plate(960, 540, lines, width, tilt, cy=middle * 540, cx=across * 960, ratio=1.25, seed=seed, blood=blood, maxsv=12)
    plate = steam.up(plate, 2).astype(np.uint8)

    # Its shadow, down and to the right, so it sits on the picture
    solid = plate[..., 3] > 0
    shadow = np.roll(np.roll(solid, 14, 0), 8, 1) & ~solid
    plate[shadow] = (0, 0, 0, 150)

    os.makedirs(OUT, exist_ok=True)
    Image.fromarray(plate, 'RGBA').save(OUT + 'Caption_' + name + '.png')
    print('Caption_' + name, plate.shape[1], plate.shape[0])


for wanted in (sys.argv[1:] or CAPTIONS):
    draw(wanted)
