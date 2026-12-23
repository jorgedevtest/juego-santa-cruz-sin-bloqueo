using System.Collections.Generic;
using UnityEngine;
using V=UnityEngine.Vector3;
using P=UnityEngine.Vector2;
using static SCZ.Roads;

namespace SCZ
{
    public sealed partial class District
    {
        const int Chunk=112;
        readonly Dictionary<Vector2Int,List<int>> treeCells=new();
        readonly Dictionary<Vector2Int,Transform> tiles=new();
        Vector2Int currentTile;
        bool loaded;
        P lastEye;
        static Vector2Int Cell(P pos)=>new(Mathf.FloorToInt(pos.x/Chunk),Mathf.FloorToInt(pos.y/Chunk));
        public void BeginWalk(bool evening)
        {
            if(set){set.gameObject.SetActive(false);Object.Destroy(set.gameObject);}
            location=3;night=evening;
            set=Kit.Node(root,"Ruta vecinal");
            SetMap(false);
            if(treeCells.Count==0)
            {
                for(int i=0;i<data.trees.Length;i++){
                    var p=data.trees[i];
                    var key=Cell(new P(p.x,p.z));
                    if(!treeCells.TryGetValue(key,out var list))treeCells.Add(key,list=new List<int>());
                    list.Add(i);
                }
            }
            tiles.Clear();loaded=false;lastEye=P.positiveInfinity;
            kit.Piece(set,"Horizonte de la ruta",b=>{
                b.Box(new V(0,-1.88f,0),new V(5400,3,5400),0x759567);
            });
            Hour(evening);
        }
        public void Hour(bool evening)
        {
            night=evening;
            sky.gameObject.SetActive(!night);
            Shader.SetGlobalVector("_SczWeather",new Vector4(night?182:244,night?1:0,0,1));
            Shader.SetGlobalColor("_SczHorizon",night?new Color(.09f,.074f,.21f):new Color(.99f,.776f,.562f));
            Shader.SetGlobalVector("_SczCut",Vector4.zero);
            sun.transform.rotation=Quaternion.Euler(night?55:48,night?145:-32,0);
        }
        public void LoadAround(P pos,bool force=false)
        {
            sky.position=World(pos);
            if(force || (pos-lastEye).sqrMagnitude>22*22)
            {
                lastEye=pos;
                foreach(var m in cityMeshes)m.enabled=m.bounds.SqrDistance(World(pos))<318*318;
            }
            var key=Cell(pos);
            if(loaded && key==currentTile)return;
            loaded=true;currentTile=key;
            foreach(var entry in tiles)
            {
                var diff=entry.Key-key;
                entry.Value.gameObject.SetActive(Mathf.Abs(diff.x)<=1 && Mathf.Abs(diff.y)<=1);
            }
            // Sólo nueve grupos de árboles activos aun atravesando la ciudad completa.
            for(int j=-1;j<=1;j++)for(int k=-1;k<=1;k++)
            {
                var cell=new Vector2Int(key.x+j,key.y+k);
                if(tiles.ContainsKey(cell)||!treeCells.TryGetValue(cell,out var ids))continue;
                tiles[cell]=kit.Piece(set,"Arboleda "+cell.x+"_"+cell.y,b=>{
                    foreach(int i in ids)
                    {
                        var t=data.trees[i];
                        Street.Tree(b,t,t.w,data.species[i],i);
                    }
                });
            }
        }
        public void Follow(P pos,float floor,float heading,float rise,float distance,float fov,bool driver)
        {
            LoadAround(pos);
            V target=World(pos,floor+(driver?1.88f:1.33f));
            var q=Quaternion.Euler(rise,heading,0);
            var at=target-q*V.forward*distance;
            at.y=Mathf.Max(1.13f,at.y);
            eye.fieldOfView=fov;eye.farClipPlane=335;
            eye.transform.SetPositionAndRotation(at,q);
            Shader.SetGlobalVector("_SczFollow",new Vector4(target.x,target.y,target.z,driver?4.3f:1.9f));
        }
        public void Postcard(int site)
        {
            var from=Chronicle.Photo[site];
            var focus=Chronicle.Look[site];
            LoadAround(new P(from.x,from.z),true);
            eye.fieldOfView=site==3?56:site==0?52:59;
            eye.transform.SetPositionAndRotation(from,Quaternion.LookRotation(focus-from));
            Shader.SetGlobalVector("_SczFollow",Vector4.zero);
        }
    }
}
