using UnityEngine;
using UnityEngine.SceneManagement;

namespace ForgeDefense
{
    // Persist the encounter across scene changes and application restarts.
    public static class LocalHordeFlow
    {
        public const string EncounterKey="local_horde_encounter", ResultKey="local_horde_result", TierKey="local_horde_tier";
        public static bool Pending=>ProgressPrefs.GetInt(EncounterKey)>0;
        public static int Result=>ProgressPrefs.GetInt(ResultKey);
        public static void Begin(int number,int enemyTier)
        {
            ProgressPrefs.SetInt(EncounterKey,number);ProgressPrefs.SetInt(TierKey,enemyTier);ProgressPrefs.SetInt(ResultKey,0);
            GameManager.Instance?.SaveProgress();ProgressPrefs.Save();SceneManager.LoadScene("ForgeDefense");
        }
        public static void Finish(bool victory)
        {if(Pending&&Result==0){ProgressPrefs.SetInt(ResultKey,victory?1:2);ProgressPrefs.Save();}}
        public static void Clear()
        {ProgressPrefs.DeleteKey(EncounterKey);ProgressPrefs.DeleteKey(ResultKey);ProgressPrefs.DeleteKey(TierKey);ProgressPrefs.Save();}
    }
}
