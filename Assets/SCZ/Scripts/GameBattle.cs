using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using static SCZ.Board;
using static SCZ.Brush;
using static SCZ.Guide;
using static SCZ.Soundtrack;
using P=UnityEngine.Vector2;
using V=UnityEngine.Vector3;

namespace SCZ
{
    public sealed partial class Game
    {
        readonly List<Person> actors=new(42);
        readonly List<Image> hp=new(42);
        readonly List<RectTransform> tags=new(42);
        readonly Image[] borders=new Image[3], cards=new Image[3], powers=new Image[3], charges=new Image[3];
        readonly Text[] amount=new Text[3], pwr=new Text[3];
        readonly RectTransform[] ping=new RectTransform[2];
        Image energy,zone;
        Text clockLabel,goalLabel,crowd,energyLabel,deployLabel,nudge;
        RectTransform objective,notice,winBanner;
        int prevSecond,prevEnergy,prevCount,prevGoal;
        
        readonly List<Particle> fx=new(130);
        readonly Dictionary<string,Stack<Transform>> pool=new();

        sealed class Particle
        {
            public Transform tr;
            public string key;
            public float t,life,height,size;
            public V start,end;
            public bool ring;
        }

        void ReleaseBattle()
        {
            if(clash!=null) clash.effect=null;
            clash=null;
            actors.Clear();fx.Clear();pool.Clear();hp.Clear();tags.Clear();
        }
        void SetupActors()
        {
            while(actors.Count<clash.units.Count)
            {
                var u=clash.units[actors.Count];
                var a=new Person(kit,street.set,u.role,u.variant+u.id*4,true);
                a.root.localRotation=Quaternion.Euler(0,u.rival?-92:92,0);
                actors.Add(a);
            }
            if(page!=Page.Fight)return;
            while(tags.Count<clash.units.Count)
            {
                var u=clash.units[tags.Count];
                var tr=Rect(Root,"Aguante",0,0,44,14);
                ui.Bar(tr,0,4,42,7,u.rival?Hot:Lime,out var bar);
                hp.Add(bar);tags.Add(tr);
            }
        }

        void Select(int id)
        {
            if(clash.over)return;
            current=id;all=false;
            var g=clash.groups[id];
            if(!g.deployed) Note("Tocá la calle para sacar a "+Crews[g.role].name+".");
            else if(g.remaining==0)Note("Este grupo ya se retiró.");
            else Note("Grupo "+(id+1)+"  ·  Elegí un destino o un rival.",1.4f);
            UpdateCards();
        }
        public void Field(P point,bool hold=false)
        {
            if(clash==null||clash.over||page!=Page.Fight)return;
            var group=clash.groups[current];
            if(!all && !group.deployed)
            {
                clash.Deploy(current,point);
                SetupActors();
                if(point.x>-5)clash.Command(current,point,hold);
                int reserve=System.Array.FindIndex(clash.groups,g=>!g.deployed);
                if(reserve>=0){current=reserve;Note("Otro clic para desplegar a "+Crews[clash.groups[current].role].name,1.62f);}
                else {all=true;Note("¡Todos en calle! Tomá el círculo amarillo.");}
            }
            else {
                if(!all && group.remaining==0){Note("Elegí un grupo que siga en la calle.");return;}
                clash.Command(all?-1:current,point,hold);
                if(hold)Note("Mantener posición  ·  F para reanudar el avance",1.6f);
            }
            UpdateCards();
        }
        public void Together()
        {
            if(clash==null || clash.over || page!=Page.Fight)return;
            bool fresh=!clash.started;
            clash.DeployAll();
            all=true;SetupActors();clash.Auto(-1);UpdateCards();
            Note(fresh?"¡En marcha! Usá Q, W y E para activar habilidades.":"Todos seleccionados  ·  Clic para dirigirlos.",2.1f);
        }
        void AdvanceOrder()
        {
            if(!clash.started){Together();return;}
            clash.Auto(all?-1:current);
            Note("Avance automático hacia el círculo",1.32f);
        }
        public void Skill(int i)
        {
            if(clash.over)return;
            var g=clash.groups[i];var c=Crews[g.role];
            if(!g.deployed){Select(i);return;}
            if(g.remaining==0){Note("El grupo ya se retiró.");return;}
            if(!clash.Power(i))
            {
                Note(g.cooldown>0?"Recargando  ·  "+Mathf.CeilToInt(g.cooldown)+" s":"Falta energía. Recogé una caja verde.",1.4f);
                return;
            }
            audioFx.Play(Cue.Chime);
            Note(c.power.ToUpperInvariant()+"   /   "+c.name,1.6f);UpdateCards();
        }

