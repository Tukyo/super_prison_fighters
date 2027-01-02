# Rounds

A match is a few quick rounds. The last one alive wins a round, and enough rounds win the match. Everything is decided by the server, in `RoundManager`.

## Decided
- No respawning during a match. Whoever dies waits for the next round.
- First to 5 rounds wins (`roundsToWin` on `RoundConfig`).
- Whoever dies last still wins the round. Only when the last ones die within 0.25 seconds of each other is it a tie (`tieTime`).
- **A tie is sudden death:** only those who tied come right back and fight on for the round, with whatever lies on the floor. No hatches open.
- The last one has to stay alive for 2 seconds before the round is his, because people bleed out (`settleTime`).
- **The winner keeps his weapon and his belt** if he's still alive, because everyone else gets an upgrade for losing. If he died last, he gets nothing (`isWinnerKeeping`).
- Everyone else starts a round fresh, and the winner heals too: full blood, all limbs, fists, 2 and 2 magazines, at a random spawn point nobody else has.
- Bodies, blood and torn-off bits stay for the whole match. Weapons and magazines lying around disappear before each round.
- Each round has its own hatch pool (`rounds` on `HatchConfig`): only melee weapons in the first two, the first guns and a grenade in round 3, a shotgun in round 4, and the AK and the katana in round 5. Rounds after the last pool get the last one again. Hatches only open during a fight: one that's already blinking when it ends is called off.
- Everyone materializes at the start of a round, pixel by pixel from his feet to his head with nothing around him: each pixel lights up first, then turns into its real color (`color` on `ArrivalConfig`), and gets control at the same moment. Your own player then flashes, only on your screen, so you know where you are (`ArrivalConfig`).
- **Between rounds, as long as picking a card takes:** the winner has 2 to 3 to kit up, then cleaning up for as long as the rays need (`gap` on `MeltRayConfig`, at most `breakTime`), then the gate with the score and the cards, then everyone materializes.
- **Cleaning up:** one right after the other, a ray of light from above melts each weapon and everything around it into slag. The slag stays, and the surfaces get scorch marks. The user picked the wide pillar (`Tools/Art/Rounds/beams.py`).
- **The gate:** after the clean-up, whoever is left un-materializes, two halves of a barred gate slam shut in front of the screen, and a chalkboard drops on chains with the score. The winner's new mark is chalked on, the fifth one goes across the other four. Then the board is pulled up and the bars open. Only once they are all the way open does everyone materialize. Sudden death skips it. The user picked the look (`Tools/Art/Rounds/gate.py`).
- **Upgrades go there:** once the score was shown, it gets wiped off like chalk and the cards float in front of the board. They look like real cards, not chalk. See [Cards](Cards_TODO.md). The losers pick, the winner waits. The server deals the cards, and nobody sees anyone else's.
- Whatever lies close enough together gets one ray between them.
- **Anyone in a ray melts too,** the winner included: only what's inside it, and what no longer holds on falls off. Red lines warn 0.7 seconds before.
- A weapon leaves one pixel of slag for each of its own. A body leaves a third of that, or it would bury the floor (`bodyShare` on `MeltRayConfig`).
- **Upgrades:** each loser sees 3 random cards and picks one, every round he loses. They stack and work together for the whole match.
- Nobody shows in the arena until the first round materializes them. If the others never come, you can play around alone after 6 seconds (`aloneTime`).
- Someone who joins during a match watches until the whole match is over. Everyone pays into a pot at the start, see [Currency](Currency_TODO.md). Leaving counts as dying, and with one player left the match is over.
- After the match everyone goes back to the lobby.
- Alone there are no rounds, and you respawn. The hatches only run during a round.
- Two people hiding forever is their own problem.
- Everyone for himself. Teams aren't the plan, but shouldn't be blocked: `GetSide` in `RoundManager` is the only place that would change.

