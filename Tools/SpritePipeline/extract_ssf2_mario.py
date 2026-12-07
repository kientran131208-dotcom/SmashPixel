"""Decode original Mario lossless bitmaps from an SSF2 resource, preserving pixels."""
from pathlib import Path
import argparse, json, struct, zlib
from PIL import Image
ROOT=Path(__file__).resolve().parents[2]
def extract(source, palette_file, output=None):
 raw=zlib.decompress(Path(source).read_bytes());start=raw.index(b'FWS');raw=raw[start:]
 n=raw[8]>>3;p=8+(5+4*n+7)//8+4;tags={};names={}
 while p+2<=len(raw):
  h=struct.unpack_from('<H',raw,p)[0];p+=2;code=h>>6;length=h&63
  if length==63:length=struct.unpack_from('<I',raw,p)[0];p+=4
  d=raw[p:p+length];p+=length
  if code==36:tags[struct.unpack_from('<H',d)[0]]=d
  if code in (56,76):
   q=2
   for _ in range(struct.unpack_from('<H',d)[0]):
    ident=struct.unpack_from('<H',d,q)[0];q+=2;end=d.index(0,q);names[ident]=d[q:end].decode();q=end+1
  if code==0:break
 pal=json.loads(Path(palette_file).read_text());swap={int(a):int(b) for a,b in zip(pal['colors'],pal['replacements'])}
 out=Path(output) if output is not None else ROOT/'References/SSF2Mario';out.mkdir(parents=True,exist_ok=True);count=0
 for ident,name in names.items():
  if not name.startswith('mario_') or ident not in tags:continue
  d=tags[ident];fmt=d[2];w,h=struct.unpack_from('<HH',d,3)
  if fmt==5:
   data=zlib.decompress(d[7:]);pixels=[tuple(data[i:i+4]) for i in range(0,w*h*4,4)]
  elif fmt==3:
   size=d[7]+1;data=zlib.decompress(d[8:]);table=[(data[i+3],*data[i:i+3]) for i in range(0,size*4,4)];stride=(w+3)//4*4
   pixels=[table[data[size*4+y*stride+x]] for y in range(h) for x in range(w)]
  else:raise ValueError(fmt)
  rgba=[]
  for a,r,g,b in pixels:
   if 0<a<255:r,g,b=[min(255,round(c*255/a)) for c in (r,g,b)]
   color=swap.get((a<<24)|(r<<16)|(g<<8)|b,(a<<24)|(r<<16)|(g<<8)|b)
   rgba.append(((color>>16)&255,(color>>8)&255,color&255,(color>>24)&255))
  im=Image.new('RGBA',(w,h));im.putdata(rgba);im.save(out/(name+'.png'));count+=1
 print('EXTRACTED',count)
 return count
if __name__=='__main__':
 p=argparse.ArgumentParser();p.add_argument('source');p.add_argument('palette');a=p.parse_args();extract(a.source,a.palette)
