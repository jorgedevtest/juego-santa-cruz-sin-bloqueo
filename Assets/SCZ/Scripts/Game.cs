using System;
using System.IO;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using V=UnityEngine.Vector3;
using P=UnityEngine.Vector2;
using static SCZ.Board;
using static SCZ.Brush;
using static SCZ.Soundtrack;
using static SCZ.Guide;

namespace SCZ
{
    public enum Page { Home, Intro, Map, Prep, Fight, Result, Store, Stats, Settings, Confirm, Pause, Help, Finale, Walk, Atlas, Talk, Gig, Farewell, Rest, Album, Photo, Welcome }
    public sealed partial class Game : MonoBehaviour
    {
        [Header("Santa Cruz de la Sierra")]
        public CityData city;
        public Transform blocks;
        public Camera eye;
        public Light sun;
        public Shader paint;
        public Material horizon;
        public Font regular, condensed, italic;
        public AudioClip[] radio;
        [NonSerialized] public Page page;
        [NonSerialized] public Profile player;
        [NonSerialized] public Fight clash;
        [NonSerialized] public int slot, current;
        [NonSerialized] public bool all;
        [NonSerialized] public Result result;
        [NonSerialized] public bool sandbox;
        Page back,afterStore;
        int chosen;
        District street;
        Soundtrack audioFx;
        Board ui;
        Kit kit;
        SaveFile save;
        float age,clock,accumulator,newsLength,endTime,stageTime,toastTime;
        float mapScale=1;
        P mapPan,dragStart,dragLast;
        bool dragging,wasDrag,windowLost,unsaved;
        RectTransform toast;
        Text toastLabel;
        public Place Here=>Sites[player.order[slot]];

        void Awake()
        {
            Application.targetFrameRate=60;
            string directory=Application.isEditor?"UserSettings":"Partidas";
            string root=Path.GetFullPath(Path.Combine(Application.dataPath,"..",directory));
            save=new SaveFile(Path.Combine(root,"SCZ-v2.json"));
#if UNITY_EDITOR
            sandbox=UnityEditor.SessionState.GetBool("SCZ.Test",false);
            UnityEditor.SessionState.EraseBool("SCZ.Test");
            if(sandbox)save=new SaveFile(Path.GetFullPath(Path.Combine(Application.dataPath,"../Temp/SCZ-Prueba.json")));
#endif
            player=sandbox?new Profile():save.Load();
            player.barrio??=new Notebook();
            player.barrio.Repair();
            kit=new Kit(paint);
            ui=new Board(transform,regular,condensed,italic);
            audioFx=new Soundtrack(gameObject,radio,player);
            ui.Click=()=>audioFx.Play(Cue.Tap);
            street=new District(transform,kit,city,eye,sun,blocks,horizon);
            Home();
            Portraits();
        }
        void OnDestroy()
        {
            if(clash!=null)clash.effect=null;
            roads?.Dispose();ui?.Dispose();street?.Dispose();audioFx?.Dispose();kit?.Dispose();
        }
        void OnApplicationQuit(){if(ride!=null)ParkRide();}
        void OnApplicationFocus(bool focus)
        {
            if(!Application.isEditor && !focus && (page==Page.Walk || page==Page.Gig))windowLost=true;
            if(!Application.isEditor && !focus && page==Page.Fight && clash!=null && clash.Running)
                windowLost=true;
        }
        void Portraits()
        {
            // Una sola captura en atlas. Los retratos y los luchadores comparten geometría.
            var rig=Kit.Node(transform,"Retratos",new V(0,550,0));
            var cam=Kit.Node(rig,"Cámara de fichas",new V(0,1.42f,-5)).gameObject.AddComponent<Camera>();
            cam.clearFlags=CameraClearFlags.SolidColor;
            cam.backgroundColor=Color.clear;
            cam.orthographic=true;cam.orthographicSize=.847f;
            cam.nearClipPlane=.1f;cam.farClipPlane=10;
            cam.allowHDR=false;cam.enabled=false;
            for(int i=0;i<8;i++){
                var p=new Person(kit,rig,i,new[]{0,1,2,3,1,0,2,1}[i],false);
                p.root.localPosition=new V((i-3.5f)*1.694f,0,0);
                p.root.localRotation=Quaternion.Euler(0,160,0);
                p.Idle(0);
            }
            foreach(var smr in rig.GetComponentsInChildren<SkinnedMeshRenderer>(true)) smr.updateWhenOffscreen=true;
            var target=new RenderTexture(2048,256,24,RenderTextureFormat.ARGB32);
            target.name="Plantel";target.antiAliasing=2;target.Create();
            cam.targetTexture=target;cam.aspect=8;
            cam.Render();
            cam.targetTexture=null;
            ui.portraits=target;
            rig.gameObject.SetActive(false);Destroy(rig.gameObject);
        }

