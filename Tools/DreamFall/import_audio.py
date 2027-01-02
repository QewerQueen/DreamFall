"""Import sound effects and optionally install the local lobby score."""
from pathlib import Path
import argparse
import shutil

parser = argparse.ArgumentParser()
parser.add_argument('source', type=Path)
parser.add_argument('--local-score', action='store_true')
args = parser.parse_args()
sound = args.source / 'sound'
out = Path(__file__).resolve().parents[2] / 'Resources/Audio/_DreamFall'
out.mkdir(parents=True, exist_ok=True)

effects = {
    'draw': 'combat/Ranged/bow-draw-01',
    'reload': 'combat/Ranged/crossbow_medium_reload-01',
    'bow': 'combat/Ranged/flatbow-shot-01',
    'crossbow': 'combat/Ranged/crossbow-small-shot-02',
    'siege': 'combat/Ranged/crossbow_big_shot',
    'bandage': 'foley/bandage',
    'fall': 'foley/bodyfall (1)',
    'grind': 'foley/grindblade',
}
credits = []
for name, source in effects.items():
    path = sound / (source + '.ogg')
    with path.open('rb') as stream:
        header = stream.read(128)
    if header[header.index(b'\x01vorbis') + 11] != 1:
        raise ValueError(f'{path} is not mono')
    shutil.copyfile(path, out / (name + '.ogg'))
    url = source.replace(' ', '%20')
    credits.append(f'- files: ["{name}.ogg"]\n  license: "CC-BY-SA-3.0"\n'
                   f'  copyright: "Vanderlin contributors, renamed from {source}.ogg"\n'
                   f'  source: "https://github.com/Monkestation/Vanderlin/blob/main/sound/{url}.ogg"\n')
(out / 'attributions.yml').write_text('\n'.join(credits), encoding='utf8')

if args.local_score:
    target = out / 'LocalScore'
    target.mkdir(exist_ok=True)
    for name in ('title', 'title2', 'title3', 'title4', 'title5'):
        shutil.copyfile(sound / 'music' / (name + '.ogg'), target / (name + '.ogg'))
    shutil.copyfile(sound / 'music/credits.txt', target / 'credits.txt')
