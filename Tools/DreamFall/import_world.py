"""Generate local DreamFall prototypes from the owner's unpacked client."""
import collections, csv, functools, json, pathlib, re, shutil, sys, yaml
root = pathlib.Path(sys.argv[1])
r = next(p for p in (root/'Prototypes').glob('_*') if (p/'Tiles/__merged.yml').exists())
prefix = r.name
out = pathlib.Path('Resources/Prototypes/_DreamFall')
art = pathlib.Path('Resources/Textures/_DreamFall')
if not (out/'ashford.yml').is_file():
    raise SystemExit('Run from DreamFall root')
def read(p):
 return [x for doc in yaml.load_all(p.read_text(encoding="utf-8-sig"),Loader=yaml.CBaseLoader) for x in doc or []]
tiles=read(r/'Tiles/__merged.yml')
ss={t['id']:(t,p.parent.name) for p in (r/'Entities/Structures').rglob('*.yml') for t in read(p) if t.get('type')=='entity'}

def emit(path, items):
    path.parent.mkdir(parents=True,exist_ok=True)
    path.write_text(yaml.safe_dump(items,sort_keys=False,allow_unicode=True,width=120),encoding='utf8')
for folder in ['Tiles','Structures']:
    shutil.copytree(root/'Textures'/prefix/folder,art/folder,dirs_exist_ok=True)
alias={'Grass':'Grass','Dirt':'Soil','Rocky':'Mine','Cobblestone1':'Stone','Cobblestone2':'Pavers','Mossystone1':'Moss','WoodenFloor':'Boards','Herringbonewood':'Parquet'}
ids={t['id']:'DreamFall'+alias.get(t['id'].removeprefix('FloorRoguetown'),t['id']) for t in tiles}
assert len(set(ids.values()))==len(tiles)
def path(s):
    return s.replace(prefix+'/','_DreamFall/')
def words(s):
    return re.sub(r'(?<=[a-z])(?=[A-Z])',' ',s).lower()
loc=[]
defs=[]
rows=[]
for t in tiles:
    name=ids[t['id']]
    label='tiles-dreamfall-'+name[9:].lower()
    loc.append(label+' = '+words(t['id'].removeprefix('Floor').removeprefix('Roguetown')))
    d=dict(type='tile',id=name,parent=ids.get(t.get('parent'),'BaseFloorPlanet'),name=label,sprite=path(t['sprite']))
    for key in ['variants','edgeSpritePriority','mobAcceleration','weather','placementVariants']:
        if key in t: d[key]=yaml.safe_load(str(t[key])) if key!='placementVariants' else list(map(float,t[key]))
    if 'edgeSprites' in t:
        d['edgeSprites']={k:path(v) for k,v in t['edgeSprites'].items()}
    sound=t.get('footstepSounds')
    if isinstance(sound,dict):
        material=sound['collection'].removeprefix('Step')
        d['footstepSounds']={'collection':'Footstep'+{'Stone':'Floor','Sand':'Asteroid','Mud':'Water'}.get(material,material)}
        d['barestepSounds']={'collection':'Barestep'+(material if material in ['Wood','Carpet'] else 'Hard')}
    elif sound=='null':
        d['footstepSounds']=None
        d['barestepSounds']=None
    defs.append(d)
    rows.append(['Tiles',t['id'],name,d['parent'],','.join(sorted(set(t)-set(d)-{'landSound'}))])
emit(out/'Tiles/ashford.yml',defs)
assert len(set(x.split(' = ')[0] for x in loc))==len(loc)
pathlib.Path('Resources/Locale/en-US/_DreamFall/tiles.ftl').write_text('\n'.join(loc)+'\n',encoding='utf8')
@functools.cache
def states(sprite):
    if not sprite.startswith((prefix+'/Structures/',prefix+'/RealmColors/',prefix+'/Objects/',prefix+'/Effects/',prefix+'/Martyr/')) or not sprite.endswith('.rsi'): return []
    f=(root/'Textures'/sprite).with_suffix('.rsic')
    if not f.is_file(): return []
    data=f.read_bytes().partition(b'robusttoolbox_rsic_meta\0')[2]
    if not data:return []
    if data.startswith(b'\0'):
        import zlib
        data=zlib.decompress(data[1:])
    return [s['name'] for s in json.JSONDecoder().raw_decode(data.decode(errors='ignore'))[0]['states']]
def resolve(i):
    t=ss.get(i,({},''))[0]
    comps={}
    for p in ([t['parent']] if isinstance(t.get('parent'),str) else t.get('parent',[])):
        comps.update(resolve(p))
    for c in t.get('components',[]):
        comps.setdefault(c['type'],{}).update(c)
    return comps
