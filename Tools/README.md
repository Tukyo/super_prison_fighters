# Tools

The scripts that draw the art of Super Prison Fighters: prisoners, arena, title, font, cells, weapons, melee mockups and the Steam images.

Run everything from the project folder. The results land in `Tools/Output`, which isn't in git.

## The promo hub
Double-click `Tools/Promo_Hub.bat`. It finds everything in `Tools/Output` and `Steamworks`, sorts it by system and opens one page with all of it. The rules are at the top of `Hub/hub.py`, and the texts of the synergies are in `Hub/synergies.json`.

## Drawing
Needs Python with `numpy`, `scipy` and `pillow`.

    python Tools/run.py Art/Steam/steam.py main

`steam.py` without a name makes every image; the names are at the bottom of the file. The other scripts run the same way.

## Filming the game
Needs the Unity editor open, with nothing playing, the `unity` command line tool and Git Bash.

    bash Tools/Art/Steam/play.sh duel2.cs duel2 40
    bash Tools/Art/Steam/play.sh fight.cs fight 160
    bash Tools/Art/Steam/menu2.sh

These film the duels for the Steam art, a full fight for screenshots, and the menu.

## Into the game
The `export_*.py` scripts write a drawing out as text. The other `.cs` files import it in the editor, and some build whole scenes. They were made to run once: running one again replaces what was changed by hand since.
