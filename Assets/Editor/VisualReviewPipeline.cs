using System;
using System.IO;
using ForgeDefense;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
public static class VisualReviewPipeline
{
    const string Request="Temp/local-visual-review.request";
    [InitializeOnLoadMethod]static void Schedule(){if(File.Exists(Request))EditorApplication.delayCall+=Requested;}
    static void Requested()
    {
        if(EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlaying){EditorApplication.delayCall+=Requested;return;}
        File.Delete(Request);Run();
    }
    [MenuItem("Tools/Local Horde/Review visuals and build")]
    public static void Run()
    {
        foreach(string name in new[]{"Arena","ForgeIdle"})
        {
            string path="Assets/Resources/ForgeDefense/Polished/"+name+".png";
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;importer.filterMode=FilterMode.Point;
            importer.textureCompression=TextureImporterCompression.Uncompressed;importer.mipmapEnabled=false;importer.isReadable=true;
            importer.alphaIsTransparency=true;importer.npotScale=TextureImporterNPOTScale.None;importer.maxTextureSize=2048;importer.SaveAndReimport();
        }
        var tex=Resources.Load<Texture2D>("ForgeDefense/Polished/ForgeIdle");
        if(tex==null||tex.width<256||tex.height<128)throw new Exception("Forge atlas is missing or too small");
        if(Shader.Find("ForgeDefense/FourColor")==null)throw new Exception("Missing palette shader");
        ExportForge();
        Debug.Log("VISUAL_ASSETS_CHECKS_PASSED");LocalHordeTests.Run();
    }
    static void ExportForge()
    {
        if(SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null)return;
        var root=new GameObject("Animated forge review"){hideFlags=HideFlags.HideAndDontSave};
        var cameraGo=new GameObject("Forge review camera",typeof(Camera));cameraGo.transform.SetParent(root.transform);
        var cam=cameraGo.GetComponent<Camera>();cam.enabled=false;cam.orthographic=true;cam.orthographicSize=48;cam.aspect=4;cam.cullingMask=1<<31;cam.transform.position=new Vector3(0,0,-10);cam.clearFlags=CameraClearFlags.SolidColor;
        ColorUtility.TryParseHtmlString("#21152F",out var background);cam.backgroundColor=background;
        var material=new Material(Shader.Find("ForgeDefense/FourColor"));var hex=new[]{"21152F","663978","BB88BD","FFF0CF"};
        for(int i=0;i<4;i++){ColorUtility.TryParseHtmlString("#"+hex[i],out var c);if(QualitySettings.activeColorSpace==ColorSpace.Linear)c=c.linear;material.SetVector("_Source"+i,c);material.SetVector("_Color"+i,c);}
        var texture=Resources.Load<Texture2D>("ForgeDefense/Polished/ForgeIdle");var sprites=new Sprite[9];float w=texture.width/4f,h=texture.height/2f;
        int split=Mathf.RoundToInt(h*.66f);
        sprites[8]=Sprite.Create(texture,new Rect(0,Mathf.Round(texture.height-h),Mathf.Round(w),split),new Vector2(.5f,h*.07f/split),h);
        for(int i=0;i<8;i++)
        {
            int left=Mathf.RoundToInt(i%4*w),right=Mathf.RoundToInt((i%4+1)*w),bottom=Mathf.RoundToInt(texture.height-(i/4+1)*h),top=Mathf.RoundToInt(texture.height-i/4*h);
            sprites[i]=Sprite.Create(texture,new Rect(left,bottom+split,right-left,top-bottom-split),new Vector2(.5f,0),h);
            var go=new GameObject("Forge frame "+i);go.layer=31;go.transform.SetParent(root.transform);go.transform.position=new Vector3(-144+i%4*96,-43+i/4*48,0);go.transform.localScale=Vector3.one*48;
            var r=go.AddComponent<SpriteRenderer>();r.sprite=sprites[8];r.sharedMaterial=material;
            var fire=new GameObject("Fire");fire.layer=31;fire.transform.SetParent(go.transform,false);fire.transform.localPosition=Vector3.up*(split/h-.07f);
            var flame=fire.AddComponent<SpriteRenderer>();flame.sprite=sprites[i];flame.sharedMaterial=material;flame.sortingOrder=1;
        }
        var old=RenderTexture.active;
        try
        {
            string folder="C:/Users/rafae/Documents/Codex/2026-11-04/referenced-chatgpt-conversation-this-is-an/outputs";
            foreach(int scale in new[]{1,8})
            {
                var target=new RenderTexture(384*scale,96*scale,24){filterMode=FilterMode.Point,antiAliasing=1};target.Create();cam.targetTexture=target;
                RenderPipeline.SubmitRenderRequest(cam,new RenderPipeline.StandardRequest{destination=target});RenderTexture.active=target;
                var image=new Texture2D(target.width,target.height,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,target.width,target.height),0,0);image.Apply();
                File.WriteAllBytes(Path.Combine(folder,"Forja-animada-"+scale+"x.png"),image.EncodeToPNG());UnityEngine.Object.DestroyImmediate(image);target.Release();UnityEngine.Object.DestroyImmediate(target);
            }
        }
        finally{RenderTexture.active=old;foreach(var sprite in sprites)UnityEngine.Object.DestroyImmediate(sprite);UnityEngine.Object.DestroyImmediate(material);UnityEngine.Object.DestroyImmediate(root);}
    }
}
