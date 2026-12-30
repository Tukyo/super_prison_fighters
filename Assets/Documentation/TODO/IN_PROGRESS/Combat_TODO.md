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
- [x] `AttackData`: what it hits with (size, wounds, speed, lifetime, what stops it)
- [x] `AttackHitbox`: the shared hitbox; sweeps every tick so fast bullets can't skip through anything, and starts at the shoulder so a gun poking through a wall still hits the wall
- [x] `WeaponData`: how it fires (fire mode, interval, bullets per shot, spread, kick, burst, hands needed), plus its attack and its look
- [x] `WeaponLookData`: how the weapon looks and sounds (pixels, slide, muzzle, flash, shells, shots and reloading)
- [x] `AttackLookData`: how the attack looks (bullet) and how hard it hits surfaces, so it follows the projectile and not the gun
- [x] `WeaponRegistry`: looks weapons up by `WeaponID`
- [x] Fire modes: Automatic, Semi_Automatic, Burst
- [x] `PlayerWeaponController`: aiming and firing
- [x] `HealthController` and `HealthConfig`: death and respawn; health is how much blood he has left
- [x] `MuzzleFlash_Shader`, `Bullet_Shader`, `Impact_Shader`
- [x] `SurfaceData` and `SurfaceRegistry`: what flies off each surface (Metal, Stone, Wood); the attack only decides how hard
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
- Hits shove him and show for a moment, but never take control away.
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
- **Magazines** come from the hatches, and nobody can take his. He picks them up by himself when he's in reach and has room for one; otherwise they stay on the floor. He starts with 2 of each and carries up to 5 of each, both set per kind. Dying puts him back to the starting 2, whether he had more or less.
- **One kind of tool at a time,** grenades or molotovs. Each one he picks up is just one, up to that tool's `maxAmount` (starting at 2). Picking up the other kind drops all he had, one by one on the floor. They drop when he dies too.
- **Six hatches:** two in the ceiling, two in the pillar bottoms, two in the side walls. A random one blinks its lights (yellow, or red when a special weapon is coming), opens and spits something out with some speed, on a timer with a random range. The timer only runs during a round.
- The weapon he would get by pressing the button has a thin light line around it, only on his own screen. All others just glint, unless they're empty. Feedback like this is always local.
- Only he sees his own inventory, on a sign in the top stone. Everyone sees what's on his belt: one magazine of each kind, or two from 3 on.
- The sign also has his blood, in a tube that sloshes and leaks, and his breath, as a battery. A cigarette was drawn first, but those are the money.
- [x] Sign and belt drawn first and approved: "love all of that" (`Tools/Art/Inventory`)
- [x] Hatches and the gun on the floor drawn first and approved: "10x better"
- [x] Picking up, swapping, dropping and throwing: E or Y picks up, Q or the right bumper throws. The settings are in `WeaponHandlingConfig`
- [x] Hatches: `HatchManager` decides, `ArenaHatch` shows it, `HatchConfig` has the timing and what comes out. Its Inspector opens any of them right away
- [x] Checked: a gun keeps its bullets, its missing magazine and its blood, whoever has it. A thrown one hurts, and never ends up in a wall
- [x] Checked through Relay: both fight over the same guns and see the same, also after joining again. No gun ever disappears, also when someone leaves
- [ ] Tested by the user
- [ ] The timer stops between rounds, once there are rounds
- [x] Magazines, the sign and the belt. `InventoryConfig` has how many he starts with and can carry, `PlayerSignConfig` how the sign looks
- [x] Tools have a window on the sign, empty until there are any
- [x] Checked: reloading takes one, does nothing without one, they stop at 5, and dying goes back to 2 and 2
- [x] Checked through Relay: guns, magazines, belts, bodies and blood the same on both, also after joining again
- [ ] Heavy magazines out of the hatches: their weight in `HatchConfig` is 0 until a gun takes them
- [x] Eight melee weapons drawn (`Tools/Art/Weapons/melee.py`): shiv, brass knuckles, pipe, baseball bat, machete, fire axe, katana, chainsaw
- [ ] Shiv and pipe
- [ ] Brass knuckles, baseball bat, machete, fire axe, katana
- [ ] Chainsaw: held down, runs on fuel, a special weapon
- [ ] Thrown blades stick into people, blunt ones bounce off
- [ ] Each weapon has its own colors, and each single one remembers its camo, next to its bullets
- [ ] Later: camos as part of customizing, gold being the hardest to get. Whoever picks a weapon up first gives it his camo, and it keeps that whoever has it next
- [ ] An AK, for the heavy magazines
- [ ] Grenades and molotovs
- [ ] Special weapons

## Weapons
- [x] Pistol: semi-automatic, fires 9mm
- [x] Pistol tested by the user
- [ ] Shotgun, as data only
