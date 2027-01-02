"""Cuts the trailer together from the clips in Tools/Output/Trailer/Clips:

    python Tools/run.py Art/Trailer/trailer.py          builds Trailer_NN.mp4 in Tools/Output/Trailer, with the next free number
    python Tools/run.py Art/Trailer/trailer.py plan     only lists the shots and when each one starts

The cut is timeline.json beside this file: which clip, from which second of it, for how many beats, and which caption lies
over it. Change it there and build again. Nothing is ever overwritten.

Every clip is 1920x1080 at 50 frames a second with the game's own sound, so they also go straight into any editor.
Needs Python with numpy and pillow, and ffmpeg."""
import json, os, subprocess, sys
import numpy as np
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
PROJECT = os.path.abspath(os.path.join(HERE, '..', '..', '..'))
CLIPS = 'Trailer/Clips/'
CAPTIONS = 'Trailer/Captions/'
OUT = 'Trailer/'
WIDTH, HEIGHT, RATE = 1920, 1080, 48000

# A caption is stamped on: it starts bigger and brighter and settles within a few frames
STAMP_SIZES = (1.5, 1.22, 1.07, 1.0)
STAMP_FLASH = (1.7, 1.45, 1.25, 1.12, 1.05)


def decibels(value): return 10 ** (value / 20)


def read_sound(path, start=0.0, seconds=None):
    """Any sound file or clip, as stereo samples."""
    command = ['ffmpeg', '-v', 'error', '-ss', str(start)]
    if seconds is not None: command += ['-t', str(seconds)]
    command += ['-i', path, '-vn', '-ac', '2', '-ar', str(RATE), '-f', 'f32le', '-']
    raw = subprocess.run(command, capture_output=True, check=True).stdout
    return np.frombuffer(raw, dtype=np.float32).reshape(-1, 2).copy()


def fade(samples, seconds_in, seconds_out):
    count_in = min(len(samples), int(seconds_in * RATE))
    count_out = min(len(samples), int(seconds_out * RATE))
    if count_in > 0: samples[:count_in] *= np.linspace(0, 1, count_in)[:, None]
    if count_out > 0: samples[-count_out:] *= np.linspace(1, 0, count_out)[:, None]
    return samples


def add(mix, samples, at_seconds, gain_db):
    start = int(at_seconds * RATE)
    end = min(len(mix), start + len(samples))
    if end > start: mix[start:end] += samples[:end - start] * decibels(gain_db)


def limit(mix, ceiling=0.84):
    """Turns down only the moments that would clip, and lets go again slowly."""
    peak = np.abs(mix).max(axis=1)
    wanted = np.minimum(1.0, ceiling / np.maximum(peak, 1e-9))
    window = int(0.004 * RATE)
    early = np.minimum.reduce([np.roll(wanted, -shift) for shift in range(0, window, 8)])  # Already down when the peak arrives
    gain = np.empty_like(early)
    release = 1 - np.exp(-1 / (0.08 * RATE))
    current = 1.0
    for i in range(len(early)):
        current = early[i] if early[i] < current else current + (early[i] - current) * release
        gain[i] = current
    return np.clip(mix * gain[:, None], -ceiling, ceiling)  # The few samples that still got through


def load_timeline():
    timeline = json.load(open(os.path.join(HERE, 'timeline.json'), encoding='utf-8'))
    beat = 60 / timeline['bpm']
    fps = timeline['fps']
    exact = 0.0  # Cuts land on the nearest frame to the beat, so they never drift away from the music
    for shot in timeline['shots']:
        length = shot['beats'] * beat if 'beats' in shot else shot['seconds']
        first = round(exact * fps)
        exact += length
        shot['frames'] = round(exact * fps) - first
        shot['at'] = first / fps
        shot['seconds'] = shot['frames'] / fps
    timeline['seconds'] = round(exact * fps) / fps
    return timeline


def show_plan(timeline):
    for number, shot in enumerate(timeline['shots']):
        caption = '  "' + shot['caption'] + '"' if 'caption' in shot else ''
        print('%2d  %6.2f s  %5.2f s  %-26s from %5.2f%s' % (number, shot['at'], shot['seconds'], shot['clip'], shot.get('from', 0), caption))
    print('    %6.2f s in all' % timeline['seconds'])


