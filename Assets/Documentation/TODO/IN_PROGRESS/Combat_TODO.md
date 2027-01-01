# Combat

One attack system for guns and melee. Every attack is a hitbox: a bullet's travels, a punch or sword's stays on the player for a few frames. A new weapon should be new data, not new code.

## Decided
- [x] Guns first; melee reuses the same hitbox
- [x] Free aim in every direction (mouse or right stick)
- [x] How a weapon fires is set per weapon: automatic, non-automatic and so on
- [x] Modular: firing, hitting and looks stay separate, so any of them can be swapped
- [x] Guns are built simplest first, starting with a normal semi-automatic pistol
- [x] ROUNDS is the gameplay inspiration; how much of it we use is still open

## Tasks
- [x] `AttackData`: what it hits with (size, wounds, material, speed, what stops it)
- [x] `AttackHitbox`: the shared hitbox; sweeps every tick so fast bullets can't skip through anything, and starts at the shoulder so a gun poking through a wall still hits the wall
- [x] `WeaponData`: how it fires (fire mode, interval, bullets per shot, spread, kick, burst, hands needed), plus its attack and its look
- [x] `WeaponLookData`: how the weapon looks and sounds (pixels, slide, muzzle, flash, shells, shots and reloading)
- [x] `AttackLookData`: how the attack looks (bullet) and how hard it hits surfaces, so it follows the projectile and not the gun
- [x] `WeaponRegistry`: looks weapons up by `WeaponID`
- [x] Fire modes: Automatic, Semi_Automatic, Burst
- [x] `PlayerWeaponController`: aiming and firing
- [x] `HealthController` and `HealthConfig`: death and respawn; health is how much blood he has left
- [x] `MuzzleFlash_Shader`, `Bullet_Shader`, `Impact_Shader`
- [x] `ImpactData` and `MaterialRegistry`: what flies off each surface (Metal, Stone, Wood); the attack only decides how hard
- [x] `Surface`: set on every block of the level; a body needs none, its pixels already know what they are
- [x] `ImpactEffect`: throws sparks and chips off the level. Bodies lose their real pixels instead, see [Gore](Gore_TODO.md)
- [x] Surfaces tested by the user: "literally looks amazing"
- [x] `PlayerDummyController`: makes a player a dummy that stands, moves or fights by pressing the buttons for it; its Inspector and F1 to F5 spawn more
- [x] `Prefab_Entity_Player_Dummy`: a variant of the player, so changes to the player reach the dummies
- [x] Sparks start where the bullet touches the wall, not at the middle of its hitbox
- [x] Bullets are drawn from the visible gun tip and merge onto their real path; the user likes the natural spread this gives, so leave it
- [x] Attacks that stay on the player, for melee: see below

## Melee
Everyone starts with empty hands now, dummies too. The pistol is still there: set `Starting Weapon` on the player prefab to try it.
- `MeleeData` is one swing: which limbs, how far, when it hits, and what hitting a wall does. `MeleeLookData` has its poses, `AttackData` what it does to a body. A weapon that swings is a `WeaponData` with a `MeleeData`; Fists is the first.
- `PlayerMeleeController` runs punches and kicks as part of the tick, so they are predicted. The server decides the hits, on the exact pixel, rewound to what the attacker saw. One swing hits everyone once.
- One punch or kick per click. Only the newest press counts, and only if it comes at most 0.1 seconds before he's ready (`Buffer Time` on `MeleeData`), so nothing goes off late. Limbs take turns, and only the ones he still has. With one hand he punches slower.
- **Blunt attacks never cut.** He loses blood out of his mouth, or out of an open wound if that's where he's hit, which costs more. The head costs more too, and loses hat and mask. Cutting is what weapons are for.
- Hits shove him and show for a moment, but never take control away. Only a sprint attack does: he flies, and barely steers for half a second.
- The kick works with anything in his hands: right mouse button or left trigger.
- Kicking a wall turns his speed around and adds 3. He can be up to 0.1 seconds late. Speed above sprinting fades by 1 a second while he keeps going that way, so going from wall to wall gets faster and faster. There's no limit yet.
- His fists stay up for a moment after a punch. Otherwise his arms hang, and swing while he runs.
- [x] Poses drawn first and approved by the user: "AMAZING"
- [x] Checked: 15 punches, 10 kicks or 10 punches to the head kill, and not one pixel of the body comes off
- [x] Checked: wall to wall goes from 13 to 29 in ten kicks, and normal running and jumping never passes 10
- [x] Checked through Relay: both see the same hits, bodies and blood, and wall kicks need no corrections
- [x] Dummies run up and brawl when they have no gun
- [x] Speed of punches and kicks set with the user: "a lot better"
- [ ] Tested by the user: how many hits it takes, and how fast wall kicks get
- [x] Sounds, see [Audio](Audio_TODO.md)

