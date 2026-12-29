# Rendering

Everything on screen is drawn by shaders: no imported images or drawn sprites. The game renders small and scales up in whole steps, so every game pixel stays a perfect square. Noita is the visual inspiration.

## Low-res rendering
- [x] `PixelPerfectCamera` on Main Camera in `Scene_Main`: 640x360, 24 pixels per unit, upscaled render texture
- [x] Windowbox crop: everyone sees the same area, with black borders when the screen isn't a whole multiple of 640x360
- [x] Checked at 1080p: every game pixel is an exact 3x3 block
- [x] Raised from 480x270 and 16 pixels per unit, so the player has room for skin, muscle and bone
- [x] Tested by the user: 640x360 is locked

## Shaders
Shapes are defined in world units. The low-res render turns them into pixels, so the shaders need no pixel math of their own.
- [x] `Player_Shader`: placeholder body, about 15x30 pixels, with a run cycle and an airborne pose
- [x] `Level_Shader`: placeholder bricks with a bright edge, lined up in world space
- [x] `Weapon_Shader`, `Bullet_Shader`, `Spark_Shader`: placeholder gun, bullets and sparks
- [ ] Background
- [ ] Final player look
- [ ] Final level look
- [ ] Lighting and glow
