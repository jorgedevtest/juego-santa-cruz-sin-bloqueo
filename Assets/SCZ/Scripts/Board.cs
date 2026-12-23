using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using V=UnityEngine.Vector2;
using static SCZ.Brush;
using Object=UnityEngine.Object;

namespace SCZ
{
    public sealed class Board
    {
        public const int InkBlue=0x0b1a2b, Panel=0x11273a, Tile=0x1d394e, Mid=0x315267, Paper=0xfff9eb,
            Soft=0xb1c8d0, Lime=0x26f3aa, Gold=0xffcb39, Hot=0xff5762;
        public readonly Font normal, title, display;
        public readonly RectTransform root;
        readonly Canvas canvas;
        readonly Sprite rounded;
        readonly List<Hit> hits=new();
        Hit under, down;
        public RenderTexture portraits;
        public float scale=>canvas.scaleFactor;
        public V offset=>new((Screen.width/scale-1600)*.5f,(Screen.height/scale-900)*.5f);
        public Action Click;
        public sealed class Hit
        {
            public RectTransform tr;
            public Image paint;
            public Color32 normal,hover;
            public Action press;
        }
        public Board(Transform parent,Font normal,Font title,Font display)
        {
            this.normal=normal;this.title=title;this.display=display;
            var go=new GameObject("Interfaz",typeof(RectTransform),typeof(Canvas));
            go.transform.SetParent(parent,false);
            canvas=go.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder=8;
            root=Rect(go.transform,"Pantalla",0,0,1600,900);
            root.pivot=root.anchorMin=root.anchorMax=new V(.5f,.5f);
            Scale();
            var t=new Texture2D(40,40,TextureFormat.RGBA32,false){name="Esquinas SCZ",wrapMode=TextureWrapMode.Clamp};
            for(int y=0;y<40;y++)for(int x=0;x<40;x++){
                float a=Mathf.Max(Mathf.Abs(x-19.5f)-6,0),b=Mathf.Max(Mathf.Abs(y-19.5f)-6,0);
                t.SetPixel(x,y,new Color(1,1,1,Mathf.Clamp01(14-Mathf.Sqrt(a*a+b*b))));
            }
            t.Apply(false,true);
            rounded=Sprite.Create(t,new Rect(0,0,40,40),new V(.5f,.5f),100,0,SpriteMeshType.FullRect,new Vector4(17,17,17,17));
        }
        public void Dispose()
        {
            Object.Destroy(rounded.texture);Object.Destroy(rounded);
            if(portraits){ portraits.Release();Object.Destroy(portraits); }
        }
        public void Scale(){float s=Mathf.Min(Screen.width/1600f,Screen.height/900f); if(s>0)canvas.scaleFactor=s;}
        public void Clear()
        {
            hits.Clear();under=down=null;
            for(int i=root.childCount-1;i>=0;i--){
                var c=root.GetChild(i).gameObject;c.SetActive(false);Object.Destroy(c);
            }
        }
        public V Logical(V pos)=>new(pos.x/scale-offset.x,(Screen.height-pos.y)/scale-offset.y);
        public V FromWorld(Camera cam,Vector3 point)=>Logical(cam.WorldToScreenPoint(point));
        public static void Move(RectTransform tr,float x,float y)=>tr.anchoredPosition=new V(x,-y);
        public static RectTransform Rect(Transform p,string name,float x,float y,float w,float h)
        {
            var t=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();
            t.SetParent(p,false);
            t.anchorMin=t.anchorMax=t.pivot=new V(0,1);
            Move(t,x,y);t.sizeDelta=new V(w,h);
            return t;
        }

