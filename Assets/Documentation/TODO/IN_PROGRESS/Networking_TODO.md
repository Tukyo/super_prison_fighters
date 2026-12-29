# Networking

The server owns everything it can: movement, shots, damage, deaths, and later gore. Clients only send what they pressed. Throwaway effects like sparks run on each machine. For now the server is the hosting player's game.

## How movement works
- Your own player is predicted, so it moves the moment you press. When the server disagrees, your game goes back to the server's state and replays your inputs since then.
- Everyone else is shown about 4 ticks (80 ms) in the past, sliding between two known positions.
- One tick is one FixedUpdate, 50 per second.

## Step 1: two players on one PC
- [x] Netcode for GameObjects 2.14.0, and Multiplayer Play Mode 1.6.3 for extra players in the editor
- [x] `ConnectionManager`: the main editor hosts, extra players join it; gives each player a spawn point
- [x] `PlayerNetworkController`: inputs up, states down, prediction, corrections, smoothing for other players
- [x] `PlayerController.Simulate`: one movement tick from a state and an input, the same on server and client
- [x] `NetworkConfigData`: buffering and smoothing values
- [x] `PlayerLookConfig`: a color set per player, in join order
- [x] Damage only counts on the server
- [x] Run In Background on, so a tabbed-out host keeps the game running
- [x] Checked with 100 ms round trip, uneven timing and 3% lost messages: both screens ended in the same place with no corrections
- [x] Tested by the user

## Step 2: shooting between players
- [ ] Trigger and fire timing as part of the tick, so the server decides every shot
- [ ] Bullets shown on every machine
- [ ] Health, death and respawn shown on every machine
- [ ] Kick and knockback predicted or smoothed, so corrections don't pop (currently up to 0.3 units)

## Step 3: join codes
- [ ] Relay, with host and join by code
- [ ] A simple host and join screen
- [ ] Handle the host leaving and players dropping out