## Ammo and reloading
- `MagazineData` is a magazine: how many bullets, and how it looks from empty to full. Weapons can share one. The pistol's standard one has 12.
- The reload time is on `WeaponData`. R or X on a gamepad. It takes a magazine off his belt, once it's in the gun.
- The bullet in the chamber stays, so an early reload gives 12 + 1. The old magazine falls out at the start, with the bullets it still had.
- Grabbing a ledge, dying or losing both hands stops it. Then there's no magazine until he starts again.
- It's all in `WeaponState`: the server decides, and the player's own machine predicts it.
- Shells and magazines are `LoosePieceData`. `MatterManager.Eject` drops them into the loose matter, the same for everyone.
- [x] Reloading, the slide, the open grip, and his free hand getting a new magazine
- [x] Shells and dropped magazines
- [x] Dummies reload too
- [x] Checked with two players: all matter, blood and bodies the same on both, also after joining again mid-fight
- [x] Tested by the user: "works very well"
- [x] Real magazines instead of endless ones, and seeing your ammo: see below

## Hatches, weapons and the belt
Agreed with the user. Pistols, picking up, throwing, the hatches, magazines, the belt and the sign work; the rest is still to come.
- **One weapon in his hands.** It has the bullets that are in it, new or used. One button picks up or swaps, and he can throw it any time. It drops when he dies, for anyone to take.
- **Classes:** Melee, Light (pistol, SMG), Heavy (AK, shotgun, sniper) and Special (minigun, RPG). There are only two kinds of magazines, light and heavy. Special weapons never reload.
- **A magazine is one full reload.** The gun decides how many bullets that is. Reloading early loses what was left, and the one that falls out is scrap.
- **Magazines** come from the hatches, but only while there's a gun in the arena that takes them, and nobody can take his. He picks them up by himself when he's in reach and has room for one; otherwise they stay on the floor. He starts with 2 of each and carries up to 5 of each, both set per kind. Dying puts him back to the starting 2, whether he had more or less.
- **One kind of tool at a time,** grenades or molotovs. Each one he picks up is just one, up to that tool's `maxAmount` (starting at 2). Picking up the other kind drops all he had, one by one on the floor. They drop when he dies too.
- **Six hatches:** two in the ceiling, two in the pillar bottoms, two in the side walls. A random one blinks its lights (yellow, or red when a special weapon is coming), opens and spits something out with some speed, on a timer with a random range. The timer only runs during a round.
- The weapon he would get by pressing the button has a thin light line around it, only on his own screen. All others just glint, unless they're empty. Feedback like this is always local.
- Only he sees his own inventory, on a sign in the top stone. Everyone sees what's on his belt: one magazine of each kind, or two from 3 on.
- The sign also has his blood, in a tube that sloshes and leaks, and his breath, as a battery. A cigarette was drawn first, but those are the money.
- [x] Sign and belt drawn first and approved: "love all of that" (`Tools/Art/Inventory`)
- [x] Hatches and the gun on the floor drawn first and approved: "10x better"
- [x] Picking up, swapping, dropping and throwing: E or Y picks up, Q or the right bumper throws. The settings are in `WeaponHandlingConfig`
- [x] Hatches: `HatchManager` decides, `ArenaHatch` shows it, `HatchConfig` has the timing and what comes out. Its Inspector opens any of them right away and gives you any item; F6 and F7 go through all weapons
- [x] Checked: a gun keeps its bullets, its missing magazine and its blood, whoever has it. A thrown one hurts, and never ends up in a wall
- [x] Checked through Relay: both fight over the same guns and see the same, also after joining again. No gun ever disappears, also when someone leaves
- [ ] Tested by the user
- [x] What comes out is a shuffled pool with a set number of everything, not dice. When it's empty, the drops stop: there are always other ways to kill
- [x] The timer stops between rounds, and each round has its own pool, see [Rounds](Rounds_TODO.md)
- [x] AKs in the last pool
- [x] A special weapon in the last pool: the minigun
- [x] Magazines, the sign and the belt. `InventoryConfig` has how many he starts with and can carry, `PlayerSignConfig` how the sign looks
- [x] Tools have a window on the sign, empty until there are any
- [x] Checked: reloading takes one, does nothing without one, they stop at 5, and dying goes back to 2 and 2
- [x] Checked through Relay: guns, magazines, belts, bodies and blood the same on both, also after joining again
- [x] Heavy magazines out of the hatches
- [x] Eight melee weapons drawn (`Tools/Art/Weapons/melee.py`): shiv, brass knuckles, pipe, baseball bat, machete, fire axe, katana, chainsaw
- [x] Shiv: a stab every 0.2 seconds that cuts. Pipe: a slow swing over the shoulder that bruises hard and shoves
  - [x] Checked: 10 stabs or 7 hits with the pipe kill. The pipe takes no pixels off
  - [x] Checked through Relay: weapons, blood on them and a shiv stuck in someone the same on both, also after joining again
  - [x] Tested by the user: "they are good"
