using System;
using UnityEngine;
using UnityEngine.UI;
using static SCZ.Board;
using static SCZ.Brush;
using static SCZ.Guide;
using static SCZ.Soundtrack;

namespace SCZ
{
    public sealed partial class Game
    {
        void DrawStore()
        {
            Blocker(237);
            SmallBack(()=>ReturnTo(afterStore),"MIS TROPAS   /   TIENDA");
            Funds(Root,1223,37);
            ui.Label(Root,"ELEGÍ UN GRUPO",48,126,622,48,26,Soft,1);
            for(int i=0;i<7;i++)
            {
                int id=i;var c=Crews[i];bool locked=player.levels[i]==0;
                float x=44+i%4*235, y=188+i/4*239;
                bool selected=chosen==id;
                var baseTile=ui.Block(Root,x,y,221,222,selected?c.color:Mid);
                var box=ui.Block(baseTile.transform,4,4,213,214,locked?InkBlue:Panel);
                var tr=box.transform;
                ui.Icon(tr,"dot",33,7,147,c.color,147,locked?(byte)24:(byte)67);
                ui.Face(tr,id,24,2,164);
                ui.Block(tr,0,147,213,67,locked?Tile:InkBlue);
                ui.Center(tr,c.name.ToUpperInvariant(),4,149,205,37,27);
                ui.Center(tr,locked?c.price+" CRÉDITOS":"NIVEL "+player.levels[id],4,183,205,26,20,locked?Gold:c.color);
                if(locked)ui.Icon(tr,"lock",11,12,33,Gold);
                int active=Array.IndexOf(player.squad,i);
                if(active>=0)
                {
                    ui.Icon(tr,"dot",159,8,44,Lime);
                    ui.Center(tr,(active+1).ToString(),159,7,44,42,25,InkBlue);
                }
                ui.Bind(baseTile.rectTransform,()=>Store(Page.Store,id),box);
            }
            ui.Icon(Root,"strips",774,497,149,Mid,24);
            ui.Label(Root,"7 GRUPOS\n3 EN CALLE",775,526,204,95,38,Soft,1);
            var lineup=ui.Plate(Root,44,687,921,165);
            ui.Label(lineup,"FORMACIÓN",21,18,309,48,32,Lime,1);
            ui.Label(lineup,player.started?"Elegí a quién reemplazar\ncon el grupo seleccionado.":"Iniciá una campaña para\nmodificar tu formación.",22,68,306,76,22,Soft);
            for(int i=0;i<3;i++)
            {
                int j=i,id=player.squad[i];
                var box=ui.Block(lineup,325+194*i,17,181,128,Tile);
                ui.Face(box.transform,id,42,-2,96);
                ui.Center(box.transform,Crews[id].name.ToUpperInvariant(),4,92,173,29,21);
                ui.Center(box.transform,(i+1).ToString(),4,2,30,35,23,Soft);
                if(player.started)ui.Bind(box.rectTransform,()=>Equip(j),box);
            }
            Crew pick=Crews[chosen];
            int lv=player.levels[chosen];
            var side=ui.Plate(Root,999,145,553,706,Panel);
            ui.Icon(side,"strips",31,31,118,pick.color,17);
            ui.Label(side,pick.name.ToUpperInvariant(),27,63,495,77,57,Paper,1);
            ui.Label(side,pick.role+"    /    "+pick.count+" personas",31,143,493,46,25,Soft);
            ui.Block(side,29,208,492,2,Mid);
            ui.Label(side,pick.power.ToUpperInvariant(),33,220,336,48,32,pick.color,1);
            ui.Icon(side,"bolt",423,226,31,Gold);
            ui.Center(side,pick.cost.ToString(),449,218,65,48,32,Gold);
            ui.Label(side,pick.description,32,274,480,106,25,Paper);
            void Attr(string key,int at,float value,float max,int col)
            {
                ui.Label(side,key,34,at,160,40,22,Soft,1);
                ui.Bar(side,206,at+13,227,13,col,out var bar);
                Fill(bar,value/max);
                ui.Center(side,Mathf.RoundToInt(value).ToString(),442,at,68,37,25,Paper);
            }
            Attr("AGUANTE",397,pick.stamina*1.39f*(1+Math.Max(0,lv-1)*.157f),368,pick.color);
            Attr("IMPACTO",444,pick.strength*(1+Math.Max(0,lv-1)*.12f),25,Gold);
            Attr("VELOCIDAD",491,pick.speed*10,35,0x56c6ff);
            bool can=player.started && lv<Profile.MaxLevel && player.credits>=player.Price(chosen);
            ui.Center(side,!player.started?"Al comenzar tendrás 140 créditos":lv==0?"Reclutá para añadir a tu equipo":lv==Profile.MaxLevel?"Máximo alcanzado":"Nivel "+lv+"   →   "+(lv+1)+"    /    Más aguante e impacto",14,548,525,44,22,Soft,0);
            string button=!player.started?"INICIAR CAMPAÑA":lv==Profile.MaxLevel?"NIVEL MÁXIMO":(lv==0?"RECLUTAR   ":"MEJORAR   ")+player.Price(chosen);
            ui.Button(side,button,32,602,488,71,can||!player.started?Lime:Mid,can||!player.started?InkBlue:Soft,
                !player.started?NewGame:can?Buy:()=>Note(lv==Profile.MaxLevel?"Nivel máximo":"Faltan "+(player.Price(chosen)-player.credits)+" créditos"),
                player.started?"coin":"play",34);
        }
        void DrawOptions()
        {
            Blocker();
            var p=ui.Plate(Root,452,147,696,602);
            ui.Label(p,"CONFIGURACIÓN",37,22,586,84,51,Paper,1);
            void Toggle(int i,string label,bool on,Action act)
            {
                ui.Label(p,label,38,130+i*103,399,61,29);
                ui.Button(p,on?"SÍ":"NO",459,131+i*103,191,60,on?Lime:Mid,on?InkBlue:Paper,()=>{
                    act();audioFx.Sync();Save();Options(back);
                },on?"check":"close",27);
            }
            Toggle(0,"Sonido y radio",player.sound,()=>player.sound=!player.sound);
            Toggle(1,"Música",player.music,()=>player.music=!player.music);
            Toggle(2,"Sacudida de cámara",player.shake,()=>player.shake=!player.shake);
            ui.Button(p,"VOLVER",41,484,608,71,Tile,Paper,()=>ReturnTo(back),"back",30);
        }
        void DrawPause()
        {
            Blocker();
            var p=ui.Plate(Root,526,90,548,727);
            ui.Center(p,"PAUSA",27,22,494,86,62);
            ui.Center(p,Here.name+"   /   "+TimeText(clash.Time),18,111,512,46,25,Soft,0);
            ui.Button(p,"SEGUIR",40,190,468,66,Lime,InkBlue,Ready,"play",32);
            ui.Button(p,"CÓMO JUGAR",40,274,468,61,Tile,Paper,()=>Help(Page.Pause),"target");
            ui.Button(p,"CONFIGURACIÓN",40,354,468,61,Tile,Paper,()=>Options(Page.Pause),"gear");
            ui.Button(p,"REINTENTAR",40,434,468,61,Tile,Paper,()=>Prepare(slot),"restart");
            ui.Button(p,"VOLVER AL MAPA",40,514,468,61,Tile,Paper,()=>ShowMap(),"pin");
            ui.Center(p,"Podés retirarte sin gastar créditos. Esta pelea se reiniciará al volver.",41,596,468,97,22,Soft,0);
        }
        void DrawHelp()
        {
            Blocker();
            var p=ui.Plate(Root,281,64,1038,770);
            ui.Label(p,"CÓMO ABRIR PASO",43,20,925,85,56,Paper,1);
            void Row(int i,string icon,string label,string text,int c)
            {
                int y=123+103*i;
                ui.Icon(p,icon,46,y+6,49,c);
                ui.Label(p,label,120,y-3,331,54,29,c,1);
                ui.Label(p,text,432,y-14,561,91,23,Paper);
            }
            Row(0,"people","1  2  3   /   DESPLEGAR","Elegí una tropa y tocá la calle. Sale por la izquierda. Con A enviás a todos. El reloj arranca al salir.",Lime);
            Row(1,"target","CLIC   /   MOVER","Tocá una posición o un rival. Clic derecho para mantener posición y resistir. F vuelve al avance automático.",0x5ac7ff);
            Row(2,"bolt","Q  W  E   /   HABILIDADES","Activá poderes con energía compartida. Buscá las cajas verdes para recargar y recuperar aguante.",Gold);
            Row(3,"pin","CÍRCULO AMARILLO","Mantené más gente que el rival dentro del círculo. Si se agotan tus tres grupos perdés el intento.",Gold);
            Row(4,"time","CÁMARA Y TIEMPO","C cambia la vista. R centra. Arrastrá y usá la rueda para acercarte. Espacio pausa. No hay límite de tiempo.",Soft);
            ui.Button(p,"ENTENDIDO",297,660,448,68,Lime,InkBlue,()=>ReturnTo(back),"check",32);
        }

