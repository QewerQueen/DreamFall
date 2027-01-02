"""Build SS14 resources from a local Vanderlin checkout. Requires Pillow and PyYAML."""
from pathlib import Path
import functools, json, math, re, shutil, sys, yaml
from PIL import Image, PngImagePlugin

root = Path(sys.argv[1])
source = root / 'code/modules/mob/living/carbon/human/species_types'
icons = root / 'icons'
textures = Path('Resources/Textures/_DreamFall/Vanderlin')
textures.mkdir(exist_ok=True, parents=True)

@functools.cache
def dmi(file):
    atlas = Image.open(file).convert('RGBA')
    desc = atlas.info['Description']
    w, h = [int(x) for x in re.findall(r'(?:width|height) = (\d+)', desc)[:2]]
    assert atlas.width % w == atlas.height % h == 0
    index = 0
    result = {}
    for name, dirs, frames in re.findall(r'state = "(.*?)"\s+dirs = (\d+)\s+frames = (\d+)',desc):
        cells = []
        for cell in range(index,index+int(dirs)):
            x = cell*w % atlas.width
            y = (cell*w // atlas.width)*h
            cells.append(atlas.crop((x,y,x+w,y+h)))
        result.setdefault(name,cells)
        index += int(dirs)*int(frames)
    return result

def four(file, state):
    frames = dmi(file)[state]
    if frames[0].size != (32,32):
        raise ValueError((file,state,frames[0].size))
    return (frames*4)[:4]

def rsic(name, states, paths):
    frames = [f for group in states.values() for f in group]
    width = math.ceil(math.sqrt(len(frames)))
    atlas = Image.new('RGBA',(32*width,32*math.ceil(len(frames)/width)))
    for i,frame in enumerate(frames):
        atlas.paste(frame,(32*(i%width),32*(i//width)))
    meta = dict(version=1,license='CC-BY-SA-3.0',
                copyright='Vanderlin contributors, converted from '+', '.join(sorted({p.relative_to(root).as_posix() for p in paths})),
                size=dict(x=32,y=32),states=[dict(name=k,directions=4) for k in states])
    info = PngImagePlugin.PngInfo()
    info.add_text('robusttoolbox_rsic_meta',json.dumps(meta),zip=True)
    atlas.save(textures/(name+'.rsic'),format='PNG',pnginfo=info)
    return '_DreamFall/Vanderlin/'+name+'.rsi'

# File stem, stable identifier, display names. Jarosite inherits the mountain body.
roster = """humen Human Humen Северный_человек
_demihuman HollowKin Hollow-Kin Пустотник
mountain MountainDwarf Dwarf Дворф
subterra JarositeDwarf Jarosite_Dwarf Ярозитовый_дворф
dworc DwarfOrc Dwarven_Half-Orc Дворф-полуорк
elfs Elf Elf Эльф
elfd DarkElf Dark_Elf Тёмный_эльф
elfz SnowElf Snow_Elf Снежный_эльф
_halfling Halfling Halfling Полурослик
_harpy Harpy Harpy Гарпия
_kobold Kobold Kobold Кобольд
formikrag Formikrag Formikrag_Kobold Кобольд-формикраг
aasimar Aasimar Aasimar Аасимар
halfdrow HalfDrow Half-Drow Полудроу
halfelf HalfElf Half-Elf Полуэльф
halforc HalfOrc Half-Orc Полуорк
halfsnowelf HalfSnowElf Half-Snow_Elf Полуснежный_эльф
tiefling Tiefling Tiefling Тифлинг
_rakshari Rakshari Rakshari Ракшари
_triton Triton Triton Тритон
_vulture Medicator Medicator Медикатор""".splitlines()
species_files = {p.stem:p for p in source.rglob('*.dm')}
parts = dict(Torso='chest',Head='head',ArmLeft='l_arm',ArmRight='r_arm',HandLeft='l_hand',HandRight='r_hand',
             LegLeft='l_leg',LegRight='r_leg',FootLeft='l_foot',FootRight='r_foot',Eyes='eyes')
body = []
labels = {}
groups = {}
accessory = icons/'mob/sprite_accessory'
eye_file = accessory/'eyes/eyes.dmi'
def label(key,en,ru):
    labels[key] = (en.replace('_',' ').strip(),ru.replace('_',' '))
def entity(id,parent,components,**kw):
    body.append(dict(type='entity',id=id,parent=parent,components=components,**kw))
for row in roster:
    stem,code,en,ru = row.split()
    dm = species_files['mountain' if stem=='subterra' else stem].read_text(encoding='utf8')
    sources = [root/re.search(r"limbs_icon_"+sex+r"\s*=\s*'([^']+)'",dm)[1] for sex in 'mf']
    states = {}
    eye = code.lower() if code in ('Triton','Rakshari') else 'kobold' if code in ('Kobold','Formikrag') else 'human'
    for sex,file in zip('mf',sources):
        y = four(file,'head')[0].getbbox()[1]-3
        for slot,state in parts.items():
            if slot=='Eyes':
                cells = []
                for l,r in zip(four(eye_file,eye+'_1'),four(eye_file,eye+'_2')):
                    frame = Image.new('RGBA',(32,32))
                    frame.alpha_composite(Image.alpha_composite(l,r),(0,y))
                    cells.append(frame)
            elif 'foot' in state or 'leg' in state:
                # SS13 keeps feet in the leg frame. Split without duplicating pixels.
                cells = []
                for original in four(file,state.replace('foot','leg')):
                    frame = original.copy()
                    frame.paste((0,0,0,0),(0,0,32,30) if 'foot' in state else (0,30,32,32))
                    cells.append(frame)
            else:
                cells = four(file,state)
            states[state+'_'+sex] = cells
    sprite = rsic(code,states,sources+[eye_file])
    race = 'DreamFall'+code
    key = 'dreamfall-species-'+code.lower()
    label(key,en,ru)
    label('ent-Mob'+race,en,ru)
    body.append(dict(type='species',id=race,name=key,roundStart=True,prototype='Mob'+race,
        dollPrototype='Appearance'+race,skinColoration='HumanToned',defaultSkinTone='#FFFFFF'))
    organs = {part:'OrganHuman'+part for part in 'Brain Tongue Appendix Ears Lungs Heart Stomach Liver Kidneys'.split()}
    for slot,state in parts.items():
        organs[slot]='Organ'+race+slot
        data=dict(sprite=sprite,state=state+'_m')
        layers=[dict(type='EyeBlinking', eyeToggleAction='ActionToggleEyes')] if slot=='Eyes' else [dict(type='Sprite',**data)]
        layers.append(dict(type='VisualOrgan',data=data,sexStateOverrides=dict(Male=state+'_m',Female=state+'_f')))
        if slot in ('Head','Torso'):
            layers.append(dict(type='VisualOrganMarkings',markingData=dict(group=race)))
        entity(organs[slot],'OrganHuman'+slot,layers,categories=['HideSpawnMenu'])
    groups[code] = {'enum.HumanoidVisualLayers.'+part:dict(limit=1,required=False,onlyGroupWhitelisted=True)
        for part in 'Hair FacialHair HeadTop HeadSide Snout SnoutCover Tail Overlay Head Chest'.split()}
    body.append(dict(type='markingsGroup',id=race,parent='Human',limits=groups[code]))
    entity('Appearance'+race,'DreamFallAppearanceLayers',[dict(type='Inventory',templateId='DreamFallVanderlin'),dict(type='InitialBody',organs=organs),dict(type='HumanoidProfile',species=race)],categories=['HideSpawnMenu'])
    entity('Mob'+race,['Appearance'+race,'BaseSpeciesMobOrganic'],[dict(type='DreamFallFighter'),dict(type='JumpAbility',action='DreamFallLeap',jumpDistance=2.3,jumpThrowSpeed=5),dict(type='Butcherable',spawned=[dict(id='FoodMeatHuman',amount=5)])],name=en.replace('_',' ').strip())

def mark(code,part,path,states,allowed,en,ru,required=True):
    key = 'DreamFallV'+code
    cells = [Image.new('RGBA',(32,32)) for i in range(4)]
    for state in states:
        for cell,layer in zip(cells,four(path,state)):
            cell.alpha_composite(layer)
    if not any(c.getbbox() for c in cells):
        return
    sprite = rsic('Mark'+code,{'detail':cells},[path])
    body.append(dict(type='marking',id=key,bodyPart=part,groupWhitelist=['DreamFall'+a for a in allowed],
                     sprites=[dict(sprite=sprite,state='detail')]))
    label('marking-'+key,en,ru)
    label('marking-'+key+'-detail',en,ru)
    if required:
        for race in allowed:
            groups[race]['enum.HumanoidVisualLayers.'+part].update(required=True,default=[key])
mark('ElfEars','HeadSide',accessory/'ears/ears.dmi',['elf_ADJ','elf_FRONT'],
     'Elf DarkElf SnowElf HalfElf HalfSnowElf HalfDrow'.split(),'Elven ears','Эльфийские уши')
mark('CatEars','HeadSide',accessory/'ears/ears.dmi',['cat_BEHIND','cat_FRONT'],['Rakshari','HollowKin'],'Cat ears','Кошачьи уши')
mark('Horns','HeadTop',accessory/'horns/horns.dmi',['curled_FRONT'],['Tiefling'],'Curled horns','Витые рога')
mark('Wings','Overlay',accessory/'wings/wings.dmi',['feathery_BEHIND','feathery_FRONT'],['Harpy'],'Feathered wings','Пернатые крылья')
for name,state,races,ru in [('triton','triton',['Triton'],'Тритон'),('medicator','vulture',['Medicator'],'Медикатор'),
                             ('tiefling','tiebtail',['Tiefling'],'Тифлинг'),('lizard','smooth',['Kobold','Formikrag'],'Кобольд')]:
    mark(name.title()+'Tail','Tail',accessory/('tails/'+name+'.dmi'),[state+'_BEHIND',state+'_FRONT'],races,name.title()+' tail','Хвост · '+ru)
humanoids = [s for s in groups if s not in ('Triton','Medicator','Rakshari','Kobold','Formikrag')]
for code,path,part,allowed in [('Hair',icons/'roguetown/mob/hair.dmi','Hair',humanoids),
    ('Beard',icons/'roguetown/mob/facial.dmi','FacialHair',humanoids)]+[
    (s+'Hair',accessory/('hair/'+s.lower()+'.dmi'),'Hair',[s]) for s in ('Medicator','Triton','Rakshari')]:
    for i,(state,frames) in enumerate(dmi(path).items()):
        if not state or state in ('mm','me','facial_shaven') or len(frames)!=4 or frames[0].size!=(32,32):
            continue
        name = re.sub('[^A-Za-z0-9]','',state.title())
        mark(code+name+str(i),part,path,[state],allowed,state,('Причёска' if part=='Hair' else 'Борода')+' № '+str(i),False)

prototype = Path('Resources/Prototypes/_DreamFall/Species/bodies.yml')
prototype.write_text(yaml.dump(body,Dumper=yaml.CSafeDumper,sort_keys=False,allow_unicode=True),encoding='utf8')
for i,lang in enumerate(('en-US','ru-RU')):
    p=Path('Resources/Locale',lang,'_DreamFall/species.ftl')
    p.write_text(''.join(k+' = '+v[i]+'\n' for k,v in labels.items()),encoding='utf8')
for name in ('roguehud','roguehud64'):
    shutil.copyfile(icons/'mob'/(name+'.dmi'),textures/(name+'.png'))
for file in (icons/'hud/lobby').glob('*.dmi'):
    for state,frames in dmi(file).items():
        if state:
            frames[0].save(textures/('menu_'+state+'.png'))
for font in ('WernickeSchwabacher','pterra','Nosfer'):
    folder=Path('Resources/Fonts/_DreamFall/Vanderlin')
    folder.mkdir(exist_ok=True)
    shutil.copyfile(root/'interface/fonts'/(font+'.ttf'),folder/(font+'.ttf'))
print(len(groups),'species',sum(x['type']=='marking' for x in body),'markings')

# The SS13 backdrop has a 160px control strip left of the 480px world view.
for state in ("human", "dead"):
    frame = dmi(icons/"mob/roguehudback2.dmi")[state][0]
    frame.crop((0,0,160,480)).save(textures/("side_"+state+".png"))

for asset,name in [('background&reference/Charsheet_BG.1.png','sheet'),('character_preview/charpreview_bg.png','portrait')]:
    shutil.copyfile(root/'html/character_ui/parchment'/asset,textures/(name+'.png'))
