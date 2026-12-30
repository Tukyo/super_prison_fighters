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
- The reload time is on `WeaponData`. R or X on a gamepad. Magazines are endless for now.
- The bullet in the chamber stays, so an early reload gives 12 + 1. The old magazine falls out at the start, with the bullets it still had.
- Grabbing a ledge, dying or losing both hands stops it. Then there's no magazine until he starts again.
- It's all in `WeaponState`: the server decides, and the player's own machine predicts it.
- Shells and magazines are `LoosePieceData`. `MatterManager.Eject` drops them into the loose matter, the same for everyone.
- [x] Reloading, the slide, the open grip, and his free hand getting a new magazine
- [x] Shells and dropped magazines
- [x] Dummies reload too
- [x] Checked with two players: all matter, blood and bodies the same on both, also after joining again mid-fight
- [x] Tested by the user: "works very well"
- [ ] Later: 3 magazines for a gun you find, two of them on his waist; starting with fists; melee weapons, grenades, molotovs and other guns
- [ ] Later: seeing your ammo

## Weapons
- [x] Pistol: semi-automatic, fires 9mm
- [x] Pistol tested by the user
- [ ] Shotgun, as data only
