#if UNITY_EDITOR || DEVELOPMENT_BUILD || QA_CAPTURE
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
        ProgressPrefs.SetInt("fc_defense_tutorial_v1",1);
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
        var firstController=InputSystem.AddDevice<Gamepad>();InputSystem.QueueStateEvent(firstController,new GamepadState().WithButton(GamepadButton.Start));yield return null;yield return null;
        var firstField=typeof(ForgeDefenseSession).GetField("firstPad",BindingFlags.Instance|BindingFlags.NonPublic);Check((Gamepad)firstField.GetValue(session)==firstController,"additional controller claims player one");
        InputSystem.RemoveDevice(firstController);var restoredFirst=InputSystem.AddDevice<Gamepad>();InputSystem.QueueStateEvent(restoredFirst,new GamepadState().WithButton(GamepadButton.Start));yield return null;yield return null;
        Check((Gamepad)firstField.GetValue(session)==restoredFirst&&session.State.players.Count==2,"player one controller reconnects without duplicating players");InputSystem.RemoveDevice(restoredFirst);

        var sim=(ForgeSimulation)typeof(ForgeDefenseSession).GetField("simulation",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(session);
        for(int i=0;i<15000&&sim.State.phase<MatchPhase.Victory;i++)
        {foreach(var enemy in sim.State.enemies)enemy.health=0;sim.Tick(.05f);}
        Check(session.State.phase==MatchPhase.Victory,"local encounter reaches victory");yield return null;yield return null;
        var resultView=FindAnyObjectByType<ForgeDefenseView>();var resultPanel=(RectTransform)typeof(ForgeDefenseView).GetField("result",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(resultView);var selected=UnityEngine.EventSystems.EventSystem.current.currentSelectedGameObject;
        Check(selected!=null&&selected.transform.IsChildOf(resultPanel),"result focuses return action for controller");
        var detail=(Text)typeof(ForgeDefenseView).GetField("resultDetail",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(resultView);Check(!detail.text.Contains("OURO")&&detail.text.Contains("melhoria"),"local result promises the actual permanent reward");InputSystem.RemoveDevice(replacement);session.Return();
        yield return Wait(()=>Button("HordeChoiceButtonA")!=null);Check(Button("HordeChoiceButtonA")!=null,"victory returns to clicker reward choice");
        Check(UnityEngine.EventSystems.EventSystem.current.currentSelectedGameObject==Button("HordeChoiceButtonA").gameObject,"returning to clicker focuses reward for controller");
        var rewardPad=InputSystem.AddDevice<Gamepad>();InputSystem.QueueStateEvent(rewardPad,new GamepadState().WithButton(GamepadButton.South));yield return new WaitForSecondsRealtime(.2f);InputSystem.QueueStateEvent(rewardPad,new GamepadState());
        yield return Wait(()=>ProgressPrefs.GetInt("bc_next_horde")==2);Check(ProgressPrefs.GetInt("bc_next_horde")==2,"controller confirms reward after scene transition");InputSystem.RemoveDevice(rewardPad);
        Check(GameManager.Instance.GoldPerClickBonusPercent>0&&ProgressPrefs.GetInt("bc_next_horde")==2,"permanent bonus credited and milestone advanced once");
        Check(!LocalHordeFlow.Pending&&ProgressPrefs.GetInt("forge_pending_gold")==0,"no stale encounter or duplicate online gold reward");
        yield return new WaitForSecondsRealtime(3.2f);game=GameManager.Instance;
        game.AddBonusGold(HordeManager.Instance.NextThreshold+1-game.Gold);
        yield return Wait(()=>Session()!=null);session=Session();Check(session.State.players.Count==1,"next encounter resets to solo");
        session.TestInput=()=> (Vector2.zero,false);
        var keyboard=InputSystem.AddDevice<Keyboard>();InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.F2));yield return null;yield return null;
        Check(session.State.players.Count==2,"F2 joins second keyboard player");InputSystem.QueueStateEvent(keyboard,new KeyboardState());
        yield return new WaitForSecondsRealtime(3.3f);var second=session.State.players[1];var secondBefore=second.position;
        InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.RightArrow,Key.RightShift));yield return new WaitForSecondsRealtime(.2f);
        Check(second.position.x>secondBefore.x&&second.dashCooldown>0,"second keyboard movement and dash work");
        InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.Enter));yield return new WaitForSecondsRealtime(.5f);Check(second.attackId>0,"second keyboard attacks independently");
        session.State.enemies.Clear();session.State.players[0].health=0;second.position=session.State.players[0].position+Vector2.right*.5f;
        InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.RightCtrl));yield return new WaitForSecondsRealtime(1.8f);Check(session.State.players[0].health>0,"keyboard partner reanimates fallen player");
        InputSystem.QueueStateEvent(keyboard,new KeyboardState());
        var view=FindAnyObjectByType<ForgeDefenseView>();typeof(ForgeDefenseView).GetMethod("ToggleHelp",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(view,null);
        var frozen=second.position;InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.RightArrow));yield return new WaitForSecondsRealtime(.3f);Check(session.LocalPaused&&second.position==frozen,"help blocks live keyboard movement");
        typeof(ForgeDefenseView).GetMethod("ToggleHelp",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(view,null);InputSystem.QueueStateEvent(keyboard,new KeyboardState());
        session.State.players[0].health=0;second.health=0;yield return new WaitForSecondsRealtime(.2f);Check(session.State.phase==MatchPhase.Defeat,"both fallen players resolve defeat");InputSystem.RemoveDevice(keyboard);
        session.Return();yield return Wait(()=>GameManager.Instance!=null&&SceneManager.GetActiveScene().name=="SampleScene");
        yield return Wait(()=>ProgressPrefs.GetInt("bc_next_horde")==3);
        Check(GameManager.Instance.Gold<251&&ProgressPrefs.GetInt("bc_next_horde")==3,"leaving defense applies defeat penalty and advances milestone");
        Check(!LocalHordeFlow.Pending,"defeat outcome consumed once");
        yield return new WaitForSecondsRealtime(3.2f);game=GameManager.Instance;game.AddBonusGold(HordeManager.Instance.NextThreshold+1-game.Gold);yield return Wait(()=>Session()!=null);session=Session();session.Return();yield return Wait(()=>GameManager.Instance!=null);yield return Wait(()=>ProgressPrefs.GetInt("bc_next_horde")==4);Check(ProgressPrefs.GetInt("bc_next_horde")==4&&!LocalHordeFlow.Pending,"abandoning a new encounter resolves once");
    }
}
#endif
