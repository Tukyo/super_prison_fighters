# The cigarette, lit and unlit, as a 32 pixel icon
import os
import numpy as np
from PIL import Image

SIZE = 32
H = lambda s: tuple(int(s[i:i + 2], 16) for i in (0, 2, 4))
PAPER = [H("fffaf0"), H("eeeade"), H("eeeade"), H("cfc8ba"), H("a39c94")]  # Top to bottom
FILTER = [H("e8b070"), H("c98a4a"), H("c98a4a"), H("a86c34"), H("7c4a22")]
ASH = [H("b4b2b8"), H("8c8c97"), H("8c8c97"), H("6c6a76"), H("4c4a56")]
EMBER = [H("ffd23c"), H("ff9a2a"), H("ff6a1e"), H("e0401a"), H("a02414")]
TOBACCO = [H("8a5a30"), H("6e4422"), H("7a4c28"), H("5a3519"), H("40240f")]
OUTLINE = H("15151c")
SMOKE = (124, 124, 132)  # As it comes out of the shader
MOMENT = float(os.environ.get("MOMENT", 99.1112))  # Seconds


def draw(is_lit):
    picture = np.zeros((SIZE, SIZE, 4), np.uint8)
    y, x = np.mgrid[0:SIZE, 0:SIZE]
    middle = (14.8, 21.6) if is_lit else (15.5, 15.5)
    turn = np.radians(24)
    along = (x - middle[0]) * np.cos(turn) - (y - middle[1]) * np.sin(turn)
    across = (x - middle[0]) * np.sin(turn) + (y - middle[1]) * np.cos(turn)
    shade = np.clip(np.floor(across + 2.5), 0, 4).astype(int)
    body = (np.abs(along) <= 13.5) & (np.abs(across) <= 2.5)

    def fill(start, end, ramp):
        part = body & (along >= start) & (along < end)
        picture[part, :3] = np.array(ramp)[shade[part]]
        picture[part, 3] = 255

    fill(-14, 14, PAPER)
    fill(-14, -5, FILTER)
    fill(-5, -4, [H("d8a030")] * 5)
    speckles = body & (along < -6) & ((x * 7 + y * 5) % 11 == 0)
    picture[speckles, :3] = H("a86c34")
    if is_lit:
        fill(8.5, 10.5, EMBER)
        fill(10.5, 14, ASH)
        picture[body & (along >= 10.5) & ((x * 3 + y * 5) % 7 == 0), :3] = H("ff6a1e")
    else:
        fill(12.3, 14, TOBACCO)

    solid = picture[..., 3] > 0
    grown = solid.copy()
    for axis, step in ((0, 1), (0, -1), (1, 1), (1, -1)):
        grown |= np.roll(solid, step, axis)
    picture[grown & ~solid] = (*OUTLINE, 255)

    if is_lit:
        tip = (27, 16)
        for away in range(2, 16):  # The same rule as IsSmoke in PixelBody_Shader, stopped at one moment
            rise = away - MOMENT * 9
            sway = round(np.sin(rise * 0.55) * away * 0.16)
            chance = np.sin(np.floor(rise) * 12.9898) * 43758.5453 % 1
            if chance > 0.25 + away * 0.045 and picture[tip[1] - away, tip[0] + sway, 3] == 0:
                picture[tip[1] - away, tip[0] + sway] = (*SMOKE, 255)
    return Image.fromarray(picture).resize((512, 512), 0)


os.makedirs("out", exist_ok=True)
for name, is_lit in (("Cigarette_Lit", True), ("Cigarette_Unlit", False)):
    icon = draw(is_lit)
    icon.save(f"out/{name}.png")
    flat = Image.new("RGBA", icon.size, (0, 0, 0, 255))
    flat.alpha_composite(icon)
    flat.convert("RGB").resize((184, 184), 1).save(f"out/{name}.jpg", quality=95, subsampling=0)
