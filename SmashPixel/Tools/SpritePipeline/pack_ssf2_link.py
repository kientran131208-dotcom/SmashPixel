"""Pack original, palette-decoded SSF2 Link frames into the game's sprite format."""
from pathlib import Path
import json, math
from PIL import Image
ROOT = Path(__file__).resolve().parents[2]
SOURCE = ROOT/'References/SSF2Link'
TARGET = ROOT/'Assets/Art/Generated/LinkSSF2'
GROUPS = {
 'Idle':[f'link_idle{i}' for i in range(4)],
 'Run':[f'link_run{i}' for i in range(8)],
 'Jump':[f'link_jump{i}' for i in range(8)],
 'Normal':[f'link_jab{i}' for i in range(8)],
 'Strong':[f'link_fsmash{i}' for i in range(14)],
 'Special':[f'link_nspecial{i}' for i in range(22)],
 'Recovery':[f'link_uspec_air{i}' for i in range(8)],
 'Arrow':['link_arrow0','link_arrow1'],
 'Block':['link_guard0'], 'Hurt':['link_hurt0'],
 'Kick':['link_nair0']*8+['link_nair1']*11+['link_nair2']*4+['link_nair4']*4,
}
def build():
 frames=[];images=[];crop_info={};cell=192;floor=168;cols=10
 for group,names in GROUPS.items():
  src=[Image.open(SOURCE/(n+'.png')).convert('RGBA') for n in names]
  boxes=[im.getbbox() for im in src];left=min(b[0] for b in boxes);top=min(b[1] for b in boxes);right=max(b[2] for b in boxes);bottom=max(b[3] for b in boxes)
  w,h=right-left,bottom-top
  if w>cell or h>floor:raise ValueError((group,w,h))
  x=(cell-w)//2;y=floor-h//2 if group=='Arrow' else floor-h;crop_info[group]=[x,cell-floor,w,h]
  for i,(name,im) in enumerate(zip(names,src)):
   canvas=Image.new('RGBA',(cell,cell));canvas.paste(im.crop((left,top,right,bottom)),(x,y));images.append(canvas)
   frames.append({'name':f'{group}_{i:02}','duration_seconds':1/30,'source':name})
 sheet=Image.new('RGBA',(cols*cell,math.ceil(len(images)/cols)*cell))
 for i,im in enumerate(images):
  x=i%cols*cell;y=i//cols*cell;sheet.paste(im,(x,y));frames[i]['rect_unity_bottom_left']={'x':x,'y':sheet.height-y-cell,'width':cell,'height':cell}
 TARGET.mkdir(parents=True,exist_ok=True);sheet.save(TARGET/'sheet.png')
 (TARGET/'animation.json').write_text(json.dumps({'schema_version':1,'image':'sheet.png','sheet_size':list(sheet.size),'fps':30,'pixels_per_unit':53,'pivot_normalized_bottom_left':[.5,.125],'frames':frames},indent=2)+'\n')
 (TARGET/'model.json').write_text(json.dumps({'standing_crop':crop_info['Idle'],'block_crop':crop_info['Block'],'source':'SSF2 1.4.0.1 Link, default green palette','runtime_aerial_seconds':.4},indent=2)+'\n')
 # Runtime-speed preview with an idle pause between repeats.
 kick=images[-27:];preview=[]
 for i in [0,4,8,10,13,16,19,21,23,26]:
  bg=Image.new('RGBA',(cell,cell),'#222b38');bg.alpha_composite(kick[i]);preview.append(bg.convert('RGB').resize((384,384),Image.Resampling.NEAREST))
 out=ROOT/'Artifacts/MovePreviews/Link';out.mkdir(parents=True,exist_ok=True)
 preview[0].save(out/'SSF2Aerial.gif',save_all=True,append_images=preview[1:],duration=40,loop=0)
 bow=images[sum(len(v) for k,v in list(GROUPS.items())[:5]):][:22];preview=[]
 for im in bow:
  bg=Image.new('RGBA',(cell,cell),'#222b38');bg.alpha_composite(im);preview.append(bg.convert('RGB').resize((384,384),Image.Resampling.NEAREST))
 preview[0].save(out/'SSF2Bow.gif',save_all=True,append_images=preview[1:],duration=[18]*22,loop=0)
 print('PACKED',len(frames),'frames',crop_info['Idle'])
if __name__=='__main__':build()
