# Currency

Cigarettes are the money of the prison. You win them in fights and spend them on your prisoner, your cell and your weapons. Earning them works, and so does buying everything he can wear.

## Decided
- The currency is cigarettes, "cigs" for short. A pack is 20, a carton is 10 packs.
- A new player starts with 20, a pack.
- Every match has a pot. Everyone puts in 1, and the prison adds 1 for each player, so a full lobby of 8 plays for 16. You play for free in a sense, and putting in more is a gamble.
- Whoever wins the match takes all of it. No prize for kills, for now. Never one for doing badly.
- What you put in is gone if you leave early. If the match fails or you get thrown out, you get it back.
- Someone who is broke still plays: the prison pays for them.
- Joining in the middle of a match is only watching, until the whole match is over.
- Cigarettes buy looks for your prisoner, things for your cell, which starts bare, and looks for your weapons.
- Everyone's look started over when things got prices: whatever he wears without owning it turns back into what everyone starts with.
- Upgrades can be bought too, maybe. Then whatever anyone in the lobby has unlocked counts for everyone in the match.

## Prices
Approved by the user. An average player earns about 1 a match, so they are low. Everything together is 423.

**Free:** buzz cut, plain face, zipped suit with rolled sleeves, tank top, full legs, boots, every color, and wearing nothing in a spot. A piece for the legs is bought once and works on both.

| Where | Options |
| --- | --- |
| Hair | Hacked off 2, Greasy 2, Frizz 2, Mullet 5, Half shaved 5, Dreads 5, Skullet 5, Shocked 5, Mohawk 10, Liberty spikes 10 |
| Face | Busted 2, Tongue 2, Toothless 2, Grinner 5, Stitches 5 |
| Jumpsuit top | Long sleeves 2, Sleeves ripped off 5, Open 5, Rolled down 5 |
| Shirt | T-shirt 2, Striped long 5 |
| Jumpsuit legs | Rolled up 2, Ripped 5, Cut off 5 |
| Gloves | Wraps 2, Fingerless 5, Rubber 5, Leather 5 |
| Shoes | Dead sneakers 2, Socks and slides 2, Combat boots 5 |
| On the head | Bandana 5, Beanie 5, Headphones 10, Bucket 10 |
| On the face | Cigarette 1 (of course), Eye patch 5, Sunglasses 10, Muzzle 10, Hockey mask 20 |
| On the chest | Patches 5, Straps 5, Spiked collar 10, Gold chain 100 |
| On the legs | Chain 5, Knee pad 5, Knife 10 |
| On the hands | Broken cuffs 5, Spikes 10, Rings 10 |
| Face tattoos | Tear 2, Wire 5, Jaw 10 |
| Arm tattoos | Bands 2, Sleeve 10 |
| Chest tattoos | Cross 2, Ribs 5, Snake 10 |
| Leg tattoos | Band 2, Flames 5 |

## Proposed, not agreed yet
- Most cards are free from the start, and only the wildest are bought.
- Never sold for real money.
- Later, if matches need more tension: every kill adds a cigarette to the pot.
- Later: the pot is a real pile in the arena that grows, and the winner picks it up.

## Open questions
- How betting more than 1 works. Claude's pick: the host sets it in the lobby, the same for everyone, and at most what the poorest player has.
- Steam: the save is one file in a folder called Saves, so Steam Cloud can sync it without a server. People can edit it, which is fine while it only buys looks. `useEncryption` on `DataPersistenceManager` scrambles it, off for now.

## How it works
- **The save:** `DataPersistenceManager` owns the one save file, as in The Killing Rooms. Whatever is saved implements `IDataPersistence` and has its own part of `GameData`. A `.bak` beside it is always the last save that could be read back. The editor, debug builds and Player 2 each have their own folder. Settings will stay in PlayerPrefs.
- `ProfileManager` has your look and name, `CigaretteManager` your cigarettes and what you have in the pot.
- **The pot:** `CigarettePot`, only on the server, in `RoundManager`. It tells each `LobbyPlayer` to put in, settle or take back, and everyone changes their own save. A match started directly in an arena has no pot.
- What you put in is saved apart from what you own. After a crash you have it back on the next start. Closing the game yourself counts as leaving.
- If everyone else leaves, the last one gets the pot. Someone whose connection dropped gets his back, and the pot stays as big as it was.
- Every number is on `CigaretteConfig`.
- **The pile:** `CigarettePile`, in `Room` in `Scene_Menu`: up to 19 loose ones, 9 packs and 6 cartons. Everything in it is an object you can move. Drawn by `Tools/Art/Cell/cigarettes.py`.
- To try amounts: select `CigaretteManager` in play mode and press its buttons. `ProfileManager` has one to lose everything you bought.
- **Prices** are on each piece (`price` on its `BodyPartData`), 0 is free. `ProfileManager` knows what you own and buys it. A leg piece counts for both legs, by the price of the front one.
- **Buying:** the photos in Customize have a price in the corner. Pressing one asks with a green BUY, pressing again buys it and puts it on. Going anywhere else takes the question back. Red is too expensive. RANDOM only picks what you own (`CustomizePart`, `PrisonerPhoto`).
- **The count** is `CigaretteCount`, on both pages of Customize: a lit cigarette and the number. Tried and turned down: an angled one, the Steam icon, one in chalk, and cigarettes on every price. Its zeros are the letter O, because the chalk zero has a line through it.

## To build
- [x] Rounds, scoring and a winner, which the pot needs first, see [Rounds](Rounds_TODO.md)
- [x] A save file for each player, with look, name and cigarettes
- [x] The pot: everyone puts in, the winner is paid. The server decides
- [x] The board says what the winner got
- [x] Watching until the match is over when you join in the middle of it
- [x] Checked through Relay with two players: winning, the host taking everyone back, leaving, joining during a match, and the host disappearing
- [x] Checked: a crash, an empty and a broken save file, and a new player
- [x] The pile in your cell, and the count in Customize
  - [x] Seen by the user in the game: "so good", after everything got smaller so the room stays free for things to buy
- [x] Prices for everything he can wear, picked with the user
- [x] Those prices in the game, and buying in Customize. Checked: buying, asking, too expensive, both legs, random looks, and the save
  - [ ] Tested by the user
  - [ ] A sound for buying
- [ ] A bare cell, with furniture and trinkets to buy
- [ ] Later: gambling, so betting more than 1
- [ ] Looks for weapons, see [Combat](Combat_TODO.md)
- [ ] Buying upgrades
