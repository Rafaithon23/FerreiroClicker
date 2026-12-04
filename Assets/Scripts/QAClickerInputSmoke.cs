#if UNITY_EDITOR || DEVELOPMENT_BUILD || QA_CAPTURE
using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;

public sealed class QAClickerInputSmoke : MonoBehaviour
{
    string folder;
    Mouse mouse;
    int checks;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Launch()
    {
        var a = Environment.GetCommandLineArgs();
        int i = Array.IndexOf(a, "-qaClickerInput");
        if (i < 0)
            return;
        if (Array.IndexOf(a, "-reviewProfile") < 0)
            throw new Exception("QA profile required");
        var o = new GameObject("Input QA");
        DontDestroyOnLoad(o);
        o.AddComponent<QAClickerInputSmoke>().folder = a[i + 1];
        Application.runInBackground = true;
        InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
    }

    void Check(bool ok, string label)
    {
        Debug.Log("QA_INPUT " + label + " = " + ok);
        if (!ok)
        {
            File.WriteAllText(Path.Combine(folder, "failed.txt"), label);
            throw new Exception(label);
        }

        checks++;
    }

    IEnumerator Click(Vector2 position)
    {
        InputSystem.QueueStateEvent(mouse, new MouseState { position = position });
        yield return null;
        yield return null;
        InputSystem.QueueStateEvent(mouse, new MouseState { position = position, buttons = 1 });
        yield return new WaitForSecondsRealtime(.1f);
        InputSystem.QueueStateEvent(mouse, new MouseState { position = position });
        yield return new WaitForSecondsRealtime(.15f);
    }

    Vector2 Center(Button b)
    {
        var r = b.GetComponent<RectTransform>();
        var c = b.GetComponentInParent<Canvas>();
        return RectTransformUtility.WorldToScreenPoint(c.renderMode == RenderMode.ScreenSpaceOverlay ? null : c.worldCamera, r.TransformPoint(r.rect.center));
    }

    IEnumerator Start()
    {
        Directory.CreateDirectory(folder);
        mouse = InputSystem.AddDevice<Mouse>();
        ProgressPrefs.SetInt("bc_intro_complete", 1);
        yield return new WaitForSecondsRealtime(3);
        Button play = null;
        foreach (var b in FindObjectsByType<Button>(FindObjectsSortMode.None))
            if (b.name == "StartButton")
                play = b;
        yield return Click(Center(play));
        yield return new WaitForSecondsRealtime(3);
        Check(GameManager.Instance != null, "mouse click starts game");
        GameManager.Instance.ResetProgress();
        foreach (var button in FindObjectsByType<Button>(FindObjectsSortMode.None))
        {
            if (button.name != "ShopButton" && button.name != "QuitButton") continue;
            var corners = new Vector3[4];
            button.GetComponent<RectTransform>().GetWorldCorners(corners);
            var canvas = button.GetComponentInParent<Canvas>();
            bool inside = true;
            foreach (var corner in corners)
            {
                var screen = RectTransformUtility.WorldToScreenPoint(canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera, corner);
                inside &= screen.x >= 0 && screen.x <= Screen.width && screen.y >= 0 && screen.y <= Screen.height;
            }
            Check(inside, button.name + " stays fully inside window");
        }
        var pickup = FindAnyObjectByType<HammerPickup>();
        var point = (Vector2)Camera.main.WorldToScreenPoint(pickup.GetComponent<Collider2D>().bounds.center);
        yield return Click(point);
        Check(HammerFollowMouse.Instance.IsHolding, "mouse picks up hammer through collider");
        point = Camera.main.WorldToScreenPoint(AnvilClicker.Instance.GetComponent<Collider2D>().bounds.center);
        double before = GameManager.Instance.Gold;
        yield return Click(point);
        Check(GameManager.Instance.Gold > before, "mouse strike awards gold");
        point = Camera.main.WorldToScreenPoint(pickup.GetComponent<Collider2D>().bounds.center);
        yield return Click(point);
        Check(!HammerFollowMouse.Instance.IsHolding, "mouse returns hammer through collider");
        yield return Click(Center(UIManager.Instance.shopButton));
        Check(ShopManager.Instance.IsShopOpen, "mouse opens shop");
        Check(!pickup.visual.enabled, "stand hidden in shop");
        point = Camera.main.WorldToScreenPoint(AnvilClicker.Instance.GetComponent<Collider2D>().bounds.center);
        before = GameManager.Instance.Gold;
        yield return Click(point);
        Check(GameManager.Instance.Gold == before, "shop blocks world gold clicks");
        yield return Click(Center(ShopManager.Instance.closeButton));
        Check(!ShopManager.Instance.IsShopOpen, "mouse closes shop");
        Check(pickup.visual.enabled, "stand restored after shop");
        yield return new WaitForEndOfFrame();
        var image = ScreenCapture.CaptureScreenshotAsTexture();
        if (image != null)
        {
            File.WriteAllBytes(Path.Combine(folder, "clicker.png"), image.EncodeToPNG());
            Destroy(image);
        }

        File.WriteAllText(Path.Combine(folder, "passed.txt"), "QA_INPUT_PASSED checks=" + checks);
        InputSystem.RemoveDevice(mouse);
        Application.Quit();
    }
}
#endif
