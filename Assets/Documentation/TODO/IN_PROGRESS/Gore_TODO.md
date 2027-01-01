# Gore

Bullets tear the actual pixels they hit: jumpsuit or skin, then muscle, then bone or an organ. Dismemberment is live and can happen anywhere, like a pixel version of Metal Gear Rising. Nothing is a pre-made limb.

## How wounds work
- Each pixel of the body holds what he wears, his skin, muscle and bone. Organs count as bone's layer, but don't hold anything together.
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
- [x] No pushback when hit; no sparks off bodies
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
- [ ] A real crawl, already from the first lost leg (the user's idea, later): no jumping and no movement tricks, only crawling. Shooting still works, maybe also swinging a one-handed weapon

## Step 3: ragdolls and dropped gear
- [x] `RagdollBones`: ten bones with joints at the neck, shoulders, elbows, hips and knees; hands and feet move with the bone before them
- [x] A body, or any piece with more than one bone, goes limp; the server moves the bones and sends them
- [x] Anything that only wobbles in place locks after half a second, and wakes when shot. Something wedged gives up sooner the longer it shakes
- [x] `DroppedWeapon`: left behind on death or when both hands are gone; bullets knock it around and never break it
- [x] Bodies never disappear and can always be shot apart. One that lies still does nothing until something touches it, so 200 with a fight on top run at 3.3 ms a frame and 1,000 at 7.9
- [x] Bullets check a small map of where a resting body lies before its pixels: 17 times faster, and 6,000 test shots all gave the same result
- [x] Joining a match with 400 bodies on the floor takes about 4 seconds, and every pixel matches
- [x] Checked through Relay: every body, limb and gun lies the same on both machines, also after joining late
- [x] Ragdolls tested by the user, with a whole floor of them
- [x] Bodies fall over instead of folding up: the shot tips him over his feet, and his legs hold him straight for the first half second (`toppleSpeed`, `stiffTime` on `GoreConfig`). Before, 4 of 12 ended up lying flat, now 10 of 12
- [x] The new fall tested by the user: "works great"
- [x] Picking up a dropped weapon, see [Combat](Combat_TODO.md)

## How blood works
- A body holds 5,000 ml and dies at 50% lost (`lethalLoss` on `BloodConfig`, set by the user; it was 40%). What's left stays in the body and comes out when it's shot. A piece takes its share with it, which doesn't bring him closer to death: he is that much smaller now. Only bleeding does.
- Every pixel a bullet tears bleeds by the deepest thing it opened: flesh a little, organs a lot, the heart most. A cut also bleeds for every pixel that came off, on both sides.
- About a third sprays out along with the bullet. What the torn clothes soak up comes out of that third, never out of the spurts. The rest gathers behind the wound and leaves with every heartbeat, which speeds up as he runs low, and stops after 3 seconds. The dead and loose pieces have no heartbeat, so it just runs out.
- Blood leaves as strands. The front is faster, so a strand stretches and snaps into drops of one to four pixels. A pixel in the air is always 10 ml.
- Blood lands on whatever is in its way: the level, loose matter, bodies and guns. It belongs to the pixel it soaked into and goes wherever that pixel goes. A full pixel pushes it on, mostly the way it was flying: 5 ml in the level, 12 ml in loose matter and on bodies and guns.
- A pixel on the underside of the level that holds a whole drop more than it soaks up lets go of one now and then (`dripDelay` on `BloodConfig`), until it has nothing left to spare. The server picks when. The drop is real blood and stains what is below.
- The server flies the drops and says what each one hit, because bodies move. Soaking in only uses whole numbers, so every machine ends up with the same stains. Someone who joins late gets all of them.

## Materials
- **One asset for everything a material is:** `MaterialData`, listed in `MaterialRegistry`. Tags (metal, organic, eaten by acid), weight, air resistance, bounce, slide, toughness in a body, how it comes off, how it lands, its sound, and what splinters off when the level is made of it (`ImpactData`).
- **One rule for everything that flies:** gravity is the same for all of it, and air slows it down. Bullets and shards use the same numbers through `Flight`. Along what it bounces off, it loses speed by how hard it hits (`friction` on `MaterialData`). Twice as fast is slowed down four times as much, in every direction, and heavy things less than light ones.
- **Big piles are fast:** a bit that starts buried remembers how deep, so its neighbors don't search for the open again (`MatterGrid`). A body is only searched where it still has pixels (`PixelBody`). An explosion in a pile of 13,000 pixels went from 190 ms to 26. Both give exactly the same result as without the shortcut.
- Blood adds weight (`bloodWeight` on `MatterConfig`). A dry scrap of clothes flutters, a soaked one falls almost like flesh.
- What acid or fire turns a material into comes with the first card that needs it.
- [x] Checked: every material's flight, and through Relay the same blood and matter on both, to the pixel

## How loose matter works
- One exception: what melts between rounds. Part of a body goes up in smoke, see [Rounds](Rounds_TODO.md).
- Matter is never destroyed. Every pixel a bullet tears off a body comes off as itself: up to six from one spot, because every layer is a pixel of its own.
- Torn pixels of one material that touched stay together as a clump. How big, how fast and how bouncy is set per material: bone snaps off and flies, organs slump out, cloth slows down in the air.
- Bits fly in arcs and slide on a little: flesh from a bullet lands about 80 pixels away, it was 16 (`speed`, `slide` and `bounciness` on `MaterialData`, `lift` on `MatterConfig`).
- Clothes tear about as wide as the wound, and the scraps are soaked in what the wound bleeds (`clothSoak` on `BloodConfig`), so gore reads as gore and not as confetti. It comes out of the blood the wound loses anyway.
- Clumps land on the level and on each other, slide off anything steep, and stay. They don't cost anything while they lie there. Players walk through them.
- What lands and then slides off an edge speeds up on the way down like everything else.
- Shells and magazines are loose matter too. They fall over instead of standing on end, and slide off each other instead of stacking up.
- Bullets go through lying matter and knock it away, and what lay on top drops down.
- The server sends each clump with its pixels, about 100 bytes a shot. Every machine works out right away where it ends up, with whole numbers only.

## Step 4: blood is his life
- [x] `BloodConfig`: every setting. `BodyBlood`: the blood in a body or piece, and its wounds
- [x] Blood replaces health; losing the head or being cut in half still kills at once
- [x] Wounds spurt with the heartbeat and stop after 3 seconds; what's lost stays lost until respawning
- [x] Organs, the heart and cuts bleed more, so they matter by themselves
- [x] Pieces take their share and bleed it out
- [x] Blood flies in strands
- [x] Checked with 20 dummies per count: 3 body shots killed 2, 4 killed 6, 5 killed 18, 6 killed 19. Shooting off a leg killed 6 of 20
- [x] Tested by the user: feels ok for now, look at it again once there are more weapons

## Step 5: stains
- [x] `BloodManager`: flying drops and what they hit. `BloodStains`: what soaked into the level and loose matter
- [x] Blood soaks into the pixels it lands on, deeper in the direction it was flying, and pushes on when they're full
- [x] Bodies, guns and loose matter take blood too
- [x] Every player sees the same stains; checked through Relay on one PC, also after joining in the middle of a fight
- [x] F5 clears them, along with the bodies
- [x] Blood drips from the underside of a soaked platform
- [x] Checked: no blood made or lost while 50 pixels drip, and the same stains on two machines through Relay, also after joining while it drips
- [x] Dripping seen by the user: "looked great"
- [x] Tested by the user, also how much a pixel of level holds

## Step 6: loose matter
- [x] `LevelManager` and `LevelPixels`: the level, the matter lying in it and the blood in both, as pixels
- [x] `MatterManager`, `MatterGrid` and `ClumpData`: what comes off, flies, lands and gets shot around
- [x] `MaterialData` per material, in `MaterialRegistry`; `MatterConfig` for the rest. They replace the made-up bits that used to fly off bodies and vanish
- [x] Dropped guns and bodies have no limit anymore; the oldest used to be deleted
- [x] Checked after 56 deaths: every pixel of matter and every ml of blood was still there, 122,840 and 370,000
- [x] Checked through Relay on one PC: all matter, and all blood on bodies, guns, matter and level, the same on both machines, also after joining in the middle of a fight
- [x] Six dummies fighting ran at 2.3 ms a frame; 1 in 100 frames took over 15 ms
- [x] Tested by the user: "looks pretty insane"
- [ ] Players kicking it around

## Later
- [x] Flinching when hit, also by bullets and blades. The bigger the wound, the more he's thrown back (`fullFlinchWound` on `PlayerPoseConfig`). Automatic guns don't keep him shaking. Only for show, and every machine does it by itself
  - [ ] Flinching from bullets and blades tested by the user
- [x] `OMIT` ~~Extra damage for the brain and heart~~ → bleeding in step 4 takes care of it
