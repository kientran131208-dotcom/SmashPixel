using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace SmashPixel.Editor
{
    // Coordinates in the pose rig follow the source costume PNGs (Y points down).
    public static class LinkCostumeAerial
    {
        const string Folder = "Assets/Art/Generated/LinkAerialDrawn";
        const int Cell = 128, Center = 64, Floor = 112, Columns = 6;

        [Serializable] class Costume { public string name, md5ext; }
        [Serializable] class ScratchSprite { public Costume[] costumes; }
        [Serializable] public class Layout
        {
            public int schema_version = 1;
            public string image = "sheet.png";
            public int[] sheet_size;
            public int fps = 30, pixels_per_unit = 48;
            public float[] pivot_normalized_bottom_left = { .5f, (Cell-Floor)/(float)Cell };
            public Frame[] frames;
        }
        [Serializable] public class Frame
        {
            public string name;
            public RectData rect_unity_bottom_left;
            public float duration_seconds;
        }
        [Serializable] public class RectData { public int x, y, width, height; }

        // A limb is sampled on the source pixel grid. Only its orientation and
        // position change. In a side-on turn the sword is projected in depth.
        sealed class Layer
        {
            public readonly int width, height;
            public readonly Color32[] pixels;
            public Layer(int w, int h) { width=w; height=h; pixels=new Color32[w*h]; }
            public Color32 At(int x, int y) => pixels[y*width+x];

            public Layer Part(int x, int y, int w, int h, Func<int,int,bool> include = null)
            {
                var part = new Layer(w,h);
                for (int j=0;j<h;j++)
                    for (int i=0;i<w;i++)
                        if (include == null || include(x+i,y+j))
                            part.pixels[j*w+i] = At(x+i,y+j);
                return part;
            }

            public void Put(int x, int y, Color32 color)
            {
                if (color.a == 0) return;
                if (x<0 || y<0 || x>=width || y>=height)
                    throw new InvalidDataException($"Aerial pose exceeds cell at {x},{y}");
                pixels[y*width+x]=color;
            }

            // Inverse sampling avoids pinholes when an arm rotates about a joint.
            public void Stamp(Layer src, float x, float y, float px=0, float py=0,
                              float degrees=0, float sx=1, float sy=1)
            {
                float a=degrees*Mathf.Deg2Rad, c=Mathf.Cos(a), s=Mathf.Sin(a);
                for (int j=0;j<height;j++)
                    for (int i=0;i<width;i++)
                    {
                        float dx=i-x, dy=j-y;
                        int u=Mathf.FloorToInt((dx*c+dy*s)/sx+px+.5f);
                        int v=Mathf.FloorToInt((-dx*s+dy*c)/sy+py+.5f);
                        if (u>=0 && v>=0 && u<src.width && v<src.height)
                            Put(i,j,src.At(u,v));
                    }
            }
        }

        static Layer Load(ZipArchive zip, Costume[] costumes, string name)
        {
            string entry = costumes.Single(c=>c.name==name).md5ext;
            using var bytes = new MemoryStream();
            using (var stream=zip.GetEntry(entry).Open()) stream.CopyTo(bytes);
            var texture=new Texture2D(2,2,TextureFormat.RGBA32,false);
            try
            {
                if (!ImageConversion.LoadImage(texture,bytes.ToArray())) throw new InvalidDataException(entry);
                var layer=new Layer(texture.width,texture.height);
                var data=texture.GetPixels32();
                for (int y=0;y<layer.height;y++)
                    Array.Copy(data,(layer.height-1-y)*layer.width,layer.pixels,y*layer.width,layer.width);
                return layer;
            }
            finally { UnityEngine.Object.DestroyImmediate(texture); }
        }

        sealed class Rig
        {
            readonly Layer stand, windup, launch, finish, land, reachBody, upperArm, forearm, released, blade, fist;
            readonly Layer front, side, backTorso, legs, tuckedLegs, shield, rearHead, sleeve;
            readonly Color32 glint, silver;
            public Rig(Func<string,Layer> load)
            {
                stand=load("LinkStand");
                windup=load("LinkAttack4");
                launch=load("Link Jump1 - Test");
                finish=load("Link Attack10");
                land=load("Link Attack9");
                var raised=load("LinkAttack1");
                var thrust=load("LinkAttack6");
                var stride=load("Link Walk8");
                var tuck=load("Link Jump2 - Test");

                // Remove only the exposed hilt from Stand while the hand is drawing it.
                reachBody=stand.Part(0,0,27,48,(x,y) => y>=15 || x>=(y<7?10:y<10?9:8));
                upperArm=raised.Part(15,41,10,6,(x,y)=>x>=(y==41?18:15));
                forearm=raised.Part(13,34,8,11,(x,y)=>x<=(y<39?18:20));
                released=raised.Part(0,28,50,43,(x,y)=>x>=22 || y>=36 || (y>=34 && x>=14));
                // Native horizontal blade and guard. Exclude the baked orange attack FX.
                blade=thrust.Part(23,27,46,14,(x,y) => {
                    var p=thrust.At(x,y);
                    return !(p.r==255 && p.g>=96 && p.b<160) && (x>=31 || (y>=32 && y<=34));
                });
                fist=raised.Part(13,34,6,5);
                sleeve=thrust.Part(15,30,13,13,(x,y)=>x<=(y<=35?27:25) && (x>=20 || y>=34));
                front=raised.Part(20,28,30,33,(x,y)=>x>=23 || y>=46);
                side=thrust.Part(4,20,17,34,(x,y)=>y>=21 && (y>32 || x<20));
                legs=stride.Part(0,25,33,11);
                tuckedLegs=tuck.Part(9,28,19,19);
                backTorso=stride.Part(9,13,13,15);
                int[] right={9,11,14,15,15,16,16,15,16,16,17,17,17,16,16,14,12,10};
                shield=stand.Part(0,18,18,18,(x,y)=>x<=right[y-18]);
                rearHead=RearHead(stride);
                glint=thrust.At(51,33);
                silver=thrust.At(47,35);
            }

            // Rear view is absent from the archive. Keep the cap silhouette,
            // exchange face pixels for the source hair/hood colours, then overlap
            // it with the original heraldic shield.
            static Layer RearHead(Layer stride)
            {
                var head=stride.Part(0,0,28,13,(x,y)=>y<8 || x>=12);
                Color32 deep=stride.At(16,7), mid=stride.At(22,4), light=stride.At(23,3);
                for (int y=5;y<head.height;y++)
                    for (int x=14;x<head.width;x++)
                    {
                        if (head.At(x,y).a==0) continue;
                        int lockIndex=(x-Mathf.FloorToInt(y*.25f))%5;
                        head.Put(x,y, y==12 || x==27 || lockIndex==0 ? deep : lockIndex==2 ? light : mid);
                    }
                return head;
            }

            public Layer Kick(float extension)
            {
                var frame = new Layer(Cell, Cell);
                var torso = stand.Part(0, 0, 27, 34);
                var thigh = stand.Part(18, 32, 8, 7);
                var shin = stand.Part(19, 38, 6, 7);
                var boot = stand.Part(18, 42, 9, 6);
                float hipY = Floor - 16;
                void Leg(float hipX, float upperAngle, float lowerAngle, float length = 6)
                {
                    float a = upperAngle * Mathf.Deg2Rad, b = lowerAngle * Mathf.Deg2Rad;
                    Vector2 knee = new Vector2(hipX - length * Mathf.Sin(a), hipY + length * Mathf.Cos(a));
                    Vector2 ankle = knee + new Vector2(-length * Mathf.Sin(b), length * Mathf.Cos(b));
                    frame.Stamp(thigh, hipX, hipY, 3, 0, upperAngle, 1, length / 6);
                    frame.Stamp(shin, knee.x, knee.y, 2, 0, lowerAngle, 1, length / 6);
                    frame.Stamp(boot, ankle.x, ankle.y, 3, 0);
                }
                // Video reference 6.7–7.1s: turn the back/shield toward the viewer,
                // tuck the trailing leg and extend the leading leg horizontally.
                Leg(Center - 2, Mathf.Lerp(5, 65, extension), Mathf.Lerp(0, -25, extension));
                if (extension >= .28f)
                {
                    frame.Stamp(backTorso, Center + 1, hipY + 2, 6, 14);
                    frame.Stamp(rearHead, Center - 1, hipY - 13, 18, 12);
                    frame.Stamp(sleeve, Center + 7, hipY - 9, 0, 8, -16);
                    frame.Stamp(fist, Center + 21, hipY - 12, 2, 1);
                    frame.Stamp(shield, Center - 7, hipY - 6, 8, 10, -8);
                }
                else frame.Stamp(torso, Center + 1, hipY + 1, 17, 33, -12 * extension);
                Leg(Center + 5, Mathf.Lerp(38, -90, extension), Mathf.Lerp(-55, -90, extension), Mathf.Lerp(6, 10, extension));
                return frame;
            }

            public Layer Stand()
            {
                var frame=new Layer(Cell,Cell);
                frame.Stamp(stand,Center-16,Floor-48);
                return frame;
            }

            public Layer Draw(int step)
            {
                var frame=new Layer(Cell,Cell);
                int x=Center-16, y=Floor-48;
                // Hand travels from the shoulder to above the cap. The hidden
                // length of the blade stays behind the scabbard mouth.
                float[] handX={7,2,-4}, handY={8,2,-4}, elbowX={5,1,-1}, elbowY={17,14,9};
                Vector2 hand=new Vector2(x+handX[step],y+handY[step]);
                Vector2 elbow=new Vector2(x+elbowX[step],y+elbowY[step]);
                Vector2 shoulder=new Vector2(x+13,y+16);
                Vector2 toMouth=new Vector2(x+10,y+12)-hand;
                var showing=blade.Part(0,0,Mathf.CeilToInt(toMouth.magnitude)+2,blade.height);
                frame.Stamp(reachBody,x,y);
                Vector2 upper=elbow-shoulder, lower=hand-elbow;
                frame.Stamp(upperArm,shoulder.x,shoulder.y,8,3,
                    Mathf.Atan2(upper.y,upper.x)*Mathf.Rad2Deg-180,upper.magnitude/8,1);
                frame.Stamp(forearm,elbow.x,elbow.y,4,9,
                    Mathf.Atan2(lower.y,lower.x)*Mathf.Rad2Deg+103,1,lower.magnitude/9);
                frame.Stamp(showing,hand.x,hand.y,2,6,Mathf.Atan2(toMouth.y,toMouth.x)*Mathf.Rad2Deg);
                frame.Stamp(fist,hand.x,hand.y,2,1);
                return frame;
            }

            public Layer ClearSheath()
            {
                var frame=new Layer(Cell,Cell);
                int x=Center-29,y=Floor-43;
                frame.Stamp(blade,x+15,y+7,2,6,128);
                frame.Stamp(released,x,y);
                return frame;
            }

            public Layer Whole(string key, int lift=0)
            {
                var frame=new Layer(Cell,Cell);
                var sprite=key=="raised"?windup:key=="leap"?launch:key=="brake"?finish:land;
                int anchor=key=="raised"?45:key=="leap"?19:key=="brake"?37:34;
                frame.Stamp(sprite,Center-anchor,Floor-lift-sprite.height);
                return frame;
            }

            static void Wake(Layer frame, float phase, float y, bool foreground, Color32 white, Color32 gray)
            {
                // Two tapered ribbons follow the tip on a flat ellipse; the far
                // half goes behind the fighter and the near half in front.
                for (int step=0; step<=100; step++)
                {
                    float t=step/100f, a=(phase-104*(1-t))*Mathf.Deg2Rad;
                    if ((Mathf.Sin(a)>0)!=foreground) continue;
                    int x=Center+Mathf.RoundToInt(55*Mathf.Cos(a));
                    int py=Mathf.RoundToInt(y+10*Mathf.Sin(a));
                    frame.Put(x,py,t>.45f ? white:gray);
                    if (t>.50f) frame.Put(x,py+1,white);
                    if (t>.22f && t<.78f)
                        frame.Put(Center+Mathf.RoundToInt(50*Mathf.Cos(a)),Mathf.RoundToInt(y+8*Mathf.Sin(a))-1,gray);
                }
            }

            public Layer Turn(float phase, int lift)
            {
                var frame=new Layer(Cell,Cell);
                float angle=phase*Mathf.Deg2Rad, cosine=Mathf.Cos(angle), depth=Mathf.Sin(angle);
                int hip=Floor-lift-16;
                float shoulderY=hip-12, facing=cosine>=0?1:-1;
                bool rear=depth<-.38f;
                float handX=Center+12*cosine, handY=shoulderY+3+3*depth;
                float dx=42*cosine, dy=7*depth;
                float weaponAngle=Mathf.Atan2(dy,dx)*Mathf.Rad2Deg;
                float weaponScale=Mathf.Sqrt(dx*dx+dy*dy)/42;
                void ArmAndBlade()
                {
                    float ax=Center+2*cosine, ay=shoulderY+1;
                    float armRotation=Mathf.Atan2(handY-ay,handX-ax)*Mathf.Rad2Deg+16;
                    frame.Stamp(sleeve,ax,ay,0,8,armRotation,Mathf.Max(.62f,Mathf.Abs(cosine)),1);
                    frame.Stamp(blade,handX,handY,2,6,weaponAngle,weaponScale,1);
                    frame.Stamp(fist,handX,handY,2,1,0,facing);
                }

                Wake(frame,phase,shoulderY+3,false,glint,silver);
                if (rear) ArmAndBlade();
                if (Mathf.Abs(cosine)>.70f)
                    frame.Stamp(tuckedLegs,Center,hip-3,9,0,0,facing);
                else
                    frame.Stamp(legs,Center,hip,15,0,0,facing);
                if (rear)
                {
                    frame.Stamp(backTorso,Center,hip+2,6,14,0,facing);
                    frame.Stamp(rearHead,Center,hip-16,18,12,0,facing);
                    frame.Stamp(shield,Center,hip-8,8,10,-7*facing,facing);
                }
                else if (Mathf.Abs(cosine)>.77f)
                    frame.Stamp(side,Center,hip+2,9,32,0,facing);
                else
                    frame.Stamp(front,Center,hip+3,10,31,0,facing);
                if (!rear) ArmAndBlade();
                Wake(frame,phase,shoulderY+3,true,glint,silver);
                return frame;
            }
        }

        [MenuItem("SmashPixel/Sprites/Rebuild Link Aerial Kick")]
        public static void BakeKick()
        {
            string path = Environment.GetEnvironmentVariable("SMASHPIXEL_LINK_COSTUME");
            if (string.IsNullOrEmpty(path)) path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads/Link.sprite3");
            using var zip = ZipFile.OpenRead(path);
            using var reader = new StreamReader(zip.GetEntry("sprite.json").Open());
            var costumes = JsonUtility.FromJson<ScratchSprite>(reader.ReadToEnd()).costumes;
            var rig = new Rig(name => Load(zip, costumes, name));
            const string folder = "Assets/Art/Generated/LinkAerialKick";
            Directory.CreateDirectory(folder);
            var poses = new List<Layer>();
            for (int i = 0; i < 27; i++)
            {
                float extension = i < 8 ? .12f * i / 7 : i < 11 ? Mathf.Lerp(.35f, 1, (i - 8) / 2f) :
                    i < 19 ? 1 : Mathf.Lerp(1, 0, (i - 19) / 7f);
                poses.Add(rig.Kick(extension));
            }
            int width = Columns * Cell, height = 5 * Cell;
            var layout = new Layout { sheet_size = new[] { width, height }, frames = new Frame[27] };
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            var pixels = new Color32[width * height];
            for (int i = 0; i < poses.Count; i++)
            {
                int left = i % Columns * Cell, bottom = height - (i / Columns + 1) * Cell;
                for (int y = 0; y < Cell; y++)
                    Array.Copy(poses[i].pixels, y * Cell, pixels, (bottom + Cell - 1 - y) * width + left, Cell);
                layout.frames[i] = new Frame { name = $"Kick_{i:00}", duration_seconds = 1f / 30,
                    rect_unity_bottom_left = new RectData { x = left, y = bottom, width = Cell, height = Cell } };
            }
            texture.SetPixels32(pixels); texture.Apply();
            File.WriteAllBytes(folder + "/sheet.png", texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);
            File.WriteAllText(folder + "/animation.json", JsonUtility.ToJson(layout, true));
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            var sprites = AssetDatabase.LoadAllAssetsAtPath(folder + "/sheet.png").OfType<Sprite>().OrderBy(s => s.name).ToArray();
            var clip = new AnimationClip { name = "AerialKick", frameRate = 30 };
            var keys = new ObjectReferenceKeyframe[28];
            for (int i = 0; i < 27; i++) keys[i] = new ObjectReferenceKeyframe { time = i / 30f, value = sprites[i] };
            keys[27] = new ObjectReferenceKeyframe { time = .9f, value = sprites[26] };
            AnimationUtility.SetObjectReferenceCurve(clip, EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite"), keys);
            string clipPath = folder + "/AerialKick.anim";
            var existing = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
            if (existing == null) AssetDatabase.CreateAsset(clip, clipPath);
            else { EditorUtility.CopySerialized(clip, existing); UnityEngine.Object.DestroyImmediate(clip); }
            var preview = new Texture2D(6 * Cell * 3, Cell * 3, TextureFormat.RGBA32, false);
            var previewPixels = new Color32[preview.width * preview.height];
            int[] chosen = { 0, 5, 8, 12, 20, 26 };
            for (int k = 0; k < chosen.Length; k++)
                for (int y = 0; y < Cell * 3; y++)
                    for (int x = 0; x < Cell * 3; x++)
                        previewPixels[(Cell * 3 - 1 - y) * preview.width + k * Cell * 3 + x] = poses[chosen[k]].At(x / 3, y / 3);
            preview.SetPixels32(previewPixels); preview.Apply();
            Directory.CreateDirectory("Artifacts/MovePreviews/Link");
            File.WriteAllBytes("Artifacts/MovePreviews/Link/AerialKickContact.png", preview.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(preview);
            AssetDatabase.SaveAssets();
            Debug.Log("LINK_AERIAL_KICK_READY: 27 frames, original costume pixels");
        }

        [MenuItem("SmashPixel/Sprites/Rebuild Link Costume Aerial")]
        public static void Bake()
        {
            string path = Environment.GetEnvironmentVariable("SMASHPIXEL_LINK_COSTUME");
            if (string.IsNullOrEmpty(path)) path=EditorUtility.OpenFilePanel("Link costume archive","","sprite3");
            if (string.IsNullOrEmpty(path)) return;
            using var zip=ZipFile.OpenRead(path);
            using var reader=new StreamReader(zip.GetEntry("sprite.json").Open());
            var costumes=JsonUtility.FromJson<ScratchSprite>(reader.ReadToEnd()).costumes;
            var rig=new Rig(name=>Load(zip,costumes,name));
            var poses=new List<Layer>();
            var holds=new List<int>();
            void Pose(Layer layer,int ticks) { poses.Add(layer); holds.Add(ticks); }
            Pose(rig.Stand(),5); Pose(rig.Draw(0),3); Pose(rig.Draw(1),3); Pose(rig.Draw(2),3);
            Pose(rig.ClearSheath(),2); Pose(rig.Whole("raised"),3); Pose(rig.Whole("leap"),2); Pose(rig.Whole("leap",8),2);
            int[] heights={15,20,23,25,26,25,24,22,19,15,10};
            for (int i=0;i<heights.Length;i++) Pose(rig.Turn(i*52,heights[i]),2);
            Pose(rig.Whole("brake",5),2); Pose(rig.Whole("land"),3); Pose(rig.Whole("brake"),3);
            Pose(rig.ClearSheath(),2); Pose(rig.Draw(2),3); Pose(rig.Draw(1),3); Pose(rig.Draw(0),3); Pose(rig.Stand(),8);
            int width=Columns*Cell,height=Mathf.CeilToInt((float)poses.Count/Columns)*Cell;
            var layout=new Layout { sheet_size=new[]{width,height},frames=new Frame[poses.Count] };
            var texture=new Texture2D(width,height,TextureFormat.RGBA32,false);
            var pixels=new Color32[width*height];
            for (int i=0;i<poses.Count;i++)
            {
                int left=i%Columns*Cell, bottom=height-(i/Columns+1)*Cell;
                for (int y=0;y<Cell;y++)
                    Array.Copy(poses[i].pixels,y*Cell,pixels,(bottom+Cell-1-y)*width+left,Cell);
                layout.frames[i]=new Frame { name=$"Pose_{i:00}",duration_seconds=holds[i]/30f,
                    rect_unity_bottom_left=new RectData { x=left,y=bottom,width=Cell,height=Cell } };
            }
            texture.SetPixels32(pixels);
            texture.Apply();
            File.WriteAllBytes(Folder+"/sheet.png",texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);
            File.WriteAllText(Folder+"/animation.json",JsonUtility.ToJson(layout,true));
            DrawnAerialBuilder.Build();
        }
    }
}
