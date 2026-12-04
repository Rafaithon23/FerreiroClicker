using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

public class WorkshopPresentation : MonoBehaviour
{
    public static WorkshopPresentation Instance { get; private set; }

    private const string IntroKey = "bc_intro_complete";
    private const string StepKey = "fc_clicker_tutorial_step";
    private int savedStep = -2;
    private GameManager game;
    private Canvas canvas;
    private RectTransform intro;
    private Text hint;
    private Text arrow;
    private HammerPickup pickup;
    private Font font;
    private int introStep = -1;
    private double initialGold;
    private bool ready;
    private Button nextLesson, skipLesson;
    public int IntroductionStep => introStep;

    private void Awake()
    {
        Instance = this;
    }

    private void Start()
    {
        game = GameManager.Instance;
        canvas = GetComponentInParent<Canvas>();
        if (game == null || canvas == null)
            return;
        font = UIManager.Instance.goldText.font;
        pickup = FindAnyObjectByType<HammerPickup>();
        intro = Rect("Introduction", canvas.transform, new Vector2(.65f, .85f), new Vector2(760, 170));
        Image back = intro.gameObject.AddComponent<Image>();
        back.color = new Color(.07f, .04f, .025f, .94f);
        back.raycastTarget = false;
        Outline edge = intro.gameObject.AddComponent<Outline>();
        edge.effectColor = new Color(.65f, .35f, .10f);
        edge.effectDistance = new Vector2(2, -2);
        hint = Label("Hint", intro, 23);
        hint.rectTransform.anchorMin = Vector2.zero;
        hint.rectTransform.anchorMax = Vector2.one;
        hint.rectTransform.offsetMin = new Vector2(16, 54);
        hint.rectTransform.offsetMax = new Vector2(-16, -10);
        arrow = Label("IntroductionArrow", canvas.transform, 42);
        arrow.text = "▼";
        arrow.rectTransform.sizeDelta = new Vector2(60, 60);
        arrow.gameObject.SetActive(false);
        intro.gameObject.SetActive(false);
        nextLesson = LessonButton("TutorialNext", "ENTENDI", new Vector2(50, -57), () =>
        {
            if (introStep == 2)
                introStep = 3;
            else if (introStep == 4)
                FinishIntroduction();
        });
        skipLesson = LessonButton("TutorialSkip", "PULAR", new Vector2(265, -57), FinishIntroduction);
        ready = true;
        if (!ProgressPrefs.HasKey(IntroKey) && ProgressPrefs.HasKey(StepKey))
        {
            introStep = Mathf.Clamp(ProgressPrefs.GetInt(StepKey), 0, 4);
            initialGold = game.TotalGoldEarned;
        }
        else if (!ProgressPrefs.HasKey(IntroKey) && game.TotalGoldEarned < 10 && game.GetUpgrade("hammer").level == 0)
            BeginIntroduction();
    }

    private void Update()
    {
        if (!ready)
            return;
        bool busy = HordeManager.Instance != null && HordeManager.Instance.IsHordeInProgress;
        bool shopping = ShopManager.Instance != null && ShopManager.Instance.IsShopOpen;
        float clock = Time.time;
        if (Keyboard.current != null && Keyboard.current.f1Key.wasPressedThisFrame)
            BeginIntroduction();
        if (introStep < 0)
            return;
        if (savedStep != introStep)
        {
            savedStep = introStep;
            ProgressPrefs.SetInt(StepKey, introStep);
            ProgressPrefs.Save();
        }

        intro.gameObject.SetActive(!busy && !shopping);
        arrow.gameObject.SetActive(!busy && !shopping);
        bool holding = HammerFollowMouse.Instance != null && HammerFollowMouse.Instance.IsHolding;
        if (introStep == 0 && holding)
            introStep = 1;
        if (introStep == 3 && shopping)
            introStep = 4;
        nextLesson.gameObject.SetActive(introStep == 2 || introStep == 4);
        nextLesson.GetComponentInChildren<Text>().text = introStep == 4 ? "CONCLUIR" : "ENTENDI";
        arrow.gameObject.SetActive(!busy && !shopping && introStep != 2 && introStep != 4);
        if (introStep == 0)
        {
            hint.text = "1 / 5 - PEGUE O MARTELO\nClique no suporte ao lado da bigorna.\nF1 permite rever este tutorial.";
            PointAt(pickup != null ? pickup.GetComponent<Collider2D>().bounds.center : Vector3.zero);
        }
        else if (introStep == 1)
        {
            hint.text = holding ? "2 / 5 - SUA PRIMEIRA MARTELADA\nClique na bigorna para ganhar ouro.\nO ouro aparece no painel no canto superior esquerdo." : "2 / 5 - PEGUE O MARTELO NOVAMENTE\nClique no suporte e depois na bigorna.";
            PointAt(holding ? AnvilClicker.Instance.transform.position : pickup.transform.position);
        }
        else if (introStep == 2)
            hint.text = "3 / 5 - CUIDE DA RESIST\u00caNCIA\nCada golpe gasta a barra abaixo da bigorna.\nEla se recupera com o tempo; espere se ficar cansado.";
        else if (introStep == 3)
        {
            hint.text = holding ? "4 / 5 - CONHE\u00c7A A LOJA\nDevolva o martelo clicando no suporte.\nDepois clique em LOJA para ver as melhorias." : "4 / 5 - CONHE\u00c7A A LOJA\nClique em LOJA. Os cart\u00f5es mostram o custo\ne quanto falta para comprar cada melhoria.";
            if (holding)
                PointAt(pickup.transform.position);
            else if (UIManager.Instance.shopButton != null)
                arrow.rectTransform.position = UIManager.Instance.shopButton.transform.position + Vector3.up * 55 * canvas.scaleFactor;
        }
        else
            hint.text = "5 / 5 - EVOLUA E DEFENDA A FORJA\nMelhorias aumentam o ouro por golpe ou a produ\u00e7\u00e3o.\nMarcos de ouro abrem uma defesa solo ou em dupla local.";
        float width = ((RectTransform)canvas.transform).rect.width;
        intro.localScale = Vector3.one * Mathf.Min(1, Mathf.Max(.1f, (width * .68f - 48) / 760));
    }

