# Menu

Everything before the fight. It all happens in `Scene_Menu`; every arena is a scene of its own.

## The order
1. **Splash:** the TUKYO GAMES video. Any button skips it.
2. **Title:** the game's name and "Press any button".
3. **Outside your cell:** the wall breaks to pieces and the title falls off screen, and a lamp flickers on. Your prisoner sits on his bed smoking. Play, Settings and Quit are plates on the bars.
4. **Inside:** the bars open and the camera goes in. He flicks his cigarette away and stands up. Host, Join and Customize are chalked on the wall. Back is the same the other way around.
5. **The lobby:** the whole block, a cell for each player. Start, Invite, Customize and Leave.
6. **The fight:** the arena loads for everyone. Afterwards everyone is back in the lobby.

You only go online when you press Host or Join.

## How it works
- `GameManager` knows which part is showing (`ApplicationState`) and tells everyone when it changes, as in The Killing Rooms. Each screen shows itself when its turn comes.
- The splash plays into a render texture, on a canvas over the pixel camera, so it shows at the screen's full resolution. It is the one thing on screen that isn't drawn by our shaders.
- `MenuConfig` has the timings of the whole menu, and everything about the title's hit: flight, shake, rubble and blood.
- `TitleStamp` runs the hit. The plate, the hole and the wall are arena pieces, so they get the same light and blood as an arena. `TitleStampData_Main` has the rubble and where it bleeds.
- The rubble and the blood follow the rules of a fight, so they land differently every time. The hole and the plate's shadow are drawn, and always the same.
- `MatterManager.Launch` throws matter without a connection, and `BloodManager` also runs on its own while offline.
- `LevelPixels.backdrop` marks a wall behind the open pixels that takes blood. Only the title uses it.
- The title has its own `SkyConfig_Title`, where it's always night.

## Built
- [x] `Scene_Menu`, the first scene in the build
- [x] Splash video, copied from The Killing Rooms with its import settings
- [x] Splash sound, taken from the original video. It starts 1 second in, because the video in the game was cut there
- [x] `UI/AnyKey` input: any key, mouse button or gamepad button
- [x] Title look, approved by the user as an animated drawing
- [x] Title in the game: the plate slams into the wall, the rubble falls and piles up, and blood keeps dripping onto it
- [x] A button during the blast skips to the end of it; "Press any button" blinks to the beat once everything lies still
- [x] Title tested by the user in the game
- [x] Sounds for the door of your cell, his steps, getting up and sitting down, and everything in chalk
- [ ] Sounds for the title, lighter, dice and plates, see [Audio](Audio_TODO.md)
- [x] The title collapses: the plate, every brick, the floor, the lamps and the rubble
- [x] Outside, inside, joining with a code, and the lobby for 8 players
- [x] Mouse, keyboard and gamepad. A code can only be typed or pasted, not entered with a gamepad
- [x] Customize: every part and color, and your name. Saved on your PC
- [x] Starting a fight, joining during one, and coming back
- [x] Checked with two players through Relay on one PC: wrong code, looks and names on both, fight, back, host leaving
- [x] Playing an arena directly from the editor still goes straight into a fight
- [x] First round of the user's notes: breaking wall, camera into the cell and back, chalk, hint on Join, plain first prisoner
- [x] Second round: rubble pieces, flicking and lighting a cigarette by hand, the fight's animation for walking
- [x] Second round tested by the user
- [x] Handwritten font and the new layout, approved as a picture: Host and Join over the radio, Customize over the bed
- [x] The writing tested by the user in the game
- [x] Customize redesigned: pick a part of him, photos and paint up close, turning, dice, and his name on a board
- [x] The name board redone like the one between rounds: steel, slate, and his name in white chalk that writes itself while you type (`NameBoard`). Names have up to 10 letters or numbers (`LongestName` on `ProfileManager`). The board stretches with the name, to the left once it's on the floor, and the placards in the lobby stretch too. Very wide names get narrower letters, here and on the board between rounds
- [x] New Customize tested by the user: "incredible". Their notes are in: a card for more photos, asking before a random look, a small name board, a blurred room
- [x] Those changes tested by the user
- [x] The theme plays from the slam of the title until a fight starts, and starts and stops like a record
- [x] Customize opens with four photos, see [Currency](Currency_TODO.md)
- [ ] Later, says the user: this whole menu will probably change, with buying things and furnishing the cell
- [ ] Going to and from the lobby still cuts
- [ ] Settings does nothing yet
- [ ] Not checked in a build, or with more than two players

