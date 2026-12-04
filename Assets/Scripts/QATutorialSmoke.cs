#if UNITY_EDITOR || DEVELOPMENT_BUILD || QA_CAPTURE
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using ForgeDefense;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class QATutorialSmoke : MonoBehaviour
{
    string folder;
    int checks;
    Mouse mouse;
    Keyboard keyboard;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Launch()
    {
        var a = Environment.GetCommandLineArgs();
        int i = Array.IndexOf(a, "-qaTutorial");
        if (i < 0)
            return;
        if (Array.IndexOf(a, "-reviewProfile") < 0)
            throw new Exception("QA profile required");
        var o = new GameObject("Tutorial QA");
        DontDestroyOnLoad(o);
        o.AddComponent<QATutorialSmoke>().folder = a[i + 1];
        Application.runInBackground = true;
        InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
    }

    void Check(bool ok, string label)
    {
        Debug.Log("QA_TUTORIAL " + label + " = " + ok);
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

    IEnumerator Wait(Func<bool> ready)
    {
        float end = Time.realtimeSinceStartup + 15;
        while (!ready() && Time.realtimeSinceStartup < end)
            yield return null;
        Check(ready(), "wait condition resolved");
    }

    IEnumerator Click(Vector2 p)
    {
        InputSystem.QueueStateEvent(mouse, new MouseState { position = p });
        yield return null;
        yield return null;
        InputSystem.QueueStateEvent(mouse, new MouseState { position = p, buttons = 1 });
        yield return new WaitForSecondsRealtime(.1f);
        InputSystem.QueueStateEvent(mouse, new MouseState { position = p });
        yield return new WaitForSecondsRealtime(.2f);
    }

    IEnumerator Capture(string name)
    {
        yield return new WaitForEndOfFrame();
        var image = ScreenCapture.CaptureScreenshotAsTexture();
        Check(image != null, "real screenshot " + name);
        File.WriteAllBytes(Path.Combine(folder, name + ".png"), image.EncodeToPNG());
        Destroy(image);
    }

    IEnumerator Start()
    {
        Directory.CreateDirectory(folder);
        mouse = InputSystem.AddDevice<Mouse>();
        keyboard = InputSystem.AddDevice<Keyboard>();
        ProgressPrefs.DeleteKey("bc_intro_complete");
        ProgressPrefs.DeleteKey("fc_clicker_tutorial_step");
        ProgressPrefs.DeleteKey(ForgeDefenseView.DefenseTutorialKey);
        yield return new WaitForSecondsRealtime(3);
        Button("StartButton").onClick.Invoke();
        yield return Wait(() => WorkshopPresentation.Instance != null);
        yield return new WaitForSecondsRealtime(1);
        var intro = WorkshopPresentation.Instance;
        Check(intro.IntroductionStep == 0, "fresh player gets workshop introduction");
        var canvas = intro.GetComponentInParent<Canvas>();
        var tutorialRoot = (RectTransform)typeof(WorkshopPresentation).GetField("intro", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(intro);
        var tutorialBounds = RectTransformUtility.CalculateRelativeRectTransformBounds(canvas.transform, tutorialRoot);
        var goldBounds = RectTransformUtility.CalculateRelativeRectTransformBounds(canvas.transform, canvas.transform.Find("HudPanel"));
        Check(tutorialBounds.min.x >= goldBounds.max.x || tutorialBounds.max.y <= goldBounds.min.y || tutorialBounds.min.y >= goldBounds.max.y, "workshop tutorial does not overlap gold HUD");
        yield return Capture("Tutorial-clicker-1");
        var pickup = FindAnyObjectByType<HammerPickup>();
        yield return Click(Camera.main.WorldToScreenPoint(pickup.GetComponent<Collider2D>().bounds.center));
        Check(intro.IntroductionStep == 1, "pickup advances lesson");
        yield return Click(Camera.main.WorldToScreenPoint(AnvilClicker.Instance.GetComponent<Collider2D>().bounds.center));
        Check(intro.IntroductionStep == 2, "valid hit advances stamina lesson");
        yield return Capture("Tutorial-clicker-resistencia");
        SceneManager.LoadScene("MainMenu");
        yield return new WaitForSecondsRealtime(3);
        Button("StartButton").onClick.Invoke();
        yield return Wait(() => WorkshopPresentation.Instance != null);
        yield return new WaitForSecondsRealtime(1);
        intro = WorkshopPresentation.Instance;
        pickup = FindAnyObjectByType<HammerPickup>();
        Check(intro.IntroductionStep == 2, "interrupted workshop tutorial resumes its lesson");
        Button("TutorialNext").onClick.Invoke();
        yield return null;
        Check(intro.IntroductionStep == 3, "stamina lesson continues to shop");
        if (HammerFollowMouse.Instance.IsHolding)
            yield return Click(Camera.main.WorldToScreenPoint(pickup.GetComponent<Collider2D>().bounds.center));
        UIManager.Instance.shopButton.onClick.Invoke();
        yield return null;
        Check(intro.IntroductionStep == 4, "opening shop advances lesson");
        Check(!((RectTransform)typeof(WorkshopPresentation).GetField("intro", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(intro)).gameObject.activeInHierarchy, "introduction does not overlay shop");
        ShopManager.Instance.CloseShop();
        yield return new WaitForEndOfFrame();
        yield return null;
        yield return Capture("Tutorial-clicker-final");
        Button("TutorialNext").onClick.Invoke();
        Check(intro.IntroductionStep == -1 && ProgressPrefs.GetInt("bc_intro_complete") == 1, "workshop introduction completes and saves");
        InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.F1));
        yield return null;
        yield return null;
        Check(intro.IntroductionStep == 0, "F1 replays introduction");
        InputSystem.QueueStateEvent(keyboard, new KeyboardState());
        Button("TutorialSkip").onClick.Invoke();
        Check(intro.IntroductionStep == -1, "skip closes workshop introduction");
        var game = GameManager.Instance;
        game.AddBonusGold(HordeManager.Instance.NextThreshold + 1 - game.Gold);
        yield return Wait(() => FindAnyObjectByType<ForgeDefenseSession>() != null);
        yield return new WaitForSecondsRealtime(.3f);
        var session = FindAnyObjectByType<ForgeDefenseSession>();
        var view = FindAnyObjectByType<ForgeDefenseView>();
        session.TestInput = () => (Vector2.zero, false);
        Check(session.State.players.Count == 1 && view.OnboardingOpen && session.LocalPaused, "solo gets paused defense tutorial");
        float countdown = session.State.countdown;
        yield return new WaitForSecondsRealtime(.5f);
        Check(session.State.countdown == countdown, "defense countdown waits for tutorial");
        var tags = (List<(Text text, Transform target, float y)>)typeof(ForgeDefenseView).GetField("labels", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(view);
        Check(!tags.Exists(t => t.text != null && t.text.gameObject.activeInHierarchy), "world nameplates cannot overlay tutorial text");
        yield return Capture("Tutorial-defesa-1");
        InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.F2));
        yield return null;
        yield return null;
        Check(session.State.players.Count == 2 && session.LocalPaused, "P2 joins by F2 while tutorial is paused");
        InputSystem.QueueStateEvent(keyboard, new KeyboardState());
        Check(!session.JoinLocal(null, true), "third player cannot join tutorial");
        var pad = InputSystem.AddDevice<Gamepad>();
        Check(UnityEngine.EventSystems.EventSystem.current.currentSelectedGameObject == Button("TutorialNext").gameObject, "tutorial focuses next action for controller");
        InputSystem.QueueStateEvent(pad, new GamepadState().WithButton(GamepadButton.South));
        yield return new WaitForSecondsRealtime(.2f);
        InputSystem.QueueStateEvent(pad, new GamepadState());
        yield return null;
        Check(view.OnboardingPage == 1 && session.LocalPaused, "controller advances defense tutorial");
        yield return Capture("Tutorial-defesa-2");
        Button("TutorialNext").onClick.Invoke();
        yield return null;
        Check(view.OnboardingPage == 2 && session.LocalPaused, "defense page 2");
        yield return Capture("Tutorial-defesa-3");
        Button("TutorialNext").onClick.Invoke();
        yield return null;
        Check(!view.OnboardingOpen && !session.LocalPaused && ProgressPrefs.GetInt(ForgeDefenseView.DefenseTutorialKey) == 1, "defense tutorial finishes and resumes");
        InputSystem.QueueStateEvent(pad, new GamepadState().WithButton(GamepadButton.Select));
        yield return null;
        yield return null;
        InputSystem.QueueStateEvent(pad, new GamepadState());
        yield return null;
        Check(session.LocalPaused, "controller select opens help and pauses combat");
        foreach (var b in FindObjectsByType<Button>(FindObjectsSortMode.None))
            if (b.transform.parent.name == "REVER TUTORIAL")
            {
                b.onClick.Invoke();
                break;
            }

        yield return null;
        Check(view.OnboardingOpen && view.OnboardingPage == 0 && session.LocalPaused, "help reopens defense tutorial");
        Button("TutorialSkip").onClick.Invoke();
        Check(!view.OnboardingOpen && !session.LocalPaused, "skipping defense tutorial resumes");
        session.Return();
        yield return Wait(() => GameManager.Instance != null);
        yield return new WaitForSecondsRealtime(3.2f);
        game = GameManager.Instance;
        game.AddBonusGold(HordeManager.Instance.NextThreshold + 1 - game.Gold);
        yield return Wait(() => FindAnyObjectByType<ForgeDefenseSession>() != null);
        yield return new WaitForSecondsRealtime(.3f);
        session = FindAnyObjectByType<ForgeDefenseSession>();
        view = FindAnyObjectByType<ForgeDefenseView>();
        Check(!view.OnboardingOpen && !session.LocalPaused && session.State.players.Count == 1, "completed tutorial does not block next solo encounter");
        session.TestInput = () => (Vector2.zero, false);
        view.BeginOnboarding();
        InputSystem.QueueStateEvent(pad, new GamepadState().WithButton(GamepadButton.Start));
        yield return null;
        yield return null;
        InputSystem.QueueStateEvent(pad, new GamepadState());
        Check(session.State.players.Count == 2 && session.LocalPaused, "controller START joins P2 while replayed tutorial is paused");
        Button("TutorialSkip").onClick.Invoke();
        session.Return();
        yield return Wait(() => GameManager.Instance != null);
        Check(WorkshopPresentation.Instance.IntroductionStep == -1, "completed workshop tutorial stays complete on return");
        File.WriteAllText(Path.Combine(folder, "passed.txt"), "QA_TUTORIAL_PASSED checks=" + checks);
        InputSystem.RemoveDevice(pad);
        InputSystem.RemoveDevice(mouse);
        InputSystem.RemoveDevice(keyboard);
        Application.Quit();
    }
}
#endif