groups=collections.defaultdict(list)
stations={
    'Vomitorium':{'DreamFallCopper':'FoodMeat'},
    'LivestockButcheringHook':{'FoodMeat':'FoodMeatCutlet'},
    'Composter':{'FoodPotato':'DreamFallDirtClod','FoodApple':'DreamFallDirtClod'},
    'ComposterHalfFull':{'FoodPotato':'DreamFallDirtClod','FoodApple':'DreamFallDirtClod'},
    'ComposterFull':{'Bucket':'DreamFallDirtClod'},
    'Apiary':{'FoodPoppy':'FoodBakedBunHoney'},
    'Excidium':{'Spear':'DreamFallSilver'},
    'MercenaryStatue':{'WoodenBuckler':'DreamFallSilver'},
    'Headeater':{'MaterialBones1':'DreamFallCopper'},
    'Commissioner':{'DreamFallParryingDagger':'DreamFallSilver'},
    'TailoringCommissioner':{'MaterialCloth1':'DreamFallCopper'},
    'StewardExportMachine':{'IngotGold1':'DreamFallGold','IngotSilver1':'DreamFallSilver'},
    'PurityPillar':{'FoodAloe':'Gauze1'},
    'FeedingHole':{'FoodMeat':'DreamFallCopper'},
    'KybraxorDevourer':{'GoldOre1':'DreamFallGold'},
    'KybraxorVaultkeeper':{'DreamFallGold':'IngotGold1'},
    'XylixFortune':{'DreamFallCopper':'DreamFallDreamSeedFortune'},
    'FeyMushroomCircle':{'DreamFallFeySpores':'FoodMushroom'},
    'Peddler':{'FoodPumpkin':'DreamFallCopper','FoodBreadPlain':'DreamFallCopper','FoodBerries':'DreamFallCopper'},
    'PeddlerCart':{'DreamFallCopper':'WheatBushel'},
    'Brassface':{'DreamFallCopper':'Torch'},
    'NerveMaster':{'DreamFallSilver':'Gauze1'},
    'Goldface':{'DreamFallGold':'Claymore'},
    'Copperface':{'DreamFallCopper':'FoodCheese'},
    'Silverface':{'DreamFallSilver':'WoodenBuckler'},
    'SmithySilverface':{'DreamFallSilver':'Pickaxe'},
    'TailorSilverface':{'DreamFallSilver':'ClothingShoesLeather'},
    'ApothecarySilverface':{'DreamFallSilver':'Brutepack'},
    'TreasureSeeker':{'DiamondOre1':'DreamFallGold','SilverOre1':'DreamFallSilver'},
    'Stockpile':{'MaterialWoodPlank1':'DreamFallCopper','SteelOre1':'DreamFallSilver'},
    'RefugeStockpile':{'FoodMeat':'DreamFallCopper','FoodPumpkin':'DreamFallCopper'},
    'RefugeTrader':{'DreamFallCopper':'FoodBreadPlain','DreamFallSilver':'Shovel'},
    'Meister':{'GoldOre1':'DreamFallGold','SilverOre1':'DreamFallSilver'},
    'DyeStation':{'MaterialCloth1':'ClothingUniformJumpsuitColorBrown'},
    'OrdinarySummoningMatrix':{'FoodCheese':'MobMouse'},
    'GreaterSummoningMatrix':{'FoodMeat':'MobFox'},
    'GrandSummoningMatrix':{'DreamFallGold':'MobGoat'},
    'CultRitualCenter':{'FoodEgg':'MobBat'},
    'ImbuementArray':{'DreamFallSilver':'IngotSilver1'},
    'BindingArray':{'MaterialCloth1':'Gauze1'},
    'SunRitualCircle':{'Coal1':'Torch'},
    'SeaRitualCircle':{'DreamFallStoneChip':'Bucket'},
    'SeaStirringRitualCircle':{'Bucket':'DrinkWaterCup'},
    'ForgeRitualCircle':{'SteelOre1':'SheetSteel1'},
    'WildsRitualCircle':{'FoodEgg':'MobChicken'},
    'DeathRitualCircle':{'FoodMeat':'MaterialBones1'},
    'UndeathRitualCircle':{'MaterialBones1':'MobBat'},
    'ViolenceRitualCircle':{'SheetSteel1':'Spear'},
    'PlagueRitualCircle':{'FoodMushroom':'MobMouse'},
    'MoonRitualCircle':{'DreamFallSilver':'Lantern'},
    'TrickeryRitualCircle':{'FoodPoppy':'MobFox'},
    'LoveRitualCircle':{'FoodApple':'FoodPoppy'},
    'PleasureRitualCircle':{'FoodBerries':'DrinkAleGlass'},
    'AllfatherSacramentRune':{'FoodBreadPlain':'FoodAloe'},
    'PantheonRitualCircle':{'DreamFallGold':'Bible'},
    'FreedomRitualCircle':{'FoodBerries':'MobCat'},
    'JusticeRitualCircle':{'DreamFallSilver':'WoodenBuckler'},
    'Millstone':{'WheatBushel':'DreamFallFlour'},
    'BakersTrough':{'DreamFallFlour':'FoodDough'},
    'Loom':{'CottonBol':'MaterialCloth1','MaterialCotton1':'MaterialCloth1'},
    'DryingRack':{'FoodMeat':'FoodMeatSalami'},
    'Anvil':{'SheetSteel1':'DreamFallParryingDagger'},
    'BronzeSmithingAnvil':{'SheetSteel1':'DreamFallParryingDagger'},
    'StoneGrindingWheel':{'DreamFallStoneChip':'DreamFallStoneBlock'},
    'PottersWheel':{'DreamFallStoneChip':'FoodBowlBigTrash'},
    'SmithsScrapper':{'DreamFallParryingDagger':'SheetSteel1'},
    'RagPicker':{'MaterialCloth1':'Gauze1'},
}
def adapt(i,g,c):
    s=c.get('Sprite',{})
    icon=c.get('Icon',{})
    layer=next((l for l in s.get('layers',[]) if isinstance(l,dict) and l.get('state')),{})
    src=s.get('sprite',layer.get('sprite',icon.get('sprite','')))
    if g=='Flags' and not src:src=prefix+'/Objects/DunWorld/FreeformMiniFlagpole.rsi'
    if g=='GroundCover' and i.startswith('DesertGrass'):src=prefix+'/Objects/Decoration/desert_shrubs.rsi'
    if i in ['WaterReeds','SwampGrassClump']:src=prefix+'/Objects/Decoration/water_plants.rsi'
    if i=='BronzeSmithingAnvil':src=icon['sprite']
    if g=='Windows' and icon.get('sprite'):src=icon['sprite']
    valid=states(src)
    if not valid: return
    state=next((v for v in [s.get('state'),layer.get('state'),icon.get('state'),'full'] if v in valid),None)
    if state is None and len(valid)==1:state=valid[0]
    if g=='Flags' and 'flagpole' in valid:state='flagpole'
    custom=[]
    spr=dict(type='Sprite',sprite=path(src))
    if g=='Minerals':
        mineral=c.get('MineableRock',c.get('MineableWall',{}))
        ore=mineral.get('orePrototype','')
        drop={'IronOreChunk':'SteelOre1','CoalChunk':'Coal1','GoldOreChunk':'GoldOre1','SilverOreChunk':'SilverOre1',
          'RandomGemSpawner':'DiamondOre1','RockSalt':'SaltOre'}.get(ore,'DreamFall'+(ore or 'StoneChip'))
        parent='DreamFallSolidWall' if 'MineableWall' in c else 'BaseStructure'
        if not state:return
        spr['layers']=[dict(state=state)]
        custom.extend([dict(type='Damageable',damageModifierSet='RockMod'),
          dict(type='Destructible',thresholds=[dict(trigger=dict(DAMAGE=int(mineral.get('durability',75))),behaviors=[
             dict(SPAWN={drop:dict(min=1,max=2)}),dict(ACTS=['Destruction'])])])])
    elif g=='Walls' and i.startswith('Wall') and s.get('state') in valid:
        parent='DreamFallSolidWall'
        spr['layers']=[dict(state=state)]
    elif g in ['Chests','Storage'] and 'EntityStorageVisuals' in c and i not in ['WoodenHandcart','SpiderSilkCocoon']:
        visual=c['EntityStorageVisuals']
        state=visual.get('stateBaseClosed')
        opened=visual.get('stateBaseOpen')
        if state not in valid or opened not in valid:return
        parent='DreamFallBaseChest'
        spr['layers']=[dict(state=state,map=['enum.StorageVisualLayers.Base']),dict(visible=False,map=['enum.StorageVisualLayers.Door'])]
        custom.append(dict(type='EntityStorageVisuals',stateBaseClosed=state,stateBaseOpen=opened))
    elif g=='Walls' and 'full' in valid:
        base=c.get('IconSmooth',{}).get('base','')
        if not base: base=next((v[:-1] for v in valid if v.endswith('0')),None)
        if not base or not all(base+str(n) in valid for n in range(8)):return
        parent='WallWood' if 'wood' in src else 'WallBrick'
        custom.append(dict(type='IconSmooth',key='walls',states=[dict(mask=['walls','doors','windows'],base=base)]))
        state='full'
    elif g=='Doors' and 'Door' in c:
        door={k:v for k,v in c['Door'].items() if k in ['closedSpriteState','openingSpriteState','closingSpriteState','openSpriteState']}
        if len(door)!=4 or any(v not in valid for v in door.values()):return
        parent='WoodDoor'
        state=door['closedSpriteState']
        spr['layers']=[dict(state=state,map=['enum.DoorVisualLayers.Base'])]
        custom.append(dict(type='Door',**door))
    else:
        if not state:return
        if g=='Seating':parent='ChairWood'
        elif g=='Windows':parent='DreamFallWindow'
        elif g=='Walls' and not i.startswith('WallMap'):
            parent='BaseFloorDecoration'
            spr['drawdepth']='OverMobs'
        elif g=='Railings':parent='Railing'
        elif g=='Thrones' or i=='ExcidiumChair':parent='ChairWood'
        elif g=='Religion':
            parent='BaseStructure'
            spr['drawdepth']='Overdoors'
            custom.extend([dict(type='Damageable',damageModifierSet='WoodMod'),dict(type='PointLight',radius=2.5,energy=0.55,color='#FFCB85')])
        elif g=='Flora' and 'Web' in i:
            parent='DreamFallContactSurface'
            custom.append(dict(type='SpeedModifierContacts',walkSpeedModifier=0.4,sprintSpeedModifier=0.4))
        elif g=='Flora' and ('Thorn' in i or 'Kneestinger' in i):
            parent='DreamFallPressurePlate'
            custom.append(dict(type='DreamFallHazard',kind='Piercing',amount=8,cooldown=1))
        elif g=='Flora' and 'Mushroom' in i:
            parent='DreamFallGroundCover'
            custom.append(dict(type='DreamFallPlant',produce='FoodMushroom',regrow=180))
        elif g in ['Climate','Flora'] and 'Tree' in i and 'Stump' not in i:parent='BaseTree'
        elif g in ['Climate','Flora','Trees'] and ('Stump' in i or 'Bush' in i):parent='DreamFallGroundCover'
        elif g=='Storage' and any(w in i for w in ['Shelf','Bookcase','Rack']):parent='DreamFallTableBase'
        elif g=='Storage' and i in ['SpiderSilkCocoon','OpenDirtGrave','DirtGrave','DirtHole']:parent='DreamFallBaseChest'
        elif g=='Communications' and 'Bell' in i:parent='ChurchBell'
        elif g=='Markets' and 'Canopy' in i:
            parent='BaseFloorDecoration'
            spr['drawdepth']='Overdoors'
        elif g=='Markets' or g=='Displays':parent='DreamFallTableBase'
        elif g=='Boards':parent='NoticeBoard'
        elif i=='FarmSoil':parent='HydroponicsSoil'
        elif i=='StrawPracticeDummy':parent='TargetHuman'
        elif i in ['TravelTile','HiddenTravelTile','SuspiciousPassage','DungeonGatePortal','LichLairPassage','FarTravelTile']:parent='DreamFallStairs'
        elif i in ['FloorHatchOpen','GateHatchInner','GateHatchOuter']:parent='DreamFallOpening'
        elif g=='Furniture' and 'Clock' in i:
            parent='BaseStructure'
            custom.append(dict(type='DreamFallClock'))
        elif g=='Navigation' or i in ['Plough','Gearbox','Waterwheel','Hookah'] or g=='Flags':
            parent='BaseStructure'
            device={'Waterwheel':'wheel','Gearbox':'gear','Plough':'plough','Hookah':'hookah'}.get(i,'flag' if g=='Flags' else 'navigator')
            custom.append(dict(type='DreamFallDevice',device=device))
        elif i=='BrokenMedievalStoneDoor':parent='BaseFloorDecoration'
        elif i=='WaxMusicDevice':parent='BaseKeyedInstrument'
        elif i=='RusticCurtain':
            parent='BaseCurtains'
            custom.append(dict(type='Door',openSpriteState='curtain-open',closedSpriteState='curtain-closed',openingSpriteState='curtain-open',closingSpriteState='curtain-closed'))
            state='curtain-closed'
        elif i=='RusticToilet':parent='ChairWood'
        elif i in ['DreamVisionEye','DreamFloodEye']:parent='BaseFloorDecoration'
        elif g in ['Mail','Scom','Zadcote'] or i in ['ChurchCastifico','Libertas','CraftedLibertas','Castifico']:
            parent='BaseStructure'
            channel={'Scom':'dispatch','Zadcote':'courier','Mail':'mail'}.get(g,'guild')
            custom.append(dict(type='DreamFallRelay',channel=channel))
        elif i=='ContractLedger':parent='NoticeBoard'
        elif i in ['BanditHoard','SleepCasket','ShipFulfillmentCrate']:parent='DreamFallBaseChest'
        elif g=='Underworld' and 'Carriage' in i:parent='DreamFallCart'
        elif g=='Execution':parent='ChairWood'
        elif g=='Leylines' or i in ['PaintedDreamPylon','StrangeWard','DreamPool','AbyssalFocalRune','Wonder']:
            parent='BaseStructure'
            effect={'ScorchedLeyline':'Strength','EarthenLeyline':'Strength','TamedLeyline':'Intelligence','SylvanLeyline':'Fortune','UnstableLeyline':'Stealth','VoidstoneObelisk':'Perception'}.get(i,'Speed')
            custom.append(dict(type='DreamFallShrine',effect='DreamFallPylon'+effect+'Status'))
            custom.append(dict(type='PointLight',radius=3.2,energy=0.7,color='#96D6DF'))
        elif i in ['BlessedVine','DirtPile']:
            parent='DreamFallGroundCover'
            custom.append(dict(type='DreamFallPlant',produce='FoodAloe' if i=='BlessedVine' else 'DreamFallDirtClod',regrow=100))
        elif i.startswith('Maneater') and i!='ManeaterSeed':
            parent='DreamFallPressurePlate'
            custom.append(dict(type='DreamFallHazard',kind='Piercing',amount=12,cooldown=1))
        elif i in ['FeySpores','ManeaterSeed','GleamingDreamRing','EffervescentSpike','HookahMouthpiece','Symphitum','Paris','Rosa']:parent='BaseItem'
        elif i=='ArchitectPlanner':parent='BaseItem'
        elif i in ['MudCrabBurrow']:
            parent='DreamFallGroundCover'
            custom.append(dict(type='DreamFallPlant',produce='MobCrab',regrow=300))
        elif i in ['GlowingGreenGoo','CandlelitStoneGargoyle','CandlelitMossyStoneGargoyle']:
            parent='BaseFloorDecoration' if i=='GlowingGreenGoo' else 'BaseStructure'
            custom.append(dict(type='PointLight',radius=3.4,energy=0.85,color=c['PointLight'].get('color','#FFAE6F')))
        elif g=='Barriers' or i=='UnderworldBarrier':parent='DreamFallSolidWall'
        elif g=='Dreams' and i.endswith('Bow'):parent='BaseBow'
        elif g=='Dreams' and i.endswith('Arrow'):
            parent='BaseArrow'
            custom.append(dict(type='Projectile',damage=dict(types={'Piercing':10,'Blunt':3 if 'Grasp' in i else 0})))
        elif i.endswith('Projectile'):
            parent='BaseBullet'
            kind='Caustic' if 'Acid' in i else 'Blunt' if 'Stone' in i else 'Shock'
            custom.append(dict(type='Projectile',damage=dict(types={kind:14})))
        elif i in ['WoodEmergenceTelegraph','ExhaledSmoke','GeyserPaintGlob','DreamInvocationBeam','DreamWhiteStag']:
            parent='BaseFloorDecoration'
            custom.append(dict(type='TimedDespawn',lifetime=4))
        elif i in ['DreamTalisman','GreaterDreamTalisman']:
            parent='BaseItem'
            actions=['DreamFallUndineJauntAction','DreamFallUndineBoltAction','DreamFallDreamVisionUpAction','DreamFallDreamVisionDownAction','DreamFallDreamVisionReturnAction']
            if i.startswith('Greater'): actions+=['DreamFallUndineArcAction','DreamFallDreamSanctuaryAction','DreamFallDreamBowAction']
            custom.extend([dict(type='ActionGrant',actions=actions),dict(type='ItemActionGrant')])
        elif g=='Banks':
            parent='BaseStructure'
            custom.append(dict(type='DreamFallVault'))
        elif i in ['FloorLever','WallLever','BookcaseLever','GateWinch','MechanismPressurePlate']:
            parent='DreamFallPressurePlate' if i=='MechanismPressurePlate' else 'BaseFloorDecoration'
            custom.append(dict(type='DreamFallLever'))
        elif i=='FloorHatch':parent='DreamFallStairs'
        elif g=='Rituals' and i.startswith('CultSigil'):parent='BaseFloorDecoration'
        elif g=='Smithing' and i.endswith('Eternal'):parent='DreamFallForge'
        elif g=='Trees' and ('Branch' in i or 'Canopy' in i):
            parent='BaseFloorDecoration'
            spr['drawdepth']='Overdoors'
            state=icon.get('state') if icon.get('state') in valid else state
        elif g=='Foraging' and i.startswith('WildFlora'):
            parent='DreamFallGroundCover'
            custom.append(dict(type='DreamFallPlant',produce='FoodPoppy' if 'Poppy' in i else 'FoodAloe',regrow=120))
        elif g=='Barriers' and 'Barricade' in i:parent='Railing'
        elif g=='Flora' and 'ForestLog' in i:parent='BaseRock'
        elif g=='Soil' and i in ['DisturbedEarth','HuntingTrail','HuntingFootprints','HuntingQuarrySilhouette']:parent='BaseFloorDecoration'
        elif g=='Soil' and i in ['Snowball','DirtClod']:parent='BaseItem'
        elif i in ['Easel','ArchitectBlueprintMarker']:parent='BaseStructureDynamic'
        elif i in ['MineCart','WoodenHandcart']:parent='DreamFallCart'
        elif i in ['RancidWell','DirtyWaterWashbin']:parent='DreamFallDirtyWater'
        elif i in stations:
            parent='BaseFloorDecoration' if g=='Rituals' else 'BaseStructure'
            custom.append(dict(type='DreamFallWorkshop',recipes=stations[i]))
        elif g=='Stairs' and i.startswith('Decorative'):parent='BaseFloorDecoration'
        elif g=='Water' and i in ['Well','WaterBarrel','StoneWaterFountain','WaterFilledWashbin']:parent='DreamFallWaterSource'
        elif g=='Water' and i in ['WaterBarrelEmpty','WoodenWashbin']:parent='StorageTank'
        elif (g=='Traps' and 'Trap' in c) or i in ['MappedLava','MappedAcid']:
            parent='DreamFallPressurePlate'
            kind,amount=next(((k,v) for tag,k,v in [('Lava','Heat',100),('Acid','Caustic',20),('Shock','Shock',20),('Saw','Slash',25),('Stone','Blunt',30),('Rock','Blunt',30),('Curse','Caustic',10),('Bomb','Heat',35)] if tag in i),('Piercing',20))
            custom.append(dict(type='DreamFallHazard',kind=kind,amount=amount,cooldown=float(c.get('Trap',{}).get('cooldown',0))))
        elif g=='Water' and ('Water' in i or 'Ice' in i) and not any(x in i for x in ['Washbin','Barrel','Fountain']):
            parent='DreamFallContactSurface'
            speed=0.4 if 'Deep' in i or 'Abyss' in i else 0.7
            custom.append(dict(type='SpeedModifierContacts',walkSpeedModifier=speed,sprintSpeedModifier=speed))
        elif g in ['Foraging','Fungi'] and ('Forageable' in c or g=='Fungi'):
            parent='DreamFallGroundCover'
            forage=c.get('Forageable',{})
            produce='FoodMushroom' if g=='Fungi' else 'FoodPumpkin' if 'Pumpkin' in i else 'FoodBerries' if 'Bush' in i or 'Hedge' in i else 'FoodPoppy' if 'Poppy' in i else 'FoodAloe'
            custom.append(dict(type='DreamFallPlant',produce=produce,regrow=0 if forage.get('deleteWhenEmpty')=='true' else float(forage.get('replenish',180))))
        elif g=='Lighting' and i.startswith(('RusticHearth','RusticOven','RusticStoneFire','RusticSmoker')):parent='DreamFallHearth'
        elif g=='Furniture' and 'Bed' in i:parent='Bed'
        elif g=='Furniture' and 'Table' in i:parent='DreamFallTableBase'
        elif g=='Stairs' and ('Ladder' in i or 'Stair' in i) and 'Decorative' not in i:parent='DreamFallStairs'
        elif i in ['SmithingForge','Smelter','GreatFurnace']:parent='DreamFallForge'
        elif i in ['WallLogFireplace','Campfire','StoneFireplace']:parent='DreamFallHearth'
        elif g=='Minerals' and i in ['IronOreBoulder','CoalBoulder']:parent='IronRockIron' if 'Iron' in i else 'IronRockCoal'
        elif g=='Lighting' and 'PointLight' in c:
            parent='BaseFloorDecoration'
            light=c['PointLight']
            custom.append(dict(type='PointLight',radius=float(light.get('radius',4)),energy=float(light.get('energy',1)),color=light.get('color','#ffbf70')))
        elif g=='Trees' and not any(part in i for part in ('Branch','Canopy','Stump')):parent='BaseTree'
        elif g=='Rocks' or (g=='Decoration' and 'Boulder' in i):parent='BaseRock'
        elif g=='GroundCover':parent='DreamFallGroundCover'
        elif g in ['Decoration','Textiles','Flags'] and not set(c).intersection(['Storage','ContainerContainer','Door','EntityStorage','PointLight','Interactable']):
            parent='BaseStructure' if 'Fixtures' in c else 'BaseFloorDecoration'
        else:return
        spr['layers']=[dict(state=state)]
        if i=='RusticCurtain':spr['layers'][0]['map']=['enum.DoorVisualLayers.Base']
        if g=='Flags' and 'flag' in valid:spr['layers'].append(dict(state='flag'))
        if parent in ['Railing','HydroponicsSoil']:
            spr.pop('layers')
            spr['state']=state
        if 'offset' in s:spr['offset']=s['offset']
        if 'noRot' in s:spr['noRot']=s['noRot']=='true'
    return dict(type='entity',id='DreamFall'+i,parent=parent,name=words(i),components=[spr,dict(type='Icon',sprite=path(src),state=state)]+custom)
