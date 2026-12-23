using System;
using UnityEngine;
using UnityEngine.UI;
using static SCZ.Board;
using static SCZ.Brush;
using static SCZ.Soundtrack;
using static SCZ.Guide;

namespace SCZ
{
    public sealed partial class Game
    {
        Story completed;
        int earned,earnedStars;
        bool perfectRun;
        public void ChooseRoute(int branch)
        {
            if(page!=Page.Talk || book.Finished || book.stage!=0)return;
            book.branch=branch==0?0:1;
            if(book.branch==1)book.choices|=1<<book.story;
            else book.choices&=~(1<<book.story);
            book.stage=1;book.bonus=0;
            ride.RefreshObjective();
            if(!ride.Driver)ride.Switch();
            ParkRide();Walk();
            audioFx.Play(Cue.Horn,.55f);
            Note("¡En marcha!   G activa el GPS. También podés manejar.",4);
        }
        void DrawTalk()
        {
            var s=book.Current;
            ui.Icon(Root,"shade",-300,0,995,InkBlue,950);
            var p=ui.Plate(Root,74,437,1452,404,InkBlue,247);
            ui.Face(p,s.actor,17,19,225);
            ui.Icon(p,"strips",256,32,84,Gold,12);
            ui.Label(p,"HISTORIA  "+(book.story+1)+" / 6     ·     "+s.title.ToUpperInvariant(),361,15,846,43,23,Gold,1);
            ui.Label(p,s.who.ToUpperInvariant(),254,55,711,62,51,Lime,1);
            ui.Label(p,s.opening,256,117,1136,123,29,Paper);
            ui.Button(p,"",1359,21,62,53,Tile,Paper,Walk,"close");
            ui.Center(p,"ELEGÍ EL RECORRIDO",19,272,217,75,24,Soft);
            for(int i=0;i<2;i++)
            {
                int key=i;
                var b=ui.Button(p,"",257+576*i,266,555,102,i==0?Gold:Tile,i==0?InkBlue:Paper,()=>ChooseRoute(key));
                int tint=i==0?InkBlue:Paper;
                ui.Icon(b,"dot",13,22,58,tint);
                ui.Center(b,(i+1).ToString(),13,20,58,58,35,i==0?Gold:Tile);
                ui.Label(b,i==0?s.optionA:s.optionB,86,6,454,53,30,tint,1);
                ui.Label(b,Sites[i==0?s.left:s.right].name,87,53,441,36,22,i==0?InkBlue:Soft);
            }
        }
        void Reward(int credit,int stars)
        {
            earned=credit;earnedStars=stars;
            player.credits+=credit;book.stars+=stars;
            ParkRide();
        }
        void ResolveStory()
        {
            if(book.Finished||book.stage!=2||ride.mode!=Destination.Story||ride.site!=book.Site)return;
            completed=book.Current;finalSite=book.Site;
            perfectRun=book.bonus>0;
            book.story++;book.stage=0;
            book.bonus=0;
            if(book.Finished)book.night=true;
            ride.traffic.Apply();street.Hour(book.night);
            ride.RefreshObjective();
            Reward(65+(perfectRun?25:0),60+(perfectRun?15:0));
            PageStart(Page.Farewell);audioFx.Play(Cue.Win);
            DrawFarewell(false);
        }
        public void NextStory()
        {
            if(page!=Page.Farewell)return;
            Walk();
            if(book.Finished)Note("Paseo libre    /    B para ver tu álbum",3);
        }
        public void Taxi()
        {
            if(page!=Page.Walk)return;
            if(book.delivery>=0)
            {
                if(ride.mode!=Destination.Service){ride.RefreshObjective();Walk();}
                if(ride.Close)Interact();else Navigate();
                return;
            }
            if(book.stage!=0){Note("Terminá primero el encargo que llevás a bordo.");return;}
            if(ride.near<0){Note("Buscá pasajeros en una de las nueve paradas.");return;}
            int site=(ride.near+1+(book.service*7+ride.near*3)%8)%9;
            if(!ride.Driver)ride.Switch();
            book.delivery=site;ride.RefreshObjective();ParkRide();Walk();
            audioFx.Play(Cue.Horn,.56f);
            Note("¡Un pasaje a "+Sites[site].name+"!    G para ir.",4);
        }
        void Delivered()
        {
            if(book.delivery<0||!ride.Close||ride.site!=book.delivery)return;
            finalSite=book.delivery;book.delivery=-1;
            book.service++;book.routes|=1<<finalSite;
            ride.RefreshObjective();Reward(20,12);
            PageStart(Page.Farewell);
            audioFx.Play(Cue.Chime);
            DrawFarewell(true);
        }
        void DrawFarewell(bool service)
        {
            Blocker(151);
            var p=ui.Plate(Root,318,104,964,696,InkBlue);
            ui.Icon(p,"strips",39,30,141,Gold,16);
            string title=service?"¡A DESTINO!":book.Finished?"¡SANTA CRUZ VIVA!":"¡BIEN HECHO!";
            ui.Label(p,title,36,59,888,98,75,Gold,2);
            ui.Label(p,service?"LÍNEA 24    /    "+Sites[finalSite].name.ToUpperInvariant():
                "HISTORIA "+book.story+" / 6    ·    "+completed.title.ToUpperInvariant(),40,164,872,49,29,Lime,1);
            ui.Face(p,service?(book.service+1)%7:completed.actor,31,222,179);
            string[] thanks={"Gracias por esperar a que suba. Me ahorraste la caminata con las bolsas.","¡En la esquina, por favor! Llegué justo para abrir el negocio.","Yo conocía esta calle de tierra. Te cuento la historia en la próxima vuelta.","Llegamos a tiempo para el cafecito. ¡Que te vaya bien, vecino!"};
            ui.Label(p,service?thanks[book.service%4]:completed.closing,234,221,676,147,27,Paper);
            ui.Icon(p,"check",46,398,32,Lime);
            ui.Label(p,service?"Ya llevaste a "+book.service+" pasajeros en la línea 24":completed.change,97,390,814,50,29,Lime,1);
            string[] keys={"CONFIANZA","CRÉDITOS DEL RTS",service?"EN LA RUTA":"VECINOS"};
            string[] values={"+"+earnedStars,"+"+earned,service?Meters(book.meters):book.story+" / 6"};
            for(int i=0;i<3;i++){
                var b=ui.Block(p,43+i*294,454,280,99,Tile).rectTransform;
                ui.Center(b,keys[i],0,8,280,31,20,Soft);
                ui.Center(b,values[i],0,38,280,49,37,i==1?Gold:Paper);
            }
            ui.Button(p,"VER ÁLBUM",46,583,297,70,Tile,Paper,OpenAlbum,"star");
            ui.Button(p,book.Finished?"SEGUIR EXPLORANDO":"SEGUIR LA RUTA",370,583,549,70,Lime,InkBlue,NextStory,"arrow",32);
        }

