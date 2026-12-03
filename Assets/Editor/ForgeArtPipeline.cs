using System;
using System.IO;
using ForgeDefense;
using UnityEditor;
using UnityEngine;
using Unity.Collections;
using Unity.Netcode;

public static class ForgeArtPipeline
{
    [InitializeOnLoadMethod] static void Schedule()
    { if(File.Exists("Temp/forge-v2-build.request")) EditorApplication.delayCall+=Run; }
    static void Run()
    {
        if(EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlaying) {EditorApplication.delayCall+=Run;return;}
        File.Delete("Temp/forge-v2-build.request");
        try { Configure(); WireTests(); ForgeGameplayTests.Run(); ForgeSetup.Build(); File.WriteAllText("Logs/ForgeV3Build.txt","FORGE_V3_BUILD_OK "+DateTime.UtcNow.ToString("O")); }
        catch(Exception e) {Debug.LogException(e);File.WriteAllText("Logs/ForgeV3Build.txt",e.ToString());}
    }
    [MenuItem("Tools/Defesa da Forja/Preparar arte e testar")]
    public static void Configure()
    {
        foreach(string name in new[]{"Arena","Heroes","Invaders"})
        {
            string path="Assets/Resources/ForgeDefense/"+name+".png";
            var importer=AssetImporter.GetAtPath(path) as TextureImporter;
            importer.textureType=TextureImporterType.Default;importer.filterMode=FilterMode.Point;
            importer.textureCompression=TextureImporterCompression.Uncompressed;importer.mipmapEnabled=false;
            importer.alphaIsTransparency=true;importer.sRGBTexture=true;importer.maxTextureSize=4096;importer.isReadable=true;
            importer.SaveAndReimport();
        }
        foreach(string name in new[]{"Blacksmith","Apprentice","Goblin","Skeleton","Orc","Knight"})
        {
            var importer=AssetImporter.GetAtPath("Assets/Resources/ForgeDefense/Animations/"+name+".png") as TextureImporter;
            importer.textureType=TextureImporterType.Default;importer.filterMode=FilterMode.Point;importer.textureCompression=TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled=false;importer.alphaIsTransparency=true;importer.sRGBTexture=true;importer.maxTextureSize=4096;importer.isReadable=true;importer.SaveAndReimport();
        }
        foreach(string name in new[]{"Blacksmith","Apprentice"})
        {
            var importer=AssetImporter.GetAtPath("Assets/Resources/ForgeDefense/Animations8Bit/"+name+".png") as TextureImporter;
            importer.textureType=TextureImporterType.Default;importer.filterMode=FilterMode.Point;importer.textureCompression=TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled=false;importer.alphaIsTransparency=true;importer.sRGBTexture=true;importer.maxTextureSize=256;importer.isReadable=true;importer.SaveAndReimport();
        }
        foreach(string name in new[]{"BlacksmithMove","BlacksmithAttack","ApprenticeMove","ApprenticeAttack"})
        {
            var importer=AssetImporter.GetAtPath("Assets/Resources/ForgeDefense/Armed/"+name+".png") as TextureImporter;
            importer.textureType=TextureImporterType.Default;importer.filterMode=FilterMode.Point;importer.textureCompression=TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled=false;importer.alphaIsTransparency=true;importer.sRGBTexture=true;importer.maxTextureSize=4096;importer.isReadable=true;importer.SaveAndReimport();
        }
        // Actual prefabs also receive the art, so the slots are useful in the Inspector.
        UpdatePrefab("PlayerOne_ArtSlot","Heroes",0,3);
        UpdatePrefab("PlayerTwo_ArtSlot","Heroes",1,3);
        UpdatePrefab("Forge_ArtSlot","Heroes",2,3);
        AssetDatabase.SaveAssets();Debug.Log("FORGE_V2_ART_IMPORTED");
    }
    static void UpdatePrefab(string name,string atlas,int cell,int count)
    {
        string prefabPath="Assets/Resources/ForgeDefense/"+name+".prefab";
        string spritePath="Assets/Resources/ForgeDefense/"+name+".asset";
        var sprite=AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
        if(sprite==null)
        {
            var texture=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/ForgeDefense/"+atlas+".png");
            float width=texture.width/(float)count;
            sprite=Sprite.Create(texture,new Rect(width*cell,0,width,texture.height),new Vector2(.5f,.06f),texture.height,0,SpriteMeshType.FullRect);
            sprite.name=name;AssetDatabase.CreateAsset(sprite,spritePath);
        }
        var root=PrefabUtility.LoadPrefabContents(prefabPath);
        try {var r=root.GetComponent<SpriteRenderer>();if(r==null)r=root.AddComponent<SpriteRenderer>();r.sprite=sprite;PrefabUtility.SaveAsPrefabAsset(root,prefabPath);}
        finally {PrefabUtility.UnloadPrefabContents(root);}
    }
    [MenuItem("Tools/Defesa da Forja/Testar protocolo")]
    public static void WireTests()
    {
        var state=new ForgeState{matchId="wire-test",sequence=42,phase=MatchPhase.Fighting,wave=4,forgeHealth=191};
        state.players.Add(new Fighter{id=1,ready=true,inputSequence=80,position=new Vector2(1,2),health=53,tier=3});
        state.players.Add(new Fighter{id=2,position=new Vector2(-2,1),health=91});
        for(int i=0;i<32;i++)state.enemies.Add(new Invader{id=i,position=new Vector2(i,1),health=20});
        using(var w=new FastBufferWriter(1400,Allocator.Temp))
        {
            ForgeWire.Write(w,state);
            if(w.Length>1200)throw new Exception("Snapshot exceeds one packet");
            using(var r=new FastBufferReader(w,Allocator.Temp))
            {
                var read=ForgeWire.Read(r);
                if(read.sequence!=42||read.players.Count!=2||read.enemies.Count!=32||!read.players[0].ready||read.players[0].inputSequence!=80||read.players[0].position!=new Vector2(1,2))throw new Exception("Wire roundtrip failed");
            }
            Debug.Log("FORGE_WIRE_TEST_PASSED maxSnapshot="+w.Length);
        }
        var sim=new ForgeSimulation();sim.AddPlayer(0,1);sim.AddPlayer(1,1);sim.Start();for(int i=0;i<100;i++)sim.Tick(1f/30);
        sim.Input(0,Vector2.zero,true,Vector2.left);sim.Tick(1f/30);
        if(sim.Find(0).facing!=Vector2.left)throw new Exception("Independent aim failed");
        Debug.Log("FORGE_AIM_TEST_PASSED");
    }
}