- [x] Brass knuckles, baseball bat, machete, fire axe, katana. Blades slice: a thin straight cut instead of a hole
  - [x] Checked, hits to kill: knuckles 9, bat 5, machete 3, katana 1 or 2, axe 1. All of them thrown, too
  - [x] Checked through Relay: the same on both, also after joining again
  - [ ] Tested by the user
- [x] The bat has a steel strap and a bolted plate, the user's idea, so it fits the heavy metal hits
- [x] A swing also hits a bit above and below the aim (`fan` on `MeleeData`); the exact aim comes first
- [x] Bat, axe and katana take both hands. Losing one drops them
- [x] Nothing he holds goes into the level: `WeaponBlocker` pulls it in with his arms, then tilts it up. Only for show, so hits and online play don't change
- [x] A swing stops where it touches a wall or the floor, with its sound and whatever flies off that surface. `impactStrength` on `MeleeLookData` is how much
  - [x] Checked: no weapon in the wall in any frame, standing, walking and swinging, and where swings touch stone
  - [x] Tested by the user: "looks great"
- [x] He sprints like a ninja with the katana (`isTrailing` on `WeaponLookData`), the user's idea
- [x] Sprint attacks leave afterimages from when he lets go until he slows down, like a dash. The user on the katana: "insane"
- [x] Sprint attacks, one for each melee weapon, the fists and the kick (`SprintAttackData`, drawn as poses in `Tools/Art/Weapons/sprint_assets.cs`)
  - Letting go too soon (`minTime`, 0.15 to 0.35 seconds per weapon) is just a normal attack, and he can't sprint until that's over
  - Hold attack or kick while sprinting to charge, let go to do it. The slower the weapon, the longer it takes. Any hit breaks the charge
  - After letting go he can't do anything until it's over, and much longer if he hit nobody
  - A hit freezes both for a blink and sends the other one flying. No screen shake: "sounds jarring, people will be doing this constantly"
  - Only from the ground, so wall kicks stay as they are
  - Whole-body turns alone look like "turning on a wheel": he has to bend at the hips, and his head stays on the target
  - [x] Checked: the rules above, no blood lost, and through Relay without a single correction
  - [x] Played by the user: katana "the best by far", pipe and brass knuckles good
  - [x] After that: the punch slides on a planted foot, the shiv is a weaker dash instead of a dive, the machete ends flat on the floor and the bat level, and nobody's legs go through the floor when he lies down
  - [x] A star runs down the katana's blade while he charges, and the whole blade lights up when he lets go (`isGleaming` on `SprintAttackData`, for anything with a blade)
  - [ ] Those changes, and the fire axe, tested by the user
  - [x] A stronger hit with a blade also makes the cut wider, so charging pays off. Normal swings have the same cuts as before
  - [x] Checked: early releases and charges, also through Relay without a correction
  - [ ] The katana kills with nearly every sprint attack, charged long or short. Decide if that's too strong
