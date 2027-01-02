"""The promo hub: one page with every GIF, video and picture of the game, sorted by system.
python Tools/Hub/hub.py          finds everything, writes the page and opens it
python Tools/Hub/hub.py quiet    the same without opening it
New files only have to be in Tools/Output or Steamworks. RULES decides where they go."""
import json, os, re, sys, urllib.parse, webbrowser
from pathlib import Path
from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
OUTPUT = ROOT / 'Tools' / 'Output'
HUB = OUTPUT / 'Hub'
THUMBS = HUB / 'Thumbs'
MEDIA = {'.gif', '.png', '.jpg', '.jpeg', '.mp4', '.webm'}

SYSTEMS = [
    ('Synergies', 'Cards that turn into something new together'),
    ('Steam', 'Store page, library, social and screenshots'),
    ('Cards', 'The upgrade cards, handmade by inmates'),
    ('Guns', 'Everything that shoots, and its shells'),
    ('Explosions', 'Grenades, rockets and fire'),
    ('Melee', 'Blades, bats and fists'),
    ('Arena', 'The cell block, its hatches, gate and rays'),
    ('Prisoners', 'How they look, inside and out'),
    ('Cell & Menu', 'The cell, the lobby and the font'),
    ('Sign & Belt', 'What you carry, on screen and on the hip'),
    ('Fights', 'Duels and fights filmed in the game'),
    ('Everything else', 'Not sorted yet'),
]

# The first one that fits wins
RULES = [
    (r'^Steamworks/', 'Steam'), (r'Output/out/', 'Steam'),
    (r'Output/Synergies/', 'Synergies'), (r'Output/Cards/', 'Cards'),
    (r'Output/(duel|fight)', 'Fights'),
    (r'/(blast|grenade|rpg)', 'Explosions'),
    (r'/(melee)', 'Melee'), (r'/(minigun|sniper|shells|weapon|gun|export_check)', 'Guns'),
    (r'/(arena|beams|burns|gate|hatch|in_game|last)', 'Arena'),
    (r'/(anatomy|arrival)', 'Prisoners'),
    (r'/(cell|bare|font|before|menu/)', 'Cell & Menu'),
    (r'/(inventory|pickup|status)', 'Sign & Belt'),
]
DRAWINGS = {'blood_rocket.gif', 'blood_rocket.png', 'blood_rocket_slow.gif'}  # Partly painted, so never show them as gameplay
MANY = 40  # A folder with more pictures than this is the frames of a film


def find_system(path):
    for pattern, system in RULES:
        if re.search(pattern, path): return system
    return 'Everything else'


def make_thumb(file):
    """A small still picture, so the page stays fast. Only made again when the file changed"""
    name = re.sub(r'[^\w]+', '_', file.relative_to(ROOT).as_posix()) + '.jpg'
    thumb = THUMBS / name
    if thumb.exists() and thumb.stat().st_mtime >= file.stat().st_mtime: return name
    if file.suffix in ('.mp4', '.webm'):
        os.system(f'ffmpeg -y -loglevel error -sseof -1.6 -i "{file}" -frames:v 1 -vf scale=640:-2 "{thumb}"')
        return name if thumb.exists() else ''
    picture = Image.open(file)
    picture.seek(getattr(picture, 'n_frames', 1) // 2)
    picture = picture.convert('RGBA')
    background = Image.new('RGBA', picture.size, (22, 22, 28, 255))
    background.alpha_composite(picture)
    background = background.convert('RGB')
    small = background.width < 320
    if small: background = background.resize((background.width * 2, background.height * 2), 0)
    background.thumbnail((640, 420))
    background.save(thumb, quality=86)
    return name


def link(file): return '../../../' + urllib.parse.quote(file.relative_to(ROOT).as_posix())


def add(items, source, **more):
    file = source
    path = file.relative_to(ROOT).as_posix()
    item = dict(id=path, name=file.stem.replace('_', ' '), system=find_system(path), file=link(file), path=str(file), kind=file.suffix[1:].lower(), thumb='Thumbs/' + make_thumb(file), section='', text='', cards='', badge='Art')
    item.update(more)
    items.append(item)


def collect():
    items, used = [], set()
    video, gifs = OUTPUT / 'Synergies' / 'Video', OUTPUT / 'Synergies' / 'All'
    for entry in json.loads((Path(__file__).parent / 'synergies.json').read_text()):
        film = video / (entry['name'] + '.mp4')
        gif = next(iter(gifs.glob(f"{entry['number']}_{entry['name']}.gif")), None)
        if not film.exists(): continue
        used |= {film, gif}
        add(items, film, name=f"{entry['number']}. {entry['name'].replace('_', ' ')}", text=entry['text'], cards=entry['cards'], badge='Real game', section='Synergies', gif=link(gif) if gif else '', gifPath=str(gif) if gif else '')

    for base in (OUTPUT, ROOT / 'Steamworks'):
        for folder, folders, names in os.walk(base):
            folders[:] = sorted(f for f in folders if Path(folder, f) != HUB)
            files = [Path(folder, n) for n in sorted(names) if Path(n).suffix.lower() in MEDIA]
            if len(files) > MANY and not {f.suffix for f in files} & {'.gif', '.mp4'} and 'Cards' not in folder or folder.endswith('_Frames'):
                if files: add(items, files[len(files) // 2], name=f'{Path(folder).name} ({len(files)} frames)', file=link(Path(folder)) + '/', path=folder, kind='folder', badge='Real game', section='Frames in full quality', text='Opens the folder')
                continue
            for file in files:
                if file in used: continue
                section = 'Older drafts' if 'Synergies' in folder else 'The style we use' if 'Cards' in folder and ('Review' in folder or 'handmade' in file.name) else 'Turned down, and tests' if 'Cards' in folder else Path(folder).name.replace('_', ' ') if base != OUTPUT or Path(folder) != OUTPUT else ''
                add(items, file, section=section, badge='Partly drawn' if file.name in DRAWINGS else 'Real game' if 'Synergies' in folder else 'Art')
    return items


def main():
    THUMBS.mkdir(parents=True, exist_ok=True)
    items = collect()
    logo = ROOT / 'Steamworks' / 'Library_Assets' / 'Library_Logo.png'
    hero = ROOT / 'Steamworks' / 'Library_Assets' / 'Library_Hero.png'
    data = dict(items=items, systems=[dict(name=n, text=t) for n, t in SYSTEMS], logo=link(logo), hero=link(hero))
    page = (Path(__file__).parent / 'hub.html').read_text(encoding='utf-8')
    (HUB / 'index.html').write_text(page.replace('/*DATA*/null', json.dumps(data).replace('</', '<\\/')), encoding='utf-8')
    print(len(items), 'things,', HUB / 'index.html')
    for name, _ in SYSTEMS: print(f'  {name}:', sum(i['system'] == name for i in items))
    if 'quiet' not in sys.argv: webbrowser.open((HUB / 'index.html').as_uri())


main()
