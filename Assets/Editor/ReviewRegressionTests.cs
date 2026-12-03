using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using ForgeDefense;
public static class ReviewRegressionTests
{
    static readonly BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
    public static readonly List<string> Passed=new List<string>();
    static object Call(object target,string method,params object[] args)=>target.GetType().GetMethod(method,Flags).Invoke(target,args);
    static void Check(bool ok,string name){if(!ok)throw new Exception("Review regression failed: "+name);Passed.Add(name);}
    static GameManager NewGame(){var go=new GameObject("Isolated economy test");go.hideFlags=HideFlags.HideAndDontSave;var g=go.AddComponent<GameManager>();if(GameManager.Instance!=g)Call(g,"Awake");return g;}
    static void DisposeGame(GameManager game){if(game==null)return;Call(game,"OnDestroy");UnityEngine.Object.DestroyImmediate(game.gameObject);}
    public static void Run()
    {
        Passed.Clear();if(GameManager.Instance!=null)throw new Exception("Stop Play Mode before isolated tests");
        using(ProgressPrefs.TestProfile("regression_"+Guid.NewGuid().ToString("N")))
        {
            GameManager game=null;GameObject other=null,anvil=null,hordeObject=null,canvasObject=null,cameraObject=null;
            try
            {
                ProgressPrefs.SetString("bc_gold","broken-save");ProgressPrefs.SetString("bc_total_gold_earned","NaN");ProgressPrefs.SetString("bc_horde_click_bonus_pct","Infinity");
                ProgressPrefs.SetInt("up_hammer_level",-20);ProgressPrefs.SetInt("up_crit_level",999);ProgressPrefs.SetInt("up_assistant_level",2);ProgressPrefs.SetString("up_assistant_cost","-1");
                game=NewGame();Check(game.Gold==0&&game.TotalGoldEarned==0,"corrupt save loads safely");Check(game.GetUpgrade("hammer").level==0&&game.GetUpgrade("crit").level==10,"saved upgrade levels respect bounds");
                Check(game.GetUpgrade("assistant").currentCost==38,"invalid price rebuilt using purchase rounding");
                game.AddBonusGold(125);game.RegisterHit();double earned=game.Gold;DisposeGame(game);game=NewGame();Check(game.Gold==earned,"scene destruction saves recent gold");
                game.AddBonusGold(double.NaN);game.RemoveGold(double.PositiveInfinity);Check(game.Gold==earned,"nonfinite economy inputs rejected");
                Check(!game.TryBuyUpgrade("missing")&&!game.IsUnlocked(game.GetUpgrade("forge")),"missing and locked purchases rejected");
                var hammer=game.GetUpgrade("hammer");hammer.currentCost=double.NaN;Check(!game.CanBuy(hammer),"invalid upgrade price cannot be purchased");hammer.currentCost=10;
                double before=game.Gold;Check(game.TryBuyUpgrade("hammer")&&game.Gold==before-10&&hammer.level==1&&hammer.currentCost==12,"purchase charges once and rounds next price");
                var reward=new ForgeState{phase=MatchPhase.Victory,matchId=Guid.NewGuid().ToString("N"),reward=625};ForgeProgress.RecordReward(reward);ForgeProgress.RecordReward(reward);
                Check(ProgressPrefs.GetInt("forge_pending_gold")==625,"coop receipt credited once");before=game.Gold;ForgeProgress.ApplyPending(game);ForgeProgress.ApplyPending(game);Check(game.Gold==before+625&&!ProgressPrefs.HasKey("forge_pending_gold"),"pending coop gold applied once");
                ProgressPrefs.SetInt("review_unrelated_setting",42);game.ResetProgress();Check(ProgressPrefs.GetInt("review_unrelated_setting")==42&&game.Gold==0,"reset preserves unrelated preferences");
                hordeObject=new GameObject("Pending horde test");var horde=hordeObject.AddComponent<HordeManager>();ProgressPrefs.SetInt("bc_next_horde",1);Call(horde,"InitThresholdState",10000d);
                Check((double)typeof(HordeManager).GetField("nextThreshold",Flags).GetValue(horde)<=10000,"reload does not skip pending horde");
                anvil=new GameObject("Anvil collision test");anvil.transform.position=new Vector3(1000,1000,0);var box=anvil.AddComponent<BoxCollider2D>();box.size=Vector2.one*2;var clicker=anvil.AddComponent<AnvilClicker>();typeof(AnvilClicker).GetField("anvilCollider",Flags).SetValue(clicker,box);
                other=new GameObject("Overlapping collider");other.transform.position=new Vector3(1001.1f,1000,-10);other.AddComponent<BoxCollider2D>().size=Vector2.one*2;Physics2D.SyncTransforms();
                Check((bool)Call(clicker,"IsHammerHeadTouchingAnvil",new Vector3(1001.1f,1000,0)),"anvil contact survives overlapping collider");box.enabled=false;
                Check(!(bool)Call(clicker,"IsHammerHeadTouchingAnvil",new Vector3(1000,1000,0)),"disabled anvil cannot be hit");
                canvasObject=new GameObject("Camera UI test",typeof(Canvas));var canvas=canvasObject.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceCamera;cameraObject=new GameObject("UI test camera",typeof(Camera));canvas.worldCamera=cameraObject.GetComponent<Camera>();
                var button=new GameObject("UI test button",typeof(RectTransform),typeof(Image),typeof(Button),typeof(HammerClickTarget));button.transform.SetParent(canvasObject.transform,false);var target=button.GetComponent<HammerClickTarget>();
                Check(typeof(HammerClickTarget).GetProperty("EventCamera",Flags).GetValue(target)==canvas.worldCamera,"hammer UI uses canvas camera");
                Check(UIManager.FormatNumber(double.NaN)=="0"&&UIManager.FormatNumber(1e30).Length<15,"large and invalid gold remain readable");
            }
            finally
            {
                if(other!=null)UnityEngine.Object.DestroyImmediate(other);if(anvil!=null)UnityEngine.Object.DestroyImmediate(anvil);if(hordeObject!=null)UnityEngine.Object.DestroyImmediate(hordeObject);
                if(canvasObject!=null)UnityEngine.Object.DestroyImmediate(canvasObject);if(cameraObject!=null)UnityEngine.Object.DestroyImmediate(cameraObject);DisposeGame(game);
            }
        }
        Debug.Log("REVIEW_REGRESSION_PASSED count="+Passed.Count);
    }
}
