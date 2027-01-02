from pathlib import Path as P
import re,json
def read(p):return P(p).read_text(encoding='utf-8-sig')
def put(f,s):
 p=P(f);p.parent.mkdir(parents=True,exist_ok=True);p.write_text(s,encoding='utf8')
def edit(p,a,b):
 s=read(p);assert a in s,a;put(p,s.replace(a,b))

import sys
v=P(sys.argv[1])
jobs=v/'code/modules/jobs/job_types'
assert jobs.is_dir()
root=P(__file__).resolve().parents[2]
J={}
for p in jobs.rglob('*.dm'):
 for b in re.split(r'(?m)(?=^/)',read(p)):
  m=re.match(r'/datum/job/([\w/]+)[ \t]*\n',b)
  if m and re.search(r'(?m)^\s*title\s*=',b):J[m[1]]=(b,p)

titles={}
for p in (v/'code/__DEFINES').rglob('*.dm'):
 titles.update(re.findall(r'(?m)^#define (JOB_\w+)[ \t]+"([^"]+)"',read(p)))
def field(b,name,default=''):
 match=re.search(r'(?m)^[ \t]*'+name+r'[ \t]*=[ \t]*([^,\n\t ]+)',b)
 return match[1] if match else default

def modifier(stats,key):
 # Use the midpoint for random ranges so the selection UI shows the spawn value.
 span=re.search(key+r'\s*=\s*list\((-?\d+),\s*(-?\d+)\)',stats)
 if span:
  return (int(span[1])+int(span[2]))//2
 return int(field(stats,key,'0'))

resources=root/'Resources'
protos=resources/'Prototypes/_DreamFall'
items={b.split('  id: DreamFallGear')[1].splitlines()[0]:b for p in (protos/'Inventory').rglob('*.yml') for b in read(p).split('- type: entity\n') if '  id: DreamFallGear' in b}
# Keep the source flag order. Local Ashford jobs share the closest profession group.
departments = {
 'NOBLEMEN': ('Знать и двор', 'Nobility and court', 'C59B52', []),
 'GARRISON': ('Гарнизон', 'Garrison', 'B95D4C', ['DreamFallWarden']),
 'CHURCHMEN': ('Духовенство', 'Clergy', 'D6C8A5', []),
 'SERFS': ('Городские служители', 'Serfs', '86A289', ['DreamFallSmith', 'DreamFallHealer']),
 'PEASANTS': ('Простолюдины', 'Peasants', 'BB976F', ['DreamFallSettler']),
 'APPRENTICES': ('Ученики', 'Apprentices', '9BADBF', []),
 'YOUNGFOLK': ('Молодёжь', 'Youngfolk', 'A0BB77', []),
 'OUTSIDERS': ('Чужеземцы', 'Outsiders', 'AA89B4', []),
 'COMPANY': ('Торговая компания', 'Company', 'DAAC70', []),
 'INQUISITION': ('Инквизиция', 'Inquisition', 'C87788', []),
 'GALLOWBAND': ('Лесное братство', 'Gallowband', '829567', []),
}
roles=[]
limits=[]
data=[]
training=[]
defaults={'guardsman':'garrison/footman','gatemaster':'gatemaster/bow','royalknight':'royalknight/longsword','squire':'squire/footman','prince':'heir/daring','town_elder':'town_elder/mayor','archivist':'chronicler','consort':'highborn','forestguard_classic':'forestguard_classic/infantry','men_at_arms':'menatarms/footman','orphan':'advclass/orphanadv/bbrat'}
# These jobs select a subclass on joining. Use one matching the initial loadout.
specializations={
 'adept':'adept/rthief', 'adventurer':'combat/sfighter', 'inquisitor':'puritan/ordinator',
 'mercenary':'mercenary/kern', 'orthodoxist':'sacrestant/confessor', 'pilgrim':'pilgrim/holy_pilgrim',
}
def profile(path,sheet):
 return next((block for block in re.split(r'(?m)(?=^/)',read(path)) if block.split('\n')[0].strip()==sheet),'')

