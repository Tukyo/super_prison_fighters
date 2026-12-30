S=$(pwd -W)/Tools/Output; A=$(pwd -W)/Tools/Art; mkdir -p $S
U(){ unity command --project-path "$(pwd -W)" "$@" 2>&1; }; E(){ U script eval "$@" | tail -1 | cut -f3- | cut -c1-1200; }
mkdir -p $S/film; rm -f $S/film/*; U editor.playmode start >/dev/null
for i in $(seq 25); do sleep .6; E --code 'return "n=" + PlayerNetworkController.All.Count;' | grep -q 'n=1' && break; done
E --file $A/Melee/film.cs; for i in $(seq 40); do [ -e $S/film/done.txt ] && break; sleep .5; done; ls $S/film | wc -l
[ -e $S/film/done.txt ] || U console get --level error --tail 2 | tail -1 | cut -c1-900
U editor.playmode stop >/dev/null
