# Films one list of shots for the trailer and turns every clip in it into a video. Run from the project folder, with the
# editor open and nothing playing:
#
#   bash Tools/Art/Trailer/film.sh gore               an arena list from Tools/Art/Trailer/shots
#   bash Tools/Art/Trailer/film.sh menu title         a menu list, from the moment the game starts
#   bash Tools/Art/Trailer/film.sh menu room look     a menu list that starts inside your cell
#
# The clips land in Tools/Output/Trailer/Clips. One that's already there is kept, and the new one gets a number.
# Menu lists buy things and change your look, so the editor's save files are set aside first and put back after.
. Tools/Art/Steam/lib.sh
W=$S/Trailer/Frames; mkdir -p $W
kind=arena; [ "$1" = menu ] && { kind=menu; shift; }
room=; [ "$1" = room ] && { room=1; shift; }
name=$1; scene=Scene_Main; [ $kind = menu ] && scene=Scene_Menu

python - "$A/Trailer" "$W" $kind $name <<'P'
import sys
folder, work, kind, name = sys.argv[1:]
film = open(folder + "/film_" + kind + ".cs").read().replace("OUT.txt", name + ".txt").replace("//BODY", open(folder + "/shots/" + name + ".cs").read())
open(work + "/run.cs", "w").write(film)
P

Saves() { X "string mine = Application.persistentDataPath + \"/\", kept = \"Tools/Output/Trailer/Frames/Saves/\"; foreach (string folder in new[] { \"Saves_Editor\", \"Saves_Editor_Extra\" }) { string from = ($1 ? mine : kept) + folder, to = ($1 ? kept : mine) + folder; if (!System.IO.Directory.Exists(from)) continue; System.IO.Directory.CreateDirectory(to); foreach (string file in System.IO.Directory.GetFiles(from)) System.IO.File.Copy(file, to + \"/\" + System.IO.Path.GetFileName(file), true); } return \"saves \" + ($1 ? \"set aside\" : \"put back\");"; }

rm -f $W/$name.txt
X "if (Application.isPlaying) return \"PLAYING\"; if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty) return \"DIRTY\"; UnityEditor.SceneManagement.EditorSceneManager.OpenScene(UnityEditor.AssetDatabase.FindAssets(\"$scene t:Scene\").Select(UnityEditor.AssetDatabase.GUIDToAssetPath).First()); return \"opened\";" | grep -q opened || { echo "The editor is playing, or the open scene has unsaved changes"; exit 1; }
[ $kind = menu ] && Saves true

U editor.playmode start >/dev/null
ready='PlayerNetworkController.All.Count > 0'; [ $kind = menu ] && ready='ProfileManager.Instance != null && CameraManager.Instance != null'
for i in $(seq 60); do sleep .5; X "return ($ready) ? \"ready\" : \"not yet\";" | grep -q ready && break; done; sleep .5

# Past the splash and the title, and with enough cigarettes for everything
[ -n "$room" ] && { X 'var F = BindingFlags.NonPublic | BindingFlags.Instance; var menu = Object.FindFirstObjectByType<CellMenuController>(); foreach (string part in new[] { "titleScreen", "titleRoom" }) ((GameObject)typeof(CellMenuController).GetField(part, F).GetValue(menu)).SetActive(false); var splash = Object.FindFirstObjectByType<SplashScreenController>(); if (splash) splash.gameObject.SetActive(false); SkyManager.Instance.Brightness = 1f; GameManager.Instance.SetApplicationState(ApplicationState.Title); GameManager.Instance.SetApplicationState(ApplicationState.Menu); return "in the cell";'; sleep .6; X 'CigaretteManager.Instance.Add(240 - CigaretteManager.Instance.GetOwned()); return "240 cigarettes";'; }

U script eval --file "$W/run.cs" 2>&1 | tail -1 | cut -f3 | cut -c1-400
for i in $(seq 900); do grep -qE "DONE|STOPPED" $W/$name.txt 2>/dev/null && break; sleep .5; done
cut -c1-400 $W/$name.txt
U editor.playmode stop >/dev/null; sleep 2
[ $kind = menu ] && Saves false

for clip in $(grep -oE "^[A-Za-z_0-9]+: [0-9]+ frames" $W/$name.txt | cut -d: -f1); do bash Tools/Art/Trailer/encode.sh $clip; done
