# Gore

Bullets tear the actual pixels they hit: jumpsuit or skin, then muscle, then bone or an organ. Dismemberment is live and can happen anywhere, like a pixel version of Metal Gear Rising. Nothing is a pre-made limb.

## How wounds work
- Each pixel of the body holds its skin, muscle and bone. Organs count as bone's layer, but don't hold anything together.
- A bullet hits the exact pixel in its way, or flies past. The body's collider only matters for moving around the level.
- The server remembers how each body was posed, so it checks the pose the shooter was looking at.
- A wound is a few small numbers (where, size, depth, seed). Every machine tears the same pixels from them, so only those are sent.
- Someone who joins late gets the list of wounds and ends up with the same body. Respawning clears it.

## Step 1: wounds
- [x] `PixelBodyData_Anatomy`: muscle, bones, brain, lungs, heart, liver and gut, cut from the approved drawing; every segment's bone connects to the chest
- [x] `PlayerDamageController`: decides on the server where a hit tears the body, and shares it
- [x] `PixelBody`: finds the pixel a bullet hits, tears it, heals it
- [x] `GoreConfig`: how tough muscle and bone are
- [x] `AttackData`: wound size, reach and depth, per projectile
- [x] Can Die on `HealthController`, off on the dummy, so he can be taken apart
- [x] Checked through Relay: every torn pixel identical on both machines, also after joining late
- [x] Bullets hit pixels and not the collider, and are drawn all the way to where they stop
- [x] Checked: 283 of 400 bullets stopped exactly on a pixel, the other 117 touched none; online, every hit the shooter saw counted
- [x] No pushback when hit; cloth, blood, bone chips or bits of organ fly off instead of sparks
- [x] Tested by the user: dug a tunnel through the dummy

## Step 2: dismemberment
- [ ] After each hit, whatever bone no longer connects to the torso comes off as it is
- [ ] `SeveredPiece`: its own object with its wounds and physics; bodies stay when someone dies and can still be shot
- [ ] Losing the head, or being cut in half: dies
- [ ] Losing the off hand or arm: can't hang or brace
- [ ] Losing the gun arm: the gun moves to the other hand; losing both: can't shoot
- [ ] Losing a leg: can't sprint or slide
- [ ] Losing both legs: crawls, and can still shoot

## Later
- [ ] Blood that sprays, bits that fly off, and stains on the level
- [ ] Flinching when hit
- [ ] Extra damage for the brain and heart
