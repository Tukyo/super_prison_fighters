using UnityEngine; using System.Collections; using System.Collections.Generic; using System.Linq; using System.Reflection; using UnityEngine.Rendering.Universal;
if (!Application.dataPath.EndsWith("/Tukyowave/Assets")) return "wrong project";
const float U = 1f / 36f; string dir = "Tools/Output/film/";
BindingFlags F = BindingFlags.NonPublic | BindingFlags.Instance;
PlayerLookConfig looks = UnityEditor.AssetDatabase.LoadAssetAtPath<PlayerLookConfig>("Assets/Scripts/ScriptableObjects/Entity/Player/PlayerLookConfig.asset");
PlayerNetworkController me = PlayerNetworkController.All.First(p => p.IsPlayedHere()); me.enabled = false; me.transform.position = new Vector3(11.5f, 5f, 0f); me.GetComponentInChildren<PixelBody>().SetVisible(false); me.transform.Find("Name").gameObject.SetActive(false);
// pose: 0 lean 1 fT 2 fK 3 bT 4 bK 5 fU 6 fE 7 bU 8 bE 9 fShift 10 bShift 11 fFoot 12 bFoot 13 headX
float[] Mix(float[] a, float[] b, float t) { float[] r = new float[a.Length]; for (int i = 0; i < r.Length; i++) r[i] = Mathf.Lerp(a[i], b[i], t); return r; }
Vector2 T(Vector2 v, float d) { return Quaternion.Euler(0, 0, d) * v; }
float Down(Vector2 v) { return Mathf.Atan2(v.x, -v.y) * Mathf.Rad2Deg; }
Vector2 R(Vector2 v) { return new Vector2(Mathf.Round(v.x), Mathf.Round(v.y)); }
Vector2 hipC = new Vector2(0, -2), sh = new Vector2(0, looks.shoulderHeight);
Vector2[] FL = { new Vector2(.9f, -2f), new Vector2(3.6f, -10.3f), new Vector2(2.6f, -19.3f) }, BL = { new Vector2(-1.2f, -2f), new Vector2(-2.6f, -10.7f), new Vector2(-5.4f, -19.3f) };
Vector2[] FA = { new Vector2(-.6f, 9.9f), new Vector2(3.2f, 4.7f), new Vector2(11f, 8.1f) }, BA = { new Vector2(1.8f, 10.1f), new Vector2(6.4f, 6.8f), new Vector2(12.2f, 8.7f) };
void Pose(PixelBody b, float[] p, float facing, bool grounded, float gun) {
  System.Action<Vector2[], float, float, float, System.Action<float, float, Vector2, Vector2>> solve = (l, th, kn, ft, done) => { float tt = th - Down(l[1] - l[0]), st = th - kn - Down(l[2] - l[1]); Vector2 k = l[0] + T(l[1] - l[0], tt); done(tt, st, k, k + T(l[2] - l[1], st)); };
  float low = 99f; System.Action<Vector2[], float, float, float> lowest = (l, th, kn, ft) => solve(l, th, kn, ft, (tt, st, k, a) => low = Mathf.Min(low, a.y + Mathf.Min(T(new Vector2(-2.2f, -3.2f), st * ft).y, T(new Vector2(4.7f, -3.2f), st * ft).y)));
  lowest(FL, p[1], p[2], p[11]); lowest(BL, p[3], p[4], p[12]);
  Vector2 shift = grounded ? Vector2.down * Mathf.Round(low + 22.5f) : Vector2.zero;
  solve(FL, p[1], p[2], p[11], (tt, st, k, a) => { b.SetSegment(BodySegment.Thigh_Front, tt, FL[0], FL[0] + shift); b.SetSegment(BodySegment.Shin_Front, st, FL[1], k + shift); b.SetSegment(BodySegment.Foot_Front, st * p[11], FL[2], a + shift); });
  solve(BL, p[3], p[4], p[12], (tt, st, k, a) => { b.SetSegment(BodySegment.Thigh_Back, tt, BL[0], BL[0] + shift); b.SetSegment(BodySegment.Shin_Back, st, BL[1], k + shift); b.SetSegment(BodySegment.Foot_Back, st * p[12], BL[2], a + shift); });
  Vector2 ls = R(T(sh - hipC, -p[0]) - (sh - hipC)), chest = shift + ls;
  b.SetSegment(BodySegment.Torso, -p[0], hipC, hipC + shift); b.SetSegment(BodySegment.Neck, 0, sh, sh + chest); b.SetSegment(BodySegment.Head, 0, sh, sh + chest + new Vector2(Mathf.Round(p[13]), 0));
  System.Action<Vector2[], float, float, float, float, BodySegment, BodySegment, BodySegment> arm = (a, u, e, s, ht, s1, s2, s3) => {
    Vector2 st = a[0] + chest + Vector2.right * Mathf.Round(s); float ut = u - Down(a[1] - a[0]), lt = u + e - Down(a[2] - a[1]);
    if (gun > -900f) { st = sh + T(a[0] - sh, gun) + chest; ut = lt = gun; }
    Vector2 el = st + T(a[1] - a[0], ut), w = el + T(a[2] - a[1], lt); b.SetSegment(s1, ut, a[0], st); b.SetSegment(s2, lt, a[1], el); b.SetSegment(s3, lt + (gun > -900f ? 0 : ht), a[2], w); };
  arm(FA, p[5], p[6], p[9], p[14], BodySegment.Upper_Arm_Front, BodySegment.Forearm_Front, BodySegment.Hand_Front); arm(BA, p[7], p[8], p[10], p[15], BodySegment.Upper_Arm_Back, BodySegment.Forearm_Back, BodySegment.Hand_Back);
  b.SetSegment(BodySegment.Weapon, gun > -900f ? gun : 0, sh, sh + chest); b.SetHeadInFront(false); b.SetFacing(facing); b.ApplyPose(); }