        void Save(){unsaved=!save.Store(player); if(unsaved)Note("No se pudo guardar. Verificá permisos.");}
        void Note(string text,float length=2.25f)
        {
            if(!toast)return;
            toastLabel.text=text;
            toast.gameObject.SetActive(true);
            toastTime=length;
        }
        void PageStart(Page p)
        {
            ui.Clear(); page=p;age=0;dragging=false;
            toast=null;toastTime=0;
            if(p!=Page.Intro)audioFx.Stop();
        }
        void TopToast()
        {
            toast=ui.Block(ui.root,501,112,598,49,InkBlue,246).rectTransform;
            toastLabel=ui.Center(toast,"",8,0,582,49,22,Paper,0);
            toast.gameObject.SetActive(false);
            if(unsaved)Note("No se guardó la partida. Verificá los permisos.",5);
        }
        public void Home()
        {
            if(ride!=null){ParkRide();ride=null;audioFx.Engine(false,0);}
            ReleaseBattle();
            street.PlaceSet(0,false,true);
            street.Cover(clock);
            PageStart(Page.Home);
            DrawHome(); TopToast();
        }
        public void NewGame()
        {
            if(player.started){PageStart(Page.Confirm);DrawConfirm();return;}
            Restart();
        }
        public void Restart()
        {
            player.Start(Guid.NewGuid().GetHashCode());
            Save();ContinueGame();
        }
        public void ContinueGame()
        {
            if(!player.started){NewGame();return;}
            if(player.complete){Finale();return;}
            if(player.intro)Intro();
            else ShowMap();
        }
        void Intro()
        {
            slot=0;ReleaseBattle();
            street.PlaceSet(player.order[0],player.chapter==3,false);street.Fly(0);
            PageStart(Page.Intro);DrawRadio();
            newsLength=audioFx.News(player.chapter);
        }
        public void ShowMap(bool keep=false)
        {
            ReleaseBattle();
            if(player.intro){player.intro=false;Save();}
            if(!keep){mapScale=1;mapPan=P.zero;slot=0;
                for(int i=0;i<player.Total;i++) if(!player.Done(i)){slot=i;break;}}
            street.SetMap(true);street.Map(player,clock,mapScale,mapPan);
            PageStart(Page.Map); DrawMap();TopToast();MapFrame();
        }
        void NextChapter()
        {
            if(player.Count!=player.Total)return;
            if(player.chapter==4){Finale();return;}
            player.Begin(player.chapter+1);Save();Intro();
        }
        public void Prepare(int id)
        {
            if(id<0 || id>=player.Total)return;
            ReleaseBattle();slot=id;
            street.PlaceSet(player.order[id],player.chapter==3,false);
            stageTime=0;endTime=0;
            clash=new Fight(player,slot);
            clash.effect=OnPulse;
            current=0;all=false;accumulator=0;
            PageStart(Page.Prep);DrawPrep();TopToast();SetupActors();
            BattleFrame(0);
        }
        public void Ready()
        {
            if(page!=Page.Prep && page!=Page.Pause && page!=Page.Help)return;
            PageStart(Page.Fight);DrawBattle();TopToast();BattleFrame(0);
        }
        void Pause()
        {
            if(clash.over)return;
            PageStart(Page.Pause);DrawPause();
        }
        public void Finish()
        {
            if(page!=Page.Fight || !clash.over)return;
            result=player.Resolve(slot,clash.won,clash.Time);
            Save();
            PageStart(Page.Result);
            DrawResult();TopToast();
        }
        void Finale(){ReleaseBattle();street.SetMap(true);street.Map(player,clock,1,P.zero);PageStart(Page.Finale);DrawFinale();}
        public void Store(Page origin,int id=0)
        {
            if(origin!=Page.Store){afterStore=origin;}
            chosen=id;
            PageStart(Page.Store);
            DrawStore();TopToast();
        }
        void Buy()
        {
            bool fresh=player.levels[chosen]==0;
            if(!player.Buy(chosen))return;
            audioFx.Play(Cue.Chime);
            Save();Store(Page.Store,chosen);
            Note(fresh?"¡Nuevo grupo! Elegí a quién reemplazar.":Crews[chosen].name+" suben al nivel "+player.levels[chosen]);
        }
        void Equip(int i)
        {
            if(player.levels[chosen]==0){Note("Primero reclutá al grupo.");return;}
            int last=Array.IndexOf(player.squad,chosen);
            if(last>=0)player.squad[last]=player.squad[i];
            player.squad[i]=chosen;
            
            Save();Store(Page.Store,chosen);Note("Formación guardada");
        }
        void Options(Page origin){back=origin;PageStart(Page.Settings);DrawOptions();}
        void Help(Page origin){back=origin;PageStart(Page.Help);DrawHelp();}
        void Stats(Page origin){back=origin;PageStart(Page.Stats);DrawStats();}
        void ReturnTo(Page p)
        {
            switch(p){
                case Page.Map: ShowMap(true);break;
                case Page.Prep: Prepare(slot);break;
                case Page.Pause: Pause();break;
                case Page.Fight: Ready();break;
                case Page.Result: PageStart(Page.Result);DrawResult();TopToast();break;
                default:Home();break;
            }
        }
        void Escape()
        {
            switch(page){
                case Page.Intro:ShowMap();break;
                case Page.Map:case Page.Confirm:case Page.Finale:Home();break;
                case Page.Prep:case Page.Result:ShowMap();break;
                case Page.Fight:Pause();break;
                case Page.Pause:Ready();break;
                case Page.Settings:case Page.Stats:case Page.Help:ReturnTo(back);break;
                case Page.Store:ReturnTo(afterStore);break;
            }
        }
        void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying=false;
#else
            Application.Quit();
#endif
        }
        void Update()
        {
            float dt=Mathf.Min(Time.unscaledDeltaTime,.12f);
            if(windowLost){windowLost=false;if(page==Page.Fight&&!clash.over)Pause();else if(page==Page.Walk||page==Page.Gig)Rest();}
            age+=dt;clock+=dt;
            ui.Scale();
            audioFx.Volume(page==Page.Fight,page==Page.Pause);
            if(toast!=null && toast.gameObject.activeSelf)
            {
                toastTime-=dt;
                if(toastTime<=0)toast.gameObject.SetActive(false);
            }
            InputFrame();
            if(ride!=null){JourneyFrame(dt);return;}
            switch(page)
            {
                case Page.Home:case Page.Confirm:street.Cover(clock);break;
                case Page.Intro:
                    street.Fly(age*7/newsLength);
                    if(age>=newsLength) ShowMap();
                    break;
                case Page.Map:MapFrame();break;
                case Page.Prep:BattleFrame(dt);break;
                case Page.Fight:
                    if(clash.Running)
                    {
                        accumulator+=dt;
                        while(accumulator>=Fight.Dt && clash.Running){clash.Advance();accumulator-=Fight.Dt;}
                    }
                    BattleFrame(dt);
                    if(clash.over && endTime>(clash.won?3.7f:1.34f)) Finish();
                    break;
                case Page.Result:BattleFrame(dt);break;
            }
        }

