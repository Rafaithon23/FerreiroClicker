#if UNITY_EDITOR || DEVELOPMENT_BUILD || QA_CAPTURE
using System;
using System.Collections;
using System.IO;
using ForgeDefense;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class QAReportedBugsSmoke : MonoBehaviour
{
    string folder;
    int checks;
    Mouse mouse;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Launch()
    {
        var args = Environment.GetCommandLineArgs();
        int index = Array.IndexOf(args, "-qaReportedBugs");
        if (index < 0) return;
        if (Array.IndexOf(args, "-reviewProfile") < 0) throw new Exception("Isolated QA profile required");
        ProgressPrefs.SetInt("bc_intro_complete", 1);
        ProgressPrefs.SetInt("fc_defense_tutorial_v1", 1);
        var go = new GameObject("Reported bugs regression");
        DontDestroyOnLoad(go);
        go.AddComponent<QAReportedBugsSmoke>().folder = args[index + 1];
        Application.runInBackground = true;
        InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
    }

    void Check(bool ok, string name)
    {
        Debug.Log("QA_REPORTED " + name + " = " + ok);
        if (!ok)
        {
            File.WriteAllText(Path.Combine(folder, "failed.txt"), name);
            throw new Exception(name);
        }
        checks++;
    }

    static Rect Bounds(RectTransform rect)
    {
        var corners = new Vector3[4];
        rect.GetWorldCorners(corners);
        return Rect.MinMaxRect(corners[0].x, corners[0].y, corners[2].x, corners[2].y);
    }

    IEnumerator Capture(string name)
    {
        yield return new WaitForEndOfFrame();
        var image = ScreenCapture.CaptureScreenshotAsTexture();
        File.WriteAllBytes(Path.Combine(folder, name + ".png"), image.EncodeToPNG());
        Destroy(image);
    }

    IEnumerator CursorOver(Button button, string screenshot)
    {
        var hand = HammerFollowMouse.Instance;
        var rect = hand.GetComponent<RectTransform>();
        var cursorCanvas = hand.GetComponent<Canvas>();
        Check(cursorCanvas != null && cursorCanvas.overrideSorting && cursorCanvas.sortingOrder == 32000,
            "cursor has independent foreground canvas");
        foreach (var graphic in hand.GetComponentsInChildren<Graphic>(true))
            Check(!graphic.raycastTarget, "cursor never intercepts UI input");
        var target = Bounds(button.GetComponent<RectTransform>()).center;
        var centerOffset = (Vector2)(rect.TransformPoint(rect.rect.center) - rect.position);
        InputSystem.QueueStateEvent(mouse, new MouseState { position = target - hand.offset - centerOffset });
        yield return new WaitForSecondsRealtime(.4f);
        var image = hand.GetComponent<Image>();
        image.enabled = false;
        yield return new WaitForEndOfFrame();
        var before = ScreenCapture.CaptureScreenshotAsTexture();
        image.enabled = true;
        yield return null;
        yield return new WaitForEndOfFrame();
        var after = ScreenCapture.CaptureScreenshotAsTexture();
        var region = Bounds(button.GetComponent<RectTransform>());
        int differences = 0;
        for (int y = Mathf.Max(0, (int)region.yMin); y < Mathf.Min(Screen.height, region.yMax); y++)
            for (int x = Mathf.Max(0, (int)region.xMin); x < Mathf.Min(Screen.width, region.xMax); x++)
                if (before.GetPixel(x, y) != after.GetPixel(x, y)) differences++;
        Check(differences > 20, "cursor is visibly drawn above the opaque button");
        File.WriteAllBytes(Path.Combine(folder, screenshot + ".png"), after.EncodeToPNG());
        Destroy(before);
        Destroy(after);
    }

    IEnumerator Start()
    {
        Directory.CreateDirectory(folder);
        mouse = InputSystem.AddDevice<Mouse>();
        yield return new WaitForSecondsRealtime(3);
        var settings = FindAnyObjectByType<GameSettingsMenu>();
        yield return CursorOver(settings.OpenButton, "01-cursor-menu");
        settings.OpenButton.onClick.Invoke();
        yield return null;
        yield return CursorOver(settings.VolumeUp, "02-cursor-settings");
        settings.CloseButton.onClick.Invoke();
        foreach (var button in FindObjectsByType<Button>(FindObjectsSortMode.None))
            if (button.name == "StartButton") { button.onClick.Invoke(); break; }
        yield return new WaitForSecondsRealtime(3);
        var game = GameManager.Instance;
        game.ResetProgress();
        game.AddBonusGold(99);
        yield return null;
        Check(SceneManager.GetActiveScene().name == "SampleScene", "99 cumulative gold does not start first defense");
        ShopManager.Instance.ToggleShop();
        yield return null;
        var shop = ShopManager.Instance;
        var window = shop.shopPanel.transform.Find("ShopWindow");
        string[] names = { "HeaderMartelo", "HeaderOficina", "HeaderResistencia", "HeaderMarteloLendario" };
        foreach (var name in names)
        {
            var label = (RectTransform)window.Find(name);
            var plaque = (RectTransform)window.Find(name + "_Plaque");
            var labelBounds = Bounds(label);
            var plaqueBounds = Bounds(plaque);
            Check(plaqueBounds.Contains(labelBounds.min) && plaqueBounds.Contains(labelBounds.max), name + " text fits plaque");
            foreach (var card in shop.cards)
                Check(!plaqueBounds.Overlaps(Bounds(card.button.GetComponent<RectTransform>())), name + " does not overlap " + card.upgradeId);
        }
        yield return CursorOver(shop.closeButton, "03-cursor-shop");
        InputSystem.QueueStateEvent(mouse, new MouseState { position = new Vector2(Screen.width + 200, 0) });
        yield return new WaitForSecondsRealtime(.3f);
        yield return Capture("04-shop-layout");
        shop.CloseShop();
        game.RemoveGold(40);
        yield return new WaitForSecondsRealtime(.3f);
        Check(game.TotalGoldEarned == 99 && game.Gold == 59, "spending does not erase cumulative progress");
        var progress = GameObject.Find("DefenseProgress").GetComponent<Text>();
        Check(progress.text.Contains("Faltam 1"), "HUD shows exact remaining gold");
        yield return Capture("05-defense-progress");
        game.AddBonusGold(1);
        yield return new WaitForSecondsRealtime(2);
        Check(SceneManager.GetActiveScene().name == "ForgeDefense" && FindAnyObjectByType<ForgeDefenseSession>().IsLocal,
            "100 cumulative gold starts local defense even with only 60 in wallet");
        Check(ProgressPrefs.GetInt(LocalHordeFlow.EncounterKey) == 1, "first encounter persisted once");

        // Reproduce an older save that already passed a milestone before scene startup.
        LocalHordeFlow.Clear();
        ProgressPrefs.SetString("bc_gold", "1100");
        ProgressPrefs.SetString("bc_total_gold_earned", "2138");
        ProgressPrefs.SetInt("bc_next_horde", 3);
        SceneManager.LoadScene("SampleScene");
        yield return new WaitForSecondsRealtime(2);
        Check(SceneManager.GetActiveScene().name == "ForgeDefense" && ProgressPrefs.GetInt(LocalHordeFlow.EncounterKey) == 3,
            "legacy save already above third milestone starts defense on load");
        LocalHordeFlow.Clear();
        ProgressPrefs.SetString("bc_gold", "50");
        ProgressPrefs.SetString("bc_total_gold_earned", "4999");
        ProgressPrefs.SetInt("bc_next_horde", 5);
        SceneManager.LoadScene("SampleScene");
        yield return new WaitForSecondsRealtime(.5f);
        game = GameManager.Instance;
        Check(HordeManager.Instance.HordeNumber == 5 && HordeManager.Instance.NextThreshold == 5000,
            "saved next milestone is retained");
        game.ResetProgress();
        yield return null;
        yield return null;
        Check(HordeManager.Instance.HordeNumber == 1 && HordeManager.Instance.NextThreshold == 100,
            "reset also updates milestone in the live scene");
        game.AddBonusGold(99);
        Check(game.TryBuyUpgrade("assistant"), "worker purchase succeeds below first milestone");
        yield return new WaitForSecondsRealtime(3);
        Check(SceneManager.GetActiveScene().name == "ForgeDefense", "passive production also triggers cumulative milestone");
        File.WriteAllText(Path.Combine(folder, "passed.txt"), "QA_REPORTED_BUGS_PASSED checks=" + checks);
        InputSystem.RemoveDevice(mouse);
        Application.Quit();
    }
}
#endif
