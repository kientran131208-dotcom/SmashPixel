"""Build lossless SSF2 move sheets and small original pixel projectile effects."""
from pathlib import Path
from zipfile import ZipFile
from PIL import Image, ImageDraw
import json,io,math,re
ROOT=Path(__file__).resolve().parents[2]
OUT=ROOT/'Assets/Art/Generated/LinkMoves'
GROUPS={'jab':'jab','ftilt':'ftilt','utilt':'utilt','dtilt':'dtilt','dash':'dashatk','fsmash':'fsmash','usmash':'usmash','dsmash':'dsmash','fair':'fair','bair':'bair','uair':'uair','dair':'dair','boomerang':'sspecial','boomerangair':'sspeciala','bomb':'dspecial','bombair':'dspecialair','bowair':'nspeciala','spin':'uspecial','spinair':'uspec_air','grab':'grab','zair':'zair','pummel':'pummel','fthrow':'fthrow','bthrow':'bthrow','uthrow':'uthrow','dthrow':'dthrow','entry':'entrance','roll':'dodgeroll','spot':'sdodge','airdodge':'airdodge','tech':'tech','techroll':'techr','getup':'getup','guard':'guard','dizzy':'dizzy','win':'win','lose':'lose','tauntup':'utaunt','tauntdown':'dtaunt','tauntside':'staunt','tether':'tether','hang':'hang','hangattack':'hanga','hangclimb':'hangc','hangroll':'hangr','walk':'walk','backjump':'bjump','doublejump':'dj','doublebackjump':'dbjump','fall':'fall','land':'land','hardland':'landh','hurt':'hurt','flying':'flying','tumble':'tumble','idlewait':'idlewait','crouch':'crouch','caught':'caught','bombprop':'bomb_image','bombarrow':'bomb_arrow','bombdraw':'itempick','bombhold':'idleitem','bombthrow':'itemf','bombairthrow':'itemfa'}
def pack(group,images,names,center=False,cell_sizes=(128,192,256,320)):
 boxes=[im.getbbox() for im in images];l=min(b[0] for b in boxes);t=min(b[1] for b in boxes);r=max(b[2] for b in boxes);b=max(b[3] for b in boxes)
 w,h=r-l,b-t
 # Keep the character's feet at the root, rather than centering the extended sword/hook.
 # The first pose of these sequences establishes the common source registration.
 anchored=not center and group not in ['tether','final','hang','hangclimb','hangroll','hangattack']
 if anchored:
  first=images[0];fb=first.getbbox();foot=first.crop((fb[0],max(fb[1],fb[3]-5),fb[2],fb[3])).getbbox()
  ax=fb[0]+(foot[0]+foot[2])/2 if foot else (fb[0]+fb[2])/2;ay=fb[3]
  cell=next(c for c in cell_sizes if c/2+l-ax>=0 and c/2+r-ax<=c and c*.875+t-ay>=0 and c*.875+b-ay<=c)
  floor=int(cell*.875);x=round(cell/2+l-ax);y=round(floor+t-ay)
 else:
  cell=next(c for c in cell_sizes if w<=c and h<=c*(.25 if center else .875));floor=int(cell*.875);x=(cell-w)//2;y=floor-h//2 if center else floor-h
 assert x>=0 and y>=0 and x+w<=cell and y+h<=cell,(group,x,y,w,h,cell)
 cols=min(8,len(images));rows=math.ceil(len(images)/cols);sheet=Image.new('RGBA',(cols*cell,rows*cell));frames=[]
 for i,(im,name) in enumerate(zip(images,names)):
  xx=i%cols*cell;yy=i//cols*cell;sheet.paste(im.crop((l,t,r,b)),(xx+x,yy+y));frames.append({'name':f'{group}_{i:02}','source':name,'duration_seconds':1/24,'rect_unity_bottom_left':{'x':xx,'y':sheet.height-yy-cell,'width':cell,'height':cell}})
 folder=OUT/group;folder.mkdir(parents=True,exist_ok=True);sheet.save(folder/'sheet.png')
 (folder/'animation.json').write_text(json.dumps({'schema_version':1,'fps':24,'image':'sheet.png','sheet_size':list(sheet.size),'pixels_per_unit':53,'pivot_normalized_bottom_left':[.5,.125],'frames':frames},indent=2)+'\n')
 return {'id':group,'crop':[x,cell-(y+h),w,h],'count':len(images),'cell':cell}
def build():
 z=ZipFile(ROOT/'References/SSF2LinkOriginalFrames.zip');records=[]
 for group,prefix in GROUPS.items():
  names=sorted([n for n in z.namelist() if re.fullmatch('link_'+prefix+r'\d*\.png',n)],key=lambda n:int(re.search(r'(\d+)\.png$',n)[1]) if re.search(r'(\d+)\.png$',n) else -1)
  if not names:raise ValueError(prefix)
  records.append(pack(group,[Image.open(io.BytesIO(z.read(n))).convert('RGBA') for n in names],names,group in ['bombprop','bombarrow']))
 names=[]
 for prefix in ['final','fs']:
  names+=sorted([n for n in z.namelist() if re.fullmatch('link_'+prefix+r'\d+\.png',n)],key=lambda n:int(re.search(r'(\d+)\.png$',n)[1]))
 # Both original sequences use different canvases. Center them onto a common source registration.
 ims=[]
 for n in names:
  im=Image.open(io.BytesIO(z.read(n))).convert('RGBA');im=im.crop(im.getbbox());base=Image.new('RGBA',(256,256));base.paste(im,((256-im.width)//2,224-im.height));ims.append(base)
 records.append(pack('final',ims,names))
 # Original prototype projectiles; native Link character pixels remain untouched.
 boom=Image.new('RGBA',(24,24));d=ImageDraw.Draw(boom)
 d.polygon([(3,3),(7,2),(21,14),(20,19),(16,20),(11,13),(4,8)],fill='#272137')
 d.polygon([(5,4),(7,4),(19,15),(18,17),(15,16),(10,11),(5,7)],fill='#e7b748')
 d.line([(6,4),(12,9),(18,15)],fill='#fff1a0',width=2)
 ims=[boom.rotate(-i*60,Image.Resampling.NEAREST) for i in range(6)];records.append(pack('boomerangprop',ims,['prototype_boomerang']*6,True))
 ims=[]
 for i in range(8):
  im=Image.new('RGBA',(64,64));d=ImageDraw.Draw(im);radius=5+i*3
  for k in range(8):
   a=k*math.pi/4+.15*i;cx=32+math.cos(a)*radius*.55;cy=32+math.sin(a)*radius*.55
   d.rectangle((int(cx-radius*.4),int(cy-radius*.4),int(cx+radius*.4),int(cy+radius*.4)),fill=(255,75+15*i,30,max(0,255-i*26)))
  d.rectangle((32-radius//2,32-radius//2,32+radius//2,32+radius//2),fill=(255,245,170,max(0,255-i*30)));ims.append(im)
 records.append(pack('explosion',ims,['prototype_pixel_explosion']*8,True))
 OUT.mkdir(exist_ok=True);(OUT/'moves.json').write_text(json.dumps({'clips':records},indent=2)+'\n');print('PACKED',len(records),'clips',sum(r['count'] for r in records),'frames')
if __name__=='__main__':build()
