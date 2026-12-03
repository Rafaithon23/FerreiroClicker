using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

public enum UpgradeEffect
{
    GoldPerClick,          
    CritChance,            
    GoldPerSecond,         
    StaminaCostReduction,  
    MaxStaminaIncrease,    
    HammerUpgrade          
}

[Serializable]
public class UpgradeDefinition
{
    public string id;
    public string displayName;
    public string description;
    public UpgradeEffect effect;
    public double baseCost;
    public float costMultiplier = 1.15f;
    public double perLevelAmount = 1;
    public int maxLevel = 0; // Zero indica nível sem limite.  

    [Tooltip("Id de outro upgrade que precisa estar no nivel minimo pra este desbloquear")]
    public string requiresUpgradeId = "";
    public int requiresUpgradeLevel = 0;
    [Tooltip("Texto mostrado na loja enquanto o upgrade esta bloqueado")]
    public string unlockHint = "";

    public int level;
    public double currentCost;
}

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("Economia base")]
    [Tooltip("Ouro ganho por martelada antes de qualquer upgrade")]
    public int startingGoldPerClick = 1;

    [Header("Golpe critico")]
    [Tooltip("Multiplicador de ouro aplicado quando sai um golpe critico")]
    public double critMultiplier = 3.0;
    [Tooltip("Chance maxima de critico (0 a 1), mesmo com upgrades no talo")]
    public float maxCritChance = 0.5f;

    [Header("Obstaculo - Resistencia do braco")]
    public float baseMaxStamina = 100f;
    public float baseStaminaCostPerHit = 10f;
    [Tooltip("O Fole nao deixa o gasto por martelada cair abaixo disso")]
    public float minStaminaCostPerHit = 5f;
    public float staminaRegenPerSecond = 18f;

    public List<UpgradeDefinition> Upgrades { get; private set; }

    public bool CampaignCompleted { get; private set; }
    public event Action OnCampaignCompleted;
    private const string KEY_CAMPAIGN_COMPLETED = "bc_campaign_completed";

    private double gold;
    private double totalGoldEarned;
    private float currentStamina;
    private bool lastHitWasCrit;

    private float tempGoldPerClickMultiplier = 1f;
    private float tempGoldPerSecondMultiplier = 1f;
    private float tempStaminaCostMultiplier = 1f;

    private float goldPerClickBonusPercent;
    private float goldPerSecondBonusPercent;

    private bool hasUnsavedChanges;
    private float autosaveTimer;
    private const float AUTOSAVE_INTERVAL = 10f;
    public const double MaxEconomyValue = 1e100;

    private const string KEY_GOLD = "bc_gold";
    private const string KEY_TOTAL_GOLD_EARNED = "bc_total_gold_earned";
    private const string KEY_HORDE_CLICK_BONUS = "bc_horde_click_bonus_pct";
    private const string KEY_HORDE_SECOND_BONUS = "bc_horde_second_bonus_pct";

    public event Action<double> OnGoldChanged;

    public event Action<double> OnTotalGoldEarnedChanged;

    public event Action OnUpgradeChanged;

    public event Action<int> OnHammerTierChanged;

    public event Action<float, float> OnStaminaChanged;

    public double Gold => gold;
    public double TotalGoldEarned => totalGoldEarned;
    public float GoldPerClickBonusPercent => goldPerClickBonusPercent;
    public float GoldPerSecondBonusPercent => goldPerSecondBonusPercent;
    public float Stamina => currentStamina;
    public bool LastHitWasCrit => lastHitWasCrit;

    public float MaxStamina => baseMaxStamina + (float)GetEffectTotal(UpgradeEffect.MaxStaminaIncrease);
    public float StaminaCostPerHit => Mathf.Max(minStaminaCostPerHit, baseStaminaCostPerHit - (float)GetEffectTotal(UpgradeEffect.StaminaCostReduction)) * tempStaminaCostMultiplier;
    public int GoldPerClick => Mathf.Max(1, Mathf.RoundToInt((startingGoldPerClick + (int)GetEffectTotal(UpgradeEffect.GoldPerClick)) * tempGoldPerClickMultiplier * (1f + goldPerClickBonusPercent / 100f)));
    public float CritChance => Mathf.Min(maxCritChance, (float)GetEffectTotal(UpgradeEffect.CritChance) + HammerCritBonusPercent);

    public int HammerTier
    {
        get
        {
            var tier3 = GetUpgrade("hammer_tier3");
            if (tier3 != null && tier3.level > 0) return 3;

            var tier2 = GetUpgrade("hammer_tier2");
            if (tier2 != null && tier2.level > 0) return 2;

            return 1;
        }
    }

    public int HammerDamagePerHit
    {
        get
        {
            switch (HammerTier)
            {
                case 3: return 4;
                case 2: return 2;
                default: return 1;
            }
        }
    }

    private float HammerCritBonusPercent
    {
        get
        {
            switch (HammerTier)
            {
                case 3: return 0.08f;
                case 2: return 0.03f;
                default: return 0f;
            }
        }
    }

    public double GoldPerSecond => GetEffectTotal(UpgradeEffect.GoldPerSecond) * tempGoldPerSecondMultiplier * (1f + goldPerSecondBonusPercent / 100f);

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        BuildCatalog();
        LoadGame();
        currentStamina = MaxStamina;
    }

    private void Update()
    {
        if (CampaignCompleted) return;

        if (currentStamina < MaxStamina)
        {
            currentStamina = Mathf.Min(MaxStamina, currentStamina + staminaRegenPerSecond * Time.deltaTime);
            OnStaminaChanged?.Invoke(currentStamina, MaxStamina);
        }

        // A produção automática pausa durante o evento de horda.
        bool hordeInProgress = HordeManager.Instance != null && HordeManager.Instance.IsHordeInProgress;
        double perSecond = GoldPerSecond;
        if (perSecond > 0 && !hordeInProgress)
        {
            double amount = perSecond * Time.deltaTime;
            gold += amount;
            totalGoldEarned += amount;
            OnGoldChanged?.Invoke(gold);
            OnTotalGoldEarnedChanged?.Invoke(totalGoldEarned);
            hasUnsavedChanges = true;
        }

        if (hasUnsavedChanges)
        {
            autosaveTimer += Time.deltaTime;
            if (autosaveTimer >= AUTOSAVE_INTERVAL)
            {
                autosaveTimer = 0f;
                SaveGame();
            }
        }
    }

    // Define os efeitos, preços e requisitos das melhorias.
    private void BuildCatalog()
    {
        Upgrades = new List<UpgradeDefinition>
        {
            new UpgradeDefinition
            {
                id = "hammer",
                displayName = "Melhorar Martelo",
                description = "+1 ouro por martelada",
                effect = UpgradeEffect.GoldPerClick,
                baseCost = 10,
                costMultiplier = 1.15f,
                perLevelAmount = 1,
            },
            new UpgradeDefinition
            {
                id = "crit",
                displayName = "Golpe Certeiro",
                description = "+5% de chance de critico (x3 ouro)",
                effect = UpgradeEffect.CritChance,
                baseCost = 40,
                costMultiplier = 1.20f,
                perLevelAmount = 0.05,
                maxLevel = 10,
            },
            new UpgradeDefinition
            {
                id = "assistant",
                displayName = "Aprendiz Ferreiro",
                description = "+1 ouro por segundo",
                effect = UpgradeEffect.GoldPerSecond,
                baseCost = 25,
                costMultiplier = 1.22f,
                perLevelAmount = 1,
            },
            new UpgradeDefinition
            {
                id = "forge",
                displayName = "Forja Automatica",
                description = "+8 ouro por segundo",
                effect = UpgradeEffect.GoldPerSecond,
                baseCost = 500,
                costMultiplier = 1.20f,
                perLevelAmount = 8,
                requiresUpgradeId = "assistant",
                requiresUpgradeLevel = 5,
                unlockHint = "Contrate 5 Aprendizes",
            },
            new UpgradeDefinition
            {
                id = "bellows",
                displayName = "Fole de Ferreiro",
                description = "-0.3 de gasto de resistencia por martelada",
                effect = UpgradeEffect.StaminaCostReduction,
                baseCost = 30,
                costMultiplier = 1.22f,
                perLevelAmount = 0.3,
                maxLevel = 17,
            },
            new UpgradeDefinition
            {
                id = "gloves",
                displayName = "Luvas de Couro",
                description = "+8 de resistencia maxima",
                effect = UpgradeEffect.MaxStaminaIncrease,
                baseCost = 35,
                costMultiplier = 1.20f,
                perLevelAmount = 8,
                maxLevel = 15,
            },
            new UpgradeDefinition
            {
                id = "hammer_tier2",
                displayName = "Martelo Reforcado",
                description = "Dobra o dano contra as hordas, +3% de critico",
                effect = UpgradeEffect.HammerUpgrade,
                baseCost = 3000,
                costMultiplier = 1f,
                perLevelAmount = 0,
                maxLevel = 1,
            },
            new UpgradeDefinition
            {
                id = "hammer_tier3",
                displayName = "Martelo Lendario",
                description = "Dano devastador contra as hordas, +8% de critico",
                effect = UpgradeEffect.HammerUpgrade,
                baseCost = 25000,
                costMultiplier = 1f,
                perLevelAmount = 0,
                maxLevel = 1,
                requiresUpgradeId = "hammer_tier2",
                requiresUpgradeLevel = 1,
                unlockHint = "Compre o Martelo Reforcado",
            },
        };

        foreach (var u in Upgrades)
        {
            u.currentCost = u.baseCost;
        }
    }

    // Soma os efeitos das melhorias compradas.
    private double GetEffectTotal(UpgradeEffect effect)
    {
        double total = 0;
        foreach (var u in Upgrades)
        {
            if (u.effect == effect) total += u.level * u.perLevelAmount;
        }
        return total;
    }

    public UpgradeDefinition GetUpgrade(string id)
    {
        return Upgrades.Find(u => u.id == id);
    }

    // Verifica os requisitos para desbloquear a melhoria.
    public bool IsUnlocked(UpgradeDefinition u)
    {
        if (string.IsNullOrEmpty(u.requiresUpgradeId)) return true;
        var req = GetUpgrade(u.requiresUpgradeId);
        return req != null && req.level >= u.requiresUpgradeLevel;
    }

    // Calcula o efeito da próxima compra.
    public string GetNextUpgradePreview(UpgradeDefinition u)
    {
        if (u == null) return "";
        switch (u.effect)
        {
            case UpgradeEffect.GoldPerClick:
                int nextClick = Mathf.Max(1, Mathf.RoundToInt((startingGoldPerClick + (int)(GetEffectTotal(u.effect) + u.perLevelAmount)) * tempGoldPerClickMultiplier * (1 + goldPerClickBonusPercent / 100f)));
                return GoldPerClick + " → " + nextClick + " ouro / golpe";
            case UpgradeEffect.CritChance:
                float nextCrit = Mathf.Min(maxCritChance, (float)(GetEffectTotal(u.effect) + u.perLevelAmount) + HammerCritBonusPercent);
                return (CritChance * 100).ToString("0.#") + "% → " + (nextCrit * 100).ToString("0.#") + "% de crítico";
            case UpgradeEffect.GoldPerSecond:
                double nextSecond = GoldPerSecond + u.perLevelAmount * tempGoldPerSecondMultiplier * (1 + goldPerSecondBonusPercent / 100f);
                return UIManager.FormatNumber(GoldPerSecond) + " → " + UIManager.FormatNumber(nextSecond) + " ouro / segundo";
            case UpgradeEffect.StaminaCostReduction:
                float nextCost = Mathf.Max(minStaminaCostPerHit, baseStaminaCostPerHit - (float)(GetEffectTotal(u.effect) + u.perLevelAmount)) * tempStaminaCostMultiplier;
                return StaminaCostPerHit.ToString("0.#") + " → " + nextCost.ToString("0.#") + " resistência / golpe";
            case UpgradeEffect.MaxStaminaIncrease:
                return MaxStamina.ToString("0") + " → " + (MaxStamina + u.perLevelAmount).ToString("0") + " resistência máxima";
            case UpgradeEffect.HammerUpgrade:
                int tier = u.id == "hammer_tier3" ? 3 : 2;
                int damage = tier == 3 ? 4 : 2;
                float bonus = tier == 3 ? .08f : .03f;
                float crit = Mathf.Min(maxCritChance, (float)GetEffectTotal(UpgradeEffect.CritChance) + bonus);
                return HammerDamagePerHit + " → " + damage + " dano • " + (crit * 100).ToString("0.#") + "% crítico";
            default: return u.description;
        }
    }

    // Verifica o desbloqueio, o limite de nível e o ouro disponível.
    public bool CanBuy(UpgradeDefinition u)
    {
        if (CampaignCompleted || u == null) return false;
        if (!IsUnlocked(u)) return false;
        if (u.maxLevel > 0 && u.level >= u.maxLevel) return false;
        return !double.IsNaN(u.currentCost) && !double.IsInfinity(u.currentCost) && u.currentCost>0 && gold >= u.currentCost;
    }

    // Compra a melhoria e atualiza o nível, o preço e o save.
    public bool TryBuyUpgrade(string id)
    {
        var u = GetUpgrade(id);
        if (!CanBuy(u))
        {
            return false;
        }

        gold -= u.currentCost;
        u.level += 1;
        u.currentCost = Math.Min(MaxEconomyValue, Math.Ceiling(u.currentCost * u.costMultiplier));

        OnGoldChanged?.Invoke(gold);
        OnUpgradeChanged?.Invoke();

        if (id == "hammer_tier2" || id == "hammer_tier3")
        {
            OnHammerTierChanged?.Invoke(HammerTier);
        }

        SaveGame();
        hasUnsavedChanges = false;
        autosaveTimer = 0f;
        return true;
    }

    // Verifica se há resistência suficiente para um golpe.
    public bool HasStamina()
    {
        return currentStamina >= StaminaCostPerHit;
    }

    // Desconta a resistência da martelada.
    public void ConsumeStaminaForHit()
    {
        currentStamina = Mathf.Max(0f, currentStamina - StaminaCostPerHit);
        OnStaminaChanged?.Invoke(currentStamina, MaxStamina);
    }

    // Calcula o crítico e adiciona o ouro do golpe.
    public int RegisterHit()
    {
        int amount = GoldPerClick;
        lastHitWasCrit = UnityEngine.Random.value < CritChance;

        if (lastHitWasCrit)
        {
            amount = Mathf.RoundToInt((float)(amount * critMultiplier));
        }

        gold += amount;
        totalGoldEarned += amount;
        OnGoldChanged?.Invoke(gold);
        OnTotalGoldEarnedChanged?.Invoke(totalGoldEarned);
        hasUnsavedChanges = true;
        return amount;
    }

    public void SetGoldPerClickMultiplier(float multiplier) => tempGoldPerClickMultiplier = multiplier;
    public void SetGoldPerSecondMultiplier(float multiplier) => tempGoldPerSecondMultiplier = multiplier;
    public void SetStaminaCostMultiplier(float multiplier) => tempStaminaCostMultiplier = multiplier;

    // Aplica o bônus permanente de ouro por golpe.
    public void AddGoldPerClickBonusPercent(float percent)
    {
        goldPerClickBonusPercent += percent;
        hasUnsavedChanges = true;
        OnUpgradeChanged?.Invoke();
        SaveGame();
    }

    // Aplica o bônus permanente de produção automática.
    public void AddGoldPerSecondBonusPercent(float percent)
    {
        goldPerSecondBonusPercent += percent;
        hasUnsavedChanges = true;
        OnUpgradeChanged?.Invoke();
        SaveGame();
    }

    public void AddBonusGold(double amount)
    {
        if (amount <= 0 || double.IsNaN(amount) || double.IsInfinity(amount)) return;

        gold = Math.Min(MaxEconomyValue,gold+amount);
        totalGoldEarned = Math.Min(MaxEconomyValue,totalGoldEarned+amount);
        OnGoldChanged?.Invoke(gold);
        OnTotalGoldEarnedChanged?.Invoke(totalGoldEarned);
        hasUnsavedChanges = true;
    }

    // Desconta ouro sem alterar o histórico de ganhos.
    public void RemoveGold(double amount)
    {
        if (amount <= 0 || double.IsNaN(amount) || double.IsInfinity(amount)) return;

        gold = Math.Max(0, gold - amount);
        OnGoldChanged?.Invoke(gold);
        hasUnsavedChanges = true;
    }

    // Registra a vitória quando a condição final é cumprida.
    public bool TryCompleteCampaign(int defeatedEnemyTier)
    {
        if (CampaignCompleted || !CampaignRules.IsVictory(HammerTier, defeatedEnemyTier, true)) return false;
        CampaignCompleted = true;
        SaveGame();
        hasUnsavedChanges = false;
        OnCampaignCompleted?.Invoke();
        return true;
    }

    // Salva o ouro, as melhorias e a conclusão da campanha.
    public void SaveProgress() => SaveGame();

    private void SaveGame()
    {
        if(Upgrades==null || Instance!=this)return;
        ProgressPrefs.SetInt(KEY_CAMPAIGN_COMPLETED, CampaignCompleted ? 1 : 0);

        ProgressPrefs.SetString(KEY_GOLD, gold.ToString(CultureInfo.InvariantCulture));
        ProgressPrefs.SetString(KEY_TOTAL_GOLD_EARNED, totalGoldEarned.ToString(CultureInfo.InvariantCulture));
        ProgressPrefs.SetString(KEY_HORDE_CLICK_BONUS, goldPerClickBonusPercent.ToString(CultureInfo.InvariantCulture));
        ProgressPrefs.SetString(KEY_HORDE_SECOND_BONUS, goldPerSecondBonusPercent.ToString(CultureInfo.InvariantCulture));

        foreach (var u in Upgrades)
        {
            ProgressPrefs.SetInt("up_" + u.id + "_level", u.level);
            ProgressPrefs.SetString("up_" + u.id + "_cost", u.currentCost.ToString(CultureInfo.InvariantCulture));
        }

        ProgressPrefs.Save();
        hasUnsavedChanges=false;autosaveTimer=0;
    }

    static double ReadSavedNumber(string key,double fallback)
    {
        if(!double.TryParse(ProgressPrefs.GetString(key,""),NumberStyles.Float,CultureInfo.InvariantCulture,out double value)
            || double.IsNaN(value)||double.IsInfinity(value)||value<0)return fallback;
        return Math.Min(MaxEconomyValue,value);
    }
    static double RebuildCost(UpgradeDefinition upgrade)
    {
        double cost=upgrade.baseCost;
        for(int i=0;i<upgrade.level;i++)
        {cost=Math.Ceiling(cost*upgrade.costMultiplier);if(cost>=MaxEconomyValue)return MaxEconomyValue;}
        return cost;
    }

    // Carrega o progresso salvo.
    private void LoadGame()
    {
        CampaignCompleted = ProgressPrefs.GetInt(KEY_CAMPAIGN_COMPLETED, 0) == 1;
        gold = ReadSavedNumber(KEY_GOLD,0);

        totalGoldEarned = Math.Max(gold,ReadSavedNumber(KEY_TOTAL_GOLD_EARNED,gold));

        goldPerClickBonusPercent = (float)Math.Min(1000000,ReadSavedNumber(KEY_HORDE_CLICK_BONUS,0));
        goldPerSecondBonusPercent = (float)Math.Min(1000000,ReadSavedNumber(KEY_HORDE_SECOND_BONUS,0));

        foreach (var u in Upgrades)
        {
            string levelKey = "up_" + u.id + "_level";
            string costKey = "up_" + u.id + "_cost";

            u.level = Mathf.Clamp(ProgressPrefs.GetInt(levelKey,0),0,u.maxLevel>0?u.maxLevel:1000000);
            u.currentCost = ReadSavedNumber(costKey,-1);
            if(u.currentCost<u.baseCost)u.currentCost=RebuildCost(u);
        }
    }

    private void OnApplicationPause(bool pauseStatus)
    {
        if (pauseStatus) SaveGame();
    }

    private void OnApplicationQuit()
    {
        SaveGame();
    }

    private void OnDestroy()
    {
        if(Instance!=this)return;
        SaveGame();Instance=null;
    }

    [ContextMenu("Resetar progresso")]
    // Zera o progresso da partida.
    public void ResetProgress()
    {
        foreach(string key in new[]{KEY_CAMPAIGN_COMPLETED,KEY_GOLD,KEY_TOTAL_GOLD_EARNED,KEY_HORDE_CLICK_BONUS,KEY_HORDE_SECOND_BONUS,"bc_next_horde","forge_pending_gold","forge_last_reward","local_horde_encounter","local_horde_result","local_horde_tier"})ProgressPrefs.DeleteKey(key);
        foreach(var upgrade in Upgrades){ProgressPrefs.DeleteKey("up_"+upgrade.id+"_level");ProgressPrefs.DeleteKey("up_"+upgrade.id+"_cost");}
        CampaignCompleted = false;
        BuildCatalog();
        gold = 0;
        totalGoldEarned = 0;
        tempGoldPerClickMultiplier = 1f;
        tempGoldPerSecondMultiplier = 1f;
        tempStaminaCostMultiplier = 1f;
        goldPerClickBonusPercent = 0f;
        goldPerSecondBonusPercent = 0f;
        currentStamina = MaxStamina;
        OnGoldChanged?.Invoke(gold);
        OnTotalGoldEarnedChanged?.Invoke(totalGoldEarned);
        OnUpgradeChanged?.Invoke();
        OnStaminaChanged?.Invoke(currentStamina, MaxStamina);
        SaveGame();
    }
}