        void InputFrame()
        {
            var k=Keyboard.current;
            var m=Mouse.current;
            bool KeyDown(Key key)=>k!=null && k[key].wasPressedThisFrame;
            if(ride!=null){JourneyInput(k,m);return;}
            if(KeyDown(Key.Escape)){Escape();return;}
            if(page==Page.Home && KeyDown(Key.V)){Discover();return;}
            if(KeyDown(Key.Enter)||KeyDown(Key.NumpadEnter))
            {
                switch(page){
                    case Page.Home: ContinueGame(); return;
                    case Page.Map: if(player.Count==player.Total)NextChapter();else Prepare(slot);return;
                    case Page.Intro:ShowMap();return;
                    case Page.Prep:Ready();return;
                    case Page.Result:if(player.Count==player.Total)NextChapter();else ShowMap();return;
                }
            }
            P pixel=m!=null?m.position.ReadValue():P.zero;
            bool pressed=m!=null && m.leftButton.wasPressedThisFrame;
            bool released=m!=null && m.leftButton.wasReleasedThisFrame;
            bool secondary=m!=null && m.rightButton.wasPressedThisFrame;
            float scroll=m!=null?Mathf.Sign(m.scroll.ReadValue().y):0;
            if(m==null || Mathf.Abs(m.scroll.ReadValue().y)<.01f)scroll=0;
            var touch=Touchscreen.current?.primaryTouch;
            if(touch!=null && (touch.press.isPressed||touch.press.wasReleasedThisFrame)){
                pixel=touch.position.ReadValue();pressed=touch.press.wasPressedThisFrame;released=touch.press.wasReleasedThisFrame;
            }
            Page prior=page;
            bool onUI=ui.Pointer(pixel,pressed,released);
            if(page!=prior)return;
            if(pressed && !onUI){dragging=true;dragLast=dragStart=pixel;wasDrag=false;}
            var motion=pixel-dragLast;
            if(dragging && (pixel-dragStart).magnitude>8*ui.scale)wasDrag=true;
            if(page==Page.Map)
            {
                if(scroll!=0 && !onUI)ZoomMap(-scroll*.15f);
                if(dragging && wasDrag)
                {
                    mapPan-=new P(motion.x,motion.y*1.13f)*eye.orthographicSize*2/Screen.height;
                    ClampMap();
                }
            }
            if(page==Page.Fight && !clash.over)
            {
                if(KeyDown(Key.Space)){Pause();return;}
                if(KeyDown(Key.H)){Help(Page.Fight);return;}
                if(KeyDown(Key.Digit1))Select(0);
                if(KeyDown(Key.Digit2))Select(1);
                if(KeyDown(Key.Digit3))Select(2);
                if(KeyDown(Key.Q))Skill(0);
                if(KeyDown(Key.W))Skill(1);
                if(KeyDown(Key.E))Skill(2);
                if(KeyDown(Key.A))Together();
                if(KeyDown(Key.R))Recenter();
                if(KeyDown(Key.C))ChangeAngle();
                if(KeyDown(Key.F))AdvanceOrder();
                if(scroll!=0&&!onUI) street.zoom=Mathf.Clamp(street.zoom-scroll*.078f,.61f,1.2f);
                if(dragging && wasDrag) street.pan=BoundPan(street.pan-new P(motion.x,motion.y*1.45f)*(19f/Screen.height)*street.zoom);
                if(!onUI && (secondary||(released && dragging&&!wasDrag)))
                {
                    var point=street.Pick(pixel);
                    if(Mathf.Abs(point.x)<17 && Mathf.Abs(point.y)<8)Field(point,secondary);
                    else Note("Hacé clic dentro de la avenida.");
                }
            }
            if(released)dragging=false;
            dragLast=pixel;
        }
        static P BoundPan(P v)=>new(Mathf.Clamp(v.x,-8,8),Mathf.Clamp(v.y,-5,5));
        void Recenter(){street.zoom=1;street.pan=P.zero;street.close=false;}
        public void ChangeAngle(){bool value=!street.close;Recenter();street.close=value;Note(value?"Vista de calle    /    C para volver arriba":"Vista táctica",1.25f);}
    }
}
