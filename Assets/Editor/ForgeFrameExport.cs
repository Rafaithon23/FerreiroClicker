using System.IO;
using ForgeDefense;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
public static class ForgeFrameExport
{
    [InitializeOnLoadMethod] static void Schedule(){if(File.Exists("Temp/forge-v6-export.request"))EditorApplication.delayCall+=Export;}
    [MenuItem("Tools/Defesa da Forja/Exportar marteladas por frame")]
    public static void Export()
    {
        if(EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlaying){EditorApplication.delayCall+=Export;return;}
        string path=File.Exists("Temp/forge-v6-export.request")?File.ReadAllText("Temp/forge-v6-export.request").Trim():"Logs/Marteladas-v6.png";
        File.Delete("Temp/forge-v6-export.request");
        var root=new GameObject("Prévia dos frames"){hideFlags=HideFlags.HideAndDontSave};
        var material=new Material(Shader.Find("ForgeDefense/FourColor"));
        var hex=new[]{"21152F","663978","BB88BD","FFF0CF"};
        for(int i=0;i<4;i++){ColorUtility.TryParseHtmlString("#"+hex[i],out var c);if(QualitySettings.activeColorSpace==ColorSpace.Linear)c=c.linear;material.SetColor("_Source"+i,c);material.SetColor("_Color"+i,c);}
        var cameraGo=new GameObject("Câmera de prévia");cameraGo.transform.SetParent(root.transform);var cam=cameraGo.AddComponent<Camera>();cam.enabled=false;cam.orthographic=true;cam.orthographicSize=4.2f;cam.aspect=2;cam.transform.position=new Vector3(0,0,-10);cam.cullingMask=1<<31;cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(.09f,.055f,.13f,1);
        var frames=new ForgeDirectionalFrames[2];RenderTexture target=null;Texture2D image=null;var previous=RenderTexture.active;
        try
        {
            frames[0]=new ForgeDirectionalFrames(Resources.Load<Texture2D>("ForgeDefense/Armed/BlacksmithAttack"),true);frames[1]=new ForgeDirectionalFrames(Resources.Load<Texture2D>("ForgeDefense/Armed/ApprenticeAttack"),true);
            for(int row=0;row<4;row++)for(int pose=0;pose<8;pose++)
            {
                var go=new GameObject("Frame "+row+"-"+pose);go.layer=31;go.transform.SetParent(root.transform);go.transform.position=new Vector3(-7.35f+pose*2.1f,2.25f-row*2.1f,0);go.transform.localScale=Vector3.one*ForgeCombatMotion.HeroHeight;
                var r=go.AddComponent<SpriteRenderer>();r.sprite=frames[row%2].Frame(row<2?Vector2.down:Vector2.up,pose);r.sharedMaterial=material;
            }
            target=new RenderTexture(1600,800,24);target.filterMode=FilterMode.Point;target.Create();cam.targetTexture=target;
            RenderPipeline.SubmitRenderRequest(cam,new RenderPipeline.StandardRequest{destination=target});RenderTexture.active=target;
            image=new Texture2D(1600,800,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,1600,800),0,0);image.Apply();Directory.CreateDirectory(Path.GetDirectoryName(path));File.WriteAllBytes(path,image.EncodeToPNG());Debug.Log("FORGE_FRAME_EXPORT_OK "+path);
        }
        finally{RenderTexture.active=previous;foreach(var f in frames)f?.Dispose();if(image!=null)Object.DestroyImmediate(image);if(target!=null){target.Release();Object.DestroyImmediate(target);}Object.DestroyImmediate(material);Object.DestroyImmediate(root);}
    }
}
