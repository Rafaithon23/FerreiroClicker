using System;
using System.Reflection;
using UnityEngine;

public static class QAUpgradeTests
{
    static int checks;
    const BindingFlags Flags = BindingFlags.Instance | BindingFlags.NonPublic;
    static void Check(bool ok, string name)
    {
        if (!ok)
            throw new Exception("QA_UPGRADES " + name);
        checks++;
    }

    public static void Run()
    {
        checks = 0;
        using (ProgressPrefs.TestProfile("upgrade_" + Guid.NewGuid().ToString("N")))
        {
            GameManager game = null;
            GameObject go = null;
            try
            {
                go = new GameObject("Upgrade QA");
                game = go.AddComponent<GameManager>();
                if (GameManager.Instance != game)
                    typeof(GameManager).GetMethod("Awake", Flags).Invoke(game, null);
                game.ResetProgress();
                Check(!game.TryBuyUpgrade("hammer"), "insufficient funds rejected");
                Check(!game.TryCompleteCampaign(4), "basic hammer cannot finish campaign");
                for (int i = 0; i < 20; i++)
                    game.ConsumeStaminaForHit();
                Check(game.Stamina == 0 && !game.HasStamina(), "stamina never falls below zero");
                game.AddBonusGold(100000000);
                Check(!game.TryBuyUpgrade("forge") && !game.TryBuyUpgrade("hammer_tier3"), "locked upgrades rejected");
                for (int i = 0; i < 5; i++)
                    Check(game.TryBuyUpgrade("assistant"), "assistant purchase " + i);
                Check(game.TryBuyUpgrade("forge") && game.GoldPerSecond == 13, "forge unlocks after five assistants");
                Check(game.TryBuyUpgrade("hammer_tier2") && game.HammerTier == 2 && game.HammerDamagePerHit == 2, "reinforced hammer applies damage");
                Check(!game.TryBuyUpgrade("hammer_tier2"), "reinforced hammer cannot be bought twice");
                Check(game.TryBuyUpgrade("hammer_tier3") && game.HammerTier == 3 && game.HammerDamagePerHit == 4, "legendary hammer unlocks and applies damage");
                foreach (string id in new[]
                {
                    "crit",
                    "bellows",
                    "gloves"
                }

                )
                {
                    var u = game.GetUpgrade(id);
                    while (u.level < u.maxLevel)
                        Check(game.TryBuyUpgrade(id), "purchase to cap " + id);
                    Check(!game.TryBuyUpgrade(id), "cap blocks purchase " + id);
                }

                Check(game.CritChance == game.maxCritChance, "critical chance capped");
                Check(Mathf.Abs(game.StaminaCostPerHit - game.minStaminaCostPerHit) < .001f, "bellows stamina cost floor");
                Check(game.MaxStamina == 220, "gloves increase maximum stamina");
                Check(!game.TryCompleteCampaign(3) && game.TryCompleteCampaign(4) && !game.TryCompleteCampaign(4), "campaign completes exactly once with correct final tier");
                ProgressPrefs.SetInt(GameSettingsMenu.VolumeKey, 36);
                game.ResetProgress();
                Check(game.HammerTier == 1 && !game.CampaignCompleted && game.Gold == 0, "reset clears campaign and upgrades");
                Check(ProgressPrefs.GetInt(GameSettingsMenu.VolumeKey) == 36, "reset preserves volume settings");
            }
            finally
            {
                if (game != null)
                    typeof(GameManager).GetMethod("OnDestroy", Flags).Invoke(game, null);
                if (go != null)
                    UnityEngine.Object.DestroyImmediate(go);
            }
        }

        Debug.Log("QA_UPGRADES_PASSED checks=" + checks);
    }
}
