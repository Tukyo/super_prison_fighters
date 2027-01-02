# Cards

The upgrade cards between rounds. Everyone who lost the round picks one, and they stack for the whole match. How the picking works is in [Rounds](Rounds_TODO.md).

**47 cards are a yes, 45 of them work.** Rat and Cellmate are left, the two companions. To pick, put an `x` in the box under Yes or No: `[x]`. All numbers are first guesses, and so are all rarities. They get tuned by playing.

- ⭐ is Claude's pick for the first 15
- **Work:** easy is mostly numbers, medium needs some new code, big is real work

## Dash and movement

| Yes | No | Card | Rarity | What it does | Downside | Another copy | Work | Notes |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| [x] | [ ] | 1. **Double Dash** ⭐ | Green | Two dashes in a row | Each costs more stamina | One more dash | Easy |  |
| [x] | [ ] | 2. **Razor Dash** ⭐ | Red | Dashing through someone cuts them, about 300 ml, once per person per dash | Longer wait between dashes | Deeper cuts | Medium | This is cool but seems crazy, maybe explain to me how this wouldn't instantly turn you into a god lol |
| [x] | [ ] | 3. **Ghost** | Green | Your dash lasts 50% longer, i-frames too | Longer wait between dashes | Longer | Easy |  |
| [x] | [ ] | 4. **Double Jump** ⭐ | Green | A second jump in the air | None | One more jump | Easy |  |
| [x] | [ ] | 5. **Greased** ⭐ | White | Slides never slow down | You stop slower | Doesn't come again | Easy |  |
| [x] | [ ] | 6. **Cardio** | White | Half the stamina cost for everything | None | Half of what's left | Easy |  |

## Body and blood

| Yes | No | Card | Rarity | What it does | Downside | Another copy | Work | Notes |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| [x] | [ ] | 7. **Extra Pint** ⭐ | White | 30% more blood | 10% slower | 30% more again | Easy |  |
| [x] | [ ] | 8. **Fast Clotting** ⭐ | White | Wounds stop bleeding after 1 second, not 3 | None | Even shorter | Easy |  |
| [x] | [ ] | 9. **Vampire** ⭐ | Orange | Blood that lands on you soaks in and heals you, and so does blood on the floor | You start with less | More from each drop | Medium | Their blood should have to actually land on your body, you suck that blood up |
| [x] | [ ] | 10. **Thick Skin** | Orange | Hits go one layer less deep, and blades get stuck in you. Sprint attacks still cut through | Lower jumps | Doesn't come again | Medium | Slashing / Stabbing weapons can get disarmed from other players and stick into your body so they have to pick it back up from you (your skin is so thick that it gets stuck in it) |
| [x] | [ ] | 11. **Adamantium** ⭐ | Purple | Your bones are metal and never break, so nothing can be cut off. You can still bleed out | None | Doesn't come again | Easy | Rename: "adamantium" - your bones are now adamantium and they look like it, when we add bone hit sounds (i have some just not in project yet) - they are replaced by metal hit sounds and your bones never break, you can still bleed and die no more severing tho |
| [x] | [ ] | 12. **Adrenaline** ⭐ | Red | The less blood you have, the faster you are: up to 40%, all of it at 10% health | None | Faster | Medium |  |
| [x] | [ ] | 13. **Second Wind** | Orange | Once per round, the hit that would kill you leaves you one drop of blood instead and closes your wounds | Less blood from the start | Once more per round | Medium | I'm unsure what your "what it does" means. My thought is that, if a hit would kill you, you retain 1HP instead once per round |
| [x] | [ ] | 14. **Acid Blood** | Purple | Your blood burns whoever it lands on | You bleed longer | Burns deeper | Big | This makes me think we should start considering more robust material properties. Please see: C:\Users\eksmi\Desktop\SaltPeter\src\engine\materials |
| [x] | [ ] | 15. **Bone Bomb** | Red | When you die, your bones tear out and fly like daggers. They can kill | None | Bones hit harder | Medium | The bones are ripped out of the skin, and fly like shrapnel basically like a bunch of daggers and can hurt/kill people |

## Fists, kicks and blades

