using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class GameSettingsMenu : MonoBehaviour
{
    public const string VolumeKey = "fc_master_volume";
    public GameObject Panel { get; private set; }
    public Button OpenButton { get; private set; }
    public Button CloseButton { get; private set; }
    public Button VolumeDown { get; private set; }
    public Button VolumeUp { get; private set; }
    public Button FullscreenButton { get; private set; }
    public float Volume => AudioListener.volume;

    RectTransform window;
    Button template;
    Font font;
    Text volumeText, screenText;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Register()
    {
        SceneManager.sceneLoaded -= Loaded;
        SceneManager.sceneLoaded += Loaded;
        AudioListener.volume = Mathf.Clamp01(ProgressPrefs.GetInt(VolumeKey, 100) / 100f);
    }

    static void Loaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name == "MainMenu")
            new GameObject("Settings menu").AddComponent<GameSettingsMenu>();
    }

    IEnumerator Start()
    {
        yield return null;
        yield return null;
        foreach (var b in FindObjectsByType<Button>(FindObjectsSortMode.None))
            if (b.name == "StartButton")
                template = b;
        if (template == null)
            yield break;
        font = template.GetComponentInChildren<Text>().font;
        var parent = template.transform.parent;
        var play = template.GetComponent<RectTransform>();
        OpenButton = MakeButton(parent, "SettingsButton", "OP\u00c7\u00d5ES", play.anchoredPosition + Vector2.down * 120, play.sizeDelta, Open);
        foreach (var b in FindObjectsByType<Button>(FindObjectsSortMode.None))
            if (b.name == "QuitButton")
                b.GetComponent<RectTransform>().anchoredPosition = play.anchoredPosition + Vector2.down * 240;
        Panel = Rect("SettingsModal", parent, Vector2.zero, Vector2.zero).gameObject;
        var full = Panel.GetComponent<RectTransform>();
        full.anchorMin = Vector2.zero;
        full.anchorMax = Vector2.one;
        full.offsetMin = full.offsetMax = Vector2.zero;
        Panel.AddComponent<Image>().color = new Color(0, 0, 0, .8f);
        window = Rect("SettingsWindow", Panel.transform, Vector2.zero, new Vector2(900, 720));
        window.gameObject.AddComponent<Image>().color = MinimalVisualTheme.Panel;
        var outline = window.gameObject.AddComponent<Outline>();
        outline.effectColor = MinimalVisualTheme.Cream;
        outline.effectDistance = new Vector2(3, 3);
        Label("Title", "CONFIGURA\u00c7\u00d5ES", new Vector2(0, 290), new Vector2(800, 60), 36);
        Label("VolumeLabel", "VOLUME GERAL", new Vector2(0, 205), new Vector2(700, 45), 24);
        VolumeDown = MakeButton(window, "VolumeDown", "-", new Vector2(-220, 145), new Vector2(100, 65), () => SetVolume(Volume - .1f));
        VolumeUp = MakeButton(window, "VolumeUp", "+", new Vector2(220, 145), new Vector2(100, 65), () => SetVolume(Volume + .1f));
        volumeText = Label("VolumeValue", "", new Vector2(0, 145), new Vector2(260, 60), 30);
        FullscreenButton = MakeButton(window, "FullscreenToggle", "", new Vector2(0, 45), new Vector2(620, 70), ToggleFullscreen);
        screenText = FullscreenButton.GetComponentInChildren<Text>();
        Label("Controls", "CONTROLES\nClicker: mouse para pegar o martelo, golpear e comprar.\nP1: WASD | Espa\u00e7o/clique | Shift/dash | E/reanimar\nP2: F2/entrar | Setas | Enter | Shift dir. | Ctrl dir.\nControle: Start/entrar | Anal\u00f3gico/mover\nBot\u00e3o inferior/ataque | direito/dash | esquerdo/reanimar\nO coop acontece na mesma m\u00e1quina.", new Vector2(0, -100), new Vector2(830, 230), 20);
        CloseButton = MakeButton(window, "SettingsClose", "VOLTAR", new Vector2(0, -280), new Vector2(340, 75), Close);
        Panel.SetActive(false);
        Panel.AddComponent<ModalNavigationScope>();
        UpdateLabels();
        Fit();
    }

    RectTransform Rect(string name, Transform parent, Vector2 position, Vector2 size)
    {
        var o = new GameObject(name, typeof(RectTransform));
        o.layer = template.gameObject.layer;
        o.transform.SetParent(parent, false);
        var r = o.GetComponent<RectTransform>();
        r.anchorMin = r.anchorMax = r.pivot = Vector2.one * .5f;
        r.anchoredPosition = position;
        r.sizeDelta = size;
        return r;
    }

    Text Label(string name, string value, Vector2 position, Vector2 size, int points)
    {
        var r = Rect(name, window, position, size);
        var t = r.gameObject.AddComponent<Text>();
        t.font = (name == "Controls" || name == "VolumeValue") ? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf") : font;
        t.text = value;
        t.fontSize = points;
        t.alignment = TextAnchor.MiddleCenter;
        t.color = MinimalVisualTheme.Cream;
        t.raycastTarget = false;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Truncate;
        return t;
    }

    Button MakeButton(Transform parent, string name, string label, Vector2 position, Vector2 size, UnityEngine.Events.UnityAction action)
    {
        var b = Instantiate(template, parent);
        b.name = name;
        b.onClick = new Button.ButtonClickedEvent();
        b.onClick.AddListener(action);
        var r = b.GetComponent<RectTransform>();
        r.anchorMin = r.anchorMax = Vector2.one * .5f;
        r.anchoredPosition = position;
        r.sizeDelta = size;
        var t = b.GetComponentInChildren<Text>();
        t.text = label;
        t.resizeTextForBestFit = true;
        t.resizeTextMaxSize = 26;
        t.resizeTextMinSize = 14;
        b.gameObject.SetActive(true);
        return b;
    }

    public void Open()
    {
        Panel.SetActive(true);
        Panel.transform.SetAsLastSibling();
        if (HammerFollowMouse.Instance != null)
            HammerFollowMouse.Instance.transform.SetAsLastSibling();
        UpdateLabels();
        Fit();
        if (UnityEngine.EventSystems.EventSystem.current != null)
            UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(VolumeDown.gameObject);
    }

    public void Close()
    {
        Panel.SetActive(false);
        if (UnityEngine.EventSystems.EventSystem.current != null)
            UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(OpenButton.gameObject);
    }

    public void SetVolume(float value)
    {
        AudioListener.volume = Mathf.Clamp01(value);
        ProgressPrefs.SetInt(VolumeKey, Mathf.RoundToInt(AudioListener.volume * 100));
        ProgressPrefs.Save();
        UpdateLabels();
    }

    public void ToggleFullscreen()
    {
        Screen.fullScreenMode = Screen.fullScreen ? FullScreenMode.Windowed : FullScreenMode.FullScreenWindow;
        UpdateLabels();
    }

    void UpdateLabels()
    {
        if (volumeText != null)
            volumeText.text = Mathf.RoundToInt(Volume * 100) + "%";
        if (screenText != null)
            screenText.text = "TELA CHEIA: " + (Screen.fullScreen ? "LIGADA" : "DESLIGADA");
    }

    void Fit()
    {
        if (window == null)
            return;
        var area = Panel.GetComponent<RectTransform>().rect.size;
        window.localScale = Vector3.one * Mathf.Min(1, Mathf.Min((area.x - 60) / 900, (area.y - 60) / 720));
    }

    void Update()
    {
        if (Panel == null || !Panel.activeSelf)
            return;
        Fit();
        UpdateLabels();
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            Close();
    }
}
