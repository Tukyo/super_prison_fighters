using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq; using System.Collections.Generic;
// Makes the pieces from cigarettes_export.txt, the config, and puts the managers and the pile into Scene_Menu. Can run again; the pile is placed anew then
if (!Application.dataPath.EndsWith("/Tukyowave/Assets") || Application.isPlaying) return "wrong project or playing";
var scene = EditorSceneManager.GetActiveScene(); if (scene.isDirty || scene.name != "Scene_Menu") return "open a saved Scene_Menu first";
const float U = 1f / 36f; string so = "Assets/Scripts/ScriptableObjects/";
T Get<T>(string p) where T : ScriptableObject { T a = AssetDatabase.LoadAssetAtPath<T>(p); if (a == null) { a = ScriptableObject.CreateInstance<T>(); AssetDatabase.CreateAsset(a, p); } return a; }
byte[] Hex(string s) { byte[] b = new byte[s.Length / 2]; for (int i = 0; i < b.Length; i++) b[i] = System.Convert.ToByte(s.Substring(i * 2, 2), 16); return b; }
void Ref(Object o, string f, Object v) { SerializedObject s = new SerializedObject(o); SerializedProperty q = s.FindProperty(f); if (q == null) throw new System.Exception(o.GetType() + " has no " + f); q.objectReferenceValue = v; s.ApplyModifiedPropertiesWithoutUndo(); }
void Refs(Object o, string f, List<GameObject> v) { SerializedObject s = new SerializedObject(o); SerializedProperty q = s.FindProperty(f); q.arraySize = v.Count; for (int i = 0; i < v.Count; i++) q.GetArrayElementAtIndex(i).objectReferenceValue = v[i]; s.ApplyModifiedPropertiesWithoutUndo(); }
foreach (string line in System.IO.File.ReadAllLines("Tools/Output/cigarettes_export.txt")) { string[] p = line.Split('|'); ArenaPieceData a = Get<ArenaPieceData>(so + "Arena/Pieces/ArenaPieceData_" + p[0] + ".asset"); a.size = new Vector2Int(int.Parse(p[1]), int.Parse(p[2])); a.order = int.Parse(p[3]); a.lampReach = 0.8f; a.ambient = 0.9f; byte[] c = Hex(p[4]); a.colors = Enumerable.Range(0, c.Length / 3).Select(i => new Color32(c[i * 3], c[i * 3 + 1], c[i * 3 + 2], 255)).ToArray(); a.pixels = Hex(p[5]); EditorUtility.SetDirty(a); }
CigaretteConfig config = Get<CigaretteConfig>(so + "Cigarettes/CigaretteConfig.asset"); PlayerLookConfig looks = AssetDatabase.LoadAssetAtPath<PlayerLookConfig>(so + "Entity/Player/PlayerLookConfig.asset"); Shader arena = Shader.Find("Custom/Arena_Shader");
GameObject[] roots = scene.GetRootGameObjects(); int after = roots.First(r => r.name == "GameManager").transform.GetSiblingIndex();
GameObject Manager<T>(string n) where T : Component { GameObject g = roots.FirstOrDefault(r => r.name == n); if (g == null) { g = new GameObject(n); g.AddComponent<T>(); g.transform.SetSiblingIndex(++after); } return g; }
Manager<DataPersistenceManager>("DataPersistenceManager"); Ref(Manager<ProfileManager>("ProfileManager").GetComponent<ProfileManager>(), "looks", looks); Ref(Manager<CigaretteManager>("CigaretteManager").GetComponent<CigaretteManager>(), "config", config);
Transform room = roots.First(r => r.name == "World_Cells").transform.Find("Room"); Transform old = room.Find("Cigarettes"); if (old) Object.DestroyImmediate(old.gameObject);
GameObject pile = new GameObject("Cigarettes"); pile.transform.SetParent(room, false); CigarettePile shown = pile.AddComponent<CigarettePile>();
GameObject Put(string n, string data, int x, int y, int depth, bool flip) { GameObject g = new GameObject(n); g.transform.SetParent(pile.transform); g.transform.position = new Vector3(x * U, y * U, -0.001f * depth); ArenaPiece a = g.AddComponent<ArenaPiece>(); Ref(a, "shader", arena); a.Set(AssetDatabase.LoadAssetAtPath<ArenaPieceData>(so + "Arena/Pieces/ArenaPieceData_" + data + ".asset"), Vector2Int.zero, flip); return g; }
List<GameObject> loose = new(), packs = new(), cartons = new();
// A heap, widest at the bottom. x, y, which drawing, whether it's mirrored
string[] drawings = { "Cigarette_Flat", "Cigarette_Shaded", "Cigarette_Slanted" };
int[][] heap = { new[] {-232,23,0,0}, new[] {-227,23,1,1}, new[] {-236,23,1,0}, new[] {-223,23,0,0}, new[] {-230,24,1,1}, new[] {-225,24,0,0}, new[] {-234,24,0,1}, new[] {-220,23,1,1}, new[] {-228,25,0,0}, new[] {-237,24,2,0}, new[] {-221,24,2,1}, new[] {-232,25,1,0}, new[] {-224,25,0,1}, new[] {-230,26,0,1}, new[] {-226,26,1,0}, new[] {-234,26,2,0}, new[] {-228,27,0,0}, new[] {-224,26,2,1}, new[] {-229,28,1,1} };
for (int i = 0; i < heap.Length; i++) loose.Add(Put("Loose_" + i.ToString("00"), drawings[heap[i][2]], heap[i][0], heap[i][1], i, heap[i][3] == 1));
for (int i = 0; i < 9; i++) packs.Add(Put("Pack_" + i.ToString("00"), "Cigarette_Pack", i < 5 ? -216 + i * 4 : -214 + (i - 5) * 4, i < 5 ? 23 : 28, i, false));
int[] shift = { 0, 1, -1, 0, 1, 0 }; for (int i = 0; i < 6; i++) cartons.Add(Put("Carton_" + i.ToString("00"), "Cigarette_Carton", -192 + shift[i], 27 + i * 3, i, i % 2 == 1));
Refs(shown, "loose", loose); Refs(shown, "packs", packs); Refs(shown, "cartons", cartons);
EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets(); return "done " + loose.Count + " " + packs.Count + " " + cartons.Count + "";
