using System;
using ForgeDefense;
using UnityEditor;
using UnityEngine;

public static class LocalHordeTests
{
    static int count;
    static void Check(bool ok,string name){if(!ok)throw new Exception(name);count++;Debug.Log("LOCAL_CHECK "+name);}
    [MenuItem("Tools/Local Horde/Validate and Build")]
    public static void Run()
    {
        count=0;
        var solo=new ForgeSimulation();Check(!solo.StartLocal(),"empty arena cannot start");solo.AddPlayer(0,1);
        Check(solo.StartLocal(),"solo starts without network or partner");Check(!solo.StartLocal(),"double start rejected");
        for(int i=0;i<100;i++)solo.Tick(.05f);
        Check(solo.State.phase==MatchPhase.Fighting&&solo.State.players.Count==1,"solo wave advances");
        Check(solo.JoinLocal(1,3),"second player joins during combat");
        Check(solo.Find(1).tier==3&&solo.Find(1).health==100,"late join receives equipped tier and health");
        Check(!solo.JoinLocal(1,1)&&!solo.JoinLocal(2,1),"duplicate and third player rejected");
        solo.State.enemies.Clear();var before0=solo.Find(0).position;var before1=solo.Find(1).position;
        solo.Input(0,Vector2.left,false);solo.Input(1,Vector2.up,false);solo.Tick(.05f);
        Check(solo.Find(0).position.x<before0.x&&solo.Find(1).position.y>before1.y,"local fighters move independently");
        var win=new ForgeSimulation();win.AddPlayer(0,1);win.StartLocal();
        for(int i=0;i<10000&&win.State.phase<MatchPhase.Victory;i++){foreach(var e in win.State.enemies)e.health=0;win.Tick(.05f);}
        Check(win.State.phase==MatchPhase.Victory&&win.State.completedWaves==5,"solo reaches final victory");
        Check(!win.JoinLocal(1,1),"joining after result rejected");
        var lose=new ForgeSimulation();lose.AddPlayer(0,1);lose.StartLocal();
        for(int i=0;i<10000&&lose.State.phase<MatchPhase.Victory;i++)lose.Tick(.05f);
        Check(lose.State.phase==MatchPhase.Defeat,"solo defeat resolves");
        using(ProgressPrefs.TestProfile("local_flow_"+Guid.NewGuid().ToString("N")))
        {
            ProgressPrefs.SetInt(LocalHordeFlow.EncounterKey,4);Check(LocalHordeFlow.Pending,"encounter survives preferences");
            LocalHordeFlow.Finish(true);LocalHordeFlow.Finish(false);Check(LocalHordeFlow.Result==1,"outcome cannot be overwritten");
            LocalHordeFlow.Clear();Check(!LocalHordeFlow.Pending&&LocalHordeFlow.Result==0,"consumed encounter clears");
        }
        ForgeSetup.SmokeTests();ForgeGameplayTests.Run();
        Debug.Log("LOCAL_HORDE_TESTS_PASSED checks="+count);
        ForgeSetup.Build();
    }
}
