using UnityEngine;
using UnityEngine.UI;
using P=UnityEngine.Vector2;
using static SCZ.Brush;
using static SCZ.Board;
using static SCZ.Roads;

namespace SCZ
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class RouteInk : MaskableGraphic
    {
        public Journey car;
        public P origin;
        public float span;
        public bool mini;
        VertexHelper vh;
        float size;
        public P Project(P point)=>(point-origin)*(rectTransform.rect.width/span);
        void Triangle(P a,P b,P c,Color32 color)
        {
            int j=vh.currentVertCount;
            vh.AddVert(a,color,P.zero);vh.AddVert(b,color,P.zero);vh.AddVert(c,color,P.zero);
            vh.AddTriangle(j,j+1,j+2);
        }
        void Disk(P p,float r,int c)
        {
            var last=p+new P(r,0);
            for(int i=1;i<=16;i++){
                var next=p+Forward(90-i*22.5f)*r;
                Triangle(p,last,next,Ink(c));last=next;
            }
        }
        void Stroke(P a,P b,float w,int c)
        {
            var v=Right((b-a).normalized)*w;
            Triangle(a+v,a-v,b+v,Ink(c));Triangle(b+v,a-v,b-v,Ink(c));
        }
        protected override void OnPopulateMesh(VertexHelper helper)
        {
            vh=helper;vh.Clear();
            if(car==null||span<=0)return;
            size=rectTransform.rect.width;
            P center=new(size*.5f,-size*.5f);
            P p=center+Project(car.pos);
            float radius=size*.5f;
            for(int pass=0;pass<2;pass++)
            {
                P a=p;
                for(int i=car.point;i<car.path.Count;i++){
                    var b=center+Project(car.path[i]);
                    if((b-a).sqrMagnitude<.01f)continue;
                    if(!mini||Mathf.Max(Mathf.Abs(b.x-center.x),Mathf.Abs(b.y-center.y))<radius+14)
                        Stroke(a,b,pass==0?4.4f:2.52f,pass==0?InkBlue:Lime);
                    a=b;
                }
            }
            if(mini)for(int i=0;i<9;i++){
                P v=Project(car.stops[i]);
                if(Mathf.Max(Mathf.Abs(v.x),Mathf.Abs(v.y))<radius-9){
                    Disk(center+v,7,InkBlue); Disk(center+v,4,car.book.Stamped(i)?Lime:Paper);
                }
            }
            P marker=Project(car.goal);
            float depth=Mathf.Max(Mathf.Abs(marker.x),Mathf.Abs(marker.y));
            if(depth>radius-12)marker*=((radius-12)/depth);
            Disk(center+marker,10,InkBlue);Disk(center+marker,7,Gold);
            P dir=Forward(car.heading),side=Right(dir);
            for(int j=0;j<2;j++)
            {
                float r=j==0?17:12;
                var col=Ink(j==0?InkBlue:Paper);
                Triangle(p+dir*r,p+side*r*.75f-dir*r*.67f,p-dir*.19f*r,col);
                Triangle(p+dir*r,p-dir*.19f*r,p-side*r*.75f-dir*r*.67f,col);
            }
        }
    }
}
