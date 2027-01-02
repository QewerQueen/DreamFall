"""Bind the DreamFall inventory after import_inventory.py. Safe to repeat."""
from pathlib import Path
import re
from collections import Counter

ROOT = Path(__file__).resolve().parents[2] / 'Resources/Prototypes/_DreamFall'
counts = Counter()
bases = []
for kind, rate, speed in [('Arrow', 1, 20), ('Bolt', 0.25, 25), ('LightBolt', 0.5, 21), ('HeavyBolt', 0.2, 28)]:
    tag = 'DreamFall' + kind
    bases.append(f"""- type: Tag
  id: {tag}

- type: entity
  id: {tag}Launcher
  abstract: true
  parent: Clothing
  components:
  - type: Clothing
    quickEquip: false
  - type: Gun
    minAngle: 0
    maxAngle: 4
    fireRate: {rate}
    projectileSpeed: {speed}
    selectedMode: SemiAuto
    availableModes: [SemiAuto]
    soundGunshot:
      collection: BulletMiss
    soundEmpty: null
  - type: ItemSlots
    slots:
      projectiles:
        insertSound: /Audio/Weapons/Guns/Misc/arrow_nock.ogg
        swap: false
        whitelist:
          tags: [{tag}]
  - type: ContainerContainer
    containers:
      projectiles: !type:ContainerSlot
  - type: ContainerAmmoProvider
    container: projectiles
""")
    if kind != 'Arrow':
        seconds = {'HeavyBolt': 5, 'Bolt': 4, 'LightBolt': 2}[kind]
        bases[-1] += f"""  - type: DreamFallCrossbow
    drawTime: {seconds}
    mobile: {str(kind == 'LightBolt').lower()}
"""
    if kind == 'Arrow':
        bases[-1] += """  - type: Wieldable
    wieldSound:
      path: /Audio/Items/bow_pull.ogg
  - type: GunRequiresWield
  - type: UseDelay
    delay: 1
"""

bases.append("""- type: entity
  id: DreamFallShaft
  parent: BaseItem
  abstract: true
  components:
  - type: Item
    size: Tiny
  - type: Fixtures
    fixtures:
      fix1:
        shape: !type:PhysShapeCircle
          radius: 0.2
        density: 5
        mask: [ItemMask]
        restitution: 0.3
        friction: 0.2
      projectile:
        shape: !type:PhysShapeAabb
          bounds: "-0.1,-0.3,0.1,-0.1"
        hard: false
        mask: [Impassable, BulletImpassable]
  - type: EmbeddableProjectile
    sound: /Audio/Weapons/star_hit.ogg
    embedOnThrow: false
  - type: ThrowingAngle
    angle: 0
  - type: Ammo
    muzzleFlash: null
  - type: Projectile
    deleteOnCollide: false
    onlyCollideWhenShot: true
""")
(ROOT/'Weapons/archery.yml').write_text('\n'.join(bases), encoding='utf8')

def bind(block):
    match = re.search(r'^  id: DreamFallGear(\w+)$', block, re.M)
    if not match:
        return block
    key = match[1]
    def add(component, fields=''):
        nonlocal block
        line = '  - type: ' + component + '\n'
        if line not in block:
            block = block.replace('  name:', line + fields + '  name:', 1)
        counts[component] += 1

    def parent(base):
        nonlocal block
        block = re.sub(r'^  parent: .+$', '  parent: ' + base, block, count=1, flags=re.M)

    if key.endswith(('Bow','bow')):
        kind = ('HeavyBolt' if key.endswith('Siegebow') else
                'LightBolt' if key.endswith(('Slurbow','Wristbow')) else
                'Bolt' if key.endswith('Crossbow') else 'Arrow')
        parent('DreamFall' + kind + 'Launcher')
        counts['Launcher'] += 1
    elif key.endswith(('Arrow','Bolt','Pyrobolt')) and not key.startswith('Primordial'):
        kind = ('Arrow' if key.endswith('Arrow') else 'HeavyBolt' if 'Heavy' in key else
                'LightBolt' if 'Light' in key else 'Bolt')
        parent('DreamFallShaft')
        add('Tag', f'    tags: [DreamFall{kind}]\n')
        damage = {'Arrow': 23, 'Bolt': 30, 'LightBolt': 18, 'HeavyBolt': 38}[kind]
        if key.startswith(('Decrepit','Stone','Bronze')):
            damage -= 5
        if 'Practice' in key:
            damage = 4
        dtype = 'Blunt' if 'Blunt' in key else 'Piercing'
        fields = f'    damage:\n      types:\n        {dtype}: {damage}\n'
        if key.startswith(('Fire','InquisitionPyro')):
            fields += '        Heat: 6\n'
        if key.startswith('Poisoned'):
            fields += '        Poison: 5\n'
        add('Projectile', fields)
    elif key.endswith(('Quiver','BoltPouch','SunderboltPouch','PyroboltPouch','QuiverSkirmisher','BoltPouchSkirmisher')):
        parent('[Clothing, BaseStorageItem]')
        kind = ('Arrow' if 'Quiver' in key else 'HeavyBolt' if 'Heavy' in key else
                'LightBolt' if 'Light' in key else 'Bolt')
        add('Storage', f'    grid:\n    - 0,0,3,2\n    whitelist:\n      tags: [DreamFall{kind}]\n')
        fill = {'Arrow':'SteelArrow','Bolt':'IronCrossbowBolt','HeavyBolt':'HeavySteelBolt','LightBolt':'IronLightBolt'}[kind]
        if 'Blunt' in key:
            fill = 'BluntPracticeArrow' if kind == 'Arrow' else 'BluntCrossbowBolt'
        if key.startswith('Poisoned'):
            fill = 'PoisonedIronArrow'
        if key.startswith(('Purified','Decrepit','Ancient')):
            fill = re.match('[A-Z][a-z]+', key)[0] + kind
        if 'Pyro' in key:
            fill = 'InquisitionPyrobolt'
        if not key.startswith('Empty'):
            add('EntityTableContainerFill', f'    containers:\n      storagebase: !type:AllSelector\n        children:\n        - id: DreamFallGear{fill}\n          amount: !type:ConstantNumberSelector\n            value: 6\n')
    if '  - type: MeleeWeapon\n' in block and key.endswith(('Sword','sword','Dagger','Rapier','Sabre','Saber','Katana','Cutlass','Scimitar')):
        add('DreamFallParry', '    staminaCost: 18\n    recovery: 0.8\n')
    if '    - OUTERCLOTHING\n' in block and '    - INNERCLOTHING\n' not in block and 'Barding' not in key and '  - type: Armor\n' in block:
        speed = 0.85 if 'plate' in key.lower() else 0.94
        add('ClothingSpeedModifier', f'    walkModifier: {speed}\n    sprintModifier: {speed}\n')
    return block

for path in sorted((ROOT/'Inventory').glob('*/*.yml')):
    original = path.read_text(encoding='utf8')
    result = ''.join(bind(b) for b in re.split(r'(?m)(?=^- type: entity$)', original))
    if original != result:
        path.write_text(result, encoding='utf8')
print(counts)
