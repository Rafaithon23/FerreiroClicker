using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class HordeManager : MonoBehaviour
{
    public static HordeManager Instance { get; private set; }

    public enum State { Idle, Darkening, Warning, Active, Resolving, Cooldown }
    public enum AttackPattern { Standard, Rush, Armored }
    private const string NextHordeKey = "bc_next_horde";
    public AttackPattern CurrentPattern => (AttackPattern)((Mathf.Max(1, hordeNumber) - 1) % 3);
    public double NextThreshold => nextThreshold;
    public int HordeNumber => hordeNumber;

    [Header("Gatilho (marcos de ouro TOTAL ganho pra cada horda)")]
    [Tooltip("Marcos, em ordem. Nao precisa ser multiplo nem progressao exata - depois que a lista acaba, repete o padrao de crescimento dos ultimos marcos.")]
    public double[] thresholds = { 100, 250, 500, 1000, 5000, 10000, 20000, 40000 };

    [Header("Dificuldade")]
    public int baseEnemyCount = 4;
    public int enemiesPerHorde = 1;
    [Tooltip("Inimigos extras por tier de inimigo (0=goblin .. 4=cavaleiro negro) - aumenta a quantidade conforme o ouro sobe, alem do aumento por numero de horda.")]
    public int enemiesPerTier = 2;
    public int maxEnemyCount = 18;
    public int hpPerEnemy = 3;
    [Tooltip("Vida extra por tier de inimigo (0=goblin .. 4=cavaleiro negro) - os primeiros tiers tem menos vida, os ultimos mais, pra pressionar a pessoa a melhorar o martelo.")]
    public int hpIncreasePerTier = 2;
    public float timeLimitSeconds = 20f;
    [Tooltip("Quanto o tempo da horda diminui por horda (em segundos) - fica mais apertado conforme a pessoa avanca.")]
    public float timeReductionPerHorde = 0.5f;
    [Tooltip("Tempo minimo de horda, por mais que a pessoa avance - pra sempre ficar jogavel.")]
    public float minTimeLimitSeconds = 8f;

    [Header("Falha")]
    [Tooltip("Fracao do ouro atual perdida se o tempo acabar com inimigo sobrando (0.1 = 10%)")]
    [Range(0f, 1f)]
    public float failPenaltyPercent = 0.10f;
    [Tooltip("Quanto a penalidade de derrota aumenta por horda (fracao, ex: 0.01 = +1 ponto percentual por horda).")]
    public float penaltyIncreasePerHorde = 0.01f;
    [Tooltip("Penalidade maxima de derrota, por mais que a pessoa avance - pra continuar justo.")]
    [Range(0f, 1f)]
    public float maxFailPenaltyPercent = 0.35f;

    [Header("Recompensa (bonus permanente, escolha 1 de 2)")]
    public float goldPerClickBuffPercent = 2f;
    public float goldPerSecondBuffPercent = 1f;
    [Tooltip("Quanto o bonus de ouro/martelada aumenta por horda vencida (ponto percentual) - recompensa maior pras hordas mais dificeis.")]
    public float goldPerClickBuffIncreasePerHorde = 0.1f;
    [Tooltip("Teto do bonus de ouro/martelada por horda vencida, pra nao sair do controle.")]
    public float maxGoldPerClickBuffPercent = 5f;
    [Tooltip("Quanto o bonus de ouro/trabalhadores aumenta por horda vencida (ponto percentual).")]
    public float goldPerSecondBuffIncreasePerHorde = 0.05f;
    [Tooltip("Teto do bonus de ouro/trabalhadores por horda vencida, pra nao sair do controle.")]
    public float maxGoldPerSecondBuffPercent = 2.5f;

    [Header("Timing")]
    public float darkenDuration = 0.6f;
    public float warningDuration = 1.2f;
    public float resultDisplayDuration = 1.6f;
    public float cooldownAfterHorde = 3f;
    [Tooltip("Duracao do efeito de entrada (escala 0% -> 70% -> 110% -> 100% + fade) de cada inimigo")]
    public float spawnMoveDuration = 0.25f;
    [Tooltip("Atraso aleatorio (0 a isso) antes de cada inimigo comecar a entrar, pra nao aparecerem todos juntos (efeito PUF-PUF-PUF)")]
    public float spawnStagger = 0.12f;

    [Header("Visual (overlay)")]
    [Range(0f, 1f)]
    public float darkenAlpha = 0.85f;

    public State CurrentState { get; private set; } = State.Idle;
    public bool IsHordeActive => CurrentState == State.Active;

    public bool IsHordeInProgress => CurrentState != State.Idle && CurrentState != State.Cooldown;

    private double nextThreshold;
    private int hordeNumber;  
    private readonly List<EnemyTarget> activeEnemies = new List<EnemyTarget>();

    private Canvas canvas;
    private Image overlay;
    private RectTransform enemyLayer;
    private Text banner;
    private Text timerText;
    private Sprite placeholderSprite;

    private GameObject choicePanel;
    private Text choiceTitle;
    private Text buffTextA;
    private Text buffTextB;
    private bool choiceMade;
    private RectTransform choiceContent;
    private Image warningPanel;
    private Image timeFill;
    private int spawnedCount;
    private float battleTimeLimit;
    private Sprite rewardCardSprite;

    private static readonly string[] TierNames =
        { "GOBLINS", "ORCS", "ESQUELETOS", "ZUMBIS", "CAVALEIROS NEGROS" };

    private static readonly string[] TierLootMessages =
    {
        "OS GOBLINS SAQUEARAM A FORJA",
        "OS ORCS DESTRUIRAM SEUS SUPRIMENTOS",
        "OS ESQUELETOS ROUBARAM SEU OURO DOS COFRES",
        "OS ZUMBIS DEVORARAM SEUS ESTOQUES",
        "OS CAVALEIROS NEGROS CONQUISTARAM A FORJA",
    };

    private static readonly string[] TierEscapeMessages =
    {
        "OS GOBLINS FUGIRAM COM O QUE PUDERAM!",
        "OS ORCS FORAM EMBORA RINDO!",
        "OS ESQUELETOS VOLTARAM PRO TUMULO!",
        "OS ZUMBIS SE ARRASTARAM PARA LONGE!",
        "OS CAVALEIROS NEGROS RECUARAM... POR AGORA!",
    };
    private static readonly Color[] TierColors =
    {
        new Color(0.45f, 0.65f, 0.25f),  
        new Color(0.28f, 0.42f, 0.18f),  
        new Color(0.80f, 0.75f, 0.60f),  
        new Color(0.42f, 0.52f, 0.40f),  
        new Color(0.32f, 0.09f, 0.09f),  
    };
    private int currentTier;

    private static readonly string[] TierResourceNames =
        { "Enemies/goblin", "Enemies/orc", "Enemies/skeleton", "Enemies/zombie", "Enemies/dark_knight" };
    private Sprite[] tierSprites;

    // Calcula a vida dos inimigos para a horda atual.
    private int GetEffectiveHp()
    {
        int hp = Mathf.Max(1, hpPerEnemy + currentTier * hpIncreasePerTier);
        if (CurrentPattern == AttackPattern.Rush) return Mathf.Max(1, Mathf.CeilToInt(hp * .75f));
        if (CurrentPattern == AttackPattern.Armored) return hp + 2;
        return hp;
    }

    // Escolhe o tipo de inimigo conforme o ouro.
    private int GetEnemyTier(double currentGold)
    {
        if (currentGold < 20000) return 0;
        if (currentGold < 40000) return 1;
        if (currentGold < 60000) return 2;
        if (currentGold < 100000) return 3;
        return 4;
    }

    private float GetEffectiveTimeLimit()
    {
        float reduced = timeLimitSeconds - (hordeNumber - 1) * timeReductionPerHorde;
        float factor = CurrentPattern == AttackPattern.Rush ? .85f : CurrentPattern == AttackPattern.Armored ? 1.15f : 1;
        return Mathf.Max(minTimeLimitSeconds, reduced * factor);
    }

    private float GetEffectivePenaltyPercent()
    {
        float increased = failPenaltyPercent + (hordeNumber - 1) * penaltyIncreasePerHorde;
        return Mathf.Min(maxFailPenaltyPercent, increased);
    }

    private float GetEffectiveGoldPerClickBuffPercent()
    {
        float increased = goldPerClickBuffPercent + (hordeNumber - 1) * goldPerClickBuffIncreasePerHorde;
        return Mathf.Min(maxGoldPerClickBuffPercent, increased);
    }

    private float GetEffectiveGoldPerSecondBuffPercent()
    {
        float increased = goldPerSecondBuffPercent + (hordeNumber - 1) * goldPerSecondBuffIncreasePerHorde;
        return Mathf.Min(maxGoldPerSecondBuffPercent, increased);
    }

    private void LoadTierSprites()
    {
        tierSprites = new Sprite[TierResourceNames.Length];
        for (int i = 0; i < TierResourceNames.Length; i++)
        {
            tierSprites[i] = Resources.Load<Sprite>(TierResourceNames[i]);
        }
    }

    private void Awake()
    {
        Instance = this;
    }

    private void Start()
    {
        canvas = UIManager.Instance != null ? UIManager.Instance.GetComponentInParent<Canvas>() : FindAnyObjectByType<Canvas>();
        if (canvas == null)
        {
            Debug.LogWarning("HordeManager: nenhum Canvas encontrado na cena, a Horda nao tem onde desenhar a UI.");
            return;
        }

        BuildUi();
        LoadTierSprites();

        if (GameManager.Instance != null)
        {
            InitThresholdState();
            GameManager.Instance.OnTotalGoldEarnedChanged += HandleGoldChanged;

            if(ForgeDefense.LocalHordeFlow.Pending)
            {
                CurrentState=State.Resolving;
                StartCoroutine(ResumeLocalHorde());
            }
            else HandleGoldChanged(GameManager.Instance.TotalGoldEarned);
        }
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
        if (rewardCardSprite != null) Destroy(rewardCardSprite);
        if (timeFill != null && timeFill.sprite != null) Destroy(timeFill.sprite);
        if (overlay != null) Destroy(overlay.gameObject);
        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnTotalGoldEarnedChanged -= HandleGoldChanged;
        }
    }

    private void InitThresholdState()
    {
        hordeNumber = Mathf.Clamp(ProgressPrefs.GetInt(NextHordeKey, 1), 1, 10000);
        nextThreshold = GetThresholdForHorde(hordeNumber);
    }

    private double GetThresholdForHorde(int n)
    {
        if (thresholds == null || thresholds.Length == 0)
        {
            return 10000 * Math.Pow(2, n - 1);  
        }

        if (n <= thresholds.Length)
        {
            return thresholds[n - 1];
        }

        double value = thresholds[thresholds.Length - 1];

        if (thresholds.Length < 2)
        {

            return value * Math.Pow(2, n - thresholds.Length);
        }

        int ratioCount = thresholds.Length - 1;
        int extra = n - thresholds.Length;
        for (int i = 0; i < extra; i++)
        {
            int idx = i % ratioCount;
            double ratio = thresholds[idx + 1] / thresholds[idx];
            value *= ratio;
        }
        return value;
    }

    // Inicia a horda quando o ouro alcança o próximo marco.
    private void HandleGoldChanged(double currentGold)
    {
        if (CurrentState != State.Idle || (GameManager.Instance != null && GameManager.Instance.CampaignCompleted)) return;
        if (currentGold >= nextThreshold)
        {
            CurrentState = State.Darkening;
            ShopManager.Instance?.CloseShop();
            StartCoroutine(EnterLocalDefense(currentGold));
        }
    }

    private void Update()
    {
        // ResetProgress also resets the next milestone; keep a live scene in sync.
        if (CurrentState != State.Idle || GameManager.Instance == null) return;
        int savedNumber = Mathf.Clamp(ProgressPrefs.GetInt(NextHordeKey, 1), 1, 10000);
        if (savedNumber != hordeNumber) InitThresholdState();
        HandleGoldChanged(GameManager.Instance.TotalGoldEarned);
    }

    private IEnumerator EnterLocalDefense(double earnedGold)
    {
        // Finish the gold event and save all its changes before unloading the scene.
        yield return null;
        while (SceneTransition.Instance != null && SceneTransition.Instance.IsTransitioning)
            yield return null;
        ForgeDefense.LocalHordeFlow.Begin(hordeNumber, GetEnemyTier(earnedGold));
    }

    private IEnumerator ResumeLocalHorde()
    {
        if(ForgeDefense.LocalHordeFlow.Result==0)
        {
            UnityEngine.SceneManagement.SceneManager.LoadScene("ForgeDefense");yield break;
        }
        currentTier=ProgressPrefs.GetInt(ForgeDefense.LocalHordeFlow.TierKey);
        bool victory=ForgeDefense.LocalHordeFlow.Result==1;
        if(victory)
        {
            if(GameManager.Instance!=null&&GameManager.Instance.TryCompleteCampaign(currentTier))
            {
                ForgeDefense.LocalHordeFlow.Clear();yield break;
            }
            yield return ShowBuffChoice();
        }
        else if(ForgeDefense.LocalHordeFlow.Result==2)
        {
            // Consume the outcome before applying a penalty so a reload cannot apply it twice.
            ProgressPrefs.SetInt(ForgeDefense.LocalHordeFlow.ResultKey,3);ProgressPrefs.Save();
            GameManager.Instance?.RemoveGold(GameManager.Instance.Gold*GetEffectivePenaltyPercent());
            GameManager.Instance?.SaveProgress();
        }
        hordeNumber=Mathf.Max(hordeNumber,ProgressPrefs.GetInt(ForgeDefense.LocalHordeFlow.EncounterKey))+1;
        nextThreshold=GetThresholdForHorde(hordeNumber);ProgressPrefs.SetInt(NextHordeKey,hordeNumber);
        ForgeDefense.LocalHordeFlow.Clear();
        CurrentState=State.Cooldown;yield return new WaitForSeconds(cooldownAfterHorde);
        CurrentState=State.Idle;if(GameManager.Instance!=null)HandleGoldChanged(GameManager.Instance.TotalGoldEarned);
    }

    // Controla o aviso, o combate e o resultado da horda.
    private IEnumerator RunHorde()
    {
        ShopManager.Instance?.CloseShop();
        CurrentState = State.Darkening;
        currentTier = GetEnemyTier(GameManager.Instance != null ? GameManager.Instance.Gold : 0);
        yield return StartCoroutine(FadeOverlay(0f, darkenAlpha, darkenDuration));

        CurrentState = State.Warning;
        float countdown = Mathf.Max(3f, warningDuration);
        while (countdown > 0)
        {
            bool holding = HammerFollowMouse.Instance != null && HammerFollowMouse.Instance.IsHolding;
            SetBanner("HORDA " + hordeNumber + " • " + PatternName() + "\n" +
                TierNames[currentTier] + " EM " + Mathf.CeilToInt(countdown) + "...\n<size=22>" +
                (holding ? PatternHint() : "PEGUE O MARTELO NO SUPORTE!") + "</size>");
            countdown -= Time.deltaTime;
            yield return null;
        }
        SetBanner("");

        CurrentState = State.Active;
        SpawnEnemies();

        yield return new WaitForSeconds(Mathf.Max(.05f, spawnMoveDuration) + Mathf.Max(0, spawnStagger));
        battleTimeLimit = GetEffectiveTimeLimit();
        float timeLeft = battleTimeLimit;
        while (timeLeft > 0f && activeEnemies.Count > 0)
        {
            timeLeft -= Time.deltaTime;
            SetTimerText(Mathf.Max(0f, timeLeft));
            yield return null;
        }

        CurrentState = State.Resolving;
        bool success = activeEnemies.Count == 0;
        ClearRemainingEnemies();
        SetTimerText(-1f);

        if (success)
        {
            SetBanner($"<color=#8FE08F>HORDA DE {TierNames[currentTier]} DERROTADA!</color>");
            yield return new WaitForSeconds(1f);
            SetBanner("");

            if (GameManager.Instance != null && GameManager.Instance.TryCompleteCampaign(currentTier))
                yield break;
            yield return StartCoroutine(ShowBuffChoice());
        }
        else
        {
            double penalty = GameManager.Instance != null ? GameManager.Instance.Gold * GetEffectivePenaltyPercent() : 0;
            GameManager.Instance?.RemoveGold(penalty);
            SetBanner(penalty > 0
                ? $"<color=#E08F8F>{TierLootMessages[currentTier]}! -{UIManager.FormatNumber(penalty)} OURO</color>"
                : $"<color=#E08F8F>{TierEscapeMessages[currentTier]}</color>");

            yield return new WaitForSeconds(resultDisplayDuration);
            SetBanner("");
        }

        yield return StartCoroutine(FadeOverlay(darkenAlpha, 0f, darkenDuration));

        CurrentState = State.Cooldown;

        hordeNumber++;
        nextThreshold = GetThresholdForHorde(hordeNumber);
        ProgressPrefs.SetInt(NextHordeKey, hordeNumber);
        ProgressPrefs.Save();

        yield return new WaitForSeconds(Mathf.Max(0, cooldownAfterHorde));
        CurrentState = State.Idle;

        if (GameManager.Instance != null)
        {
            HandleGoldChanged(GameManager.Instance.TotalGoldEarned);
        }
    }

    // Mostra as opções de recompensa pela vitória.
    private IEnumerator ShowBuffChoice()
    {
        choiceMade = false;
        if (choiceTitle != null) choiceTitle.text = "VITÓRIA! ESCOLHA SUA RECOMPENSA";
        if (buffTextA != null) buffTextA.text = ClickRewardPreview();
        if (buffTextB != null) buffTextB.text = WorkerRewardPreview();
        if (choicePanel != null)
        {
            choicePanel.SetActive(true);
            // Returning from the arena replaces the EventSystem: restore controller focus explicitly.
            var firstChoice=choicePanel.GetComponentInChildren<Button>();
            if(firstChoice!=null&&UnityEngine.EventSystems.EventSystem.current!=null)
                UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(firstChoice.gameObject);
        }

        yield return new WaitUntil(() => choiceMade);

        if (choicePanel != null) choicePanel.SetActive(false);
    }

    // Cria e configura os inimigos da horda.
    private void SpawnEnemies()
    {
        activeEnemies.Clear();
        if (enemyLayer == null) return;

        int count = GetEnemyCount();
        spawnedCount = count;
        Vector2 area = enemyLayer.rect.size;
        int columns = Mathf.Max(1, Mathf.Min(6, Mathf.FloorToInt(area.x * .78f / 150f)));
        int rows = Mathf.CeilToInt((float)count / columns);

        for (int i = 0; i < count; i++)
        {
            int column = i % columns;
            int row = i / columns;
            int rowCount = Mathf.Min(columns, count - row * columns);
            float spacingX = Mathf.Min(230f, area.x * .78f / Mathf.Max(1, columns));
            float spacingY = Mathf.Min(145f, area.y * .42f / Mathf.Max(1, rows));
            Vector2 targetPos = new Vector2((column - (rowCount - 1) * .5f) * spacingX,
                -area.y * .08f + ((rows - 1) * .5f - row) * spacingY);

            GameObject go = new GameObject("HordeEnemy_" + i, typeof(RectTransform));
            go.transform.SetParent(enemyLayer, false);

            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);

            Sprite tierSprite = tierSprites != null ? tierSprites[currentTier] : null;

            Image img = go.AddComponent<Image>();
            if (tierSprite != null)
            {
                img.sprite = tierSprite;
                img.material = Resources.Load<Material>(TierResourceNames[currentTier]+"_pixel");
                img.color = Color.white;
                rt.sizeDelta = GetSpriteDisplaySize(tierSprite, 110f);
            }
            else
            {

                img.sprite = GetPlaceholderSprite();
                img.color = TierColors[currentTier];
                rt.sizeDelta = new Vector2(90, 90);
            }

            Button btn = go.AddComponent<Button>();
            btn.targetGraphic = img;

            go.AddComponent<HammerClickTarget>();

            float targetHeight = Mathf.Min(110f, Mathf.Max(36f, Mathf.Min(spacingX, spacingY) * .72f));
            if (tierSprite != null) rt.sizeDelta = GetSpriteDisplaySize(tierSprite, targetHeight);
            else rt.sizeDelta = Vector2.one * targetHeight;
            EnemyTarget enemy = go.AddComponent<EnemyTarget>();
            enemy.Setup(this, GetEffectiveHp(), img, btn, rt, targetPos,
                spawnMoveDuration, UnityEngine.Random.Range(0f, spawnStagger));

            activeEnemies.Add(enemy);
        }
    }

    // Retira o inimigo derrotado da lista de alvos.
    public void OnEnemyDefeated(EnemyTarget enemy)
    {
        activeEnemies.Remove(enemy);
    }

    // Remove os inimigos restantes ao encerrar a batalha.
    private void ClearRemainingEnemies()
    {
        foreach (var e in activeEnemies)
        {
            if (e != null) Destroy(e.gameObject);
        }
        activeEnemies.Clear();
    }

    private void BuildUi()
    {
        GameObject overlayGo = new GameObject("HordeOverlay", typeof(RectTransform));
        overlayGo.transform.SetParent(canvas.transform, false);
        RectTransform overlayRt = overlayGo.GetComponent<RectTransform>();
        overlayRt.anchorMin = Vector2.zero;
        overlayRt.anchorMax = Vector2.one;
        overlayRt.offsetMin = Vector2.zero;
        overlayRt.offsetMax = Vector2.zero;
        overlayRt.localScale = Vector3.one;

        overlay = overlayGo.AddComponent<Image>();
        overlay.color = new Color(0f, 0f, 0f, 0f);
        overlay.raycastTarget = false;

        GameObject enemyLayerGo = new GameObject("HordeEnemyLayer", typeof(RectTransform));
        enemyLayerGo.transform.SetParent(overlayGo.transform, false);
        enemyLayer = enemyLayerGo.GetComponent<RectTransform>();
        enemyLayer.anchorMin = Vector2.zero;
        enemyLayer.anchorMax = Vector2.one;
        enemyLayer.offsetMin = Vector2.zero;
        enemyLayer.offsetMax = Vector2.zero;

        GameObject bannerGo = new GameObject("HordeBanner", typeof(RectTransform));
        bannerGo.transform.SetParent(overlayGo.transform, false);
        RectTransform bannerRt = bannerGo.GetComponent<RectTransform>();
        bannerRt.anchorMin = new Vector2(0.5f, 0.78f);
        bannerRt.anchorMax = new Vector2(0.5f, 0.78f);
        bannerRt.sizeDelta = new Vector2(1100, 110);
        banner = bannerGo.AddComponent<Text>();
        banner.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        banner.fontSize = 36;
        banner.fontStyle = FontStyle.Bold;
        banner.alignment = TextAnchor.MiddleCenter;
        banner.color = new Color(1f, 0.85f, 0.3f);
        banner.supportRichText = true;

        banner.horizontalOverflow = HorizontalWrapMode.Wrap;
        banner.verticalOverflow = VerticalWrapMode.Overflow;
        banner.text = "";
        banner.raycastTarget = false;

        GameObject timerGo = new GameObject("HordeTimer", typeof(RectTransform));
        timerGo.transform.SetParent(overlayGo.transform, false);
        RectTransform timerRt = timerGo.GetComponent<RectTransform>();
        timerRt.anchorMin = new Vector2(0.5f, 0.68f);
        timerRt.anchorMax = new Vector2(0.5f, 0.68f);
        timerRt.sizeDelta = new Vector2(700, 50);
        timerText = timerGo.AddComponent<Text>();
        timerText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        timerText.fontSize = 26;
        timerText.alignment = TextAnchor.MiddleCenter;
        timerText.color = Color.white;
        timerText.text = "";
        timerText.raycastTarget = false;

        BuildCombatPresentation(overlayGo.transform);
        BuildChoiceUi(overlayGo.transform);

        if (HammerFollowMouse.Instance != null)
        {
            HammerFollowMouse.Instance.transform.SetAsLastSibling();
        }
    }

    // Monta a tela de escolha de bônus.
    private void BuildChoiceUi(Transform parent)
    {
        choicePanel = new GameObject("HordeChoicePanel", typeof(RectTransform));
        choicePanel.transform.SetParent(parent, false);
        RectTransform panelRt = choicePanel.GetComponent<RectTransform>();
        panelRt.anchorMin = Vector2.zero;
        panelRt.anchorMax = Vector2.one;
        panelRt.offsetMin = Vector2.zero;
        panelRt.offsetMax = Vector2.zero;
        var blocker = choicePanel.AddComponent<Image>();
        blocker.color = new Color(.025f, .018f, .012f, .75f);
        choiceContent = new GameObject("RewardContent", typeof(RectTransform)).GetComponent<RectTransform>();
        choiceContent.SetParent(choicePanel.transform, false);
        choiceContent.anchorMin = choiceContent.anchorMax = new Vector2(.5f, .5f);
        choiceContent.sizeDelta = new Vector2(1040, 420);

        GameObject titleGo = new GameObject("HordeChoiceTitle", typeof(RectTransform));
        titleGo.transform.SetParent(choiceContent, false);
        RectTransform titleRt = titleGo.GetComponent<RectTransform>();
        titleRt.anchorMin = new Vector2(0.5f, 0.5f);
        titleRt.anchorMax = new Vector2(0.5f, 0.5f);
        titleRt.anchoredPosition = new Vector2(0, 160);
        titleRt.sizeDelta = new Vector2(1000, 70);
        choiceTitle = titleGo.AddComponent<Text>();
        choiceTitle.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        choiceTitle.fontSize = 34;
        choiceTitle.fontStyle = FontStyle.Bold;
        choiceTitle.alignment = TextAnchor.MiddleCenter;
        choiceTitle.color = new Color(1f, 0.85f, 0.3f);
        choiceTitle.text = "ESCOLHA UM BONUS PERMANENTE";
        choiceTitle.raycastTarget = false;

        float clickBuff = GetEffectiveGoldPerClickBuffPercent();
        float secondBuff = GetEffectiveGoldPerSecondBuffPercent();

        Button buttonA = CreateChoiceButton(choiceContent, "HordeChoiceButtonA", new Vector2(-260, 0),
            "+" + clickBuff.ToString("0.#") + "% ouro\npor martelada\n(permanente)", out buffTextA);
        buttonA.onClick.AddListener(() =>
        {
            if (choiceMade) return;
            if(ForgeDefense.LocalHordeFlow.Pending)ProgressPrefs.SetInt(ForgeDefense.LocalHordeFlow.ResultKey,3);
            float percent = GetEffectiveGoldPerClickBuffPercent();
            GameManager.Instance?.AddGoldPerClickBonusPercent(percent);
            AnvilClicker.Instance?.SpawnFloatingText("+" + percent.ToString("0.#") + "% OURO/MARTELADA!");
            choiceMade = true;
        });

        Button buttonB = CreateChoiceButton(choiceContent, "HordeChoiceButtonB", new Vector2(260, 0),
            "+" + secondBuff.ToString("0.#") + "% ouro\ndos trabalhadores\n(permanente)", out buffTextB);
        buttonB.onClick.AddListener(() =>
        {
            if (choiceMade) return;
            if(ForgeDefense.LocalHordeFlow.Pending)ProgressPrefs.SetInt(ForgeDefense.LocalHordeFlow.ResultKey,3);
            float percent = GetEffectiveGoldPerSecondBuffPercent();
            GameManager.Instance?.AddGoldPerSecondBonusPercent(percent);
            AnvilClicker.Instance?.SpawnFloatingText("+" + percent.ToString("0.#") + "% OURO/TRABALHADORES!");
            choiceMade = true;
        });

        choicePanel.SetActive(false);
        choicePanel.AddComponent<ModalNavigationScope>();
    }

    private Button CreateChoiceButton(Transform parent, string name, Vector2 anchoredPos, string label, out Text labelText)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);

        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(480, 220);
        rt.anchoredPosition = anchoredPos;

        Image img = go.AddComponent<Image>();
        img.color = new Color(.12f, .075f, .04f, .98f);
        var shop = ShopManager.Instance;
        if (shop != null && shop.cardSprite != null)
        {
            if (rewardCardSprite == null)
            {
                var texture = shop.cardSprite.texture;
                Vector4 crop = shop.cardCrop;
                rewardCardSprite = Sprite.Create(texture, new Rect(crop.x * texture.width, crop.y * texture.height,
                    crop.z * texture.width, crop.w * texture.height), new Vector2(.5f, .5f), shop.cardSprite.pixelsPerUnit);
            }
            img.sprite = rewardCardSprite; img.color = Color.white;
        }
        Outline border = go.AddComponent<Outline>();
        border.effectColor = new Color(.95f, .6f, .12f); border.effectDistance = new Vector2(2, -2);

        Button btn = go.AddComponent<Button>();
        btn.targetGraphic = img;
        var colors = btn.colors; colors.highlightedColor = new Color(1, .88f, .55f); btn.colors = colors;
        go.AddComponent<HammerClickTarget>();

        GameObject textGo = new GameObject(name + "_Text", typeof(RectTransform));
        textGo.transform.SetParent(go.transform, false);
        RectTransform textRt = textGo.GetComponent<RectTransform>();
        textRt.anchorMin = Vector2.zero;
        textRt.anchorMax = Vector2.one;
        textRt.offsetMin = new Vector2(14, 14);
        textRt.offsetMax = new Vector2(-14, -14);

        Text text = textGo.AddComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = 25;
        text.fontStyle = FontStyle.Bold;
        text.supportRichText = true;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = Color.white;
        text.text = label;
        text.raycastTarget = false;
        labelText = text;

        return btn;
    }

    private IEnumerator FadeOverlay(float from, float to, float duration)
    {
        float t = 0f;
        while (t < duration)
        {
            t += Time.deltaTime;
            SetOverlayAlpha(Mathf.Lerp(from, to, Mathf.Clamp01(t / duration)));
            yield return null;
        }
        SetOverlayAlpha(to);
    }

    private void SetOverlayAlpha(float a)
    {
        if (overlay == null) return;
        Color c = overlay.color;
        c.a = a;
        overlay.color = c;
    }

    private void SetBanner(string text)
    {
        if (banner != null) banner.text = text;
        if (warningPanel != null) warningPanel.gameObject.SetActive(!string.IsNullOrEmpty(text));
    }

    private void SetTimerText(float secondsLeft)
    {
        if (timerText == null) return;
        timerText.gameObject.SetActive(secondsLeft >= 0);
        if (timeFill != null)
        {
            timeFill.transform.parent.gameObject.SetActive(secondsLeft >= 0);
            timeFill.fillAmount = battleTimeLimit > 0 ? Mathf.Clamp01(secondsLeft / battleTimeLimit) : 0;
            timeFill.color = secondsLeft <= 5 ? new Color(1, .28f, .15f) : new Color(1, .70f, .2f);
        }
        timerText.color = secondsLeft <= 5 ? new Color(1, .5f, .35f) : Color.white;
        timerText.text = secondsLeft >= 0 ? "HORDA " + hordeNumber + " • " + Mathf.CeilToInt(secondsLeft) + "s • " +
            (spawnedCount - activeEnemies.Count) + "/" + spawnedCount + " derrotados" : "";
    }

    private int GetEnemyCount()
    {
        int count = baseEnemyCount + (hordeNumber - 1) * enemiesPerHorde + currentTier * enemiesPerTier;
        if (CurrentPattern == AttackPattern.Rush) count += 2;
        else if (CurrentPattern == AttackPattern.Armored) count = Mathf.CeilToInt(count * .8f);
        return Mathf.Clamp(count, 1, Mathf.Max(1, maxEnemyCount));
    }

    private string PatternName() => CurrentPattern == AttackPattern.Rush ? "ATAQUE RÁPIDO" :
        CurrentPattern == AttackPattern.Armored ? "VANGUARDA BLINDADA" : "INVASÃO";
    private string PatternHint() => CurrentPattern == AttackPattern.Rush ? "Mais inimigos, menos vida. Acerte rápido!" :
        CurrentPattern == AttackPattern.Armored ? "Menos inimigos, mais resistentes. Use um martelo melhor!" : "Derrote todos antes do tempo acabar para ganhar um bônus permanente.";

    private string ClickRewardPreview()
    {
        float current = GameManager.Instance != null ? GameManager.Instance.GoldPerClickBonusPercent : 0;
        return "FORÇA DO FERREIRO\n<color=#F9E77E>+" + GetEffectiveGoldPerClickBuffPercent().ToString("0.#") +
            "% ouro por golpe</color>\n<size=21>Bônus total: " + current.ToString("0.#") + "% → " +
            (current + GetEffectiveGoldPerClickBuffPercent()).ToString("0.#") + "%\nPERMANENTE • CLIQUE PARA ESCOLHER</size>";
    }

    private string WorkerRewardPreview()
    {
        float current = GameManager.Instance != null ? GameManager.Instance.GoldPerSecondBonusPercent : 0;
        return "OFICINA EFICIENTE\n<color=#F9E77E>+" + GetEffectiveGoldPerSecondBuffPercent().ToString("0.#") +
            "% ouro por segundo</color>\n<size=21>Bônus total: " + current.ToString("0.#") + "% → " +
            (current + GetEffectiveGoldPerSecondBuffPercent()).ToString("0.#") + "%\nPERMANENTE • CLIQUE PARA ESCOLHER</size>";
    }

    private void BuildCombatPresentation(Transform parent)
    {
        warningPanel = new GameObject("HordeWarningPanel", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        warningPanel.transform.SetParent(parent, false);
        RectTransform rect = warningPanel.rectTransform;
        rect.anchorMin = rect.anchorMax = new Vector2(.5f, .82f);
        rect.sizeDelta = new Vector2(1120, 164);
        warningPanel.color = new Color(.08f, .045f, .025f, .97f); warningPanel.raycastTarget = false;
        var edge = warningPanel.gameObject.AddComponent<Outline>();
        edge.effectColor = new Color(.8f, .41f, .13f); edge.effectDistance = new Vector2(2, -2);
        banner.transform.SetParent(rect, false);
        banner.rectTransform.anchorMin = Vector2.zero; banner.rectTransform.anchorMax = Vector2.one;
        banner.rectTransform.offsetMin = new Vector2(18, 8); banner.rectTransform.offsetMax = new Vector2(-18, -8);
        banner.fontSize = 29; banner.verticalOverflow = VerticalWrapMode.Truncate;
        warningPanel.gameObject.SetActive(false);
        var track = new GameObject("HordeTimeTrack", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        track.transform.SetParent(parent, false);
        track.rectTransform.anchorMin = track.rectTransform.anchorMax = new Vector2(.5f, .64f);
        track.rectTransform.sizeDelta = new Vector2(600, 10);
        track.color = new Color(.15f, .10f, .06f); track.raycastTarget = false;
        timeFill = new GameObject("HordeTimeFill", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        timeFill.transform.SetParent(track.transform, false);
        timeFill.rectTransform.anchorMin = Vector2.zero; timeFill.rectTransform.anchorMax = Vector2.one;
        timeFill.rectTransform.offsetMin = timeFill.rectTransform.offsetMax = Vector2.zero;
        timeFill.type = Image.Type.Filled;
        timeFill.fillMethod = Image.FillMethod.Horizontal; timeFill.fillOrigin = 0; timeFill.raycastTarget = false;

        timeFill.sprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, Texture2D.whiteTexture.width, Texture2D.whiteTexture.height), new Vector2(.5f, .5f));
        track.gameObject.SetActive(false);
    }

    private void LateUpdate()
    {
        if (canvas == null) return;
        Vector2 area = ((RectTransform)canvas.transform).rect.size;
        if (choiceContent != null)
            choiceContent.localScale = Vector3.one * Mathf.Clamp(Mathf.Min((area.x - 48) / 1040, (area.y - 48) / 420), .1f, 1);
        if (warningPanel != null) warningPanel.rectTransform.localScale = Vector3.one * Mathf.Clamp((area.x - 48) / 1120, .1f, 1);
        if (timerText != null) timerText.rectTransform.localScale = Vector3.one * Mathf.Clamp((area.x - 48) / 700, .1f, 1);
        if (timeFill != null) timeFill.transform.parent.localScale = Vector3.one * Mathf.Clamp((area.x - 48) / 600, .1f, 1);
    }

    // Ajusta o tamanho do sprite mantendo a proporção.
    private Vector2 GetSpriteDisplaySize(Sprite sprite, float targetHeight)
    {
        float ratio = sprite.rect.width / sprite.rect.height;
        return new Vector2(targetHeight * ratio, targetHeight);
    }

    private Sprite GetPlaceholderSprite()
    {
        if (placeholderSprite != null) return placeholderSprite;

        int size = 64;
        Texture2D tex = new Texture2D(size, size);
        Color[] pixels = new Color[size * size];
        Vector2 center = new Vector2(size / 2f, size / 2f);
        float radius = size / 2f - 2f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dist = Vector2.Distance(new Vector2(x, y), center);
                pixels[y * size + x] = dist <= radius ? Color.white : new Color(0, 0, 0, 0);
            }
        }

        tex.SetPixels(pixels);
        tex.Apply();

        placeholderSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        return placeholderSprite;
    }
}