- [ ] Chainsaw: held down, runs on fuel, a special weapon
- [x] A thrown shiv sticks in someone and goes where he goes, until anyone pulls it out, that part comes off, or he dies or leaves. Blunt ones bounce off
- [x] Thrown blades only stick when they hit blade first. The handle bounces off and bruises (`stickAngle` and `thrownHandle` on `WeaponData`)
  - [ ] Tested by the user
- [x] A weapon is made of parts (`ItemLookData`): the pistol is a frame, slide, barrel and magazine. Each part has its place, and each weapon its own colors
- [x] Each single one knows if someone had it before (`isClaimed`), which decides who gives it a camo
- [ ] The Laser Sight card belongs to the player, not the weapon: it sits on the frame of any gun they hold, and is gone when they drop it. See [Cards](Cards_TODO.md)
- [x] Weapons can be painted, part by part. Whoever picks a weapon up first gives it his paint, and it keeps that whoever has it next, also on the floor
  - `zones` on `ItemLookData` says what gets painted in one go, and with which paints. New paints go at the end of a list, because weapons remember their place in it. `PaintData` is one color or camo, `WeaponPaint` packs a whole weapon into one number. All of it is made by `Tools/Art/Weapons/paint_assets.cs`
  - [x] Checked through Relay: taken, dropped, stolen and given, drawn exactly the same on both
  - [x] The colors and camos looked at by the user: "all look great honestly no notes you utterly killed it"
  - [x] Holographic, the user's idea and the rarest of all, on every part. The same foil as on the cards (`Foil_Include`). It shifts when the weapon turns or moves. `finish` on `PaintData` makes a paint more than a color, and `PixelBody` marks it in the alpha of its palette for the shader
  - [x] Holographic seen by the user: "that looks insane"
  - [x] Gold shines: light sweeps over it, and small stars sparkle past its edge, so even 4 pixels of it look expensive
  - [x] The gold seen by the user: "love how light affects it"
  - [x] Buying and choosing them, see [Currency](Currency_TODO.md)
  - [ ] The sign in the arena still shows plain weapons, because it has its own, finer drawings
  - [ ] The magazine in his hand and the one that falls out stay plain
- [x] The next guns drawn, and approved: "0 notes" (`Tools/Art/Weapons/guns.py`)
- [x] AK, SMG and shotgun (`Tools/Art/Weapons/guns_assets.cs`, which leaves numbers tuned by hand alone)
  - AK: balanced, a bit inaccurate. SMG: weak bullets, 25 a second, wild. Shotgun: 6 pellets, slow, throws him back
  - A long gun is held in two places (`isLong`, `frontHold` and `backHold` on `WeaponLookData`), and his arm covers the stock, says the user
  - [x] Measured, shots and seconds to kill from 2, 8 and 16 units: pistol 5, 7, 10 (0.8 to 1.6 s). SMG 12, 26, 43 (0.6 to 2 s). AK 5, 5, 7 (0.7 to 1 s). Shotgun 1.6, 3, 7 (1.3 to 5.3 s)
  - [x] A shotgun blast to the face didn't kill, the user noticed: every pellet hit, but only took skin. They go 3 layers deep now, so one stops at the bone, and only a second one in the same spot gets through. That's why it's deadly up close and not from far away
  - [x] Measured, how many of 10 die from one blast to the face / the chest: 10 / 9 from 16 pixels, 6 / 9 from 40, 4 / 5 from 100, 1 / 1 from 200. The shotgun's numbers above are from before that
  - [x] Checked through Relay: the same shots, bullets and magazines on both, and no corrections from firing
  - [x] Guns don't queue shots: a press only counts up to 0.1 seconds before the gun is ready (`earlyPressTime` on `WeaponHandlingConfig`). The user noticed it on the shotgun
  - [x] In the hatches from round 3 on, with heavy magazines from round 4
  - [x] Played by the user: "all seems pretty good"
  - [ ] Sounds, see [Audio](Audio_TODO.md)
