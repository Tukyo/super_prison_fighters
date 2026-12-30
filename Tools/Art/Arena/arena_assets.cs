using UnityEngine; using UnityEditor; using System.Collections.Generic; using System.Linq;
if (!Application.dataPath.EndsWith("/Tukyowave/Assets") || Application.isPlaying) return "wrong project or playing";
string so = "Assets/Scripts/ScriptableObjects/"; string L = "Tools/Output/";
void Folder(string parent, string name) { if (!AssetDatabase.IsValidFolder(parent + "/" + name)) AssetDatabase.CreateFolder(parent, name); }
T Get<T>(string path) where T : ScriptableObject { T a = AssetDatabase.LoadAssetAtPath<T>(path); if (a == null) { a = ScriptableObject.CreateInstance<T>(); AssetDatabase.CreateAsset(a, path); } return a; }
byte[] Hex(string s) { byte[] b = new byte[s.Length / 2]; for (int i = 0; i < b.Length; i++) b[i] = System.Convert.ToByte(s.Substring(i * 2, 2), 16); return b; }
float Fl(string s) => float.Parse(s, System.Globalization.CultureInfo.InvariantCulture);
// front drawings
BodyPartRegistry reg = AssetDatabase.LoadAssetAtPath<BodyPartRegistry>(so + "Entity/Body/BodyPartRegistry.asset"); PixelBodyData cur = null; var front = new List<PixelBodyData.Piece>(); int fronts = 0;
void Finish() { if (cur == null) return; cur.frontPieces = front.ToArray(); front.Clear(); EditorUtility.SetDirty(cur); fronts++; }
foreach (string line in System.IO.File.ReadAllLines(L + "parts_export.txt")) { string[] p = line.Split('|');
  if (p[0] == "PART") { Finish(); if (p[1] == "Base") { cur = AssetDatabase.LoadAssetAtPath<PixelBodyData>(so + "Entity/Body/PixelBodyData_Skin.asset"); continue; } LookSlot slot = (LookSlot)System.Enum.Parse(typeof(LookSlot), p[1]); cur = null; for (int i = 1; i <= reg.Count(slot); i++) if (reg.Get(slot, i).label == p[2]) cur = reg.Get(slot, i); if (cur == null) return "no part " + line; }
  else if (p[0] == "FRONT") front.Add(new PixelBodyData.Piece { layer = (BodyLayer)int.Parse(p[1]), segment = (BodySegment)int.Parse(p[2]), area = new RectInt(int.Parse(p[3]), int.Parse(p[4]), int.Parse(p[5]), int.Parse(p[6])), pixels = Hex(p[7]) }); }
Finish();
// kit
Folder(so + "Arena", "Pieces"); int kit = 0;
foreach (string line in System.IO.File.ReadAllLines(L + "kit_export.txt")) { string[] p = line.Split('|'); ArenaPieceData d = Get<ArenaPieceData>(so + "Arena/Pieces/ArenaPieceData_" + p[0] + ".asset");
  d.size = new Vector2Int(int.Parse(p[1]), int.Parse(p[2])); d.frames = int.Parse(p[3]); d.framesPerSecond = Fl(p[4]); d.lampReach = Fl(p[5]); d.ambient = Fl(p[6]); d.leftAndRight = new Vector2Int(int.Parse(p[7]), int.Parse(p[8])); d.bottomAndTop = new Vector2Int(int.Parse(p[9]), int.Parse(p[10])); d.order = int.Parse(p[11]); d.isSolid = p[12] == "1"; d.sway = new Vector2(Fl(p[13]), Fl(p[14]));
  byte[] c = Hex(p[15]); d.colors = new Color32[c.Length / 3]; for (int i = 0; i < d.colors.Length; i++) d.colors[i] = new Color32(c[i * 3], c[i * 3 + 1], c[i * 3 + 2], 255); d.pixels = Hex(p[16]); EditorUtility.SetDirty(d); kit++; }
