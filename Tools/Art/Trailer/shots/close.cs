  var B = CardID.Blood_Bullets; var L = CardID.Laser_Sight; void Immortal(params float[] xs) { foreach (float x in xs) Man(x).GetHealthController().SetCanDie(false); }
  void Pad(float trigger, float stick, params GamepadButton[] bs) { var g = new GamepadState { rightStick = held.rightStick, rightTrigger = trigger, leftStick = new Vector2(stick, 0) }; foreach (var b in bs) g = g.WithButton(b); held = g; InputSystem.QueueStateEvent(pad, g); }
  float X() => pc.transform.position.x / U; float Y() => pc.transform.position.y / U;
  pc.SetLook(pc.GetLookConfig().firstLook);
  Size(240, 135); var hm = Object.FindAnyObjectByType<HatchManager>(); var hatches = (ArenaHatch[])typeof(HatchManager).GetField("hatches", F).GetValue(hm);
  yield return Ready(-300, WeaponID.Fists); yield return Clip("Arena_Hatch_Close", 150, -360, -80, i => { if (i == 5) hm.Open(4); });
  Size(480, 270);
  yield return Ready(-215, WeaponID.Fists); foreach (float x in new[] { -120f, -70f, -20f, 30f, 80f, 130f }) Man(x); yield return new WaitForSeconds(.4f);
  yield return Clip("Arena_Rays", 150, 10, -135, i => { AimAt(0, -200); float[] at = { -120f, 30f, -70f, 130f, -20f, 80f }; for (int k = 0; k < at.Length; k++) if (i == 8 + k * 9) MeltRayManager.Instance.CallDown(new Vector2(at[k], -211) * U, me); });
  Size(320, 180);
  { var w = WeaponID.Katana; float at = 40f; yield return Ready(-330, w); var sd = UnityEditor.AssetDatabase.LoadAssetAtPath<MeleeData>("Assets/Scripts/ScriptableObjects/Combat/MeleeData_" + w + ".asset").sprintAttack; float go = sd.lunge.Max * 36f * (sd.strikeStart + .03f) + sd.reach * .7f; AimAt(0, -200); Man(at); Man(at + 16); yield return new WaitForSeconds(.3f); float holdAt = at - go - 360f * (sd.chargeTime + .06f); bool gone = false; yield return Clip("Weapon_Katana_Sprint_Close", 75, 0, -180, i => { AimAt(X() + 200, Y()); if (X() > at - go) gone = true; Pad(!gone && X() > holdAt ? 1 : 0, gone ? 0 : 1, gone ? new GamepadButton[0] : new[] { GamepadButton.LeftStick }); }, i => new Vector2(Mathf.Clamp(X() + 40, -320, 320), -180)); }
