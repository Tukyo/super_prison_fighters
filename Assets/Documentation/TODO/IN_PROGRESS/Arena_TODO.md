# Arena

The fight happens in the cell block of a prison, with the other prisoners watching. Everything is built from a kit of pieces, so other rooms can be too: the menu's cells and the title use it as well.

## How the kit works
- `ArenaPieceData` is one piece: its pixels, which layer it's on, and how much light gets to it. `ArenaPiece` puts one in the scene, always on whole pixels. Its position is its bottom left corner.
- Some pieces can be stretched: their borders stay and the middle repeats. That's how floors, walkways and walls get any length.
- A cell is a prefab made of pieces: wall between cells, bars, bunk, toilet, sink, window, back wall. Every cell in the scene changes what it needs to.
- Solid pieces only draw a block. The block's own collider and `Surface` still do the work, and blood soaks into it as before.

## How light works
- Everything is drawn in plain colors and then lit, so it never has shadows painted in.
- `ArenaLight` is a lamp. `LightManager` finds how far its light gets in every direction before the level or a player is in the way, and lights what's closer. Every frame, for all lamps at once.
- Players throw shadows on the background and the crowd, never on each other or on the level.
- Fighters, blood and matter keep more light of their own, so nobody can hide in the dark.
- `ArenaWindow` lets the sun or moon in. The light slants away from it, slides across the cell during the day, and gets out through the bars in stripes. Lamps matter less by day.
- `SkyManager` is the time of day. It follows the server's clock, so nothing is sent. `SkyConfig` has the start hour, how fast time goes, and the colors for each hour. There is one sky behind the whole building.

## Built
- [x] The floor, walls, ceiling and pillars are stone and the platforms metal, for sparks and footsteps
- [x] 55 pieces and the cell block, in the layout the arena already had
- [x] Lamps, two that flicker, muzzle flashes, and sun and moon through the windows
- [x] Time of day: starts at 3:48 at night, sunrise after about 4.5 minutes (`hoursPerMinute` is 0.5, set by the user)
- [x] Fans, cables, chains and a hook that move
- [x] Every piece a prisoner can wear is also drawn from the front. `PrisonerView` shows any look facing you
- [x] `CrowdMember`: 58 prisoners in cells, 16 cells with more than one; they cheer when someone dies. Open cells are empty
- [x] Checked: about 1.3 ms a frame on an RTX 3090. Not checked on a weaker card
- [x] Checked through Relay on one PC
- [ ] Tested by the user

## Later
- [ ] Blood on the background; the user wants to see it in the game first
- [ ] Time of day following the rounds, once there are rounds
- [x] Looking at and turning your own prisoner, for customizing and the main menu