| Yes | No | Card | Rarity | What it does | Downside | Another copy | Work | Notes |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| [x] | [ ] | 16. **Steel Toes** ⭐ | White | Kicks send people flying | Slower kicks | They fly further | Easy |  |
| [x] | [ ] | 17. **Heavy Hands** | White | Punches hit twice as hard | Slower punches | Harder | Easy |  |
| [x] | [ ] | 18. **Impatient** ⭐ | White | Sprint attacks charge twice as fast | They cost more stamina | Faster | Easy |  |
| [ ] | [x] | 19. **Long Arms** |  | Everything reaches further | None |  | Easy |  |
| [x] | [ ] | 20. **Boomerang** ⭐ | Green | Thrown weapons try to come back to you. Anything in the way stops them, and they fall | They hit softer | Doesn't come again | Medium | They "Try" to come back to you. If you throw something, and it is coming back but something is in the way it will not go through it, normal collision then fall to the ground. |
| [ ] | [x] | 21. **Limb Collector** |  | Pick up severed arms and legs and beat people with them | None |  | Big | Too much of a task, we can instead turn this into "Cannibal" you can crouch over piles of meat/flesh and eat it to gain small amounts of health. |

## Guns

| Yes | No | Card | Rarity | What it does | Downside | Another copy | Work | Notes |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| [x] | [ ] | 22. **Rubber Bullets** ⭐ | Green | Bullets bounce once | They can hit you too | One more bounce | Medium | Bullets bounce ONCE, every time you get this card it adds a bounce. |
| [x] | [ ] | 23. **Buckshot** ⭐ | Red | Four times the bullets, lighter ones, with every gun there is. Brutal up close, harmless far away | Wide spread, short range | More bullets | Easy | This should just apply to everything, even if you have a bazooka or what the fuck ever lol! |
| [x] | [ ] | 24. **Hollow Points** | Green | Much bigger wounds | Each shot uses two bullets | Bigger wounds | Easy |  |
| [ ] | [x] | 25. **Rocket Recoil** ⭐ |  | Shooting throws you back four times as hard | That's the point |  | Easy | I don't really understand the point of this one seems just negative |
| [ ] | [x] | 26. **Hair Trigger** |  | Hold to keep firing | Less accurate |  | Easy | Some guns will just be automatic, this kinda conflicts |

## Prison

| Yes | No | Card | Rarity | What it does | Downside | Another copy | Work | Notes |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| [x] | [ ] | 27. **Contraband** | White | Start every round with a shiv | None | A better blade | Easy |  |
| [x] | [ ] | 28. **Inside Man** | White | You see which hatch opens next, before anyone else | None | Doesn't come again | Medium |  |
| [x] | [ ] | 29. **Crowd Favorite** | Green | When you're nearly dead, a prisoner throws you a weapon | None | One more throw per round | Medium |  |
| [x] | [ ] | 30. **Snitch** | White | The winner of the last round is marked for you | None | Doesn't come again | Medium | I don't think we need the downside from this one tbh |

## Second batch

The user's own ideas, and cards made to combine with others.