float[] guard = { 6, 32, 38, -16, 16, 22, 112, 48, 92, 0, 0, .5f, .5f, 0, 0, 0 };
float[] Swap(float[] a, params float[] kv) { float[] r = (float[])a.Clone(); for (int i = 0; i < kv.Length; i += 2) r[(int)kv[i]] = kv[i + 1]; return r; }
float[] windF = Swap(guard, 0, 0f, 5, -48f, 6, 118f, 9, -2f, 7, 60f, 8, 80f), hitF = Swap(guard, 0, 15f, 1, 40f, 2, 46f, 3, -32f, 4, 8f, 5, 91f, 6, 0f, 9, 4f, 14, 23f, 7, 10f, 8, 125f, 10, -2f);
float[] windB = Swap(guard, 0, 0f, 7, -40f, 8, 118f, 10, -3f, 5, 40f, 6, 95f), hitB = Swap(guard, 0, 17f, 1, 40f, 2, 46f, 3, -32f, 4, 8f, 7, 91f, 8, 0f, 10, 4f, 15, 18f, 5, -30f, 6, 118f, 9, -3f);
float[] upF = Swap(hitF, 0, -4f, 5, 148f, 1, 26f, 2, 28f, 3, -14f, 4, 8f, 9, 2f), downF = Swap(hitF, 0, 24f, 5, 44f, 1, 58f, 2, 74f, 3, -8f, 4, 48f);
float[] kwF = Swap(guard, 0, -4f, 1, 108f, 2, 124f, 3, -4f, 4, 14f, 5, 0f, 6, 90f, 7, 40f, 8, 90f, 11, 1f), kF = Swap(kwF, 0, -20f, 1, 93f, 2, 4f, 3, 2f, 4, 12f, 5, -42f, 6, 62f, 7, 52f, 8, 70f);
float[] kwB = Swap(guard, 0, -4f, 3, 108f, 4, 124f, 1, 4f, 2, 14f, 5, 30f, 6, 90f, 7, -10f, 8, 90f, 12, 1f), kB = Swap(kwB, 0, -20f, 3, 93f, 4, 4f, 1, 4f, 2, 12f, 5, 48f, 6, 70f, 7, -36f, 8, 62f);
float[] kLow = Swap(kF, 0, -10f, 1, 58f, 2, 2f), kHigh = Swap(kF, 0, -32f, 1, 122f, 2, 4f);
float[] hurt = Swap(guard, 0, -16f, 13, -2f, 1, 12f, 2, 20f, 3, -26f, 4, 22f, 5, 8f, 6, 40f, 7, 34f, 8, 36f), shoved = Swap(guard, 0, 22f, 13, 1f, 1, 44f, 2, 40f, 3, 2f, 4, 40f, 5, 62f, 6, 22f, 7, 78f, 8, 14f);
float[] air = Swap(guard, 0, 6f, 1, 92f, 2, 104f, 3, 30f, 4, 80f, 5, -30f, 6, 55f, 7, 42f, 8, 40f), flyOff = Swap(guard, 0, 10f, 1, 58f, 2, 70f, 3, -36f, 4, 26f, 5, -40f, 6, 50f, 7, 60f, 8, 40f);
float[] wallK = Swap(kF, 0, -8f, 1, 88f, 2, 26f, 3, 40f, 4, 96f), wallB = Swap(wallK, 1, 80f, 2, 78f, 0, 2f);
PixelBody Actor(float x, PrisonerLook look, bool gun) { PlayerDummyController d = PlayerDummyControllerEditor.Spawn(DummyBehaviour.Stand, new Vector2(x * U, (-234f + 22.5f) * U)); d.GetComponent<PlayerNetworkController>().enabled = false; d.GetComponent<PlayerController>().SetLook(look); PixelBody b = d.GetComponentInChildren<PixelBody>(); b.transform.localPosition = Vector3.zero; b.SetWeaponShown(gun); return b; }
void Put(PixelBody b, float x, float y) { b.transform.parent.position = new Vector3(x * U, y * U, 0); }
const float FY = -211.5f;
GameObject cg = new GameObject("Film"); Camera cam = cg.AddComponent<Camera>(); cg.AddComponent<UniversalAdditionalCameraData>(); cam.orthographic = true; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black; cam.enabled = false;
IEnumerator Film(string name, int W, int H, float cx, float cy, int frames, System.Action<int> step) {
  RenderTexture rt = new RenderTexture(W, H, 24); cam.targetTexture = rt; cam.orthographicSize = H / 72f; cam.transform.position = new Vector3(cx * U, cy * U, -10); Texture2D t = new Texture2D(W, H, TextureFormat.RGB24, false);
  for (int i = 0; i < frames; i++) { yield return null; step(i); yield return new WaitForEndOfFrame(); cam.Render(); RenderTexture.active = rt; t.ReadPixels(new Rect(0, 0, W, H), 0, 0); RenderTexture.active = null; System.IO.File.WriteAllBytes(dir + name + "_" + i.ToString("000") + ".png", t.EncodeToPNG()); } }
