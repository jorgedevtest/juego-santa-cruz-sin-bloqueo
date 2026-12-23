using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using UnityEngine;
using P=UnityEngine.Vector2;
using V=UnityEngine.Vector3;

namespace SCZ
{
    /// <summary>Calzadas y pasos de la v002. Un metro en el juego equivale a un metro del SHP.</summary>
    public sealed class Roads : IDisposable
    {
        public readonly P[] nodes;
        public readonly float[] widths;
        public readonly int[][] next;
        readonly int x,z,n;
        readonly byte[] cell;
        readonly int[] parent;
        readonly float[] distance;
        readonly SortedSet<(float,int)> frontier=new();
        public Texture2D atlas {get;private set;}
        public P UV(P at)=>new((at.x-x+.5f)/n,(at.y-z+.5f)/n);
        public Rect Window(P at,float span)
        {
            var q=UV(at);float w=span/n;
            return new Rect(q.x-w*.5f,q.y-w*.5f,w,w);
        }
        public Roads(byte[] raw,bool makeMap=true)
        {
            using var file=new BinaryReader(new GZipStream(new MemoryStream(raw),CompressionMode.Decompress));
            if(file.ReadInt32()!=0x31444552)throw new InvalidDataException("Red vecinal incompatible.");
            x=file.ReadInt32();z=file.ReadInt32();n=file.ReadInt32();
            int count=file.ReadInt32(),length=file.ReadInt32();
            var edges=new List<int>[count];
            next=new int[count][];nodes=new P[count];widths=new float[count];
            parent=new int[count];distance=new float[count];
            for(int i=0;i<count;i++)
            {
                nodes[i]=new P(file.ReadSingle(),file.ReadSingle());
                widths[i]=file.ReadSingle();
                edges[i]=new List<int>(3);
            }
            for(int i=0;i<length;i++)
            {
                int a=file.ReadInt32(),b=file.ReadInt32();
                edges[a].Add(b);edges[b].Add(a);
            }
            for(int i=0;i<count;i++)next[i]=edges[i].ToArray();
            cell=file.ReadBytes(n*n);
            if(cell.Length!=n*n)throw new InvalidDataException("Faltan calles.");
            if(makeMap)MakeMap();
        }
        public static Roads Load()=>new(Resources.Load<TextAsset>("RedVecinal").bytes);
        void MakeMap()
        {
            // La carta de navegación nace de la misma máscara que la colisión.
            int s=n/2;
            atlas=new Texture2D(s,s,TextureFormat.RGBA32,true){name="Plano de bolsillo",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear};
            var table=new Color32[]{Brush.Ink(0x142f42),Brush.Ink(0x1a6756),Brush.Ink(0x159dce),
                Brush.Ink(0x325569),Brush.Ink(0x506f81),Brush.Ink(0x7091a1),Brush.Ink(0x279677)};
            var pixels=new Color32[s*s];
            for(int row=0;row<s;row++)
            for(int col=0;col<s;col++){
                int j=2*(row*n+col);
                int a=Math.Max(Math.Max(cell[j],cell[j+1]),Math.Max(cell[j+n],cell[j+n+1]));
                pixels[row*s+col]=table[a];
            }
            atlas.SetPixels32(pixels);atlas.Apply(true,true);
        }
        public void Dispose(){if(atlas)UnityEngine.Object.Destroy(atlas);}
        public int Surface(P at)
        {
            int a=Mathf.RoundToInt(at.x)-x,b=Mathf.RoundToInt(at.y)-z;
            return (uint)a<n && (uint)b<n?cell[b*n+a]:0;
        }
        public static V World(P p,float h=0)=>new(p.x,h,p.y);
        public float Ground(P at)=>Surface(at) switch {6=>.229f,3=>.167f,_=>.033f};
        public V On(P at,float rise=0)=>World(at,Ground(at)+rise);
        public bool Clear(P at,bool drive)=>drive?Surface(at)==5:Surface(at)>=3;
        public bool Visible(P a,P b,bool drive)
        {
            int steps=Mathf.CeilToInt((a-b).magnitude*2);
            for(int i=1;i<steps;i++)
                if(!Clear(P.Lerp(a,b,(float)i/steps),drive))return false;
            return true;
        }
        public int Nearest(P p,bool line=false,bool drive=false)
        {
            int id=-1;
            float best=float.MaxValue;
            for(int i=0;i<nodes.Length;i++)
            {
                float d=(nodes[i]-p).sqrMagnitude;
                if(d>=best || (line && (d>85*85 || !Visible(p,nodes[i],drive))))continue;
                id=i;best=d;
            }
            return id;
        }
        public P Snap(P p)=>nodes[Nearest(p)];
        public P Direction(int i,int k=0)=>(nodes[next[i][k]]-nodes[i]).normalized;
        public static P Right(P dir)=>new(dir.y,-dir.x);
        public static P Forward(float degrees)=>new(Mathf.Sin(degrees*Mathf.Deg2Rad),Mathf.Cos(degrees*Mathf.Deg2Rad));
        public static float Yaw(P v)=>Mathf.Atan2(v.x,v.y)*Mathf.Rad2Deg;

