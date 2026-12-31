"""Import playable bodies and inventory from an unpacked client resource directory."""
import collections, functools, json, re, shutil, sys, yaml, zlib
from pathlib import Path

root = Path(sys.argv[1])
source = next(p for p in (root/'Prototypes').glob('_*') if (p/'Entities/Clothing').exists())
textures = root/'Textures'
out = Path('Resources/Prototypes/_DreamFall')
assert (out/'ashford.yml').exists()

def records(folder):
    for file in sorted((source/folder).rglob('*.yml')):
        for doc in yaml.load_all(file.read_text(encoding='utf-8-sig'),Loader=yaml.CBaseLoader):
            for node in doc or []:
                if isinstance(node,dict):
                    yield node, file.relative_to(source/folder).parts[0].split('.')[0]

def save(file, items):
    file.parent.mkdir(parents=True, exist_ok=True)
    data = yaml.dump(items,Dumper=yaml.CSafeDumper,sort_keys=False,allow_unicode=True,width=130)
    if not file.exists() or file.read_text(encoding='utf8') != data:
        file.write_text(data,encoding='utf8')

def target(sprite):
    return sprite.replace(source.name+'/', '_DreamFall/')

@functools.cache
def states(sprite):
    if not sprite or not sprite.endswith('.rsi') or '..' in sprite or sprite.startswith('/'):
        return []
    if not sprite.startswith(source.name+'/'):
        file = Path('Resources/Textures')/sprite/'meta.json'
        return [s['name'] for s in json.loads(file.read_text(encoding='utf-8-sig'))['states']] if file.exists() else []
    file = (textures/sprite).with_suffix('.rsic')
    if not file.exists():
        return []
    raw = file.read_bytes()
    offset = 8
    while offset+12 <= len(raw):
        size = int.from_bytes(raw[offset:offset+4],'big')
        kind = raw[offset+4:offset+8]
        chunk = raw[offset+8:offset+8+size]
        offset += size+12
        if not chunk.startswith(b'robusttoolbox_rsic_meta\0'):
            continue
        data = chunk.split(b'\0',1)[1]
        if kind==b'zTXt':
            data = zlib.decompress(data[1:])
        if kind==b'iTXt':
            compressed = data[0]
            data = data[2:].split(b'\0',2)[2]
            if compressed:
                data = zlib.decompress(data)
        meta = json.loads(data)
        break
    else:
        print('metadata',sprite)
        return []
    dest = (Path('Resources/Textures')/target(sprite)).with_suffix('.rsic')
    dest.parent.mkdir(parents=True, exist_ok=True)
    if not dest.exists() or dest.read_bytes()!=file.read_bytes():
        shutil.copy2(file,dest)
    return [s['name'] for s in meta['states']]

def words(name):
    return re.sub(r'(?<=[a-z])(?=[A-Z])',' ',name)

def comp(kind,**kw):
    return dict(type=kind,**kw)

def entity(id,parent,components,**kw):
    return dict(type='entity',id=id,parent=parent,components=components,**kw)

races = {x['id']:x for x,g in records('Species') if x.get('type')=='species'}
races.update(Human={},MountainDwarf={})
ru = 'Аасимар|Ау Ра|Аксиан|Тёмный эльф|Дракиан|Флювиан|Гном|Гоблин|Полуэльф|Полукровка|Полуорк|Кобольд|Люпиан|Металлический конструкт|Мёрклинг|Ревенант|Скелет|Солнечный эльф|Табакси|Тифлинг|Венардин|Крысолюд|Зверолюд|Лесной эльф|Зардман|Человек|Горный дворф'.split('|')
translations = dict(zip(sorted(set(races)-{'Human','MountainDwarf'})+['Human','MountainDwarf'],ru,strict=True))
body = []
loc = {'ru-RU': [], 'en-US': []}
for race, data in sorted(races.items()):
    name = 'DreamFall'+race
    key = 'dreamfall-species-'+race.lower()
    for lang,lines in loc.items():
        lines.append(key+' = '+(translations[race] if lang=='ru-RU' else words(race)))
    app = 'Appearance'+name
    mob = 'Mob'+name
    body.append(dict(type='species',id=name,name=key,roundStart=data.get('roundStart','true')=='true',
                     prototype=mob,dollPrototype=app,skinColoration=data.get('skinColoration','HumanToned'),
                     defaultSkinTone=data.get('defaultSkinTone','#FFFFFF')))
    sprite = source.name+'/Mobs/'+race+'/parts.rsi'
    available = states(sprite)
    organs = {part:'OrganHuman'+part for part in 'Eyes Brain Tongue Appendix Ears Lungs Heart Stomach Liver Kidneys'.split()}
    for slot,state in zip('Torso Head ArmLeft ArmRight HandLeft HandRight LegLeft LegRight FootLeft FootRight'.split(),
                          'torso_m head_m l_arm r_arm l_hand r_hand l_leg r_leg l_foot r_foot'.split()):
        if state not in available or (slot in ('Head','Torso') and state[:-1]+'f' not in available):
            print('base organ',race,slot)
            continue
        organ = 'Organ'+name+slot
        organs[slot] = organ
        body.append(entity(organ,'OrganHuman'+slot,[comp('Sprite',sprite=target(sprite)),
            comp('VisualOrgan',data=dict(sprite=target(sprite)))],categories=['HideSpawnMenu']))
    body.append(entity(app,'AppearanceHuman',[comp('InitialBody',organs=organs),comp('HumanoidProfile',species=name)],categories=['HideSpawnMenu']))
    body.append(entity(mob,[app,'BaseSpeciesMobOrganic'],[comp('Butcherable',spawned=[dict(id='FoodMeatHuman',amount=5)])],name=words(race)))