## Built
- [x] `RoundManager`, `RoundConfig`, and a pool for each round
- [x] The score in the `RoundManager` Inspector. **Dummies Count As Players** there plays rounds alone
- [x] Checked with dummies: winning, both kinds of ties, dying last, a match to 5, leaving, and respawning alone after it
- [x] Checked with two players through Relay: both see the same, joining again in the middle of a match, and back to the lobby
- [x] The winner's weapon and belt, sudden death, and materializing (`PlayerArrivalController`)
- [x] Checked with dummies: keeping them alive, losing them dead, and only the tied ones coming back
- [x] Those three checked with two players through Relay
- [x] The clean-up: `MeltRayManager` goes after everything that lies around, `BurnMarks` has the heat and the scorch marks
- [x] Checked: weapons, half a body and half a player, and through Relay: slag, bodies and scorch marks the same on both
- [x] `GateManager` plays the gate on every machine when the server says so, `Gate_Shader` draws all of it, `ScoreBoard` writes on it, and `GateConfig` has every time and sound. Up to 8 names. In all it takes about 7 seconds after the clean-up, plus the picking
- [x] Checked: 4 and 8 players, a round and a match won, and through Relay: the same board on both, to the pixel
- [x] The gate tested by the user, over a whole match of bots: "everything was perfect"
- [ ] Three or more players, so someone can come back into a running match and get the same arena
- [ ] Tested by the user
- [ ] The chalkboard at the end of a round looks crammed with more than two players, because all names are stacked in one list. The user wants two rows of names, so half of them stand next to the other half, each with its marks (`ScoreBoard`). Draw it with 3, 4 and 8 names first
- [ ] What's in each pool, and how long a match takes, set by playing

## Bots
- `BotBrain` presses the same buttons as a person: goes for better weapons, dodges swings and charges, charges sprint attacks, throws, reloads, and runs out of the rays. `BotMap` is where he can stand and how to get there.
- `BotConfig_Hard` is how good he is: reactions, aim, and how often he does what. An easier one is another asset.
- In the editor: F8 watches bots fight each other, F9 fights them yourself, F10 goes back to normal. F11 shows the gate with made up scores and deals you real cards, without a round. Shift + F11 crosses out the others instead. F8 and F9 also work before pressing play, from any scene (`BotMatchLauncher`). How many, and how fast time goes, is in the `RoundManager` Inspector.
- [x] Checked: two minutes of four bots. Rounds took 12 to 27 seconds, they were armed a quarter to a third of the time, and stood still 10%
- [x] Hatches opened every 7 to 14 seconds, so only one or two things came out per round. The user made it 3 to 6
- [x] The bots, the rays, materializing and the rounds played by the user

## Later
- [x] Upgrade cards, see [Cards](Cards_TODO.md). The break waits until everyone has picked
- [x] Bots that use every movement: dashes, slides, wall jumps, wall kicks, and a second jump with a card for it. They also get onto the top platform and the pillars
- [x] Without a weapon they go anywhere for one, and with a bad one further the better the new one is (`detour` and `detourPerRank` on `BotConfig`). They skip empty guns and what they can't reach
- [x] Every gun has its own distance, reach and bursts (`guns` on `BotConfig`), and they shoot at people on other floors
- [x] A bot with an empty gun, or after a weapon that was just gone, threw an error every tick and did nothing
- [x] Checked: 400 seconds of four bots, without a loop on a ledge or a bot that got stuck
- [ ] The new bots tested by the user
- [x] Sounds for materializing, the rays, and the gate with everything on its board
- [ ] Sounds: your own flash, un-materializing, a round starting, winning it, sudden death, the match. See [Audio](Audio_TODO.md)
- [ ] Fighting bots in the real game, without the editor (PVE). The bots themselves are there
- [ ] `BLUESKY` Saving a weapon from the rays: one that gets kicked or carried all the way out of a ray stays on the floor for the next round, for anyone to take. If part of it is still in the ray, that part melts. The rest keeps its shape, but it's broken: nobody can pick it up, it only gets kicked around
