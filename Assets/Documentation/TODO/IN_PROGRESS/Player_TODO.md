# Player

Fast, tight platforming on our own movement code. The body is kinematic and moves by box casts, never by physics forces, so it stays predictable and is easier to take online.

## Architecture
- [x] `InputManager`: owns the input actions and hands them out by name (`Player/Move`)
- [x] `PlayerController`: collects input, runs one movement tick when `PlayerNetworkController` asks, drives the body's look
- [x] `PlayerMovementConfig`: every speed, jump and collision value, in one asset
- [x] `PlayerState`: Idle, Running, Jumping, Falling, Wall_Sliding, Crouching, Sliding, Dead

## Movement
- [x] Run with separate ground and air acceleration
- [x] Jump set by height and time to the top; letting go early gives a short hop
- [x] Coyote time and jump buffering
- [x] Wall slide and wall jump, with steering ignored briefly after the kick-off
- [x] Tested by the user: feels right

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
- [x] Crouching at 90% of run speed or more starts a slide, about 168 pixels long; it ends in a crouch, and jumping out keeps the speed
- [x] Checked: 20,000 random ticks never escaped the level, and crouching adds no wall overlaps
- [x] Crouch and slide tested by the user
- [x] Poses tested by the user: "beyond perfect"
- [ ] Muscle, bone and organs, shown where the body is hit
- [ ] Dismemberment: what is cut off becomes its own object with physics
- [ ] More than one version of each part
- [ ] Color picker for each clothing item, hair and skin

## Still to do
- [ ] Remove the input actions we don't use (Sprint, Previous, Next, Interact)
- [x] Player prefab: `Prefab_Entity_Player`, with Body and Weapon children
