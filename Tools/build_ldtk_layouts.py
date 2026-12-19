"""Author two deterministic layouts and gameplay fields in the existing LDtk level."""
import copy, json, uuid
from pathlib import Path
p=Path(__file__).resolve().parents[1]/'Assets/_SacredDrum/03_Levels/Level01_CanhDong/LevelDesign/LDtkPrototype/Prototype_LDtk_Import.ldtk'
j=json.loads(p.read_text());level=j['levels'][0];layers=level['layerInstances']
# Idempotent: keep the original authored layers and stable IDs on later runs.
added=['ShiftWalls','ShiftPaths','ShiftCollision','ShiftTrees']
old={l['__identifier']:l for l in layers if l['__identifier'] in added}
j['defs']['layers']=[l for l in j['defs']['layers'] if l['identifier'] not in added]
layers[:]=[l for l in layers if l['__identifier'] not in added]
uid=j['nextUid']
def alloc():
 global uid
 uid+=1;return uid
base={l['__identifier']:l for l in layers}
collision=base['Collision']['intGridCsv']; b=collision.copy()
# Close old gates and open three different gates, outside the purple room.
for row,start in [(27,26),(18,10),(9,32)]:
 for x in range(1,47):b[row*48+x]=0 if start<=x<start+3 else 2
route=[(5,32),(10,32),(10,28),(27,28),(27,26),(27,23),(11,23),(11,17),(11,14),(33,14),(33,8),(33,5),(41,5)]
paths=set()
def add_road(points, cells, grid):
 for (ax,ay),(bx,by) in zip(points,points[1:]):
  assert ax==bx or ay==by, 'Road segments must be axis aligned'
  for y in range(min(ay,by),max(ay,by)+1):
   for x in range(min(ax,bx),max(ax,bx)+1):
    for dy in (-1,0,1):
     for dx in (-1,0,1):
      xx,yy=x+dx,y+dy
      if not (0<xx<47 and 0<yy<35):continue
      if grid[yy*48+xx]!=0:continue
      cells.add((xx,yy))
# Main route plus permanent branches to every fixed checkpoint/lantern.
# Keeping these anchors on a road prevents floating landmarks after a shift.
for road in [route,[(11,23),(37,23),(37,19)],[(24,23),(24,19)],[(11,14),(15,14),(15,10)]]:
 add_road(road,paths,b)
# Preserve the entire upper room/path exactly.
for y in range(9):
 for x in range(37,48):b[y*48+x]=collision[y*48+x]
oldtrees={tuple(t['px']):t for t in base['DeadTrees']['gridTiles']}
newtrees=[]
for px,tile in oldtrees.items():
 if (px[0],px[1]+16) in oldtrees:continue
 x,y=px[0]//16,px[1]//16
 if y not in (9,18,27) and b[y*48+x]==2:b[y*48+x]=0
 candidates=[(46-x,y)]+[(46-x+dx,y+dy) for dy in (0,-1,1) for dx in (-2,2,-3,3)]
 if x>=37 and y<9:candidates=[(x,y)]
 target=next(((xx,yy) for xx,yy in candidates if 1<xx<46 and 1<yy<34 and yy not in (9,18,27) and (xx,yy) not in paths and b[yy*48+xx]!=1 and (not (xx>=37 and yy<9) or (x>=37 and y<9 and (xx,yy)==(x,y)))),None)
 if target is None:continue
 xx,yy=target;b[yy*48+xx]=2
 for dy in (-1,0):
  source=oldtrees.get((px[0],px[1]+dy*16))
  if source:
   t=copy.deepcopy(source);t['px']=[xx*16,(yy+dy)*16];newtrees.append(t)

def newlayer(name,source):
 src=copy.deepcopy(base[source]);definition=copy.deepcopy(next(d for d in j['defs']['layers'] if d['identifier']==source))
 layeruid=old.get(name,{}).get('layerDefUid') or alloc()
 definition.update(identifier=name,uid=layeruid,doc='Layout B of timed LevelCycle. Toggle together with its collision, props and patrols.')
 if name=='ShiftCollision':
  for v in definition['intGridValues']:v['identifier']='Shift'+v['identifier']
 src.update(__identifier=name,layerDefUid=layeruid,iid=old.get(name,{}).get('iid',str(uuid.uuid4())))
 j['defs']['layers'].insert(1,definition);layers.insert(1,src);return src
