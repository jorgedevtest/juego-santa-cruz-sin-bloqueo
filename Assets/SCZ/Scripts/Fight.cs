using System;
using System.Collections.Generic;
using UnityEngine;
using V = UnityEngine.Vector2;

namespace SCZ
{
    public enum Pulse { Deploy, Order, Impact, Flash, Shot, Refill, Boost, Windup, Daze, Wave, Retreat, Victory, Loss }
    public sealed class Fighter
    {
        public int id, team, role, variant, obstacle;
        public bool rival => team<0;
        public bool alive => hp>0;
        public V p, velocity, aim, impulse, home, slot;
        public float hp, max, force, range, speed, interval, attack, hit, stun, block, cooldown, wind, outTime, vault, vaultCooldown;
        public bool charged;
        public Fighter target;
    }
    public sealed class Group
    {
        public int role, level, remaining;
        public float cooldown, buff, marching;
        public bool deployed, hold;
        public V goal;
        public Fighter focus;
    }

    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public class Fight
    {
        // La simulación usa segundos de juego a 30 Hz. Nunca depende de la frecuencia de render.
        public const float Dt=1f/30, Radius=3.35f;
        public static readonly V Zone = new(6.55f,0);
        public static readonly V RubbleClimbPos = new(1.85f, 1.85f);
        public static readonly V RubbleVaultPos = new(4.15f, -1.85f);
        public static readonly V[] Snacks={ new(-2.4f,3.55f),new(.65f,-3.6f) };
        public readonly List<Fighter> units = new(52);
        public readonly Group[] groups = new Group[3];
        public readonly float[] pickups = {0,0};
        public readonly int difficulty, chapter, site;
        public readonly float duration;
        readonly System.Random rng;
        public int waiting, enemies, active, inside, contested, waves, used, collected, hits, step;
        public float energy=52, progress, fiesta, nextWave;
        public float Time => step*Dt;
        public bool Running => started && !over;
        public bool started, over, won;
        public Action<Pulse,Fighter,V,float> effect;

        public Fight(Profile player,int slot)
        {
            difficulty=player.Difficulty(slot); chapter=player.chapter; site=player.order[slot];
            rng=new System.Random(player.seed ^ (site+557)*37 ^ (chapter+9)*301);
            duration=6.5f+.62f*(difficulty-1);
            for(int i=0;i<3;i++){
                int id=player.squad[i];
                groups[i]=new Group { role=id,level=player.levels[id], goal=Zone };
            }
            if(chapter==2) pickups[1]=25;
            waiting=chapter==0?0:chapter==4?2:1;
            nextWave=chapter==4?11:12;
            Rivals(8+difficulty+chapter/2,false);
        }

        void Rivals(int count,bool reinforcement)
        {
            for(int j=0;j<count;j++)
            {
                int row=j/5;
                int kind= j%5==2 && row%2==0 ? 2 : row>=1 && j%3!=0 ? 1 : 0;
                if(reinforcement && j%3==0) kind=2;
                float multiplier=1+chapter*.075f+(difficulty-chapter-1)*.06f;
                float hp=(kind==2?137:kind==1?64:86)*1.39f*multiplier;
                V p=new V((reinforcement?10.5f:3.75f)+row*1.8f+Rand(-.31f,.31f),
                    (j%5-2)*1.77f+Rand(-.23f,.23f));
                var u=new Fighter {id=units.Count, team=-1, role=7+kind, variant=rng.Next(5),
                    p=p,home=p,hp=hp,max=hp,aim=V.left,force=(kind==2?15.5f:kind==1?9:11.4f)*multiplier,
                    range=kind==1?4.95f:kind==2?1.54f:1.32f, speed=kind==2?1.53f:kind==1?1.86f:2.1f,
                    cooldown=Rand(.16f,.65f),interval=kind==1?1.73f:kind==2?1.6f:1.28f};
                units.Add(u); enemies++;
            }
        }

        public bool Deploy(int i,V position)
        {
            if(over || i<0 || i>2 || groups[i].deployed) return false;
            started=true;
            var g=groups[i]; g.deployed=true;
            Crew c=Guide.Crews[g.role];
            float hp=c.stamina*1.39f*(1+.157f*(g.level-1));
            var center=new V(Mathf.Clamp(position.x,-11.4f,-6.9f),Mathf.Clamp(position.y,-3.45f,3.45f));
            for(int k=0;k<c.count;k++)
            {
                V local=new V(-(k%2)*1.1f,(k-(c.count-1)*.5f)*1.04f);
                var u=new Fighter{ id=units.Count, team=i,role=g.role,variant=rng.Next(6), p=Bounds(center+local),aim=V.right,
                    slot=local, max=hp,hp=hp,force=c.strength*(1+.12f*(g.level-1)),range=c.range,speed=c.speed,
                    interval=c.interval,cooldown=Rand(.05f,.35f) };
                units.Add(u); active++; g.remaining++;
            }
            effect?.Invoke(Pulse.Deploy,units[^1],center,i);
            return true;
        }
        public void DeployAll()
        {
            for(int i=0;i<3;i++) Deploy(i,new V(i==0?-7.2f:-10.2f,i==0?0:i==1?2.4f:-2.4f));
        }
        public void Command(int i,V point,bool hold=false)
        {
            if(!Running || i>2) return;
            if(i<0){for(int k=0;k<3;k++) Command(k, point, hold); return;}
            var g=groups[i];
            if(g.remaining==0)return;
            g.goal=Bounds(point); g.hold=hold;
            g.marching=5.5f;
            g.focus=null;
            float d=1.8f;
            if(!hold)
                foreach(var u in units) if(u.rival && u.alive && Dist(u.p,point)<d)
                {g.focus=u;d=Dist(u.p,point);}
            effect?.Invoke(Pulse.Order,null,g.goal,i);
        }
        public void Auto(int i)
        {
            for(int k=0;k<3;k++) if(i<0 || k==i)
            {
                var g=groups[k];g.hold=false;g.marching=0;g.focus=null;g.goal=Zone;
            }
        }
        public bool CanPower(int i) => Running && i>=0 && i<3 && groups[i].remaining>0 &&
            groups[i].cooldown<=0 && energy>=Guide.Crews[groups[i].role].cost;
        public bool Power(int i)
        {
            if(!CanPower(i)) return false;
            used++;
            var g=groups[i];
            int role=g.role;
            energy-=Guide.Crews[role].cost;
            g.cooldown=12.5f-(g.level-1)*.65f;
            g.buff=role==5?8:role==4?3:6;
            if(role==2) fiesta=6;
            if(role==4) Auto(i);
            bool extra=false;
            foreach(var u in units)
            {
                if(u.rival || !u.alive) continue;
                if(role==1) Heal(u,.32f);
                if(role==3 && NearGroup(u,i,4.5f)) u.block=6;
                if(u.team!=i)continue;
                if(role==0) Heal(u,.4f);
                if(role==4) u.charged=true;
                if(role==5 && Dist(u.p,Zone)<Radius)extra=true;
                if(role==0 || role==6)
                {
                    foreach(var v in units) if(v.rival && v.alive && Dist(v.p,u.p)<2.75f)
                    {
                        v.impulse=Dir(v.p-u.p)*5f;
                        v.stun=Mathf.Max(v.stun,.68f);
                        v.wind=0;
                    }
                }
                effect?.Invoke(Pulse.Boost,u,u.p,role);
            }
            if(extra)energy=Mathf.Min(100,energy+18);
            return true;
        }

        bool NearGroup(Fighter u,int team,float radius)
        {
            foreach(var v in units) if(v.alive && v.team==team && Dist(u.p,v.p)<radius)return true;
            return false;
        }

        static void Heal(Fighter u,float part){u.hp=Mathf.Min(u.max,u.hp+u.max*part);}
        static float Dist(V a,V b)=>(a-b).magnitude;
        static V Dir(V v)=>v.sqrMagnitude<.0001f ? V.right : v.normalized;
        static V Bounds(V p)=>new(Mathf.Clamp(p.x,-12.95f,12.95f),Mathf.Clamp(p.y,-4.67f,4.67f));
        float Rand(float a,float b)=>a+(float)rng.NextDouble()*(b-a);
        static void Tick(ref float a){if(a>0)a=Mathf.Max(0,a-Dt);}

        // Bolas de papel y destellos de comparsa siguen una parábola visual.
        struct Flight { public Fighter from,to; public float at, power; }
        readonly List<Flight> shots=new(32);

        void Strike(Fighter u,Fighter victim,float power)
        {
            if(!victim.alive) return;
            float scale=victim.block>0?.32f:victim.role==3?.84f:1;
            if(victim.team>=0 && groups[victim.team].hold) scale*=.82f;
            victim.hp=Mathf.Max(0,victim.hp-power*scale);
            victim.hit=.18f;
            hits++;
            var push=Dir(victim.p-u.p);
            victim.impulse+=push*((u.role==9?4.6f:u.range>3?.85f:1.8f)*scale);
            if(u.charged)
            {
                victim.stun=1.35f;victim.wind=0;
                victim.impulse=push*5f;u.charged=false;
            }
            effect?.Invoke(Pulse.Impact,victim,victim.p,power*scale);
            if(victim.alive) return;
            victim.outTime=Time;
            if(victim.rival){enemies--;energy=Mathf.Min(100,energy+3.5f);}
            else { active--;groups[victim.team].remaining--; }
            effect?.Invoke(Pulse.Retreat,victim,victim.p,0);
        }

        void Attack(Fighter u,Fighter target,Group group)
        {
            float power=u.force*Rand(.91f,1.12f);
            if(u.role==6 && group.buff>0)power*=1.7f;
            u.attack=.39f;
            u.cooldown=u.interval*Rand(.9f,1.08f)*(fiesta>0 && !u.rival?.61f:1);
            if(u.range>3)
            {
                shots.Add(new Flight{from=u,to=target,at=Time+.4f,power=power});
                effect?.Invoke(Pulse.Shot,u,target.p,.4f);
            }
            else if(u.role==9)
            {
                u.wind=.72f;
                effect?.Invoke(Pulse.Windup,u,u.p,.72f);
            }
            else Strike(u,target,power);
        }

        void Think(Fighter u)
        {
            if(!u.alive)return;
            Tick(ref u.attack); Tick(ref u.hit); Tick(ref u.stun); Tick(ref u.block); Tick(ref u.cooldown);
            Tick(ref u.vault); Tick(ref u.vaultCooldown);
            u.velocity=V.zero;
            if(u.stun>0)return;
            if(u.vault>0)
            {
                V cross=u.aim.sqrMagnitude>.01f?u.aim:(u.rival?V.left:V.right);
                u.velocity=Dir(cross)*Mathf.Max(u.speed,2.4f);
                return;
            }
            if(u.wind>0)
            {
                Tick(ref u.wind);
                if(u.wind<=0){
                    foreach(var other in units)
                        if(other.alive && !other.rival && Dist(other.p,u.p)<2.32f) Strike(u,other,u.force);
                    effect?.Invoke(Pulse.Daze,u,u.p,2.32f);
                }
                return;
            }
            Group g=u.rival?null:groups[u.team];
            bool ordered=!u.rival && (g.marching>0 || g.hold);
            bool chasing=ordered && g.focus!=null && g.focus.alive;
            float nearest=float.MaxValue;
            Fighter tgt=null;
            foreach(var v in units)
            {
                if(!v.alive || v.rival==u.rival)continue;
                float d=(u.p-v.p).sqrMagnitude;
                if(v==u.target)d*=.87f;
                if(d<nearest){nearest=d;tgt=v;}
            }
            if(chasing && (nearest>u.range*u.range || u.range>3))tgt=g.focus;
            u.target=tgt;
            V dest;
            if(u.rival) dest=tgt==null?u.home:tgt.p;
            else if(chasing)dest=g.focus.p;
            else if(ordered) dest=g.goal+u.slot*.7f;
            else dest=Zone+u.slot*.55f;
            float distance=tgt==null?100:Dist(u.p,tgt.p);
            bool rush=u.role==4 && g.buff>0;
            bool advance=ordered && !chasing && Dist(u.p,dest)>.64f;
            if(!ordered && !u.rival && !rush && distance<(u.range>3?7f:4.75f))dest=tgt.p;
            if(u.rival && tgt!=null && u.role==8 && distance<2.7f && u.p.x<10.8f)
                dest=u.p+Dir(u.p-tgt.p)*1.3f;
            if(tgt!=null && distance<=u.range && (!advance || u.range>3 || distance<1.12f))
            {
                u.aim=Dir(tgt.p-u.p);
                if(u.cooldown<=0) Attack(u,tgt,g);
                if(!advance && !(u.role==8 && distance<2.7f && u.p.x<10.8f))return;
            }
            V delta=dest-u.p;
            if(delta.sqrMagnitude<.11f)return;
            float pace=u.speed*(rush?2.25f:1f)*(u.attack>.19f?.45f:1);
            u.velocity=Dir(delta)*pace;
            if(u.attack<=0)u.aim=Dir(delta);
            if(u.vaultCooldown<=0 && u.velocity.sqrMagnitude>.04f)
            {
                if(Mathf.Abs(u.p.x-RubbleClimbPos.x)<.85f && Mathf.Abs(u.p.y-RubbleClimbPos.y)<1.55f)
                {
                    u.obstacle=1; u.vault=.85f; u.vaultCooldown=1.65f;
                }
                else if(Mathf.Abs(u.p.x-RubbleVaultPos.x)<.72f && Mathf.Abs(u.p.y-RubbleVaultPos.y)<1.55f)
                {
                    u.obstacle=2; u.vault=.72f; u.vaultCooldown=1.65f;
                }
            }
        }

        void Separate()
        {
            for(int i=0;i<units.Count;i++)
            {
                var u=units[i]; if(!u.alive)continue;
                for(int j=i+1;j<units.Count;j++){
                    var v=units[j]; if(!v.alive)continue;
                    V diff=u.p-v.p;
                    float min=(u.rival==v.rival?1.07f:1.14f)+(u.role==9||v.role==9?.08f:0);
                    if(diff.sqrMagnitude>=min*min) continue;
                    V offset=Dir(diff)*((min-diff.magnitude)*.47f);
                    u.p+=offset; v.p-=offset;
                }
                u.p=Bounds(u.p);
            }
        }

        public void Advance()
        {
            if(!Running)return;
            step++;
            Tick(ref fiesta);
            energy=Mathf.Min(100,energy+Dt*(chapter==3?2.45f:3.65f));
            foreach(var g in groups)
            {
                Tick(ref g.buff);Tick(ref g.cooldown);Tick(ref g.marching);
            }
            if(waiting>0 && (Time>=nextWave || enemies<3 || progress>.63f))
            {
                waiting--;waves++;nextWave=Time+11;
                Rivals(3+chapter/3,true);
                effect?.Invoke(Pulse.Wave,null,new V(11,0),waves);
            }
            for(int j=shots.Count-1;j>=0;j--)
            {
                var s=shots[j];if(s.at>Time)continue;
                shots.RemoveAt(j);
                if(s.to.alive)Strike(s.from,s.to,s.power);
            }
            foreach(var u in units) Think(u);
            foreach(var u in units)
            {
                if(!u.alive)continue;
                u.p+=Dt*(u.velocity+u.impulse);
                u.impulse*=.79f;
            }
            Separate();
            for(int k=0;k<2;k++)Tick(ref pickups[k]);
            inside=contested=0;
            float bonus=1;
            foreach(var u in units)
            {
                if(!u.alive)continue;
                if(Dist(u.p,Zone)<=Radius)
                {
                    if(u.rival) contested++;
                    else
                    {
                        inside++;
                        if(u.role==5)bonus=groups[u.team].buff>0?2.35f:1.2f;
                    }
                }
                if(u.rival)continue;
                for(int k=0;k<2;k++) if(pickups[k]<=0 && Dist(u.p,Snacks[k])<1.02f)
                {
                    pickups[k]=chapter==2?36:19;
                    collected++;
                    energy=Mathf.Min(100,energy+23);
                    foreach(var v in units)if(v.team==u.team && v.alive) Heal(v,.20f);
                    effect?.Invoke(Pulse.Refill,u,Snacks[k],23);
                }
            }
            if(inside>contested)
                progress=Mathf.Min(1,progress+Dt*bonus*Mathf.Min(1.35f,.76f+.115f*(inside-contested))/duration);
            else if(contested>0 && inside==0)progress=Mathf.Max(0,progress-Dt*.021f);
            if(progress>=1) Finish(true);
            else if(active==0 && groups[0].deployed && groups[1].deployed && groups[2].deployed) Finish(false);
        }
        public void Finish(bool win)
        {
            if(over)return;
            over=true;won=win;
            effect?.Invoke(win?Pulse.Victory:Pulse.Loss,null,Zone,0);
        }
    }
}
