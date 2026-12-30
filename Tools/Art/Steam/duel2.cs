using UnityEngine; using System.Collections; using System.Collections.Generic; using System.Linq; using System.Reflection; using UnityEngine.Rendering.Universal;
if (!Application.dataPath.EndsWith("/Tukyowave/Assets")) return "wrong project";
const float U = 1f / 36f; string dir = "Tools/Output/duel2/"; BindingFlags F = BindingFlags.NonPublic | BindingFlags.Instance;
PlayerNetworkController me = PlayerNetworkController.All.First(p => p.IsPlayedHere()); me.enabled = false; me.GetComponentInChildren<PixelBody>().SetVisible(false); me.transform.Find("Name").gameObject.SetActive(false); PlayerNetworkController.All.Remove(me); me.transform.position = new Vector3(0f, 40f, 0f);
foreach (PlayerDummyController d in Object.FindObjectsByType<PlayerDummyController>(FindObjectsSortMode.None)) { PlayerNetworkController.All.Remove(d.GetComponent<PlayerNetworkController>()); d.gameObject.SetActive(false); }
PlayerLookConfig looks = UnityEditor.AssetDatabase.LoadAssetAtPath<PlayerLookConfig>("Assets/Scripts/ScriptableObjects/Entity/Player/PlayerLookConfig.asset");
Camera main = CameraManager.Instance.GetMainCamera(); GameObject cg = new GameObject("Film"); Camera cam = cg.AddComponent<Camera>(); cg.AddComponent<UniversalAdditionalCameraData>(); cam.orthographic = true; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black; cam.enabled = false; cam.cullingMask = main.cullingMask;
RenderTexture rt = new RenderTexture(480, 180, 24); Texture2D t = new Texture2D(480, 180, TextureFormat.RGB24, false); cam.targetTexture = rt; cam.orthographicSize = 2.5f; cam.transform.position = new Vector3(0, 144 * U, -10);
void Set(PlayerDummyController d, string n, object v) { typeof(PlayerDummyController).GetField(n, F).SetValue(d, v); }
Color32[] hairs = { new Color32(120, 220, 40, 255), new Color32(255, 70, 160, 255), new Color32(70, 190, 255, 255), new Color32(255, 220, 60, 255), new Color32(170, 80, 255, 255) };
PlayerDummyController Actor(float x, float y, bool gun, int who, float vx, float vy) {
  PrisonerLook l = PrisonerLook.CreateRandom(looks); l.parts[(int)LookSlot.Hair_Accessory] = 0; if (who < 2) { l.parts[(int)LookSlot.Face_Accessory] = 0; l.colors[(int)LookColor.Jumpsuit] = new Color32(238, 118, 40, 255); for (int h = 1; h <= looks.parts.Count(LookSlot.Hair); h++) { string n = looks.parts.Get(LookSlot.Hair, h).name.ToLower(); if (n.Contains(who == 0 ? "mohawk" : "spike") || who == 1 && n.Contains("liberty")) l.parts[(int)LookSlot.Hair] = (byte)h; } }
  l.colors[(int)LookColor.Hair] = hairs[who % 5]; if (who > 1 && who % 2 == 0) l.colors[(int)LookColor.Jumpsuit] = new Color32(238, 118, 40, 255); for (int c = 0; c < l.colors.Length; c++) { Color q = l.colors[c]; float g = c == (int)LookColor.Jumpsuit ? .62f : c == (int)LookColor.Skin ? .72f : .7f; l.colors[c] = new Color(q.r * g, q.g * g * (c == (int)LookColor.Jumpsuit ? .8f : 1f), q.b * g, 1f); }
  PlayerDummyController d = PlayerDummyControllerEditor.Spawn(DummyBehaviour.Fight, new Vector2(x * U, y * U)); d.GetComponent<PlayerController>().SetLook(l); d.GetComponent<HealthController>().SetCanDie(false); if (gun) d.GetComponent<PlayerWeaponController>().Equip(WeaponID.Pistol);
  Set(d, "nextDecision", 1e9f); Set(d, "move", 0f); Set(d, "aimOff", Random.Range(-7f, 7f)); Set(d, "nextShot", Time.time + Random.Range(.25f, .4f)); Set(d, "shotDelay", new FloatRange(.18f, .4f));
  PlayerController p = d.GetComponent<PlayerController>(); PlayerMoveState m = p.GetMoveState(); m.velocity = new Vector2(vx, vy); p.SetMoveState(m); return d; }
string log = "hair:"; for (int h = 1; h <= looks.parts.Count(LookSlot.Hair); h++) log += looks.parts.Get(LookSlot.Hair, h).name + ",";
IEnumerator Run() { Time.captureDeltaTime = .02f; const float G = 140f;
  for (int take = 0; take < 12; take++) { Random.InitState(300 + take); PlayerDummyControllerEditor.ClearDummies(); PlayerDummyControllerEditor.ClearBodies(); yield return null; int k = take % 4;
    if (k == 0) { Actor(-46, G, true, 0, 0, 0); Actor(46, G, true, 1, 0, 0); }
    if (k == 1) { Actor(-31, G, true, 0, 0, 0); Actor(31, G, true, 1, 0, 0); }
    if (k == 2) { Actor(-128, G, true, 4, 0, 0); Actor(-62, G, true, 0, 0, 0); Actor(20, G, true, 1, 0, 0); Actor(72, G, true, 2, 0, 0); Actor(134, G, true, 3, 0, 0); }
    if (k == 3) { Actor(-14, G, false, 0, 0, 0); Actor(10, G, false, 1, 0, 0); }
    for (int f = 0; f < 110; f++) { yield return null; if (f < 8 || f % 2 != 0) continue; yield return new WaitForEndOfFrame(); cam.Render(); RenderTexture.active = rt; t.ReadPixels(new Rect(0, 0, 480, 180), 0, 0); RenderTexture.active = null; System.IO.File.WriteAllBytes(dir + take.ToString("00") + "_" + f.ToString("000") + ".png", t.EncodeToPNG()); } }
  Time.captureDeltaTime = 0f; System.IO.File.WriteAllText(dir + "done.txt", "ok"); }
Unity.Netcode.NetworkManager.Singleton.GetComponent<ConnectionManager>().StartCoroutine(Run()); return log;