- [x] Sniper: very accurate and fast, straight across the map, 1.4 seconds between shots, 5 bullets, heavy magazines (`Tools/Art/Weapons/sniper_assets.cs`)
  - Goes through one person by itself (`pierces` on `AttackData`), and each Piercing card adds one more. The bolt goes back by itself after a shot
  - [x] Measured, how many of 10 die from one shot to the chest / the head: 10 / 8 from 2 units, 8 / 9 from 8, 6 / 9 from 20. Never from one to the leg
  - [x] Drawn bigger, because the user couldn't tell it from the shotgun: 31 by 8 pixels instead of 24 by 6, with a scope (made smaller after the user saw it) and a long bare barrel. It sticks out 29 pixels from his shoulder, the shotgun 21. `heldForward` on `WeaponLookData` holds a gun further out than the canvas allows
  - [x] One in the hatches of round 5, on the shelf GUNS, and METAL, WOOD, SCOPE and GRIP can be painted
  - [ ] Its icon on the sign is new and wasn't seen by the user yet
  - [ ] Tested by the user
  - [ ] Sounds. It's silent except for the empty click
- [ ] RPG: quite accurate, slow, not much drop. Piercing does nothing for it. On his shoulder
- [x] Minigun, the first special weapon (`Tools/Art/Weapons/minigun_assets.cs`): 200 bullets, 25 a second, never reloads
  - Its barrels speed up for 0.7 seconds while the trigger is held, and only then it fires. Letting go slows them down just as fast (`spinUpTime`)
  - He runs at 80% of his speed with it (`carriedSpeed` on `WeaponData`)
  - While it fires, and not while it winds up, it shoves him away from where he aims (`steadyPush`). It comes on top of his walking, so his feet can't cancel it. The user's idea, instead of being slow in every direction
  - [x] Measured: 3.4 units a second walking into the shots, 7.8 away from them, 2.2 backward standing still, 5.6 when it isn't firing. Aiming up it does nothing. Through Relay with lag: no corrections
  - He holds it at his hip, one hand on the grip and the other on the handle on top. `hangShift` on `WeaponLookData` is where a gun hangs and turns, from his shoulder
  - [x] Drawn bigger after the user's note: 31 by 13 pixels instead of 24 by 9
  - Special weapons can't be reloaded (`IsReloadable`), and the hatches don't give magazines because of them
  - [x] Measured, shots and seconds to kill: 8 (0.3 s) from 2 units, 11 (0.4 s) from 8, 18 (0.7 s) from 16
  - [x] One in the last hatch pool, with the red light, on the shelf BIG, and METAL, BARRELS and AMMO can be painted
  - [ ] Its icon on the sign is new and wasn't seen by the user yet
  - [ ] Tested by the user
  - [ ] Sounds: spinning up, the shots, slowing down. It's silent
- Special guns only have the ammo they come with
- [x] Grenades, see above
- [ ] Molotovs
- [ ] Special weapons

## Explosions
One system for anything that explodes. `ExplosionManager.Explode` gets a kind, a place and who did it. A new kind is a new `ExplosionData` and `ExplosionLookData`, and a line in `ExplosionRegistry`.
- The server works out how far the blast has to travel to every pixel around it (`BlastMap`): through the open, around corners, slower through loose matter, never through the level. Everything uses that, so a platform or a heap is cover.
- It tears whoever is close, mostly on the side that faces it (`BlastWounds`), and throws bodies, pieces, weapons and loose matter. Heavy things get less speed. A weapon that gets thrown hurts like one that was thrown by hand.
- The fire, the smoke and the burning drops are only for show (`Explosion`, `Explosion_Shader`). Fire that spreads will be a system of its own, for the molotov.
- Scorch marks go on floors, walls and ceilings, next to those of the rays (`BurnMarks`).
- To try it: F12 explodes where you aim, and `ExplosionManager` has buttons.
- [x] The look drawn first and approved (`Tools/Art/Weapons/blast.py D`): a fireball and burning drops. Shrapnel drawn as spikes was turned down, it "looks like rays"
- [x] Checked, from his middle: dead up to about 20 pixels, about half his health at 32, 75% at 40, and only thrown from 60 on
- [x] Checked: nobody on top of a platform is hurt by one under it, and no matter or blood is lost
- [x] Checked through Relay: matter, blood, bodies, weapons and scorch marks the same on both, also for someone who joins later
- [x] Five people blown up at once were more than one message can hold, and all their matter was lost. It goes out in parts now
- [x] Five people at once took 46 ms for the blast, and the worst frame around it 61 ms. Now it's 30 and about 38, in the editor. The first blast of a session still takes about 75
  - What comes loose is found three times as fast, because every pixel's neighbors are remembered (`PixelBody.GetNeighbors`)
  - A body goes to the graphics card once per frame, however often it was torn (`PixelBody.UploadChanges`)
  - Loose matter works out its flights 2.5 times as fast. Compared with the old code over 3,600 clumps: the same to the pixel
  - Building the pieces that come off is the most expensive part now, about 0.8 ms each
