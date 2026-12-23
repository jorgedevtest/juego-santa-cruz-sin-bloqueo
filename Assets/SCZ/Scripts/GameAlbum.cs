using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.UI;
using static SCZ.Board;
using static SCZ.Soundtrack;
using static SCZ.Guide;
using P=UnityEngine.Vector2;

namespace SCZ
{
    public sealed partial class Game
    {
        RectTransform film;
        bool shutter;
        float photoYaw,photoTilt,photoZoom;
        Vector3 lensOrigin;
        static readonly string[] Coats={"Clásico","Pimentón","Cielo","Tajibo"};
        public void OpenAlbum()
        {
            ride.Stop();ParkRide();
            PageStart(Page.Album);Blocker(243);
            SmallBack(Walk,"MI BARRIO");
            Funds(Root,1221,35);
            var p=ui.Plate(Root,43,129,633,720);
            ui.Icon(p,"strips",34,29,103,Gold,13);
            ui.Label(p,book.Title.ToUpperInvariant(),30,60,565,69,48,Paper,1);
            ui.Icon(p,"star",36,143,34,Gold);
            ui.Label(p,book.stars+" de confianza     /     "+Meters(book.meters)+" recorridos",83,135,529,50,25,Gold,1);
            ui.Bar(p,35,202,562,12,Lime,out Image fill,Mid);
            Fill(fill,book.Rank==5?1:(book.stars%90f)/90f);
            ui.Label(p,"Historias   "+book.story+"/6       Pasajes   "+book.service+"       Perfectos   "+book.perfect,34,232,565,47,23,Soft);
            ui.Block(p,36,312,563,2,Mid);
            ui.Label(p,"TU PERSONAJE",35,328,390,44,25,Lime,1);
            for(int j=0;j<7;j++){
                int key=j;
                var box=ui.Block(p,31+82*j,390,76,89,j==book.character?Gold:Tile);
                ui.Face(box.transform,j,0,6,76);
                ui.Bind(box.rectTransform,()=>{book.character=key;ride.Outfit();OpenAlbum();},box);
            }
            ui.Label(p,"PINTURA DEL MICRO",35,508,474,45,25,Lime,1);
            for(int j=0;j<4;j++){
                int paint=j;
                bool available=book.stars>=j*80;
                int color=new[]{0x038b79,0xbc3440,0x2846a2,0x8729a7}[j];
                var b=ui.Button(p,"",33+143*j,566,134,101,available?color:Tile,Paper,()=>{
                    if(!available){Note("Conseguí "+paint*80+" de confianza para desbloquearla.");return;}
                    book.paint=paint;ride.Outfit();OpenAlbum();
                });
                ui.Icon(b,available?paint==book.paint?"check":"bus":"lock",47,13,38,available?Paper:Soft);
                ui.Center(b,available?Coats[j]:j*80+" pts",2,54,130,40,21,Paper);
            }
            var q=ui.Plate(Root,706,129,849,720);
            ui.Label(q,"POSTALES     "+book.Pages+" / 9",28,24,762,58,40,Paper,1);
            ui.Label(q,"Visitá cada lugar y usá P para guardar tu foto. La primera de cada sitio suma confianza y créditos.",31,91,776,74,23,Soft);
            for(int i=0;i<9;i++){
                int j=i;bool have=book.Stamped(i);
                var tile=ui.Block(q,28+i%3*266,193+i/3*142,254,130,have?0x135046:Tile);
                ui.Icon(tile.transform,have?"star":book.Visited(i)?"camera":"pin",20,17,36,have?Gold:Soft);
                ui.Label(tile.transform,have?"COLECCIÓN":book.Visited(i)?"VISITADA":"POR VISITAR",66,13,178,41,20,have?Lime:Soft,1);
                ui.Label(tile.transform,Sites[i].name.ToUpperInvariant(),19,64,221,53,26,Paper,1);
                ui.Bind(tile.rectTransform,()=>{Atlas();ChooseStop(j);},tile);
            }
            ui.Button(q,"VER EN EL MAPA",31,626,359,62,Tile,Paper,Atlas,"pin");
            ui.Button(q,"SEGUIR PASEANDO",405,626,411,62,Lime,InkBlue,Walk,"play");
            TopToast();
        }
        public void OpenPhoto(int site)
        {
            if(shutter)return;
            ride.Stop();ride.HideNavigation(true);
            photoSite=site;
            if(site>=0)street.Postcard(site);
            lensOrigin=eye.transform.position;
            photoYaw=eye.transform.eulerAngles.y;
            photoTilt=Mathf.DeltaAngle(0,eye.transform.eulerAngles.x);
            photoZoom=eye.fieldOfView;
            PageStart(Page.Photo);
            string place=site>=0?Sites[site].name:"Santa Cruz de la Sierra";
            var label=ui.Plate(Root,48,737,632,116,InkBlue,227);
            ui.Icon(label,"flag",22,24,55,Paper,44);
            ui.Label(label,place.ToUpperInvariant(),91,12,521,57,43,Paper,1);
            ui.Label(label,"SANTA CRUZ    /    BOLIVIA       ·       LÍNEA 24",93,67,512,39,22,Gold,1);
            ui.Icon(label,"strips",23,79,53,Lime,10);
            film=Rect(Root,"Visor",0,0,1600,900);
            ui.Button(film,"SALIR   P",48,42,193,60,InkBlue,Paper,Walk,"back");
            ui.Button(film,"GUARDAR FOTO",1203,779,349,72,Gold,InkBlue,SnapPhoto,"camera",29);
            var bar=ui.Plate(film,451,33,698,55);
            ui.Center(bar,"Arrastrá para encuadrar    /    Rueda para acercar    /    ESPACIO",12,0,674,54,21,Paper,0);
            TopToast();
        }
        void PhotoFrame(float dt)
        {
            if(shutter)return;
            var m=UnityEngine.InputSystem.Mouse.current;
            if(m==null)return;
            if(m.leftButton.isPressed||m.rightButton.isPressed){
                var d=m.delta.ReadValue();
                photoYaw+=d.x*.107f/ui.scale;
                photoTilt=Mathf.Clamp(photoTilt-d.y*.107f/ui.scale,-80,80);
            }
            var wheel=m.scroll.ReadValue().y;
            if(Mathf.Abs(wheel)>.01f)photoZoom=Mathf.Clamp(photoZoom-Mathf.Sign(wheel)*3,21,82);
            eye.fieldOfView=photoZoom;
            eye.transform.SetPositionAndRotation(lensOrigin,Quaternion.Euler(photoTilt,photoYaw,0));
        }
        public void SnapPhoto()
        {
            if(page!=Page.Photo||shutter)return;
            shutter=true;audioFx.Play(Cue.Snap);
            film.gameObject.SetActive(false);
            toast.gameObject.SetActive(false);
            StartCoroutine(Print(photoSite));
        }
        IEnumerator Print(int site)
        {
            yield return new WaitForEndOfFrame();
            string caption="Guardada en Postales";
            Texture2D image=null;
            bool ok=false;
            try{
                string path=Path.GetFullPath(Path.Combine(Application.dataPath,"..",sandbox?"Temp/SCZ/Postales":"Postales"));
                Directory.CreateDirectory(path);
                image=ScreenCapture.CaptureScreenshotAsTexture();
                string name="SCZ_"+(site<0?"Libre":(site+1).ToString("00"))+"_"+DateTime.Now.ToString("yyyyMMdd_HHmmss_fff")+".png";
                using(var file=new FileStream(Path.Combine(path,name),FileMode.CreateNew)){
                    byte[] png=image.EncodeToPNG();file.Write(png,0,png.Length);
                }
                ok=true;
            }
            catch(Exception ex){Debug.LogWarning(ex.Message);caption="No pude escribir en Postales. Verificá los permisos.";}
            finally {if(image)Destroy(image);}
            if(ok && site>=0 && !book.Stamped(site)){
                book.stamps|=1<<site;
                int bonus=book.Pages==9?120:10;
                Reward(bonus,15);
                caption="Postal "+book.Pages+" de 9    /    +15 confianza    /    +"+bonus+" créditos";
                audioFx.Play(Cue.Chime);
            }
            shutter=false;
            if(page==Page.Photo){film.gameObject.SetActive(true);Note(caption,3);}
        }
    }
}
