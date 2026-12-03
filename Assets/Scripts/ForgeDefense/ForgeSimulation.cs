using System;
using System.Collections.Generic;
using UnityEngine;

namespace ForgeDefense
{
    public enum MatchPhase { Waiting, Intermission, Fighting, Victory, Defeat, Aborted }
    [Serializable] public class Fighter
    {
        public ulong id;
        public Vector2 position, facing=Vector2.right, dashDirection;
        public int health=100,tier=1,combo;
        public float swing,dashTime,dashCooldown,reviveProgress,hurt;
        public bool ready;
        public uint inputSequence,attackId;
        [NonSerialized] public Vector2 input,aim,attackFacing;
        [NonSerialized] public float lastInput,nextAttack,invulnerable,lastAttack;
        [NonSerialized] public bool attack,dashRequested,reviveRequested,attackResolved;
    }
    [Serializable] public class Invader
    {
        public int id,health,maxHealth,kind;
        public bool boss;
        public Vector2 position,attackPoint;
        public float attackTimer,hurt;
        [NonSerialized] public float nextAttack,stagger;
        [NonSerialized] public Vector2 velocity;
        [NonSerialized] public bool summoned;
    }
    [Serializable] public class ForgeState
    {
        public string matchId;
        public MatchPhase phase;
        public int wave,forgeHealth=250,completedWaves,reward;
        public float countdown;
        public uint sequence;
        public List<Fighter> players=new List<Fighter>();
        public List<Invader> enemies=new List<Invader>();
    }
    public sealed class ForgeSimulation
    {
        public const float AttackDuration=.36f,AttackWindup=.10f,AttackInterval=.42f,DashDuration=.16f,DashRecharge=1.5f,ReviveDuration=1.5f;
        public readonly ForgeState State=new ForgeState{matchId=Guid.NewGuid().ToString("N")};
        readonly System.Random random=new System.Random(713);
        float time,spawnTimer;
        bool localMode;
        int remaining,nextEnemy;
        public bool AddPlayer(ulong id,int tier)
        {
            if(State.phase!=MatchPhase.Waiting||State.players.Count>=2||Find(id)!=null)return false;
            State.players.Add(new Fighter{id=id,tier=Mathf.Clamp(tier,1,3),position=new Vector2(State.players.Count==0?-2:2,-1)});return true;
        }
        public bool JoinLocal(ulong id,int tier)
        {
            if(State.phase>=MatchPhase.Victory||State.players.Count>=2||Find(id)!=null)return false;
            State.players.Add(new Fighter{id=id,tier=Mathf.Clamp(tier,1,3),position=ClampPosition((State.players.Count>0?State.players[0].position:Vector2.zero)+Vector2.right*1.2f)});return true;
        }
        public bool StartLocal()
        {
            if(State.phase!=MatchPhase.Waiting||State.players.Count<1)return false;
            localMode=true;State.phase=MatchPhase.Intermission;State.countdown=3;return true;
        }
        public Fighter Find(ulong id)=>State.players.Find(p=>p.id==id);
        public bool Start()
        {
            if(State.phase!=MatchPhase.Waiting||State.players.Count!=2)return false;
            State.phase=MatchPhase.Intermission;State.countdown=3;return true;
        }
        static bool Finite(Vector2 v)=>!float.IsNaN(v.x)&&!float.IsNaN(v.y)&&!float.IsInfinity(v.x)&&!float.IsInfinity(v.y);
        public void Input(ulong id,Vector2 move,bool attack,Vector2 aim=default,bool dash=false,bool revive=false)
        {
            var p=Find(id);if(p==null||!Finite(move))return;
            p.input=Vector2.ClampMagnitude(move,1);p.aim=Finite(aim)?Vector2.ClampMagnitude(aim,1):Vector2.zero;
            p.attack=attack;p.dashRequested|=dash;p.reviveRequested=revive;p.lastInput=time;
        }
        public void Disconnect(ulong id)
        {
            if(State.phase==MatchPhase.Waiting)State.players.RemoveAll(p=>p.id==id);
            else if(State.phase==MatchPhase.Fighting||State.phase==MatchPhase.Intermission)Finish(MatchPhase.Aborted);
        }
        void Finish(MatchPhase phase)
        {State.phase=phase;State.reward=phase==MatchPhase.Aborted?0:State.completedWaves*75+(phase==MatchPhase.Victory?250:0);}
        public static Vector2 ClampPosition(Vector2 p)=>new Vector2(Mathf.Clamp(p.x,-8,8),Mathf.Clamp(p.y,-3.8f,3.1f));
        // Shared by the host and local reconciliation, including dash distance and recharge.
        public static void MovePlayer(Fighter p,Vector2 move,Vector2 aim,bool dash,float dt)
        {
            p.dashCooldown=Mathf.Max(0,p.dashCooldown-dt);
            if(p.health<=0){p.dashTime=0;p.swing=0;p.attackResolved=true;return;}
            move=Vector2.ClampMagnitude(move,1);
            if(p.swing<=0){if(aim.sqrMagnitude>.01f)p.facing=aim.normalized;else if(move.sqrMagnitude>.01f)p.facing=move.normalized;}
            if(dash&&p.dashCooldown<=0)
            {
                p.dashTime=DashDuration;p.dashCooldown=DashRecharge;
                p.dashDirection=move.sqrMagnitude>.01f?move.normalized:p.facing;
                p.swing=0;p.attackResolved=true;
            }
            if(p.dashTime>0)
            {p.position+=p.dashDirection*(12.5f*Mathf.Min(dt,p.dashTime));p.dashTime=Mathf.Max(0,p.dashTime-dt);}
            else p.position+=move*(4.2f*dt);
            p.position=ClampPosition(p.position);
        }
        public static Fighter CopyMovement(Fighter p)=>new Fighter{position=p.position,facing=p.facing,health=p.health,dashDirection=p.dashDirection,dashTime=p.dashTime,dashCooldown=p.dashCooldown,swing=p.swing};
        public static float EnemyWindup(int kind)=>kind==3?.85f:kind==2?.65f:.42f;
        public static float EnemyRadius(int kind)=>kind==3?1.65f:.85f;
        Invader Spawn(int kind,Vector2 position)
        {
            int hp=kind==3?128:kind==2?18+State.wave*2:kind==1?8+State.wave*2:5+State.wave;
            if(localMode&&State.players.Count==1)hp=Mathf.Max(1,Mathf.CeilToInt(hp*.7f));
            var e=new Invader{id=++nextEnemy,kind=kind,boss=kind==3,health=hp,maxHealth=hp,position=position,nextAttack=time+.45f};
            State.enemies.Add(e);return e;
        }
        public void Tick(float dt)
        {
            time+=dt;
            if(State.phase==MatchPhase.Intermission)
            {
                State.countdown-=dt;
                if(State.countdown<=0)
                {
                    State.wave++;remaining=State.wave==5?1:4+State.wave*2;State.phase=MatchPhase.Fighting;spawnTimer=.4f;
                    foreach(var p in State.players){p.health=Mathf.Min(100,p.health+30);p.dashCooldown=0;p.dashTime=0;p.dashRequested=false;p.swing=0;p.reviveProgress=0;}
                }
            }
            if(State.phase!=MatchPhase.Fighting)return;
            spawnTimer-=dt;
            if(remaining>0&&spawnTimer<=0)
            {
                int kind=State.wave==5?3:State.wave>=3&&remaining%3==0?2:State.wave>=2&&remaining%2==0?1:0;
                Spawn(kind,new Vector2(random.Next(2)==0?-8.5f:8.5f,(float)random.NextDouble()*5.8f-3));
                remaining--;spawnTimer=State.wave==5?0:.95f;
            }
            foreach(var p in State.players)
            {
                p.hurt=Mathf.Max(0,p.hurt-dt);
                bool fresh=time-p.lastInput<.35f;
                MovePlayer(p,fresh?p.input:Vector2.zero,fresh?p.aim:Vector2.zero,fresh&&p.dashRequested,dt);p.dashRequested=false;
                if(p.health<=0)continue;
                float before=p.swing;p.swing=Mathf.Max(0,p.swing-dt);
                if(p.swing>0&&!p.attackResolved&&before>AttackDuration-AttackWindup&&p.swing<=AttackDuration-AttackWindup)
                {p.attackResolved=true;Strike(p);}
                if(p.attack&&fresh&&!p.reviveRequested&&p.dashTime<=0&&time>=p.nextAttack&&p.swing<=0)
                {
                    p.combo=time-p.lastAttack>.95f?1:p.combo%3+1;p.lastAttack=time;
                    p.swing=AttackDuration;p.nextAttack=time+AttackInterval;p.attackFacing=p.facing;p.attackResolved=false;p.attackId++;
                }
            }
            State.enemies.RemoveAll(e=>e.health<=0);
            var reinforcements=new List<Vector2>();
            var enemyPositions=new Dictionary<int,Vector2>();
            foreach(var invader in State.enemies)enemyPositions[invader.id]=invader.position;
            foreach(var e in State.enemies)
            {
                e.hurt=Mathf.Max(0,e.hurt-dt);e.stagger=Mathf.Max(0,e.stagger-dt);
                e.position+=e.velocity*dt;e.velocity=Vector2.Lerp(e.velocity,Vector2.zero,Mathf.Min(1,dt*12));
                if(e.boss&&!e.summoned&&e.health<=e.maxHealth/2)
                {e.summoned=true;reinforcements.Add(new Vector2(-7.8f,-2));reinforcements.Add(new Vector2(7.8f,2));}
                if(e.attackTimer>0)
                {
                    float before=e.attackTimer;e.attackTimer=Mathf.Max(0,e.attackTimer-dt);
                    if(before>.20f&&e.attackTimer<=.20f)EnemyStrike(e);
                    continue;
                }
                if(e.stagger>0)continue;
                Fighter target=null;float closest=e.boss?5f:3.3f;
                foreach(var p in State.players){float d=Vector2.Distance(e.position,p.position);if(p.health>0&&d<closest){closest=d;target=p;}}
                var destination=target==null?Vector2.zero:target.position;
                float range=e.boss?1.35f:target==null?.85f:.7f;
                if(Vector2.Distance(e.position,destination)>range)
                {
                    float speed=e.kind==0?1.75f:e.kind==1?1.4f:e.kind==2?1.05f:.95f;
                    e.position=Vector2.MoveTowards(e.position,destination,speed*dt);
                    Vector2 separation=Vector2.zero;
                    foreach(var other in State.enemies)if(other!=e){var delta=enemyPositions[e.id]-enemyPositions[other.id];float distance=delta.magnitude;if(distance>.01f&&distance<.52f)separation+=delta/distance*(.52f-distance);}
                    e.position+=Vector2.ClampMagnitude(separation,1)*dt*2;
                }
                else if(time>=e.nextAttack)
                {e.attackPoint=destination;e.attackTimer=EnemyWindup(e.kind)+.20f;e.nextAttack=time+EnemyWindup(e.kind)+(e.boss?1.6f:1.0f);}
            }
            foreach(var position in reinforcements)Spawn(0,position);
            foreach(var down in State.players)
            {
                if(down.health>0){down.reviveProgress=0;continue;}
                bool helping=State.players.Exists(p=>p!=down&&p.health>0&&p.reviveRequested&&time-p.lastInput<.35f&&p.dashTime<=0&&Vector2.Distance(p.position,down.position)<1.4f);
                down.reviveProgress=Mathf.Clamp(down.reviveProgress+(helping?dt:-dt*2),0,ReviveDuration);
                if(down.reviveProgress>=ReviveDuration){down.health=40;down.reviveProgress=0;down.invulnerable=time+1.0f;down.hurt=0;}
            }
            if(State.forgeHealth<=0||State.players.TrueForAll(p=>p.health<=0))Finish(MatchPhase.Defeat);
            else if(remaining==0&&State.enemies.Count==0)
            {
                State.completedWaves=State.wave;
                if(State.wave==5)Finish(MatchPhase.Victory);else{State.phase=MatchPhase.Intermission;State.countdown=4;}
            }
        }
        void Strike(Fighter p)
        {
            int damage=p.tier==3?8:p.tier==2?6:4;if(p.combo==3)damage=Mathf.CeilToInt(damage*1.5f);
            float reach=p.combo==3?2.0f:1.8f;
            foreach(var e in State.enemies)
            {
                var delta=e.position-p.position;
                if(delta.magnitude>reach||delta.sqrMagnitude>.35f&&Vector2.Dot(delta.normalized,p.attackFacing)<-.15f)continue;
                e.health-=damage;e.hurt=.16f;e.velocity=delta.normalized*(e.boss?.8f:p.combo==3?4.5f:2.8f);
                if(!e.boss&&(e.kind!=2||p.combo==3)){e.stagger=p.combo==3?.32f:.16f;e.attackTimer=0;e.nextAttack=Mathf.Max(e.nextAttack,time+.5f);}
            }
        }
        void EnemyStrike(Invader e)
        {
            float radius=EnemyRadius(e.kind);
            foreach(var p in State.players)
                if(p.health>0&&p.dashTime<=0&&time>=p.invulnerable&&Vector2.Distance(p.position,e.attackPoint)<=radius)
                {p.health=Mathf.Max(0,p.health-(e.boss?22:e.kind==2?14:9));p.invulnerable=time+.55f;p.hurt=.18f;}
            if(Vector2.Distance(Vector2.zero,e.attackPoint)<=radius)
                State.forgeHealth=Mathf.Max(0,State.forgeHealth-(e.boss?22:e.kind==2?12:7));
        }
    }
}
