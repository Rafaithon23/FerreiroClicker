using System;
using UnityEngine;
namespace ForgeDefense
{
    // Rows: S, SW, W, NW, N, NE, E, SE. Columns: idle, four steps, wind-up, impact, hurt.
    public sealed class ForgeDirectionalFrames : IDisposable
    {
        readonly Sprite[] sprites=new Sprite[64];
        public int Count=>sprites.Length;
        public ForgeDirectionalFrames(Texture2D texture,bool armed=false)
        {
            if(texture==null)throw new ArgumentNullException(nameof(texture));
            if(armed){BuildArmed(texture);return;}
            int width=texture.width/8,height=texture.height/8;
            var pixels=texture.GetPixels(0,texture.height-height,width,height);
            int minX=width,maxX=0,minY=height,maxY=0;
            for(int y=0;y<height;y++)for(int x=0;x<width;x++)if(pixels[y*width+x].a>.65f)
            {minX=Mathf.Min(minX,x);maxX=Mathf.Max(maxX,x);minY=Mathf.Min(minY,y);maxY=Mathf.Max(maxY,y);}
            if(maxY<=minY)throw new ArgumentException("Animation atlas has an empty first frame: "+texture.name);
            float ppu=maxY-minY+1;
            // Armed frames have large weapon silhouettes. Keep their ground anchor fixed across
            // the row so a descending hammer cannot drag the character's feet up and down.
            if(armed)
            {
                int floor=height,head=0;
                for(int y=0;y<height;y++)
                {
                    int count=0;for(int x=width*35/100;x<width*65/100;x++)if(pixels[y*width+x].a>.65f)count++;
                    if(count>=Mathf.Max(2,width/15)){floor=Mathf.Min(floor,y);head=Mathf.Max(head,y);}
                }
                if(head>floor)ppu=head-floor+1;
            }
            for(int direction=0;direction<8;direction++)for(int pose=0;pose<8;pose++)
            {
                // Rounded boundaries include the remainder of non-divisible source atlases.
                int left=Mathf.RoundToInt(pose*texture.width/8f),right=Mathf.RoundToInt((pose+1)*texture.width/8f);
                int bottom=texture.height-Mathf.RoundToInt((direction+1)*texture.height/8f),top=texture.height-Mathf.RoundToInt(direction*texture.height/8f);
                var rect=new Rect(left,bottom,right-left,top-bottom);
                var cell=texture.GetPixels(left,bottom,right-left,top-bottom);
                var anchor=FootAnchor(cell,right-left,top-bottom);
                if(armed)
                {
                    int rowBottom=texture.height-Mathf.RoundToInt((direction+1)*texture.height/8f);
                    var idle=texture.GetPixels(0,rowBottom,width,top-bottom);
                    anchor=FootAnchor(idle,width,top-bottom);
                }
                var pivot=new Vector2(anchor.x/rect.width,anchor.y/rect.height);
                var sprite=Sprite.Create(texture,rect,pivot,ppu,0,SpriteMeshType.FullRect);sprite.name=texture.name+"_d"+direction+"_f"+pose;sprites[direction*8+pose]=sprite;
            }
        }
        void BuildArmed(Texture2D texture)
        {
            // Native atlas slicing by alpha components preserves the entire hammer even when
            // a raised pose extends across the nominal cell boundary of the source sheet.
            int w=texture.width,h=texture.height;var pixels=texture.GetPixels32();
            var seen=new bool[pixels.Length];var queue=new int[pixels.Length];
            var bounds=new RectInt[64];var found=new bool[64];
            var components=new System.Collections.Generic.List<RectInt>();
            for(int seed=0;seed<pixels.Length;seed++)
            {
                if(seen[seed]||pixels[seed].a<166)continue;
                int read=0,write=1,count=0,left=w,right=0,bottom=h,top=0;queue[0]=seed;seen[seed]=true;
                while(read<write)
                {
                    int p=queue[read++],x=p%w,y=p/w;count++;
                    left=Mathf.Min(left,x);right=Mathf.Max(right,x);bottom=Mathf.Min(bottom,y);top=Mathf.Max(top,y);
                    for(int dy=-1;dy<=1;dy++)for(int dx=-1;dx<=1;dx++)
                    {
                        int nx=x+dx,ny=y+dy;if(nx<0||nx>=w||ny<0||ny>=h)continue;
                        int next=ny*w+nx;if(seen[next]||pixels[next].a<166)continue;seen[next]=true;queue[write++]=next;
                    }
                }
                if(count<Mathf.Max(100,w*h/6400))continue;
                var rect=new RectInt(left,bottom,right-left+1,top-bottom+1);
                components.Add(rect);
            }
            var firstColumn=components.FindAll(r=>(r.xMin+r.xMax)*.5f<w/8f);
            firstColumn.Sort((a,b)=>b.yMin.CompareTo(a.yMin));
            if(firstColumn.Count!=8)throw new ArgumentException("Expected eight armed direction rows: "+texture.name);
            foreach(var component in components)
            {
                var rect=component;
                int column=Mathf.Clamp(Mathf.FloorToInt((rect.xMin+rect.xMax)*4f/w),0,7),row=0;float closest=float.MaxValue;
                for(int d=0;d<8;d++){float distance=Mathf.Abs(rect.yMin-firstColumn[d].yMin);if(distance<closest){closest=distance;row=d;}}
                int slot=row*8+column;
                if(found[slot]){var old=bounds[slot];int l=Mathf.Min(old.xMin,rect.xMin),b=Mathf.Min(old.yMin,rect.yMin);rect=new RectInt(l,b,Mathf.Max(old.xMax,rect.xMax)-l,Mathf.Max(old.yMax,rect.yMax)-b);}
                bounds[slot]=rect;found[slot]=true;
            }
            for(int i=0;i<64;i++)if(!found[i])throw new ArgumentException("Missing armed sprite "+texture.name+" direction="+(i/8)+" pose="+(i%8));
            var first=bounds[0];int floor=first.yMax,head=first.yMin;
            int coreLeft=first.xMin+first.width*35/100,coreRight=first.xMin+first.width*65/100;
            for(int y=first.yMin;y<first.yMax;y++)
            {
                int n=0;for(int x=coreLeft;x<coreRight;x++)if(pixels[y*w+x].a>166)n++;
                if(n>2){floor=Mathf.Min(floor,y);head=Mathf.Max(head,y);}
            }
            float ppu=Mathf.Max(1,head-floor+1);
            for(int row=0;row<8;row++)
            {
                var idle=bounds[row*8];var idlePixels=texture.GetPixels(idle.x,idle.y,idle.width,idle.height);
                float ground=idle.y+FootAnchor(idlePixels,idle.width,idle.height).y;
                for(int pose=0;pose<8;pose++)
                {
                    int slot=row*8+pose;var box=bounds[slot];
                    int l=Mathf.Max(0,box.xMin-1),r=Mathf.Min(w,box.xMax+1),b=Mathf.Max(0,Mathf.Min(box.yMin-1,Mathf.FloorToInt(ground))),t=Mathf.Min(h,box.yMax+1);
                    var cell=texture.GetPixels(box.x,box.y,box.width,box.height);var anchor=FootAnchor(cell,box.width,box.height);
                    var pivot=new Vector2((box.x+anchor.x-l)/(r-l),(ground-b)/(t-b));
                    var sprite=Sprite.Create(texture,new Rect(l,b,r-l,t-b),pivot,ppu,0,SpriteMeshType.FullRect);
                    sprite.name=texture.name+"_d"+row+"_f"+pose;sprites[slot]=sprite;
                }
            }
        }
        // Reject stray edge pixels; align the waist and ground contact rather than weapon/arm bounds.
        static Vector2 FootAnchor(Color[] pixels,int width,int height)
        {
            int floor=-1,ceiling=0;
            for(int y=0;y<height;y++)
            {
                int count=0;for(int x=0;x<width;x++)if(pixels[y*width+x].a>.65f)count++;
                if(count>=Mathf.Max(2,width/10)){if(floor<0)floor=y;ceiling=y;}
            }
            if(floor<0)return new Vector2(width*.5f,0);
            float center=0;int samples=0;
            int from=floor+Mathf.RoundToInt((ceiling-floor)*.30f),to=floor+Mathf.RoundToInt((ceiling-floor)*.50f);
            for(int y=from;y<=to;y++)
            {
                int lo=width,hi=-1;
                for(int x=0;x<width;x++)if(pixels[y*width+x].a>.65f){lo=Mathf.Min(lo,x);hi=Mathf.Max(hi,x);}
                if(hi>=lo){center+=(lo+hi+1)*.5f;samples++;}
            }
            return new Vector2(samples>0?center/samples:width*.5f,Mathf.Max(0,floor-1));
        }
        public Sprite Frame(Vector2 direction,int pose)=>sprites[DirectionIndex(direction)*8+Mathf.Clamp(pose,0,7)];
        public static int DirectionIndex(Vector2 direction)
        {
            if(direction.sqrMagnitude<.001f)return 0;
            int index=Mathf.RoundToInt((-90-Mathf.Atan2(direction.y,direction.x)*Mathf.Rad2Deg)/45);
            return (index%8+8)%8;
        }
        public void Dispose(){foreach(var sprite in sprites)if(sprite!=null){if(Application.isPlaying)UnityEngine.Object.Destroy(sprite);else UnityEngine.Object.DestroyImmediate(sprite);}}
    }
}
