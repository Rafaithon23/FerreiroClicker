using System;
using ForgeDefense;
using UnityEngine;
using UnityEditor;
using Unity.Collections;
using Unity.Netcode;
public static class ForgeGameplayTests
{
    static void Check(bool ok,string message){if(!ok)throw new Exception("Gameplay test: "+message);}
    static ForgeSimulation Arena()
    {
        var sim=new ForgeSimulation();sim.AddPlayer(0,1);sim.AddPlayer(1,1);sim.State.phase=MatchPhase.Fighting;sim.State.wave=1;
        sim.State.enemies.Add(new Invader{id=999,health=10000,maxHealth=10000,position=new Vector2(8,3),nextAttack=9999});return sim;
    }
    [MenuItem("Tools/Defesa da Forja/Testar combate e animação")]
    public static void Run()
    {
        var directions=new[]{Vector2.down,new Vector2(-1,-1),Vector2.left,new Vector2(-1,1),Vector2.up,new Vector2(1,1),Vector2.right,new Vector2(1,-1)};
        for(int i=0;i<8;i++)Check(ForgeDirectionalFrames.DirectionIndex(directions[i])==i,"direction "+i);
        foreach(string name in new[]{"Blacksmith","Apprentice","Goblin","Skeleton","Orc","Knight"})
        {
            var texture=Resources.Load<Texture2D>("ForgeDefense/Animations/"+name);Check(texture!=null,"missing atlas "+name);
            using(var frames=new ForgeDirectionalFrames(texture))
            {Check(frames.Count==64,"64 frames "+name);Check(frames.Frame(Vector2.up,0).rect.y!=frames.Frame(Vector2.down,0).rect.y,"distinct back and front "+name);}
        }
        var dash=new Fighter{position=Vector2.zero};
        Check(ForgeCombatMotion.HeroHeight<1.2f,"smaller protagonists");
        Check(ForgeCombatMotion.HammerFrame(ForgeSimulation.AttackWindup-.001f)==3,"drawn swing precedes damage");
        Check(ForgeCombatMotion.HammerFrame(ForgeSimulation.AttackWindup)==4,"drawn impact matches damage");
        Check(ForgeCombatMotion.HammerFrame(.18f)==5&&ForgeCombatMotion.HammerFrame(.28f)==6&&ForgeCombatMotion.HammerFrame(.35f)==7,"drawn rebound and recovery");
        foreach(string name in new[]{"BlacksmithMove","BlacksmithAttack","ApprenticeMove","ApprenticeAttack"})
        {
            var tex=Resources.Load<Texture2D>("ForgeDefense/Armed/"+name);Check(tex!=null,"armed atlas "+name);
            using(var frames=new ForgeDirectionalFrames(tex,true))
            {
                Check(frames.Count==64,"64 baked weapon frames "+name);
                foreach(var direction in directions)
                {
                    var first=frames.Frame(direction,0);
                    for(int pose=0;pose<8;pose++)
                    {
                        var frame=frames.Frame(direction,pose);
                        Check(frame.pivot.y>=0&&frame.pivot.y<=frame.rect.height,"valid ground anchor across hammer sequence "+name);
                        var pixels=tex.GetPixels((int)frame.rect.x,(int)frame.rect.y,(int)frame.rect.width,(int)frame.rect.height);
                        int visible=0;foreach(var pixel in pixels)if(pixel.a>.65f)visible++;
                        Check(visible>30,"nonempty armed frame "+name);
                    }
                }
            }
        }
        Check(ForgeCombatMotion.DashScale(Vector2.right,.01f).y<1,"dash compresses on start");
        Check(ForgeCombatMotion.DashScale(Vector2.right,.08f).x>1&&ForgeCombatMotion.DashScale(Vector2.up,.08f).y>1,"directional dash stretch");
        Check(Vector2.Distance(ForgeCombatMotion.DashScale(Vector2.right,.28f),Vector2.one)<.001f,"dash recovers scale");
        foreach(string name in new[]{"Blacksmith","Apprentice"})
        {
            var texture=Resources.Load<Texture2D>("ForgeDefense/Animations8Bit/"+name);
            Check(texture!=null&&texture.width<=256,"low resolution 8-bit atlas "+name);
            using(var frames=new ForgeDirectionalFrames(texture))
            {
                for(int d=0;d<8;d++)for(int pose=0;pose<8;pose++)
                {var frame=frames.Frame(directions[d],pose);Check(frame.pivot.y>=0&&frame.pivot.y<frame.rect.height*.4f,"grounded frame "+name);}
            }
        }
        for(int i=0;i<5;i++)ForgeSimulation.MovePlayer(dash,Vector2.right,Vector2.right,i==0,1f/30);
        Check(Mathf.Abs(dash.position.x-2)<.01f&&dash.dashCooldown>1.3f,"dash distance and cooldown");
        float before=dash.position.x;ForgeSimulation.MovePlayer(dash,Vector2.right,Vector2.right,true,1f/30);
        Check(dash.position.x-before<.2f,"dash cannot spam");
        var combo=Arena();var fighter=combo.Find(0);var target=combo.State.enemies[0];target.position=fighter.position+Vector2.right;target.health=1000;
        combo.Input(0,Vector2.zero,true,Vector2.right);combo.Tick(1f/30);
        Check(target.health==1000&&fighter.attackId==1,"windup before impact");
        for(int i=0;i<45;i++)
        {target.position=fighter.position+Vector2.right;combo.Input(0,Vector2.zero,true,Vector2.right);combo.Tick(1f/30);if(fighter.attackId==3&&target.health<=986)break;}
        Check(fighter.combo==3&&target.health==986,"three-hit combo heavy finisher");
        Check(target.stagger>0&&target.velocity.sqrMagnitude>0,"hit stun and knockback");
        var tell=Arena();var victim=tell.Find(0);var enemy=tell.State.enemies[0];enemy.position=victim.position+Vector2.right*.65f;enemy.attackPoint=victim.position;enemy.attackTimer=ForgeSimulation.EnemyWindup(0)+.2f;
        for(int i=0;i<9;i++)tell.Tick(1f/30);Check(victim.health==100,"telegraph is harmless during windup");
        for(int i=0;i<8;i++)tell.Tick(1f/30);Check(victim.health==91,"enemy damage on impact");
        var escape=Arena();var runner=escape.Find(0);var attacker=escape.State.enemies[0];attacker.position=runner.position+Vector2.right*.65f;attacker.attackPoint=runner.position;attacker.attackTimer=ForgeSimulation.EnemyWindup(0)+.2f;
        for(int i=0;i<18;i++){escape.Input(0,Vector2.up,false);escape.Tick(1f/30);}Check(runner.health==100,"walking out of telegraph avoids damage");
        var immune=Arena();var invulnerable=immune.Find(0);var blow=immune.State.enemies[0];blow.attackPoint=invulnerable.position+Vector2.right*.4f;blow.attackTimer=.23f;
        immune.Input(0,Vector2.right,false,Vector2.right,true);immune.Tick(1f/30);Check(invulnerable.health==100&&invulnerable.dashTime>0,"dash invulnerability");
        var revive=Arena();var down=revive.Find(1);down.health=0;down.position=revive.Find(0).position+Vector2.right*.5f;
        for(int i=0;i<50;i++){revive.Input(0,Vector2.zero,false,Vector2.right,false,true);revive.Tick(1f/30);}
        Check(down.health==40,"cooperative revive");
        var wire=new ForgeState{matchId="abilities",wave=3};wire.players.Add(new Fighter{id=1,combo=3,attackId=7,dashTime=.12f,dashCooldown=1.23f,dashDirection=Vector2.up,reviveProgress=.6f,hurt=.16f});
        wire.enemies.Add(new Invader{id=2,kind=3,boss=true,health=80,maxHealth=128,attackTimer=.7f,attackPoint=new Vector2(1,2),hurt=.1f});
        using(var w=new FastBufferWriter(1400,Allocator.Temp))
        {
            ForgeWire.Write(w,wire);using(var r=new FastBufferReader(w,Allocator.Temp))
            {var read=ForgeWire.Read(r);Check(read.players[0].combo==3&&read.players[0].attackId==7&&Mathf.Abs(read.players[0].dashCooldown-1.23f)<.002f&&read.enemies[0].kind==3&&read.enemies[0].attackPoint==new Vector2(1,2),"combat snapshot roundtrip");}
        }
        Debug.Log("FORGE_GAMEPLAY_TESTS_PASSED eight-directions windup combo dash revive telegraphs serialization");
    }
}


