# TODO

| Mark                      | Meaning                |
| ------------------------- | ---------------------- |
| `- [ ]`                   | Open                   |
| `- [x]`                   | Done                   |
| `- [x]` `OMIT` ~~struck~~ | Dropped, won't be done |
| `- [ ]` `BLUESKY`         | Still considering      |

> **Open** 10 · **Done** 21 · **Bluesky** 0 · **Omit** 1  
> **Bugs** 0 open · 10 fixed

## Projects

| Status      | File |
| ----------- | ---- |
| In Progress | [Arena](IN_PROGRESS/Arena_TODO.md) · [Audio](IN_PROGRESS/Audio_TODO.md) · [Cards](IN_PROGRESS/Cards_TODO.md) · [Cell](IN_PROGRESS/Cell_TODO.md) · [Combat](IN_PROGRESS/Combat_TODO.md) · [Currency](IN_PROGRESS/Currency_TODO.md) · [Gore](IN_PROGRESS/Gore_TODO.md) · [Menu](IN_PROGRESS/Menu_TODO.md) · [Networking](IN_PROGRESS/Networking_TODO.md) · [Player](IN_PROGRESS/Player_TODO.md) · [Rendering](IN_PROGRESS/Rendering_TODO.md) · [Rounds](IN_PROGRESS/Rounds_TODO.md) · [Steam](IN_PROGRESS/Steam_TODO.md) · [Synergies](IN_PROGRESS/Synergies_TODO.md) |
| Completed   |      |

## Tasks

- [x] **1.** Create the Unity project (6000.0.62f1, Universal 2D) and connect it to GitHub
- [x] **2.** Match the editor settings to The Killing Rooms (domain and scene reload off, company name, version, splash off)
- [x] **3.** Sort the template files into Scenes and Settings
- [x] **4.** First commit and push
- [x] **5.** Low-res pixel rendering (960x540)
- [x] **6.** Player movement, offline
- [x] **7.** Attack system (one hitbox system for guns and melee) and the first gun
  - [x] **7.1** Shared hitbox system
  - [x] **7.2** Pistol
  - [x] **7.3** Melee hitboxes: fists and a kick
- [ ] **8.** Online: friends join by code, two players moving, shooting and dying
  - [x] **8.1** Two players moving
  - [x] **8.2** Shooting, dying and respawning
  - [x] **8.3** Join by code
  - [ ] **8.4** Checked between two PCs on different connections
- [x] **9.** Turn on Run In Background, so an unfocused window stays connected
- [x] **10.** Pixel gore: hits remove the pixels they strike, pieces fly off and stain the level
  - [x] **10.1** Wounds, down to muscle, bone and organs
  - [x] **10.2** Dismemberment
  - [x] **10.3** Blood, stains and loose matter
- [x] `OMIT` ~~**11.** Screen shake and hit-stop~~ → a juice pass later, once we know more about the game
- [x] **12.** Deathmatch loop: rounds, scoring, respawns
- [ ] **13.** 3-4 weapons and a few arenas
- [ ] **14.** Playtest with friends and tune
- [x] **15.** Dummies for testing alone, from the Inspector or with F1 to F5 (standing, moving, fighting, you can't die, clear)
- [x] **16.** shell-casings
- [x] **17.** blood should drip from ledges once it seaps all the way through a platform
- [x] **18.** Customization, with its own  screen in the menu
- [x] **19.** Prison arena, real light and time of day
- [x] **20.** Start screen: title, your cell as the menu, joining with a code, and a lobby
- [x] **21.** customizing should cost some in-game prison currency, you will use it to buy clothing and stuff and customize your cell (it will be bare at first and you can buy furniture / trinkets etc). Clothes, weapons and furniture work, see [Cell](IN_PROGRESS/Cell_TODO.md)
- [x] **22.** Names above the players, gone while they are dead
- [ ] **23.** grebling / detail pass like we did for the hatch
- [x] **24.** need a "customize weapons" section on steam, with a gif grid of every weapon cycling through its customization
- [ ] **25.** weapons should be able to hit each other in the air and have some juice and maybe push both players back
- [x] **26.** Dashing, also in the air, with i-frames and afterimages
- [x] **27.** Ambience of the arena, and a crowd that follows the fight
- [x] **28.** The gate between rounds, with the score on a chalkboard
- [ ] **29.** Upgrade cards on that chalkboard (picking works, 45 of 47 do something), see [Cards](IN_PROGRESS/Cards_TODO.md)
- [ ] **33.** Synergies: cards that turn into something new together (50 of 51 work), see [Synergies](IN_PROGRESS/Synergies_TODO.md)
- [x] **34.** A page with all GIFs, videos and art to gather promo material from: `Tools/Promo_Hub.bat`
- [ ] **30.** Need arena reverb sends per arena
- [ ] **31.** Steam integration
- [ ] **32.** Play the whole game with a gamepad and fix what's wrong, much later. Nobody has tried it yet

## Bugs

- [x] Changing weapons in the middle of a running attack threw an error every tick, and he was stuck in it
- [x] On a gamepad, B crouched and also left the match. Leaving is on Start now
- [x] What slid off an edge fell in slow motion, like slag after a ray
- [x] Ground hit by two rays went dark and lit up again
- [x] Playing online, someone could stop getting bodies, blood and healing until they left. See [Networking](IN_PROGRESS/Networking_TODO.md)
- [x] Bots get stuck on a platform mantling forever. They walked off the edge toward someone below, and grabbed the ledge they had just left
- [x] Bots without a weapon should try to get one, bots with a bad weapon should try to get a better one. See [Rounds](IN_PROGRESS/Rounds_TODO.md)
- [x] A look or a cell from another version of the game threw an error for everyone else, and he could end up with nothing to hit. See [Networking](IN_PROGRESS/Networking_TODO.md)
- [x] Going back while it was still joining put you in that lobby anyway
- [x] A save with clothes this version doesn't have failed to load
