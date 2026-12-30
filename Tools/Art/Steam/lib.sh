S=$(pwd -W)/Tools/Output; A=$(pwd -W)/Tools/Art; mkdir -p $S
U() { unity command --project-path "$(pwd -W)" "$@"; }
E() { U script eval --file "$S/$1.cs" 2>&1 | tail -1 | cut -f3 | cut -c1-900; }
X() { echo "using UnityEngine; using System.Linq; using System.Reflection; $1" > $S/x.cs; E x; }
C() { U capture game_view --source screen --width 1920 --height 1080 --max-resolution 1920 --output-path "$S/$1.png" >/dev/null; }
Press() { X "MenuOption o = Object.FindObjectsByType<MenuOption>(FindObjectsSortMode.None).First(m => m.name == \"$1\" && m.isActiveAndEnabled); o.Press(); return \"pressed \" + o.name;"; }
Compile() { U script recompile >/dev/null 2>&1; for i in $(seq 40); do sleep 0.4; R=$(timeout 8 unity command --project-path "$(pwd -W)" script recompile_status 2>&1); echo "$R" | grep -q '"completed"\|"failed":true\|"status":"failed"' && break; done; echo "$R" | tail -1 | grep -oE '"status":"[a-z]*"|"errors":\[.{0,900}' ; echo "$R" | grep -q '"failed":false' || { echo STOP; exit 1; }; for i in $(seq 14); do U editor status | grep -q '"status":"ready","compiling":false' && break; sleep 0.4; done; }
Warn() { U console get --tail ${1:-12} | tail -1 | grep -oE '"level":"(error|warn[a-z]*)"[^}]*"message":"[^"]{0,300}'; }
ToTitle() { X 'typeof(SplashScreenController).GetMethod("Finish", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(Object.FindAnyObjectByType<SplashScreenController>(), null); Object.FindAnyObjectByType<TitleStamp>().Skip(); return "title";'; }
Errs() { U console get --tail 40 2>/dev/null | tail -1 | grep -oE '"level":"(error|warn[a-z]*)"[^}]*"message":"[^"]{0,260}[^}]*"stackTrace":"[^"]{0,420}' | tail -${1:-4}; }