        void DrawBattle()
        {
            prevSecond=prevEnergy=prevGoal=prevCount=-1;
            tags.Clear();hp.Clear();
            var name=ui.Plate(Root,29,25,359,79,InkBlue);
            ui.Label(name,Here.name.ToUpperInvariant(),18,6,324,41,28,Paper,1);
            crowd=ui.Label(name,"",19,44,322,28,20,Soft);
            var h=ui.Plate(Root,529,25,542,81,InkBlue);
            ui.Icon(h,"target",20,20,41,Gold);
            goalLabel=ui.Label(h,"",75,5,450,42,27,Paper,1);
            ui.Bar(h,77,51,438,14,Gold,out zone,Mid);
            var watch=ui.Plate(Root,1235,26,198,77,InkBlue);
            ui.Icon(watch,"time",14,18,37,Gold);
            clockLabel=ui.Center(watch,"00:00",58,2,130,71,42,Paper);
            ui.Button(Root,"",1455,26,79,72,InkBlue,Paper,Pause,"pause");
            ui.Button(Root,"",1542,35,47,50,Panel,Soft,()=>Help(Page.Fight),"target");
            // El recuadro de entrada se oculta en el primer despliegue.
            notice=ui.Plate(Root,428,142,744,80,InkBlue,242);
            ui.Icon(notice,"play",24,22,34,Lime);
            ui.Label(notice,"TOCÁ LA CALLE O PULSÁ A PARA ENVIAR A TODOS",72,3,662,44,27,Lime,1);
            ui.Label(notice,"El reloj empieza al desplegar. Mantené mayoría en el círculo.",73,43,660,30,21,Soft);
            objective=ui.Block(Root,0,0,161,36,InkBlue,231).rectTransform;
            ui.Center(objective,"ABRÍ EL PASO",3,0,155,34,20,Gold);
            for(int j=0;j<2;j++)
            {
                var bubble=ui.Block(Root,0,0,43,42,InkBlue,215);
                ping[j]=bubble.rectTransform;
                ui.Icon(ping[j],"bolt",7,5,29,Lime);
            }
            var hud=ui.Plate(Root,29,718,1542,154,InkBlue,248);
            ui.Icon(hud,"bolt",24,16,39,Gold);
            energyLabel=ui.Label(hud,"52",72,9,157,47,34,Gold,1);
            ui.Bar(hud,25,62,181,13,Gold,out energy,Mid);
            ui.Button(hud,"AVANZAR  ·  F",23,88,185,46,Tile,Paper,AdvanceOrder,"arrow",19,false);
            for(int k=0;k<3;k++){
                int j=k;
                var g=clash.groups[k];var c=Crews[g.role];
                float x=229+346*k;
                borders[k]=ui.Block(hud,x,12,332,132,Mid);
                cards[k]=ui.Block(borders[k].transform,4,4,324,124,Tile);
                var card=cards[k].transform;
                ui.Face(card,g.role,4,9,105);
                ui.Icon(card,"dot",6,6,33,InkBlue);
                ui.Center(card,(k+1).ToString(),6,4,33,33,20);
                ui.Label(card,c.name.ToUpperInvariant(),111,4,203,36,26,Paper,1);
                amount[k]=ui.Label(card,"",112,39,211,26,18,Soft);
                ui.Bind(cards[k].rectTransform,()=>Select(j));
                powers[k]=ui.Block(card,104,71,213,44,Mid);
                ui.Bind(powers[k].rectTransform,()=>Skill(j));
                pwr[k]=ui.Center(powers[k].transform,"",3,0,207,39,20,Paper);
                charges[k]=ui.Block(powers[k].transform,2,39,210,4,c.color);
            }
            var deploy=ui.Button(hud,"",1278,16,244,70,Lime,InkBlue,Together);
            deployLabel=ui.Center(deploy,"TODOS   [A]",8,2,228,62,29,InkBlue);
            nudge=ui.Center(hud,"Clic para desplegar",1272,94,253,45,19,Soft,0);
            ui.Button(Root,"VISTA   C",1340,640,154,53,InkBlue,Paper,ChangeAngle,"camera",20,false);
            ui.Button(Root,"",1505,640,61,53,InkBlue,Paper,Recenter,"target",22,false);
            winBanner=ui.Plate(Root,491,147,618,86,Lime);
            ui.Center(winBanner,"¡PASÁ, MICRO!",0,0,618,81,48,InkBlue,2);
            winBanner.gameObject.SetActive(false);
            SetupActors();UpdateCards();
        }