        public Image Block(Transform p,float x,float y,float w,float h,int c,byte a=255,bool round=true)
        {
            var im=Rect(p,"Placa",x,y,w,h).gameObject.AddComponent<Image>();
            im.color=Ink(c,a);im.raycastTarget=false;
            if(round){im.sprite=rounded;im.type=Image.Type.Sliced;}
            return im;
        }
        public RectTransform Plate(Transform p,float x,float y,float w,float h,int c=Panel,byte a=245)
        {
            var holder=Rect(p,"Panel",x,y,w,h);
            Block(holder,0,6,w,h,0x03121b,125);
            Block(holder,0,0,w,h,c,a);
            return holder;
        }
        public Sign Icon(Transform p,string name,float x,float y,float size,int col,float height=0,byte a=255)
        {
            var s=Rect(p,name,x,y,size,height==0?size:height).gameObject.AddComponent<Sign>();
            s.symbol=name;s.color=Ink(col,a);s.raycastTarget=false; return s;
        }
        public Text Label(Transform p,string text,float x,float y,float w,float h,int size,
            int color=Paper,int style=0,TextAnchor align=TextAnchor.MiddleLeft,bool fit=true)
        {
            var txt=Rect(p,text.Length>36?"Texto":text,x,y,w,h).gameObject.AddComponent<Text>();
            txt.raycastTarget=false;
            txt.font=style==0?normal:style==1?title:display;
            txt.fontSize=size;txt.alignment=align;txt.color=Ink(color);
            txt.supportRichText=false;
            if(fit){
                txt.resizeTextForBestFit=true;
                txt.resizeTextMinSize=Mathf.Max(9,(int)(size*.52f));txt.resizeTextMaxSize=size;
                txt.horizontalOverflow=HorizontalWrapMode.Wrap;
            }
            else txt.horizontalOverflow=HorizontalWrapMode.Wrap;
            txt.verticalOverflow=VerticalWrapMode.Truncate;
            txt.text=text;
            return txt;
        }
        public Text Center(Transform p,string s,float x,float y,float w,float h,int sz,int c=Paper,int style=1)
            =>Label(p,s,x,y,w,h,sz,c,style,TextAnchor.MiddleCenter);
        public void Face(Transform parent,int id,float x,float y,float size)
        {
            var pic=Rect(parent,"Retrato",x,y,size,size).gameObject.AddComponent<RawImage>();
            pic.texture=portraits;pic.uvRect=new Rect(id/8f,0,1/8f,1);
            pic.raycastTarget=false;
        }
        public void Bind(RectTransform tr,Action fn,Image paint=null)
        {
            if(fn==null)return;
            var hit=new Hit{tr=tr,press=fn,paint=paint};
            if(paint){
                hit.normal=paint.color; var tint=Color.Lerp(paint.color,Color.white,.17f);
                tint.a=paint.color.a; hit.hover=tint;
            }
            hits.Add(hit);
        }
        public RectTransform Button(Transform p,string text,float x,float y,float w,float h,int bg,int fg,Action fn,
            string symbol=null,int size=27,bool raised=true)
        {
            if(raised)Block(p,x,y+5,w,h,Shade(bg,.53f));
            var im=Block(p,x,y,w,h,bg);
            var tr=im.rectTransform; tr.name="Botón "+text;
            float padding=0;
            if(symbol!=null){
                float a=Mathf.Min(34,h*.56f);
                Icon(tr,symbol,text.Length==0?(w-a)*.5f:Mathf.Min(23,w*.085f),(h-a)*.5f,a,fg);
                padding=a+9;
            }
            if(text.Length>0)Center(tr,text,9+padding,0,w-18-padding,h,size,fg);
            Bind(tr,fn,im);return tr;
        }
        public void Bar(Transform p,float x,float y,float w,float h,int col,out Image fill,int background=InkBlue)
        {
            var track=Block(p,x,y,w,h,background);
            fill=Block(track.transform,0,0,w,h,col);
        }
        public static void Fill(Image fill,float value)
        {
            var r=fill.rectTransform;
            r.sizeDelta=new V(((RectTransform)r.parent).rect.width*Mathf.Clamp01(value),r.sizeDelta.y);
        }
        public bool Pointer(V screen,bool press,bool release)
        {
            Hit hit=null;
            for(int i=hits.Count-1;i>=0;i--)
            {
                var v=hits[i];
                if(v.tr && v.tr.gameObject.activeInHierarchy && RectTransformUtility.RectangleContainsScreenPoint(v.tr,screen)){
                    hit=v;break;
                }
            }
            if(under!=hit)
            {
                if(under!=null && under.paint)under.paint.color=under.normal;
                under=hit;
                if(under!=null && under.paint)under.paint.color=under.hover;
            }
            if(press) down=hit;
            bool over=hit!=null || down!=null;
            if(release)
            {
                bool run=down!=null && hit==down; down=null;
                if(run){Click?.Invoke();hit.press();}
            }
            return over;
        }
    }
}
