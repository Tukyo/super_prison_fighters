# Your Cell

Furnishing your cell with cigarettes. Built on 2027-01-01, after the user approved everything as drawn.

## Decided by the user
- A slot works like a part of the body: click it, then pick from many items, and every item has its own variants that are bought too
- It costs cigarettes, and everyone sees it in the lobby
- Window frames and curtains are in front of the view
- It should be what prisoners would have: pin-ups, bikes, flames, sick stuff, a mad dog
- **No bars.** You can't see them from inside, so there's nothing to hang on them
- **No writing on the page with all the slots,** so no names for them. Only BACK is there, or nobody with just a mouse could leave
- Nothing does anything for now. Maybe later

## The rules
- **Nothing covers the writing.** The view is only 160 x 90 pixels, and HOST, JOIN, BACK and CUSTOMIZE need their place
- **Some slots need another one first:** the view needs a window, and things on the shelf or in the corner need something to stand on. Until then they aren't marked. Taking the shelf down puts away what's on it, and it's still yours
- **The first look comes with the thing.** Every other one costs extra. Buying gold first buys the plain one along with it
- Sink, toilet, paper, bed, blanket and pillow are never empty. What everyone starts with is free

## Prices
Claude's pick, on each look (`price` in its `CellItemData`). Everything together is 12,846.

| What | Cigarettes |
| --- | --- |
| Cheap things | 1 to 2 |
| Normal things | 5 |
| Nice things | 10 |
| Big things | 20 |
| Showpieces: chandelier, throne, escape tunnel, loot | 100 |
| Another color | 2 more |
| Another pattern or picture | 5 more |
| Gold | 100 more |

## How it works
- `CellRegistry` has the 21 slots. A `CellSlotData` is one slot: its items, where it is in your cell and in the lobby, and what it belongs to. A `CellItemData` is one thing, with a price and a drawing for each look. The drawings are inside of it
- **A new thing** is a new `CellItemData` in the list of its slot, no code. Its label and the labels of its looks are in the save file, so changing one loses what was bought
- `CellLook` is what someone has in his cell. `ProfileManager` saves it and buys things, `LobbyPlayer` sends it to everyone
- `CellFurniture` draws it, once in `Room` and once in each cell of the lobby, from the same drawings. Lobby cells are narrower, so things are closer together there
- `CellPage` is the room with its slots (`CellSpot`), `CellPart` the photos. Pointing at one puts it in the room, and the rest is blurred
- **Gold shines** like on weapons: a band of light runs through the whole room, and it sparkles (`Arena_Shader`, `Gold_Include`). Which pixels do is the alpha of their color, `ArenaPieceData.Gold`. The photos don't shine, only the thing itself
- Drawn by `Tools/Art/Cell/furniture.py`. `cell_gallery.py` makes the pictures for the hub: `cell_slots`, `cell_furnished` and the cell gallery with everything. `export_furniture.py`, `cell_furniture_assets.cs` and `cell_furniture_scene.cs` put it in the game. Running the assets again keeps prices and places from the Inspector

## To build
- [x] All drawings, the page, buying, saving, and the lobby
- [x] Checked: buying, asking, too expensive, nothing, back, a gamepad, an old save, and a restart
- [x] Checked through Relay with two players: joining late, and both changing their cells
- [x] Looked through by the user: "looks great"
- [ ] A sound for buying, the same as for everything else
- [ ] Not checked: a build, and more than two players

## Slots and items

21 slots, 162 items, 676 looks, and the rusty sink, the rusty toilet and the plain roll from the start.

### 1. Ceiling

| Nr. | Item | Variants | Notes |
| --- | --- | --- | --- |
| 1.1 | Bulb | Yellow, Red, Green, Blue, Purple |  |
| 1.2 | Caged lamp | Steel, Red, Green, Gold |  |
| 1.3 | Lampshade | Worn, Orange, Green, Red, Purple, Gold |  |
| 1.4 | Disco ball | Steel, Blue, Pink, Purple, Gold |  |
| 1.5 | Chandelier | Steel, Bone, Red, Purple, Gold |  |
| 1.6 | Fan | Wood, Steel, Black, Gold |  |
| 1.7 | Paper lantern | Red, Orange, Blue, Pink, Toxic |  |
| 1.8 | Meat hook | Steel, Black, Gold |  |
| 1.9 | Skull lamp | Red, Orange, Blue, Purple, Toxic |  |

### 2. Pipe

