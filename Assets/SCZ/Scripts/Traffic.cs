using System;
using System.Collections.Generic;
using UnityEngine;
using V=UnityEngine.Vector3;
using P=UnityEngine.Vector2;
using static SCZ.Roads;

namespace SCZ
{
    /// <summary>Peatones y tráfico local. Los actores se reutilizan al cambiar de barrio.</summary>
    public sealed class Traffic
    {
        sealed class Traveller
        {
            public Transform pivot;
            public Person person;
            public int from,to;
            public float progress,speed,offset,time,wait;
            public P p,d;
            public bool bus;
            public bool Foot=>person!=null;
        }
        readonly Traveller[] stream=new Traveller[42];
        readonly List<int> candidates=new();
        readonly Roads graph;
        readonly System.Random rng=new(2409);
        readonly List<(Person actor,int site)> locals=new();
        readonly Transform[] upgrades=new Transform[6],stops=new Transform[9];
        readonly P[] destinations;
        readonly Kit kit;
        readonly Transform parent;
        readonly Notebook log;
        P scanned=new(-9999,-9999);
        int lost;
        readonly Transform ball;
        public Traffic(Kit kit,Transform parent,Roads roads,P[] destinations,Notebook log)
        {
            this.kit=kit;this.parent=parent;graph=roads;this.destinations=destinations;this.log=log;
            int[] palette={0xede9d2,0xffcf26,0xd8493b,0x40b5ee,0x509685,0xd8dad1,0xe98732};
            for(int i=0;i<stream.Length;i++)
            {
                var a=stream[i]=new Traveller();
                if(i<15)
                {
                    a.bus=i%6==0;
                    a.pivot=Kit.Node(parent,"Circulación");
                    if(a.bus){
                        var b=kit.Piece(a.pivot,"Micro · ruta",Street.Bus);
                        b.localRotation=Quaternion.Euler(0,-90,0);
                        b.localScale=V.one*.91f;
                    }
                    else kit.Piece(a.pivot,"Taxi "+i%7,b=>Street.Car(b,palette[i%7],i%7==1));
                    a.speed=7+rng.Next(7);
                }
                else
                {
                    var person=a.person=new Person(kit,parent,rng.Next(7),rng.Next(4),false);
                    a.pivot=person.root;
                    a.speed=1.1f+.11f*rng.Next(8);
                }
                a.time=i;
                a.pivot.gameObject.SetActive(false);
            }
            for(int j=0;j<stops.Length;j++)CreateStop(j);
            ball=kit.Piece(upgrades[3],"Pelota",b=>{
                b.Ball(V.zero,V.one*.28f,0xfff4d6);
                for(int i=0;i<6;i++)b.Ball(Quaternion.Euler(0,i*60,0)*new V(.24f,0,0),new V(.071f,.083f,.083f),0x202435,5,3);
            });
            Apply();
        }
        void CreateStop(int site)
        {
            var p=destinations[site];
            int j=graph.Nearest(p);
            var direction=graph.Direction(j);
            if(direction.y<0)direction=-direction;
            P outside=Right(direction);
            // En las dos calles junto al centro el público mira hacia el monumento.
            if(site==3||site==0)outside=P.left;
            if(site==4)outside=P.right;
            float w=Mathf.Clamp(graph.widths[j]-.23f,1.82f,6.6f);
            if(site==3)w=6.3f;
            var tr=stops[site]=Kit.Node(parent,"Parada "+Guide.Sites[site].name,graph.On(p+outside*w,.018f));
            tr.localRotation=Quaternion.Euler(0,Yaw(outside),0);
            kit.Piece(tr,"Paradero",Street.Stop,new V(1.65f,0,0));
            kit.Piece(tr,"Banco",Street.Bench,new V(0,0,.2f));
            AddLocal(tr,site,-1.72f,-.44f,site%7,site%4);
            AddLocal(tr,site,-2.53f,.24f,(site+2)%7,(site+1)%4);
            if(site==3){
                // Paseo social frente a la catedral.
                var patio=stops[3];
                kit.Piece(patio,"Jugos",b=>Street.Stall(b,false),new V(0,0,4.2f));
                kit.Piece(patio,"Banderines de feria",b=>Street.Flags(b,-6,6,0,4.9f),new V(0,0,3.1f));
                for(int i=0;i<6;i++)AddLocal(patio,3,1.96f*(i-3),1.67f,i,(i+2)%4);
            }
            for(int u=0;u<upgrades.Length;u++)
            {
                if(Chronicle.All[u].end!=site)continue;
                var stage=upgrades[u]=Kit.Node(tr,"Historia "+(u+1),new V(site==3?-12:6.66f,0,.11f));
                if(u==2)kit.Piece(stage,"Mercadito",b=>Street.Stall(b,true));
                else if(u==1){
                    kit.Piece(stage,"Techo de parada",b=>{
                        b.Box(new V(0,3.22f,0),new V(5.5f,.32f,2.36f),0x15b88f,.097f);
                        for(int s=-1;s<=1;s+=2)b.Tube(new V(s*2.41f,0,.43f),new V(s*2.41f,3.14f,.43f),.09f,.09f,0x213445);
                    });
                }
                else if(u==4)kit.Piece(stage,"Tajibos de Mar",b=>{
                    for(int k=-1;k<=1;k++)Street.Tree(b,new V(k*3.36f,0,.5f),6.42f+k,k==0?6:5,k+5);
                });
                else if(u==3)kit.Piece(stage,"Arco",b=>{
                    for(int s=-1;s<=1;s+=2)b.Tube(new V(s*2.2f,0,0),new V(s*2.2f,2.5f,0),.07f,.07f,0xfff1dd);
                    b.Tube(new V(-2.2f,2.5f,0),new V(2.2f,2.5f,0),.07f,.07f,0xfff1dd);
                });
                else
                {
                    kit.Piece(stage,"Fiesta",b=>{
                        Street.Flags(b,-4.7f,4.7f,1,5);
                        foreach(int s in new[]{-1,1}){
                            b.Box(new V(s*3.5f,1,0),new V(1.12f,2,.793f),0x182339,.08f);
                            for(int h=0;h<2;h++)b.Tube(new V(s*3.5f,.56f+h*.927f,-.38f),new V(s*3.5f,.56f+h*.927f,-.44f),.402f,.37f,0x36455e,12);
                        }
                    });
                }
                for(int k=0;k<5;k++)AddLocal(stage,site,(k-2)*1.35f,-1.16f-Mathf.Cos(k),k==0?Chronicle.All[u].actor:(k+u)%7,k%4);
            }
        }
        void AddLocal(Transform tr,int id,float x,float z,int type,int variant)
        {
            var person=new Person(kit,tr,type,variant,false);
            person.root.localPosition=new V(x,0,z);
            person.root.localRotation=Quaternion.Euler(0,180+rng.Next(-66,65),0);
            locals.Add((person,id));
        }
        public void Apply(){for(int i=0;i<upgrades.Length;i++)upgrades[i].gameObject.SetActive(i<log.story);}
        int Next(int from,int at)
        {
            var options=graph.next[at];
            int choice=rng.Next(options.Length);
            if(options[choice]==from && options.Length>1)choice=(choice+1)%options.Length;
            return options[choice];
        }
        void FindStreets(P here)
        {
            if((scanned-here).sqrMagnitude<25*25)return;
            scanned=here;
            candidates.Clear();
            for(int i=0;i<graph.nodes.Length;i++)
                if((graph.nodes[i]-here).sqrMagnitude<118*118)candidates.Add(i);
        }
        static float Ease(float x)=>x*x*(3-2*x);
        bool Respawn(Traveller a,P here,P aim,bool first)
        {
            if(candidates.Count==0)return false;
            for(int j=0;j<24;j++)
            {
                int i=candidates[rng.Next(candidates.Count)];
                var d=graph.nodes[i]-here;
                float dist=d.magnitude;
                if(dist>(first?67:113) || dist<(first?(a.Foot?5:14):P.Dot(d,aim)>0?61:21))continue;
                int target=graph.next[i][rng.Next(graph.next[i].Length)];
                if((graph.nodes[i]-graph.nodes[target]).sqrMagnitude<3)continue;
                var v=graph.nodes[i];
                bool free=true;
                foreach(var other in stream)
                    if(other!=a && other.Foot==a.Foot && other.pivot.gameObject.activeSelf && (other.p-v).sqrMagnitude<(a.Foot?3:55)){free=false;break;}
                if(!free)continue;
                a.from=i;a.to=target;a.progress=0;a.wait=0;a.p=v;
                a.d=graph.Direction(i,Array.IndexOf(graph.next[i],target));
                a.offset=a.Foot?graph.widths[i]-.44f:Mathf.Clamp(graph.widths[i]-.1f-(a.bus?1.54f:1.09f),.06f,2.2f);
                a.pivot.rotation=Quaternion.Euler(0,Yaw(a.d),0);
                a.pivot.gameObject.SetActive(true);
                return true;
            }
            return false;
        }
        public void Tick(P here,P aim,float dt,float t,bool driver)
        {
            FindStreets(here);
            for(int j=0;j<stops.Length;j++)
            {
                bool near=(destinations[j]-here).sqrMagnitude<148*148;
                if(stops[j].gameObject.activeSelf!=near)stops[j].gameObject.SetActive(near);
            }
            foreach(var a in locals)
                if(a.actor.root.gameObject.activeInHierarchy)a.actor.Idle(t,a.actor.root.parent!=stops[a.site]);
            if(ball.gameObject.activeInHierarchy)
                ball.localPosition=new V(1.8f*Mathf.Sin(t*2),.32f+.56f*Mathf.Abs(Mathf.Sin(t*4)),-2.16f);
            bool first=lost++==0;
            foreach(var a in stream)
            {
                if(!a.pivot.gameObject.activeSelf || (here-a.p).sqrMagnitude>144*144)
                {
                    a.pivot.gameObject.SetActive(false);
                    if(!Respawn(a,here,aim,first))continue;
                }
                P d=here-a.p;
                bool wave=d.sqrMagnitude<7;
                bool givingWay=a.Foot?d.sqrMagnitude<(driver?12:1.4f):d.sqrMagnitude<(driver?67:29)&&P.Dot(d,a.d)>0&&Mathf.Abs(P.Dot(d,Right(a.d)))<1.8f;
                if(!a.Foot && !givingWay)foreach(var b in stream){
                    if(b==a||b.Foot||!b.pivot.gameObject.activeSelf)continue;
                    P v=b.p-a.p;
                    if(v.sqrMagnitude>40||P.Dot(v,a.d)<.1f||P.Dot(b.d,a.d)<.31f)continue;
                    if(Mathf.Abs(P.Dot(v,Right(a.d)))<1.33f){givingWay=true;break;}
                }
                a.wait=givingWay?a.wait+dt:0;
                if(a.wait>4 && d.sqrMagnitude>400){a.pivot.gameObject.SetActive(false);continue;}
                float step=givingWay?0:a.speed*dt;
                a.time+=step*4.7f;
                float len=P.Distance(graph.nodes[a.from],graph.nodes[a.to]);
                a.progress+=step;
                for(int k=0;a.progress>=len&&k<16;k++)
                {
                    a.progress-=len;
                    int nxt=Next(a.from,a.to);
                    a.from=a.to;a.to=nxt;
                    len=P.Distance(graph.nodes[a.from],graph.nodes[a.to]);
                }
                var dir=(graph.nodes[a.to]-graph.nodes[a.from]).normalized;
                a.d=P.Lerp(a.d,dir,Mathf.Min(1,dt*10)).normalized;
                float f=Mathf.Clamp01(a.progress/Mathf.Max(.001f,len));
                P mid=P.Lerp(graph.nodes[a.from],graph.nodes[a.to],f);
                float w=Mathf.Lerp(graph.widths[a.from],graph.widths[a.to],Ease(f));
                float wanted=a.Foot?Mathf.Min(w-.27f,9):Mathf.Clamp(w-(a.bus?1.58f:1.22f),.14f,2.6f);
                a.offset=Mathf.MoveTowards(a.offset,wanted,dt*(a.Foot?1.65f:5));
                P edge=Right(a.d)*a.offset;
                for(int k=0;!graph.Clear(mid+edge,!a.Foot)&&k<4;k++)edge*=.72f;
                a.p=mid+edge;
                if(a.Foot && driver && d.sqrMagnitude<15)a.p+=Right(a.d)*.3f;
                a.pivot.position=graph.On(a.p);
                a.pivot.rotation=Quaternion.Slerp(a.pivot.rotation,Quaternion.Euler(0,Yaw(a.d),0),dt*12);
                if(a.Foot)a.person.Walk(a.time,givingWay?0:.7f,wave);
            }
        }
    }
}
