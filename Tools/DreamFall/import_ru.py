"""Import matched Russian names and UI messages. Report untranslated DreamFall entries."""
from pathlib import Path
import re,sys,csv,yaml
source=Path(sys.argv[1])
ru=source/'Locale/ru-RU'
pack=next(d.name for d in (source/'Prototypes').glob('_*') if (d/'Tiles/__merged.yml').exists())
target=Path('Resources/Locale/ru-RU/_DreamFall')
protos=Path('Resources/Prototypes/_DreamFall')
def messages(path,skip=''):
    for file in sorted(path.rglob('*.ftl')):
        if not file.is_file() or file.name==skip:continue
        text=file.read_text(encoding='utf-8-sig')
        for key,value in re.findall(r'^([a-zA-Z][\w-]*)[ \t]*=[ \t]*([^\n]*(?:\n[ \t]+[^\n]+)*)',text,re.M):
            yield key,value.strip()
def records(folder):
    for file in folder.rglob('*.yml'):
        for doc in yaml.load_all(file.read_text(encoding='utf-8-sig'),Loader=yaml.CBaseLoader):
            yield from doc or []
def resolve(value):
    for _ in range(12):
        copy=re.sub(r'\{\s*(ent-[\w-]+)\s*\}',lambda m:lookup.get(m[1],m[0]).split('\n')[0],value)
        if value==copy:break
        value=copy
    return value.strip()
dest='catalog.ftl'
existing=dict(messages(target,dest))
lookup=dict(messages(ru/'prototypes'))
lookup.update(messages(ru/pack))
values={}
missing=[]
def add(key,text):
    if key in existing:return
    text=resolve(text)
    if re.search(r'[{}]',text): text=text.split('\n')[0]
    if pack[1:].lower() in text.lower():
        text=re.sub(pack[1:],'Эшфорда',text.split('\n')[0],flags=re.I)
    if key.startswith("tiles-dreamfall-floor") and not text:
        match=re.fullmatch(r'tiles-dreamfall-floor(wood|green)shingleroof(corner)?([a-z]+)winter',key)
        if match:
            side=match[3].replace('south','юг ').replace('north','север ').replace('east','восток').replace('west','запад').strip().replace(' ','-').replace('юг-','юго-').replace('север-','северо-')
            text=('Деревянная' if match[1]=='wood' else 'Зелёная')+' крыша под снегом, '+('угол, ' if match[2] else '')+side
    if not re.search('[а-яА-ЯёЁ]',text) or '{' in text or '}' in text or pack[1:].lower() in text.lower():
        missing.append((key,text))
        return
    values[key]=text
tiles={x['id']:x.get('name','') for x in records(source/'Prototypes'/pack/'Tiles') if x.get('type')=='tile'}
original={row['target']:row['source'] for row in csv.DictReader(Path('Tools/DreamFall/world.csv').open(encoding='utf8'))}
for x in records(protos):
    if x.get('type')=='tile':
        add(x['name'],lookup.get(tiles.get(original.get(x['id']),''),''))
    if x.get('type')!='entity' or x.get('abstract')=='true':continue
    id=x['id']
    if id.startswith(('AppearanceDreamFall','OrganDreamFall')):continue
    if 'ent-'+id in existing:continue
    if id.startswith('MobDreamFall'):
        values['ent-'+id]=existing['dreamfall-species-'+id[12:].lower()].lower()
        continue
    name=original.get(id,id.removeprefix('DreamFallGear').removeprefix('DreamFall'))
    if id.startswith('DreamFallKey') and name.startswith('Key'):
        values['ent-'+id]='Ключ с клеймом «'+name[3:]+'»'
        continue
    add('ent-'+id,lookup.get('ent-'+name,''))
english=dict(messages(Path('Resources/Locale/en-US')))
def args(v):return set(re.findall(r'\$[\w-]+',v))
for folder in ['lobby','character-appearance','character-info','job','HUD','inventory','late-join','chat','ui','markings','hands','interaction','preferences','context-menu','examine','verbs','controls','options','user-interface','traits','body','damage','clothing','storage','actions','alerts','movement','health','weapons','melee','combat-mode','keybinds']:
    for key,v in messages(ru/folder):
        if key not in english or key in existing or key in values:continue
        if pack[1:].lower() in v.lower() or not v or args(v)!=args(english[key]):continue
        if re.search(r'\b[A-Z_]{2,}\(|\{\s*[-\w]+|\.desc\s*=|\.suffix\s*=',v):continue
        if v.count('{')!=v.count('}'):continue
        values[key]=v
values.update({'humanoid-profile-editor-jobs-tab':'Профессии','ui-lobby-ahelp-button':'Помощь','ui-lobby-server-info-block':'Эшфорд','lobby-character-preview-panel-character-setup-button':'Персонализация'})
(target/dest).write_text(''.join(k+' = '+v+'\n' for k,v in sorted(values.items())),encoding='utf8')
print('Russian entries',len(values),'missing',len(missing))
for k,v in missing: print(k,v[:60])
if missing: raise SystemExit(1)
