# Rendering

Everything on screen is drawn by shaders: no imported images or drawn sprites. The splash video is the only exception. The game renders small and scales up in whole steps, so every game pixel stays a perfect square. Noita is the visual inspiration.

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
- [x] `Gate_Shader`: the whole gate between rounds in one go: bars, chains, board and lamp. What's written on the board is a texture `ScoreBoard` draws
- [x] Afterimages: copies of a body with `PixelBody_Shader`, which crumble away with `_Fade` (`PixelAfterimages`)
- [x] `Wall_Writing_Shader`: chalk on a wall, and photos and paint in Customize. `Sign_Shader`: plates with their own lamp. `Room_Blur_Shader`: the cell out of focus
- [x] Background
- [x] Player look: prisoner in a jumpsuit, approved by the user
- [x] Final level look, approved as a drawing first
- [x] Lighting: `Light_Include` lights players, matter, blood and the arena
- [ ] Glow
- [x] Measured, eight bots with the big guns and grenades, in the editor: 5.3 ms a frame, 1 in 100 over 13 ms, the worst 30 ms
- [x] Every compile left the arena's textures and materials behind in the editor, over 26,000 of them. They clean up now (`ArenaPieceData`, `PixelFontData`). What's left from before goes away when Unity restarts
- [ ] The same for the small meshes of `ArenaPiece`, `PixelText` and `PixelMesh`: about 4,000, and only in the editor too

## Font
- [x] `PixelFontData_Main`: our own font, approved by the user. All 95 characters of a US keyboard; capitals are 10 pixels tall
- [x] `PixelText`: puts text in the world, with a size, color, alignment and line breaks. Its position is the top of the first line
- [x] `PixelText_Shader`: draws it. Text is not affected by the light
- [x] Checked in Unity: every character is the same as the drawing, pixel for pixel
- A character the font doesn't have shows as `?`. There are no accented letters yet

- `HandFontData_Main` is the handwritten one, stored as strokes, capitals only. `PixelFontData_Small` is 5 pixels tall, for names

## Camera
- [x] `CameraManager`: knows the scene's camera, as in The Killing Rooms. Nothing links to a camera directly
- [x] `CameraController`, on every scene's `MainCamera`: signs up with `CameraManager` when it starts, does the shaking, and moves and zooms in the menu. Pixels stay square at a zoom of 2, 4, 6, 7.5 or 10