c=newlayer('ShiftCollision','Collision');c['intGridCsv']=b
w=newlayer('ShiftWalls','ThornWalls');tile=copy.deepcopy(base['ThornWalls']['gridTiles'][5]);w['gridTiles']=[]
# Every structural/obstacle cell has a visible tile. Trees cover their own trunk tiles.
treecells={tuple(t['px']) for t in newtrees}
for y in range(36):
 for x in range(48):
  if b[y*48+x]!=2 or (x*16,y*16) in treecells:continue
  t=copy.deepcopy(tile);t['px']=[x*16,y*16];t['d']=[y*48+x];w['gridTiles'].append(t)
a=newlayer('ShiftPaths','Dirt_Path');sample=copy.deepcopy(base['Dirt_Path']['gridTiles'][4]);a['gridTiles']=[]
for x,y in sorted(paths):
 if b[y*48+x]==1:continue
 t=copy.deepcopy(sample);t.update(px=[x*16,y*16],d=[y*48+x]);a['gridTiles'].append(t)
# The top section uses the unchanged original path.
for t in base['Dirt_Path']['gridTiles']:
 if (t['px'][1]<7*16 or (t['px'][0]>=37*16 and t['px'][1]<9*16)) and tuple(t['px']) not in {tuple(v['px']) for v in a['gridTiles']}:a['gridTiles'].append(copy.deepcopy(t))
