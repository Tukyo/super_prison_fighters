# Player

Fast, tight platforming on our own movement code. The body is kinematic and moves by box casts, never by physics forces, so it stays predictable and is easier to take online.

## Architecture
- [x] `InputManager`: owns the input actions and hands them out by name (`Player/Move`)
- [x] `PlayerController`: collects input, runs one movement tick when `PlayerNetworkController` asks, drives the shader values
- [x] `PlayerMovementConfig`: every speed, jump and collision value, in one asset
- [x] `PlayerState`: Idle, Running, Jumping, Falling, Wall_Sliding, Dead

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

## Still to do
- [ ] Remove the input actions we don't use (Sprint, Previous, Next, Interact, Crouch)
- [x] Player prefab: `Prefab_Entity_Player`, with Body and Weapon children
