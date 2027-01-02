  var B = CardID.Blood_Bullets; var L = CardID.Laser_Sight; void Immortal(params float[] xs) { foreach (float x in xs) Man(x).GetHealthController().SetCanDie(false); }
  void Pad(float trigger, float stick, params GamepadButton[] bs) { var g = new GamepadState { rightStick = held.rightStick, rightTrigger = trigger, leftStick = new Vector2(stick, 0) }; foreach (var b in bs) g = g.WithButton(b); held = g; InputSystem.QueueStateEvent(pad, g); }
  float X() => pc.transform.position.x / U; float Y() => pc.transform.position.y / U;
  pc.SetLook(pc.GetLookConfig().firstLook);
  Size(320, 180); var hm = Object.FindAnyObjectByType<HatchManager>(); var hatches = (ArenaHatch[])typeof(HatchManager).GetField("hatches", F).GetValue(hm);
  string hs = ""; for (int k = 0; k < hatches.Length; k++) hs += k + ":" + ((Vector2)hatches[k].GetMouth() / U).ToString("0") + " "; Note("hatches " + hs);
  int pick = 0; float bestD = 99999; for (int k = 0; k < hatches.Length; k++) { Vector2 m = (Vector2)hatches[k].GetMouth() / U; float d = Mathf.Abs(m.y + 150) + Mathf.Abs(m.x) * .3f; if (d < bestD) { bestD = d; pick = k; } }
  Vector2 mouth = (Vector2)hatches[pick].GetMouth() / U; Note("picked " + pick + " at " + mouth);
  yield return Ready(Mathf.Clamp(mouth.x - 70, -440, 440), WeaponID.Fists); AimAt(mouth.x, -200);
  yield return Clip("Arena_Hatch", 175, Mathf.Clamp(mouth.x - 20, -320, 320), Mathf.Clamp(mouth.y - 50, -180, 180), i => { if (i == 5) hm.Open(pick); AimAt(mouth.x, -200); });
  Size(480, 270);
  Size(640, 360); Wipe(); Put(-600, -211); WeaponID[] ws = { WeaponID.AK, WeaponID.Shotgun, WeaponID.Katana, WeaponID.SMG, WeaponID.RPG, WeaponID.Minigun, WeaponID.Fire_Axe, WeaponID.Pistol }; me.enabled = false; me.GetComponentInChildren<PixelBody>().SetVisible(false); PlayerNetworkController.All.Remove(me); me.transform.position = new Vector3(0f, 40f, 0f);
  Random.InitState(5); var bots = new List<PlayerDummyController>(); for (int i = 0; i < 8; i++) { var d = PlayerDummyControllerEditor.Spawn(DummyBehaviour.Fight, LevelManager.GetSpawnPoint(i)); bots.Add(d); d.GetComponent<PlayerWeaponController>().Give(ws[i]); yield return null; }
  yield return Clip("Arena_Brawl", 375, 0, -90, i => { foreach (var d in bots) if (d != null) d.GetComponent<HealthController>().SetRespawning(true); if (i % 5 == 0) for (int k = 0; k < bots.Count; k++) { var w = bots[k].GetComponent<PlayerWeaponController>(); if (w.GetComponent<PlayerController>().GetMoveState().weapon.id == WeaponID.Fists) w.Give(ws[k]); } });
