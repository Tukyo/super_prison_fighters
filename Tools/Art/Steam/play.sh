S=$(pwd -W)/Tools/Output; A=$(pwd -W)/Tools/Art; mkdir -p $S
U(){ unity command --project-path "$(pwd -W)" "$@" 2>&1; }; E(){ U script eval "$@" | tail -1 | cut -f3- | cut -c1-1500; }
mkdir -p $S/$2; rm -f $S/$2/done.txt; U editor.playmode start >/dev/null
for i in $(seq 40); do sleep .6; E --code 'return "n=" + PlayerNetworkController.All.Count;' | grep -qE 'n=[1-9]' && break; done
E --file $A/Steam/$1; for i in $(seq $3); do [ -e $S/$2/done.txt ] && break; sleep 1; done; ls $S/$2 | wc -l
U console get --level error --tail 3 | tail -1 | cut -c1-1500
U editor.playmode stop >/dev/null