ores=[]
for ore,file,state in [('CinnabarChunk','cinnabar','orecinnabar'),('ElementalMote','elemental_mote','mote'),('TinOreChunk','ores','oretin1'),('CopperOreChunk','ores','orecop1'),('StoneChip','natural_stone','stone1'),('StoneBlock','masonry','stoneblock')]:
    p=pathlib.Path('Objects/Mining')/(file+'.rsic')
    (art/p).parent.mkdir(exist_ok=True,parents=True)
    shutil.copy2(root/'Textures'/prefix/p,art/p)
    ores.append(dict(type='entity',parent='BaseItem',id='DreamFall'+ore,name=words(ore),components=[
        dict(type='Sprite',sprite='_DreamFall/Objects/Mining/'+file+'.rsi',state=state)]))
emit(out/'Objects/minerals.yml',ores)
coins=[]
for kind in ['copper','silver','gold']:
    f=pathlib.Path('Objects/Economy')/('coins_'+kind+'.rsic')
    (art/f).parent.mkdir(exist_ok=True,parents=True)
    shutil.copy2(root/'Textures'/prefix/f,art/f)
    coins.append(dict(type='entity',id='DreamFall'+kind.title(),parent='BaseItem',name=kind+' coin',
        components=[dict(type='Sprite',sprite='_DreamFall/'+f.with_suffix('.rsi').as_posix(),state='heads'),dict(type='Item',size='Tiny')]))