## How the cells work
- `CellMenuController` shows the views and goes between them. Everything is in `World_Cells`. `Room` is your cell, and `Block` is every cell with its bars. From the outside you already see `Room` through the bars, so going in needs no cut: `Block` grows past the camera. The lobby shows only `Block`. Everyone's furniture is drawn by `CellFurniture`, see [Cell](Cell_TODO.md).
- `CameraController.SetView` cuts to a place with a zoom, and `MoveView` goes there. Pixels stay square at a zoom of 2, 4, 6, 7.5 or 10.
- `MenuPage` moves to the closest option in the direction you press, wherever the options are. `MenuPlate` is a steel plate with its own lamp, `HandWriting` is words someone writes on the wall, stroke by stroke. A new button is one of these two, added to a page.
- `HandLettering` knows where the chalk goes for handwriting. `HandWriting` uses it for the words on the wall, `NameBoard` and the score between rounds for theirs. `BoardChalk` is chalk on slate, `ChalkMesh` chalk on a wall.
- `CustomizePage` runs Customize: all of him, close to one part, or typing his name. `CustomizePart` is the close-up. Pointing tries something on, pressing keeps it.
- Every part of the body is a `CustomizeZoneData`: what lights up, where the camera goes, and its tabs. A new tab is a line in the asset, with up to 5 for each part.
- `PrisonerPortrait` paints the photos from the same drawings as his body, so a new piece of clothing shows up by itself.
- Nothing is ever locked. A hat or mask that hides more than half of what a menu can change is see-through while you're in it, on him and on the photos. The game measures it, so new pieces need no list.
- For tattoos and shirts, what's over them is see-through too: `ShownClothes` on the tab.
- `RoomBlur` takes one picture of the room and shows it blurred. He and the menu are on the UI layer, so they aren't in the picture.
- `PointingWriting` is a word with a line to what it's about. Pointing at that thing picks the word too.
- `HandFontData_Main` has every letter as strokes. `ChalkMesh` is what makes it chalk: it sticks to the rough wall, hardly gets into the joints, and gets darker with the wall.
- Cigarette butts stay on the floor until the scene loads again.
- `LobbyCell` is one cell of the block. `LightWall` stops a lamp's light at the walls of its cell.
- `LobbyPlayer` is someone who is connected: cell, name, look and furniture. It stays through every fight.
- `ProfileManager` keeps your own look and name, in the save file (see [Currency](Currency_TODO.md)). A new player starts with First Prisoner on `PlayerLookConfig`.
- `TitleCollapse` cuts every brick into pieces while the splash plays, shaded like the rubble on the floor. `Arena_Shader` moves them.
- `CellPrisoner` smokes, gets up and sits down. From the side he uses the same `PlayerPoseController` as in a fight, with `PlayerPoseConfig_Cell` for a calm walk, and its crouch for sitting.
- If he picked a cigarette himself, he keeps it instead of flicking it away. Otherwise it lands in front of the bed, away from where he walks and from his money.
- `SessionManager` hosts, joins and leaves. `ConnectionManager` gives out cells and takes everyone to a fight and back.
- In the arena, pause twice (Escape or Start) goes back to the cells: everyone if you're the host, otherwise only you. The fight goes on meanwhile, so the question never takes your controls away.