        void DrawStats()
        {
            Blocker(228);SmallBack(()=>ReturnTo(back),"ESTADÍSTICAS");
            Funds(Root,1223,38);
            int gold=0,distinct=0;
            for(int i=0;i<player.records.Length;i++)if(player.records[i]>0){
                distinct++;
                if(player.records[i]<=GoldTime(i/9+Sites[i%9].stars))gold++;
            }
            void Stat(int i,string key,int value,int color)
            {
                var card=ui.Plate(Root,44+383*i,137,363,145);
                ui.Label(card,key,25,16,314,39,25,Soft,1);
                ui.Label(card,value.ToString(),24,50,315,83,57,color,2);
            }
            Stat(0,"VICTORIAS",player.wins,Lime);Stat(1,"DERROTAS",player.defeats,Hot);
            Stat(2,"MISIONES CON RÉCORD",distinct,Paper);Stat(3,"OROS PERSONALES",gold,Gold);
            var p=ui.Plate(Root,44,318,1512,533);
            ui.Label(p,"MEJORES TIEMPOS",28,15,389,55,30,Paper,1);
            for(int j=0;j<5;j++)ui.Center(p,"RONDA 0"+(j+1),444+j*204,14,188,51,23,Soft);
            for(int i=0;i<9;i++)
            {
                int yy=76+i*49;
                if(i%2==0)ui.Block(p,19,yy,1472,47,Tile,185);
                ui.Label(p,Sites[i].name,34,yy,390,44,24,Paper);
                for(int j=0;j<5;j++){
                    float t=player.records[i+9*j];
                    ui.Center(p,Record(t),444+j*204,yy,188,44,24,t<=0?Mid:t<=GoldTime(j+Sites[i].stars)?Gold:Paper);
                }
            }
        }
        void DrawResult()
        {
            Blocker(121);
            var p=ui.Plate(Root,430,64,740,772,InkBlue,249);
            var r=result;int c=r.won?Lime:Hot;
            int medal=r.medal==0?Gold:r.medal==1?0xb8d2e8:0xf29a53;
            ui.Icon(p,r.won?"medal":"restart",297,23,146,r.won?medal:Hot);
            ui.Center(p,r.won?"¡VÍA LIBRE!":"FALTÓ POQUITO",18,174,704,88,67,c,2);
            ui.Center(p,Here.name.ToUpperInvariant()+"   /   "+(r.won?(r.medal==0?"ORO":r.medal==1?"PLATA":"BRONCE"):"INTENTO FALLIDO"),23,265,694,46,31,Paper);
            string msg=r.won?(r.record?"¡Nuevo récord personal!":"Mejor tiempo   "+Record(r.previous)):"No perdiste créditos. Probá otro orden de despliegue.";
            ui.Center(p,msg,21,317,698,42,23,r.won?Gold:Soft,0);
            string[] keys={"TIEMPO","PUNTOS","CRÉDITOS"};
            string[] vals={Record(r.time),"+"+r.points,"+"+(r.credits+r.bonus)};
            for(int i=0;i<3;i++){
                var box=ui.Block(p,34+228*i,377,216,100,Tile);
                ui.Center(box.transform,keys[i],2,9,212,28,21,Soft);
                ui.Center(box.transform,vals[i],2,35,212,54,39,i==2?Gold:Paper);
            }
            bool next=player.Count==player.Total;
            ui.Center(p,$"{player.Count} / {player.Total} PUNTOS RECUPERADOS"+(r.bonus>0?"   ·   BONO INCLUIDO +"+r.bonus:r.repeat?"   ·   REPETICIÓN":""),12,493,716,48,24,Lime);
            ui.Button(p,!r.won?"REINTENTAR":next?player.complete?"COMPLETAR CAMPAÑA":"SIGUIENTE RONDA":"VOLVER AL MAPA",34,558,672,76,Lime,InkBlue,
                !r.won?()=>Prepare(slot):next?NextChapter:()=>ShowMap(),"arrow",34);
            ui.Button(p,!r.won||next?"MAPA":"REPETIR",34,659,322,65,Tile,Paper,!r.won||next?()=>ShowMap():()=>Prepare(slot),!r.won||next?"pin":"restart",27);
            ui.Button(p,"MIS TROPAS",375,659,331,65,Tile,Paper,()=>Store(Page.Result),"people",27);
        }
        void DrawFinale()
        {
            Blocker(179);
            var p=ui.Plate(Root,380,111,840,680,InkBlue);
            ui.Icon(p,"medal",339,42,162,Gold);
            ui.Center(p,"¡SANTA CRUZ CIRCULA!",15,220,810,86,63,Lime,2);
            ui.Center(p,"5 acontecimientos    /    25 puntos recuperados",31,318,778,58,31,Paper,0);
            ui.Center(p,player.score.ToString("N0")+" PUNTOS",14,391,812,75,52,Gold);
            ui.Button(p,"VOLVER AL MAPA",47,513,360,73,Lime,InkBlue,()=>ShowMap(),"pin",30);
            ui.Button(p,"MENÚ",431,513,360,73,Tile,Paper,Home,"back",30);
            ui.Center(p,"Repetí las misiones finales o iniciá otra campaña para mejorar tus tiempos.",24,608,792,46,22,Soft,0);
        }
    }
}
