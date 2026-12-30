# Audio

Unity's own audio. Every sound goes through `AudioManager`, asked for by its ID.

## How it works
- `SoundData` is one sound: its clips, category, volume, pitch, and whether it loops. With `isRecord` it gets up to speed and slows down like a record. With more than one clip, a random one plays each time, never the same twice in a row. `SoundRegistry` links each `SoundID` to its data.
- `AudioConfig` has the volumes: master, music and effects.
- `AudioManager.Play(id)` plays it, `PlayAt(id, place)` plays it from its side of the screen, `Stop(id, fadeTime)` fades it out. The same sound can play several times at once.
- `MusicController` picks the music for what is showing. The theme starts with the title, goes on in your cell and the lobby, and slows to a stop when a fight starts.
- A gun's shot, empty click and reload are on its `WeaponLookData`. `None` means it has no sound, and then it's silent.
- `PlayerSoundController` makes steps, jumps, landings and vaults from the movement each machine shows, so nothing is sent. A step sounds when a foot really comes down.
- `MovementSoundData` has the sounds for one kind of ground. `PlayerSoundConfig` links them to a `SurfaceID`, and has the loudness: sneaking is almost silent, sprinting the loudest. Gore under his feet, or soaked ground, replaces the ground's own sounds.
- `AudioManager.PlayCollision` is for anything that hits something. A `CollisionSoundData` has a hard and a soft sound, and the speeds it's heard at. What it hits decides which one: the soft surfaces are on `AudioConfig`. For loose matter it's set on its `MatterData`.
- The files are in `Assets/Audio`, in a folder for each part of the game. Folders are made when something goes in them.

## A new sound
1. Put the file in its folder in `Assets/Audio`. Everything is WAV, with the silence at the start and end trimmed off.
   - Short sounds: Decompress On Load and PCM, so they play at once.
   - Music: Streaming and Vorbis.
2. Make a `SoundData` for it, and add a `SoundID`.
3. Link the two in `SoundRegistry`.

## Built
- [x] `AudioManager`, registry and volumes
- [x] Splash sound
- [x] Sounds from their side of the screen
- [x] Pistol shots: 6 takes, made by the user
- [x] Menu theme, made by a friend of the user, who said to put it in the game and that it can be public
- [ ] Volumes set by ear: theme 0.35, shots 0.5 and splash 1 are a first guess
- [x] Glock empty, reload start and end
- [x] Shells landing hard (15) or soft (9), for any gun
- [ ] A magazine landing: no sound yet, so it's silent
- [x] Steps on stone, metal and gore, and vaulting. Jumping and landing are his feet making their step, as the user wants
- [x] Bodies hitting the floor: `BodyFallSound`, on stone and metal
- [ ] Sliding and wall sliding: silent until there's a real sound. Loops cut out of the steps were tried, and the user called them very bad. `MovementSoundData` has a place for a loop
- [ ] Hits, voices and the knife. The user has 167 sounds in another project (`websocket_test`)
- [ ] The menu: title hit, rubble, chalk, lighter, dice
- [ ] Music in fights
