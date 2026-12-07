"""Synthetic lossless bitmap tests, independent of downloaded game content."""
import json,struct,tempfile,unittest,zlib
from pathlib import Path
from PIL import Image
from extract_ssf2_mario import extract

def tag(code,data):
 return struct.pack('<HI',(code<<6)|63,len(data))+data
class DecodeTests(unittest.TestCase):
 def test_argb_palette_and_partial_alpha(self):
  bitmap=struct.pack('<HBHH',1,5,2,1)+zlib.compress(bytes([255,16,32,48,128,8,16,24]))
  self.check(bitmap,[(17,34,51,255),(16,32,48,128)])
 def test_indexed_bitmap_row_padding(self):
  bitmap=struct.pack('<HBHHB',1,3,2,1,1)+zlib.compress(bytes([16,32,48,255,0,0,0,0,0,1,0,0]))
  self.check(bitmap,[(17,34,51,255),(0,0,0,0)])
 def check(self,bitmap,expected):
  body=b'\0'*5+tag(36,bitmap)+tag(76,struct.pack('<HH',1,1)+b'mario_idle0\0')+b'\0\0'
  swf=b'FWS\x0f'+struct.pack('<I',len(body)+8)+body
  with tempfile.TemporaryDirectory() as temp:
   p=Path(temp);(p/'test.ssf').write_bytes(zlib.compress(b'container'+swf));(p/'palette.json').write_text(json.dumps({'colors':[0xff102030],'replacements':[0xff112233]}))
   self.assertEqual(extract(p/'test.ssf',p/'palette.json',p/'out'),1)
   self.assertEqual(list(Image.open(p/'out/mario_idle0.png').getdata()),expected)
if __name__=='__main__':unittest.main()