        void UpdateCards()
        {
            if(page!=Page.Fight)return;
            bool reserves=false;
            for(int i=0;i<3;i++)
            {
                var g=clash.groups[i];var c=Crews[g.role];
                bool empty=g.deployed && g.remaining==0;
                bool chosen=(all&&g.deployed || !all && i==current) && !empty;
                borders[i].color=Ink(chosen?c.color:Mid);
                cards[i].color=Ink(empty?Panel:chosen?0x26485b:Tile);
                string state=!g.deployed?"En reserva":empty?"Retirados":g.hold?"En defensa":(g.remaining+" / "+c.count+" en calle");
                if(amount[i].text!=state)amount[i].text=state;
                bool ready=clash.CanPower(i);
                powers[i].color=Ink(ready?c.color:Mid);
                pwr[i].color=Ink(ready?InkBlue:Paper);
                string key="QWE"[i].ToString();
                string s=!g.deployed?"SELECCIONAR":empty?"—":g.cooldown>0?"RECARGA   "+Mathf.CeilToInt(g.cooldown)+" s":
                    key+"  "+c.power.ToUpperInvariant()+"  "+c.cost;
                if(pwr[i].text!=s)pwr[i].text=s;
                charges[i].rectTransform.sizeDelta=new P(empty||!g.deployed||ready?0:208*(g.cooldown>0?1-g.cooldown/12.5f:Mathf.Clamp01(clash.energy/c.cost)),4);
                reserves|=!g.deployed;
            }
            deployLabel.text=reserves?"DESPLEGAR   [A]":"TODOS   [A]";
            nudge.text=reserves?"Elegí grupo y tocá la calle":all?"Clic para mover a todos":"Clic para mover al grupo";
        }
        void BattleFrame(float dt)
        {
            stageTime+=dt;
            if(clash.over)endTime+=dt;
            float track=0; int visible=0;
            foreach(var unit in clash.units)
                if(unit.alive && (unit.rival || all || unit.team==current)){
                    track+=unit.p.x;visible++;
                }
            street.BattleCamera(stageTime,dt,page==Page.Prep,clash.won,endTime,player.shake,track/Mathf.Max(1,visible));
            if(page==Page.Result)return;
            if(actors.Count<clash.units.Count)SetupActors();
            float t=clash.Time+endTime;
            for(int j=0;j<2;j++)
            {
                var pack=street.snacks[j];
                pack.gameObject.SetActive(clash.pickups[j]<=0&&!clash.over);
                pack.localRotation=Quaternion.Euler(0,24*Mathf.Sin(stageTime*2),0);
                if(page==Page.Fight){
                    ping[j].gameObject.SetActive(pack.gameObject.activeSelf && !street.close);
                    var q=ui.FromWorld(eye,pack.position+V.up*1.58f);
                    Move(ping[j],q.x-21,q.y-24+Mathf.Sin(stageTime*4)*4);
                }
            }
            for(int i=0;i<actors.Count;i++){
                var u=clash.units[i];var a=actors[i];
                if(!a.root.gameObject.activeSelf)continue;
                if(!clash.started)
                {
                    a.root.localPosition=new V(u.p.x,0,u.p.y);
                    a.Idle(stageTime);
                }
                else a.Animate(u,t,dt,!u.rival&&(all||u.team==current),clash.won);
                if(clash.won && u.alive)
                {
                    var pos=a.root.localPosition;
                    float to=u.rival?17:Mathf.Max(.35f+(u.id%3)*1.23f,pos.z);
                    pos.z=Mathf.Lerp(pos.z,to,Mathf.Clamp01(endTime*1.38f));
                    a.root.localPosition=pos;
                }
                if(page==Page.Fight)
                {
                    bool show=u.alive && !clash.over && !street.close && (u.hp<u.max-.1f || u.stun>0 || u.block>0);
                    tags[i].gameObject.SetActive(show);
                    if(!show)continue;
                    var at=ui.FromWorld(eye,a.root.position+V.up*(u.role==9?2.64f:2.28f));
                    float x=at.x-21,y=at.y-7;
                    for(int k=0;k<i;k++)
                    {
                        var point=tags[k];
                        if(!point.gameObject.activeSelf)continue;
                        if(Mathf.Abs(point.anchoredPosition.x-x)<43 && Mathf.Abs(-point.anchoredPosition.y-y)<9)y-=10;
                    }
                    Move(tags[i],x,y);
                    Fill(hp[i],u.hp/u.max);
                    hp[i].color=Ink(u.hit>.093f?Paper:u.rival?Hot:u.block>0?0x6bdafa:Lime);
                }
            }
            StepFx(dt);
            if(page!=Page.Fight)return;
            notice.gameObject.SetActive(!clash.started);
            street.ribbons.gameObject.SetActive(!street.close && !clash.over && (!clash.groups[0].deployed||!clash.groups[1].deployed||!clash.groups[2].deployed));
            var target=ui.FromWorld(eye,street.marker.position+street.set.forward*4.44f+street.set.right*.46f);
            Move(objective,target.x-80,target.y-41);
            objective.gameObject.SetActive(!clash.over && !street.close && !clash.started);
            if(clash.won)winBanner.gameObject.SetActive(true);
            int second=(int)clash.Time;
            if(second!=prevSecond)
            {
                prevSecond=second;
                clockLabel.text=TimeText(clash.Time);
                clockLabel.color=Ink(player.Medal(slot,clash.Time)==0?Gold:Paper);
            }
            if(prevEnergy!=(int)clash.energy){prevEnergy=(int)clash.energy; energyLabel.text=prevEnergy+" / 100";}
            Fill(energy,clash.energy*.01f);Fill(zone,clash.progress);
            int count=clash.active*100+clash.enemies;
            if(prevCount!=count){
                prevCount=count;crowd.text=clash.active+" aliados    /    "+clash.enemies+" rivales";
            }
            int value=Mathf.FloorToInt(clash.progress*100);
            int combined=value+1000*clash.inside+50000*clash.contested;
            if(combined!=prevGoal){
                prevGoal=combined;
                string action=clash.over?(clash.won?"¡VÍA LIBRE!":"SE RETIRÓ EL EQUIPO"):clash.inside==0?"TOMÁ EL CÍRCULO":
                    clash.inside>clash.contested?"ABRIENDO PASO":"EN DISPUTA";
                goalLabel.text=action+"    "+value+"%     /     "+clash.inside+" vs "+clash.contested;
            }
            if(clash.active==0 && clash.started && !clash.over && toastTime<=0)
                Note("¡Quedan reservas! Desplegalas con A.");
            if((Time.frameCount%5)==0)UpdateCards();
        }

