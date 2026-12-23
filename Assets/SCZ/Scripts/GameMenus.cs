using System;
using UnityEngine;
using UnityEngine.UI;
using V=UnityEngine.Vector2;
using static SCZ.Board;
using static SCZ.Brush;
using static SCZ.Guide;
using static SCZ.Soundtrack;

namespace SCZ
{
    public sealed partial class Game
    {
        RectTransform Root=>ui.root;
        RectTransform Blocker(byte alpha=203)=>ui.Block(Root,-1800,-1000,5300,2950,InkBlue,alpha,false).rectTransform;
        void SmallBack(Action callback,string title)
        {
            ui.Button(Root,"",43,36,61,58,Tile,Paper,callback,"back");
            ui.Label(Root,title,126,28,680,68,51,Paper,1);
        }
        void Funds(Transform p,float x,float y)
        {
            var info=ui.Plate(p,x,y,335,57,InkBlue,239);
            ui.Icon(info,"coin",13,10,36,Gold);
            ui.Label(info,player.credits.ToString("N0"),58,0,98,55,31,Gold,1);
            ui.Block(info,152,12,2,34,Mid);
            ui.Icon(info,"star",170,10,34,Paper);
            ui.Label(info,player.score.ToString("N0"),213,0,113,55,31,Paper,1);
        }
        void DrawHome()
        {
            ui.Icon(Root,"shade",-1050,-500,1990,InkBlue,1900);
            ui.Icon(Root,"curtain",-15,-23,752,InkBlue,951);
            ui.Icon(Root,"flag",63,46,44,Paper,39);
            ui.Label(Root,"SANTA CRUZ DE LA SIERRA    /    BOLIVIA",121,45,505,40,22,Paper,1);
            ui.Button(Root,"",1407,40,63,60,InkBlue,Paper,()=>{player.sound=!player.sound;audioFx.Sync();Save();PageStart(Page.Home);DrawHome();TopToast();},
                player.sound?"sound":"mute");
            ui.Button(Root,"",1490,40,63,60,InkBlue,Paper,()=>Options(Page.Home),"gear");
            var logo=Rect(Root,"Santa Cruz sin bloqueo",50,157,662,325);
            logo.localRotation=Quaternion.Euler(0,0,4);
            ui.Icon(logo,"strips",16,2,146,Lime,14);
            void Line(string s,int x,int y,int size,int w,int color)
            {
                ui.Label(logo,s,x+4,y+8,w,123,size,0x040f1b,2);
                ui.Label(logo,s,x,y,w,123,size,color,2);
            }
            Line("SANTA CRUZ",8,5,92,552,Paper);
            Line("SIN BLOQUEO",0,98,90,628,Gold);
            var carajo=Rect(logo,"¡Carajo!",219,207,306,78);
            carajo.localRotation=Quaternion.Euler(0,0,-8);
            ui.Icon(carajo,"ticket",2,6,306,0x6f1d32,76);
            ui.Icon(carajo,"ticket",0,0,306,0xf33b4a,76);
            ui.Center(carajo,"¡CARAJO!",8,-6,290,79,56,Paper,2);
            bool resume=player.started;
            if(resume)
                ui.Label(Root,player.complete?"CAMPAÑA COMPLETA  /  VOLVÉ A JUGAR":"RONDA"+" 0"+(player.chapter+1)+"    /    "+News[player.chapter].ToUpperInvariant(),72,447,505,36,24,Lime,1);
            else ui.Label(Root,"Armá tu equipo. Abrí paso a los micros.",70,451,545,48,26,Paper);
            var play=ui.Button(Root,resume?"CONTINUAR CAMPAÑA":"INICIAR CAMPAÑA",66,504,449,71,Lime,InkBlue,
                ContinueGame,"play",33);
            ui.Icon(play,"strips",370,14,65,InkBlue,41,35);
            var route=ui.Button(Root,"",66,593,449,72,Gold,InkBlue,Discover);
            ui.Icon(route,"bus",24,18,36,InkBlue);
            ui.Center(route,"RUTA VECINAL",70,1,249,70,34,InkBlue);
            ui.Block(route,326,19,106,34,InkBlue);
            ui.Center(route,"AVENTURA",327,19,104,34,20,Gold);
            ui.Button(Root,"MIS TROPAS",66,686,216,52,Tile,Paper,()=>Store(Page.Home),"people",24);
            ui.Button(Root,"ESTADÍSTICAS",299,686,216,52,Tile,Paper,()=>Stats(Page.Home),"chart",24);
            if(resume)ui.Button(Root,"NUEVA PARTIDA",66,754,216,46,Panel,Soft,NewGame,"restart",22,false);
            ui.Button(Root,"CÓMO JUGAR",resume?299:66,754,216,46,Panel,Soft,()=>Help(Page.Home),"target",22,false);
            ui.Button(Root,"SALIR",67,823,124,46,InkBlue,Soft,Quit,"close",20,false);
            ui.Label(Root,"ESTRATEGIA   /   CIUDAD ABIERTA",211,825,358,42,18,Soft,1);
        }
        void DrawConfirm()
        {
            Blocker();
            var p=ui.Plate(Root,463,274,674,352);
            ui.Center(p,"¿EMPEZAR DE NUEVO?",28,28,618,73,52);
            ui.Center(p,"Se reemplazará tu campaña, incluyendo créditos y tropas. Se conservarán tus mejores tiempos.",56,103,562,108,26,Soft,0);
            ui.Button(p,"VOLVER",41,239,272,69,Tile,Paper,Home,"back",30);
            ui.Button(p,"REINICIAR",335,239,297,69,Hot,InkBlue,Restart,"restart",30);
        }
        void DrawRadio()
        {
            ui.Block(Root,-1000,-1000,3600,1050,InkBlue,255,false);
            ui.Block(Root,-1000,850,3600,1050,InkBlue,255,false);
            ui.Icon(Root,"shade",-180,50,1320,InkBlue,800);
            ui.Icon(Root,"strips",68,139,151,Gold,21);
            ui.Label(Root,"ACONTECIMIENTO   /   0"+(player.chapter+1),67,171,676,48,32,Lime,1);
            ui.Label(Root,News[player.chapter].ToUpperInvariant(),65,217,1325,137,104,InkBlue,2);
            ui.Label(Root,News[player.chapter].ToUpperInvariant(),61,211,1325,137,104,Paper,2);
            var p=ui.Plate(Root,63,636,1078,167,InkBlue,235);
            ui.Icon(p,"radio",26,19,36,Lime);
            ui.Label(p,"RADIO ANILLO     /     EN VIVO",73,16,707,38,25,Lime,1);
            ui.Label(p,Broadcast[player.chapter],29,58,1012,92,26,Paper,0);
            ui.Button(Root,"SALTAR",1318,731,220,63,Panel,Paper,()=>ShowMap(),"arrow",27);
        }