emit(out/'Objects/coins.yml',coins)
extra={}
def define(i,parent,components):
    extra[i]=dict(type='entity',id='DreamFall'+i,name=words(i),parent=parent,components=components)
for a in ['Strength','Fortune','Perception','Intelligence','Stealth','Speed']:
    status='Pylon'+a+'Status'
    if a=='Speed':
        define(status,'StatusEffectSpeed',[dict(type='MovementModStatusEffect',walkSpeedModifier=1.15,sprintSpeedModifier=1.15)])
    else: define(status,'MobStatusEffectBase',[dict(type='ExaminableStatusEffect',messageId='dreamfall-aura')])
    if 'DreamSeed'+a in ss:
        define('DreamSeed'+a,'BaseItem',[dict(type='Sprite',sprite='_DreamFall/Objects/DunWorld/DreamSeed.rsi',state=states(prefix+'/Objects/DunWorld/DreamSeed.rsi')[0],color=resolve('DreamSeed'+a).get('Sprite',{}).get('color','#FFFFFF')),
            dict(type='DreamFallSeedItem',effect='DreamFall'+status)])
for i,speed in [('DreamWaterloggedStatus',0.65),('AcidBurnStatus',0.75),('GraveRobberyStatus',0.9)]:
    define(i,'StatusEffectSpeed',[dict(type='MovementModStatusEffect',walkSpeedModifier=speed,sprintSpeedModifier=speed)])
