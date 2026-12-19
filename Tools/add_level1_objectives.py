"""Add stable Level 1 objective markers; preserve existing layouts and entity IDs."""
import copy
import json
import uuid
from pathlib import Path
from collections import deque

source = Path(__file__).resolve().parents[1] / 'Assets/_SacredDrum/03_Levels/Level01_CanhDong/LevelDesign/LDtkPrototype/Prototype_LDtk_Import.ldtk'
data = json.loads(source.read_text())
level = data['levels'][0]
layers = {layer['__identifier']: layer for layer in level['layerInstances']}
entities = layers['Entities']['entityInstances']
next_uid = data['nextUid']

def definition(name, color):
    global next_uid
    existing = next((e for e in data['defs']['entities'] if e['identifier'] == name), None)
    if existing:
        return existing
    result = copy.deepcopy(data['defs']['entities'][0])
    result.update(identifier=name, uid=next_uid, tags=['Level1Objective'], color=color,
                  doc='Permanent Level 1 marker, read by LDtkLevel1Setup.', maxCount=0, fieldDefs=[])
    next_uid += 1
    data['defs']['entities'].append(result)
    return result

def marker(name, x, y, color):
    kind = definition(name, color)
    identity = str(uuid.uuid5(uuid.NAMESPACE_URL, f'SacredDrum/Level1/{name}/{x}/{y}'))
    existing = next((e for e in entities if e['iid'] == identity or (e['__identifier'] == name and e['px'] == [x*16+8, y*16+8])), None)
    if existing:
        return
    entity = copy.deepcopy(entities[0])
    entity.update(__identifier=name, __grid=[x, y], px=[x*16+8, y*16+8],
                  __worldX=x*16+8, __worldY=y*16+8, __tags=['Level1Objective'],
                  __smartColor=color, iid=identity, defUid=kind['uid'], fieldInstances=[])
    entities.append(entity)

# Keep each existing lamp IID when moving it one cell away from the fire contact zone.
for entity in entities:
    if entity['__identifier'] != 'CheckpointLamp':
        continue
    old = tuple(entity['__grid'])
    target = {(37,19):(37,20), (15,10):(15,11)}.get(old)
    if target:
        x,y = target
        entity.update(__grid=[x,y], px=[x*16+8,y*16+8], __worldX=x*16+8, __worldY=y*16+8)
for x, y in [(5, 32), (37, 20), (15, 11), (24, 19)]:
    marker('CheckpointLamp', x, y, '#FFD47A')
marker('LevelKey', 36, 11, '#F4C45D')
marker('LevelExitGate', 41, 5, '#B98EE8')
marker('LevelReward', 44, 5, '#E8AF59')

# A small side path leads to the key; do not alter collision or the purple room.
for road, collision in [('Dirt_Path', 'Collision'), ('ShiftPaths', 'ShiftCollision')]:
    tiles = layers[road]['gridTiles']
    present = {tuple(t['px']) for t in tiles}
    grid = layers[collision]['intGridCsv']
    template = tiles[0]
    for x, y in [(x, 14) for x in range(33, 37)] + [(36, y) for y in range(11, 15)]:
        for dx in (0, 1):
            xx = x + dx
            if grid[y*48+xx] != 0 or (xx*16, y*16) in present:
                continue
            tile = copy.deepcopy(template)
            tile.update(px=[xx*16, y*16], d=[y*48+xx])
            tiles.append(tile)
            present.add((xx*16, y*16))
    seen = {(5, 32)}
    queue = deque(seen)
    while queue:
        x, y = queue.popleft()
        for dx, dy in [(0,1),(0,-1),(1,0),(-1,0)]:
            p = (x+dx, y+dy)
            if 0 <= p[0] < 48 and 0 <= p[1] < 36 and grid[p[1]*48+p[0]] != 2 and p not in seen:
                seen.add(p)
                queue.append(p)
    for point in [(36,11),(41,5),(44,5),(5,32),(37,20),(15,11),(24,19)]:
        assert point in seen, (collision, 'unreachable objective', point)
    print(collision, 'all objectives reachable')
template = next(e for e in entities if e['__identifier'] == 'LayoutItem' and any(f['__identifier'] == 'kind' and f['__value'] == 'Saw' for f in e['fieldInstances']))
for layout in (0, 1):
    identity = str(uuid.uuid5(uuid.NAMESPACE_URL, f'SacredDrum/Level1/KeySaw/{layout}'))
    if any(e['iid'] == identity for e in entities):
        continue
    item = copy.deepcopy(template)
    item.update(iid=identity, __grid=[36,13], px=[584,216], __worldX=584, __worldY=216)
    for value in item['fieldInstances']:
        if value['__identifier'] == 'layout': value['__value'] = layout
    entities.append(item)
data['nextUid'] = next_uid
source.write_text(json.dumps(data, indent=2, ensure_ascii=False) + '\n')