| Nr. | Item | Variants | Notes |
| --- | --- | --- | --- |
| 2.1 | Laundry | Worn, Orange, Pink, Black, Blue |  |
| 2.2 | String lights | Mixed, Warm, Red, Blue, Pink |  |
| 2.3 | Pennants | Red, Blue, Green, Purple, Gold |  |
| 2.4 | Chains | Steel, Black, Red, Gold |  |
| 2.5 | Barbed wire | Steel, Orange, Toxic, Gold |  |
| 2.6 | Sneakers | Red, Blue, Green, Pink, Gold |  |
| 2.7 | Smuggled sausages | Raw, Brown, Gold |  |
| 2.8 | Bats | Black, Purple, Red, White |  |

### 3. Window frame

| Nr. | Item | Variants | Notes |
| --- | --- | --- | --- |
| 3.1 | Plain frame | Steel, Wood, White, Black, Red, Gold |  |
| 3.2 | Curtains | Worn, Red, Green, Blue, Purple, Gold, Leopard, Skulls, Flames |  |
| 3.3 | Blinds | Worn, Wood, White, Red, Gold |  |
| 3.4 | Shutters | Wood, Green, Blue, Black, Gold |  |
| 3.5 | Fire | Red, Blue, Green, Pink |  |
| 3.6 | Bones | Bone, Black, Red, Gold |  |

### 4. Window view (needs 3)

| Nr. | Item | Variants | Notes |
| --- | --- | --- | --- |
| 4.1 | Moon | Full, Blood moon, Green |  |
| 4.2 | City | Night, Sunrise, On fire |  |
| 4.3 | Beach | Sunset, Day, Night |  |
| 4.4 | Graveyard | Night, Fog, Blood |  |
| 4.5 | Open road | Sunset, Night, Day |  |
| 4.6 | Guard tower | Night, Alarm, Dawn |  |
| 4.7 | Visitors | Night, Purple |  |
| 4.8 | Volcano | Night, Ash |  |
| 4.9 | Boarded up | Wood, Worn, Steel, Gold |  |

### 5. Big wall

| Nr. | Item | Variants | Notes |
| --- | --- | --- | --- |
| 5.1 | Skull | Red, Purple, Black, Toxic, Gold |  |
| 5.2 | Burning skull | Red, Blue, Green, Pink |  |
| 5.3 | Summer girl | Blue, Pink, Purple, Green |  |
| 5.4 | Biker girl | Red, Orange, Purple, Blue |  |
| 5.5 | Muscle man | Blue, Red, Gold, Pink |  |
| 5.6 | Firefighter | Black, Red, Blue |  |
| 5.7 | Motorcycle | Red, Orange, Blue, Gold, Black |  |
| 5.8 | Mad dog | Red, Blue, Purple, Gold |  |
| 5.9 | Metal band | Red, Purple, Orange, Toxic |  |
| 5.10 | Reaper | Red, Steel, Purple, Toxic |  |
| 5.11 | Wanted | Bad, Rat, Reward |  |
| 5.12 | Painting | Warden, King, Sea, Rat |  |

### 6. Small wall

| Nr. | Item | Variants | Notes |
| --- | --- | --- | --- |
| 6.1 | Photos | Green, Red, Blue, Purple |  |
| 6.2 | Clock | Steel, Wood, Red, Gold |  |
| 6.3 | Antlers | Worn, Wood, Black, Blue, Gold |  |
| 6.4 | Mounted rat | Wood, Black, Red, Gold |  |
| 6.5 | Dartboard | Steel, Green, Red, Gold |  |
| 6.6 | Calendar | Red, Blue, Pink, Black |  |
| 6.7 | Crossed knives | Wood, Black, Red, Gold |  |
| 6.8 | Boxing gloves | Red, Blue, Black, Gold |  |
| 6.9 | License plate | White, Gold, Blue, Red |  |
| 6.10 | Bike wheel | Steel, Red, Blue, Gold |  |

### 7. Shelf

| Nr. | Item | Variants | Notes |
| --- | --- | --- | --- |
| 7.1 | Plank | Wood, Worn, Black, Red, Gold |  |
| 7.2 | Box | Wood, Worn, Steel, Gold |  |
| 7.3 | Metal | Steel, Black, Orange, Gold |  |
| 7.4 | Glass | Blue, Green, Purple, Pink |  |
| 7.5 | Skateboard | Red, Blue, Toxic, Purple, Gold |  |
| 7.6 | Bone | Bone, Black, Red, Gold |  |

### 8. On the shelf (needs 7)