- [x] Played by the user: "beyond perfect"
- [x] A sound (`sound` on `ExplosionLookData_Grenade`)

## Grenades
- G on the keyboard, the right bumper on a gamepad. Throwing a weapon moved to down on the D-pad.
- The pin comes out right away, and the fuse burns from then on, also in his hand. Letting go throws it, and waiting too long blows him up. Agreed with the user, so you can hit someone exactly.
- A small red light blinks faster and faster, for everyone to see.
- While he does it, his weapon is in his other hand, and he can't attack or hang on a ledge. He can run and jump.
- If he dies or loses that hand, it falls down and still goes off. What's left on his belt lies there for anyone.
- `ToolData` is everything about one kind: how many he can carry, the fuse, the throw and which explosion. `ToolLookData` has its poses, its light, and what falls off. A molotov is another one of these.
- It has a `WeaponID` and a `WeaponData` like a weapon, so the shop, paint and the save work for it. `PlayerToolController` cooks and throws it, `DroppedTool` is one that nobody holds.
- It breaks into its own pixels: they glow, cool down, and land in its paint.
- [x] Poses and throwing filmed first and approved (`Tools/Art/Weapons/grenade_film.cs`)
- [x] Pulling the pin, cooking, throwing and blowing himself up
- [x] Picked up by himself while there's room, on his belt, and in the window of the sign
- [x] Out of the hatches from round 3 on: 1, 2 and 2 of them
- [x] BODY and TOP can be painted, on the THROWN shelf
- [x] A kick finds small things at his feet, grenades and magazines, without hitting them exactly. Field Goal works on everything that lies around
- [x] Bots run away from a lit one
- [x] Checked through Relay: both cook and throw at once, and the client blows himself up. The same on both, and no corrections from throwing
- [x] Played by the user: "works perfectly"
- [ ] Sounds: the pin and the throw (`ToolLookData_Grenade`), and hitting the floor (`dropSound` on `WeaponLookData_Grenade`)
- [x] Bots throw them, cooked so they go off right after they land. Checked: 8 of 15 went off next to someone, none next to the thrower
- [ ] Molotov, with fire that spreads

## Weapons
- [x] Pistol: semi-automatic, fires 9mm
- [x] Pistol tested by the user
- [x] Shotgun

## How hard something hits
- Damage comes from speed. How a bullet flies is the same as for everything else (`Flight`, see [Cards](Cards_TODO.md)), and its material decides what air takes from it. The hole gets smaller as it slows down, and it goes in less deep.
- `speed` on `AttackData` is the speed at which it hits as hard as its numbers say. Buckshot has more and smaller pellets (60% of the wound), and its spread is what makes it weak from far away.
- A thrown weapon hits harder or softer by its speed too (`throwPower` on `WeaponHandlingConfig`).
- [x] Measured on December 31, when 40% blood loss was lethal: a pistol takes 5 to 6 body shots from 1 and from 8 units. Buckshot takes 3 from 1 unit and 8 from 8. The user has made it 50% since, so it's a bit more now
- [x] Throwing: it starts in front of the shoulder, on the line he aims along. It used to start at the hip and hit the floor early. Speed 26, lift 6 and reach 14 are set by the user
- [ ] Tested by the user
