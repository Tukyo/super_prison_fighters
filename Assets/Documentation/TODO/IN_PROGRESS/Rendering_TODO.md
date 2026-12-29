# Rendering

Everything on screen is drawn by shaders: no imported images or drawn sprites. The game renders small and scales up in whole steps, so every game pixel stays a perfect square. Noita is the visual inspiration.

## Low-res rendering
- [x] `PixelPerfectCamera` on Main Camera in `Scene_Main`: 960x540, 36 pixels per unit, upscaled render texture
- [x] Windowbox crop: everyone sees the same area, with black borders when the screen isn't a whole multiple of 960x540 (1440p isn't)
- [x] Checked at 1080p: every game pixel is an exact 2x2 block
- [x] Raised from 480x270 and 16 pixels per unit, so the player has room for skin, muscle and bone
- [x] Raised again from 640x360 to 960x540, chosen by the user from a drawing of the player at both sizes

## Shaders
Shapes are defined in world units. The low-res render turns them into pixels, so the shaders need no pixel math of their own.
- [x] `PixelBody_Shader`: the prisoner, 45 pixels tall, drawn from the pixels in `PixelBodyData`
- [x] `Arena_Shader`: every piece of the arena, see [Arena](Arena_TODO.md)
- [x] `MuzzleFlash_Shader`, `Bullet_Shader`, `Impact_Shader`: placeholder flash, bullets and impact pieces
- [x] `Blood_Shader`: flying blood. Stains are part of `Arena_Shader`, `Matter_Shader` and `PixelBody_Shader`
- [x] `Matter_Shader`: loose matter, flying and lying
- [x] Background
- [x] Player look: prisoner in a jumpsuit, approved by the user
- [x] Final level look, approved as a drawing first
- [x] Lighting: `Light_Include` lights players, matter, blood and the arena
- [ ] Glow
