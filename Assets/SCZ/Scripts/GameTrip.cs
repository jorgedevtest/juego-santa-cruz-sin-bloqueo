using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using static SCZ.Soundtrack;
using static SCZ.Board;
using static SCZ.Brush;
using static SCZ.Guide;
using P=UnityEngine.Vector2;
using V=UnityEngine.Vector3;

namespace SCZ
{
    public sealed partial class Game
    {
        public Journey ride {get;private set;}
        Roads roads;
        Notebook book=>player.barrio;
        P axes,lastTouch,lookDelta;
        float orbitKey,zoomDelta,honkTime,reminder;
        bool quick,dragLook;
        int finalSite=-1,lastSeen=-2,photoSite,selectedStop;
        P? anyStop;
        Text taskDistance,locName,locStatus,interact,autoLabel,seeLabel,odometer,cta,moveHint;
        RouteInk pocket;
        RawImage mini;
        RectTransform tip,callout;
        int lastMeters,lastSpeed;
        bool lastClose;
        string Objective
        {
            get{
                if(ride.mode==Destination.Service)return "Llevá a tu pasajero hasta la próxima parada";
                if(ride.mode==Destination.Explore)return ride.site<0?"Llegá a tu punto en el mapa":"Visitá el lugar y conseguí una postal";
                var s=book.Current;
                return book.stage==0?"Hablá con "+s.who:book.stage==1?(book.branch==0?s.errandA:s.errandB):s.arrival;
            }
        }
        public void Discover()
        {
            if(ride!=null)return;
            ReleaseBattle();
            roads??=Roads.Load();
            book.Repair();
            ride=new Journey(roads,book,street);
            if(!book.met){PageStart(Page.Welcome);Welcome();}
            else Walk();
        }
        public void Walk()
        {
            if(!book.met){book.met=true;ParkRide();}
            PageStart(Page.Walk);
            axes=lookDelta=P.zero;quick=dragLook=false;orbitKey=zoomDelta=0;
            ride.HideNavigation(false);
            street.Hour(book.night);
            ride.Step(P.zero,false,0,0,0,0,0,clock);
            lastSeen=-2;lastSpeed=lastMeters=-1;
            DrawWalk();TopToast();TripHud(true);
        }
        void ParkRide(){ride.Park();Save();}
        public void Rest()
        {
            ParkRide();PageStart(Page.Rest);DrawRest();TopToast();
        }
        public void Atlas()
        {
            PageStart(Page.Atlas);
            selectedStop=ride.site;
            anyStop=selectedStop<0?ride.goal:null;
            DrawAtlas();TopToast();
        }
        public void BoardBus()
        {
            if(!ride.Switch()){Note("Acercate al borde de la calle.");return;}
            audioFx.Play(ride.Driver?Cue.Horn:Cue.Pop,.79f);
            ParkRide();Walk();
            Note(ride.Driver?"Línea 24    /    G para seguir la ruta":"Bajaste del micro    /    Arrastrá para mirar");
        }
        public void Navigate()
        {
            if(ride.Close){Interact();return;}
            if(!ride.Go()){Note("Acercate a la calzada para conectar el GPS.");return;}
            Note(ride.auto?"GPS activo    /    WASD para tomar el control":"GPS en pausa",1.33f);
        }
        public void FollowStory()
        {
            if(book.Finished&&book.delivery<0){OpenAlbum();return;}
            ride.RefreshObjective();Walk();
        }
        public void Interact()
        {
            if(!ride.Close)
            {
                if(ride.near>=0){OpenPhoto(ride.near);return;}
                Navigate();return;
            }
            ride.Stop();
            if(ride.mode==Destination.Service){Delivered();return;}
            if(ride.mode==Destination.Explore)
            {
                if(ride.site>=0)OpenPhoto(ride.site);
                else {ride.RefreshObjective();Walk();Note("Destino alcanzado. Volvemos a la ruta.");}
                return;
            }
            if(book.stage==0){PageStart(Page.Talk);DrawTalk();return;}
            if(book.stage==1){StartGig();return;}
            ResolveStory();
        }
        void Wave()
        {
            if(clock<honkTime)return;
            honkTime=clock+1;
            if(ride.Driver)audioFx.Play(Cue.Horn,.77f);
            else {ride.Wave();audioFx.Play(Cue.Send,.65f);}
        }
        void JourneyInput(Keyboard keyboard,Mouse mouse)
        {
            bool KeyNow(Key key)=>keyboard!=null&&keyboard[key].wasPressedThisFrame;
            bool Held(Key key)=>keyboard!=null&&keyboard[key].isPressed;
            bool enter=KeyNow(Key.Enter)||KeyNow(Key.NumpadEnter);
            bool esc=KeyNow(Key.Escape);
            bool interaction=KeyNow(Key.E)||enter;
            bool map=KeyNow(Key.M);
            var pixel=mouse!=null?mouse.position.ReadValue():P.zero;
            bool pressed=mouse!=null&&mouse.leftButton.wasPressedThisFrame;
            bool released=mouse!=null&&mouse.leftButton.wasReleasedThisFrame;
            bool right=mouse!=null&&mouse.rightButton.isPressed;
            var tap=Touchscreen.current?.primaryTouch;
            if(tap!=null&&(tap.press.isPressed||tap.press.wasReleasedThisFrame)){
                pressed=tap.press.wasPressedThisFrame;released=tap.press.wasReleasedThisFrame;pixel=tap.position.ReadValue();
            }
            Page was=page;
            bool over=ui.Pointer(pixel,pressed,released);
            if(was!=page)return;
            switch(page)
            {
                case Page.Welcome:if(esc)Home();else if(interaction||KeyNow(Key.Space))Walk();return;
                case Page.Rest:if(esc||enter)Walk();return;
                case Page.Talk:
                    if(esc)Walk();
                    else if(KeyNow(Key.Digit1)||enter)ChooseRoute(0);
                    else if(KeyNow(Key.Digit2))ChooseRoute(1);
                    return;
                case Page.Gig:
                    if(esc)Walk();
                    else if(KeyNow(Key.Digit1)||KeyNow(Key.A))PressGig(0);
                    else if(KeyNow(Key.Digit2)||KeyNow(Key.S))PressGig(1);
                    else if(KeyNow(Key.Digit3)||KeyNow(Key.D))PressGig(2);
                    else if(enter||KeyNow(Key.Space))PressGig(-1);
                    return;
                case Page.Farewell:if(esc||enter||KeyNow(Key.Space))NextStory();return;
                case Page.Photo:
                    if(esc||KeyNow(Key.P))Walk();else if(enter||KeyNow(Key.Space))SnapPhoto();return;
                case Page.Album:if(esc||KeyNow(Key.B))Walk();return;
                case Page.Atlas:
                    if(esc||map){Walk();return;}
                    if(enter){Chart(false);return;}
                    if(KeyNow(Key.G)){Chart(true);return;}
                    if(released&&!over)
                    {
                        var p=ui.Logical(pixel)-AtlasCenter;
                        if(Mathf.Max(Mathf.Abs(p.x),Mathf.Abs(p.y))<AtlasWidth*.5f){
                            var point=AtlasOrigin+new P(p.x,-p.y)*AtlasSpan/AtlasWidth;
                            PlotFree(point);
                        }
                    }
                    return;
                case Page.Walk:break;
                default:return;
            }
            if(esc){Rest();return;}
            if(map){Atlas();return;}
            if(interaction){Interact();return;}
            if(KeyNow(Key.G)){Navigate();return;}
            if(KeyNow(Key.V)){BoardBus();return;}
            if(KeyNow(Key.C))ride.CameraView();
            if(KeyNow(Key.B)){OpenAlbum();return;}
            if(KeyNow(Key.P)){OpenPhoto(ride.near);return;}
            if(KeyNow(Key.T)){Taxi();return;}
            if(KeyNow(Key.Space))Wave();
            if(KeyNow(Key.N)){book.night=!book.night;street.Hour(book.night);ParkRide();Note(book.night?"Cayó la noche":"Salió el sol",1.3f);}
            if(KeyNow(Key.H)){Rest();return;}
            if(KeyNow(Key.F)){FollowStory();return;}
            if(pressed&&!over){dragLook=true;lastTouch=pixel;}
            if(released)dragLook=false;
            lookDelta=dragLook?pixel-lastTouch:right?mouse.delta.ReadValue():P.zero;
            lastTouch=pixel;
            if(lookDelta.sqrMagnitude>280*280)lookDelta=P.zero;
            lookDelta*=.207f/ui.scale;
            zoomDelta=mouse!=null&&!over&&Mathf.Abs(mouse.scroll.ReadValue().y)>.01f?Mathf.Sign(mouse.scroll.ReadValue().y):0;
            orbitKey=(Held(Key.R)?1:0)-(Held(Key.Q)?1:0);
            axes=new P((Held(Key.D)||Held(Key.RightArrow)?1:0)-(Held(Key.A)||Held(Key.LeftArrow)?1:0),
                (Held(Key.W)||Held(Key.UpArrow)?1:0)-(Held(Key.S)||Held(Key.DownArrow)?1:0));
            quick=Held(Key.LeftShift)||Held(Key.RightShift);
        }
        void JourneyFrame(float dt)
        {
            audioFx.Engine(page==Page.Walk && ride.Driver,ride.speed);
            if(page==Page.Gig){GigFrame(dt);return;}
            if(page==Page.Photo){PhotoFrame(dt);return;}
            if(page!=Page.Walk)return;
            ride.Step(axes,quick,lookDelta.x,-lookDelta.y,zoomDelta,orbitKey,dt,clock);
            if(ride.changed){
                ride.changed=false;ParkRide();
            }
            if(ride.arrived)
            {
                ride.arrived=false;audioFx.Play(Cue.Send);
                Note("¡Llegaste!    /    E para interactuar");
            }
            if(ride.blocked && clock>reminder && axes.sqrMagnitude>.12f){
                reminder=clock+6;Note(ride.Driver?"Girá con A o D, o pulsá G para retomar la ruta.":"Buscá un paso libre o usá G para seguir la ruta.",1.65f);
            }
            TripHud(false);
        }
        static string Meters(float meters)=>meters>=1000?(meters/1000f).ToString("0.0")+" km":Mathf.CeilToInt(meters)+" m";
        void TripHud(bool force)
        {
            var t=ride;
            float span=t.Driver?370:210;
            mini.uvRect=roads.Window(t.pos,span);
            pocket.origin=t.pos;pocket.span=span;pocket.SetVerticesDirty();
            int meters=Mathf.CeilToInt(Mathf.Max(t.goalDistance,t.remaining));
            int speed=Mathf.RoundToInt(Mathf.Abs(t.speed)*3.6f);
            if(force||lastSpeed!=speed){odometer.text=t.Driver?speed+"  km/h":speed>19?"CORRIENDO":speed>1?"CAMINANDO":"A PIE";lastSpeed=speed;}
            if(force||meters!=lastMeters||lastClose!=t.Close){
                taskDistance.text=t.Close?"ACÁ":Meters(meters);lastMeters=meters;
            }
            if(force||t.near!=lastSeen||lastClose!=t.Close)
            {
                lastSeen=t.near;lastClose=t.Close;
                locName.text=t.near>=0?Sites[t.near].name.ToUpperInvariant():t.pos.sqrMagnitude<815*815?"CASCO VIEJO":"ENTRE ANILLOS";
                locStatus.text=t.near<0?"SANTA CRUZ DE LA SIERRA":book.Stamped(t.near)?"POSTAL CONSEGUIDA":"P    /    DESCUBRÍ LA POSTAL";
                seeLabel.text=t.near>=0?"POSTAL  P":"FOTO  P";
                tip.gameObject.SetActive(t.Close);
                interact.text=t.mode==Destination.Service?"BAJAR PASAJERO":t.mode==Destination.Explore?t.site<0?"LLEGASTE":"VER POSTAL":
                    book.stage==0?"HABLAR CON "+book.Current.who.ToUpperInvariant():book.stage==1?"DAR UNA MANO":"ENTREGAR";
            }
            autoLabel.text=t.auto?"PARAR   G":t.Close?"ACCIÓN   E":"GPS   G";
            var pos=street.eye.WorldToScreenPoint(roads.On(t.goal,3.65f));
            bool show=pos.z>0&&t.goalDistance<120 && !t.Close;
            if(show){
                var l=ui.Logical(pos);
                show=l.x>92&&l.x<1508&&l.y>225&&l.y<762;
                if(show)Move(callout,l.x-76,l.y-26);
            }
            if(show!=callout.gameObject.activeSelf)callout.gameObject.SetActive(show);
            if(show)cta.text=Meters(t.goalDistance);
            moveHint.text=t.auto?"GPS ACTIVO   /   WASD para retomar el control   ·   SHIFT para acelerar":
                t.Driver?"W S  acelerar y frenar    ·    A D  girar    ·    ESPACIO  bocina":"WASD  caminar    ·    SHIFT  correr    ·    Arrastrá para mirar";
        }
    }
}
