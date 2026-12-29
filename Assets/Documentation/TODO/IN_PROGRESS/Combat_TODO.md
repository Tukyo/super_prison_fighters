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
- [x] `AttackData`: what it hits with (size, damage, knockback, speed, lifetime, what stops it)
- [x] `AttackHitbox`: the shared hitbox; sweeps every tick so fast bullets can't skip through anything, and starts at the shoulder so a gun poking through a wall still hits the wall
- [x] `WeaponData`: how it fires (fire mode, interval, bullets per shot, spread, kick, burst, hands needed), plus its attack and its look
- [x] `WeaponLookData`: how the weapon looks (pixels, muzzle, flash)
- [x] `AttackLookData`: how the attack looks (bullet, sparks), so it follows the projectile and not the gun
- [x] `WeaponRegistry`: looks weapons up by `WeaponID`
- [x] Fire modes: Automatic, Semi_Automatic, Burst
- [x] `PlayerWeaponController`: aiming and firing
- [x] `HealthController` and `HealthConfig`: damage, death and respawn
- [x] `MuzzleFlash_Shader`, `Bullet_Shader`, `Spark_Shader`
- [x] `SparkEffect`: moves the sparks, which bounce off Ground, Wall and Ceiling; the shader draws them
- [x] Practice dummy: the player prefab with Is Dummy ticked (temporary)
- [x] Bullets are drawn from the visible gun tip and merge onto their real path; the user likes the natural spread this gives, so leave it
- [ ] Hitboxes that stay on the player, for melee

## Weapons
- [x] Pistol: semi-automatic, fires 9mm (25 damage)
- [x] Pistol tested by the user
- [ ] Shotgun, as data only
