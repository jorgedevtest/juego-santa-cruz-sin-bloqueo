using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using V = UnityEngine.Vector3;

namespace SCZ
{
    // Taller de piezas facetadas con color por vértice. Una malla por articulación.
    public sealed class Brush
    {
        readonly List<V> v=new(512);
        readonly List<Color32> colors=new(512);
        readonly List<int> t=new(1536);
        public static Color32 Ink(int c,byte alpha=255)=>new((byte)(c>>16),(byte)(c>>8),(byte)c,alpha);
        public static int Shade(int c,float f)
        {
            var col=Ink(c);
            return (Mathf.Min(255,(int)(col.r*f))<<16)+(Mathf.Min(255,(int)(col.g*f))<<8)+Mathf.Min(255,(int)(col.b*f));
        }
        void Pt(V p,int c){v.Add(p);colors.Add(Ink(c));}
        void Face(int a,int b,int c){t.Add(a);t.Add(b);t.Add(c);}
        public void Tri(V a,V b,V c,int col)
        {
            int i=v.Count;Pt(a,col);Pt(b,col);Pt(c,col);Face(i,i+1,i+2);
        }
        public void Quad(V a,V b,V c,V d,int col)
        {
            int i=v.Count;Pt(a,col);Pt(b,col);Pt(c,col);Pt(d,col);
            Face(i,i+1,i+2);Face(i,i+2,i+3);
        }
        void Bands(int start,int sides,int rows)
        {
            for(int row=1;row<rows;row++)
            {
                int first=start+(row-1)*sides;
                for(int j=0;j<sides;j++){
                    int a=first+j,b=first+(j+1)%sides;
                    Face(a,a+sides,b);Face(b,a+sides,b+sides);
                }
            }
            int end=start+(rows-1)*sides;
            for(int j=2;j<sides;j++){Face(start,start+j-1,start+j);Face(end,end+j,end+j-1);}
        }
        // Cada anillo tiene altura y radios horizontal y longitudinal.
        public void Profile(V origin,int color,int sides,params V[] rings)
        {
            int offset=v.Count;
            foreach(var r in rings) for(int j=0;j<sides;j++)
            {
                float a=j*2*Mathf.PI/sides;
                Pt(origin+new V(r.y*Mathf.Cos(a),r.x,r.z*Mathf.Sin(a)),color);
            }
            Bands(offset,sides,rings.Length);
        }
        public void Box(V p,V size,int c,float bevel=0,Quaternion q=default)
        {
            if(q==default) q=Quaternion.identity;
            var r=size*.5f;
            float b=Mathf.Min(bevel,Mathf.Min(r.x,Mathf.Min(r.y,r.z))*.88f);
            int offset=v.Count;
            if(b<.001f)
            {
                for(int i=-1;i<=1;i+=2){
                    Pt(p+q*new V(-r.x,i*r.y,-r.z),c);Pt(p+q*new V(r.x,i*r.y,-r.z),c);
                    Pt(p+q*new V(r.x,i*r.y,r.z),c);Pt(p+q*new V(-r.x,i*r.y,r.z),c);
                }
                Bands(offset,4,2);
                return;
            }
            for(int k=0;k<4;k++)
            {
                float d=k==0||k==3?b*.78f:0;
                float x=r.x-d,z=r.z-d,y=k==0?-r.y:k==1?-r.y+b:k==2?r.y-b:r.y;
                float cut=b-d;
                Pt(p+q*new V(-x+cut,y,-z),c); Pt(p+q*new V(x-cut,y,-z),c);
                Pt(p+q*new V(x,y,-z+cut),c); Pt(p+q*new V(x,y,z-cut),c);
                Pt(p+q*new V(x-cut,y,z),c); Pt(p+q*new V(-x+cut,y,z),c);
                Pt(p+q*new V(-x,y,z-cut),c); Pt(p+q*new V(-x,y,-z+cut),c);
            }
            Bands(offset,8,4);
        }
        public void Ball(V center,V radii,int color,int sides=9,int stacks=5)
        {
            int offset=v.Count;
            for(int k=0;k<stacks;k++)
            {
                float a=(k+.45f)*Mathf.PI/(stacks-.1f);
                float f=Mathf.Sin(a);
                for(int j=0;j<sides;j++)
                {
                    float az=(j+.5f*(k%2))*Mathf.PI*2/sides;
                    Pt(center+new V(Mathf.Cos(az)*radii.x*f,-Mathf.Cos(a)*radii.y,Mathf.Sin(az)*radii.z*f),color);
                }
            }
            Bands(offset,sides,stacks);
        }
        public void Tube(V a,V b,float bottom,float top,int color,int sides=8)
        {
            int offset=v.Count;
            var dir=Quaternion.FromToRotation(V.up,b-a);
            for(int k=0;k<2;k++)
                for(int j=0;j<sides;j++)
                {
                    float t=j*Mathf.PI*2/sides;
                    Pt((k==0?a:b)+dir*new V(Mathf.Cos(t),0,Mathf.Sin(t))*(k==0?bottom:top),color);
                }
            Bands(offset,sides,2);
        }
        public void Arc(V p,float r,float width,int color,float a=0,float b=360,int n=50)
        {
            for(int j=0;j<n;j++){
                float angle=Mathf.Lerp(a,b,j/(float)n)*Mathf.Deg2Rad;
                float next=Mathf.Lerp(a,b,(j+1)/(float)n)*Mathf.Deg2Rad;
                V u=new(Mathf.Cos(angle),0,Mathf.Sin(angle)),w=new(Mathf.Cos(next),0,Mathf.Sin(next));
                Quad(p+u*r,p+w*r,p+w*(r-width),p+u*(r-width),color);
            }
        }
        public Mesh Create(string name)
        {
            var result = new Mesh {name=name,indexFormat=v.Count>65534?IndexFormat.UInt32:IndexFormat.UInt16};
            result.SetVertices(v); result.SetColors(colors);result.SetTriangles(t,0,true);
            result.UploadMeshData(true);
            return result;
        }
    }

    public sealed class Kit : IDisposable
    {
        readonly Dictionary<string,Mesh> cache=new();
        public readonly Material matte,lit;
        public Kit(Shader shader)
        {
            matte=new Material(shader){name="Personajes",enableInstancing=true};
            lit=new Material(shader){name="Señales",enableInstancing=true};
            lit.SetFloat("_Glow",1);
        }

        public static Transform Node(Transform parent,string name,V p=default)
        {
            var tr=new GameObject(name).transform;
            tr.SetParent(parent,false);tr.localPosition=p;
            return tr;
        }
        public Transform Piece(Transform parent,string key,Action<Brush> model,V p=default,bool bright=false)
        {
            if(!cache.TryGetValue(key,out var mesh))
            {
                var brush=new Brush(); model(brush);
                mesh=brush.Create(key);cache.Add(key,mesh);
            }
            var tr=Node(parent,key,p);
            tr.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            var r=tr.gameObject.AddComponent<MeshRenderer>();
            r.sharedMaterial=bright?lit:matte;
            r.lightProbeUsage=LightProbeUsage.Off; r.reflectionProbeUsage=ReflectionProbeUsage.Off;
            r.shadowCastingMode=bright?ShadowCastingMode.Off:ShadowCastingMode.On;
            r.receiveShadows=!bright;
            return tr;
        }
        public void Dispose(){
            foreach(var m in cache.Values) UnityEngine.Object.Destroy(m);
            UnityEngine.Object.Destroy(matte);UnityEngine.Object.Destroy(lit);
        }
    }
}
