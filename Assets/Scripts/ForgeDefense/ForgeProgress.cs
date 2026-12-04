using System.Globalization;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ForgeDefense
{
    public static class ForgeProgress
    {
        const string Receipt = "forge_last_reward", Pending = "forge_pending_gold";
        public static void RecordReward(ForgeState state)
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD || QA_CAPTURE
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-forgeSmoke") >= 0) return;
#endif
            if ((state.phase != MatchPhase.Victory && state.phase != MatchPhase.Defeat) || state.reward <= 0 || string.IsNullOrEmpty(state.matchId) || ProgressPrefs.GetString(Receipt, "") == state.matchId) return;
            ProgressPrefs.SetInt(Pending, (int)System.Math.Min(int.MaxValue,(long)System.Math.Max(0,ProgressPrefs.GetInt(Pending,0))+state.reward));
            ProgressPrefs.SetString(Receipt, state.matchId); ProgressPrefs.Save();
        }
        public static void ApplyPending(GameManager manager)
        {
            int amount = ProgressPrefs.GetInt(Pending, 0); if (amount <= 0 || manager==null) return;
            manager.AddBonusGold(amount); ProgressPrefs.DeleteKey(Pending); manager.SaveProgress();
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() { SceneManager.sceneLoaded -= SceneLoaded; SceneManager.sceneLoaded += SceneLoaded; }
        static void SceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name == "ForgeDefense") new GameObject("Defesa da Forja").AddComponent<ForgeDefenseSession>();
            else if (scene.name == "SampleScene") new GameObject("Forge Reward").AddComponent<ForgeEntry>();
        }
    }
    public sealed class ForgeEntry : MonoBehaviour
    {
        void Start()
        {
            if (GameManager.Instance != null) ForgeProgress.ApplyPending(GameManager.Instance);
        }
    }
}

