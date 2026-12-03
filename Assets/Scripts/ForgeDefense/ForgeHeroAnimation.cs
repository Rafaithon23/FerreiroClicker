using UnityEngine;
namespace ForgeDefense
{
    public sealed partial class ForgeDefenseView
    {
        ForgeHeroFrames[] drawnWalk,drawnAttack,drawnDash,drawnNorth;
        ForgeHeroFrames apprenticeBackWalk;
        void LoadDrawnHeroes()
        {
            drawnWalk=new ForgeHeroFrames[2];drawnAttack=new ForgeHeroFrames[2];drawnDash=new ForgeHeroFrames[2];drawnNorth=new ForgeHeroFrames[2];
            for(int i=0;i<2;i++)
            {
                string root="ForgeDefense/HeroesV8/"+(i==0?"Blacksmith":"Apprentice");
                drawnWalk[i]=new ForgeHeroFrames(Resources.Load<Texture2D>(root+"Walk"),8,8);
                drawnAttack[i]=new ForgeHeroFrames(Resources.Load<Texture2D>(root+"Attack"),6,8);
                drawnDash[i]=new ForgeHeroFrames(Resources.Load<Texture2D>(root+"Dash"),4,8,3);
                drawnNorth[i]=new ForgeHeroFrames(Resources.Load<Texture2D>(root+"North"),6,1);
                heroes[i]=drawnWalk[i].Frame(Vector2.down,0);
            }
            apprenticeBackWalk=new ForgeHeroFrames(Resources.Load<Texture2D>("ForgeDefense/HeroesV8/ApprenticeBackWalk"),8,1);
        }
        void DrawHero(Actor actor,Fighter fighter,int hero,bool attacking,bool moving,float elapsed,float dashAge)
        {
            bool landing=dashAge<ForgeHeroMotion.DashRecovery&&fighter.health>0&&fighter.hurt<=0&&!attacking;
            int direction=ForgeDirectionalFrames.DirectionIndex(actor.facing);actor.renderer.flipX=false;
            if(attacking)
            {
                int frame=ForgeHeroMotion.Attack(elapsed);
                if(direction==4)actor.renderer.sprite=drawnNorth[hero].At(0,frame);
                else
                {
                    ForgeHeroMotion.AttackDirection(hero,direction,out int row,out bool flip);actor.renderer.flipX=flip;
                    actor.renderer.sprite=drawnAttack[hero].At(row,frame);
                }
            }
            else if(landing)
            {
                actor.facing=actor.dashFacing;
                actor.renderer.sprite=drawnDash[hero].Frame(actor.dashFacing,ForgeHeroMotion.Dash(dashAge));
            }
            else
            {
                int frame=moving?1+(int)actor.walkPhase%6:((int)(Time.unscaledTime*2)%2==0?0:7);
                if(fighter.health<=0||fighter.hurt>0)frame=0;
                actor.renderer.sprite=hero==1&&direction==4?apprenticeBackWalk.At(0,frame):drawnWalk[hero].Frame(actor.facing,frame);
            }
            actor.body.transform.localScale=Vector3.one*ForgeCombatMotion.HeroHeight;
        }
        void DisposeDrawnHeroes()
        {
            apprenticeBackWalk?.Dispose();
            foreach(var group in new[]{drawnWalk,drawnAttack,drawnDash,drawnNorth})if(group!=null)foreach(var frames in group)frames?.Dispose();
        }
    }
}