save(out/'Species/bodies.yml',body)
for lang,lines in loc.items():
    (Path('Resources/Locale')/lang/'_DreamFall/species.ftl').write_text('\n'.join(lines)+'\n',encoding='utf8')

items = {x['id']:(x,kind,group) for kind in ('Clothing','Objects') for x,group in records('Entities/'+kind) if x.get('type')=='entity'}
# Some inventory prototypes inherit from a role, alchemy recipe or a piece of furniture.
for folder in ('Alchemy','Medical','Roles','Entities/Structures','Smithing','Farming','Fishing','Hunting','Mining','Tailoring','Food'):
    for x,group in records(folder):
        if x.get('type')=='entity' and x.get('id') not in items:
            items[x['id']]=(x,'Support' if folder=='Entities/Structures' else 'Crafts',folder)
@functools.cache
def resolve(id):
    x = items[id][0]
    result = {}
    parents = x.get('parent',[])
    for parent in reversed([parents] if isinstance(parents,str) else parents):
        if parent in items:
            result.update(resolve(parent))
    for component in x.get('components',[]):
        k = component['type']
        result[k] = {**result.get(k,{}),**component}
    return result

aliases = dict(CLOAK='NECK',UNDERWEAR='INNERCLOTHING',PANTS='LEGS',WRISTS='GLOVES',RING='GLOVES',
               INNERClOTHING='INNERCLOTHING',HANDS='GLOVES',SHOES='FEET',FACE='MASK',FINGER='GLOVES')
defaults = dict(Armor='OUTERCLOTHING',Back='BACK',Belt='BELT',Cloaks='NECK',Hands='GLOVES',Head='HEAD',Jewelry='NECK',
                Masks='MASK',Neck='NECK',Pants='LEGS',Shoes='FEET',Wrists='GLOVES',OuterClothing='OUTERCLOTHING')
