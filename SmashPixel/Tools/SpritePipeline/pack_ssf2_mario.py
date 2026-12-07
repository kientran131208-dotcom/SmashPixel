"""Pack every native Mario animation; use unchanged pixels and per-action registration."""
from pathlib import Path
from PIL import Image
import json,re,math
import pack_link_moves as packer
ROOT=Path(__file__).resolve().parents[2]
OUT=ROOT/'Assets/Art/Generated/MarioSSF2'
def build():
 packer.OUT=OUT;source=ROOT/'References/SSF2Mario';groups={}
 for p in source.glob('mario_*.png'):
  prefix=re.sub(r'\d+$','',p.stem[6:]);groups.setdefault(prefix,[]).append(p)
 records=[]
 for group,paths in sorted(groups.items()):
  paths.sort(key=lambda p:int(re.search(r'\d+$',p.stem)[0]) if re.search(r'\d+$',p.stem) else -1)
  images=[Image.open(p).convert('RGBA') for p in paths]
  if group=='dr':
   # Roll artwork changes height; anchor every opaque bottom to the floor without rotating pixels.
   bottom=max(im.getbbox()[3] for im in images);normalized=[]
   for im in images:
    canvas=Image.new('RGBA',(im.width, max(bottom,im.height)));canvas.paste(im,(0,bottom-im.getbbox()[3]));normalized.append(canvas)
   images=normalized
  records.append(packer.pack(group,images,[p.name for p in paths],cell_sizes=(128,192,256,320,512,768,1024)))
 (OUT/'moves.json').write_text(json.dumps({'clips':records},indent=2)+'\n')
 preview=ROOT/'Artifacts/MovePreviews/Mario';preview.mkdir(parents=True,exist_ok=True)
 for label,group in {'Standing':'idle','Normal':'a','Strong':'sf','Aerial':'an','FireballCast':'b','Recovery':'bu','Roll':'dr','Entrance':'en'}.items():
  folder=OUT/group;meta=json.loads((folder/'animation.json').read_text());sheet=Image.open(folder/'sheet.png');frames=[]
  for f in meta['frames']:
   r=f['rect_unity_bottom_left'];im=sheet.crop((r['x'],sheet.height-r['y']-r['height'],r['x']+r['width'],sheet.height-r['y']));bg=Image.new('RGBA',im.size,'#303846');bg.alpha_composite(im);frames.append(bg.convert('RGB').resize((im.width*3,im.height*3),Image.Resampling.NEAREST))
  if label=='Standing':frames=frames[:1]
  frames[0].save(preview/(label+'.gif'),save_all=True,append_images=frames[1:],duration=max(20,round((700 if label=='Strong' else 400)/len(frames))),loop=0)
 print('PACKED',len(records),'clips',sum(r['count'] for r in records),'frames')
if __name__=='__main__':build()