| Nr. | Item | Variants | Notes |
| --- | --- | --- | --- |
| 8.1 | Books | Red, Green, Blue, Purple, Gold |  |
| 8.2 | Skull | Bone, Black, Red, Toxic, Gold |  |
| 8.3 | Cactus | Orange, Blue, Pink, Gold |  |
| 8.4 | Trophy | Silver, Bronze, Gold |  |
| 8.5 | Candles | Bone, Red, Black, Purple |  |
| 8.6 | Bottles | Green, Brown, Blue, Purple |  |
| 8.7 | Model bike | Red, Orange, Blue, Black, Gold |  |
| 8.8 | Jar | Eye, Hand, Brain |  |
| 8.9 | Rat | Grey, Brown, White, Gold |  |
| 8.10 | Piggy bank | Pink, Blue, Black, Gold |  |

### 9. Writing

| Nr. | Item | Variants | Notes |
| --- | --- | --- | --- |
| 9.1 | Tally marks | Worn, White, Red, Gold |  |
| 9.2 | Sprayed skull | Red, Toxic, Blue, Purple, Gold |  |
| 9.3 | Words | HELL YES, MOM DAD, FREE ME, BAD DOG |  |
| 9.4 | Sprayed fire | Red, Blue, Green, Pink |  |
| 9.5 | Stabbed heart | Red, Pink, Black, Purple |  |
| 9.6 | Crown | Red, White, Purple, Gold |  |
| 9.7 | Big crack | Plain, Glowing red, Glowing green |  |

### 10. Mirror

| Nr. | Item | Variants | Notes |
| --- | --- | --- | --- |
| 10.1 | Mirror | Wood, Steel, Black, Gold |  |
| 10.2 | Cracked | Steel, Wood, Red |  |
| 10.3 | Medicine cabinet | White, Steel, Green, Gold |  |
| 10.4 | Round | Wood, Red, Blue, Gold |  |
| 10.5 | Heart | Red, Pink, Purple, Gold |  |
| 10.6 | Coffin | Black, Wood, Purple, Gold |  |

### 11. Sink

| Nr. | Item | Variants | Notes |
| --- | --- | --- | --- |
| 11.1 | Sink | White, Steel, Pink, Black, Gold |  |
| 11.2 | Bucket | Steel, Red, Blue |  |
| 11.3 | Marble | White, Black, Green, Pink |  |
| 11.4 | Oil drum | Red, Blue, Toxic, Black |  |
| 11.5 | Skull | Bone, Black, Red, Gold |  |

### 12. Toilet

| Nr. | Item | Variants | Notes |
| --- | --- | --- | --- |
| 12.1 | Toilet | White, Steel, Pink, Black, Gold |  |
| 12.2 | Bucket | Steel, Red, Blue, Gold |  |
| 12.3 | Throne | Steel, Black, Purple, Gold |  |
| 12.4 | Electric chair | Wood, Black, Gold |  |
| 12.5 | Outhouse | Wood, Red, Green |  |

### 13. Paper

| Nr. | Item | Variants | Notes |
| --- | --- | --- | --- |
| 13.1 | Roll | White, Pink, Blue, Gold |  |
| 13.2 | Newspaper | White, Worn, Pink |  |
| 13.3 | Money | Green, Purple, Gold |  |
| 13.4 | Sandpaper | Wood, Red, Black |  |
| 13.5 | Barbed wire | Steel, Orange, Gold |  |

### 14. Corner

| Nr. | Item | Variants | Notes |
| --- | --- | --- | --- |
| 14.1 | Crate | Wood, Worn, Green, Red, Gold |  |
| 14.2 | Table | Wood, Steel, Black, Red, Gold |  |
| 14.3 | Fridge | White, Black, Red, Gold, Flames, Skull |  |
| 14.4 | Safe | Steel, Green, Black, Gold |  |
| 14.5 | Weight bench | Black, Red, Blue, Gold |  |
| 14.6 | Oil drum | Red, Blue, Toxic, Black, Flames |  |
| 14.7 | Tool chest | Red, Blue, Black, Gold |  |
| 14.8 | Guitar amp | Black, Red, Purple, Gold |  |

### 15. On the corner (needs 14)

| Nr. | Item | Variants | Notes |
| --- | --- | --- | --- |
| 15.1 | Radio | Steel, Wood, Red, Green, Black, Gold |  |
| 15.2 | Boombox | Steel, Red, Pink, Blue, Gold |  |
| 15.3 | TV | Wood, Steel, Red, Black, Gold |  |
| 15.4 | Chess board | Wood, Steel, Red, Gold |  |
| 15.5 | Tank | Fish, Piranhas, Snake, Piranhas in gold |  |
| 15.6 | Moonshine still | Copper, Steel, Toxic, Gold |  |
| 15.7 | Record player | Wood, Red, Black, Gold |  |
| 15.8 | Tattoo machine | Steel, Red, Purple, Gold |  |
| 15.9 | Lava lamp | Red, Orange, Blue, Purple, Toxic |  |
| 15.10 | Rat cage | Steel, Red, Gold |  |

