using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;
public static class ReviewSpritePreview
{
    public static void Export()
    {
        if(SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null)return;
        var root=new GameObject("Sprite review export"){hideFlags=HideFlags.HideAndDontSave};
        var cameraGo=new GameObject("Art review camera",typeof(Camera));cameraGo.transform.SetParent(root.transform);var cam=cameraGo.GetComponent<Camera>();cam.enabled=false;cam.orthographic=true;cam.orthographicSize=56;cam.aspect=192f/112;cam.cullingMask=1<<31;cam.transform.position=new Vector3(0,0,-10);cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(.12f,.08f,.16f,1);
        var canvasGo=new GameObject("Art review canvas",typeof(RectTransform),typeof(Canvas));canvasGo.transform.SetParent(root.transform,false);canvasGo.layer=31;var canvas=canvasGo.GetComponent<Canvas>();canvas.renderMode=RenderMode.WorldSpace;canvasGo.GetComponent<RectTransform>().sizeDelta=new Vector2(192,112);
        var names=new[]{"goblin","dark_knight"};
        for(int i=0;i<2;i++)
        {
            var go=new GameObject(names[i],typeof(RectTransform),typeof(Image));go.layer=31;go.transform.SetParent(canvasGo.transform,false);var image=go.GetComponent<Image>();image.sprite=Resources.Load<Sprite>("Enemies/"+names[i]);image.material=Resources.Load<Material>("Enemies/"+names[i]+"_pixel");image.preserveAspect=true;image.raycastTarget=false;
            int height=i==0?73:89;var rect=go.GetComponent<RectTransform>();rect.anchoredPosition=new Vector2(i==0?-45:45,0);rect.sizeDelta=new Vector2(64,height);
        }
        var old=RenderTexture.active;
        try
        {
            foreach(int scale in new[]{1,8})
            {
                var target=new RenderTexture(192*scale,112*scale,24){filterMode=FilterMode.Point,antiAliasing=1};target.Create();cam.targetTexture=target;Canvas.ForceUpdateCanvases();
                RenderPipeline.SubmitRenderRequest(cam,new RenderPipeline.StandardRequest{destination=target});RenderTexture.active=target;
                var image=new Texture2D(target.width,target.height,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,target.width,target.height),0,0);image.Apply();
                string folder="C:/Users/rafae/Documents/Codex/2026-11-04/referenced-chatgpt-conversation-this-is-an/outputs";File.WriteAllBytes(Path.Combine(folder,"Sprites-revisadas-"+scale+"x.png"),image.EncodeToPNG());
                Object.DestroyImmediate(image);target.Release();Object.DestroyImmediate(target);
            }
        }
        finally{RenderTexture.active=old;Object.DestroyImmediate(root);}
        Debug.Log("REVIEW_SPRITE_PREVIEW_EXPORTED");
    }
}
