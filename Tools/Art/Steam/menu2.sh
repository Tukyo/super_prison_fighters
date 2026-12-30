. Tools/Art/Steam/lib.sh
mkdir -p $S/menu
P() { echo "using UnityEngine; using System.Linq; MenuOption o = Object.FindObjectsByType<MenuOption>(FindObjectsSortMode.None).FirstOrDefault(m => m.name == \"$1\" && m.isActiveAndEnabled); if (o == null) return \"none of $1: \" + string.Join(\",\", Object.FindObjectsByType<MenuOption>(FindObjectsSortMode.None).Select(m => m.name)); try { o.Press(); } catch (System.Exception e) { return e.ToString(); } return \"pressed\";" > $S/x.cs; U script eval --file $S/x.cs 2>&1 | cut -c1-1200 | tail -4; }
X 'if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty) return "DIRTY"; UnityEditor.SceneManagement.EditorSceneManager.OpenScene(UnityEditor.AssetDatabase.FindAssets("Scene_Menu t:Scene").Select(UnityEditor.AssetDatabase.GUIDToAssetPath).First()); return "opened";'
U editor.playmode start >/dev/null; sleep 1.5; ToTitle; sleep .5
X 'GameManager.Instance.SetApplicationState(ApplicationState.Menu); return "menu";'; sleep 4.2; P Play; sleep 6; P Customize; sleep 2.5; C menu/custom
P Hair; P Head; P Nowhere; sleep 2; C menu/custom_head
U editor.playmode stop >/dev/null; sleep 1
X 'UnityEditor.SceneManagement.EditorSceneManager.OpenScene(UnityEditor.AssetDatabase.FindAssets("Scene_Main t:Scene").Select(UnityEditor.AssetDatabase.GUIDToAssetPath).First()); return "back in main";'
