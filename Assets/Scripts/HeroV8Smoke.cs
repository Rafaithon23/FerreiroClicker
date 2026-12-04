#if UNITY_EDITOR || DEVELOPMENT_BUILD || QA_CAPTURE
using System;
using System.Collections;
using System.IO;
using System.Reflection;
using ForgeDefense;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
public sealed class HeroV8Smoke:MonoBehaviour
{
    string folder;int checks;
    const BindingFlags Flags=BindingFlags.NonPublic|BindingFlags.Instance;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]static void Launch()
    {
        var args=Environment.GetCommandLineArgs();int i=Array.IndexOf(args,"-heroV8Smoke");if(i<0)return;
        if(Array.IndexOf(args,"-reviewProfile")<0)throw new Exception("Visual smoke requires an isolated profile");
        ProgressPrefs.SetInt("fc_defense_tutorial_v1",1);
        Application.runInBackground=true;var go=new GameObject("Visual smoke");DontDestroyOnLoad(go);go.AddComponent<HeroV8Smoke>().folder=args[i+1];
    }
    IEnumerator Start()
    {
        Directory.CreateDirectory(folder);var run=Run();
        while(true)
        {
            bool next=false;object value=null;Exception failure=null;
            try{next=run.MoveNext();if(next)value=run.Current;}catch(Exception e){failure=e;}
            if(failure!=null){Debug.LogError("HERO_V8_SMOKE_FAILED "+failure);File.WriteAllText(Path.Combine(folder,"result.txt"),failure.ToString());Application.Quit(1);yield break;}
            if(!next)break;yield return value;
        }
        string result="HERO_V8_SMOKE_PASSED checks="+checks;Debug.Log(result);File.WriteAllText(Path.Combine(folder,"result.txt"),result);Application.Quit();
    }
    void Check(bool ok,string label){if(!ok)throw new Exception(label);checks++;Debug.Log("HERO_V8_CHECK "+label);}
    static IEnumerator Wait(Func<bool> condition){float until=Time.realtimeSinceStartup+15;while(!condition()&&Time.realtimeSinceStartup<until)yield return null;}
    static Button Button(string name){foreach(var b in FindObjectsByType<Button>(FindObjectsSortMode.None))if(b.name==name)return b;return null;}
    void Capture(ForgeDefenseView view,string name)
    {
        var camera=(Camera)typeof(ForgeDefenseView).GetField("uiCamera",Flags).GetValue(view);
        var target=new RenderTexture(1280,720,24){antiAliasing=1};target.Create();var old=RenderTexture.active;var oldTarget=camera.targetTexture;
        try
        {
            camera.targetTexture=target;Canvas.ForceUpdateCanvases();RenderPipeline.SubmitRenderRequest(camera,new RenderPipeline.StandardRequest{destination=target});
            SaveTexture(target,Path.Combine(folder,name+".png"));
            var world=(RenderTexture)typeof(ForgeDefenseView).GetField("worldTexture",Flags).GetValue(view);
            SaveTexture(world,Path.Combine(folder,name+"-world.png"));
        }
        finally{camera.targetTexture=oldTarget;RenderTexture.active=old;target.Release();Destroy(target);}
    }
    static void SaveTexture(RenderTexture target,string path)
    {
        var old=RenderTexture.active;RenderTexture.active=target;var image=new Texture2D(target.width,target.height,TextureFormat.RGB24,false);
        image.ReadPixels(new Rect(0,0,target.width,target.height),0,0);image.Apply();File.WriteAllBytes(path,image.EncodeToPNG());Destroy(image);RenderTexture.active=old;
    }
    IEnumerator Run()
    {
        yield return Wait(()=>SceneTransition.Instance==null||!SceneTransition.Instance.IsTransitioning);Button("StartButton").onClick.Invoke();
        yield return Wait(()=>GameManager.Instance!=null&&HordeManager.Instance!=null);yield return null;
        GameManager.Instance.ResetProgress();GameManager.Instance.AddBonusGold(HordeManager.Instance.NextThreshold+1);
        yield return Wait(()=>FindAnyObjectByType<ForgeDefenseSession>()!=null);yield return null;
        var session=FindAnyObjectByType<ForgeDefenseSession>();var view=FindAnyObjectByType<ForgeDefenseView>();
        session.TestInput=()=>(Vector2.zero,false);session.LocalPaused=true;session.JoinLocal(null,true);
        var worldLabels=(RectTransform)typeof(ForgeDefenseView).GetField("worldLabels",Flags).GetValue(view);var hud=(RectTransform)typeof(ForgeDefenseView).GetField("hud",Flags).GetValue(view);Check(worldLabels.GetSiblingIndex()<hud.GetSiblingIndex(),"world labels remain behind every HUD panel");
        var state=session.State;state.phase=MatchPhase.Fighting;state.wave=1;
        var p=state.players[0];p.position=new Vector2(-2,-1.6f);state.players[1].position=new Vector2(2,-1.6f);state.players[1].facing=Vector2.up;
        state.enemies.Add(new Invader{id=991,kind=0,health=6,maxHealth=6,position=new Vector2(-5,-1.5f)});
        state.enemies.Add(new Invader{id=992,kind=1,health=12,maxHealth=12,position=new Vector2(5,-1.1f)});
        state.enemies.Add(new Invader{id=993,kind=2,health=20,maxHealth=20,position=new Vector2(4,1.5f)});
        for(int i=0;i<16;i++){if(i%2==0)p.position+=Vector2.right*.11f;yield return null;}
        for(int i=0;i<8;i++)
        {
            if(i%2==0)p.position+=Vector2.right*.11f;yield return null;
            var sprite=view.transform.Find("player_0/Arte").GetComponent<SpriteRenderer>().sprite;
            Check(!sprite.name.EndsWith("_f0")&&!sprite.name.EndsWith("_f7"),"continuous walk frame "+i);
        }
        var firstRenderer=view.transform.Find("player_0/Arte").GetComponent<SpriteRenderer>();
        Check(firstRenderer.sprite.texture.name=="BlacksmithWalk","new walk art is active");
        Check(view.transform.Find("player_1/Arte").GetComponent<SpriteRenderer>().sprite.texture.name=="ApprenticeBackWalk","rear idle and walk use true back artwork");
        p.position=new Vector2(-2,-1.6f);yield return new WaitForSecondsRealtime(.2f);
        for(int palette=1;palette<=5;palette++)
        {
            state.wave=palette;yield return new WaitForSecondsRealtime(.95f);
            p.facing=Vector2.right;p.swing=ForgeSimulation.AttackDuration-ForgeSimulation.AttackWindup-.015f;p.attackId++;p.combo=3;
            state.players[1].facing=Vector2.up;state.players[1].swing=p.swing;
            yield return null;yield return null;Capture(view,"Onda-"+palette);
            Check((int)typeof(ForgeDefenseView).GetField("paletteIndex",Flags).GetValue(view)==palette-1,"wave palette "+palette);
            p.swing=0;state.players[1].swing=0;
        }
        p.facing=Vector2.up;p.swing=ForgeSimulation.AttackDuration-ForgeSimulation.AttackWindup-.015f;p.attackId++;
        state.players[1].facing=Vector2.up;state.players[1].swing=p.swing;
        yield return null;yield return null;
        Check(firstRenderer.sprite.texture.name=="BlacksmithNorth","north attack uses true rear strip");
        var secondRenderer=view.transform.Find("player_1/Arte").GetComponent<SpriteRenderer>();
        Check(secondRenderer.sprite.texture.name=="ApprenticeNorth","apprentice rear strip is active");Capture(view,"Martelada-costas");
        p.swing=0;state.players[1].swing=0;p.dashTime=.16f;p.dashDirection=Vector2.right;state.players[1].dashTime=.16f;state.players[1].dashDirection=Vector2.left;
        yield return null;yield return new WaitForSecondsRealtime(.05f);
        Check(firstRenderer.sprite.texture.name=="BlacksmithDash"&&secondRenderer.sprite.texture.name=="ApprenticeDash","dash uses dedicated drawn sprites for both heroes");
        Check(Vector3.Distance(firstRenderer.transform.localScale,Vector3.one*ForgeCombatMotion.HeroHeight)<.001f,"dash never stretches character artwork");Capture(view,"Dash");
        p.dashTime=0;state.players[1].dashTime=0;
        typeof(ForgeDefenseView).GetMethod("ToggleHelp",Flags).Invoke(view,null);Check(session.LocalPaused,"controls pause gameplay");
        var enemyBefore=state.enemies[0].position;yield return new WaitForSecondsRealtime(.2f);Check(state.enemies[0].position==enemyBefore,"controls freeze enemy combat");
        yield return null;Capture(view,"Controles");typeof(ForgeDefenseView).GetMethod("ToggleHelp",Flags).Invoke(view,null);
        Check(!session.LocalPaused,"closing controls resumes gameplay");
        session.Return();yield return Wait(()=>SceneManager.GetActiveScene().name=="SampleScene");Check(GameManager.Instance!=null,"visual session returns to clicker");
    }
}
#endif