class Caption:
    """One plate, cut out of its 1920x1080 picture, with every size it has while it's stamped on."""
    def __init__(self, name):
        picture = Image.open(CAPTIONS + 'Caption_' + name + '.png').convert('RGBA')
        box = picture.getbbox()
        plate = picture.crop(box)
        middle = ((box[0] + box[2]) // 2, (box[1] + box[3]) // 2)
        self.steps = []
        for size in STAMP_SIZES:
            scaled = plate.resize((round(plate.width * size), round(plate.height * size)), Image.NEAREST)
            pixels = np.asarray(scaled).astype(np.float32)
            self.steps.append((middle[0] - scaled.width // 2, middle[1] - scaled.height // 2, pixels[..., :3], pixels[..., 3:] / 255))

    def put_on(self, frame, age):
        left, top, color, cover = self.steps[min(age, len(self.steps) - 1)]
        flash = STAMP_FLASH[age] if age < len(STAMP_FLASH) else 1.0
        x0, y0 = max(0, left), max(0, top)
        x1, y1 = min(WIDTH, left + color.shape[1]), min(HEIGHT, top + color.shape[0])
        part = (slice(y0 - top, y1 - top), slice(x0 - left, x1 - left))
        under = frame[y0:y1, x0:x1].astype(np.float32)
        over = np.minimum(255, color[part] * flash)
        frame[y0:y1, x0:x1] = (under * (1 - cover[part]) + over * cover[part]).astype(np.uint8)


def read_frames(shot):
    """The shot's frames, one after the other. "show" cuts a part out of the picture and fills the screen with it."""
    command = ['ffmpeg', '-v', 'error', '-ss', str(shot.get('from', 0)), '-i', CLIPS + shot['clip'] + '.mp4', '-frames:v', str(shot['frames'])]
    if 'show' in shot:
        x, y, width, height = shot['show']
        command += ['-vf', 'crop=%d:%d:%d:%d,scale=%d:%d:flags=neighbor' % (width, height, x, y, WIDTH, HEIGHT)]
    command += ['-f', 'rawvideo', '-pix_fmt', 'rgb24', '-']
    reader = subprocess.Popen(command, stdout=subprocess.PIPE)
    size = WIDTH * HEIGHT * 3
    last = None
    for index in range(shot['frames']):
        raw = reader.stdout.read(size) if index == 0 or not shot.get('still') else b''  # "still" holds the first frame
        if len(raw) == size: last = np.frombuffer(raw, dtype=np.uint8).reshape(HEIGHT, WIDTH, 3).copy()
        if last is None: raise SystemExit('Nothing to show from ' + shot['clip'] + ' at ' + str(shot.get('from', 0)))
        yield last.copy()  # A clip that's too short holds its last frame
    reader.stdout.close()
    reader.wait()


def build_picture(timeline, path):
    fps = timeline['fps']
    writer = subprocess.Popen(['ffmpeg', '-v', 'error', '-y', '-f', 'rawvideo', '-pix_fmt', 'rgb24', '-s', '%dx%d' % (WIDTH, HEIGHT), '-r', str(fps), '-i', '-',
                               '-c:v', 'libx264', '-crf', '15', '-preset', 'slow', '-pix_fmt', 'yuv420p', path], stdin=subprocess.PIPE)
    captions = {}
    for number, shot in enumerate(timeline['shots']):
        caption = None
        if 'caption' in shot:
            caption = captions.setdefault(shot['caption'], Caption(shot['caption']))
        first = round(shot.get('caption_from', 0) * fps)
        last = first + round(shot['caption_seconds'] * fps) if 'caption_seconds' in shot else shot['frames']
        fade_in = round(shot.get('fade_in', 0) * fps)
        fade_out = round(shot.get('fade_out', 0) * fps)
        for index, frame in enumerate(read_frames(shot)):
            if caption is not None and first <= index < last: caption.put_on(frame, index - first)
            if index < fade_in: frame = (frame * (index / fade_in)).astype(np.uint8)
            if shot['frames'] - index <= fade_out: frame = (frame * ((shot['frames'] - index - 1) / fade_out)).astype(np.uint8)
            writer.stdin.write(frame.tobytes())
        print('shot %2d of %d: %s' % (number + 1, len(timeline['shots']), shot['clip']), flush=True)
    writer.stdin.close()
    writer.wait()


def build_sound(timeline, path):
    mix = np.zeros((int(timeline['seconds'] * RATE) + RATE // 2, 2), dtype=np.float32)
    beat = 60 / timeline['bpm']
    for shot in timeline['shots']:
        if shot.get('gain_db', 0) <= -60: continue
        samples = read_sound(CLIPS + shot['clip'] + '.mp4', shot.get('from', 0), shot['seconds'] + shot.get('tail', 0))
        add(mix, fade(samples, 0.008, max(0.03, shot.get('tail', 0))), shot['at'], shot.get('gain_db', 0))
        if 'caption' in shot and 'stamp' in timeline:
            stamp = timeline['stamp']
            add(mix, read_sound(os.path.join(PROJECT, stamp['file'])), shot['at'] + shot.get('caption_from', 0), stamp.get('gain_db', 0))

    music = timeline.get('music')
    if music:
        starts = timeline['shots'][music['from_shot']]['at']
        ends = timeline['shots'][music['to_shot']]['at'] + timeline['shots'][music['to_shot']]['seconds']
        samples = read_sound(os.path.join(PROJECT, music['file']), music.get('from_beat', 0) * beat, ends - starts)
        add(mix, fade(samples, 0.005, music.get('fade_out', 0.05)), starts, music.get('gain_db', 0))

    for sound in timeline.get('sounds', []):
        at = timeline['shots'][sound['shot']]['at'] + sound.get('at', 0)
        add(mix, fade(read_sound(os.path.join(PROJECT, sound['file']), sound.get('from', 0), sound.get('seconds')), 0.002, 0.02), at, sound.get('gain_db', 0))

    mix = limit(mix * decibels(timeline.get('gain_db', 0)))
    raw = subprocess.Popen(['ffmpeg', '-v', 'error', '-y', '-f', 'f32le', '-ar', str(RATE), '-ac', '2', '-i', '-', '-c:a', 'pcm_s24le', path], stdin=subprocess.PIPE)
    raw.stdin.write(mix.astype(np.float32).tobytes())
    raw.stdin.close()
    raw.wait()


def next_number():
    number = 0
    while os.path.exists(OUT + 'Trailer_%02d.mp4' % number): number += 1
    return number


timeline = load_timeline()
show_plan(timeline)
if sys.argv[1:] == ['plan']: sys.exit()

number = next_number()
picture, sound, result = OUT + 'picture.mp4', OUT + 'Trailer_%02d.wav' % number, OUT + 'Trailer_%02d.mp4' % number
build_picture(timeline, picture)
build_sound(timeline, sound)
subprocess.run(['ffmpeg', '-v', 'error', '-y', '-i', picture, '-i', sound, '-c:v', 'copy', '-c:a', 'aac', '-b:a', '320k', '-movflags', '+faststart', '-shortest', result], check=True)
os.remove(picture)
print('made', os.path.abspath(result), 'and its sound on its own,', os.path.basename(sound))
