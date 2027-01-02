# Audio

Unity's own audio. Every sound goes through `AudioManager`, asked for by its ID.

## How it works
- `SoundData` is one sound: its clips, category, volume, pitch, and whether it loops. With `isRecord` it gets up to speed and slows down like a record. With more than one clip, a random one plays each time, never the same twice in a row. `SoundRegistry` links each `SoundID` to its data.
- `AudioConfig` has the volumes: master, music and effects.
- **Mixer:** `Assets/Audio/Audio_Mixer`. The category on a `SoundData` decides its bus, and `AudioConfig` links each category to a group. A new bus is a group in the mixer, a `SoundCategory` at the end of the list, and a line in `AudioConfig`.
  - **Music** has a Duck Volume in front of its fader, so its meter shows the ducking
  - **Ambience** is the cell block and the crowd
  - **Effects** is everything else. Its send goes to Reverb, all the way down until there are reverbs
  - **Impacts** is part of Effects, and its send ducks the music. Anything big enough for that goes here, without any code
  - **Reverb** only returns what is sent to it, without the dry sound. The plan: one snapshot of the mixer for each place, with its own room
- `beatsPerMinute` on `SoundData` is for music, and `AudioManager.TryGetBeat` tells which beat it's at. The menu theme has 90, and "Press any button" blinks to it.
- `fadeInTime` on `SoundData` is for a sound that would start too suddenly.
- `AudioManager.Play(id)` plays it, `PlayAt(id, place)` plays it from its side of the screen, `Stop(id, fadeTime)` fades it out. The same sound can play several times at once.
- `ArenaAmbience` sits in each arena's scene and has that arena's own loop. It fades in when the arena loads and out when you leave (`ambienceFadeTime` on `AudioConfig`).
- `CrowdManager` is the crowd: three loops that always play (idle, chant, riot), and one number for how excited they are, from 0 to 1. The server works it out from the round, and everyone who dies makes them surge. `CrowdConfig` has what makes them excited and which layer is heard when.
- `MusicController` picks the music for what is showing. The theme starts when the title slams into the wall (`TitleStamp.OnHit`), goes on in your cell and the lobby, and slows to a stop when a fight starts.
- A gun's shot, empty click and reload are on its `WeaponLookData`. `None` means it has no sound, and then it's silent.
- `PlayerSoundController` makes steps, jumps, landings and vaults from the movement each machine shows, so nothing is sent. A step sounds when a foot really comes down.
- `MovementSoundData` has the sounds for one kind of ground. `PlayerSoundConfig` links them to a `MaterialID`, and has the loudness: sneaking is almost silent, sprinting the loudest. Gore under his feet, or soaked ground, replaces the ground's own sounds.
- `AudioManager.PlayCollision` is for anything that hits something. A `CollisionSoundData` has a hard and a soft sound, and the speeds it's heard at. What it hits decides which one: the soft surfaces are on `AudioConfig`. For loose matter it's set on its `MaterialData`.
- Punches and kicks are two sounds. The swing is on `MeleeLookData` and starts with the press, so its loudest part has to come when it hits: 0.10 seconds in for a punch, 0.16 for a kick. A slow swing starts its sound later: `swingSoundDelay` on `MeleeLookData`, and on `SprintAttackData` for its sprint attack. The hit is on `AttackData`: a `HitSoundData` with a sound for each surface, and it starts right at the impact. A surface that isn't listed is silent.
- `ChalkSound` is everything written in chalk, in the menu and on the board: a loop scratches for as long as he writes, and strokes start with a hit. Fast strokes don't all get one (`hitPause`), or you couldn't tell them apart. Only one thing sounds at a time, because the words on a wall all write themselves at once. Its settings are on `HandFontData`.
- `EraserSound` is a loop that gets louder and higher the faster the eraser moves.
- Online, whoever throws a punch hears it land right away on his own machine. Everyone else hears it when they see it.
- `PlayerVoiceController` is his voice: hurt light, hurt heavy and dying. Each machine picks it from the hits it sees. `PlayerVoiceConfig` has the chances, the pauses and what counts as heavy. One mouth makes one sound, and without a head there's none. A `VoiceData` is one voice; his look decides who has which.
- The files are in `Assets/Audio`, in a folder for each part of the game. Folders are made when something goes in them.
- Files and folders are named like everything else: capitals and underscores, general to specific, numbered from `_00`. A sound has the same name as its `SoundData`: `Step_Stone_Run/Step_Stone_Run_00.wav`.