ru=[]
en=[]
seen=set()
for line in read(P(__file__).with_name('professions.txt')).splitlines():
 k,name,shirt,hands,*armor=line.split('|')
 b,p=J[k]
 assert '/' not in k and 'JOB_NEW_PLAYER_JOINABLE' in b and k not in seen,k
 seen.add(k)
 total=int(field(b,'total_positions'))
 start=int(field(b,'spawn_positions'))
 job='DreamFall'+''.join(word.capitalize() for word in k.split('_'))
 loc='df-job-'+k.replace('_','-')
 title=titles.get(field(b,'title'),k.replace('_',' ').title())
 sheet=field(b,'attribute_sheet','/datum/attribute_holder/sheet/job/'+k)
 stats=profile(p,sheet)
 if not stats and k in defaults:
  stats=profile(p,'/datum/attribute_holder/sheet/job/'+defaults[k])
 if not stats and k in specializations:
  subclass,path=J['advclass/'+specializations[k]]
  stats=profile(path,field(subclass,'attribute_sheet'))
  assert stats,k
 sheets=[stats]
 if k=='hunter':
  sheets.append(profile(p,sheet+'/bowandknife'))
 def stat(key):
  return 10+sum(modifier(part,'STAT_'+key) for part in sheets)
 strength,endurance,perception,intelligence,constitution,speed,fortune=map(stat,'STRENGTH ENDURANCE PERCEPTION INTELLIGENCE CONSTITUTION SPEED FORTUNE'.split())
 skills={}
 for part in sheets:
  for key,low,high in re.findall(r'/datum/attribute/skill/\w+/(\w+)\s*=\s*(?:list\()?(-?\d+)(?:,\s*(-?\d+)\))?',part):
   skills[key]=skills.get(key,0)+(int(low)+int(high or low))//2
 assert any(sheets) or k=='villager', k
 practice=min(25,max(skills.get(key,0) for key in 'swords axesmaces knives polearms wrestling unarmed'.split())//2)
 entries=', '.join(f'["{key}"] = {val}' for key,val in sorted(skills.items()) if val>0)
 training.append(f'        ["{job}"] = new({strength}, {endurance}, {practice}, {perception}, {intelligence}, {constitution}, {speed}, {fortune}, new() {{ {entries} }}),')
 if start or total:
  roles.append(job)
  departments[field(b,'department_flag')][3].append(job)
  limits.append(f'          {job}: [{start}, {total}]')
 equipment={'jumpsuit':'ClothingUniform'+shirt,'legs':'ClothingPantsCloth','shoes':'ClothingShoesLeatherBoots','back':'ClothingBackTravelSatchel'}
 if armor:
  equipment['outerClothing']=armor[0]
 for slot,i in equipment.items():
  assert '    - '+dict(jumpsuit='INNERCLOTHING',legs='LEGS',shoes='FEET',back='BACK',outerClothing='OUTERCLOTHING')[slot]+'\n' in items[i],i
 gear=''.join(f'    {slot}: DreamFallGear{i}\n' for slot,i in equipment.items())
 held=[]
 for item in hands.split():
  assert item.startswith('+') or item in items,item
  held.append(item[1:] if item.startswith('+') else 'DreamFallGear'+item)
 if held:
  gear+='  inhand: ['+', '.join(held)+']\n'
 if k in ('courtphys','feldsher','clinicapprentice'):
  kit=['RusticHemostat','RusticSurgicalScalpel','RusticSurgicalRetractor','RusticBoneForceps','RusticSurgicalSaw','RusticCauteryIron','BandageRollFull']
  if 'HealingNeedle' not in hands:
   kit.append('HealingNeedle')
  gear+='  storage:\n    back:\n'+''.join('    - DreamFallGear'+tool+'\n' for tool in kit)
 ru.extend([f'{loc} = {name}',f'{loc}-desc = {name}. Сила {strength}, выносливость {endurance}, навык ближнего боя {practice//5}/5.'])
 en.extend([f'{loc} = {title}',f'{loc}-desc = {title}. Strength {strength}, endurance {endurance}, melee skill {practice//5}/5.'])
 data.append(f"""- type: playTimeTracker
  id: Job{job}

- type: job
  id: {job}
  name: {loc}
  description: {loc}-desc
  playTimeTracker: Job{job}
  startingGear: {job}Gear
  icon: JobIconPassenger
  supervisors: dreamfall-community

- type: startingGear
  id: {job}Gear
  equipment:
{gear}""")
assert seen=={k for k,(b,p) in J.items() if '/' not in k and 'JOB_NEW_PLAYER_JOINABLE' in b}
sections=[]
for order,(flag,(russian,english,color,members)) in enumerate(departments.items()):
 loc='df-dept-'+flag.lower()
 ru.append(f'{loc} = {russian}')
 en.append(f'{loc} = {english}')
 sections.append(f"""- type: department
  id: DreamFall{flag.capitalize()}
  name: {loc}
  description: dreamfall-description
  weight: {len(departments)-order}
  color: "#{color}"
  ignoreForDepartmentFallback: true
  roles:
""" + ''.join(f'  - {member}\n' for member in members))
put(protos/'departments.yml','\n'.join(sections))
put(protos/'professions.yml','\n'.join(data))
for lang,lines in [('ru-RU',ru),('en-US',en)]:
 put(resources/'Locale'/lang/'_DreamFall/professions.ftl','\n'.join(lines)+'\n')
ash=protos/'ashford.yml'
s=read(ash)
s=re.sub(r'(          DreamFallSmith: \[2, 2\]\n)(?:          DreamFall\w+: .*\n)*',lambda m:m[1]+'\n'.join(limits)+'\n',s)
put(ash,s)
put(root/'Content.Server/_DreamFall/World/AshfordTraining.cs','''// Generated by Tools/DreamFall/import_professions.py
namespace Content.Server._DreamFall.World;

internal static class AshfordTraining
{
    internal sealed record Training(int Strength, int Endurance, int Practice, int Perception,
        int Intelligence, int Constitution, int Speed, int Fortune, Dictionary<string, int> Skills);

    internal static readonly Dictionary<string, Training> Roles = new()
    {
'''+'\n'.join(training)+'''
    };
}
''')
print(len(data),'roles,',len(roles),'enabled,',sum('new(10, 10, 0, 10, 10, 10, 10, 10, new() {  })' not in t for t in training),'non-default training')
