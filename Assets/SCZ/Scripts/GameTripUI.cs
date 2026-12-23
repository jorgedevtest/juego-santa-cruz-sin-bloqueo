using UnityEngine;
using UnityEngine.UI;
using static SCZ.Board;
using static SCZ.Brush;
using static SCZ.Guide;
using static SCZ.Soundtrack;
using P=UnityEngine.Vector2;

namespace SCZ
{
    public sealed partial class Game
    {
        static P AtlasCenter=>new(1094,451);
        static P AtlasOrigin=>new(149,-256);
        const float AtlasSpan=3750,AtlasWidth=820;

        void Welcome()
        {
            ui.Icon(Root,"shade",-395,-200,1350,InkBlue,1300);
            var p=ui.Plate(Root,53,60,529,776,InkBlue,241);
            ui.Icon(p,"strips",36,30,113,Gold,15);
            ui.Label(p,"AVENTURA    /    SANTA CRUZ",36,62,445,36,24,Lime,1);
            ui.Label(p,"RUTA VECINAL",30,108,464,84,62,Paper,2);
            ui.Label(p,"Tomá la línea 24 o andá a pie. Hay seis historias, nueve postales y una ciudad entera para recorrer a tu ritmo.",36,201,453,123,27,Paper);
            void Item(int i,string icon,string title,string body)
            {
                int y=345+102*i;
                ui.Icon(p,icon,37,y+17,39,Gold);
                ui.Label(p,title,99,y,393,37,27,Paper,1);
                ui.Label(p,body,99,y+40,392,56,21,Soft);
            }
            Item(0,"people","E    /    CONVERSAR","Alma te espera frente a la Catedral. Hablá con ella para empezar.");
            Item(1,"bus","V    /    SUBIR Y BAJAR","Usá WASD para moverte o conducir. Arrastrá el ratón para mirar.");
            Item(2,"pin","M    /    MAPA      G    /    GPS","Elegí una parada o marcá cualquier calle. El GPS te lleva si querés.");
            ui.Button(p,"VOLVER",32,672,144,66,Tile,Paper,Home,"back",24);
            ui.Button(p,"SALIR A LA PLAZA",188,672,308,66,Lime,InkBlue,Walk,"play",28);
        }
        RouteInk Navigator(Transform frame,P origin,float span,float width,bool small,out RawImage source)
        {
            var bg=Rect(frame,"Calles",0,0,width,width);
            source=bg.gameObject.AddComponent<RawImage>();
            source.texture=roads.atlas;source.uvRect=roads.Window(origin,span);source.raycastTarget=false;
            var layer=Rect(frame,"Recorrido",0,0,width,width);
            var r=layer.gameObject.AddComponent<RouteInk>();
            r.car=ride;r.origin=origin;r.span=span;r.mini=small;r.raycastTarget=false;
            return r;
        }
        void DrawWalk()
        {
            var top=ui.Plate(Root,36,32,456,151,InkBlue,237);
            ui.Block(top,0,14,6,122,ride.mode==Destination.Story?Gold:Lime);
            ui.Icon(top,ride.mode==Destination.Story?"people":"pin",22,17,31,Gold);
            string title=ride.mode==Destination.Story?$"{book.story+1:00}  /  {book.Current.title.ToUpperInvariant()}":
                ride.mode==Destination.Service?"SERVICIO DE MICRO":"PASEO LIBRE";
            ui.Label(top,title,65,9,264,45,24,Gold,1);
            taskDistance=ui.Center(top,"",340,9,106,45,26,Lime);
            ui.Label(top,Objective,23,58,414,51,22,Paper);
            ui.Label(top,ride.site>=0?Sites[ride.site].name.ToUpperInvariant():"DESTINO MARCADO",24,112,331,30,19,Soft,1);
            if(ride.mode==Destination.Story)for(int i=0;i<3;i++)
                ui.Block(top,339+i*31,121,24,9,i<=book.stage?Gold:Mid);
            ui.Bind(top,Atlas);

            var titleBox=ui.Plate(Root,582,29,433,76,InkBlue,207);
            locName=ui.Center(titleBox,"",10,3,413,41,31,Paper);
            locStatus=ui.Center(titleBox,"",8,44,417,25,18,Lime);
            ui.Button(Root,"",1506,31,58,54,InkBlue,Paper,Rest,"pause");
            ui.Button(Root,"",1431,31,58,54,InkBlue,Paper,()=>ride.CameraView(),"camera");
            var badge=ui.Plate(Root,1192,31,218,55);
            ui.Icon(badge,"star",12,12,30,Gold);
            ui.Label(badge,book.stars.ToString(),49,4,60,45,27,Gold,1);
            ui.Block(badge,111,11,2,34,Mid);
            ui.Icon(badge,"people",123,11,30,Lime);
            ui.Center(badge,book.Friends+"/6",153,4,62,45,26,Lime);
            ui.Bind(badge,OpenAlbum);

            var nav=ui.Plate(Root,37,582,230,277,InkBlue,240);
            var canvas=Rect(nav,"Mapa",8,8,214,214);
            canvas.gameObject.AddComponent<RectMask2D>();
            pocket=Navigator(canvas,ride.pos,280,214,true,out mini);
            ui.Center(nav,"N",100,11,31,26,20,Paper);
            ui.Icon(nav,"pin",35,233,26,Lime);
            ui.Center(nav,"VER MAPA   M",59,225,148,44,23,Paper);
            ui.Bind(nav,Atlas);
            ui.Button(Root,ride.Driver?"BAJAR    V":"MICRO   V",291,791,183,66,Gold,InkBlue,BoardBus,ride.Driver?"people":"bus",24);
            var gps=ui.Button(Root,"",488,791,174,66,Lime,InkBlue,Navigate);
            ui.Icon(gps,"target",14,18,29,InkBlue);
            autoLabel=ui.Center(gps,"",46,0,117,66,23,InkBlue);
            var photo=ui.Button(Root,"",676,791,163,66,Panel,Paper,()=>OpenPhoto(ride.near));
            ui.Icon(photo,"camera",11,19,29,Paper);
            seeLabel=ui.Center(photo,"",39,0,117,66,23,Paper);
            ui.Button(Root,"ÁLBUM  B",853,791,151,66,Panel,Paper,OpenAlbum,null,23);
            ui.Button(Root,"HISTORIA   F",1018,791,173,66,Panel,Paper,FollowStory,null,23);
            ui.Button(Root,"PASAJE   T",1205,791,159,66,Panel,Paper,Taxi,null,23);
            var info=ui.Plate(Root,1379,791,185,66);
            odometer=ui.Center(info,"",3,2,179,62,27,Lime);
            var controls=ui.Plate(Root,433,731,735,43,InkBlue,199);
            moveHint=ui.Center(controls,"",9,0,717,42,20,Paper,0);
            tip=Rect(Root,"Interactuar",590,632,420,72);
            var btn=ui.Button(tip,"",0,0,420,72,Gold,InkBlue,Interact);
            ui.Block(btn,12,11,52,51,InkBlue);
            ui.Center(btn,"E",13,10,50,50,31,Gold);
            interact=ui.Center(btn,"",71,0,338,72,28,InkBlue);
            callout=ui.Plate(Root,0,0,152,49,InkBlue,239);
            ui.Icon(callout,"pin",10,8,33,Gold);
            cta=ui.Center(callout,"",43,1,102,47,24);
            callout.gameObject.SetActive(false);
        }

