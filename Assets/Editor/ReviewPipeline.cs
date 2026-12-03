using System;
using System.IO;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
public static class ReviewPipeline
{
    public static void Run()
    {
        try
        {
            ImportEnemy("goblin");ImportEnemy("dark_knight");
            ReviewRegressionTests.Run();ForgeSetup.SmokeTests();ForgeArtPipeline.WireTests();ForgeGameplayTests.Run();
            AssetDatabase.SaveAssets();ReviewSpritePreview.Export();ForgeSetup.Build();
            var result=new Report{ok=true,at=DateTime.UtcNow.ToString("O"),tests=ReviewRegressionTests.Passed.ToArray()};
            File.WriteAllText("Logs/Review-2026-11-19.json",JsonUtility.ToJson(result,true));Debug.Log("REVIEW_BUILD_PASSED");
        }
        catch(Exception e){File.WriteAllText("Logs/Review-2026-11-19-error.txt",e.ToString());Debug.LogException(e);throw;}
    }
    [Serializable]class Report{public bool ok;public string at;public string[] tests;}
    static void ImportEnemy(string name)
    {
        string path="Assets/Resources/Enemies/"+name+".png";
        var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;
        importer.filterMode=FilterMode.Point;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.mipmapEnabled=false;importer.alphaIsTransparency=true;importer.isReadable=true;importer.maxTextureSize=256;importer.npotScale=TextureImporterNPOTScale.None;importer.SaveAndReimport();
        var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        var samples=new List<Vector3>();int gridX=64,gridY=Mathf.RoundToInt(64f*texture.height/texture.width);
        for(int y=0;y<gridY;y++)for(int x=0;x<gridX;x++)
        {var c=texture.GetPixel(Mathf.Min(texture.width-1,(int)((x+.5f)*texture.width/gridX)),Mathf.Min(texture.height-1,(int)((y+.5f)*texture.height/gridY)));if(c.a>.5f)samples.Add(new Vector3(c.r,c.g,c.b));}
        var centers=new Vector3[16];centers[0]=samples[samples.Count/2];
        for(int i=1;i<16;i++)
        {float far=-1;foreach(var c in samples){float distance=float.MaxValue;for(int j=0;j<i;j++)distance=Mathf.Min(distance,(c-centers[j]).sqrMagnitude);if(distance>far){far=distance;centers[i]=c;}}}
        for(int pass=0;pass<12;pass++)
        {
            var sums=new Vector3[16];var counts=new int[16];
            foreach(var c in samples){int index=0;float best=float.MaxValue;for(int j=0;j<16;j++){float d=(c-centers[j]).sqrMagnitude;if(d<best){best=d;index=j;}}sums[index]+=c;counts[index]++;}
            for(int j=0;j<16;j++)if(counts[j]>0)centers[j]=sums[j]/counts[j];
        }
        string materialPath="Assets/Resources/Enemies/"+name+"_pixel.mat";
        var material=AssetDatabase.LoadAssetAtPath<Material>(materialPath);if(material==null){material=new Material(Shader.Find("UI/ClickerPixel"));AssetDatabase.CreateAsset(material,materialPath);}
        material.SetVector("_PixelResolution",new Vector4(gridX,gridY,0,0));
        for(int i=0;i<16;i++){var c=new Color(centers[i].x,centers[i].y,centers[i].z,1);if(QualitySettings.activeColorSpace==ColorSpace.Linear)c=c.linear;material.SetVector("_Palette"+i,c);}
        EditorUtility.SetDirty(material);Debug.Log("REVIEW_PIXEL_ART_IMPORTED "+name+" grid="+gridX+"x"+gridY+" palette=16");
    }
}