| Yes | No | Card | Rarity | What it does | Downside | Another copy | Work | Notes |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| [x] | [ ] | 31. **Cannibal** | Green | Crouch over flesh to eat it and heal a little, like in Noita. The bones stay | None | Heals more | Medium |  |
| [x] | [ ] | 32. **Spatial Targeting** | Red | Your bullets and throws bend toward your cursor, or where a gamepad aims | None | Bends harder | Medium |  |
| [x] | [ ] | 33. **Kinetic Brain** | Green | Point at something and press interact to pick it up from a distance | None | Further | Medium |  |
| [x] | [ ] | 34. **Blood Bullets** | Orange | An empty gun shoots your own blood | It's your blood | Costs less blood | Medium |  |
| [x] | [ ] | 35. **Momentum** | Red | The faster you move, the harder you hit | None | Harder | Medium |  |
| [x] | [ ] | 36. **Field Goal** | Green | Kicks launch whatever lies on the floor, also a lit grenade | None | Faster | Medium |  |
| [x] | [ ] | 37. **Leaky** | Green | Your dash leaves a trail of yourself made of blood. It hangs in the air for about 1.5 seconds, then falls all at once and stains the floor. Bullets and throws that go into it lose nearly all their speed and drop, your own too. People run right through and come out bloody | About 2% of your health per dash. The rest of the blood is made up for the look | Hangs longer | Medium | The user's idea: "like they are in molasses" |
| [x] | [ ] | 38. **Splinters** | Red | Bone you shoot out of someone flies on and cuts others | None | Cuts deeper | Medium |  |
| [x] | [ ] | 39. **Blood Skates** | Green | You're faster on bloody floors | None | Faster | Medium |  |
| [x] | [ ] | 40. **Shrapnel** | Orange | Bullets and thrown weapons break into shrapnel when they hit something, people too | A melee weapon you throw is gone | More pieces | Medium |  |
| [x] | [ ] | 41. **Laser Sight** | White | Every gun you hold has a laser sight. It isn't on the gun when you drop it | Everyone sees it | Doesn't come again | Easy |  |
| [x] | [ ] | 42. **Switch** | Red | Every gun shoots faster: automatic ones while held, others for each click | None | Even faster | Easy |  |
| [x] | [ ] | 51. **Piercing Bullets** | Red | Bullets go all the way through a body and can hit whoever is behind it. Walls still stop them | None | One more body | Medium |  |

## Rare and overpowered

All picked by the user.

| Yes | No | Card | Rarity | What it does | Downside | Another copy | Work | Notes |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| [x] | [ ] | 43. **Loaded Deck** | Holofoil | From now on you pick two cards instead of one | None | Doesn't come again | Easy |  |
| [x] | [ ] | 44. **Cellmate** | Holofoil | A prisoner who looks like you fights on your side. We have bots already | None | Doesn't come again | Big |  |
| [x] | [ ] | 45. **Warden** | Holofoil | Once per round, call a melting ray down where you aim | The red lines warn everyone | One more ray | Medium |  |
| [x] | [ ] | 46. **Death Row** | Holofoil | When you die, you fight on for 5 seconds. Kill someone in that time and you live | None | Longer | Big |  |
| [x] | [ ] | 47. **Not Guilty** | Purple | The first 600 ml of damage each round go right through you, about two pistol hits. You pulse, weaker the less is left | None | 600 ml more | Medium |  |
| [x] | [ ] | 48. **Blood Moon** | Purple | Wounds you make bleed as always, then keep trickling instead of stopping. One takes about 100 seconds to kill, and only five count, so never faster than about 20 | None | Doesn't come again | Easy | oh my god that is so op lmao  |
| [x] | [ ] | 49. **Contagious** | Purple | Whoever you kill bursts, and their bones fly like in Bone Bomb. Those kills count too | None | Doesn't come again | Medium |  |
| [x] | [ ] | 50. **Rat** | Holofoil | A pet rat that runs around and brings you magazines and weapons. It bleeds and dies, and comes back next round | None | One more rat | Big |  |

## Big guns as cards

Agreed with the user on 2027-01-01, after watching a lot of rounds. Not built yet.

- The RPG and the minigun don't come out of hatches by themselves anymore. Someone has to have the card for it
- **It's for good, like every card:** each round, one hatch has your gun. A second copy is a second gun
- **Anyone can take it,** that's the risk. Only you see which hatch it is, a few seconds early, like with Inside Man
- Everyone hears and sees that something big is coming
- That way the rocket synergies are something to plan for, and not luck
- Grenades stay on the floor, they're the cheap chaos. Other tools, like molotovs, can become cards when they exist
- Crowd Favorite + Inside Man still throws an RPG or a minigun

- [ ] RPG first, to see how the fight over the hatch feels. Then the minigun
- [ ] Its name, rarity and doodle, drawn together with the user. Without a real drawing it can't go on the board
- [ ] `HatchManager` calls it in each round on top of the pool, and both guns go out of the pools on `HatchConfig`, in the same change. Otherwise nobody could get them
- [ ] Bots know what to do with it: go for their own hatch
- [ ] Ask the user about the sniper. It was only about the RPG and the minigun so far
- [ ] `BLUESKY` A bounty: after a few kills in a row the crowd goes wild, everyone sees it, and whoever gets him is rewarded. Instead of kill streaks, because those help whoever already wins. The user's idea for the reward: picking 2 cards instead of 1 at the next chalkboard, in the normal flow between rounds. If the winner of the round has the bounty, he doesn't get to pick: he gets one completely random card, shuffled on the chalkboard where everyone sees it