allowed = set('HEAD EYES EARS MASK OUTERCLOTHING INNERCLOTHING NECK BACK BELT GLOVES POCKET LEGS FEET SUITSTORAGE'.split())
groups = collections.defaultdict(list)
counts = collections.Counter()
for id,(x,kind,group) in sorted(items.items()):
    if kind=='Support' or x.get('abstract')=='true':
        continue
    c = resolve(id)
    if kind=='Crafts' and not ('Item' in c or 'Clothing' in c or 'BaseItem' in str(x.get('parent'))):
        continue
    clothing = c.get('Clothing',{})
    visual = c.get('Sprite',{})
    icon = c.get('Icon',{})
    candidates = [visual,icon,clothing,c.get('Item',{})]
    sprite = next((d['sprite'] for d in candidates if states(d.get('sprite'))),None)
    if not sprite:
        if x.get('parent') in ('OrganHumanHeart','Soap'):
            additions = [comp('Sprite',color='#8C103F')] if x['parent']=='Soap' else []
            groups[kind,group].append(entity('DreamFallGear'+id,x['parent'],additions,name=words(id)))
            counts[kind]+=1
            continue
        if x.get('parent') in ('d6Dice','PrintedBook'):
            groups[kind,group].append(entity('DreamFallGear'+id,'BookBase' if x['parent']=='PrintedBook' else 'd6Dice',[],name=words(id)))
            counts[kind]+=1
            continue
        print('missing',kind,group,id)
        continue
    names = states(sprite)
    prefer = [visual.get('state'),icon.get('state')]+[l.get('state') for l in visual.get('layers',[]) if isinstance(l,dict)]
    state = next((s for s in prefer+['icon','base','item','default'] if s in names),names[0])
    graphic = comp('Sprite',sprite=target(sprite),state=state)
    if re.fullmatch('#[A-Fa-f0-9]{6,8}',visual.get('color','')):
        graphic['color'] = visual['color']
    components = [graphic,comp('Icon',sprite=target(sprite),state=state)]
    parent = 'BaseItem'
    iswear = kind=='Clothing' or 'Clothing' in c
    if iswear:
        slots = clothing.get('slots',[])
        if isinstance(slots,str):
            slots = re.split(', *',slots)
        slots = [aliases.get(k.upper(),k.upper()) for k in slots]
        slots = sorted(set(slots)&allowed) or [defaults.get(group,'INNERCLOTHING' if kind=='Clothing' else 'BELT')]
        worn = clothing.get('sprite')
        if not states(worn):
            worn = sprite
        variants = states(worn)
        equip = next((v for v in [clothing.get('equippedState'),'worn','equipped','equipped-'+slots[0].lower()]+variants
                      if v in variants and (v==clothing.get('equippedState') or '-equipped-' in v or v.startswith(('worn','equipped','wear')))),None)
        if group=='Armor' and equip:
            inferred = equip.split('-')[-1].upper()
            if inferred in allowed:
                slots = [inferred]
            elif re.search('Boots|Sandals|Shoes|Sabatons',id):
                slots = ['FEET']
            elif re.search('Helmet|Helm|Hood|Coif|Crown',id):
                slots = ['HEAD']
            elif re.search('Gloves|Gauntlets|Mittens',id):
                slots = ['GLOVES']
        parent = 'ClothingBackpack' if id=='ClothingBackTravelSatchel' else 'Clothing'
        garment = comp('Clothing',sprite=target(worn),slots=slots)
        if equip:
            garment['equippedState'] = equip
        elif kind=='Clothing':
            print('no worn',id,variants[:5])
        components.append(garment)
        rating = c.get('ArmorPiece',{}).get('armorClass','Clothing')
        if rating not in ('Clothing','None','Unarmored'):
            factor = {'Light':0.85,'Medium':0.7,'Heavy':0.55,'Plate':0.5}.get(rating,0.8)
            components.append(comp('Armor',modifiers=dict(coefficients=dict(Blunt=factor,Slash=factor,Piercing=factor))))
            counts['armor']+=1
    codes = c.get('Key',{}).get('lockIds',[])
    if codes and isinstance(codes,list):
        components.append(comp('DreamFallKey',code=codes[0]))
        counts['keys']+=1
    if 'FoodProperties' in c:
        parent='FoodBase'
        reagents = c.get('Solution',{}).get('solution',{}).get('reagents',[])
        nutrient = next((i.get('Quantity','5') for i in reagents if i.get('ReagentId')=='Nutriment'),'5')
        quantity = float(nutrient) if re.fullmatch(r'\d+(\.\d+)?',nutrient) else 5
        components.append(comp('SolutionContainerManager',solutions=dict(food=dict(maxVol=max(10,quantity),reagents=[dict(ReagentId='Nutriment',Quantity=quantity)]))))
    damage = c.get('ItemCombat',{}).get('baseDamage','0')
    if re.fullmatch(r'\d+(\.\d+)?',damage) and float(damage)>0:
        attack = 'Blunt' if re.search('Mace|Hammer|Club|Staff|Flail',id) else 'Piercing' if re.search('Spear|Pike|Dagger',id) else 'Slash'
        components.append(comp('MeleeWeapon',damage=dict(types={attack:float(damage)})))
        counts['melee']+=1
    if 'Item' in c and states(c['Item'].get('sprite')):
        hand = c['Item']['sprite']
        if any('inhand' in s for s in states(hand)):
            components.append(comp('Item',sprite=target(hand)))
    label = x.get('name',words(id).lower())
    if source.name[1:].lower() in label.lower() or label.startswith('ent-'):
        label = words(id).lower()
    groups[kind,group].append(entity('DreamFallGear'+id,parent,components,name=label))
    counts[kind]+=1
for (kind,group),result in groups.items():
    save(out/'Inventory'/kind/(group.lower()+'.yml'),result)
print(len(races),counts,states.cache_info())
