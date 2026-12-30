using UnityEngine; using System.Collections; using System.Collections.Generic; using System.Linq; using UnityEngine.Rendering.Universal;
if (!Application.dataPath.EndsWith("/Tukyowave/Assets")) return "wrong project";
string dir = "Tools/Output/fight/";
PlayerNetworkController me = PlayerNetworkController.All.First(p => p.IsPlayedHere());
me.enabled = false; me.GetComponentInChildren<PixelBody>().SetVisible(false); me.transform.Find("Name").gameObject.SetActive(false); PlayerNetworkController.All.Remove(me); me.transform.position = new Vector3(0f, 40f, 0f);
Camera main = CameraManager.Instance.GetMainCamera();
GameObject cg = new GameObject("Film"); Camera cam = cg.AddComponent<Camera>(); cg.AddComponent<UniversalAdditionalCameraData>(); cam.orthographic = true; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black; cam.enabled = false; cam.cullingMask = main.cullingMask;
IEnumerator Run() {
  Random.InitState(21); Time.captureDeltaTime = .02f; RenderTexture rt = new RenderTexture(960, 540, 24); Texture2D t = new Texture2D(960, 540, TextureFormat.RGB24, false); cam.targetTexture = rt; cam.orthographicSize = 7.5f; cam.transform.position = new Vector3(0, 0, -10);
  foreach (PlayerDummyController d in Object.FindObjectsByType<PlayerDummyController>(FindObjectsSortMode.None)) if (d.IsPartOfScene()) d.SetBehaviour(DummyBehaviour.Fight);
  List<PlayerDummyController> all = new List<PlayerDummyController>(); for (int i = 0; i < 7; i++) { all.Add(PlayerDummyControllerEditor.Spawn(DummyBehaviour.Fight, LevelManager.GetRandomSpawnPoint())); yield return null; }
  for (int f = 0; f < 2200; f++) { yield return null;
    for (int i = 0; i < all.Count; i++) { PlayerWeaponController w = all[i].GetComponent<PlayerWeaponController>(); if (i % 3 != 2 && !w.IsGun()) w.Equip(WeaponID.Pistol); }
    if (f < 60 || f % 10 != 0) continue; yield return new WaitForEndOfFrame(); cam.Render(); RenderTexture.active = rt; t.ReadPixels(new Rect(0, 0, 960, 540), 0, 0); RenderTexture.active = null; System.IO.File.WriteAllBytes(dir + f.ToString("0000") + ".png", t.EncodeToPNG()); }
  Time.captureDeltaTime = 0f; System.IO.File.WriteAllText(dir + "done.txt", "ok"); }
Unity.Netcode.NetworkManager.Singleton.GetComponent<ConnectionManager>().StartCoroutine(Run()); return "filming";