    private void PointAt(Vector3 world)
    {
        if (Camera.main == null)
            return;
        Vector2 screen = Camera.main.WorldToScreenPoint(world);
        RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)canvas.transform, screen, canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera, out Vector2 local);
        arrow.rectTransform.anchorMin = arrow.rectTransform.anchorMax = new Vector2(.5f, .5f);
        arrow.rectTransform.anchoredPosition = local + Vector2.up * (8 + 4 * Mathf.Sin(Time.time * 5));
    }

    // Inicia as etapas do tutorial.
    public void BeginIntroduction()
    {
        if (!ready)
            return;
        initialGold = game.TotalGoldEarned;
        introStep = HammerFollowMouse.Instance != null && HammerFollowMouse.Instance.IsHolding ? 1 : 0;
    }

    // Avança o tutorial após uma martelada válida.
    public void NotifyAnvilHit()
    {
        if (introStep == 1 && game.TotalGoldEarned > initialGold)
            introStep = 2;
    }

    private void FinishIntroduction()
    {
        introStep = -1;
        intro.gameObject.SetActive(false);
        arrow.gameObject.SetActive(false);
        ProgressPrefs.DeleteKey(StepKey);
        ProgressPrefs.SetInt(IntroKey, 1);
        ProgressPrefs.Save();
    }

    private Button LessonButton(string name, string caption, Vector2 position, UnityEngine.Events.UnityAction action)
    {
        var r = Rect(name, intro, Vector2.one * .5f, new Vector2(190, 38));
        r.anchoredPosition = position;
        var image = r.gameObject.AddComponent<Image>();
        image.color = new Color(.34f, .58f, .42f);
        var button = r.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(action);
        var text = Label(name + "Label", r, 20);
        text.text = caption;
        text.rectTransform.anchorMin = Vector2.zero;
        text.rectTransform.anchorMax = Vector2.one;
        text.rectTransform.offsetMin = text.rectTransform.offsetMax = Vector2.zero;
        return button;
    }

    private Text Label(string name, Transform parent, int size)
    {
        Text label = Rect(name, parent, new Vector2(.5f, .5f), new Vector2(200, 40)).gameObject.AddComponent<Text>();
        label.font = font;
        label.fontSize = size;
        label.fontStyle = FontStyle.Bold;
        label.alignment = TextAnchor.MiddleCenter;
        label.color = new Color(1, .91f, .69f);
        label.raycastTarget = false;
        Outline shadow = label.gameObject.AddComponent<Outline>();
        shadow.effectColor = new Color(.025f, .018f, .01f);
        shadow.effectDistance = new Vector2(1, -1);
        return label;
    }

    private static RectTransform Rect(string name, Transform parent, Vector2 anchor, Vector2 size)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        Anchor(rect, anchor, size);
        return rect;
    }

    private static void Anchor(RectTransform rect, Vector2 anchor, Vector2 size)
    {
        rect.anchorMin = rect.anchorMax = anchor;
        rect.pivot = new Vector2(.5f, .5f);
        rect.sizeDelta = size;
        rect.anchoredPosition = Vector2.zero;
    }

    private void OnDestroy()
    {
        if (introStep >= 0 && ready)
        {
            ProgressPrefs.SetInt(StepKey, introStep);
            ProgressPrefs.Save();
        }

        if (Instance == this)
            Instance = null;
        if (intro != null)
            Destroy(intro.gameObject);
        if (arrow != null)
            Destroy(arrow.gameObject);
    }
}
