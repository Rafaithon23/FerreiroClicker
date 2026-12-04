#if UNITY_EDITOR || DEVELOPMENT_BUILD || QA_CAPTURE
using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class QACampaignSmoke : MonoBehaviour
{
    string folder;
    int checks;
    Mouse mouse;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Launch()
    {
        var a = Environment.GetCommandLineArgs();
        int i = Array.IndexOf(a, "-qaCampaign");
        if (i < 0)
            return;
        if (Array.IndexOf(a, "-reviewProfile") < 0)
            throw new Exception("QA profile required");
        var o = new GameObject("Campaign QA");
        DontDestroyOnLoad(o);
        o.AddComponent<QACampaignSmoke>().folder = a[i + 1];
        Application.runInBackground = true;
        InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
    }

    void Check(bool ok, string label)
    {
        Debug.Log("QA_CAMPAIGN " + label + " = " + ok);
        if (!ok)
        {
            File.WriteAllText(Path.Combine(folder, "failed.txt"), label);
            throw new Exception(label);
        }

        checks++;
    }

    Button Button(string name)
    {
        foreach (var b in FindObjectsByType<Button>(FindObjectsSortMode.None))
            if (b.name == name)
                return b;
        return null;
    }

    IEnumerator Start()
    {
        Directory.CreateDirectory(folder);
        mouse = InputSystem.AddDevice<Mouse>();
        ProgressPrefs.SetInt("bc_intro_complete", 1);
        ProgressPrefs.SetInt(GameSettingsMenu.VolumeKey, 36);
        yield return new WaitForSecondsRealtime(3);
        Button("StartButton").onClick.Invoke();
        yield return new WaitForSecondsRealtime(3);
        var game = GameManager.Instance;
        game.ResetProgress();
        typeof(HordeManager).GetField("nextThreshold", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).SetValue(HordeManager.Instance, double.MaxValue);
        game.AddBonusGold(10000000);
        Check(game.TryBuyUpgrade("assistant") && game.TryBuyUpgrade("hammer_tier2") && game.TryBuyUpgrade("hammer_tier3"), "legendary progression purchasable");
        Check(game.TryCompleteCampaign(4), "final campaign condition completes");
        yield return new WaitForEndOfFrame();
        yield return null;
        Check(GameObject.Find("CampaignVictory") != null && Button("VictoryMenuButton") != null && Button("VictoryRestartButton") != null, "victory offers menu and replay");
        var pickup = FindAnyObjectByType<HammerPickup>();
        Check(!pickup.visual.enabled, "victory hides interactive stand");
        double gold = game.Gold;
        yield return new WaitForSecondsRealtime(.5f);
        Check(game.Gold == gold, "completed campaign stops production");
        Vector2 point = Camera.main.WorldToScreenPoint(pickup.GetComponent<Collider2D>().bounds.center);
        InputSystem.QueueStateEvent(mouse, new MouseState { position = point, buttons = 1 });
        yield return new WaitForSecondsRealtime(.1f);
        InputSystem.QueueStateEvent(mouse, new MouseState { position = new Vector2(Screen.width - 12, Screen.height * .5f) });
        yield return null;
        Check(!HammerFollowMouse.Instance.IsHolding, "victory blocks pickup through modal");
        yield return new WaitForEndOfFrame();
        var image = ScreenCapture.CaptureScreenshotAsTexture();
        Check(image != null, "campaign screenshot captured");
        File.WriteAllBytes(Path.Combine(folder, "campaign-victory.png"), image.EncodeToPNG());
        Destroy(image);
        Button("VictoryMenuButton").onClick.Invoke();
        yield return new WaitForSecondsRealtime(3);
        Check(SceneManager.GetActiveScene().name == "MainMenu", "victory returns to menu");
        Button("StartButton").onClick.Invoke();
        yield return new WaitForSecondsRealtime(3);
        Check(GameManager.Instance.CampaignCompleted && GameObject.Find("CampaignVictory") != null, "campaign completion persists on reload");
        Button("VictoryRestartButton").onClick.Invoke();
        yield return new WaitForSecondsRealtime(3);
        Check(GameManager.Instance != null && !GameManager.Instance.CampaignCompleted && GameManager.Instance.Gold == 0 && GameManager.Instance.HammerTier == 1, "new game resets progress and resumes clicker");
        Check(ProgressPrefs.GetInt(GameSettingsMenu.VolumeKey) == 36, "new game preserves audio setting");
        Check(GameObject.Find("CampaignVictory") == null && FindAnyObjectByType<HammerPickup>().visual.enabled, "new game removes victory modal and restores stand");
        File.WriteAllText(Path.Combine(folder, "passed.txt"), "QA_CAMPAIGN_PASSED checks=" + checks);
        InputSystem.RemoveDevice(mouse);
        Application.Quit();
    }
}
#endif
