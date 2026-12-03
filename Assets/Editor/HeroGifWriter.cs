using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
// Encodes the engine's rendered frames directly; no sprite artwork is transformed or repainted.
public sealed class HeroGifWriter:IDisposable
{
    readonly BinaryWriter writer;int frame;
    static readonly int[] Palette={0x21152F,0x663978,0xBB88BD,0xFFF0CF};
    public HeroGifWriter(string path,int width,int height)
    {
        writer=new BinaryWriter(File.Create(path));writer.Write(System.Text.Encoding.ASCII.GetBytes("GIF89a"));writer.Write((ushort)width);writer.Write((ushort)height);
        writer.Write((byte)0xF1);writer.Write((byte)0);writer.Write((byte)0);
        foreach(int rgb in Palette){writer.Write((byte)(rgb>>16));writer.Write((byte)(rgb>>8));writer.Write((byte)rgb);}
        writer.Write(new byte[]{0x21,0xFF,11});writer.Write(System.Text.Encoding.ASCII.GetBytes("NETSCAPE2.0"));writer.Write(new byte[]{3,1,0,0,0});
    }
    public void Add(Color32[] pixels,int width,int height,int scale=1)
    {
        writer.Write(new byte[]{0x21,0xF9,4,0});writer.Write((ushort)(frame++%3==0?4:3));writer.Write(new byte[]{0,0});
        writer.Write((byte)0x2C);writer.Write((ushort)0);writer.Write((ushort)0);writer.Write((ushort)(width*scale));writer.Write((ushort)(height*scale));writer.Write((byte)0);writer.Write((byte)6);
        var data=new List<byte>();int bits=0,buffer=0;
        Action<int> emit=code=>{buffer|=code<<bits;bits+=7;while(bits>=8){data.Add((byte)buffer);buffer>>=8;bits-=8;}};
        var dictionary=new Dictionary<int,int>();int next=66,prefix=-1;emit(64);
        for(int y=height*scale-1;y>=0;y--)for(int x=0;x<width*scale;x++)
        {
            Color32 color=pixels[y/scale*width+x/scale];int rgb=(color.r<<16)|(color.g<<8)|color.b;int index=Array.IndexOf(Palette,rgb);
            if(index<0)throw new Exception("Preview exceeded its four-color palette: "+rgb.ToString("X6"));
            if(prefix<0){prefix=index;continue;}int key=(prefix<<2)|index;
            if(dictionary.TryGetValue(key,out int value))prefix=value;
            else
            {
                emit(prefix);dictionary[key]=next++;prefix=index;
                // Keep the dictionary below the seven-bit boundary; clear before a width change.
                if(next>=125){emit(64);dictionary.Clear();next=66;}
            }
        }
        if(prefix>=0)emit(prefix);emit(65);if(bits>0)data.Add((byte)buffer);
        for(int i=0;i<data.Count;i+=255){int n=Math.Min(255,data.Count-i);writer.Write((byte)n);for(int j=0;j<n;j++)writer.Write(data[i+j]);}writer.Write((byte)0);
    }
    public void Dispose(){writer.Write((byte)0x3B);writer.Dispose();}
}
