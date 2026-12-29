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

## How cuts work
- After every hit, the bone that still connects to the ribs is what's left of him. Every other stretch of bone comes off, and takes the flesh nearest to it.
- Arms, legs, neck and head only connect at their joints, not where they happen to overlap in the drawing.
- A cut-off piece keeps its pixels, wounds and pose. The server moves it, and it can be shot apart further. It only touches the level.
- Every machine takes the same pixels off the body by itself; only the piece and its movement are sent.

## Step 2: dismemberment
- [x] `PixelSplitter`: finds what no longer hangs on, about 0.4 ms per hit
- [x] `SeveredPiece`: cut-off pieces, and the body of someone who died
- [x] Losing the head, or being cut in half: dies
- [x] Losing the off hand or arm: can't hang or brace; loses his grip if he was hanging
- [x] Losing the gun hand: the other one takes the gun; losing both: can't shoot
- [x] Losing a leg: can't sprint or slide, and hops
- [x] Losing both legs: sits on what's left and drags himself, can't jump, can still shoot
- [x] Checked: after 972 random hits nothing was ever left floating; through Relay every body and piece matched on both machines, also after deaths and joining late
- [x] Tested by the user
- [ ] A real crawl for when both legs are gone

## Step 3: ragdolls and dropped gear
- [x] `RagdollBones`: ten bones with joints at the neck, shoulders, elbows, hips and knees; hands and feet move with the bone before them
- [x] A body, or any piece with more than one bone, goes limp; the server moves the bones and sends them
- [x] Anything that only wobbles in place locks after half a second, and wakes when shot. Something wedged gives up sooner the longer it shakes
- [x] `DroppedWeapon`: left behind on death or when both hands are gone; bullets knock it around and never break it
- [x] Bodies never disappear and can always be shot apart. One that lies still does nothing until something touches it, so 200 with a fight on top run at 3.3 ms a frame and 1,000 at 7.9. The limit of 1,000 is only a safety net
- [x] Bullets check a small map of where a resting body lies before its pixels: 17 times faster, and 6,000 test shots all gave the same result
- [x] Joining a match with 400 bodies on the floor takes about 4 seconds, and every pixel matches
- [x] Checked through Relay: every body, limb and gun lies the same on both machines, also after joining late
- [x] Ragdolls tested by the user, with a whole floor of them
- [ ] Picking up a dropped weapon

## Step 4: blood is his life
Settled with the user. 5,000 ml in a body, dead at 40% lost, one flying pixel is 10 ml, nothing made or lost.
- [ ] Blood replaces health; losing the head or being cut in half still kills at once
- [ ] Wounds spurt with the heartbeat and stop after about 3 seconds; what's lost stays lost until respawning
- [ ] Big cuts and the heart bleed far more, so vital organs matter by themselves
- [ ] Pieces take their share and bleed it out

## Step 5: stains
- [ ] Blood soaks into the pixels it lands on, deeper in the direction it was flying, and pushes on when they're full
- [ ] Every player sees the same stains
- [ ] Decide how much blood a pixel of level can hold

## Later
- [ ] Flinching when hit
- [x] `OMIT` ~~Extra damage for the brain and heart~~ → bleeding in step 4 takes care of it