        int gigKind,beatIndex,misses,patternLength,shown;
        float beatTime,zonePos,tick,acceptAfter;
        bool gigWon;
        readonly int[] pattern=new int[6];
        readonly Image[] notes=new Image[3],gems=new Image[6];
        RectTransform cursor,sweet;
        Text feedback,caption;
        public int GigAnswer=>gigKind==0?(Mathf.Abs(beatTime-zonePos)<.11f?0:-2):
            beatIndex<patternLength?pattern[beatIndex]:-2;
        public bool GigReady=>!gigWon && tick>=acceptAfter;
        static Cue Tone(int i)=>i==0?Cue.Do:i==1?Cue.Mi:Cue.Sol;
        public void StartGig()
        {
            if(book.stage!=1||book.Finished)return;
            ride.Stop();PageStart(Page.Gig);
            gigKind=book.story%3;
            gigWon=false;beatIndex=misses=0;shown=-1;tick=0;
            patternLength=gigKind==0?3:gigKind==1?4:6;
            acceptAfter=gigKind==1?.66f+patternLength*.65f:.25f;
            var r=new System.Random((book.story+1)*427+book.branch*97);
            for(int i=0;i<patternLength;i++){
                int c=r.Next(3);
                if(i>0 && c==pattern[i-1])c=(c+1)%3;
                pattern[i]=c;
            }
            zonePos=.32f+.33f*book.branch;beatTime=0;
            Blocker(176);
            var p=ui.Plate(Root,273,127,1054,646,InkBlue);
            ui.Button(p,"",965,23,58,51,Tile,Paper,Walk,"close");
            ui.Label(p,"PARADA   /   "+Sites[book.Site].name.ToUpperInvariant(),41,25,819,43,26,Lime,1);
            string[] games={"AGARRÁ EL RITMO","RADIO ANILLO","CARGÁ EL MICRO"};
            ui.Label(p,games[gigKind],36,74,964,91,66,Paper,2);
            string[] instructions={"Pulsá ESPACIO cuando la aguja entre en verde. Acertá tres veces.",
                "Escuchá la secuencia y mirá los botones. Después repetila de memoria.",
                "Acomodá los seis bultos en el orden de la fila. Usá 1, 2 y 3 o hacé clic."};
            ui.Label(p,instructions[gigKind],43,167,960,76,27,Soft);
            int width=patternLength*81;
            for(int i=0;i<patternLength;i++){
                var b=gems[i]=ui.Block(p,527-width*.5f+81*i,260,69,61,Tile);
                ui.Center(b.transform,gigKind==2?(pattern[i]+1).ToString():"",0,0,69,60,32,InkBlue);
                if(gigKind==2)b.color=Ink(PadTint(pattern[i]));
            }
            if(gigKind==0)
            {
                var track=ui.Block(p,81,369,892,41,Mid).rectTransform;
                sweet=ui.Block(track,0,0,190,41,Lime).rectTransform;
                cursor=ui.Block(track,0,-13,14,67,Paper).rectTransform;
                ui.Button(p,"¡AHORA!     ESPACIO",275,461,504,83,Gold,InkBlue,()=>PressGig(-1),"bolt",34);
            }
            else
            {
                for(int i=0;i<3;i++){
                    int pad=i;
                    string label=gigKind==1?new[]{"DO","MI","SOL"}[i]:new[]{"CAJA","BOLSA","CANASTA"}[i];
                    var b=ui.Button(p,(i+1)+"   /   "+label,67+i*312,388,294,119,PadTint(i),InkBlue,()=>PressGig(pad),null,35);
                    notes[i]=b.GetComponent<Image>();
                }
            }
            feedback=ui.Center(p,gigKind==1?"Escuchá…":"Sin errores ganás 25 créditos extra",40,563,974,47,26,Gold,0);
            caption=ui.Center(p,"",68,327,914,39,22,Soft);
        }
        static int PadTint(int j)=>j==0?Gold:j==1?Lime:0x6fbfff;
        void GigFrame(float dt)
        {
            tick+=dt;
            if(gigWon){if(tick>acceptAfter)AdvanceGig();return;}
            if(gigKind==0)
            {
                beatTime=Mathf.PingPong(tick*(.65f+beatIndex*.13f),1);
                Move(cursor,892*beatTime-7,-13);
                Move(sweet,892*zonePos-95,0);
            }
            else if(gigKind==1)
            {
                int j=Mathf.FloorToInt((tick-.42f)/.65f);
                if(j!=shown && j>=0 && j<patternLength){audioFx.Play(Tone(pattern[j]));shown=j;}
                int active=j>=0&&j<patternLength&&Mathf.Repeat(tick-.42f,.65f)<.48f?pattern[j]:-1;
                if(tick<acceptAfter || shown>=0){
                    for(int k=0;k<3;k++)notes[k].color=Ink(active==k?Paper:active<0?PadTint(k):Mid);
                    caption.text=active>=0?"NOTA   "+(j+1)+"   /   "+patternLength:"";
                    if(tick>=acceptAfter){
                        shown=-2;feedback.text="Tu turno. Repetí las cuatro notas.";
                    }
                }
            }
        }
        public void PressGig(int value)
        {
            if(page!=Page.Gig||!GigReady)return;
            if(gigKind>0&&value<0)return;
            bool hit=gigKind==0?Mathf.Abs(beatTime-zonePos)<.11f:value==pattern[beatIndex];
            if(!hit)
            {
                audioFx.Play(Cue.Pop);misses++;
                feedback.text=gigKind==1?"Escuchá de nuevo. Podés repetir sin perder créditos.":"¡Casi! Probá otra vez.";
                if(gigKind==1){
                    if(misses>=2){
                        // Señal de apoyo para quien juega sin audio o tiene dificultades de memoria.
                        for(int i=0;i<patternLength;i++)gems[i].color=Ink(i<beatIndex?Paper:PadTint(pattern[i]));
                        feedback.text="Seguí los colores de la fila.";
                    }
                    else{
                        beatIndex=0;shown=-1;tick=0;
                        for(int i=0;i<patternLength;i++)gems[i].color=Ink(Tile);
                    }
                }
                return;
            }
            audioFx.Play(Tone(gigKind==0?beatIndex:value));
            gems[beatIndex++].color=Ink(gigKind==0?Lime:Paper);
            zonePos=zonePos<.5f?.73f:.28f;
            feedback.text="¡Bien!    "+beatIndex+" / "+patternLength;
            if(beatIndex<patternLength)return;
            gigWon=true;acceptAfter=tick+1.12f;
            feedback.text=misses==0?"¡Perfecto!   +25 créditos al entregar":"¡Listo para la próxima parada!";
            audioFx.Play(Cue.Chime);
        }
        void AdvanceGig()
        {
            if(page!=Page.Gig||book.stage!=1)return;
            if(misses==0){book.perfect++;book.bonus=1;}
            book.stage=2;
            ride.RefreshObjective();ParkRide();Walk();
            Note("¡Todo listo! Próxima parada   /   "+Sites[book.Site].name,3);
        }
    }
}
