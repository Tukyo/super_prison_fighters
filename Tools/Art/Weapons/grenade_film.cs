using UnityEngine; using System.Collections; using System.Collections.Generic; using System.Linq; using System.Reflection; using UnityEngine.Rendering.Universal;
if (!Application.dataPath.EndsWith("/Tukyowave/Assets")) return "wrong project";
const float U = 1f / 36f; string dir = "Tools/Output/nade/"; System.IO.Directory.CreateDirectory(dir); Vector2[] hands = new Vector2[2]; float[] turns = new float[2]; System.Text.StringBuilder log = new();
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
    Vector2 el = st + T(a[1] - a[0], ut), w = el + T(a[2] - a[1], lt); int which = s1 == BodySegment.Upper_Arm_Front ? 0 : 1; Vector2 on = w + (w - el).normalized * 2.5f; hands[which] = (Vector2)b.transform.parent.position / U + new Vector2(on.x * facing, on.y); turns[which] = Down(w - el); b.SetSegment(s1, ut, a[0], st); b.SetSegment(s2, lt, a[1], el); b.SetSegment(s3, lt + (gun > -900f ? 0 : ht), a[2], w); };
  arm(FA, p[5], p[6], p[9], p[14], BodySegment.Upper_Arm_Front, BodySegment.Forearm_Front, BodySegment.Hand_Front); arm(BA, p[7], p[8], p[10], p[15], BodySegment.Upper_Arm_Back, BodySegment.Forearm_Back, BodySegment.Hand_Back);
  b.SetSegment(BodySegment.Weapon, gun > -900f ? gun : 0, sh, sh + chest); b.SetHeadInFront(false); b.SetFacing(facing); b.ApplyPose(); }
float[] guard = { 6, 32, 38, -16, 16, 22, 112, 48, 92, 0, 0, .5f, .5f, 0, 0, 0 };
float[] Swap(float[] a, params float[] kv) { float[] r = (float[])a.Clone(); for (int i = 0; i < kv.Length; i += 2) r[(int)kv[i]] = kv[i + 1]; return r; }
PixelBody Actor(float x, PrisonerLook look, bool gun) { PlayerDummyController d = PlayerDummyControllerEditor.Spawn(DummyBehaviour.Stand, new Vector2(x * U, (-234f + 22.5f) * U)); d.GetComponent<PlayerNetworkController>().enabled = false; d.GetComponent<PlayerController>().SetLook(look); PixelBody b = d.GetComponentInChildren<PixelBody>(); b.transform.localPosition = Vector3.zero; b.SetWeaponShown(gun); return b; }
void Put(PixelBody b, float x, float y) { b.transform.parent.position = new Vector3(x * U, y * U, 0); }
const float FY = -211.5f;
GameObject cg = new GameObject("Film"); Camera cam = cg.AddComponent<Camera>(); cg.AddComponent<UniversalAdditionalCameraData>(); cam.orthographic = true; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black; cam.enabled = false;
IEnumerator Film(string name, int W, int H, float cx, float cy, int frames, System.Action<int> step) {
  RenderTexture rt = new RenderTexture(W, H, 24); cam.targetTexture = rt; cam.orthographicSize = H / 72f; cam.transform.position = new Vector3(cx * U, cy * U, -10); Texture2D t = new Texture2D(W, H, TextureFormat.RGB24, false);
  for (int i = 0; i < frames; i++) { yield return null; step(i); yield return new WaitForEndOfFrame(); cam.Render(); RenderTexture.active = rt; t.ReadPixels(new Rect(0, 0, W, H), 0, 0); RenderTexture.active = null; System.IO.File.WriteAllBytes(dir + name + "_" + i.ToString("000") + ".png", t.EncodeToPNG()); } }
float[] Key(float f, params object[] k) { for (int i = 0; i + 3 < k.Length; i += 2) { float a = System.Convert.ToSingle(k[i]), b = System.Convert.ToSingle(k[i + 2]); if (f <= b) return Mix((float[])k[i + 1], (float[])k[i + 3], Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, f))); } return (float[])k[k.Length - 1]; }

