using System;
using System.IO;
using ForgeDefense;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
public static class HeroAnimationReview
{
    const string Folder="C:/Users/rafae/Documents/Codex/2026-11-04/referenced-chatgpt-conversation-this-is-an/work/heroes-v8/frames";
    static int checks;
    public static void ExportOnly()=>Export();
    static void Check(bool ok,string label){if(!ok)throw new Exception(label);checks++;Debug.Log("HERO_CHECK "+label);}
    [MenuItem("Tools/Local Horde/Review new hero animation")]
    public static void Run()
    {
        checks=0;
        foreach(string name in new[]{"Blacksmith","Apprentice"})foreach(string action in new[]{"Walk","Attack","Dash","North"})
        {
            string path="Assets/Resources/ForgeDefense/HeroesV8/"+name+action+".png";
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;
            importer.filterMode=FilterMode.Point;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.mipmapEnabled=false;importer.isReadable=true;
            importer.alphaIsTransparency=true;importer.npotScale=TextureImporterNPOTScale.None;importer.maxTextureSize=4096;importer.SaveAndReimport();
            using(var frames=new ForgeHeroFrames(Resources.Load<Texture2D>("ForgeDefense/HeroesV8/"+name+action),action=="Walk"?8:action=="Dash"?4:6,action=="North"?1:8,action=="Dash"?3:0))
            {
                Check(frames.Count==(action=="North"?6:action=="Walk"?64:action=="Dash"?32:48),"frame count "+name+action);
                var first=frames.Frame(Vector2.down,0);Check(first.pixelsPerUnit>20&&first.pivot.y>=0,"body scale and ground "+name+action);
            }
        }
        var backImporter=(TextureImporter)AssetImporter.GetAtPath("Assets/Resources/ForgeDefense/HeroesV8/ApprenticeBackWalk.png");
        backImporter.textureType=TextureImporterType.Sprite;backImporter.spriteImportMode=SpriteImportMode.Single;backImporter.filterMode=FilterMode.Point;
        backImporter.textureCompression=TextureImporterCompression.Uncompressed;backImporter.mipmapEnabled=false;backImporter.isReadable=true;backImporter.npotScale=TextureImporterNPOTScale.None;backImporter.maxTextureSize=4096;backImporter.SaveAndReimport();
        using(var back=new ForgeHeroFrames(Resources.Load<Texture2D>("ForgeDefense/HeroesV8/ApprenticeBackWalk"),8,1))
        {Check(back.Count==8,"eight rear walking frames");Check(back.At(0,1)!=back.At(0,4),"rear walk alternates legs");}
        Check(ForgeHeroMotion.Attack(ForgeSimulation.AttackWindup-.001f)==2,"wind-up precedes damage");
        Check(ForgeHeroMotion.Attack(ForgeSimulation.AttackWindup)==3,"slam matches authoritative damage");
        Check(ForgeHeroMotion.Attack(.18f)==3&&ForgeHeroMotion.Attack(.23f)==4&&ForgeHeroMotion.Attack(.34f)==5,"impact hold, rebound and recovery");
        Check(ForgeHeroMotion.Dash(.01f)==0&&ForgeHeroMotion.Dash(.06f)==1&&ForgeHeroMotion.Dash(.15f)==2&&ForgeHeroMotion.Dash(.23f)==3,"four drawn dash poses");
        Export();Debug.Log("HERO_ANIMATION_TESTS_PASSED checks="+checks);LocalHordeTests.Run();
    }
    static void Export()
    {
        if(SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null)return;
        Directory.CreateDirectory(Folder);var root=new GameObject("Hero animation preview"){hideFlags=HideFlags.HideAndDontSave};
        var cameraGo=new GameObject("Preview camera",typeof(Camera));cameraGo.transform.SetParent(root.transform);var cam=cameraGo.GetComponent<Camera>();cam.enabled=false;cam.orthographic=true;cam.orthographicSize=4;cam.aspect=3;cam.cullingMask=1<<31;cam.transform.position=new Vector3(0,0,-10);cam.clearFlags=CameraClearFlags.SolidColor;
        ColorUtility.TryParseHtmlString("#21152F",out var background);cam.backgroundColor=background;
        var mat=new Material(Shader.Find("ForgeDefense/FourColor"));var hex=new[]{"21152F","663978","BB88BD","FFF0CF"};
        for(int i=0;i<4;i++){ColorUtility.TryParseHtmlString("#"+hex[i],out var c);if(QualitySettings.activeColorSpace==ColorSpace.Linear)c=c.linear;mat.SetVector("_Source"+i,c);mat.SetVector("_Color"+i,c);}
        var attack=new ForgeHeroFrames[2];var dash=new ForgeHeroFrames[2];var north=new ForgeHeroFrames[2];var renderers=new SpriteRenderer[12];
        var target=new RenderTexture(768,256,24){filterMode=FilterMode.Point,antiAliasing=1};target.Create();cam.targetTexture=target;var old=RenderTexture.active;
        try
        {
            for(int hero=0;hero<2;hero++)
            {
                string path="ForgeDefense/HeroesV8/"+(hero==0?"Blacksmith":"Apprentice");
                attack[hero]=new ForgeHeroFrames(Resources.Load<Texture2D>(path+"Attack"),6,8);dash[hero]=new ForgeHeroFrames(Resources.Load<Texture2D>(path+"Dash"),4,8,3);north[hero]=new ForgeHeroFrames(Resources.Load<Texture2D>(path+"North"),6,1);
                for(int column=0;column<6;column++)
                {
                    var go=new GameObject("Hero "+hero+" animation "+column);go.layer=31;go.transform.SetParent(root.transform);go.transform.position=new Vector3(-10+column*4,1.3f-hero*4,0);go.transform.localScale=Vector3.one*ForgeCombatMotion.HeroHeight;
                    var r=go.AddComponent<SpriteRenderer>();r.sharedMaterial=mat;renderers[hero*6+column]=r;
                }
            }
            using(var gif=new HeroGifWriter("C:/Users/rafae/Documents/Codex/2026-11-04/referenced-chatgpt-conversation-this-is-an/outputs/Personagens-v8-animados.gif",1536,512))
            for(int frame=0;frame<60;frame++)
            {
                float cycle=(frame/30f)%.8f;
                for(int hero=0;hero<2;hero++)for(int column=0;column<6;column++)
                {
                    int direction=column%3==0?0:column%3==1?2:4;var r=renderers[hero*6+column];r.flipX=false;
                    if(column<3)
                    {
                        int pose=cycle<ForgeSimulation.AttackDuration?ForgeHeroMotion.Attack(cycle):0;
                        if(direction==4)r.sprite=north[hero].At(0,pose);
                        else{ForgeHeroMotion.AttackDirection(hero,direction,out int row,out bool flip);r.flipX=flip;r.sprite=attack[hero].At(row,pose);}
                    }
                    else r.sprite=dash[hero].At(direction,cycle<ForgeHeroMotion.DashRecovery?ForgeHeroMotion.Dash(cycle):3);
                }
                RenderPipeline.SubmitRenderRequest(cam,new RenderPipeline.StandardRequest{destination=target});RenderTexture.active=target;
                var image=new Texture2D(768,256,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,768,256),0,0);image.Apply();gif.Add(image.GetPixels32(),768,256,2);File.WriteAllBytes(Path.Combine(Folder,"frame_"+frame.ToString("D3")+".png"),image.EncodeToPNG());
                if(frame==3)ExportInspection(image.GetPixels32());UnityEngine.Object.DestroyImmediate(image);
            }
        }
        finally{RenderTexture.active=old;for(int i=0;i<2;i++){attack[i]?.Dispose();dash[i]?.Dispose();north[i]?.Dispose();}target.Release();UnityEngine.Object.DestroyImmediate(target);UnityEngine.Object.DestroyImmediate(mat);UnityEngine.Object.DestroyImmediate(root);}
    }
    static void ExportInspection(Color32[] source)
    {
        string folder="C:/Users/rafae/Documents/Codex/2026-11-04/referenced-chatgpt-conversation-this-is-an/outputs";
        for(int hero=0;hero<2;hero++)for(int column=0;column<3;column++)foreach(int scale in new[]{1,8})
        {
            int size=128*scale;var pixels=new Color32[size*size];
            for(int y=0;y<size;y++)for(int x=0;x<size;x++)pixels[y*size+x]=source[((1-hero)*128+y/scale)*768+column*128+x/scale];
            var image=new Texture2D(size,size,TextureFormat.RGB24,false);image.SetPixels32(pixels);image.Apply();
            File.WriteAllBytes(Path.Combine(folder,"P"+(hero+1)+"-impacto-"+new[]{"S","O","N"}[column]+"-"+scale+"x.png"),image.EncodeToPNG());UnityEngine.Object.DestroyImmediate(image);
        }
    }
}
