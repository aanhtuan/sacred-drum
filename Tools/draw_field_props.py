"""Original pixel props for SacredDrum. Re-run with Python + Pillow."""
from pathlib import Path
from PIL import Image, ImageDraw
import random
out=Path(__file__).resolve().parents[1]/'Assets/_SacredDrum/03_Levels/Level01_CanhDong/Environment/Props'
rng=random.Random(23)
im=Image.new('RGBA',(64,48));d=ImageDraw.Draw(im)
d.ellipse((5,36,59,45),fill=(15,25,23,100))
for x,y,r in [(15,29,11),(27,23,16),(43,26,14),(52,33,9),(29,34,15)]:
 d.ellipse((x-r,y-r,x+r,y+r),fill='#202f2a')
 d.ellipse((x-r+2,y-r+1,x+r-2,y+r-4),fill='#3c4c35')
 d.arc((x-r+3,y-r+2,x+r-3,y+r-7),190,320,fill='#68734a',width=2)
for i in range(85):
 x,y=rng.randrange(7,57),rng.randrange(12,39)
 if im.getpixel((x,y))[3]:
  d.line((x,y,x+2,y-2),fill=rng.choice(['#52633f','#758052','#33452e']))
for x in (10,19,45,55):d.line((x,40,x-2,27),fill='#92905a',width=1)
im.save(out/'HidingBush.png')
im=Image.new('RGBA',(80,112));d=ImageDraw.Draw(im)
d.ellipse((13,98,69,109),fill=(18,20,25,90))
branches=[([(39,103),(43,72),(38,48),(42,20)],9), ([(41,70),(22,55),(17,35),(7,27)],6), ([(40,53),(58,41),(65,19),(73,12)],5), ([(42,34),(26,18),(24,6)],4), ([(23,56),(8,52),(3,43)],3), ([(57,42),(71,37),(77,27)],3), ([(17,36),(25,27),(25,18)],3)]
for pts,w in branches:
 d.line(pts,fill='#20242a',width=w+3)
 d.line(pts,fill='#55504a',width=w)
 d.line([(x-1,y) for x,y in pts],fill='#82765b',width=max(1,w//3))
for pts in [[(24,105),(34,95),(42,88)],[(58,105),(48,98),(42,88)]]:d.line(pts,fill='#55504a',width=4)
for x,y in [(37,58),(40,81),(19,48),(59,32)]:d.line((x,y,x+2,y+6),fill='#302c30',width=2)
d.ellipse((35,66,41,73),fill='#292a2c');d.point((38,68),fill='#a18e63')
im.save(out/'CrookedTree.png')
# Stone dragon nozzle, facing right. The mouth is at the right edge of the cell.
im=Image.new('RGBA',(64,64));d=ImageDraw.Draw(im)
d.ellipse((4,45,59,59),fill=(10,12,17,100))
d.polygon([(5,20),(17,10),(32,14),(45,24),(59,28),(59,43),(46,47),(38,55),(12,52),(4,40)],fill='#262e32')
d.polygon([(9,22),(19,15),(32,19),(42,27),(55,30),(55,39),(43,42),(35,49),(15,47),(9,38)],fill='#626963')
d.polygon([(10,21),(8,4),(22,16),(29,9),(31,24)],fill='#a8a189')
d.line([(11,23),(10,9),(20,19)],fill='#d0c6a1',width=2)
d.polygon([(32,29),(46,29),(49,34),(34,36)],fill='#272c2b')
d.rectangle((40,31,44,33),fill='#e3943e')
d.polygon([(46,35),(63,34),(63,43),(44,44)],fill='#181b21')
d.polygon([(49,35),(53,35),(51,39)],fill='#d4c7a0')
d.polygon([(56,43),(60,43),(58,39)],fill='#d4c7a0')
d.line([(15,29),(24,27),(29,33),(22,39),(14,36)],fill='#8c9180',width=2)
d.line([(32,43),(37,39),(38,48)],fill='#3a4543',width=2)
im.save(out/'DragonNozzle.png')
