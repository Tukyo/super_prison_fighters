# Rendering

Everything on screen is drawn by shaders: no imported images or drawn sprites. The game renders small and scales up in whole steps, so every game pixel stays a perfect square. Noita is the visual inspiration.

## Low-res rendering
- [x] `PixelPerfectCamera` on Main Camera in `Scene_Main`: 480x270, 16 pixels per unit, upscaled render texture
- [x] Windowbox crop: everyone sees the same area, with black borders when the screen isn't a whole multiple (1440p)
- [x] Checked at 1080p: every game pixel is an exact 4x4 block
- [ ] Compare a few resolutions now that the first gun works, then lock it in before building real arenas

## Shaders
Shapes are defined in world units. The low-res render turns them into pixels, so the shaders need no pixel math of their own.
- [x] `Player_Shader`: placeholder body, about 10x20 pixels, with a run cycle and an airborne pose
- [x] `Level_Shader`: placeholder bricks with a bright edge, lined up in world space
- [x] `Weapon_Shader`, `Bullet_Shader`, `Spark_Shader`: placeholder gun, bullets and sparks
- [ ] Background
- [ ] Final player look
- [ ] Final level look
- [ ] Lighting and glow