float[] carry = Swap(guard, 0, 3f, 1, 18f, 2, 24f, 3, -14f, 4, 14f, 5, 20f, 6, 62f, 7, 4f, 8, 26f);
float[] grip = Swap(carry, 0, 8f, 5, 12f, 6, 104f, 7, 34f, 8, 92f, 10, 2f), pull = Swap(grip, 0, -4f, 5, -12f, 6, 122f, 7, 92f, 8, 14f, 9, -2f, 10, 4f);
float[] cock = Swap(carry, 0, -13f, 1, 34f, 2, 30f, 3, -22f, 4, 34f, 5, 214f, 6, 38f, 7, 98f, 8, 6f, 9, -2f, 10, 2f), cockB = Swap(cock, 0, -16f, 5, 219f, 6, 44f, 4, 40f);
float[] whip = Swap(carry, 0, 6f, 1, 46f, 2, 34f, 3, -30f, 4, 16f, 5, 150f, 6, 40f, 7, 50f, 8, 50f, 9, 2f), let = Swap(carry, 0, 20f, 1, 50f, 2, 50f, 3, -40f, 4, 12f, 5, 104f, 6, 2f, 7, -30f, 8, 50f, 9, 4f);
float[] after = Swap(let, 0, 32f, 1, 58f, 2, 72f, 3, -44f, 4, 22f, 5, 34f, 6, 12f, 7, -52f, 8, 44f, 9, 4f);
IEnumerator Run() {
  PrisonerLook a1 = looks.firstLook, b1 = PrisonerLook.CreateRandom(looks); b1.parts[(int)LookSlot.Face_Accessory] = 0; b1.colors[(int)LookColor.Jumpsuit] = new Color32(70, 110, 170, 255); Time.captureDeltaTime = .02f; PlayerDummyControllerEditor.ClearDummies();
  for (int film = 0; film < 2; film++) { int q = film; PlayerDummyControllerEditor.ClearDummies(); PlayerDummyControllerEditor.ClearBodies(); PixelBody a = Actor(-90, a1, false), v = Actor(112, b1, false); foreach (PixelBody z in new[] { a, v }) z.GetComponentInParent<HealthController>().SetCanDie(true); yield return null; yield return null;
    const int pin = 9, fuse = 125; int go = q == 0 ? 105 : 999; Vector2 p = default, vel = default; bool isFree = false, isGone = false; log.AppendLine("FILM " + q);
    yield return Film(q == 0 ? "throw" : "hold", 300, 124, 12, FY + 38, q == 0 ? 200 : 190, i => { float f = i; if (!isGone || q == 0) { Put(a, -90, FY); float shake = f > 60 && f < go && !isGone ? Mathf.Sin(f * 1.9f) * Mathf.InverseLerp(50, 130, f) * 2.2f : 0; float[] held = Swap(Mix(cock, cockB, .5f + .5f * Mathf.Sin(f * .09f)), 5, 214f + shake);
        Pose(a, f < 29 ? Key(f, 0, carry, 6, grip, 9, grip, 13, pull, 16, pull, 29, held) : f < go ? held : Key(f, go, held, go + 4, whip, go + 7, let, go + 13, after, go + 18, after, go + 34, carry, 999, carry), 1, true, -999f); }
      if (!isGone) { Put(v, 112, FY); Vector2 h = hands[0], h1 = hands[1]; float t0 = turns[0]; Pose(v, guard, -1, true, -999f); hands[0] = h; hands[1] = h1; turns[0] = t0; }
      if (!isFree) p = hands[0]; if (i == go + 6) { isFree = true; vel = new Vector2(11.5f, 8.5f); }
      if (isFree && !isGone) { vel.y -= 45f * .02f; p += vel * .02f * 36f; if (p.y < -231) { p.y = -231; vel.y = -vel.y * .38f; vel.x *= .6f; if (Mathf.Abs(vel.y) < 1.2f) vel.y = 0; } }
      log.AppendLine(string.Join(",", new[] { i, p.x, p.y, turns[0], isGone ? 1 : 0, i >= pin ? 1 : 0, hands[1].x, hands[1].y, isFree ? 1 : 0 }));
      if (i == pin + fuse) { isGone = true; ExplosionManager.Instance.Explode(ExplosionID.Grenade, p * U, a.GetComponentInParent<PlayerNetworkController>()); } }); }
  Time.captureDeltaTime = 0f; System.IO.File.WriteAllText(dir + "log.txt", log.ToString()); System.IO.File.WriteAllText(dir + "done.txt", "ok"); }
IEnumerator Safe() { Stack<IEnumerator> stack = new(); stack.Push(Run()); while (stack.Count > 0) { object c = null; bool more; try { more = stack.Peek().MoveNext(); if (more) c = stack.Peek().Current; } catch (System.Exception e) { Time.captureDeltaTime = 0f; System.IO.File.WriteAllText(dir + "done.txt", "STOPPED " + e); yield break; } if (!more) { stack.Pop(); continue; } if (c is IEnumerator inner) { stack.Push(inner); continue; } yield return c; } }
Object.FindAnyObjectByType<HatchManager>().StopTimer(); ExplosionManager.Instance.StartCoroutine(Safe()); return "filming";