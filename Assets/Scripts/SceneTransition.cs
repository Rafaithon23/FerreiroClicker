using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class SceneTransition : MonoBehaviour
{
    public static SceneTransition Instance { get; private set; }

    [Tooltip("Duracao de cada metade do fade (fechar e depois abrir), em segundos")]
    public float fadeDuration = 0.5f;

    [Header("Abertura do jogo")]
    [Tooltip("Tempo para o menu surgir suavemente a partir do preto.")]
    [Min(0.1f)] public float initialFadeDuration = 1.8f;
    [Tooltip("Breve espera para preparar a interface antes de revelar o menu.")]
    [Min(0f)] public float initialBlackHold = 0.12f;

    private Image fadeImage;
    private bool isLoading;
    private Coroutine initialFade;
    public bool IsTransitioning => isLoading || initialFade != null || (fadeImage != null && fadeImage.color.a > .01f);

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        BuildUi();
    }

    private void Start()
    {
        initialFade = StartCoroutine(RevealInitialScene());
    }

    // Revela o menu após a preparação da interface.
    private IEnumerator RevealInitialScene()
    {

        yield return null;
        yield return null;
        if (initialBlackHold > 0f) yield return new WaitForSecondsRealtime(initialBlackHold);
        yield return FadeRoutine(1f, 0f, initialFadeDuration);
        initialFade = null;
    }

    private void OnDestroy() { if (Instance == this) Instance = null; }

    private void BuildUi()
    {
        GameObject canvasGo = new GameObject("SceneTransitionCanvas", typeof(RectTransform));
        canvasGo.transform.SetParent(transform, false);

        Canvas canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 999;  

        CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);

        canvasGo.AddComponent<GraphicRaycaster>();

        GameObject imgGo = new GameObject("FadeImage", typeof(RectTransform));
        imgGo.transform.SetParent(canvasGo.transform, false);
        RectTransform rt = imgGo.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        fadeImage = imgGo.AddComponent<Image>();
        fadeImage.color = new Color(0f, 0f, 0f, 1f);  
        fadeImage.raycastTarget = true;  
    }

    // Solicita a troca de cena e bloqueia pedidos repetidos.
    public void LoadScene(string sceneName)
    {
        if (isLoading) return;
        if (!Application.CanStreamedLevelBeLoaded(sceneName))
        {
            Debug.LogError("Cena indisponível: " + sceneName);
            return;
        }
        isLoading = true;
        if (initialFade != null) { StopCoroutine(initialFade); initialFade = null; }
        StartCoroutine(LoadSceneRoutine(sceneName));
    }

    // Carrega a cena e aguarda a interface antes de revelar o jogo.
    private IEnumerator LoadSceneRoutine(string sceneName)
    {
        yield return FadeRoutine(fadeImage != null ? fadeImage.color.a : 0f, 1f, fadeDuration);

        AsyncOperation op = SceneManager.LoadSceneAsync(sceneName);
        if (op != null)
        {
            while (!op.isDone) yield return null;
        }

        yield return null;
        yield return null;
        float readyDeadline = Time.realtimeSinceStartup + 5f;
        string activeName = SceneManager.GetActiveScene().name;
        if (activeName == "MainMenu" || activeName == "SampleScene")
            while (!MinimalVisualTheme.IsReady && Time.realtimeSinceStartup < readyDeadline) yield return null;
        Canvas.ForceUpdateCanvases();
        yield return null;
        yield return FadeRoutine(1f, 0f, fadeDuration);
        isLoading = false;
    }

    // Anima a transparência da tela preta.
    private IEnumerator FadeRoutine(float from, float to, float duration)
    {
        if (fadeImage == null) yield break;

        fadeImage.raycastTarget = true;
        float t = 0f;
        duration = Mathf.Max(0.01f, duration);
        SetAlpha(from);

        while (t < duration)
        {
            t += Mathf.Min(Time.unscaledDeltaTime, .05f);  
            float progress = Mathf.Clamp01(t / duration);

            progress = progress * progress * progress * (progress * (progress * 6f - 15f) + 10f);
            SetAlpha(Mathf.Lerp(from, to, progress));
            yield return null;
        }

        SetAlpha(to);
        fadeImage.raycastTarget = to > 0.01f;
    }

    private void SetAlpha(float a)
    {
        if (fadeImage == null) return;
        Color c = fadeImage.color;
        c.a = a;
        fadeImage.color = c;
    }
}
