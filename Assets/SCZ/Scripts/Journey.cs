using System;
using System.Collections.Generic;
using UnityEngine;
using static SCZ.Roads;
using P=UnityEngine.Vector2;
using V=UnityEngine.Vector3;

namespace SCZ
{
    public enum Destination { Story, Service, Explore }
    /// <summary>El itinerario sigue el grafo. Al conducir a mano sólo se consulta la máscara de suelo.</summary>
    public sealed class Journey
    {
        public readonly Roads roads;
        public readonly Notebook book;
        public readonly List<P> path=new();
        public readonly P[] stops=new P[9];
        public readonly Traffic traffic;
        public P pos,goal;
        public float speed,yaw,heading,elevation=16,distance=1,remaining;
        public int point,near=-1,site=-1,view;
        public bool auto,arrived,blocked;
        public Destination mode;
        public float goalDistance=999;
        public bool Driver=>book.driving;
        public bool Close=>goalDistance<(Driver?10.8f:5.3f);
        public bool CanBoard=>roads.Surface(pos)>=3;
        public bool HasStory=>!book.Finished;
        public float Cruise=>Driver?19f:5.5f;
        public float When=>speed;
        public bool notice,changed;
        public int activeSite=>mode==Destination.Service?book.delivery:mode==Destination.Story?book.Site:site;
        readonly District scene;
        readonly Kit kit;
        readonly Transform group,beacon,halo,target,trail,vehicle,carry;
        readonly Transform[] arrows=new Transform[16];
        readonly Transform[] bodies=new Transform[4];
        readonly Person[] heroes=new Person[7],guide=new Person[7];
        readonly int[] paints={0x008d73,0xe64743,0x3246b9,0x9428ae};
        readonly int[] trims={0xffb815,0xffedbf,0x4adfed,0xff68ab};
        float since,lastCalc,walking,orbit,fall,look,camRise,zoom,ground,turn,lean;
        bool first=true;
        public static P Start=>new(-63,-33);
        public static P Plaza=>new(-60,-36);
        public Journey(Roads graph,Notebook notebook,District district)
        {
            roads=graph;book=notebook;scene=district;kit=district.kit;
            scene.BeginWalk(book.night);group=scene.set;
            for(int i=0;i<stops.Length;i++)stops[i]=roads.Snap(Chronicle.Pickups[i]);
            pos=book.placed?new P(book.x,book.z):Start;
            if(!roads.Clear(pos,Driver)){pos=Start;book.driving=false;book.placed=false;}
            ground=roads.Ground(pos);
            yaw=heading=look=book.placed?book.yaw:175.5f;
            if(!book.placed)elevation=-7;
            traffic=new Traffic(kit,group,roads,stops,book);
            vehicle=Kit.Node(group,"Línea 24");
            carry=Kit.Node(vehicle,"Encomiendas",new V(0,3.04f,-1.47f));
            kit.Piece(carry,"Paquetes",b=>{
                for(int j=-1;j<=1;j++){
                    b.Box(new V(j*.534f,.293f,0),new V(.504f,.59f,.76f),j==0?0xef6623:0xffb740,.051f);
                    b.Box(new V(j*.534f,.297f,0),new V(.075f,.6f,.77f),0xffedaf);
                }
            });
            target=Kit.Node(group,"Encuentro");
            beacon=kit.Piece(target,"Insignia de parada",b=>{
                b.Ball(V.zero,new(.39f,.6f,.39f),Board.Gold,4,2);
                b.Ball(new V(0,.095f,0),new(.435f,.21f,.435f),0xfff3b0,4,2);
            },default,true);
            halo=kit.Piece(target,"Círculo de parada",b=>{
                b.Arc(V.zero,1.12f,.132f,Board.Gold,0,360,40);
                b.Arc(V.up*.006f,1.37f,.042f,0xfff4b5,0,360,42);
            },default,true);
            trail=Kit.Node(group,"Indicaciones");
            for(int j=0;j<arrows.Length;j++)
                arrows[j]=kit.Piece(trail,"Guía de calzada",b=>{
                    for(int s=-1;s<=1;s+=2)
                        b.Box(new(s*.337f,0,0),new(.29f,.032f,.95f),Board.Lime,.008f,Quaternion.Euler(0,-s*53,0));
                },default,true);
            Outfit();
            RefreshObjective();
            Step(default,false,0,0,0,0,.016f,0);
        }
        public void Outfit()
        {
            for(int i=0;i<heroes.Length;i++){
                if(i==book.character&&heroes[i]==null)heroes[i]=new Person(kit,group,i,i%4,false);
                if(heroes[i]!=null)heroes[i].root.gameObject.SetActive(i==book.character&&!Driver);
            }
            int n=book.paint;
            for(int i=0;i<bodies.Length;i++){
                if(i==n&&!bodies[i]){
                    bodies[i]=kit.Piece(vehicle,"Línea 24 · "+n,b=>Street.Line24(b,paints[n],trims[n]));
                    bodies[i].localRotation=Quaternion.Euler(0,-90,0);
                }
                if(bodies[i])bodies[i].gameObject.SetActive(n==i);
            }
            vehicle.gameObject.SetActive(Driver);
        }
        public void Park()
        {
            book.placed=true;book.x=pos.x;book.z=pos.y;book.yaw=heading;
        }
        public void RefreshObjective()
        {
            traffic.Apply();
            if(book.delivery>=0)SetGoal(Destination.Service,book.delivery);
            else if(!book.Finished)SetGoal(Destination.Story,book.Site);
            else
            {
                int j=0;
                for(;j<9 && book.Stamped(j);j++){}
                SetGoal(Destination.Explore,j<9?j:3);
            }
        }
        public void SetGoal(Destination kind,int id,P? custom=null)
        {
            mode=kind;site=id;
            goal=custom??stops[id];
            if(mode==Destination.Story && site==3 && !Driver)goal=Plaza;
            int actor=mode==Destination.Story?book.Current.actor:mode==Destination.Service?1:-1;
            for(int i=0;i<guide.Length;i++){
                if(i==actor && guide[i]==null)guide[i]=new Person(kit,target,i,i%4,false);
                if(guide[i]!=null)guide[i].root.gameObject.SetActive(i==actor);
            }
            carry.gameObject.SetActive(book.stage>0||book.delivery>=0);
            auto=arrived=blocked=false;goalDistance=P.Distance(pos,goal);
            Compute();
        }
        public bool Compute()
        {
            lastCalc=0;point=0;
            if(!roads.Route(pos,goal,Driver,path)){remaining=goalDistance;auto=false;return false;}
            remaining=0;
            P last=pos;
            foreach(var a in path){remaining+=P.Distance(a,last);last=a;}
            return true;
        }
        public bool Switch()
        {
            if(!CanBoard)return false;
            bool resume=auto;
            if(!Driver)
            {
                // El micro espera en la calzada más próxima, nunca encima de los jardines.
                int j=roads.Nearest(pos,true);
                if(j<0)j=roads.Nearest(pos);
                pos=roads.nodes[j];
                var d=roads.Direction(j);
                if(P.Dot(Forward(heading),d)<0)d=-d;
                yaw=heading=Yaw(d);
            }
            else
            {
                var right=Right(Forward(yaw));
                for(int j=3;j>=1;j--)if(roads.Clear(pos+right*j,false)){pos+=right*j;break;}
            }
            book.driving=!book.driving;walking=speed=turn=0;look=heading;
            elevation=Driver?16:12;view=0;distance=1;orbit=0;
            Outfit();
            SetGoal(mode,site,site<0?goal:null);
            if(resume)Go();
            Park();return true;
        }
        public void Teleport(int id)
        {
            pos=stops[id];
            if(id==3&&!Driver)pos=Start;
            speed=0;heading=yaw=look=Yaw(new P(Chronicle.Look[id].x,Chronicle.Look[id].z)-pos);
            first=true;auto=false;orbit=0;view=0;elevation=Driver?15:6;
            goalDistance=P.Distance(pos,goal);Compute();Locate();Park();
        }
        public void Orbit(float dx,float dy,float scroll)
        {
            if(dx!=0||dy!=0){
                orbit=Driver?2.75f:1000;
                heading+=dx; elevation=Mathf.Clamp(elevation+dy,-20,62);
                view=0;
            }
            distance=Mathf.Clamp(distance-scroll*.105f,.58f,1.62f);
        }
        public void CameraView()
        {
            view=(view+1)%3;
            orbit=0;heading=yaw;distance=1;
            elevation=view==0?(Driver?16:11):view==1?44:5;
        }
        public bool Go()
        {
            if(auto){auto=false;speed=0;return true;}
            if(Close){arrived=true;return false;}
            if(!Compute())return false;
            orbit=0;auto=true;
            elevation=view==0?(Driver?16:12):elevation;
            return true;
        }
        public void Stop(){auto=false;speed=0;}
        void Locate()
        {
            near=-1;float d=35.5f;
            for(int i=0;i<stops.Length;i++){
                float r=P.Distance(stops[i],pos);
                if(r<d){near=i;d=r;}
            }
            if(near>=0&&!book.Visited(near)){book.visits|=1<<near;changed=true;}
        }
        void Follow(float dt,bool fast)
        {
            float cruise=fast?Cruise*1.52f:Cruise;
            float toGo=remaining-(Driver?4.3f:1.52f);
            speed=Mathf.MoveTowards(speed,Mathf.Min(cruise,Mathf.Sqrt(Mathf.Max(0,toGo)*cruise*2.15f)+.5f),dt*(Driver?14:8));
            float step=Mathf.Max(0,Mathf.Min(speed*dt,toGo));
            while(step>0&&point<path.Count){
                P dif=path[point]-pos;
                float d=dif.magnitude;
                if(d>.01f)yaw=Mathf.LerpAngle(yaw,Yaw(dif),Mathf.Min(1,dt*11));
                if(step>=d){step-=d;pos=path[point++];remaining-=d;}
                else {pos+=dif*(step/d);remaining-=step;step=0;}
            }
            if(point>=path.Count||toGo<.14f){
                Stop();arrived=true;
            }
            else {
                var focus=Ahead(Driver?7.5f:3.5f,out _);
                if((focus-pos).sqrMagnitude>.01f)yaw=Mathf.LerpAngle(yaw,Yaw(focus-pos),Mathf.Min(.78f,dt*19));
            }
        }
        P Ahead(float gap,out P dir)
        {
            P s=pos;
            dir=Forward(yaw);
            for(int j=point;j<path.Count;j++){
                P delta=path[j]-s;
                float d=delta.magnitude;
                if(d>.001f)dir=delta/d;
                if(d>=gap)return s+dir*gap;
                gap-=d;s=path[j];
            }
            return s;
        }
        bool Move(P step)
        {
            if(roads.Clear(pos+step,Driver)){pos+=step;return true;}
            // Deslizamiento a lo largo del cordón. No se atraviesan las manzanas.
            P x=new(step.x,0),z=new(0,step.y);
            if(Mathf.Abs(step.y)>Mathf.Abs(step.x))(x,z)=(z,x);
            if(x.sqrMagnitude>.00001f && roads.Clear(pos+x,Driver)){pos+=x;return true;}
            if(z.sqrMagnitude>.00001f && roads.Clear(pos+z,Driver)){pos+=z;return true;}
            return false;
        }
        void Manual(P input,float dt,bool fast)
        {
            P dir=Forward(heading);
            if(Driver)
            {
                float goalSpeed=input.y>=0?input.y*(fast?27:17.3f):input.y*7.45f;
                speed=Mathf.MoveTowards(speed,goalSpeed,dt*(Mathf.Abs(goalSpeed)>Mathf.Abs(speed)?10.3f:20.7f));
                turn=Mathf.MoveTowards(turn,input.x,dt*6.1f);
                yaw+=turn*(speed<-.1f?-1:1)*dt*Mathf.Lerp(119,74,Mathf.Abs(speed)/25);
                dir=Forward(yaw);
            }
            else
            {
                dir=(dir*input.y+Right(dir)*input.x).normalized;
                if(dir.sqrMagnitude>.1f)yaw=Mathf.LerpAngle(yaw,Yaw(dir),dt*17);
                speed=Mathf.MoveTowards(speed,Mathf.Min(1,input.magnitude)*(fast?7.9f:4.12f),dt*28);
                if(dir==P.zero)dir=Forward(yaw);
            }
            float delta=dt*speed;
            int steps=Mathf.Max(1,Mathf.CeilToInt(Mathf.Abs(delta)*2.6f));
            blocked=false;
            for(int j=0;j<steps;j++){
                if(!Move(dir*(delta/steps))){blocked=Mathf.Abs(speed)>.12f;speed=0;break;}
            }
            if(input.sqrMagnitude>.01f)arrived=false;
            if(point<path.Count && P.Distance(pos,path[point])<1.6f)point++;
            if(lastCalc>.54f && (pos-lastStart).sqrMagnitude>5){Compute();lastStart=pos;}
        }
        P lastStart;
        public void Step(P input,bool fast,float dx,float dy,float scroll,float spin,float dt,float time)
        {
            since+=dt;lastCalc+=dt;
            if(input.sqrMagnitude>.04f && auto){auto=false;speed=0;}
            Orbit(dx+spin*dt*113,dy,scroll);
            P before=pos;float old=yaw;
            if(auto)Follow(dt,fast);else Manual(input,dt,fast);
            float walked=P.Distance(before,pos);
            book.meters+=walked;walking+=walked*2.51f;
            if(since>12 && walked>0){since=0;changed=true;}
            goalDistance=P.Distance(pos,goal);Locate();
            orbit-=dt;
            if((auto||Driver) && orbit<=0)heading=Mathf.LerpAngle(heading,yaw,1-Mathf.Exp(-dt*5.6f));
            look=Mathf.LerpAngle(look,heading,first?1:1-Mathf.Exp(-dt*13));
            ground=Mathf.Lerp(ground,roads.Ground(pos),first?1:dt*21);
            float rise=elevation;
            float dist=(view==1?25:view==2?(Driver?8.6f:3.62f):Driver?12.6f:6.41f)*distance;
            float tilt=Mathf.Asin(Mathf.Clamp((1.2f-(Driver?1.88f:1.33f))/dist,-1,1))*Mathf.Rad2Deg;
            rise=Mathf.Max(rise,tilt);
            camRise=Mathf.Lerp(camRise,rise,first?1:dt*8);
            zoom=Mathf.Lerp(zoom,dist,first?1:dt*9);
            // Una inclinación de vista hacia arriba se obtiene mirando por encima del personaje.
            float angle=camRise+Mathf.Min(0,elevation-tilt);
            scene.Follow(pos,ground,look,angle,zoom,view==1?53:Mathf.Lerp(59,68,Mathf.Abs(speed)/26),Driver);
            lean=Mathf.Lerp(lean,Mathf.Clamp(Mathf.DeltaAngle(old,yaw)/Mathf.Max(.002f,dt)*-.017f,-3.5f,3.5f),dt*5);
            if(Driver){
                vehicle.SetPositionAndRotation(World(pos,ground),Quaternion.Euler(0,yaw,lean));
            }
            else{
                var body=heroes[book.character];
                body.root.SetPositionAndRotation(World(pos,ground),Quaternion.Euler(0,yaw,0));
                body.Walk(Mathf.Abs(speed)>.05f?walking:time,Mathf.Clamp01(Mathf.Abs(speed)*.28f),fall>0);
            }
            fall-=dt;
            traffic.Tick(pos,Forward(look),dt,time,Driver);
            if(goalDistance<145)
            {
                target.gameObject.SetActive(true);
                var p=goal;
                if(Driver||site!=3){
                    var side=Right(Forward(Yaw(goal-pos)));
                    float offset=Driver?2.07f:1.35f;
                    if(roads.Clear(goal+side*offset,false))p+=side*offset;
                }
                target.position=roads.On(p,.037f);
                target.rotation=Quaternion.Euler(0,Yaw(pos-p),0);
                if(mode!=Destination.Explore)guide[mode==Destination.Service?1:book.Current.actor].Idle(time,Close);
                beacon.localPosition=new V(0,2.89f+.16f*Mathf.Sin(time*3.4f),0);
                beacon.localRotation=Quaternion.Euler(0,time*91,0);
                halo.localScale=V.one*(1.04f+.051f*Mathf.Sin(time*5.1f));
            }
            else target.gameObject.SetActive(false);
            float gap=Driver?5:2.41f;
            for(int i=0;i<arrows.Length;i++)
            {
                float at=gap+(i+Mathf.Repeat(time*.83f,1))*(Driver?5.7f:3.5f);
                bool active=book.guide && path.Count>0 && !Close && at<remaining-1.1f;
                var obj=arrows[i];if(active!=obj.gameObject.activeSelf)obj.gameObject.SetActive(active);
                if(!active)continue;
                P p=Ahead(at,out var d);
                obj.SetPositionAndRotation(roads.On(p,.046f),Quaternion.Euler(0,Yaw(d),0));
            }
            first=false;
        }
        public void Wave(){fall=1.06f;}
        public void HideNavigation(bool hide){target.gameObject.SetActive(!hide);trail.gameObject.SetActive(!hide);}
    }
}