        void OnPulse(Pulse code,Fighter u,P p,float value)
        {
            V spot=new(p.x,.078f,p.y);
            switch(code)
            {
                case Pulse.Order:
                case Pulse.Deploy:
                    Ripple(spot,Lime,1.55f,.67f); if(code==Pulse.Deploy) audioFx.Play(Cue.Send,.56f); break;
                case Pulse.Shot:
                    if(u.role==2 && clash.fiesta>0)
                    {
                        for(int k=0;k<3;k++)
                            Fly(new V(u.p.x,1.4f,u.p.y),spot+V.up*1.9f+new V(k*.18f,0,0),k==0?Gold:k==1?Hot:0x51e2ff,.18f,.34f+.034f*k,2.35f);
                    }
                    Fly(new V(u.p.x,1.52f,u.p.y),spot+V.up*1.22f,u.rival?0x767d85:u.role==2?0xff58ce:Gold,u.rival?.32f:.245f,.4f,1.58f,false,u.rival);
                    audioFx.Play(Cue.Pop,.45f);break;
                case Pulse.Impact:
                    Burst(spot+V.up*1.44f,u.rival?Gold:0xff7964,4,.58f);
                    audioFx.Play(Cue.Hit,.53f);break;
                case Pulse.Refill:
                    Ripple(spot,Lime,2.23f,.6f);Burst(spot+V.up,Lime,9,1.33f);audioFx.Play(Cue.Supply);
                    Note("¡Refrescos!  +23 de energía y aguante para el grupo",1.34f); break;
                case Pulse.Boost:
                    Ripple(spot,Crews[u.role].color,1.45f,.7f);
                    Burst(spot+V.up,Crews[u.role].color,6,1.36f);
                    if(u.role==2)
                        for(int k=0;k<14;k++){
                            float a=2*Mathf.PI*k/14;
                            V origin=spot+V.up*(2.6f+u.id%3);
                            Fly(origin,origin+new V(Mathf.Cos(a),Mathf.Sin(a)-.38f,Mathf.Sin(a*3)*.42f)*1.58f,
                                k%3==0?Gold:k%2==0?0xfa2e89:0x64edff,.125f,.69f,.47f);
                        }
                    break;
                case Pulse.Daze:
                    Ripple(spot,Hot,2.32f,.33f);street.shake=.14f;audioFx.Play(Cue.Rumble,.62f);break;
                case Pulse.Wave:
                    audioFx.Play(Cue.Whistle);Note("¡Llegan más camisetas rojas!",1.82f);break;
                case Pulse.Retreat:
                    Burst(spot+V.up,Paper,7,1.1f);break;
                case Pulse.Victory:
                    audioFx.Play(Cue.Win);audioFx.Play(Cue.Horn,.62f);
                    for(int k=0;k<6;k++)Burst(spot+V.up*2.6f+new V(k*2-5,0,0),k%2==0?Gold:Lime,18,3.9f);
                    street.shake=.2f;break;
                case Pulse.Loss:audioFx.Play(Cue.Lose);break;
            }
        }

