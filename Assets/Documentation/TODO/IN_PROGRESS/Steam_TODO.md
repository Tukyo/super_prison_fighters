# Steam

Getting the game onto Steam, and what Steam can do for it. Nothing is built yet. The store images are in `Steamworks/`.

## To build
- [ ] The Steam API in the game, and a build that starts through Steam
- [ ] Steam Cloud for the save. It's one file in a folder called `Saves`, so Auto-Cloud can sync it without any code, see [Currency](Currency_TODO.md)
- [ ] Inviting friends through Steam, instead of only with a code
- [ ] Names from Steam, if someone didn't type one
- [ ] Achievements
- [ ] The "customize weapons" section on the store page (task 24 in [TODO](../TODO.md))

## To look into
- [ ] Whether cigarettes can be kept on Steam's side without a server of our own (the Steam Inventory Service). Now they're on the player's PC, where anyone can edit them
- [ ] `BLUESKY` A supporter pack as a DLC, with a few looks you can't get any other way

## Decided
- Cigarettes aren't sold, as long as there's betting: real money and bets together get close to gambling.

## Material to pick from

- [x] `Tools/Promo_Hub.bat` opens a page with everything in `Tools/Output` and `Steamworks`, by system. Stars collect what you want, and copy all the paths
- [x] 35 synergies as 1080p videos, in `Tools/Output/Synergies/Video`. Green "Real game" ones can go on the page; `blood_rocket.gif` is partly drawn and can't
- [ ] For the page itself, film the best ones again without the name above his head
- [x] The description, rewritten in `Steamworks/Store_Description.txt`, and a GIF for each part of it in `Steamworks/Custom_Assets` (`Description_*.gif`), 12.3 MB together. Steam asks for less than 5 MB each and about 15 MB for a page
  - [ ] Read and approved by the user
  - [ ] `Description_Synergies.gif` is cut from the films in the hub, so it still has P1 above his head
