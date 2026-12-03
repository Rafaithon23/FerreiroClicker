using System;
using System.Collections.Generic;
using UnityEngine;
namespace ForgeDefense
{
    // Fixed grid, one ground anchor per direction and one body scale per animation.
    // Weapon bounds never change the size or pivot as the hammer rises or lands.
    public sealed class ForgeHeroFrames:IDisposable
    {
        readonly Sprite[] frames;readonly int columns,rows;
        public int Count=>frames.Length;
        public ForgeHeroFrames(Texture2D texture,int columns,int rows,int reference=0)
        {
            if(texture==null)throw new ArgumentNullException(nameof(texture));
            this.columns=columns;this.rows=rows;frames=new Sprite[columns*rows];
            var pixels=texture.GetPixels32();var boxes=FindFigures(pixels,texture.width,texture.height,columns,rows);
            var ground=new int[rows];var heights=new List<int>();
            for(int row=0;row<rows;row++)
            {
                var box=boxes[row*columns+reference];ground[row]=box.yMin;heights.Add(box.height);
            }
            heights.Sort();float ppu=heights[heights.Count/2];
            for(int row=0;row<rows;row++)for(int frame=0;frame<columns;frame++)
            {
                var box=boxes[row*columns+frame];int baseline=ground[row];
                if(box.y>baseline)box=new RectInt(box.x,baseline,box.width,box.yMax-baseline);
                float center=(frame+.5f)*texture.width/columns;
                var pivot=new Vector2((center-box.x)/box.width,(baseline-box.y)/(float)box.height);
                var sprite=Sprite.Create(texture,new Rect(box.x,box.y,box.width,box.height),pivot,ppu,0,SpriteMeshType.FullRect);
                sprite.name=texture.name+"_d"+row+"_f"+frame;frames[row*columns+frame]=sprite;
            }
        }
        static RectInt[] FindFigures(Color32[] pixels,int width,int height,int cols,int rows)
        {
            var seen=new bool[pixels.Length];var queue=new int[pixels.Length];var result=new RectInt[cols*rows];var sizes=new int[result.Length];
            for(int seed=0;seed<pixels.Length;seed++)
            {
                if(seen[seed]||pixels[seed].a<=180)continue;
                int read=0,write=1,l=width,r=0,b=height,t=0;queue[0]=seed;seen[seed]=true;
                while(read<write)
                {
                    int item=queue[read++],x=item%width,y=item/width;l=Mathf.Min(l,x);r=Mathf.Max(r,x);b=Mathf.Min(b,y);t=Mathf.Max(t,y);
                    for(int dy=-1;dy<=1;dy++)for(int dx=-1;dx<=1;dx++)
                    {
                        int nx=x+dx,ny=y+dy;if(nx<0||ny<0||nx>=width||ny>=height)continue;int next=ny*width+nx;
                        if(seen[next]||pixels[next].a<=180)continue;seen[next]=true;queue[write++]=next;
                    }
                }
                if(write<100)continue;
                int column=Mathf.Clamp(Mathf.FloorToInt((l+r+1)*.5f*cols/width),0,cols-1);
                int row=Mathf.Clamp(Mathf.FloorToInt((height-(b+t+1)*.5f)*rows/height),0,rows-1),slot=row*cols+column;
                if(write>sizes[slot]){sizes[slot]=write;result[slot]=new RectInt(l,b,r-l+1,t-b+1);}
            }
            for(int i=0;i<sizes.Length;i++)if(sizes[i]<100)throw new ArgumentException("Missing complete hero sprite, slot "+i);
            return result;
        }
        public Sprite Frame(Vector2 direction,int pose)=>At(rows==1?0:ForgeDirectionalFrames.DirectionIndex(direction),pose);
        public Sprite At(int direction,int pose)=>frames[Mathf.Clamp(direction,0,rows-1)*columns+Mathf.Clamp(pose,0,columns-1)];
        public void Dispose(){foreach(var sprite in frames)if(sprite!=null){if(Application.isPlaying)UnityEngine.Object.Destroy(sprite);else UnityEngine.Object.DestroyImmediate(sprite);}}
    }
    public static class ForgeHeroMotion
    {
        public const float DashRecovery=.26f;
        public static int Attack(float elapsed)
        {
            if(elapsed<.05f)return 1;if(elapsed<ForgeSimulation.AttackWindup)return 2;
            if(elapsed<.19f)return 3;if(elapsed<.27f)return 4;return 5;
        }
        public static int Dash(float elapsed)=>elapsed<.025f?0:elapsed<.11f?1:elapsed<.19f?2:3;
        public static void AttackDirection(int hero,int direction,out int row,out bool flip)
        {
            row=direction;flip=false;
            // Use coherent side drawings and mirror their counterparts; the north strip is separate.
            if(hero==0&&direction>=5){row=8-direction;flip=true;}
            else if(hero==1&&direction>=1&&direction<=3){row=8-direction;flip=true;}
        }
    }
}