        void Burst(V p,int color,int count,float scale)
        {
            for(int j=0;j<count;j++){
                float a=Time.frameCount+j*2.4f;
                Fly(p,p+new V(Mathf.Cos(a),-.47f,Mathf.Sin(a))*scale,j%3==0?Paper:color,.099f+scale*.037f,.198f+.255f*scale,scale*.75f);
            }
        }
        void Ripple(V p,int c,float size,float time)=>Fly(p,p,c,size,time,0,true);
        void Fly(V from,V to,int color,float scale,float life,float h,bool ring=false,bool stone=false)
        {
            string key=(ring?"Pulso ":stone?"Piedra ":"Papel ")+color;
            if(!pool.TryGetValue(key,out var stack))pool.Add(key,stack=new Stack<Transform>());
            Transform tr;
            if(stack.Count>0)tr=stack.Pop();
            else tr=kit.Piece(street.set,key,b=>{
                if(ring)b.Arc(V.zero,1,.077f,color,0,360,24);
                else if(stone)b.Ball(V.zero,new V(.62f,.52f,.68f),color,6,4);
                else b.Box(V.zero,new V(1,.63f,1.12f),color);
            },default,true);
            tr.gameObject.SetActive(true);tr.localPosition=from;tr.localScale=V.one*.07f;
            fx.Add(new Particle{tr=tr,key=key,start=from,end=to,life=life,size=scale,height=h,ring=ring});
        }
        void StepFx(float dt)
        {
            for(int j=fx.Count-1;j>=0;j--)
            {
                var f=fx[j];f.t+=dt/f.life;
                if(f.t>=1){
                    f.tr.gameObject.SetActive(false);pool[f.key].Push(f.tr);
                    fx[j]=fx[^1];fx.RemoveAt(fx.Count-1);continue;
                }
                f.tr.localPosition=V.Lerp(f.start,f.end,f.t)+V.up*(4*f.t*(1-f.t)*f.height);
                f.tr.localScale=V.one*(f.size*(f.ring?f.t:Mathf.Min(1,(1-f.t)*4)));
                if(!f.ring)f.tr.localRotation=Quaternion.Euler(360*f.t,146*f.t,595*f.t);
            }
        }
    }
}
