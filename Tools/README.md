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

## The trailer
Everything for it is in `Tools/Art/Trailer`, and what it makes lands in `Tools/Output/Trailer`. Needs `ffmpeg` as well.

- `Clips/` holds every shot as its own video: 1920x1080, 50 frames a second, with the game's own sound and no music or text. They go straight into any editor.
- `Captions/` holds the plates, each as a 1920x1080 picture with nothing around it.
- `Trailer_00.mp4` is the cut, and `Trailer_00.wav` its sound on its own.

To change the cut, edit `Art/Trailer/timeline.json` and build again. It never overwrites: the next one is `Trailer_01.mp4`.

    python Tools/run.py Art/Trailer/trailer.py
    python Tools/run.py Art/Trailer/trailer.py plan

The second line only lists the shots and when each starts. In `timeline.json`, every shot names its `clip`, the second it starts `from`, and how many `beats` it lasts. The theme runs at 90 beats a minute, so lengths in beats keep every cut on the music; `seconds` works too. `show` cuts a part out of the picture and fills the screen with it (left, top, width, height), `still` holds the first frame, `caption` lays a plate over it, and `gain_db` turns the clip's sound up or down.

The texts of the plates are at the top of `Art/Trailer/captions.py`:

    python Tools/run.py Art/Trailer/captions.py

To film a shot again, with the editor open and nothing playing:

    bash Tools/Art/Trailer/film.sh gore
    bash Tools/Art/Trailer/film.sh menu room look

The lists are in `Art/Trailer/shots`, and the top of `film.sh` says what the words mean. A clip that's already there is kept, and the new one gets a number. Menu lists change the editor's save files, so `film.sh` sets them aside first and puts them back.

## Into the game
The `export_*.py` scripts write a drawing out as text. The other `.cs` files import it in the editor, and some build whole scenes. They were made to run once: running one again replaces what was changed by hand since.
