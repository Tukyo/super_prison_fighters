# Networking

The server owns everything it can: movement, shots, damage, deaths and gore. Clients only send what they pressed. Throwaway effects like sparks run on each machine. For now the server is the hosting player's game.

## How movement works
- Your own player is predicted, so it moves the moment you press. When the server disagrees, your game goes back to the server's state and replays your inputs since then.
- Everyone else is shown at least 4 ticks (80 ms) in the past, sliding between two known positions.
- One tick is one FixedUpdate, 50 per second.

## Packets
Through Relay, a packet of the normal size (1296) sometimes ended up just too big to arrive, however often it was resent. Everything reliable after it then waited forever: no new bodies, blood or healing, while players kept moving. `Packet Size` on `NetworkConfigData` is 1000 because of that. Don't raise it.
- [x] Checked with everyone dying over and over through Relay: 6 of 10 sessions got stuck before, 0 of 10 since

One message holds 64 KB at most, and anything bigger isn't sent at all. Five people blown up at once were more than that, so `MatterManager` sends loose matter in parts of about 20 KB, in order.
- [x] Checked: five people in one explosion, and everything they lose is still there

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

## How shooting works
- The trigger is part of the tick, like moving. The server fires the real bullet; every other machine draws its own copy, which does no damage.
- The shooter sees their bullet right away. Everyone else sees it when the shooter's delayed picture reaches the moment they fired.
- What the shooter sees is what they hit: the server checks each bullet against where players were on the shooter's screen, up to 15 ticks (300 ms) back. The cost is that the person being shot can be hit slightly after they felt safe.
- The rewind also restores how the body was bent, since bullets hit its pixels. The legs' place in their cycle is shared, so every machine draws the same stride.
- Spread comes from the shot's number, so every machine draws the same bullets.
- Ammo and reloading are part of the same tick, in `WeaponState`. Shells and magazines come from the server as loose matter.
- Most sounds aren't sent: every machine makes them from what it shows. Only what the server alone knows is sent: who a punch or a throw hit, and a dropped weapon hitting the level.

## Step 2: shooting between players
- [x] Trigger, fire timing and kick as part of the predicted tick
- [x] Bullets, muzzle flash and sparks shown on every machine
- [x] Hits decided by the server, rewound to what the shooter saw
- [x] Health shared from the server; death and respawn shown on every machine
- [x] Corrections slide the picture over instead of popping
- [x] Checked with 100 ms round trip and 3% lost messages: every hit on the shooter's screen counted on the server
- [x] Tested by the user

## Step 3: join codes
- [x] Relay turned on for the project in the Unity Dashboard
- [x] Multiplayer Services 2.6.0, which also moved Unity Transport from 2.6.0 to 2.7.4
- [x] Recheck moving and shooting between two players on the new Transport
- [x] `SessionManager`: host and join by code through Relay
- [x] `ConnectionManager` mode: Local joins players on this PC, Online waits for a code
- [x] Checked through Relay on one PC: joining, moving, shooting and dying all work
- [x] Tested by the user
- [ ] Tested between two PCs on different internet connections
- [x] Host and join from the menu, see [Menu](Menu_TODO.md)
- [x] The host leaving takes everyone else back to their own cell
- [ ] If the connection to Relay drops for a moment, the match ends. Seen once; there's no way back into it yet
- [x] Checked with two players through Relay: a fight with every weapon, throws, drops and voices. Bodies, weapons, blood and matter the same on both, and nearly every sound heard on both
- [x] Players dropping out during a fight, cut off by the host while cooking a grenade, while dead, and when a round ends: the match ends, the host is back in the cells, and the other one can join again and fight. What he was cooking falls down
- [x] Checked with fake lag and 2% of all packets lost: sniper and minigun without a correction from firing, and bodies, blood and matter the same on both
- [ ] The same with three or more players, where the match should go on

## Bug bash, 2027-01-01 night
The whole record is in `Documentation/POSTMORTEM/Postmortem_00_01_01_2027.md`.
- [x] A look or a cell from another version of the game threw an error on every other machine, and a look with too few parts left him with nothing to hit on the host. Every machine now keeps what it has (`PlayerLookConfig.KeepWhatExists`, `CellRegistry.KeepWhatExists`) and leaves the rest as everyone starts. Checked through Relay with a client that sends broken looks, in the lobby and in a fight: the same on both, 682 pixels to hit, no errors
- [x] Going back while it was still joining put you in that lobby a moment later anyway (`SessionManager.Join`). Checked through Relay: back is back, and joining again right after works
- [ ] Nothing checks that everyone has the same version when they join. Cards, weapons, explosions and materials from a newer version would break an older one the way looks did. Read in the code, not run
- [ ] Only the three cigarette calls are limited to the server. Every other call the server makes to the clients could also be made by a changed client, and the host would carry it out. Read in the code, not run
- [ ] The server uses what a client sends as it comes: how far the stick is pushed, how long the aim is, and how many inputs arrive per tick. Needs a changed client. Read in the code, not run
- [ ] A body that a ray melted is whole again for someone who joins later: melting isn't in the list of wounds that is sent on joining. Read in the code, not run
