#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.IO;
using System.Reflection;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Rendering;
using System.Collections.Generic;
public sealed class ReviewGameSmoke:MonoBehaviour
{
    string folder;int passed;
    static readonly BindingFlags Flags=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Launch()
    {
        var args=Environment.GetCommandLineArgs();int i=Array.IndexOf(args,"-reviewSmoke");if(i<0)return;
        if(Array.IndexOf(args,"-reviewProfile")<0)throw new Exception("Review smoke requires isolated -reviewProfile");
        Application.runInBackground=true;Application.targetFrameRate=60;
        var go=new GameObject("Isolated clicker review");DontDestroyOnLoad(go);go.AddComponent<ReviewGameSmoke>().folder=i+1<args.Length?args[i+1]:Application.persistentDataPath;
    }
    IEnumerator Start()
    {
        Directory.CreateDirectory(folder);var run=Scenario();
        while(true)
        {
            object current=null;bool done=false;Exception error=null;
            try{done=!run.MoveNext();if(!done)current=run.Current;}catch(Exception e){error=e;}
            if(error!=null){Debug.LogError("REVIEW_SMOKE_FAILED "+error);File.WriteAllText(Path.Combine(folder,"failed.txt"),error.ToString());Application.Quit(1);yield break;}
            if(done)break;yield return current;
        }
        Debug.Log("REVIEW_SMOKE_PASSED checks="+passed);File.WriteAllText(Path.Combine(folder,"passed.txt"),"REVIEW_SMOKE_PASSED checks="+passed);Application.Quit();
    }
    void Check(bool ok,string label){if(!ok)throw new Exception(label);passed++;Debug.Log("REVIEW_CHECK "+label);}
    static object Call(object target,string method,params object[] args)=>target.GetType().GetMethod(method,Flags).Invoke(target,args);
    static Button Button(string name){foreach(var b in FindObjectsByType<Button>(FindObjectsInactive.Exclude,FindObjectsSortMode.None))if(b.name==name)return b;return null;}
    static IEnumerator Wait(Func<bool> condition,float seconds=12){float end=Time.realtimeSinceStartup+seconds;while(!condition()&&Time.realtimeSinceStartup<end)yield return null;}
    IEnumerator Capture(string name)
    {
        yield return null;
        var camera=Camera.main;if(camera==null)throw new Exception("Missing capture camera");
        var target=new RenderTexture(1280,720,24);target.Create();var image=new Texture2D(1280,720,TextureFormat.RGB24,false);
        var changed=new List<(Canvas canvas,Camera camera,float distance)>();var oldTarget=camera.targetTexture;var oldActive=RenderTexture.active;
        try
        {
            foreach(var canvas in FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            {
                if(canvas.renderMode!=RenderMode.ScreenSpaceOverlay||!canvas.isRootCanvas)continue;
                changed.Add((canvas,canvas.worldCamera,canvas.planeDistance));canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=camera.nearClipPlane+.5f;
            }
            camera.targetTexture=target;Canvas.ForceUpdateCanvases();RenderPipeline.SubmitRenderRequest(camera,new RenderPipeline.StandardRequest{destination=target});
            RenderTexture.active=target;image.ReadPixels(new Rect(0,0,1280,720),0,0);image.Apply();File.WriteAllBytes(Path.Combine(folder,name+".png"),image.EncodeToPNG());
        }
        finally
        {
            foreach(var item in changed){item.canvas.renderMode=RenderMode.ScreenSpaceOverlay;item.canvas.worldCamera=item.camera;item.canvas.planeDistance=item.distance;}
            camera.targetTexture=oldTarget;RenderTexture.active=oldActive;Destroy(image);target.Release();Destroy(target);
        }
    }
    IEnumerator Scenario()
    {
        yield return Wait(()=>SceneTransition.Instance==null||!SceneTransition.Instance.IsTransitioning);
        Check(Button("CoopButton")==null,"coop absent from menu");yield return Capture("01-menu");
        Button("StartButton").onClick.Invoke();yield return Wait(()=>GameManager.Instance!=null&&UIManager.Instance!=null);yield return new WaitForSecondsRealtime(.5f);
        Check(SceneManager.GetActiveScene().name=="SampleScene","clicker scene opens");Check(GameObject.Find("Defesa da Forja • Entrada")==null,"no online overlay in clicker");
        var game=GameManager.Instance;game.ResetProgress();HammerFollowMouse.Instance.PickUp();yield return null;
        double gold=game.Gold;Call(AnvilClicker.Instance,"HandleHit");Check(game.Gold>gold&&game.Stamina<game.MaxStamina,"anvil awards gold and consumes stamina");
        game.AddBonusGold(60);Check(game.TryBuyUpgrade("hammer")&&game.TryBuyUpgrade("assistant"),"clicker upgrades purchasable");
        gold=game.Gold;yield return new WaitForSecondsRealtime(.3f);Check(game.Gold>gold,"worker production increases gold");
        HammerFollowMouse.Instance.PutDown();UIManager.Instance.shopButton.onClick.Invoke();yield return null;
        Check(ShopManager.Instance.IsShopOpen,"shop opens through hud");yield return Capture("02-shop");ShopManager.Instance.CloseShop();
        var ui=UIManager.Instance;var canvas=ui.GetComponentInParent<Canvas>();
        var fixture=new GameObject("Review hammer target",typeof(RectTransform),typeof(Image),typeof(Button),typeof(HammerClickTarget));fixture.transform.SetParent(canvas.transform,false);fixture.GetComponent<RectTransform>().sizeDelta=new Vector2(100,60);var target=fixture.GetComponent<HammerClickTarget>();
        var blocker=new GameObject("Review modal blocker",typeof(RectTransform),typeof(Image));blocker.transform.SetParent(canvas.transform,false);
        var rect=blocker.GetComponent<RectTransform>();rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;
        blocker.GetComponent<Image>().color=new Color(0,0,0,.1f);yield return null;Canvas.ForceUpdateCanvases();
        Vector2 screen=RectTransformUtility.WorldToScreenPoint(canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:canvas.worldCamera,fixture.transform.position);
        yield return Capture("03-modal-check");Check((bool)Call(target,"BlockedByOverlay",screen),"modal blocks hammer clicks behind it");Destroy(blocker);Destroy(fixture);yield return null;yield return Capture("03-clicker");
        double saved=game.Gold;SceneManager.LoadScene("MainMenu");yield return Wait(()=>SceneManager.GetActiveScene().name=="MainMenu");
        Check(double.Parse(ProgressPrefs.GetString("bc_gold"),System.Globalization.CultureInfo.InvariantCulture)>=saved-System.Math.Max(1e-8,System.Math.Abs(saved)*1e-12),"scene exit persists unsaved gold");
        yield return Wait(()=>SceneTransition.Instance==null||!SceneTransition.Instance.IsTransitioning);yield return Capture("05-return-menu");
    }
}
#endif