for i in ['HouseKey','SewerRoomKey','BathhouseRoomKey']:
    define(i,'BaseItem',[dict(type='Sprite',sprite='_DreamFall/Objects/keys.rsi',state='brownkey'),
        dict(type='DreamFallKey',code={'HouseKey':'house','SewerRoomKey':'sewer','BathhouseRoomKey':'bathhouse'}[i])])
for i in ['RandomForageHerbSpawner','RandomCorpseFungusSpawner']:
    options=['DreamFallForageMentha','DreamFallForageAtropa','DreamFallWildPumpkinPatch'] if 'Herb' in i else ['DreamFallCorpseFungus']
    define(i,'MarkerBase',[dict(type='RandomSpawner',prototypes=options)])
define('AbyssalParchment','Paper',[dict(type='Paper',content='Follow the stone road to the northern well.')])
for ability,mode in [('DreamVisionUpAction','above'),('DreamVisionDownAction','below'),('DreamFloodAction','flood'),('DreamVisionReturnAction','return')]:
    define(ability,'BaseAction',[dict(type='Action',useDelay=1),dict(type='Sprite',sprite='_DreamFall/Effects/DreamVisionEye.rsi',layers=[dict(state='eye')]),dict(type='InstantAction',event=dict(VISION=mode))])
define('FellowshipAction','ActionForceWall',[dict(type='InstantAction',event=dict(SUMMON='FoodBreadPlain')),dict(type='Action',useDelay=180)])
define('UndineSpirit','MobHuman',[dict(type='Pacified'),dict(type='ActionGrant',actions=['DreamFallUndineJauntAction','DreamFallDreamFloodAction','DreamFallDreamVisionReturnAction'])])
define('BrokenAncientLight','BaseStructure',[dict(type='Sprite',sprite='Structures/Wallmounts/Lighting/light-small.rsi',state='broken')])
define('Throat','BaseStructure',[dict(type='Sprite',sprite='_DreamFall/Structures/DunWorldStubs/roguetown_misc_machines.rsi',state='jawbank'),dict(type='DreamFallVault')])
define('UndineJauntAction','ActionBlink',[dict(type='Action',useDelay=12)])
define('DreamSanctuaryAction','ActionForceWall',[dict(type='Action',useDelay=22)])
for i in ['UndineArc','UndineBolt']:
    define(i+'Action','ActionFireball',[dict(type='WorldTargetAction',event=dict(SHOT='DreamFall'+i+'Projectile'))])
