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
    **{f'hammer{i}': f'items/bsmith{i}' for i in range(1, 5)},
}
groups = {
    'SwordSwing': 'combat/wooshes/bladed/wooshmed',
    'KnifeSwing': 'combat/wooshes/bladed/wooshsmall',
    'PoleSwing': 'combat/wooshes/bladed/wooshlarge',
    'HeavySwing': 'combat/wooshes/blunt/wooshlarge',
    'Slash': 'combat/hits/bladed/genslash',
    'Chop': 'combat/hits/bladed/genchop',
    'Stab': 'combat/hits/bladed/genstab',
    'Thrust': 'combat/hits/bladed/genthrust',
    'Blunt': 'combat/hits/blunt/bluntsmall',
    'PickHit': 'combat/hits/pick/genpick',
    'Parry': 'combat/parry/bladed/bladedmedium',
    'Glance': 'combat/hits/nodmg',
    'BreakBone': 'combat/fracture/fracturedry',
    'Sever': 'combat/dismemberment/dismem',
    'BoltHit': 'combat/hits/hi_bolt',
}
effects.update({
    'flail': 'combat/wooshes/flail_swing',
    'whip': 'combat/wooshes/whip_crack1',
    'incise': 'surgery/scalpel1', 'clamp': 'surgery/hemostat1',
    'retract': 'surgery/retractor1', 'cauterize': 'surgery/cautery1',
    'amputate': 'surgery/saw', 'suture': 'surgery/organ1',
    'reduce': 'surgery/organ2',
})
collections = []
for group, prefix in groups.items():
    sources = [str(path.relative_to(sound).with_suffix('')).replace('\\', '/')
               for path in sorted(sound.glob(prefix + ' (*).ogg'))]
    if not sources:
        raise ValueError(prefix)
    collections.append(f'- type: soundCollection\n  id: DreamFall{group}\n  files:\n')
    for i, source in enumerate(sources, start=1):
        name = group.lower() + str(i)
        effects[name] = source
        collections.append(f'  - /Audio/_DreamFall/{name}.ogg\n')
for i in range(1, 4):
    effects[f'arrow{i}'] = 'combat/hits/hi_arrow' + (str(i) if i > 1 else '')
collections.append('- type: soundCollection\n  id: DreamFallArrowHit\n  files:\n')
collections.extend(f'  - /Audio/_DreamFall/arrow{i}.ogg\n' for i in range(1, 4))
(out.parents[1] / 'Prototypes/_DreamFall/Weapons/impacts.yml').write_text(''.join(collections), encoding='utf8')

credits = []
for name, source in effects.items():
    path = sound / (source + '.ogg')
    with path.open('rb') as stream:
        header = stream.read(128)
    if header[header.index(b'\x01vorbis') + 11] != 1:
        # Positional sound requires one channel. Install soundfile to rebuild.
        import soundfile as sf
        samples, rate = sf.read(path, always_2d=True)
        sf.write(out / (name + '.ogg'), samples.mean(axis=1), rate, format='OGG', subtype='VORBIS')
    else:
        shutil.copyfile(path, out / (name + '.ogg'))
    url = source.replace(' ', '%20')
    credits.append(f'- files: ["{name}.ogg"]\n  license: "CC-BY-SA-3.0"\n'
                   f'  copyright: "Vanderlin contributors, {source}.ogg (renamed, stereo effects mixed to mono)"\n'
                   f'  source: "https://github.com/Monkestation/Vanderlin/blob/main/sound/{url}.ogg"\n')
(out / 'attributions.yml').write_text('\n'.join(credits), encoding='utf8')

if args.local_score:
    target = out / 'LocalScore'
    target.mkdir(exist_ok=True)
    for name in ('title', 'title2', 'title3', 'title4', 'title5'):
        shutil.copyfile(sound / 'music' / (name + '.ogg'), target / (name + '.ogg'))
    shutil.copyfile(sound / 'music/credits.txt', target / 'credits.txt')