        void DrawRest()
        {
            Blocker(164);
            var p=ui.Plate(Root,243,84,1114,730,InkBlue);
            ui.Icon(p,"strips",39,30,117,Gold,14);
            ui.Label(p,"RUTA VECINAL",35,56,601,89,64,Paper,2);
            ui.Label(p,"PAUSA    /    PROGRESO GUARDADO",647,79,407,44,26,Lime,1);
            string[] keys={"WASD","SHIFT","RATÓN","Q / R","V","M / G","E","C / N","P / B","F / T","ESPACIO"};
            string[] text={"Caminar o conducir","Correr o acelerar","Arrastrar para mirar y rueda para acercar","Girar la cámara","Subir o bajar del micro","Abrir mapa y conectar GPS","Hablar o entregar","Cambiar cámara y alternar día o noche","Tomar una foto y abrir álbum","Volver a la historia o llevar un pasajero","Saludar o tocar bocina"};
            for(int j=0;j<keys.Length;j++){
                ui.Label(p,keys[j],42,159+j*45,118,42,22,Gold,1);
                ui.Label(p,text[j],166,159+j*45,461,42,21,Soft);
            }
            ui.Button(p,"VOLVER A LA CALLE",645,173,425,69,Lime,InkBlue,Walk,"play",29);
            ui.Button(p,"PLANO DE LA CIUDAD",645,263,425,62,Tile,Paper,Atlas,"pin");
            ui.Button(p,"ÁLBUM Y PERSONAJE",645,344,425,62,Tile,Paper,OpenAlbum,"people");
            ui.Button(p,book.guide?"OCULTAR FLECHAS":"MOSTRAR FLECHAS",645,425,425,62,Tile,Paper,()=>{book.guide=!book.guide;Rest();},"arrow");
            ui.Button(p,book.night?"VOLVER AL DÍA":"SALIR DE NOCHE",645,506,425,62,Tile,Paper,()=>{book.night=!book.night;street.Hour(book.night);Rest();},"time");
            ui.Button(p,"GUARDAR Y SALIR",645,587,425,62,Panel,Soft,Home,"back");
            ui.Label(p,"El GPS puede conducir por vos. Para manejar de nuevo, usá WASD.",42,664,1001,43,21,Soft);
        }
        void DrawAtlas()
        {
            Blocker(249);
            SmallBack(Walk,"MAPA DE SANTA CRUZ");
            var p=ui.Plate(Root,44,128,574,730);
            ui.Label(p,"RUTA VECINAL",25,18,321,48,32,Gold,1);
            ui.Label(p,book.Stops+"/9  PARADAS",388,18,164,48,24,Lime,1);
            ui.Label(p,"Elegí una parada o hacé clic en una calle del mapa.",25,67,523,61,22,Soft);
            for(int i=0;i<9;i++){
                int id=i;
                int x=24+(i%2)*267,y=138+(i/2)*62;
                int tint=selectedStop==i?Gold:Tile,fg=selectedStop==i?InkBlue:Paper;
                var b=ui.Button(p,"",x,y,257,50,tint,fg,()=>ChooseStop(id));
                ui.Center(b,(i+1).ToString(),4,2,38,46,24,fg);
                ui.Label(b,Chronicle.Short[i],49,0,164,50,23,fg,1);
                if(book.Visited(i))ui.Icon(b,book.Stamped(i)?"star":"check",219,11,25,selectedStop==i?InkBlue:Lime);
            }
            ui.Button(p,"MI OBJETIVO",291,386,257,50,Mid,Paper,FollowStory,"target",22);
            ui.Block(p,24,457,524,2,Mid);
            string name=selectedStop>=0?Sites[selectedStop].name:"Punto libre";
            ui.Label(p,name.ToUpperInvariant(),23,475,525,56,39,Paper,1);
            var dest=anyStop??ride.stops[selectedStop];
            ui.Label(p,Meters(P.Distance(ride.pos,dest))+" en línea recta  /  "+(selectedStop>=0&&book.Visited(selectedStop)?"Parada conocida":"Por explorar"),24,533,519,39,22,Soft);
            ui.Button(p,"MARCAR",24,594,182,58,Tile,Paper,()=>Chart(false),"pin",23);
            ui.Button(p,"VIAJAR CON GPS    G",220,594,328,58,Lime,InkBlue,()=>Chart(true),"bus",25);
            if(selectedStop>=0&&book.Visited(selectedStop))
                ui.Button(p,"VIAJE RÁPIDO A ESTA PARADA",25,668,523,42,Panel,Gold,FastTravel,"bolt",21,false);
            else ui.Center(p,"Visitá una parada para activar el viaje rápido.",21,665,532,48,21,Soft,0);
            var f=ui.Plate(Root,AtlasCenter.x-AtlasWidth*.5f-6,AtlasCenter.y-AtlasWidth*.5f-6,AtlasWidth+12,AtlasWidth+12,Mid);
            var atlas=Rect(f,"Red de calles",6,6,AtlasWidth,AtlasWidth);
            var ink=Navigator(atlas,AtlasOrigin,AtlasSpan,AtlasWidth,false,out _);
            for(int j=0;j<9;j++){
                int id=j;
                var v=ink.Project(ride.stops[id]);
                float x=AtlasWidth*.5f+v.x-21,y=AtlasWidth*.5f-v.y-21;
                int color=id==selectedStop?Gold:book.Visited(id)?Lime:Paper;
                var tag=Rect(atlas,"Parada",x,y,42,42);
                ui.Icon(tag,"dot",-3,-3,48,InkBlue);
                ui.Icon(tag,"dot",0,0,42,color);
                ui.Center(tag,(id+1).ToString(),0,-1,42,41,25,InkBlue);
                ui.Bind(tag,()=>ChooseStop(id));
            }
            if(anyStop.HasValue){
                var v=ink.Project(anyStop.Value);
                ui.Icon(atlas,"pin",AtlasWidth*.5f+v.x-23,AtlasWidth*.5f-v.y-43,46,Gold);
            }
            ui.Center(atlas,"N",20,20,40,40,27,Lime);
            ui.Icon(atlas,"play",26,12,24,Lime).rectTransform.localRotation=Quaternion.Euler(0,0,90);
        }
        void ChooseStop(int i){selectedStop=i;anyStop=null;PageStart(Page.Atlas);DrawAtlas();TopToast();}
        void PlotFree(P p)
        {
            var snap=roads.Snap(p);
            if((p-snap).sqrMagnitude>104*104){Note("Elegí un punto dentro del segundo anillo.");return;}
            selectedStop=-1;anyStop=snap;PageStart(Page.Atlas);DrawAtlas();TopToast();
        }
        void Chart(bool go)
        {
            if(selectedStop>=0 && selectedStop==book.delivery)ride.SetGoal(Destination.Service,selectedStop);
            else if(selectedStop>=0 && selectedStop==book.Site)ride.SetGoal(Destination.Story,selectedStop);
            else ride.SetGoal(Destination.Explore,selectedStop,anyStop);
            Walk();
            if(go&&!ride.Close){
                if(!ride.Driver&&ride.goalDistance>128)BoardBus();
                Navigate();
            }
        }
        void FastTravel()
        {
            if(book.delivery>=0||book.stage>0){Note("Terminá tu viaje antes de usar el traslado rápido.");return;}
            if(selectedStop<0||!book.Visited(selectedStop))return;
            ride.Teleport(selectedStop);ParkRide();Walk();
            Note("Llegaste a "+Sites[selectedStop].name);
        }
    }
}
