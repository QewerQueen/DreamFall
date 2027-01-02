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
  - type: DreamFallLauncher
  - type: Gun
    minAngle: 0
    maxAngle: 4
    fireRate: {rate}
    projectileSpeed: {speed}
    selectedMode: SemiAuto
    availableModes: [SemiAuto]
    soundGunshot:
      path: /Audio/_DreamFall/{'bow' if kind == 'Arrow' else 'siege' if kind == 'HeavyBolt' else 'crossbow'}.ogg
    soundEmpty: null
  - type: ItemSlots
    slots:
      projectiles:
        insertSound: /Audio/_DreamFall/{'draw' if kind == 'Arrow' else 'reload'}.ogg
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
    sound:
      collection: DreamFallArrowHit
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


# Shield profiles follow code/game/objects/items/weapons/shields.dm.
# Coverage is a share of incoming physical damage in SS14. Related variants
# without their own source definition share the closest construction.
# (coverage %, durability, bash, weight in kg)
SHIELDS = {}
for profile, names in [
    ((60, 90, 10, 1.4), 'WoodenShield BoneShield'),
    ((60, 300, 15, 1.4), 'HeaterShield RiderShield WorkshopCourtShield WorkshopWoerdenShield'),
    ((65, 450, 15, 4), 'TowerShield SkikuldicSpiderShield CultTowerShield IronGuardShield DwarvenShield SteamShield'),
    ((65, 150, 15, 4), 'DecrepitGreatshield DecrepitTowerShield DecrepitHoplon'),
    ((75, 300, 15, 4), 'BronzeHoplon BronzeGreatshield GreatHoplon'),
    ((70, 600, 20, 4), 'KiteShield PantheonTowerShield PurifiedTowerShield PurifiedGreatshield PurifiedHoplon'),
    ((50, 480, 20, 5), 'AllfatherCovenantShield WorkshopSilveredShield'),
    ((70, 840, 20, 4), 'AvantyneTowerShield'),
    ((70, 780, 20, 4), 'BlacksteelTowerShield'),
    ((70, 780, 20, 6), 'GoldenShield'),
    ((10, 450, 15, 0.7), 'BucklerShield WorkshopIvoryBuckler'),
    ((10, 600, 15, 0.7), 'BanneretBuckler'),
    ((60, 300, 10, 1.4), 'ArcyneAegisShield GhastlyShield MoonShield MoonShieldNight'),
]:
    for name in names.split():
        SHIELDS[name] = profile

# Negative damage uses SS14 damage units. Ointments are single doses.
TOPICALS = {
    'BandageRollFull': (4, 10, {'Slash': 6, 'Piercing': 4}),
    'BandageRoll': (2, 10, {'Slash': 6, 'Piercing': 4}),
    'BandageStrip': (1, 10, {'Slash': 6, 'Piercing': 4}),
    'ClothBandage': (1, 10, {'Slash': 6, 'Piercing': 4}),
    'CaleechtarOintment': (0, 0, {'Heat': 10, 'Slash': 5}),
    'CaleleafOintment': (0, 0, {'Heat': 6}),
    'CalendulaOintment': (0, 0, {'Heat': 10}),
    'LeechOintment': (0, 0, {'Poison': 6}),
    'TaraxacumOintment': (0, 0, {'Blunt': 10}),
    'TaraxaleafOintment': (0, 0, {'Blunt': 6}),
    'AbsolvingSilverPoultice': (0, 0, {'Slash': 8, 'Piercing': 8}),
    'QuicksilverPoultice': (0, 0, {'Blunt': 6, 'Piercing': 6}),
}

