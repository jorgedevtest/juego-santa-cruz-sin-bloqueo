using System;
using System.IO;
using System.Collections;
using UnityEngine;
using UnityEditor;
using UnityEngine.UI;
using Object=UnityEngine.Object;

namespace SCZ.Editor
{
    // Las pruebas en Play se guardan en Temp. No se usa la partida del jugador.
    public static class PlayChecks
    {
        [MenuItem("SCZ/Probar en una partida temporal")]
        public static void Sandbox()
        {
            Setup.Open();
            SessionState.SetBool("SCZ.Test",true);
            EditorApplication.isPlaying=true;
        }

        public static void Shot(Game g,string name,int width=1120)
        {
            if(!g.sandbox || !Application.isPlaying)throw new InvalidOperationException("Usar Play temporal.");
            g.StartCoroutine(Grab(name,width));
        }
        static IEnumerator Grab(string name,int width)
        {
            yield return new WaitForEndOfFrame();
            var original=ScreenCapture.CaptureScreenshotAsTexture();
            int height=Mathf.RoundToInt(width*(float)original.height/original.width);
            var old=RenderTexture.active;
            var tmp=RenderTexture.GetTemporary(width,height,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Linear);
            var tex=new Texture2D(width,height,TextureFormat.RGB24,false);
            try{
                Graphics.Blit(original,tmp);
                RenderTexture.active=tmp;
                tex.ReadPixels(new Rect(0,0,width,height),0,0);
                tex.Apply();
                var dir=Path.GetFullPath(Path.Combine(Application.dataPath,"../Temp/SCZ"));
                Directory.CreateDirectory(dir);
                File.WriteAllBytes(Path.Combine(dir,Path.GetFileName(name)+".png"),tex.EncodeToPNG());
            } finally{
                RenderTexture.active=old;
                RenderTexture.ReleaseTemporary(tmp);
                Object.Destroy(original);Object.Destroy(tex);
            }
        }
        public static string Inspect(Game g)
        {
            var errors="";
            foreach(var t in g.GetComponentsInChildren<Text>())
                if(t.text.Length>0 && t.cachedTextGenerator.characterCountVisible<t.text.Length-1)errors+=t.text+" / ";
            return g.page+" | "+Screen.width+"x"+Screen.height+" | "+Time.frameCount+" | "+(g.clash?.Time??0)+" | "+errors;
        }
        public static void Tour(Game g)
        {
            if(!g.sandbox || !Application.isPlaying)throw new InvalidOperationException();
            g.StartCoroutine(Locations(g));
        }
        static IEnumerator Locations(Game g)
        {
            g.player.Start(89824);
            g.player.Begin(4);
            g.ShowMap();
            yield return new WaitForSecondsRealtime(.4f);
            yield return Grab("mapa7",1056);
            for(int j=0;j<9;j++)
            {
                g.player.Begin(j==8?3:0);
                g.player.order[0]=j;
                g.Prepare(0);
                yield return new WaitForSecondsRealtime(.22f);
                yield return Grab("sitio"+j,672);
                g.Ready();
                yield return new WaitForSecondsRealtime(.83f);
                yield return Grab("plano"+j,672);
            }
            g.Restart();g.ShowMap();g.Prepare(0);g.Ready();g.Together();
            yield return new WaitForSecondsRealtime(3.5f);
            g.ChangeAngle();g.Skill(2);
            yield return new WaitForSecondsRealtime(.52f);
            yield return Grab("calle",1168);
            yield return new WaitForSecondsRealtime(2.1f);
            yield return Grab("calle2",1040);
            g.ChangeAngle(); yield return new WaitForSecondsRealtime(.55f);
            yield return Grab("tactica",1088);
            Debug.Log("SCZ recorrido OK");
        }

        public static void Sequence(Game g)
        {
            if(!g.sandbox || !Application.isPlaying)throw new InvalidOperationException("Usar Play temporal.");
            g.StartCoroutine(Scenes(g));
        }
        static IEnumerator Scenes(Game g)
        {
            void Assert(bool ok,string label){if(!ok)throw new Exception("SCZ Play: "+label);}
            var frame=new WaitForSecondsRealtime(.22f);
            g.Home();yield return frame;
            yield return Grab("inicio",1280);
            g.Restart();yield return new WaitForSecondsRealtime(1.4f);
            Assert(g.page==Page.Intro,"radio");
            yield return Grab("boletin",1024);
            g.ShowMap();yield return frame;
            Assert(g.page==Page.Map && g.player.order[0]==0,"mapa");
            yield return Grab("mapa",1120);
            g.Prepare(0);yield return new WaitForSecondsRealtime(1.35f);
            yield return Grab("preparar",1120);
            g.Ready();yield return new WaitForSecondsRealtime(.94f);
            Assert(!g.clash.started && g.clash.Time==0,"preparación");
            yield return Grab("salida",1120);
            g.Field(new Vector2(-7,0));yield return frame;
            Assert(g.clash.started && g.clash.active==5,"grupo 1");
            g.Field(new Vector2(-9,3));yield return frame;
            g.Field(new Vector2(-9,-3));yield return frame;
            Assert(g.clash.active==13,"tres grupos");
            while(g.clash.Time<4.6f&&!g.clash.over)yield return null;
            g.Skill(2);yield return frame;
            yield return Grab("accion",1280);
            while(g.clash.Time<8&&!g.clash.over)yield return null;
            g.Skill(0);yield return frame;
            while(g.clash.Time<11&&!g.clash.over)yield return null;
            g.Skill(1);
            yield return Grab("pelea",1120);
            while(!g.clash.over && g.clash.Time<75)yield return null;
            Assert(g.clash.won,"victoria");
            yield return new WaitForSecondsRealtime(2.05f);
            yield return Grab("micro",1120);
            yield return new WaitForSecondsRealtime(2.25f);
            Assert(g.page==Page.Result && g.player.Count==1 && g.player.credits>140,"resultado");
            yield return Grab("resultado",1024);
            g.Store(Page.Result,3);yield return frame;
            yield return Grab("tienda",1120);
            g.ShowMap();yield return frame;
            yield return Grab("progreso",1024);
            Debug.Log("SCZ Play OK | "+g.player.wins+" victoria | "+g.player.score+" puntos | "+g.player.credits+" créditos");
        }
    }
}