newlayer('ShiftTrees','DeadTrees')['gridTiles']=newtrees
original_paths={tuple(v//16 for v in t['px']) for t in base['Dirt_Path']['gridTiles']}
original_added=set()
for road in [[(7,20),(7,23),(10,23)],[(24,23),(24,19)]]:add_road(road,original_added,collision)
for x,y in sorted(original_added-original_paths):
 t=copy.deepcopy(sample);t.update(px=[x*16,y*16],d=[y*48+x]);base['Dirt_Path']['gridTiles'].append(t)


def field(name,kind,array=False):
 return dict(identifier=name,uid=alloc(),type=('Array<'+kind+'>' if array else kind),isArray=array,canBeNull=False,arrayMinLength=None,arrayMaxLength=None,editorDisplayMode='NameAndValue',editorDisplayScale=1,editorDisplayPos='Above',editorLinkStyle='ZigZag',editorDisplayColor=None,editorAlwaysShow=True,editorShowInWorld=True,editorCutLongValues=False,editorTextSuffix=None,editorTextPrefix=None,useForSmartColor=False,exportToToc=False,searchable=False,min=None,max=None,regex=None,acceptFileTypes=None,defaultOverride=None,textLanguageMode=None,symmetricalRef=False,autoChainRef=False,allowOutOfLevelRef=True,allowedRefs='Any',allowedRefsEntityUid=None,allowedRefTags=[],tilesetUid=None,enumKeyType=None)
def inst(d,value):return dict(__identifier=d['identifier'],__type=d['type'],__value=value,__tile=None,defUid=d['uid'],realEditorValues=[])
for n,v in [('shiftPeriod',90.0),('shiftWarning',5.0),('fireActive',2.5),('fireRest',3.0),('fireWarning',1.0)]:
 d=next((d for d in j['defs']['levelFields'] if d['identifier']==n),None)
 if d is None:d=field(n,'Float');j['defs']['levelFields'].append(d)
 level['fieldInstances']=[f for f in level['fieldInstances'] if f['__identifier']!=n]+[inst(d,v)]
# One reusable LDtk entity defines all hazards and bushes using custom fields.
ed=next((e for e in j['defs']['entities'] if e['identifier']=='LayoutItem'),None)
if ed is None:
 ed=copy.deepcopy(j['defs']['entities'][1]);ed.update(identifier='LayoutItem',uid=alloc(),tags=['LevelCycle'],doc='Authored hazard or bush. Fields are read by LDtkLayoutSetup.',color='#E9A34B',fieldDefs=[])
 for n,t in [('kind','String'),('layout','Int'),('linkedSwitchId','String'),('length','Float'),('facing','String'),('triggerRadius','Float')]:ed['fieldDefs'].append(field(n,t))
 j['defs']['entities'].append(ed)
entities=base['Entities']['entityInstances'];entities[:]=[e for e in entities if e['__identifier']!='LayoutItem']
def item(kind,layout,x,y,length=0):
 e=copy.deepcopy(entities[1]);e.update(__identifier='LayoutItem',__grid=[x,y],px=[x*16+8,y*16+8],__worldX=x*16+8,__worldY=y*16+8,defUid=ed['uid'],iid=str(uuid.uuid5(uuid.NAMESPACE_URL,f'SacredDrum/layout{layout}/{kind}/{x}/{y}')),__tags=['LevelCycle'],__smartColor='#E9A34B')
 values=dict(kind=kind,layout=layout,linkedSwitchId='LevelCycle',length=float(length),facing='Right',triggerRadius=.4)
 e['fieldInstances']=[inst(d,values[d['identifier']]) for d in ed['fieldDefs']];entities.append(e)
for phase,gates in [(0,[(8,27),(35,18),(13,9)]),(1,[(25,27),(9,18),(31,9)])]:
 for x,y in gates:item('Fire',phase,x,y,3)
 for kind,x,y in ([('Spikes',10,30),('Saw',27,23),('Bush',7,32),('Bush',22,23),('Bush',20,14)] if phase==0 else [('Spikes',15,28),('Saw',20,23),('Bush',10,29),('Bush',18,23),('Bush',26,14)]):item(kind,phase,x,y)
scaredef=next(e for e in j['defs']['entities'] if e['identifier']=='Scarecrow');scaredef['doc']='Physical scarecrow. Patrol routes follow the two LDtk layouts.';scaredef['tags']=['Enemy']
for n in ['patrolA','patrolB']:
 if not any(d['identifier']==n for d in scaredef['fieldDefs']):scaredef['fieldDefs'].append(field(n,'Point',True))
routes=[([(10,30),(10,28)],[(25,28),(27,30)]), ([(7,32),(10,32)],[(12,29),(16,29)]), ([(17,23),(21,23)],[(12,23),(16,23)]), ([(27,23),(31,23)],[(24,24),(27,23)]), ([(28,14),(32,14)],[(31,13),(33,11)])]
scares=[e for e in entities if e['__identifier']=='Scarecrow']
for index,(e,(ra,rb)) in enumerate(zip(scares,routes)):
 x,y=ra[0];e.update(px=[x*16+8,y*16+8],__grid=[x,y],__worldX=x*16+8,__worldY=y*16+8)
 e['__tags']=['Enemy'];e['fieldInstances']=[inst(d,[dict(cx=x,cy=y) for x,y in (ra if d['identifier']=='patrolA' else rb)]) for d in scaredef['fieldDefs']]
# LDtk stores both a human-readable __type and its internal F_ kind.
allfields=j['defs']['levelFields']+[d for e in j['defs']['entities'] for d in e['fieldDefs']]
for d in allfields:
 kind=d.get('__type',d['type']).replace('Array<','').replace('>','').replace('F_','')
 d['__type']='Array<'+kind+'>' if d['isArray'] else kind
 d['type']='F_'+kind
 d['doc']=d.get('doc')
lookup={d['uid']:d for d in allfields}
for f in level['fieldInstances']+[f for e in entities for f in e['fieldInstances']]:
 f['__type']=lookup[f['defUid']]['__type']
j['nextUid']=uid+1

# Flood-fill both authored layouts, including water. Verify key destinations and safe room.
from collections import deque
for label,grid in [('A',collision),('B',b)]:
 seen={(5,32)};q=deque(seen)
 while q:
  x,y=q.popleft()
  for dx,dy in [(1,0),(-1,0),(0,1),(0,-1)]:
   v=(x+dx,y+dy)
   if 0<=v[0]<48 and 0<=v[1]<36 and grid[v[1]*48+v[0]]!=2 and v not in seen:seen.add(v);q.append(v)
 for goal in [(37,19),(15,10),(41,5),(44,5)]:assert goal in seen,(label,'unreachable',goal)
 print(label,'reachable cells',len(seen),'all lamps, exit and fragment reachable')
assert all(b[y*48+x]==collision[y*48+x] for y in range(9) for x in range(37,48))
print('Purple room unchanged.')

# Test rendered roads as well as open ground: old checks missed visual dead ends.
for road_name,grid_name in [('Dirt_Path','Collision'),('ShiftPaths','ShiftCollision')]:
 road=next(l for l in layers if l['__identifier']==road_name)
 grid=next(l for l in layers if l['__identifier']==grid_name)['intGridCsv']
 cells={tuple(v//16 for v in t['px']) for t in road['gridTiles']}
 walk={v for v in cells if grid[v[1]*48+v[0]]==0}
 assert cells==walk,(road_name,'road on solid/water')
 seen={(5,32)};q=deque(seen)
 while q:
  x,y=q.popleft()
  for v in [(x+1,y),(x-1,y),(x,y+1),(x,y-1)]:
   if v in walk and v not in seen:seen.add(v);q.append(v)
 assert seen==walk,(road_name,'disconnected road',len(walk-seen))
 for goal in [(37,19),(24,19),(15,10),(41,5)]:assert goal in seen,(road_name,'landmark off road',goal)
 print(road_name,len(walk),'connected road tiles; all fixed landmarks on road')
p.write_text(json.dumps(j,ensure_ascii=False,indent=2)+'\n')
print('Validated LDtk layouts saved.')