WEAPON_SKILLS = {
    'shields': 'shield|buckler|pavise',
    'knives': 'dagger|knife|stiletto|dirk|cleaver|tanto|scalpel',
    'polearms': 'spear|pike|halberd|glaive|staff|lance|trident|poleaxe|billhook|bardiche|scythe',
    'whipsflails': 'whip|flail',
    'axesmaces': 'axe|hatchet|mace|hammer|club|maul|cudgel',
    'swords': 'sword|rapier|sabr[e]|saber|katana|cutlass|scimitar|falchion|zweihander|claymore|estoc',
}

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
        if kind != 'Arrow':
            add('EmbeddableProjectile', '    sound:\n      collection: DreamFallBoltHit\n')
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
    if '  - type: MeleeWeapon\n' in block:
        for skill, pattern in WEAPON_SKILLS.items():
            if re.search(pattern, key, re.I):
                if '    soundSwing:' not in block:
                    swing, hit = {
                        'knives': ('KnifeSwing', 'Stab'),
                        'swords': ('SwordSwing', 'Slash'),
                        'polearms': ('PoleSwing', 'Thrust'),
                        'axesmaces': ('HeavySwing', 'Chop' if 'axe' in key.lower() else 'Blunt'),
                        'shields': ('HeavySwing', 'Blunt'),
                        'whipsflails': ('HeavySwing', 'Blunt'),
                    }[skill]
                    if key.endswith('Pickaxe'):
                        hit = 'PickHit'
                    spec = 'collection: DreamFall' + swing
                    if skill == 'whipsflails':
                        spec = 'path: /Audio/_DreamFall/' + ('whip' if 'whip' in key.lower() else 'flail') + '.ogg'
                    fields = (f'    soundSwing:\n      {spec}\n    soundHit:\n      collection: DreamFall{hit}\n'
                              '    soundNoDamage:\n      collection: DreamFallGlance\n')
                    block = block.replace('  - type: MeleeWeapon\n', '  - type: MeleeWeapon\n' + fields, 1)
                add('DreamFallWeaponSkill', f'    skill: {skill}\n')
                break
    if '  - type: MeleeWeapon\n' in block and key.endswith(('Sword','sword','Dagger','Rapier','Sabre','Saber','Katana','Cutlass','Scimitar')):
        add('DreamFallParry', '    staminaCost: 18\n    recovery: 0.8\n')
    if '    - OUTERCLOTHING\n' in block and '    - INNERCLOTHING\n' not in block and 'Barding' not in key and '  - type: Armor\n' in block:
        speed = 0.85 if 'plate' in key.lower() else 0.94
        add('ClothingSpeedModifier', f'    walkModifier: {speed}\n    sprintModifier: {speed}\n')
    shield = SHIELDS.get(key.removeprefix('WorkshopDominionShieldFor'))
    if shield:
        coverage, durability, bash, kg = shield
        block, count = re.subn(r'(  - type: MeleeWeapon\n(?:    sound\w+:\n      [^\n]+\n)*    damage:\n      types:\n)        (?:Slash|Blunt): [\d.]+',
                               rf'\g<1>        Blunt: {bash}', block)
        assert count == 1, key
        add('Blocking', f"""    blockingToggleAction: DreamFallRaiseShield
    passiveBlockFraction: {coverage / 100}
    passiveBlockModifier:
      coefficients:
        Blunt: 0.5
        Piercing: 0.5
        Slash: 0.5
    activeBlockModifier:
      coefficients:
        Blunt: 0.25
        Piercing: 0.2
        Slash: 0.15
""")
        add('Damageable')
        add('Injurable', '    damageContainer: Shield\n')
        add('ExaminableDamage', '    messages: ShieldMessages\n')
        sound = 'WoodDestroy' if key == 'WoodenShield' else 'MetalBreak'
        add('Destructible', f"""    thresholds:
    - trigger: !type:DamageTrigger
        damage: {durability}
      behaviors:
      - !type:PlaySoundBehavior
        sound:
          collection: {sound}
      - !type:DoActsBehavior
        acts: [Destruction]
""")
        if kg >= 4:
            speed = round(1 - kg * 0.025, 3)
            add('HeldSpeedModifier', f'    walkModifier: {speed}\n    sprintModifier: {speed}\n')
    procedure = {
        'RusticSurgicalScalpel': 'Incise',
        'ImprovisedClamp': 'Clamp', 'RusticHemostat': 'Clamp',
        'RusticSurgicalRetractor': 'Retract', 'ImprovisedSurgicalRetractor': 'Retract',
        'RusticBoneForceps': 'Reduce',
        'RusticSurgicalSaw': 'Amputate', 'ImprovisedSurgicalSaw': 'Amputate',
        'HealingNeedle': 'Suture', 'RusticCauteryIron': 'Cauterize',
    }.get(key)
    if procedure:
        add('DreamFallInstrument', f'    procedure: {procedure}\n')
    if key.endswith('Pickaxe'):
        add('Tag', '    tags: [Pickaxe]\n')
        add('Wieldable')
        add('IncreaseDamageOnWield', '    damage:\n      types:\n        Structural: 9\n')
    if key.endswith('Shovel'):
        add('Shovel')
    if key.endswith('Knife'):
        tags = 'Knife, KitchenKnife' if key == 'ChefKnife' else 'Knife'
        add('Tag', f'    tags: [{tags}]\n')
        add('Utensil', '    types: [Knife]\n')
        add('Tool', '    qualities: [Slicing]\n    useSound:\n      path: /Audio/Items/Culinary/chop.ogg\n')
    if key == 'WoodenRollingPin':
        add('Tag', '    tags: [RollingPin]\n')
        add('Tool', '    qualities: [Rolling]\n')
    if key in TOPICALS:
        block = block.replace('/Audio/Items/Medical/brutepack_begin.ogg', '/Audio/_DreamFall/bandage.ogg')
        doses, bleeding, treatment = TOPICALS[key]
        if doses:
            add('Stack', f'    stackType: DreamFallBandage\n    count: {doses}\n')
        healing = f"""    damageContainers: [Biological]
    delay: {4 if doses else 3}
    selfHealPenaltyMultiplier: 1.5
    bloodlossModifier: {-bleeding}
    healingBeginSound:
      path: /Audio/_DreamFall/bandage.ogg
    healingEndSound:
      path: /Audio/Items/Medical/brutepack_end.ogg
    damage:
      types:
"""
        add('Healing', healing + ''.join(f'        {t}: {-value}\n' for t, value in treatment.items()))
    return block

for path in sorted((ROOT/'Inventory').glob('*/*.yml')):
    original = path.read_text(encoding='utf8')
    result = ''.join(bind(b) for b in re.split(r'(?m)(?=^- type: entity$)', original))
    if original != result:
        path.write_text(result, encoding='utf8')
print(counts)
