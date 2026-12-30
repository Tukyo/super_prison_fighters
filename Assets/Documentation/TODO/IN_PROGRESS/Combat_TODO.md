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
- [ ] Hitboxes that stay on the player, for melee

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