// configs
LightConfig light = Get<LightConfig>(so + "Arena/LightConfig.asset"); light.shadowShader = Shader.Find("Custom/LightReach_Shader"); light.lightShader = Shader.Find("Custom/Light_Shader"); EditorUtility.SetDirty(light);
SkyConfig sky = Get<SkyConfig>(so + "Arena/SkyConfig.asset"); Color C(float r, float g, float b) => new Color(r, g, b, 1f); SkyHour H(float h, Color t, Color b, Color a, Color m, float s) => new SkyHour { hour = h, top = t, bottom = b, ambient = a, beam = m, stars = s };
Color nt = C(.08f, .1f, .27f), nb = C(.14f, .17f, .38f), na = C(.36f, .43f, .6f), nm = C(.5f, .68f, 1f);
sky.hours = new[] { H(4.6f, nt, nb, na, nm, 1f), H(6f, C(.28f, .26f, .46f), C(.85f, .5f, .36f), C(.46f, .44f, .54f), C(1.1f, .7f, .5f), .2f), H(8f, C(.36f, .56f, .82f), C(.72f, .8f, .88f), C(.58f, .6f, .64f), C(1.3f, 1.15f, .9f), 0f), H(16.5f, C(.36f, .56f, .82f), C(.72f, .8f, .88f), C(.58f, .6f, .64f), C(1.3f, 1.15f, .9f), 0f), H(18.5f, C(.32f, .26f, .48f), C(.9f, .45f, .28f), C(.48f, .42f, .5f), C(1.2f, .7f, .45f), .1f), H(20.5f, nt, nb, na, nm, 1f) }; EditorUtility.SetDirty(sky);
// poses
Folder(so + "Entity/Body", "Poses"); void Pose(string n, float up, float fore, bool hands, int drop, int spread, bool covered, float speed, float bob, float swing) { PrisonerPoseData p = Get<PrisonerPoseData>(so + "Entity/Body/Poses/PrisonerPoseData_" + n + ".asset"); p.upperArm = up; p.forearm = fore; p.areHandsInFront = hands; p.drop = drop; p.spread = spread; p.isCovered = covered; p.speed = speed; p.bob = bob; p.armSwing = swing; EditorUtility.SetDirty(p); }
Pose("Stand", 3, 3, false, 0, 0, false, .35f, 1, 0); Pose("Grip_Bars", 24, 166, true, 0, 0, false, .3f, 1, 0); Pose("Shake_Bars", 26, 164, true, 0, 0, false, 3.2f, 2, 3); Pose("Cheer", 118, 168, false, 0, 1, false, 2.4f, 2, 14); Pose("Arms_Crossed", 8, -98, false, 0, 0, false, .3f, 1, 0); Pose("Sit", 12, -26, false, 9, 1, false, .3f, 1, 0); Pose("Sit_Reading", 20, -152, false, 9, 1, false, .25f, 0, 0); Pose("Sleep", 6, 6, false, 0, 0, true, .22f, 1, 0);
// materials
Material Mat(string n, string sh) { string path = "Assets/Materials/" + n + ".mat"; Material m = AssetDatabase.LoadAssetAtPath<Material>(path); if (m == null) { m = new Material(Shader.Find(sh)); AssetDatabase.CreateAsset(m, path); } return m; }
Material crowd = Mat("Crowd_Material", "Custom/PixelBody_Shader"); crowd.SetFloat("_BackShade", 1f); crowd.SetFloat("_LampReach", .42f); crowd.SetFloat("_Ambient", .74f); crowd.SetFloat("_Tint", .86f); crowd.SetFloat("_IsShadowed", 1f); EditorUtility.SetDirty(crowd);
Material beam = Mat("WindowBeam_Material", "Custom/WindowBeam_Shader"); beam.SetFloat("_Strength", 1.6f); EditorUtility.SetDirty(beam);
// a prisoner seen from the front
GameObject quadSource = GameObject.CreatePrimitive(PrimitiveType.Quad); Mesh quad = quadSource.GetComponent<MeshFilter>().sharedMesh; Object.DestroyImmediate(quadSource);
GameObject man = new GameObject("Prefab_Entity_Prisoner_Front"); PrisonerView view = man.AddComponent<PrisonerView>(); CrowdMember member = man.AddComponent<CrowdMember>(); Vector3 scale = new Vector3(76f / 36f, 76f / 36f, 1f);
GameObject body = new GameObject("Body"); body.transform.SetParent(man.transform); body.transform.localScale = scale; body.AddComponent<MeshFilter>().sharedMesh = quad; MeshRenderer br = body.AddComponent<MeshRenderer>(); br.sharedMaterial = crowd; br.sortingOrder = -50; PixelBody pb = body.AddComponent<PixelBody>();
GameObject close = new GameObject("Hands_In_Front"); close.transform.SetParent(man.transform); close.transform.localScale = scale; close.AddComponent<MeshFilter>().sharedMesh = quad; MeshRenderer cr = close.AddComponent<MeshRenderer>(); cr.sharedMaterial = crowd; cr.sortingOrder = -39; cr.enabled = false;
PlayerLookConfig looks = AssetDatabase.LoadAssetAtPath<PlayerLookConfig>(so + "Entity/Player/PlayerLookConfig.asset"); SerializedObject s1 = new SerializedObject(pb); s1.FindProperty("parts").arraySize = 1; s1.FindProperty("parts").GetArrayElementAtIndex(0).objectReferenceValue = AssetDatabase.LoadAssetAtPath<PixelBodyData>(so + "Entity/Body/PixelBodyData_Skin.asset"); s1.FindProperty("closeRenderer").objectReferenceValue = cr; s1.FindProperty("isFrontView").boolValue = true; s1.ApplyModifiedPropertiesWithoutUndo();
SerializedObject s2 = new SerializedObject(view); s2.FindProperty("pixelBody").objectReferenceValue = pb; s2.FindProperty("config").objectReferenceValue = looks; s2.ApplyModifiedPropertiesWithoutUndo();
SerializedObject s3 = new SerializedObject(member); s3.FindProperty("looks").objectReferenceValue = looks; s3.FindProperty("pose").objectReferenceValue = AssetDatabase.LoadAssetAtPath<PrisonerPoseData>(so + "Entity/Body/Poses/PrisonerPoseData_Stand.asset"); s3.FindProperty("excitedPose").objectReferenceValue = AssetDatabase.LoadAssetAtPath<PrisonerPoseData>(so + "Entity/Body/Poses/PrisonerPoseData_Cheer.asset"); s3.ApplyModifiedPropertiesWithoutUndo();
PrefabUtility.SaveAsPrefabAsset(man, "Assets/Prefabs/Entity/Prefab_Entity_Prisoner_Front.prefab"); Object.DestroyImmediate(man);
AssetDatabase.SaveAssets(); return "fronts " + fronts + " kit " + kit;