define('DreamBowAction','ActionForceWall',[dict(type='InstantAction',event=dict(SUMMON='DreamFallDreamShardBow')),dict(type='Action',useDelay=60)])
keys={}
(art/'Objects').mkdir(exist_ok=True)
shutil.copy2(root/'Textures'/prefix/'Objects/Tools/keys.rsic',art/'Objects/keys.rsic')
for i,(t,g) in ss.items():
    if t.get('abstract')=='true':continue
    c=resolve(i)
    ent=adapt(i,g,c)
    if i in extra:
        ent=extra[i]
    if g=='Locks':
        lock=c['KeyLock']
        code=lock.get('lockId','')
        parent=t['parent'] if isinstance(t['parent'],str) else t['parent'][0]
        ent=dict(type='entity',id='DreamFall'+i,parent='DreamFall'+parent,name=words(i),components=[
            dict(type='DreamFallLock',code=code,locked=lock.get('locked','true')=='true',
                 master=lock.get('acceptsSkeletonKey','true')=='true')])
        if code:keys[code]='DreamFallKey'+''.join(p.capitalize() for p in re.findall('[a-zA-Z0-9]+',code))
    if ent:
        for comp in ent['components']:
            sprite=comp.get('sprite','')
            if not sprite.startswith(('_DreamFall/Objects/','_DreamFall/RealmColors/','_DreamFall/Effects/','_DreamFall/Martyr/')):continue
            if sprite=='_DreamFall/Objects/keys.rsi':continue
            rel=pathlib.Path(sprite.removeprefix('_DreamFall/')).with_suffix('.rsic')
            (art/rel).parent.mkdir(parents=True,exist_ok=True)
            shutil.copy2(root/'Textures'/prefix/rel,art/rel)
        groups[g].append(ent)
    rows.append([g,i,ent['id'] if ent else '',ent['parent'] if ent else '',','.join(sorted(c))])