## Decided

- **The same card twice:** as often as you see it, and it gets stronger. A card that can't get stronger isn't shown again once you have it.
- **No timer** by default, so nobody is rushed. The host can turn one on. The board shows who is still picking.
- **Cards combine because they change the same few things:** blood, bones, throws, bullets and speed. A new card should touch at least one of them.
- **Rarity**, from common to best: White, Green, Red, Orange, Purple, Holofoil. It's the color of the tape. Holofoil is a crinkled foil wrapper that glimmers when the card turns.
- **Inmates made them:** a page from a notebook, tape around the edges, a pen and a few colored pencils. The title and the text are in the same handwriting as the chalkboard. For now they float in front of the board between rounds.
- **The picture is a doodle:** pen lines with pencil scribbled in, no shading, and usually a stick man it happens to. The user turned down everything that looked painted, because it looked like clipart.
- **A card has** its title on top, the rarity around the edges, a picture and up to two short lines of text. The description can be lore and doesn't have to say exactly what the card does.
- **Companions** are always Holofoil. The Rat is the first animal, to try out how they work. Other ideas: a guard dog, a crow and a leech.
- **Hovering** a card turns it slightly toward the mouse. On a gamepad the right stick turns it, just for fun.
- **Art:** every card gets its own picture, worked out together with the user, one step at a time.
- **A card belongs to the player, never to a thing.** A gun you drop is a normal gun for whoever takes it, and their own cards count. What you shot or threw stays yours until it lands, and so does your blood, even on the floor. Your cards can do things to others, but never give them the upgrade.
- **Another copy adds the same again,** good and bad: Heavy Hands is 2x, 3x, 4x. Getting less of something never reaches zero. Only Buckshot does everything but its extra bullets once.
- **Steel Toes falls off:** each copy adds half as much as the one before, so it never gets past 3x (`falloff` on `CardData`).
- **Too fast into a wall:** whoever gets launched into one at 30 units a second or more bursts (`crashSpeed`, and `crash...` on `GoreConfig`). It works for every launch, but only a kick with Steel Toes is that fast now.
- **Modular:** adding a card is adding an asset to a registry. A card that only changes numbers needs no code, a card that does something new needs one small piece of its own.
- **Materials:** everything that has a material gets it from one clear definition: how tough it is, how it falls and sounds, what it turns into, and tags like metal or eaten by acid. The idea is from SaltPeter, without its simulation. Reactions only run where something lands.

## Picking

1. The eraser is picked up out of the tray and rolls over, so its felt is on the board. It wipes the way the user drew it: held at a slant, long diagonal strokes down to the right with short pulls back, five or so, only where there is chalk. A lazy prisoner does it, so a bit of the score stays, but never of the title (`BoardEraser`).
2. Whoever lost reads "PICK A CARD" instead of the round. The winner reads "WAITING ON OPPONENTS", with the names of everyone still picking. They get struck through one by one.
3. Three cards are thrown onto the board from off screen, one after the other. They land a little crooked.
4. Pointing at one turns it slightly, picking one keeps it, and the other two fall off. Mouse, keyboard or gamepad.
5. Once everyone has picked, the board goes up and the next round starts.

The board gets wider, about 470 pixels, so all three lie on it. The cards stay as big as they are, or the handwriting can't be read.

- `RoundManager` deals and waits, `PlayerCardController` has what each one can choose from (only the server and his own machine know), `GateManager` plays it, `CardPicker` throws the cards and lets him choose, `CardView` is one card. Every time is on `CardConfig` and `GateConfig`.
- Bots get cards too, and pick one at random after a few seconds.
- No hints about what a card does. Finding out is part of the fun.
- **A new drawing:** `Tools/Art/Cards/export_cards.py` writes it out, and it goes into the `CardData`.
- [x] Checked: losing and winning a round against bots, and through Relay with the client picking on a gamepad
- [x] Picking and the bots with cards played by the user: "i am LOSING against these bots now", and it's fun
- [x] The last version of the eraser seen by the user: "feels good"
- [x] The foil of a Holofoil in the shader
- [ ] A timer the host can turn on