float[] Key(float f, params object[] k) { for (int i = 0; i + 3 < k.Length; i += 2) { float a = System.Convert.ToSingle(k[i]), b = System.Convert.ToSingle(k[i + 2]); if (f <= b) return Mix((float[])k[i + 1], (float[])k[i + 3], Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, f))); } return (float[])k[k.Length - 1]; }
void Spit(PixelBody b, float side, int n) { Vector2 m = (Vector2)b.transform.position + new Vector2(-side * 8f, 14f) * U; for (int i = 0; i < n; i++) BloodManager.Instance.AddSpurt(m, new Vector2(-side * Random.Range(1f, 4f), Random.Range(2f, 6f)), Random.Range(5, 8), b); }
void HatOff(PixelBody b, float side) { TornPixels torn = new TornPixels(); typeof(PixelBody).GetMethod("KnockHeadgearOff", F).Invoke(b, new object[] { torn }); b.Dress((PrisonerLook)typeof(PixelBody).GetField("look", F).GetValue(b)); if (torn.pixels.Count > 0) MatterManager.Instance.Throw(torn.pixels, b.GetPose(), (Vector2)b.transform.position / U, new Vector2(side * 4f, 4f), Vector2.right * side); }
IEnumerator Run() {
  Random.InitState(11); PrisonerLook a1 = looks.firstLook, b1 = PrisonerLook.CreateRandom(looks); int hats = looks.parts.Count(LookSlot.Hair_Accessory); for (int h = 1; h <= hats; h++) if (looks.parts.Get(LookSlot.Hair_Accessory, h).name.EndsWith("Beanie")) b1.parts[(int)LookSlot.Hair_Accessory] = (byte)h; b1.parts[(int)LookSlot.Face_Accessory] = 0; b1.colors[(int)LookColor.Jumpsuit] = new Color32(70, 110, 170, 255); b1.colors[(int)LookColor.Hair_Accessory] = new Color32(200, 60, 50, 255);
  Time.captureDeltaTime = .02f;
  PixelBody a = Actor(-60, a1, false); yield return null;
  float[][] stills = { guard, windF, hitF, hitB, upF, downF, kwF, kF, kB, kLow, kHigh, kF };
  for (int s = 0; s < stills.Length; s++) { int q = s; if (s == 11) a.SetWeaponShown(true); yield return Film("still" + s.ToString("00"), 76, 64, -52, FY + 5, 2, i => { Put(a, -60, FY); Pose(a, stills[q], 1, true, q == 11 ? 0f : -999f); }); } a.SetWeaponShown(false);
  PixelBody v = Actor(-28, b1, false);
  yield return Film("punch", 150, 84, -38, FY + 16, 66, i => { float f = i; Put(a, -52, FY); Put(v, -27 + (f < 8 ? 0 : 4f * Mathf.Clamp01((f - 8) / 5f)) + (f < 26 ? 0 : 6f * Mathf.Clamp01((f - 26) / 6f)), FY);
    Pose(a, Key(f, 0, guard, 4, windF, 7, hitF, 11, hitF, 17, windB, 22, windB, 25, hitB, 29, hitB, 38, guard, 99, guard), 1, true, -999f); Pose(v, Key(f, 0, guard, 7, guard, 10, hurt, 20, guard, 25, guard, 28, hurt, 44, guard, 99, guard), -1, true, -999f);
    if (i == 8) { Spit(v, 1, 2); } if (i == 26) { Spit(v, 1, 4); HatOff(v, 1); } });
  yield return Film("kick", 180, 84, -22, FY + 16, 70, i => { float f = i; Put(a, -56, FY); Put(v, -27 + (f < 12 ? 0 : 20f * (1 - Mathf.Pow(1 - Mathf.Clamp01((f - 12) / 12f), 2))) + (f < 40 ? 0 : 20f * (1 - Mathf.Pow(1 - Mathf.Clamp01((f - 40) / 12f), 2))), FY);
    float ax = -56 + 20f * Mathf.Clamp01((f - 20) / 12f); Put(a, ax, FY); Pose(a, Key(f, 0, guard, 7, kwF, 11, kF, 16, kF, 24, guard, 28, guard, 35, kwB, 39, kB, 44, kB, 53, guard, 99, guard), 1, true, -999f);
    Pose(v, Key(f, 0, guard, 11, guard, 14, shoved, 28, guard, 39, guard, 42, shoved, 58, guard, 99, guard), -1, true, -999f); if (i == 12 || i == 40) Spit(v, 1, 2); });
  v.transform.parent.gameObject.SetActive(false);
  yield return Film("wall", 190, 110, -362, FY + 36, 46, i => { float f = i, x, y; float g = f - 18; if (f < 12) x = -334 - 7.2f * f; else if (f < 15) x = -420 - 10f * Mathf.Sin((f - 12) / 3f * Mathf.PI / 2f); else if (f < 18) x = -430 + 10f * (f - 15) / 3f; else x = -420 + 9.4f * g; y = f < 12 ? 34 + 2.2f * f - .09f * f * f : f < 18 ? 47 : 47 + 1.6f * g - .16f * g * g; y = Mathf.Max(0, y); 
    Put(a, x, FY + y); Pose(a, Key(f, 0, air, 5, air, 8, wallB, 12, wallK, 15, wallB, 18, wallK, 24, flyOff, 99, flyOff), f < 22 ? -1 : 1, false, -999f); });
  Time.captureDeltaTime = 0f; System.IO.File.WriteAllText(dir + "done.txt", "ok"); }
me.GetComponent<PlayerController>().StartCoroutine(Run()); return "filming";
