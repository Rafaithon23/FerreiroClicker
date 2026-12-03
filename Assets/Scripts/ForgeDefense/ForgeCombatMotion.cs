using UnityEngine;
namespace ForgeDefense
{
    // Visual timing uses the authoritative impact time; it never delays commands or changes hitboxes.
    public static class ForgeCombatMotion
    {
        public const float HeroHeight=1.12f;
        public static int HammerFrame(float elapsed)
        {
            if(elapsed<.035f)return 1;
            if(elapsed<ForgeSimulation.AttackWindup-.03f)return 2;
            if(elapsed<ForgeSimulation.AttackWindup)return 3;
            if(elapsed<ForgeSimulation.AttackWindup+.06f)return 4;
            if(elapsed<ForgeSimulation.AttackWindup+.13f)return 5;
            if(elapsed<ForgeSimulation.AttackDuration-.04f)return 6;
            return 7;
        }
        public static Vector2 DashScale(Vector2 face,float age)
        {
            if(age<.035f)return new Vector2(1.04f,.94f);
            if(age<ForgeSimulation.DashDuration)return Mathf.Abs(face.x)>.4f?new Vector2(1.07f,.94f):new Vector2(.95f,1.06f);
            float t=Mathf.Clamp01((age-ForgeSimulation.DashDuration)/.12f);
            return Vector2.Lerp(new Vector2(1.06f,.94f),Vector2.one,Mathf.SmoothStep(0,1,t));
        }
    }
}

