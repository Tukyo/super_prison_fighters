using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
// Makes the paints, and says which parts of each weapon can be painted with what. Can run again. A price that was changed by hand stays
if (!Application.dataPath.EndsWith("/Tukyowave/Assets") || Application.isPlaying) return "wrong project or playing";
string folder = "Assets/Scripts/ScriptableObjects/Combat/"; Dictionary<string, PaintData> paints = new();
Color C(string hex) { ColorUtility.TryParseHtmlString("#" + hex, out Color c); return c; }
PixelColors Ramp(string four) { string[] p = four.Split(' '); return new PixelColors { dark = C(p[0]), mid = C(p[1]), light = C(p[2]), bright = C(p[3]) }; }
void Paint(string name, int price, string color, PaintPattern pattern = PaintPattern.Plain, string accent = "000000 000000 000000 000000") { string path = folder + "Paints/PaintData_" + name.Replace(' ', '_') + ".asset"; PaintData d = AssetDatabase.LoadAssetAtPath<PaintData>(path); if (d == null) { d = ScriptableObject.CreateInstance<PaintData>(); d.price = price; AssetDatabase.CreateAsset(d, path); } d.label = name; d.color = Ramp(color); d.pattern = pattern; d.accent = Ramp(accent); EditorUtility.SetDirty(d); paints[name] = d; }
const string black = "0c0c10 1c1c22 2e2e36 4e4e5a", white = "8e8c88 c0beb8 e4e2dc ffffff", red = "4a0c10 861a1c c4302a ec5c48";
Paint("Black", 5, black); Paint("White", 5, white); Paint("Red", 5, red); Paint("Blue", 5, "10224a 1e4486 3070c4 5ea0ee"); Paint("Green", 5, "16381c 2c6a30 4aa046 86d068");
Paint("Purple", 5, "2a1244 4c2280 7e40c4 b47cf0"); Paint("Yellow", 5, "7a5c08 c49a12 f0c824 ffe974");
Paint("Gold", 100, "4e2804 8a4c08 bc7a14 dca032"); paints["Gold"].finish = PaintFinish.Gold;
Paint("Holographic", 250, "4c4c52 747478 a0a0a4 d2d2d6"); paints["Holographic"].finish = PaintFinish.Holographic;
Paint("Damascus", 25, "3c4450 6a7484 98a4b4 d0dae6", PaintPattern.Waves, "1c2028 343b48 4e5868 707c8e");
Paint("Tiger", 25, "7a3208 c05a12 f08a24 ffbe5c", PaintPattern.Stripes, black);
Paint("Snake", 25, "1e3a18 3c6428 6c9440 a4c468", PaintPattern.Scales, "2a2008 4a3a14 6e5a22 907a34");
Paint("Checkers", 25, white, PaintPattern.Checkers, black);
Paint("Hazard", 25, "7a5c08 c49a12 f0c824 ffe974", PaintPattern.Bands, black);
Paint("Charred", 25, "100c0a 201814 322620 483a32", PaintPattern.Speckles, "7a1e08 c83c0c f87020 ffb850");
Paint("Barber", 25, white, PaintPattern.Stripes, red);
PaintData[] List(params string[] camos) => new[] { "Black", "White", "Red", "Blue", "Green" }.Concat(camos).Append("Holographic").Select(n => paints[n]).ToArray();
PaintData[] metal = List("Damascus", "Tiger", "Gold"), grip = List("Snake", "Checkers", "Hazard"), wood = List("Charred", "Barber", "Gold"), small = List("Gold");
// Instead of a color the part has already
PaintData[] Swap(PaintData[] list, string old, string next) => list.Select(p => p == paints[old] ? paints[next] : p).ToArray();
PaintData[] darkGrip = Swap(grip, "Black", "Purple");
PaintZone Zone(string label, PaintData[] list, params (ItemPartID part, int color)[] covers) => new PaintZone { label = label, paints = list, covers = covers.Select(c => new PaintZone.Cover { part = c.part, color = c.color }).ToArray() };
void Weapon(string asset, params PaintZone[] zones) { ItemLookData d = AssetDatabase.LoadAssetAtPath<ItemLookData>(folder + asset + ".asset"); if (d == null) throw new System.Exception(asset); d.zones = zones; EditorUtility.SetDirty(d); }
const ItemPartID Frame = ItemPartID.Frame, Slide = ItemPartID.Slide, Barrel = ItemPartID.Barrel, Magazine = ItemPartID.Magazine, Handle = ItemPartID.Handle, Blade = ItemPartID.Blade, Head = ItemPartID.Head;
Weapon("WeaponLookData_Pistol", Zone("SLIDE", metal, (Slide, 0), (Barrel, 0)), Zone("FRAME", metal, (Frame, 0)), Zone("GRIP", grip, (Frame, 1), (Magazine, 1)));
Weapon("WeaponLookData_Shiv", Zone("BLADE", metal, (Blade, 1)), Zone("WRAP", grip, (Handle, 0)));
Weapon("WeaponLookData_Brass_Knuckles", Zone("METAL", metal, (Frame, 0))); Weapon("ItemLookData_Brass_Knuckles_Floor", Zone("METAL", metal, (Frame, 0)));
Weapon("WeaponLookData_Pipe", Zone("PIPE", metal, (Frame, 1), (Frame, 2)), Zone("JOINT", metal, (Head, 1), (Head, 2)), Zone("TAPE", darkGrip, (Handle, 0)));
Weapon("WeaponLookData_Baseball_Bat", Zone("WOOD", wood, (Handle, 0), (Head, 0)), Zone("PLATES", metal, (Head, 2)), Zone("GRIP", darkGrip, (Handle, 1)));
Weapon("WeaponLookData_Machete", Zone("BLADE", metal, (Blade, 1), (Blade, 2)), Zone("HANDLE", wood, (Handle, 0)));
Weapon("WeaponLookData_Fire_Axe", Zone("HEAD", Swap(metal, "Red", "Yellow"), (Head, 1)), Zone("EDGE", metal, (Head, 2)), Zone("HANDLE", wood, (Handle, 0), (Head, 0)));
Weapon("WeaponLookData_Katana", Zone("BLADE", metal, (Blade, 3)), Zone("GUARD", List(), (Frame, 2)), Zone("GRIP", darkGrip, (Handle, 0)), Zone("CORD", small, (Handle, 1)));
const ItemPartID Stock = ItemPartID.Stock, ForeEnd = ItemPartID.Fore_End;
Weapon("WeaponLookData_AK", Zone("METAL", metal, (Frame, 0)), Zone("WOOD", wood, (Stock, 1), (ForeEnd, 1)), Zone("MAG", metal, (Magazine, 0)), Zone("GRIP", grip, (Handle, 2)));
Weapon("WeaponLookData_SMG", Zone("METAL", metal, (Frame, 0)), Zone("MAG", metal, (Magazine, 0)), Zone("GRIP", grip, (Handle, 2)));
Weapon("WeaponLookData_Shotgun", Zone("METAL", metal, (Frame, 0)), Zone("STOCK", wood, (Stock, 1), (Stock, 2)), Zone("PUMP", wood, (ForeEnd, 1)));
Weapon("WeaponLookData_Sniper", Zone("METAL", metal, (Frame, 0), (Slide, 0), (Magazine, 0)), Zone("WOOD", wood, (Stock, 1), (ForeEnd, 1)), Zone("SCOPE", metal, (ItemPartID.Scope, 0)), Zone("GRIP", grip, (Handle, 2)));
Weapon("WeaponLookData_Minigun", Zone("METAL", metal, (Frame, 0), (Handle, 0)), Zone("BARRELS", metal, (Barrel, 0)), Zone("AMMO", small, (Magazine, 4)));
// The rocket flies on its own, but its paint comes from the gun, so both need the same zones
foreach (string rpg in new[] { "WeaponLookData_RPG", "ItemLookData_Rocket" }) Weapon(rpg, Zone("METAL", metal, (Frame, 0)), Zone("WOOD", wood, (Stock, 1)), Zone("ROCKET", Swap(metal, "Green", "Purple"), (Head, 3)), Zone("GRIP", grip, (Handle, 2)));
// A camo turns into a few spots on something this small. Its belt version has the same zones, so the same paints
foreach (string grenade in new[] { "WeaponLookData_Grenade", "ItemLookData_Grenade_Belt" }) Weapon(grenade, Zone("BODY", Swap(List("Hazard", "Gold"), "Green", "Purple"), (Frame, 0)), Zone("TOP", small, (Head, 1), (ItemPartID.Lever, 1)));
AssetDatabase.SaveAssets(); return paints.Count + " paints";