keys['*']='DreamFallSkeletonKey'
assert len(keys)==len(set(keys.values()))
emit(out/'Objects/keys.yml',[dict(type='entity',parent='BaseItem',id=k,name=('skeleton' if code=='*' else code.replace('_',' '))+' key',
    components=[dict(type='Sprite',sprite='_DreamFall/Objects/keys.rsi',state='bosskey' if code=='*' else 'brownkey'),
    dict(type='Item',size='Tiny'),dict(type='DreamFallKey',code=code)]) for code,k in sorted(keys.items())])
for g,items in groups.items():
    f=out/('Structures/World/'+g.lower()+'.yml')
    emit(f,items)
    if g in ['Dreams','Decoration']:
        f.write_text(f.read_text().replace('event:\n      VISION:', 'event: !type:DreamFallSurveyEvent\n      mode:').replace('event:\n      SHOT:', 'event: !type:ProjectileSpellEvent\n      prototype:').replace('event:\n      SUMMON:', 'event: !type:InstantSpawnSpellEvent\n      prototype:'),encoding='utf8')
    if g=='Minerals':
        f.write_text(f.read_text().replace('trigger:\n        DAMAGE:', 'trigger: !type:DamageTrigger\n        damage:').replace('- SPAWN:', '- !type:SpawnEntitiesBehavior\n        spawn:').replace('- ACTS:', '- !type:DoActsBehavior\n        acts:'),encoding='utf8')
    if g=='Walls':
        f.write_text(f.read_text().replace('- mask:', '- !type:CornerSpriteSmoothing\n      mask:'),encoding='utf8')
with open('Tools/DreamFall/world.csv','w',newline='',encoding='utf8') as f:
    w=csv.writer(f)
    w.writerow(['group','source','target','behaviorBase','sourceComponentsOrExtraTileFields'])
    w.writerows(rows)
print(len(defs),len(ss),{g:len(l) for g,l in groups.items()})