        // A* métrico. No recalcula las rutas de tráfico cada fotograma.
        public float Path(int a,int b,List<P> result)
        {
            result.Clear();
            Array.Fill(distance,float.MaxValue);
            frontier.Clear();distance[a]=0;parent[a]=-1;
            frontier.Add(((nodes[b]-nodes[a]).magnitude,a));
            while(frontier.Count>0)
            {
                var head=frontier.Min;frontier.Remove(head);
                int i=head.Item2;
                if(i==b){
                    for(;i>=0;i=parent[i])result.Add(nodes[i]);
                    result.Reverse();return distance[b];
                }
                foreach(int k in next[i])
                {
                    float d=distance[i]+(nodes[k]-nodes[i]).magnitude;
                    if(d>=distance[k])continue;
                    float estimate=(nodes[k]-nodes[b]).magnitude;
                    if(distance[k]<float.MaxValue)frontier.Remove((distance[k]+estimate,k));
                    parent[k]=i;distance[k]=d;frontier.Add((d+estimate,k));
                }
            }
            throw new InvalidDataException("Ruta desconectada.");
        }
        // Dentro de la plaza se enlaza la senda con la red sin cruzar los canteros.
        public bool Join(P a,P b,bool drive,List<P> walk)
        {
            walk.Clear();
            if(Visible(a,b,drive)){walk.Add(b);return true;}
            if((a-b).sqrMagnitude>144*144)return false;
            const int side=289,mid=144;
            P o=new(Mathf.Round(a.x)-mid,Mathf.Round(a.y)-mid);
            int goal=(int)Mathf.Round(b.y-o.y)*side+(int)Mathf.Round(b.x-o.x);
            if(goal<0||goal>=side*side)return false;
            int center=mid*side+mid;
            var link=new int[side*side];var queue=new Queue<int>();
            queue.Enqueue(center);link[center]=-1;
            P Point(int i)=>o+new P(i%side,i/side);
            int[] steps={1,-1,side,-side,side+1,side-1,1-side,-side-1};
            while(queue.Count>0)
            {
                int i=queue.Dequeue();
                if(i==goal){
                    walk.Add(b);
                    P end=b;
                    for(;link[i]!=-1;i=link[i]){
                        if(!Visible(Point(link[i]),end,drive)){end=Point(i);walk.Add(end);}
                    }
                    walk.Reverse();return true;
                }
                if(i%side==0||i%side==side-1||i<side||i>=side*(side-1))continue;
                foreach(int d in steps)
                {
                    int k=i+d;
                    if(link[k]!=0 || !Clear(Point(k),drive))continue;
                    link[k]=i;queue.Enqueue(k);
                }
            }
            return false;
        }
        public bool Route(P from,P to,bool drive,List<P> result)
        {
            result.Clear();
            var aux=new List<P>();
            if((from-to).sqrMagnitude<98*98 && Join(from,to,drive,result))return true;
            int a=Nearest(from,true,drive);
            if(a<0)a=Nearest(from);
            int b=Nearest(to,true,drive);
            if(b<0)b=Nearest(to);
            if(!Join(from,nodes[a],drive,aux))return false;
            var main=new List<P>();Path(a,b,main);
            result.AddRange(aux);
            for(int i=1;i<main.Count;i++)result.Add(main[i]);
            if(!Join(nodes[b],to,drive,aux)){result.Clear();return false;}
            if((nodes[b]-to).sqrMagnitude>.01f)result.AddRange(aux);
            return true;
        }
    }
}
