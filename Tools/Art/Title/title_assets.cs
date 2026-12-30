using UnityEngine; using UnityEditor; using System.Collections.Generic; using System.Linq;
if (!Application.dataPath.EndsWith("/Tukyowave/Assets") || Application.isPlaying) return "wrong project or playing";
string so = "Assets/Scripts/ScriptableObjects/";
T Get<T>(string p) where T : ScriptableObject { T a = AssetDatabase.LoadAssetAtPath<T>(p); if (a == null) { a = ScriptableObject.CreateInstance<T>(); AssetDatabase.CreateAsset(a, p); } return a; }
byte[] Hex(string s) { byte[] b = new byte[s.Length / 2]; for (int i = 0; i < b.Length; i++) b[i] = System.Convert.ToByte(s.Substring(i * 2, 2), 16); return b; }
float Fl(string s) => float.Parse(s, System.Globalization.CultureInfo.InvariantCulture);
TitleStampData d = Get<TitleStampData>(so + "UI/TitleStampData_Main.asset"); var rocks = new List<TitleStampData.Rubble>(); var spots = new List<TitleStampData.BloodSpot>(); var runs = new List<Vector2Int>();
foreach (string line in System.IO.File.ReadAllLines("Tools/Output/title_export.txt")) { string[] p = line.Split('|');
  if (p[0] == "PIECE") { ArenaPieceData a = Get<ArenaPieceData>(so + "Arena/Pieces/ArenaPieceData_" + p[1] + ".asset"); a.size = new Vector2Int(int.Parse(p[2]), int.Parse(p[3])); a.lampReach = Fl(p[4]); a.ambient = Fl(p[5]); a.order = int.Parse(p[6]); a.isSolid = true; byte[] c = Hex(p[7]); a.colors = Enumerable.Range(0, c.Length / 3).Select(i => new Color32(c[i * 3], c[i * 3 + 1], c[i * 3 + 2], 255)).ToArray(); a.pixels = Hex(p[8]); EditorUtility.SetDirty(a); }
  if (p[0] == "ROCK") { byte[] c = Hex(p[5]); rocks.Add(new TitleStampData.Rubble { place = new Vector2Int(int.Parse(p[1]), int.Parse(p[2])), offsets = Hex(p[4]), colors = Enumerable.Range(0, c.Length / 3).Select(i => MatterColors.Pack(new Color32(c[i * 3], c[i * 3 + 1], c[i * 3 + 2], 255), (SurfaceID)int.Parse(p[3]))).ToArray() }); }
  if (p[0] == "BLOOD") spots.Add(new TitleStampData.BloodSpot { place = new Vector2Int(int.Parse(p[1]), int.Parse(p[2])), reach = int.Parse(p[3]), drops = int.Parse(p[4]) });
  if (p[0] == "RUN") runs.Add(new Vector2Int(int.Parse(p[1]), int.Parse(p[2]))); }
d.rubble = rocks.ToArray(); d.bloodSpots = spots.ToArray(); d.runs = runs.ToArray(); EditorUtility.SetDirty(d);
MatterData stone = Get<MatterData>(so + "Matter/MatterData_Stone.asset"); stone.clumpSize = new IntRange(1, 6); stone.speed = new FloatRange(2f, 8f); stone.gravity = 45f; stone.fallSpeed = 30f; stone.turnTicks = 6; stone.bounciness = .2f; stone.slide = .45f; EditorUtility.SetDirty(stone);
SerializedObject reg = new SerializedObject(AssetDatabase.LoadAssetAtPath<MatterRegistry>(so + "Matter/MatterRegistry.asset")); SerializedProperty e = reg.FindProperty("entries"); bool has = false; for (int i = 0; i < e.arraySize; i++) has |= e.GetArrayElementAtIndex(i).FindPropertyRelative("id").intValue == (int)SurfaceID.Stone;
if (!has) { e.arraySize++; SerializedProperty n = e.GetArrayElementAtIndex(e.arraySize - 1); n.FindPropertyRelative("id").intValue = (int)SurfaceID.Stone; n.FindPropertyRelative("data").objectReferenceValue = stone; reg.ApplyModifiedPropertiesWithoutUndo(); }
if (AssetDatabase.LoadAssetAtPath<SkyConfig>(so + "Arena/SkyConfig_Title.asset") == null) AssetDatabase.CopyAsset(so + "Arena/SkyConfig.asset", so + "Arena/SkyConfig_Title.asset");
SkyConfig sky = AssetDatabase.LoadAssetAtPath<SkyConfig>(so + "Arena/SkyConfig_Title.asset"); sky.startHour = 3f; sky.hoursPerMinute = 0f; EditorUtility.SetDirty(sky); AssetDatabase.SaveAssets();
return rocks.Count + " rocks, " + spots.Count + " spots, " + runs.Count + " runs";