**How a card is drawn:** like everything else, by a shader. Its doodle is stored as a few colors for each pixel, and the shader adds paper, tape, foil and turning.

## How the odds could work

A start, for each of the three cards you're shown:

| White | Green | Red | Orange | Purple | Holofoil |
| --- | --- | --- | --- | --- | --- |
| 40% | 25% | 17% | 10% | 6% | 2% |

So about 1 pick in 17 shows a Holofoil.

## How it works

- `PlayerCardController` on each player has the list of his cards. The server gives them out, and every machine knows them, so nothing has to be corrected. They are gone when a new match starts.
- Whatever uses a number asks `GetStat` for it at that moment, with the normal number from its config. Without cards it gets the same one back.
- `CardData` has a rarity, whether you can only get it once, and its changes: which number (`StatID`), add, multiply, and whether another copy does it again.
- **A new card that only changes numbers:** a value in `CardID`, an asset in `ScriptableObjects/Cards`, and a line in `CardRegistry`.
- **Everything that flies follows the same rules,** in `Flight`: the same gravity all the time (`MatterConfig`), air by speed and weight, and bounces by the angle, how bouncy the material is and how much it rubs (`MaterialData`). That's bullets, shards, bones, thrown weapons, sparks and loose bits. A card or a gun can only change what flies: how many, how fast, and of which material. **Never give one thing its own flying rule.**
  - Bullets are Lead, and Rubber with the Rubber Bullets card. They leave the gun at 70 units a second. They fly in slow motion so people can dodge them, so they fall in slow motion too (`fallShare` on `AttackData`, 0.15): about 18 px across the whole arena. It's the same at any speed
  - Blood, dead bodies and thrown weapons have the same gravity, but no air resistance
  - A throw starts in front of the shoulder, on the line he aims along (`throwReach` on `WeaponHandlingConfig`)
  - Nothing is deleted after a time. A bullet ends when it hits something with no bounces left, or far outside the arena
- **Where a card is tuned:** simple changes on its `CardData`. Anything special is in `CardConfig`, with one section for each card (`CardSettings.cs`). What shards, bones, the razor and a bite do to someone is an `AttackData`, linked from there. **No card has numbers anywhere else.**
- **Leaky:** `HangingBlood` has the trail. Only a few drops of what's drawn really land, so a dash doesn't drown the place.
- **Once a round:** Warden (F, or pressing the right stick), Second Wind, Not Guilty and Crowd Favorite count up in the round and start over in `PlayerDamageController.Heal`.
- **Second Wind and Death Row** make him whole again with one drop of blood. On death row nothing hurts him, and a kill in time gives him 30% back.
- **Who killed him:** `HitForce.attacker`. Contagious and Death Row go by the last one who hit him.
- **Metal bones** are a flag on `PixelBody`, set on every machine before any wound is torn. Only a melting ray takes them.
- **Acid and poison** are kinds of blood (`BloodKind`), kept in the same number as the amount a pixel holds (`BloodAmount`), so it goes wherever the pixel goes. Whatever soaked in last decides the color. `Blood_Include` has the colors for every shader.
- **The foil** is drawn by `Card_Shader`. A pixel of the drawing that's half see-through is foil, and its alpha says how dark it is there.
- **To try cards:** select a player in play mode and press the buttons on `PlayerCardController`. Extra Pint and Fast Clotting count from the next heal or round.

## Working

