# Rounds

A match is a few quick rounds. The last one alive wins a round, and enough rounds win the match. Everything is decided by the server, in `RoundManager`.

## Decided
- No respawning during a match. Whoever dies waits for the next round.
- First to 5 rounds wins (`roundsToWin` on `RoundConfig`).
- Whoever dies last still wins the round. Only when the last two die within 0.25 seconds of each other is it a tie, and then nobody gets it (`tieTime`).
- The last one has to stay alive for 2 seconds before the round is his, because people bleed out (`settleTime`).
- Everyone starts a round fresh: full blood, all limbs, fists, 2 and 2 magazines, at a random spawn point nobody else has.
- Bodies, blood and torn-off bits stay for the whole match. Weapons and magazines lying around disappear before each round.
- Each round has its own hatch pool, from shivs to a katana (`rounds` on `HatchConfig`). Rounds after the last pool get the last one again.
- Someone who joins during a match watches until the next round. Leaving counts as dying, and with one player left the match is over.
- After the match everyone goes back to the lobby.
- Alone there are no rounds, and you respawn.
- Two people hiding forever is their own problem.
- Everyone for himself. Teams aren't the plan, but shouldn't be blocked: `GetSide` in `RoundManager` is the only place that would change.

## Built
- [x] `RoundManager`, `RoundConfig`, and a pool for each round
- [x] The score in the `RoundManager` Inspector. **Dummies Count As Players** there plays rounds alone
- [x] Checked with dummies: winning, both kinds of ties, dying last, a match to 5, leaving, and respawning alone after it
- [x] Checked with two players through Relay: both see the same, joining again in the middle of a match, and back to the lobby
- [ ] Tested by the user
- [ ] What's in each pool, and how long a match takes, set by playing

## Later
- [ ] What happens between rounds, and showing who won and the score. For now it's a pause of 3 seconds
- [ ] Someone cleans up the arena, maybe behind the upgrade screen, instead of the weapons just disappearing
- [ ] Upgrades between rounds
- [ ] Fight bots alone: a real player spawns dummies himself, or plays against them (PVE)
