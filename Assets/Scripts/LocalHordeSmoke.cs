#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.IO;
using System.Reflection;
using ForgeDefense;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class LocalHordeSmoke:MonoBehaviour
{
    int checks;string resultFile;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Launch()
    {
        var args=Environment.GetCommandLineArgs();int i=Array.IndexOf(args,"-localHordeSmoke");if(i<0)return;
        if(Array.IndexOf(args,"-reviewProfile")<0)throw new Exception("An isolated review profile is required");
        Application.runInBackground=true;
        InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
        var go=new GameObject("Local horde smoke");DontDestroyOnLoad(go);go.AddComponent<LocalHordeSmoke>().resultFile=args[i+1];
    }
    IEnumerator Start()
    {
        var scenario=Run();
        while(true)
        {
            bool next=false;object value=null;Exception failure=null;
            try{next=scenario.MoveNext();if(next)value=scenario.Current;}catch(Exception e){failure=e;}
            if(failure!=null){Debug.LogError("LOCAL_SMOKE_FAILED "+failure);File.WriteAllText(resultFile,failure.ToString());Application.Quit(1);yield break;}
            if(!next)break;yield return value;
        }
        string result="LOCAL_SMOKE_PASSED checks="+checks;Debug.Log(result);File.WriteAllText(resultFile,result);Application.Quit();
    }
    void Check(bool ok,string label){if(!ok)throw new Exception(label);checks++;Debug.Log("LOCAL_PLAY_CHECK "+label);}
    static Button Button(string name){foreach(var b in FindObjectsByType<Button>(FindObjectsSortMode.None))if(b.name==name)return b;return null;}
    static IEnumerator Wait(Func<bool> condition){float end=Time.realtimeSinceStartup+15;while(!condition()&&Time.realtimeSinceStartup<end)yield return null;}
    static ForgeDefenseSession Session()=>FindAnyObjectByType<ForgeDefenseSession>();
    IEnumerator Run()
    {
        yield return Wait(()=>SceneTransition.Instance==null||!SceneTransition.Instance.IsTransitioning);
        Check(Button("CoopButton")==null,"coop absent from main menu");Button("StartButton").onClick.Invoke();
        yield return Wait(()=>GameManager.Instance!=null&&HordeManager.Instance!=null);yield return null;
        var game=GameManager.Instance;game.ResetProgress();game.AddBonusGold(HordeManager.Instance.NextThreshold+1);
        yield return Wait(()=>Session()!=null);var session=Session();yield return null;
        Check(session!=null&&session.IsLocal&&session.Net==null,"gold milestone opens offline arena without NetworkManager");
        Check(session.State.players.Count==1&&session.State.phase==MatchPhase.Intermission,"arena starts solo automatically");
        session.TestInput=()=> (Vector2.right,false);
        var pad=InputSystem.AddDevice<Gamepad>();InputSystem.QueueStateEvent(pad,new GamepadState().WithButton(GamepadButton.Start));
        yield return Wait(()=>session.State.players.Count==2);
        Check(session.State.players.Count==2,"Start on an unpaired controller joins player two");
        InputSystem.QueueStateEvent(pad,new GamepadState{leftStick=Vector2.left});
        yield return new WaitForSecondsRealtime(3.4f);
        var before0=session.State.players[0].position;var before1=session.State.players[1].position;
        yield return new WaitForSecondsRealtime(.3f);
        Check(session.State.players[0].position.x>=before0.x&&session.State.players[1].position.x<before1.x,"controller P2 and keyboard P1 move independently");
        InputSystem.RemoveDevice(pad);yield return null;
        var replacement=InputSystem.AddDevice<Gamepad>();InputSystem.QueueStateEvent(replacement,new GamepadState().WithButton(GamepadButton.Start));yield return null;yield return null;
        Check(session.State.players.Count==2,"controller reconnection preserves two-player limit");
        InputSystem.QueueStateEvent(replacement,new GamepadState());
        var sim=(ForgeSimulation)typeof(ForgeDefenseSession).GetField("simulation",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(session);
        for(int i=0;i<15000&&sim.State.phase<MatchPhase.Victory;i++)
        {foreach(var enemy in sim.State.enemies)enemy.health=0;sim.Tick(.05f);}
        Check(session.State.phase==MatchPhase.Victory,"local encounter reaches victory");InputSystem.RemoveDevice(replacement);session.Return();
        yield return Wait(()=>Button("HordeChoiceButtonA")!=null);Check(Button("HordeChoiceButtonA")!=null,"victory returns to clicker reward choice");
        Button("HordeChoiceButtonA").onClick.Invoke();yield return Wait(()=>ProgressPrefs.GetInt("bc_next_horde")==2);
        Check(GameManager.Instance.GoldPerClickBonusPercent>0&&ProgressPrefs.GetInt("bc_next_horde")==2,"permanent bonus credited and milestone advanced once");
        Check(!LocalHordeFlow.Pending&&ProgressPrefs.GetInt("forge_pending_gold")==0,"no stale encounter or duplicate online gold reward");
        yield return new WaitForSecondsRealtime(3.2f);game=GameManager.Instance;
        game.AddBonusGold(HordeManager.Instance.NextThreshold+1-game.Gold);
        yield return Wait(()=>Session()!=null);session=Session();Check(session.State.players.Count==1,"next encounter resets to solo");
        session.Return();yield return Wait(()=>GameManager.Instance!=null&&SceneManager.GetActiveScene().name=="SampleScene");
        yield return Wait(()=>ProgressPrefs.GetInt("bc_next_horde")==3);
        Check(GameManager.Instance.Gold<251&&ProgressPrefs.GetInt("bc_next_horde")==3,"leaving defense applies defeat penalty and advances milestone");
        Check(!LocalHordeFlow.Pending,"defeat outcome consumed once");
    }
}
#endif
