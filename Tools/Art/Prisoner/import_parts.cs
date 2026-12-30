using UnityEngine; using UnityEditor; using System.Collections.Generic; using System.Linq;
if (!Application.dataPath.EndsWith("/Tukyowave/Assets") || Application.isPlaying) return "wrong project or playing";
string dir = "Assets/Scripts/ScriptableObjects/Entity/Body/", sub = dir + "Parts";
if (!AssetDatabase.IsValidFolder(sub)) AssetDatabase.CreateFolder("Assets/Scripts/ScriptableObjects/Entity/Body", "Parts");
var metal = new HashSet<string> { "Bucket", "Headphones", "Muzzle", "Gold chain", "Chain", "Knife", "Spikes", "Rings", "Broken cuffs" };
Color Hex(string h) { ColorUtility.TryParseHtmlString("#" + h, out Color c); return c; }
var entries = new List<BodyPartData>(); PixelBodyData skin = null; PixelBodyData current = null; var pieces = new List<PixelBodyData.Piece>(); string[] details = null; int ember = 0;
void Finish() { if (current == null) return; current.pieces = pieces.ToArray(); pieces.Clear(); EditorUtility.SetDirty(current); }
foreach (string line in System.IO.File.ReadAllLines("Tools/Output/parts_export.txt")) {
  string[] p = line.Split('|');
  if (p[0] == "PART") { Finish();
    if (p[1] == "Base") { string path = dir + "PixelBodyData_Skin.asset"; skin = AssetDatabase.LoadAssetAtPath<PixelBodyData>(path); if (skin == null) { skin = ScriptableObject.CreateInstance<PixelBodyData>(); AssetDatabase.CreateAsset(skin, path); } current = skin; continue; }
    string name = System.Text.RegularExpressions.Regex.Replace(p[2], "[^A-Za-z]+", "_").Trim('_'); string file = sub + "/BodyPartData_" + p[1] + "_" + name + ".asset";
    BodyPartData part = AssetDatabase.LoadAssetAtPath<BodyPartData>(file); if (part == null) { part = ScriptableObject.CreateInstance<BodyPartData>(); AssetDatabase.CreateAsset(part, file); }
    part.slot = (LookSlot)System.Enum.Parse(typeof(LookSlot), p[1]); part.label = p[2]; part.hiddenHairRows = new IntRange(int.Parse(p[3]), int.Parse(p[4])); part.material = metal.Contains(p[2]) ? SurfaceID.Metal : SurfaceID.Cloth; entries.Add(part); current = part; }
  else if (p[0] == "PIECE") { byte[] px = new byte[p[7].Length / 2]; for (int i = 0; i < px.Length; i++) px[i] = System.Convert.ToByte(p[7].Substring(i * 2, 2), 16); pieces.Add(new PixelBodyData.Piece { layer = (BodyLayer)int.Parse(p[1]), segment = (BodySegment)int.Parse(p[2]), area = new RectInt(int.Parse(p[3]), int.Parse(p[4]), int.Parse(p[5]), int.Parse(p[6])), pixels = px }); }
  else if (p[0] == "EMBER") ember = int.Parse(p[1]);
  else if (p[0] == "DETAILS") details = p.Skip(1).ToArray(); }
Finish();
BodyPartRegistry reg = AssetDatabase.LoadAssetAtPath<BodyPartRegistry>(dir + "BodyPartRegistry.asset"); if (reg == null) { reg = ScriptableObject.CreateInstance<BodyPartRegistry>(); AssetDatabase.CreateAsset(reg, dir + "BodyPartRegistry.asset"); }
SerializedObject rs = new SerializedObject(reg); var en = rs.FindProperty("entries"); en.arraySize = entries.Count; for (int i = 0; i < entries.Count; i++) en.GetArrayElementAtIndex(i).objectReferenceValue = entries[i]; rs.ApplyModifiedPropertiesWithoutUndo();
PlayerLookConfig cfg = AssetDatabase.LoadAssetAtPath<PlayerLookConfig>("Assets/Scripts/ScriptableObjects/Entity/Player/PlayerLookConfig.asset");
int picked = System.Enum.GetValues(typeof(PixelRamp)).Length; var ramps = new List<PixelColors>(cfg.ramps.Take(15)); while (ramps.Count < picked) ramps.Add(cfg.ramps[5]);
PixelColors Group(int i) { Color C(int k) => i * 4 + k < details.Length ? Hex(details[i * 4 + k]) : Color.black; return new PixelColors { dark = C(0), mid = C(1), light = C(2), bright = C(3) }; }
ramps[2] = Group(0); for (int i = 1; i * 4 < details.Length; i++) ramps.Add(Group(i));
cfg.ramps = ramps.ToArray(); cfg.emberShade = ember; cfg.parts = reg;
Color[] All(string s) => s.Split(' ').Select(Hex).ToArray();
cfg.skinColors = All("e0bfa8 dfa577 c49b68 8c5d40 5e3c2e"); cfg.hairColors = All("2b2a38 4d3325 55b526 e03a90 e6c960 c92e1a 2a7dcc 96969c 8b4dc6"); cfg.jumpsuitColors = All("d9661f d9661f 2f74cc 429c4b 8b4dc6 8c8c97 353440 d9b02a c92e1a");
cfg.undergarmentColors = All("ccc7ba e4e4e6 353440 c92e1a 2a7dcc"); cfg.tattooColors = All("2b3a4c 2b3a4c 1b1a24 8f1a12"); cfg.accessoryColors = All("353440 453429 84502e 98a2b2 dcb03a c92e1a e03a90 2a7dcc e4e4e6 55b526 8f7a6a");
cfg.myLook = PrisonerLook.CreateRandom(cfg); EditorUtility.SetDirty(cfg);
PixelBodyData anatomy = AssetDatabase.LoadAssetAtPath<PixelBodyData>(dir + "PixelBodyData_Anatomy.asset");
foreach (string path in new[] { "Assets/Prefabs/Entity/Prefab_Entity_Player.prefab", "Assets/Prefabs/Combat/Prefab_Combat_Severed_Piece.prefab" }) { GameObject root = PrefabUtility.LoadPrefabContents(path); PixelBody body = root.GetComponentInChildren<PixelBody>(true); SerializedObject so = new SerializedObject(body); var ps = so.FindProperty("parts"); ps.arraySize = 2; ps.GetArrayElementAtIndex(0).objectReferenceValue = skin; ps.GetArrayElementAtIndex(1).objectReferenceValue = anatomy; so.ApplyModifiedPropertiesWithoutUndo(); if (path.Contains("Player")) body.transform.localScale = new Vector3(76f / 36f, 76f / 36f, 1f); PrefabUtility.SaveAsPrefabAsset(root, path); PrefabUtility.UnloadPrefabContents(root); }
foreach (string old in new[] { "Arms", "Hair", "Head", "Legs", "Shoes", "Torso" }) AssetDatabase.DeleteAsset(dir + "PixelBodyData_" + old + ".asset");
AssetDatabase.SaveAssets(); AssetDatabase.ForceReserializeAssets(new[] { "Assets/Scripts/ScriptableObjects/Matter/MatterConfig.asset" });
return "parts " + entries.Count + " ramps " + ramps.Count + " ember " + ember;