        RectTransform[] pin;
        float mapPulse;
        void DrawMap()
        {
            int ch=player.chapter;
            ui.Icon(Root,"shade",-235,-180,805,InkBlue,1260);
            ui.Button(Root,"",41,37,59,56,Tile,Paper,Home,"back");
            ui.Label(Root,"CAMPAÑA   /   SANTA CRUZ",124,33,490,61,29,Paper,1);
            Funds(Root,1222,37);
            var p=ui.Plate(Root,40,119,389,397);
            ui.Icon(p,"strips",26,18,98,Gold,11);
            ui.Label(p,$"RONDA   0{ch+1}  /  05",25,36,332,32,24,Lime,1);
            ui.Label(p,News[ch].ToUpperInvariant(),22,67,348,86,44,Paper,1);
            ui.Label(p,Rules[ch],26,155,334,38,24,Soft);
            ui.Block(p,27,199,335,2,Mid);
            ui.Label(p,"PUNTOS RECUPERADOS",27,208,254,37,22,Soft,1);
            ui.Center(p,player.Count+" / "+player.Total,271,206,91,43,30);
            for(int j=0;j<player.Total;j++){
                float wid=338f/player.Total;
                ui.Block(p,27+wid*j,253,wid-5,13,j<player.Count?Lime:Mid);
            }
            ui.Icon(p,"coin",27,281,30,Gold);
            ui.Label(p,player.Count==player.Total?"¡Ronda superada!  +"+Bonus(ch):"+"+Bonus(ch)+" al completar la ronda",67,275,308,39,22,Gold);
            ui.Button(p,"TROPAS Y TIENDA",25,323,338,53,Tile,Paper,()=>Store(Page.Map),"people");
            ui.Button(Root,"",1490,643,57,56,Tile,Paper,()=>ZoomMap(-.18f),"plus");
            ui.Button(Root,"",1490,716,57,56,Tile,Paper,()=>ZoomMap(.18f),"minus");
            ui.Button(Root,"",1490,789,57,56,Tile,Paper,()=>{mapScale=1;mapPan=V.zero;},"target");
            ui.Center(Root,"Elegí un punto  /  Arrastrá para explorar",554,842,785,40,21,Paper);
            ui.Icon(Root,"play",1502,141,29,Soft).rectTransform.localRotation=Quaternion.Euler(0,0,90);
            ui.Center(Root,"N",1495,152,43,42,25,Soft);
            pin=new RectTransform[player.Total];
            for(int j=0;j<player.Total;j++)
            {
                int id=j;
                bool cleared=player.Done(j);
                var site=Sites[player.order[j]];
                int c=cleared?Lime:j==slot?Gold:Hot;
                var t=pin[j]=Rect(Root,site.name,0,0,208,99);
                ui.Icon(t,"pin",69,20,70,InkBlue);
                ui.Icon(t,"pin",73,21,62,c);
                ui.Icon(t,"dot",83,22,42,c);
                if(cleared)ui.Icon(t,"check",90,30,28,InkBlue);
                else ui.Center(t,(j+1).ToString(),80,19,48,43,30,InkBlue);
                if(slot==j)ui.Icon(t,"circle",78,65,52,Gold,23,224);
                var label=ui.Block(t,14,-14,180,38,slot==j?c:InkBlue,251);
                ui.Center(label.transform,site.name.ToUpperInvariant(),5,1,170,35,20,slot==j?InkBlue:Paper);
                ui.Bind(t,()=>{slot=id;ShowMap(true);},label);
                ui.Bind(label.rectTransform,()=>{slot=id;ShowMap(true);},label);
            }
            var details=ui.Plate(Root,40,537,389,310);
            bool done=player.Done(slot), full=player.Count==player.Total;
            ui.Icon(details,done?"check":"pin",21,19,28,done?Lime:Hot);
            ui.Label(details,done?"VÍA LIBRE":"BLOQUEO   /   0"+(slot+1),59,14,290,39,24,done?Lime:Hot,1);
            ui.Label(details,Here.name.ToUpperInvariant(),23,52,338,62,40,Paper,1);
            ui.Label(details,Here.area,25,109,340,31,19,Soft,1);
            ui.Icon(details,"time",24,153,29,Gold);
            ui.Label(details,"Oro  "+TimeText(player.Target(slot)),64,146,166,42,24,Gold);
            for(int j=0;j<3;j++)ui.Icon(details,"star",257+34*j,152,29,j<Here.stars?Gold:Mid);
            if(full)
            {
                ui.Button(details,player.complete?"VER FINAL":"SIGUIENTE RONDA",22,195,342,56,Lime,InkBlue,NextChapter,"arrow",29);
                ui.Button(details,"REPETIR ESTE PUNTO",43,259,300,42,Panel,Soft,()=>Prepare(slot),null,21,false);
            }
            else
            {
                ui.Label(details,done?"Récord  "+Record(player.records[player.RecordIndex(slot)]):"Hasta "+(160+ch*15)+" créditos",26,187,319,35,22,Soft);
                ui.Button(details,done?"REPETIR":"PREPARAR",23,227,340,60,Lime,InkBlue,()=>Prepare(slot),"play",29);
            }

        }
        void ZoomMap(float delta){mapScale=Mathf.Clamp(mapScale+delta,.39f,1.10f);ClampMap();}
        void ClampMap(){mapPan=new V(Mathf.Clamp(mapPan.x,-1550,1550),Mathf.Clamp(mapPan.y,-1650,1650));}
        void MapFrame()
        {
            street.Map(player,clock,mapScale,mapPan);
            mapPulse=3*Mathf.Sin(clock*3);
            for(int i=0;i<pin.Length;i++){
                V at=ui.FromWorld(eye,Sites[player.order[i]].center);
                // Ancla siempre al cruce proyectado. Los rótulos ocupan su propia franja.
                bool shown=at.x>486 && at.x<1535 && at.y>73 && at.y<891;
                pin[i].gameObject.SetActive(shown);
                if(!shown)continue;
                Move(pin[i],at.x-104,at.y-84+(i==slot?mapPulse:0));
                float label=Mathf.Clamp(at.x,533,1467)-at.x;
                if(at.y<197 && at.x>1020)label=Mathf.Min(1124-at.x,label);
                if(player.order[i]==1)label+=34;
                if(player.order[i]==8)label-=17;
                if(player.order[i]==2)label-=30;
                var child=(RectTransform)pin[i].GetChild(pin[i].childCount-1);
                Move(child,14+label,Mathf.Max(-14,98-at.y));
            }
        }
        void DrawPrep()
        {
            ui.Icon(Root,"shade",-110,-240,1045,InkBlue,1450);
            SmallBack(()=>ShowMap(true),"ANTES DE SALIR");
            Funds(Root,1220,37);
            var p=ui.Plate(Root,42,148,468,467);
            ui.Label(p,Here.area,26,23,417,34,24,Lime,1);
            ui.Label(p,Here.name.ToUpperInvariant(),23,60,421,114,54,Paper,1);
            ui.Label(p,"Llevá más gente que el rival al círculo amarillo y mantené la mayoría hasta abrir el paso.",27,168,414,111,25,Soft);
            ui.Icon(p,"people",28,305,29,Hot);
            ui.Label(p,clash.enemies+" rivales"+(clash.waiting>0?"  +  refuerzos":""),71,296,372,45,25,Paper);
            ui.Icon(p,"time",28,356,29,Gold);
            ui.Label(p,"Oro hasta "+TimeText(player.Target(slot)),71,346,362,48,25,Gold);
            ui.Label(p,"Récord personal    "+Record(player.records[player.RecordIndex(slot)]),28,404,412,40,23,Soft);
            var bottom=ui.Plate(Root,43,681,1514,174,InkBlue);
            for(int i=0;i<3;i++){
                int j=player.squad[i];var c=Crews[j];
                var a=ui.Block(bottom,19+308*i,23,296,127,Tile);
                ui.Face(a.transform,j,1,2,116);
                ui.Label(a.transform,c.name.ToUpperInvariant(),112,13,176,40,29,Paper,1);
                ui.Label(a.transform,c.count+" personas",112,57,172,28,20,Soft);
                ui.Label(a.transform,"NIVEL "+player.levels[j],112,83,173,34,22,c.color,1);
                ui.Bind(a.rectTransform,()=>Store(Page.Prep,j),a);
            }
            ui.Button(bottom,"CAMBIAR",951,43,188,80,Tile,Paper,()=>Store(Page.Prep),"people",27);
            ui.Button(bottom,"¡A JUGAR!",1157,43,328,80,Lime,InkBlue,Ready,"play",38);
        }
    }
}
