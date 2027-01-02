 yield return new WaitForSeconds(.6f); var menu = Object.FindFirstObjectByType<CellMenuController>(); var T = typeof(CellMenuController);
 T.GetMethod("ShowDoor", F).Invoke(menu, new object[] { true });
 var menuDoor = (Transform)T.GetField("menuDoor", F).GetValue(menu); var lobbyDoor = (GameObject)T.GetField("lobbyDoor", F).GetValue(menu); menuDoor.gameObject.SetActive(false); lobbyDoor.SetActive(true);
 var prisoner = (CellPrisoner)T.GetField("roomPrisoner", F).GetValue(menu); var sitting = (PrisonerPoseData)T.GetField("sittingPose", F).GetValue(menu); var looks = (PlayerLookConfig)typeof(CellPrisoner).GetField("looks", F).GetValue(prisoner);
 prisoner.Show(looks.firstLook, sitting, true); prisoner.SetPlace(new Vector2(-150f, 49.5f));
 var cells = (LobbyCell[])T.GetField("cells", F).GetValue(menu); cells[0].SetLamp(false); SkyManager.Instance.Brightness = 0.12f; bool lit = false;
 yield return Clip("Menu_Cell_Wake", 220, i => { if (i == 30 && !lit) { lit = true; menu.StartCoroutine(cells[0].FlickerOn()); } if (i > 47) SkyManager.Instance.Brightness = Mathf.Lerp(0.12f, 1f, Mathf.Clamp01((i - 47) / 8f)); });