- [x] Double Dash, Ghost, Double Jump, Greased, Cardio, Extra Pint, Fast Clotting, Steel Toes, Heavy Hands, Impatient, Buckshot, Hollow Points, Switch
- [x] Rubber Bullets, Piercing Bullets, Momentum, Adrenaline, Leaky, Blood Moon, Contraband. Measured with none, one and two copies
- [x] Spatial Targeting, Laser Sight, Boomerang, Field Goal, Kinetic Brain, Shrapnel
- [x] Boomerang flies exactly where he aims, without the lift of a normal throw, because it doesn't fall. A wall on the way out turns it around, one on the way back makes it fall. 77 of 96 throws from all over the arena came back, 2 of 96 before
- [x] Vampire, Second Wind, Acid Blood, Blood Bullets, Blood Skates, Cannibal
- [x] Blood Bullets since 2027-01-01: every bullet is blood, and it only costs his own once the gun is empty. What two cards make together is in [Synergies](Synergies_TODO.md)
- [x] Adamantium, Thick Skin, Bone Bomb, Contagious, Splinters, Razor Dash, Not Guilty
- [x] Inside Man, Crowd Favorite, Snitch, Loaded Deck, Warden, Death Row
- [x] All 45 checked through Relay: the same bodies, blood, matter and weapons on both, and no corrections once Blood Skates was predicted
- [ ] The 32 new ones played by the user. They tried many of them while tuning, but not one by one
- [ ] Picking two cards on the board with Loaded Deck seen in a real match
- [ ] Snitch and Inside Man seen in a real match
- [x] Buckshot multiplies the bullets of a gun now, so a shotgun fires 24 instead of 6. The user wants that
- [x] Its bullets have 80% of the wound now, not 60%, or it did nothing for a shotgun. Measured, shots to kill from 2, 8 and 16 units: shotgun 1, 2.4 and 4 (without it 1.6, 3 and 6.6), pistol 3.6, 5.6 and 11 (without it 5.2, 6.6 and 9.8)
- [x] Buckshot on a shotgun measured again with the deeper pellets, shots to kill from 2, 8 and 16 units: 1.0, 1.8 and 3.0, and without the card 1.2, 2.4 and 3.6. Not too strong
- [x] Whoever is Not Guilty pulses when something goes through him
- [x] Acid blood is green, in the four colors of SaltPeter's acid: flying, on the floor, on bodies and on loose bits
- [ ] Snitch: maybe the marked one should pulse instead of having an arrow. The user looks at it first
- [x] Razor Dash takes 400 to 470 ml, 300 was the plan (`woundSize` on `AttackData_Razor`). Tested by the user: good as it is
- [x] Checked with none, one and two copies: every number changes as it should, and without cards everything is as before
- [x] Checked with two players through Relay, with all 13 at once: the same cards on both, and no corrections
- [ ] Tested by the user
- [x] Bursting against a wall checked through Relay: the same pieces, bits and blood on both
- [ ] A sound and a look for the jump in the air
- [ ] A sound for bursting against a wall

## Order

- [x] Every player gets their own stats, sent by the server
- [x] `CardData`, `CardID` and `CardRegistry`
- [x] Dealing three cards to everyone who lost: a rarity by the odds first, then a card of it. Only cards in `CardRegistry`, so only those that work
- [x] The look of a card, picked by the user: "about 100 times better in every possible way" (`Tools/Art/Cards/handmade.py`)
- [x] One card for each rarity: "they all look good to me"
- [x] All 47 cards drawn (`Tools/Art/Cards/cards.py`), approved by the user
- [x] Picking on the chalkboard between rounds, with the easy cards
- [x] One definition for each material
- [x] Adamantium, Acid Blood and the rest that need materials
- [x] The medium and big cards
- [ ] The companions: Rat and Cellmate

## Still to decide

- [x] Which cards we make, from the tables above
- [x] Which of the rare and overpowered ones: all of them
- [x] The rarity of each card, and the odds: as in the tables, to be tuned by playing
- [x] Where the cards show: floating in front of the board for now, until the user has a better idea
- [x] Can you get the same card twice? Proposal: up to three times, stronger each time
  - [x] As many times as you see it
- [x] How long you get to pick. Proposal: 10 seconds, then a random one.
  - [x] If there is a timer, then it should be opt-out, since this is with friends I don't think a timer is a good idea what if one friendis like "hey imma make some pizza lets wait until the next round" there is no reason IMO to pressure friends

## More Notes
- I think an upgrade where while you move your mouse around if you throw / shoot the bullet will lightly home towards that so you can "curve" bullets and throws, it should be called spatial targeting
- Another that might be nice, picking things up is now a range, "kinetic brain" - you can mouse over a pickup instead of walking right to it and press interact to pick it up
- We need more things that synergize here, like binding of isaac or enter the gungeon etc
