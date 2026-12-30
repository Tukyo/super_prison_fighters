using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine.SceneManagement; using System.Linq;
if (!Application.dataPath.EndsWith("/Tukyowave/Assets") || Application.isPlaying) return "wrong project or playing";
Scene main = SceneManager.GetActiveScene(); if (main.name != "Scene_Main" || main.isDirty) return "active is " + main.name + " dirty " + main.isDirty;
string so = "Assets/Scripts/ScriptableObjects/"; Shader arena = Shader.Find("Custom/Arena_Shader"); const float U = 1f / 36f;
void Ref(Object o, string f, Object v) { SerializedObject s = new SerializedObject(o); SerializedProperty q = s.FindProperty(f); if (q == null) throw new System.Exception("no field " + f); q.objectReferenceValue = v; s.ApplyModifiedPropertiesWithoutUndo(); }
ArenaPieceData Piece(string n) => AssetDatabase.LoadAssetAtPath<ArenaPieceData>(so + "Arena/Pieces/ArenaPieceData_" + n + ".asset");
Scene menu = EditorSceneManager.OpenScene("Assets/Scenes/Scene_Menu.unity", OpenSceneMode.Additive); SceneManager.SetActiveScene(menu); string roots = string.Join(", ", menu.GetRootGameObjects().Select(g => g.name));
try {
  foreach (GameObject g in menu.GetRootGameObjects()) if (g.name == "Prefab_UI_Title_Screen" || g.name == "Title_Room") Object.DestroyImmediate(g);
  GameObject Find(Scene s, string n) => s.GetRootGameObjects().First(g => g.name == n);
  GameObject cam = Find(menu, "MainCamera");
  foreach (string n in new[] { "LevelManager", "BloodManager", "MatterManager", "LightManager", "SkyManager" }) { GameObject old = menu.GetRootGameObjects().FirstOrDefault(g => g.name == n); if (old) Object.DestroyImmediate(old); GameObject c = Object.Instantiate(Find(main, n)); c.name = n; }
  Ref(Find(menu, "LightManager").GetComponent<LightManager>(), "arenaCamera", cam.GetComponent<Camera>()); Ref(Find(menu, "SkyManager").GetComponent<SkyManager>(), "config", AssetDatabase.LoadAssetAtPath<SkyConfig>(so + "Arena/SkyConfig_Title.asset"));
  GameObject room = new GameObject("Title_Room");
  GameObject Add(Transform parent, string n, string piece, int x, int y, Vector2Int size) { GameObject g = new GameObject(n); g.transform.SetParent(parent); g.transform.position = new Vector3(x * U, y * U, 0); ArenaPiece p = g.AddComponent<ArenaPiece>(); Ref(p, "shader", arena); p.Set(Piece(piece), size, false); return g; }
  void Block(string n, string layer, float x0, float y0, float x1, float y1) { GameObject g = new GameObject(n); g.layer = LayerMask.NameToLayer(layer); g.transform.SetParent(room.transform); g.transform.position = new Vector3((x0 + x1) / 2 * U, (y0 + y1) / 2 * U, 0); g.AddComponent<BoxCollider2D>().size = new Vector2((x1 - x0) * U, (y1 - y0) * U); SerializedObject s = new SerializedObject(g.AddComponent<Surface>()); s.FindProperty("id").intValue = (int)SurfaceID.Stone; s.ApplyModifiedPropertiesWithoutUndo(); }
  Block("Floor", "Ground", -552, -306, 552, -236); Block("Wall_Left", "Wall", -552, -236, -516, 306); Block("Wall_Right", "Wall", 516, -236, 552, 306); Block("Ceiling", "Ceiling", -552, 306, 552, 342);
  Add(room.transform, "Wall_Look", "Title_Wall", -516, -236, new Vector2Int(1032, 542)); Add(room.transform, "Floor_Look", "Floor", -516, -306, new Vector2Int(1032, 70));
  GameObject lampPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Arena/Prefab_Arena_Lamp.prefab");
  foreach (int x in new[] { -396, -230, 0, 230, 396 }) { GameObject l = (GameObject)PrefabUtility.InstantiatePrefab(lampPrefab, room.transform); l.transform.position = new Vector3(x * U, 258 * U, 0); }
  // the title itself
  GameObject t = new GameObject("Prefab_UI_Title_Screen"); TitleScreenController tc = t.AddComponent<TitleScreenController>(); TitleStamp st = t.AddComponent<TitleStamp>(); MenuConfig mc = AssetDatabase.LoadAssetAtPath<MenuConfig>(so + "UI/MenuConfig.asset");
  GameObject hole = Add(t.transform, "Hole", "Title_Hole", -480, -270, Vector2Int.zero); GameObject pivot = new GameObject("Plate"); pivot.transform.SetParent(t.transform); pivot.transform.position = new Vector3(0, 11 * U, 0); Add(pivot.transform, "Plate_Look", "Title_Plate", -480, -270, Vector2Int.zero);
  GameObject prompt = new GameObject("Prompt"); prompt.transform.SetParent(t.transform); PixelFontData font = AssetDatabase.LoadAssetAtPath<PixelFontData>(so + "UI/PixelFontData_Main.asset");
  void Text(string n, int x, int y, Color32 c, int order) { GameObject g = new GameObject(n); g.transform.SetParent(prompt.transform); g.transform.position = new Vector3(x * U, y * U, 0); PixelText p = g.AddComponent<PixelText>(); SerializedObject s = new SerializedObject(p); s.FindProperty("font").objectReferenceValue = font; s.FindProperty("text").stringValue = "Press any button"; s.FindProperty("size").intValue = 2; s.FindProperty("color").colorValue = c; s.FindProperty("order").intValue = order; s.ApplyModifiedPropertiesWithoutUndo(); }
  Text("Text", 220, -160, new Color32(232, 226, 210, 255), 100); Text("Text_Shadow", 222, -162, new Color32(6, 6, 9, 255), 99); prompt.SetActive(false);
  Ref(tc, "stamp", st); Ref(tc, "prompt", prompt); Ref(tc, "config", mc); Ref(st, "data", AssetDatabase.LoadAssetAtPath<TitleStampData>(so + "UI/TitleStampData_Main.asset")); Ref(st, "config", mc); Ref(st, "plateDrawing", Piece("Title_Plate")); Ref(st, "plate", pivot.transform); Ref(st, "hole", hole);
  PrefabUtility.SaveAsPrefabAssetAndConnect(t, "Assets/Prefabs/UI/Prefab_UI_Title_Screen.prefab", InteractionMode.AutomatedAction); Ref(st, "shakenCamera", cam.transform);
  EditorUtility.SetDirty(mc); EditorSceneManager.SaveScene(menu);
} finally { SceneManager.SetActiveScene(main); EditorSceneManager.CloseScene(menu, true); }
AssetDatabase.SaveAssets(); return "roots were " + roots + "; main dirty " + main.isDirty;