## A new sound
1. Put the file in its folder in `Assets/Audio`. Everything is WAV, with the silence at the start and end trimmed off.
   - Short sounds: Decompress On Load and PCM, so they play at once.
   - Loops like the ambience and the crowd: the same, in stereo. Cut exactly at the loop point, with no tail.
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
- [x] An empty magazine landing after a reload (`CollisionSoundData_Magazine`), silent on flesh and cloth
- [x] Steps on stone, metal and gore, and vaulting. Gore is a layer on top of the real ground (`underGore` on `PlayerSoundConfig`), tested by the user: "added a lot". Jumping and landing are his feet making their step, as the user wants
- [x] Bodies hitting the floor: `BodyFallSound`, on stone and metal
- [ ] Sliding and wall sliding: silent until there's a real sound. Loops cut out of the steps were tried, and the user called them very bad. `MovementSoundData` has a place for a loop
- [x] Punches and kicks, made by the user: swings, and hits on cloth, flesh, stone and metal, 6 takes each
- [x] Checked through Relay: in a brawl one player heard 28 hits and the other 27
- [ ] Volumes of punches and kicks set by ear
- [x] Bullets hitting things, made by the user: body (6, for cloth too, because bullets always go through it), metal (5), stone (5) and a ricochet (4), in `Combat/Projectile_...`
  - One set for all guns with normal and medium ammo (`HitSoundData_Projectile`). A flamethrower or a bazooka gets its own
  - The body hits fade in over 70 ms on purpose, so they pierce into him
  - [ ] Tested by the user, with their volumes.
- [x] A male voice: hurt light (4), hurt heavy (5) and dying (6)
- [x] The voice tested by the user: "seems good"
  - [x] No sound without half of his head, and only what still has flesh on it counts, so a bare skull is silent too. The user's idea
  - [ ] That tested by the user
- [ ] A dash
- [ ] A female voice
- [ ] Buying something in Customize
- [ ] The new guns. All of them have their sounds except the RPG, and use the pistol's empty click. The places for all of it are on each `WeaponLookData`
  - [x] The shotgun, made by the user: shots (4), the pump (5), magazine out (4) and in (4). The pump on the gun waits for its sound (`slideDelay` and `slideTime` on `WeaponLookData`)
  - [x] The shotgun tested by the user: "it is perfect first try"
  - [x] The AK and the SMG, made by the user: shots (8 each), magazine out (3 each) and in (4 and 3). The magazine goes in a bit early, so its clack comes when he can shoot again (`reloadEndEarly` on `WeaponLookData`)
  - [ ] Both tested by the user, with their volumes
  - [x] The sniper, made by the user: shots (4), the bolt (4), magazine out (3) and in (4). The bolt closes on its last clack, 0.42 seconds in (`slideTime`)
  - [ ] The sniper tested by the user, with its volumes
  - [x] The minigun, made by the user: shots (8) and one loop of the barrels at full speed. Its pitch and volume follow how fast they turn (`spinPitch` on `WeaponLookData`)
  - [x] The minigun tested by the user: "sounds perfect"
- [x] The door of your cell, with the gate's sounds 1.4 times as fast. The door moves in time with their hits (`doorOpenTime` and `doorCloseTime` on `MenuConfig`)
- [x] The prisoner in your cell: two steps when he walks, and a quiet body fall when he gets up and sits down (`MenuConfig`)
  - [ ] Something softer than a body fall on stone, like cloth or a bed creaking
- [x] Chalk on the wall of your cell and on the name board
- [x] The title slamming into the wall, with its rubble, and the wall coming down, made by the user. The slam hits 0.14 seconds in (`slamHitTime` on `MenuConfig`)
- [x] The music ducks when they hit, measured in play mode: 20 dB down, back after about 3 seconds
- [ ] The menu: blood dripping, lighter and dice
- [x] The plates in the menu, made by the user: moving to one (5) and pressing it (6). Which sounds they use is on `MenuPlate`
- [ ] Gore: limbs coming off, pieces landing, blood dripping
- [ ] Hitting bone. The user has sounds for it that aren't in the project yet. With Adamantium it sounds like metal
- [ ] Reverb for every place: each arena, your cell, outside it (task 30 in [TODO](../TODO.md)). The bus and the send are there
- [x] Ambience of the cell block: a loop of 14 seconds, made by the user, in `Assets/Audio/Arena/Ambience`. One file for each arena
- [x] Its volume set by ear: 0.25
- [x] The crowd, made by the user: idle, chant (clapping, "fight fight fight") and riot. It builds with every death, goes crazy for the last two and sudden death, and hushes when the rays come. With only two players it builds over 40 seconds. The layers aren't in time with each other, on purpose: real crowds aren't
- [x] The crowd tested by the user: "this sounds so good". Idle 0.5, chant 0.25, riot 0.3. The riot nearly dies out at its loop point; a more even take would fix that if it ever stands out
- [ ] Distant one-shots: pitched, not decided
- [ ] Rounds: start, won, sudden death, match won, and the flash that shows you where you are
- [ ] The gate between rounds. Its sounds are on `GateConfig`, the ones for cards on `CardConfig`:
  - [x] Slamming shut and opening, made by the user, one take each. The gate moves in time with their hits (`closeTime` and `openTime` on `GateConfig`)
  - [x] The board dropping on its chains, and getting pulled up again, made by the user. The jerk has to come at 0.4 seconds, like `dropTime`
  - [x] Chalk: a loop and 8 hits, for titles, the score mark and crossing out names. CC0, found by the user
  - [x] Wiping the board, CC0 by the same person
  - [x] All of it tested by the user, with their volumes: "this is sounding great". F11 in play mode shows the whole gate without a round (`GateManagerEditor`)
  - [x] A card thrown through the air (4), and paper that rustles as fast as the card you point at moves (a loop, `moveSound` on `CardConfig`), made by the user
  - [x] Both tested by the user: "much better than anticipated". F11 in play mode deals you real cards, Shift + F11 crosses out the others
  - [x] Every card that goes off the screen plays a throw too (`leaveSound`), which covers picking one
  - [x] Cards on the board are done: "its perfect, no more sounds needed". Landing, pointing and choosing keep their empty slots on `CardConfig`
  - [ ] The survivor un-materializing