### 16. Bed frame

| Nr. | Item | Variants | Notes |
| --- | --- | --- | --- |
| 16.1 | Plain | Steel, Wood, Black, Red, Gold |  |
| 16.2 | Carved | Wood, White, Black, Gold |  |
| 16.3 | Race car | Red, Blue, Toxic, Gold, Black with flames |  |
| 16.4 | Motorcycle | Red, Orange, Black, Gold |  |
| 16.5 | Coffin | Wood, Black, Red, Gold |  |
| 16.6 | Bones | Bone, Black, Red, Gold |  |
| 16.7 | Fire | Red, Blue, Green, Pink |  |

### 17. Blanket

| Nr. | Item | Variants | Notes |
| --- | --- | --- | --- |
| 17.1 | Plain | Worn, Green, Blue, Red, Purple, Black, Gold |  |
| 17.2 | Patterns | Checks, Plaid, Patches, Camo, Prison stripes, Racing, Cash, Eight balls |  |
| 17.3 | Animal | Leopard, Purple leopard, Tiger, White tiger, Zebra |  |
| 17.4 | Hardcore | Flames, Skulls, Bones, Lightning, Crosses, Web, Blood |  |
| 17.5 | Soft | Hearts, Stars |  |

### 18. Pillow

| Nr. | Item | Variants | Notes |
| --- | --- | --- | --- |
| 18.1 | Pillow | Worn, White, Red, Blue, Gold, Leopard, Tiger, Flames |  |
| 18.2 | Heart | Red, Pink, Purple, Black, Gold |  |
| 18.3 | Rolled jacket | Black, Brown, Orange, Blue |  |
| 18.4 | Skull | Bone, Black, Red, Gold |  |
| 18.5 | Cinder block | Steel, Red, Gold |  |
| 18.6 | Bone | Bone, Pink, Black, Gold |  |

### 19. On the bed

| Nr. | Item | Variants | Notes |
| --- | --- | --- | --- |
| 19.1 | Cat | Orange, Black, Worn, White, Gold |  |
| 19.2 | Mad dog | Brown, Grey, Worn, White, Gold |  |
| 19.3 | Teddy | Brown, Pink, Grey, Purple, Gold |  |
| 19.4 | Snake | Green, Red, Purple, Gold |  |
| 19.5 | Magazine | Dogs, Muscles, Bikes |  |
| 19.6 | Pizza | Worn, Red, White |  |
| 19.7 | Poker | Green, Red, Gold |  |
| 19.8 | Revolver | Wood, Black, Bone, Gold |  |

### 20. Under the bed

| Nr. | Item | Variants | Notes |
| --- | --- | --- | --- |
| 20.1 | Boots | Black, Brown, Red, Gold |  |
| 20.2 | Suitcase | Wood, Steel, Red, Gold |  |
| 20.3 | Acoustic guitar | Wood, Black, Red, Blue |  |
| 20.4 | Electric guitar | Red, Black, Purple, Gold, Flames |  |
| 20.5 | Escape tunnel | Worn, Steel, Gold |  |
| 20.6 | Something alive | Yellow, Red, Toxic, Blue |  |
| 20.7 | Bars of loot | Silver, Toxic, Gold |  |
| 20.8 | Dumbbells | Black, Red, Blue, Gold |  |
| 20.9 | Skeleton | Bone, Steel, Red, Gold |  |

### 21. Floor

| Nr. | Item | Variants | Notes |
| --- | --- | --- | --- |
| 21.1 | Rug | Red, Green, Blue, Purple, Black, Gold |  |
| 21.2 | Patterned rug | Persian, Checks, Plaid, Racing, Camo, Prison stripes |  |
| 21.3 | Animal rug | Leopard, Tiger, Zebra |  |
| 21.4 | Hardcore rug | Flames, Skulls, Bones, Lightning, Cash |  |
| 21.5 | Bear skin | Brown, White, Black |  |
| 21.6 | Tiger skin | Tiger, White tiger, Leopard |  |
| 21.7 | Ritual | Red, White, Purple, Toxic |  |
| 21.8 | Chalk outline | White, Red, Gold |  |
| 21.9 | Stain | Red, Toxic, Purple, Black |  |
| 21.10 | Tyre marks | Black, Red, Toxic |  |
| 21.11 | Drain | Steel, Orange, Gold |  |

## Questions for the user
- Race car, motorcycle and coffin beds cover what's under the bed. Is that fine?
