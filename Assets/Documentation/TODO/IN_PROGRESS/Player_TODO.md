# Player

Fast, tight platforming on our own movement code. The body is kinematic and moves by box casts, never by physics forces, so it stays predictable and is easier to take online.

## Architecture
- [x] `InputManager`: owns the input actions and hands them out by name (`Player/Move`)
- [x] `PlayerController`: collects input, runs one movement tick when `PlayerNetworkController` asks, drives the body's look
- [x] `PlayerMovementConfig`: every speed, jump and collision value, in one asset
- [x] `PlayerState`: Idle, Jogging, Sprinting, Jumping, Falling, Wall_Sliding, Crouching, Sliding, Hanging, Climbing, Dead

## Movement
- [x] Jog by default, sprint while holding Shift or the left stick; separate ground and air acceleration
- [x] Letting go of sprint in the air keeps the speed until landing; jogging has a calmer run animation and tires him less
- [x] Jog and sprint tested by the user
- [x] Jump set by height and time to the top; letting go early gives a short hop
- [x] Coyote time and jump buffering
- [x] Wall slide and wall jump, with steering ignored briefly after the kick-off
- [x] Tested by the user: feels right

## Ledges
No layer needed: a ledge is anything solid beside him with open space on top.
- [x] Coming within reach of a ledge in the air grabs it, also when falling past from above; pushing away or down doesn't
- [x] Walking off an edge and letting go doesn't grab it, only pushing back toward it does
- [x] Holding toward it the whole time climbs straight up; letting go hangs. From hanging, a press toward it, up or jump climbs; away, down or crouch drops; away and jump together leaps off
- [x] Jumping toward a platform from too close used to carry him underneath it, which was why grabbing felt hard; now he waits at its edge until he can reach it
- [x] Checked: every full jump at a ledge 130 to 145 pixels high grabs it, from any distance, jogging or sprinting
- [x] Hanging uses a free hand, so he can shoot; with a two-handed weapon he only climbs
- [x] A low ceiling on top leaves him crouched
- [x] Checked: every case, 20,000 random ticks, and two players through Relay with no disagreements
- [x] Ledges tested by the user: "like perfect now"
- [ ] Hanging needs an arm that hasn't been cut off, and losing the hand drops him

## Collision
- [x] Horizontal then vertical box cast against everything solid: Ground, Wall and Ceiling layers
- [x] Only the Wall layer can be slid down and jumped off
- [x] Clipping a corner pushes the body back out

## Body
A prisoner in a jumpsuit, fighting in a dystopian arena for escape.
- Parts (head, hair, torso, arms, legs, shoes) can be swapped for customization.
- Segments (hand, forearm, thigh and so on) are only for movement.
- Damage ignores both: cuts can happen anywhere, and bone is what holds the body together.

- [x] `PixelBodyData`: the pixels of one part, or of a weapon held in the hands
- [x] `PixelBody`: puts the parts together and draws them
- [x] `PlayerLookConfig`: jumpsuit per player, the other colors, and shoulder height
- [x] Arms and gun turn with the aim, and shots start from the shoulder
- [x] Checked against the approved drawing: 457 of 458 pixels match
- [x] Tested by the user: looks great
- [x] `PlayerPoseController`: bends hips, knees and ankles for running, jumping, falling and wall sliding; the body drops so a foot always touches the ground
- [x] `PlayerPoseConfig`: every angle, the length of a run cycle and how fast poses blend
- [x] Poses aren't sent online; each machine works them out from the movement it sees
- [x] Aiming steeply up puts the arms behind the head, so they don't cover the face
- [x] Landing bends the knees, wall sliding works the legs, and the gun's recoil pushes the arms (visual only)
- [x] `PlayerVitalsController`: exertion from running, jumping and wall sliding makes him breathe faster and deeper; doesn't affect gameplay yet
- [x] Arms bend at the elbow; on a wall slide, any hand the weapon doesn't need braces against the wall
- [x] With no weapon, arms hang at his sides and swing while running
- [ ] A hand that was cut off can't brace
- [x] Hold to crouch (Ctrl, S, C or B): hitbox goes from 45 to 33 pixels, slower walking, no standing up without room
- [x] Crouching at 90% of sprint speed or more starts a slide, about 168 pixels long; it ends in a crouch, and jumping out keeps the speed
- [x] Checked: 20,000 random ticks never escaped the level, and crouching adds no wall overlaps
- [x] Crouch and slide tested by the user
- [x] Kick sliding, kept on purpose: shooting away from the slide pushes him along, and fast enough clicking keeps it going forever (each shot adds 1.5 speed, friction takes 1.35 between shots). Don't fix it
- [x] Poses tested by the user: "beyond perfect"
- [ ] Muscle, bone and organs, shown where the body is hit
- [ ] Dismemberment: what is cut off becomes its own object with physics
- [ ] More than one version of each part
- [ ] Color picker for each clothing item, hair and skin

## Still to do
- [ ] Remove the input actions we don't use (Previous, Next, Interact)
- [x] Player prefab: `Prefab_Entity_Player`, with Body and Weapon children