- [ ] Music in fights
- [ ] Cards. All of them are silent until the user makes the sounds:
  - [ ] Leaky: the trail falling all at once, a heavy splash (3), and a bullet getting stuck in it (4)
  - [ ] Bones tearing out, for Bone Bomb and Contagious (3)
  - [ ] Acid sizzling (3)
  - [ ] Eating flesh, for Cannibal (4)
  - [ ] Shrapnel breaking apart (3)
  - [ ] The second jump in the air (2 to 3), and bursting against a wall (3)

## Hatches and weapons on the floor
Whatever is still open is silent until the user makes it.
- [x] Hatches: a beep with every flash, opening, dispensing and closing. Special weapons use the same beep, because the red light already tells
- [x] Materializing: once for everyone who arrives together (6 takes), at its loudest when they're complete
- [x] The rays that clean up between rounds: one sound of 2.5 seconds each, from the warning to the slag (3 takes). Its blast has to come at 0.7 seconds, like `warningTime` on `MeltRayConfig`
- [x] Blades and blunt weapons dropping: every time one hits the level, louder the harder it hits (`dropSpeeds` on `WeaponHandlingConfig`). One set of takes for each kind, with a pitch for each (`dropSound` and `dropPitch` on `WeaponLookData`)
- [ ] The drops tested by the user, with the stronger difference between soft and hard ones
- [x] Small guns dropping, made by the user (4): the Glock, and the SMG a bit lower
- [ ] Medium guns dropping: AK, shotgun and sniper (`Medium_Gun_Drop`, 4)
- [ ] Big guns dropping: RPG and minigun, both in the game now (`Big_Gun_Drop`, 4)
- [x] The grenade exploding, made by the user (6). It goes through Impacts, so it pushes the music down
- [ ] The explosion tested by the user
- [x] The grenade itself, made by the user: pulling the pin (5) and hitting the floor (4, `dropSound` on `WeaponLookData_Grenade`). Throwing it uses the swing of the blunt weapons (`ToolLookData_Grenade`)
  - [ ] Tested by the user, with their volumes
- [x] The RPG's explosion (6, in `Assets/Audio/Combat/Explosion`) plays in the game (`SoundData_Explosion_RPG`)
- [x] RPG, made by the user: the launch (4), the flight (a loop that takes over from the launch and gets higher with its speed, `flyFadeTime` and `flyPitch` on `RocketData_RPG`), and a rocket going into the launcher (2), which only Return to sender does for now
  - [x] Tested by the user: "sounds good to me"
- [x] The blood rocket, made by the user: one loop that starts high while the tube drinks (`drinkPitch` on `RocketData_RPG`), and goes on until the blob hits. Then a splash (3), quieter with less blood (`BloodConfig`). In `Assets/Audio/Fluid`, for everything wet
  - [ ] Tested by the user, with their volumes
- [ ] Acid: a sizzle as a layer on top of the wet sounds
- [ ] The small blast of a rocket that bounces
- [x] Full magazines dropping, made by the user: one set of 4 for both kinds, with a pitch for each on `InventoryConfig`. The empty ones use it too
- [ ] Magazines tested by the user
- [ ] Picking a weapon up, and picking a magazine up
- [x] A thrown weapon hitting someone, with the blade or blunt hits
- [x] Blades (katana, machete, fire axe, shiv), made by the user: one swing for all but the axe, and hits on cloth, flesh, stone and metal, 6 takes each
- [x] Blades tested by the user: "works very well". The fire axe may get its own sounds later
- [x] Blunt weapons (pipe, bat), made by the user: one swing, which the fire axe uses too, and hits on cloth, flesh, stone and metal, 6 takes each
- [x] Blunt ones tested by the user: "it sounds fine". Cloth, stone and metal are nearly the same sound, and that's ok
- [x] Brass knuckles use the blunt hits, with the arm swing
- [ ] Sprint attacks: being fully charged, a heavy whoosh, a big hit, landing on his back. They use their weapon's normal swings and hits for now
- Throwing uses the arm swing that's already there.
