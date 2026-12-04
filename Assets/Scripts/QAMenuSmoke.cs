#if UNITY_EDITOR || DEVELOPMENT_BUILD || QA_CAPTURE
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed class QAMenuSmoke : MonoBehaviour
{
    string folder, mode;
    int checks;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Launch()
    {
        var a = Environment.GetCommandLineArgs();
        int i = Array.IndexOf(a, "-qaMenu");
        if (i < 0)
            return;
        if (Array.IndexOf(a, "-reviewProfile") < 0)
            throw new Exception("QA profile required");
        var o = new GameObject("Menu QA");
        DontDestroyOnLoad(o);
        var t = o.AddComponent<QAMenuSmoke>();
        t.folder = a[i + 1];
        t.mode = a[i + 2];
        Application.runInBackground = true;
    }

    void Check(bool ok, string m)
    {
        if (!ok)
        {
            File.WriteAllText(Path.Combine(folder, "failed.txt"), m);
            throw new Exception("QA_MENU_FAILED " + m);
        }

        checks++;
        Debug.Log("QA_MENU_CHECK " + m);
    }

    Button Find(string name)
    {
        foreach (var b in FindObjectsByType<Button>(FindObjectsSortMode.None))
            if (b.name == name)
                return b;
        return null;
    }

    IEnumerator Start()
    {
        Directory.CreateDirectory(folder);
        yield return new WaitForSecondsRealtime(3);
        Canvas.ForceUpdateCanvases();
        var play = Find("StartButton");
        var quit = Find("QuitButton");
        Check(play != null && quit != null, "play and quit active");
        var settings = FindAnyObjectByType<GameSettingsMenu>();
        Check(settings != null && settings.OpenButton != null, "settings available");
        foreach (var b in new[]
        {
            play,
            settings.OpenButton,
            quit
        }

        )
        {
            var r = b.GetComponent<RectTransform>();
            var c = b.GetComponentInParent<Canvas>();
            Camera cam = c.renderMode == RenderMode.ScreenSpaceOverlay ? null : c.worldCamera;
            var center = RectTransformUtility.WorldToScreenPoint(cam, r.TransformPoint(r.rect.center));
            Check(Mathf.Abs(center.x - Screen.width * .5f) < 2, "centered " + b.name);
            var corners = new Vector3[4];
            r.GetWorldCorners(corners);
            foreach (var p in corners)
            {
                var s = RectTransformUtility.WorldToScreenPoint(cam, p);
                Check(s.x >= 0 && s.x <= Screen.width && s.y >= 0 && s.y <= Screen.height, "visible bounds " + b.name);
            }

            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = center }, hits);
            Check(hits.Count > 0 && hits[0].gameObject.GetComponentInParent<Button>() == b, "center click reaches " + b.name);
        }

        Check(play.transform.position.y > quit.transform.position.y, "play above quit");
        Check(Find("CoopButton") == null, "no stale online menu button");
        yield return new WaitForEndOfFrame();
        var image = ScreenCapture.CaptureScreenshotAsTexture();
        if (image != null)
        {
            File.WriteAllBytes(Path.Combine(folder, "menu.png"), image.EncodeToPNG());
            Destroy(image);
        }

        settings.OpenButton.onClick.Invoke();
        yield return null;
        Check(settings.Panel.activeSelf, "settings opens");
        Check(!play.interactable && !quit.interactable, "settings blocks background menu navigation");
        var help = settings.Panel.transform.Find("SettingsWindow/Controls").GetComponent<Text>();
        Check(help.cachedTextGenerator.GetPreferredHeight(help.text, help.GetGenerationSettings(help.rectTransform.rect.size)) <= help.rectTransform.rect.height, "help text is not truncated");
        Check(settings.OpenButton.GetComponentInChildren<Text>().text == "OP\u00c7\u00d5ES", "menu label has no encoding damage");
        settings.SetVolume(.5f);
        settings.VolumeDown.onClick.Invoke();
        Check(Mathf.Abs(settings.Volume - .4f) < .001f, "volume down works");
        settings.VolumeUp.onClick.Invoke();
        Check(Mathf.Abs(settings.Volume - .5f) < .001f, "volume up works");
        settings.SetVolume(-2);
        Check(settings.Volume == 0, "volume clamps low");
        settings.SetVolume(2);
        Check(settings.Volume == 1, "volume clamps high");
        settings.SetVolume(.36f);
        Check(ProgressPrefs.GetInt(GameSettingsMenu.VolumeKey) == 36, "volume persisted");
        bool fullscreen = Screen.fullScreen;
        settings.FullscreenButton.onClick.Invoke();
        yield return new WaitForSecondsRealtime(1);
        Check(Screen.fullScreen != fullscreen, "fullscreen toggles");
        settings.FullscreenButton.onClick.Invoke();
        yield return new WaitForSecondsRealtime(1);
        Check(Screen.fullScreen == fullscreen, "fullscreen returns");
        yield return new WaitForEndOfFrame();
        var settingsImage = ScreenCapture.CaptureScreenshotAsTexture();
        if (settingsImage != null)
        {
            File.WriteAllBytes(Path.Combine(folder, "settings.png"), settingsImage.EncodeToPNG());
            Destroy(settingsImage);
        }

        settings.CloseButton.onClick.Invoke();
        yield return null;
        Check(!settings.Panel.activeSelf, "settings closes");
        Check(play.interactable && quit.interactable, "closing settings restores menu navigation");
        if (mode == "clicker")
        {
            play.onClick.Invoke();
            yield return new WaitForSecondsRealtime(3);
            Check(GameManager.Instance != null && UIManager.Instance != null, "clicker loaded before exit");
            File.WriteAllText(Path.Combine(folder, "quit-requested.txt"), "QA_MENU_PASSED checks=" + checks + " exit=clicker");
            UIManager.Instance.quitButton.onClick.Invoke();
        }
        else
        {
            File.WriteAllText(Path.Combine(folder, "quit-requested.txt"), "QA_MENU_PASSED checks=" + checks + " exit=menu");
            quit.onClick.Invoke();
        }

        yield return new WaitForSecondsRealtime(3);
        File.WriteAllText(Path.Combine(folder, "failed.txt"), "Quit failed to terminate player");
        Application.Quit(1);
    }
}
#endif
