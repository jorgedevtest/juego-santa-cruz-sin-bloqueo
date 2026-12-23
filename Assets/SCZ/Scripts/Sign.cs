using UnityEngine;
using UnityEngine.UI;
using V=UnityEngine.Vector2;
using static SCZ.Brush;

namespace SCZ
{
    // Pictogramas originales. El lienzo se escala sin usar caracteres de una fuente de iconos.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class Sign : MaskableGraphic
    {
        public string symbol;
        VertexHelper vh;
        float w,h;
        protected override void OnPopulateMesh(VertexHelper helper)
        {
            vh=helper; vh.Clear(); w=rectTransform.rect.width; h=rectTransform.rect.height;
            Color32 c=color;
            switch(symbol)
            {
                case "shade":
                    Fade(0,0,1,1,Ink(0x091928,248),Ink(0x091928,0)); break;
                case "curtain":
                    Quad(new(0,0),new(.94f,0),new(.76f,1),new(0,1),Ink(0x0d2133,247));
                    Quad(new(.947f,0),new(.964f,0),new(.784f,1),new(.767f,1),Ink(0x13edab,202));
                    Quad(new(.968f,0),new(1,0),new(.82f,1),new(.788f,1),Ink(0x112e3e,154));
                    for(int j=0;j<10;j++)Line(new(0,.62f+j*.037f),new(.83f-j*.008f,.27f+j*.037f),.003f,Ink(0x559198,18));
                    for(int j=0;j<14;j++)for(int i=0;i<7;i++)Dot(.05f+j*.04f,.9f+i*.025f,.003f,Ink(0x62dbc5,42),5);
                    break;
                case "strips":
                    for(int j=0;j<7;j++)Quad(new(.06f+j*.137f,0),new(.122f+j*.137f,0),new(.062f+j*.137f,1),new(j*.137f,1),c);
                    break;
                case "ticket":Quad(new(.045f,0),new(1,0),new(.955f,1),new(0,1),c);break;
                case "flag":
                    Box(.07f,.15f,.86f,.69f,Ink(0x00c286));Box(.07f,.38f,.86f,.23f,Ink(0xfff9eb));break;
                case "play":Tri(new(.23f,.067f),new(.92f,.5f),new(.23f,.933f),c);break;
                case "pause":Box(.19f,.105f,.221f,.79f,c);Box(.59f,.105f,.221f,.79f,c);break;
                case "arrow":case "back":
                    float d=symbol=="back"?-1:1;
                    Line(new(.5f-.39f*d,.5f),new(.5f+.37f*d,.5f),.134f,c);
                    foreach(int s in new[]{-1,1})Line(new(.5f+.356f*d,.5f),new(.5f-.004f*d,.5f+s*.36f),.14f,c);
                    break;
                case "check":Line(new(.13f,.47f),new(.39f,.74f),.168f,c);Line(new(.38f,.74f),new(.865f,.228f),.165f,c);break;
                case "close":Line(new(.19f,.19f),new(.81f,.81f),.155f,c);Line(new(.19f,.81f),new(.81f,.19f),.155f,c);break;
                case "plus":Box(.1f,.408f,.8f,.184f,c);Box(.408f,.1f,.184f,.8f,c);break;
                case "minus":Box(.1f,.408f,.8f,.184f,c);break;
                case "people":
                    foreach(var x in new[]{.19f,.81f,.5f}){
                        float r=x==.5f?.182f:.128f;
                        Dot(x,.48f-r,r,c,14);Dot(x,.802f,r*1.39f,c,16);Box(x-r*1.33f,.695f,r*2.66f,.174f,c);}
                    break;
                case "star":Star(.5f,.5f,.49f,.246f,c,5);break;
                case "coin":Dot(.5f,.54f,.46f,Ink(0xc77814));Dot(.5f,.46f,.45f,Ink(0xffd24c));Dot(.5f,.46f,.339f,Ink(0xf6a014));Star(.5f,.46f,.279f,.138f,Ink(0xffef88),5);break;
                case "gear":Star(.5f,.5f,.491f,.374f,c,9);Dot(.5f,.5f,.194f,Ink(0x10243a));break;
                case "time":Arc(.5f,.543f,.345f,.102f,0,360,c);Box(.43f,0,.14f,.195f,c);Box(.347f,.006f,.306f,.089f,c);
                    Line(new(.5f,.325f),new(.5f,.55f),.095f,c); Line(new(.5f,.54f),new(.68f,.63f),.089f,c);break;
                case "bolt":
                    Quad(new(.5f,.018f),new(.793f,.018f),new(.499f,.569f),new(.107f,.569f),c);
                    Quad(new(.46f,.404f),new(.893f,.404f),new(.29f,.993f),new(.342f,.903f),c); break;
                case "sound":case "mute":
                    Box(.075f,.336f,.23f,.33f,c);Quad(new(.24f,.343f),new(.525f,.118f),new(.525f,.882f),new(.24f,.657f),c);
                    if(symbol=="sound"){Arc(.51f,.5f,.212f,.069f,-57,57,c);Arc(.51f,.5f,.398f,.069f,-57,57,c);}
                    else{Line(new(.65f,.36f),new(.91f,.62f),.092f,c);Line(new(.65f,.62f),new(.91f,.36f),.092f,c);}
                    break;
                case "chart":Box(.1f,.568f,.198f,.334f,c);Box(.40f,.331f,.198f,.571f,c);Box(.70f,.077f,.198f,.825f,c);break;
                case "pin":
                    Tri(new(.188f,.557f),new(.812f,.557f),new(.5f,1),c);Dot(.5f,.371f,.366f,c);Dot(.5f,.366f,.143f,Ink(0x11263a));break;
                case "target":Arc(.5f,.5f,.336f,.088f,0,360,c);Box(.42f,.42f,.16f,.16f,c);
                    foreach(int s in new[]{-1,1}){Box(.46f,.399f+s*.393f,.08f,.201f,c);Box(.399f+s*.393f,.46f,.201f,.08f,c);}break;
                case "shield":Quad(new(.5f,.04f),new(.91f,.19f),new(.81f,.68f),new(.5f,.96f),c);
                    Quad(new(.5f,.04f),new(.09f,.19f),new(.19f,.68f),new(.5f,.96f),c);break;
                case "medal":
                    Quad(new(.27f,.52f),new(.52f,.58f),new(.36f,.996f),new(.14f,.84f),Ink(0xe43a31));
                    Quad(new(.5f,.49f),new(.74f,.51f),new(.86f,.84f),new(.64f,.996f),Ink(0xc32636));
                    Dot(.5f,.417f,.389f,Ink(0x102033));Dot(.5f,.406f,.36f,c);
                    Dot(.5f,.403f,.287f,Ink(0x182035,96));Star(.5f,.4f,.259f,.13f,c,5);break;
                case "camera":
                    Box(.04f,.245f,.66f,.535f,c);
                    Quad(new(.715f,.377f),new(.97f,.206f),new(.97f,.82f),new(.715f,.65f),c);
                    Dot(.355f,.51f,.172f,Ink(0x102239));Dot(.355f,.51f,.093f,c);break;
                case "bus":
                    Box(.145f,.127f,.71f,.688f,c);Box(.215f,.259f,.57f,.281f,Ink(0x102239));
                    foreach(float k in new[]{.283f,.717f}){Box(k-.08f,.76f,.16f,.159f,c);Dot(k,.67f,.069f,Ink(0x102239));}break;
                case "lock":Arc(.5f,.39f,.222f,.119f,172,368,c); Box(.151f,.385f,.698f,.5f,c);
                    Dot(.5f,.614f,.089f,Ink(0x1d3141));break;
                case "restart":Arc(.5f,.517f,.359f,.119f,-132,163,c);
                    Tri(new(.055f,.067f),new(.053f,.433f),new(.45f,.415f),c);break;
                case "radio":
                    Dot(.5f,.45f,.116f,c);Line(new(.5f,.493f),new(.5f,.885f),.086f,c);
                    foreach(float a in new[]{0,180})foreach(float r in new[]{.256f,.435f}) Arc(.5f,.45f,r,.074f,a-56,a+56,c);
                    break;
                case "dot":Dot(.5f,.5f,.49f,c);break;
                case "circle":Arc(.5f,.5f,.452f,.077f,0,360,c);break;
            }
        }
        void Vert(V a,Color32 c)=>vh.AddVert(new Vector3(a.x*w,-a.y*h,0),c,V.zero);
        void Tri(V a,V b,V d,Color32 c){int i=vh.currentVertCount;Vert(a,c);Vert(b,c);Vert(d,c);vh.AddTriangle(i,i+1,i+2);}
        void Quad(V a,V b,V d,V e,Color32 c){Tri(a,b,d,c);Tri(d,e,a,c);}
        void Box(float x,float y,float a,float b,Color32 c)=>Quad(new(x,y),new(x+a,y),new(x+a,y+b),new(x,y+b),c);
        void Fade(float x,float y,float a,float b,Color32 c,Color32 d){
            int i=vh.currentVertCount;Vert(new(x,y),c);Vert(new(x+a,y),d);Vert(new(x+a,y+b),d);Vert(new(x,y+b),c);
            vh.AddTriangle(i,i+1,i+2);vh.AddTriangle(i,i+2,i+3);}
        void Line(V a,V b,float width,Color32 c){V n=V.Perpendicular(b-a).normalized*width*.5f;Quad(a+n,b+n,b-n,a-n,c);}
        V Rad(float deg)=>new(Mathf.Cos(Mathf.Deg2Rad*deg),Mathf.Sin(Mathf.Deg2Rad*deg));
        void Arc(float x,float y,float r,float width,float start,float end,Color32 c)
        {
            V ctr=new(x,y);
            for(int i=0;i<36;i++){
                V a=Rad(Mathf.Lerp(start,end,i/36f)),b=Rad(Mathf.Lerp(start,end,(i+1)/36f));
                Quad(ctr+a*(r-width*.5f),ctr+a*(r+width*.5f),ctr+b*(r+width*.5f),ctr+b*(r-width*.5f),c);
            }
        }
        void Dot(float x,float y,float r,Color32 c,int n=30)
        {
            V ctr=new(x,y);
            for(int i=0;i<n;i++)Tri(ctr,ctr+Rad(i*360f/n)*r,ctr+Rad((i+1)*360f/n)*r,c);
        }
        void Star(float x,float y,float r,float r2,Color32 c,int n)
        {
            V ctr=new(x,y);
            for(int i=0;i<n;i++){
                V a=ctr+Rad(i*360f/n-90)*r;
                Tri(ctr,a,ctr+Rad((i+.5f)*360f/n-90)*r2,c);Tri(ctr,a,ctr+Rad((i-.5f)*360f/n-90)*r2,c);}
        }
    }
}
