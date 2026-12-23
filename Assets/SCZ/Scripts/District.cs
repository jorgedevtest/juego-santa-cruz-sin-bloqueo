using System;
using UnityEngine;
using UnityEngine.Rendering;
using V=UnityEngine.Vector3;

namespace SCZ
{
    public sealed partial class District
    {
        public readonly Camera eye;
        public readonly Kit kit;
        public readonly Transform root;
        readonly Transform prepared, sky, city;
        readonly CityData data;
        readonly Light sun;
        readonly MeshRenderer[] cityMeshes;
        readonly Transform[] rolling=new Transform[9];
        readonly Material originalSky;
        public Transform set, bus, barrier, marker, ribbons, team;
        public Transform[] snacks=new Transform[2];
        public Person[] trio;
        public int location=-1;
        public bool night, atlas;
        public float zoom=1, shake;
        public bool close;
        float blend, follow, pivotTime;
        public Vector2 pan;
        public Place Site=>Guide.Sites[location];

        public District(Transform parent,Kit kit,CityData data,Camera eye,Light sun,Transform city,Material horizon)
        {
            this.eye=eye;this.kit=kit;this.data=data;this.sun=sun;this.city=city;
            root=Kit.Node(parent,"Escenarios");
            cityMeshes=city.GetComponentsInChildren<MeshRenderer>(true);
            originalSky=RenderSettings.skybox;
            RenderSettings.skybox=horizon;
            RenderSettings.sun=sun;
            RenderSettings.fog=false;
            eye.backgroundColor=Brush.Ink(0x0f2638);
            // Un segundo nivel de detalle para la vista de ciudad.
            prepared=kit.Piece(root,"Copas · mapa",b=>{
                for(int i=0;i<data.trees.Length;i++){
                    var t=data.trees[i];
                    Street.Tree(b,t,t.w,data.species[i],i,true);
                }
            });
            prepared.GetComponent<MeshRenderer>().shadowCastingMode=ShadowCastingMode.Off;
            for(int i=0;i<rolling.Length;i++)
            {
                var m=kit.Piece(root,"Micro · mapa",b=>{
                    b.Box(new V(0,3,0),new V(24,6,8),0x12ffbc,1);
                    b.Box(new V(5,7,0),new V(6,3,8),0xfff3ae);
                },default,true);
                m.gameObject.SetActive(false);rolling[i]=m;
            }
            sky=kit.Piece(root,"Día · nubes",b=>{
                var rng=new System.Random(1421);
                for(int i=0;i<24;i++){
                    float a=i*.261799f;
                    V p=new V(Mathf.Sin(a)*112,12+rng.Next(9,42),Mathf.Cos(a)*112);
                    for(int k=0;k<5;k++)
                        b.Ball(p+new V((k-2)*6,k==2?3:0,0),new V(8,rng.Next(2,6),5),0xffefd9,8,4);
                }
            },default,true);
        }
        public void Dispose(){RenderSettings.skybox=originalSky;}
        public void SetMap(bool isMap)
        {
            atlas=isMap;
            prepared.gameObject.SetActive(isMap);
            if(set)set.gameObject.SetActive(!isMap);
            sky.gameObject.SetActive(!isMap && !night);
            if(!isMap)foreach(var m in rolling)m.gameObject.SetActive(false);
            eye.clearFlags=isMap?CameraClearFlags.SolidColor:CameraClearFlags.Skybox;
            eye.orthographic=isMap;
            eye.nearClipPlane=isMap?200:.14f;
            eye.farClipPlane=isMap?8200:450;
            sun.shadows=isMap?LightShadows.None:LightShadows.Soft;
            Shader.SetGlobalVector("_SczWeather",new Vector4(242,night && !isMap?1:0,isMap?1:0,1));
            Shader.SetGlobalColor("_SczHorizon",night && !isMap?new Color(.12f,.099f,.26f):new Color(1,.802f,.571f));
            var fwd=Site.rotation*V.forward;
            Shader.SetGlobalVector("_SczCut",isMap?Vector4.zero:new Vector4(Site.center.x,Site.center.z,fwd.x,fwd.z));
            Shader.SetGlobalVector("_SczFollow",Vector4.zero);
            foreach(var m in cityMeshes){
                var bounds=m.bounds;
                // En el mapa cada campanario ocuparía unos pocos píxeles.
                bool hidden=isMap && (m.name.StartsWith("Recovas") || m.name=="San Lorenzo" || m.name=="Cristo Redentor" ||
                    m.name=="Altar del Papa" || m.name.StartsWith("Señalización"));
                m.enabled=!hidden && (isMap || bounds.SqrDistance(Site.center)<420*420);
            }
        }
        public void Map(Profile p,float t,float scale,Vector2 slide)
        {
            eye.orthographicSize=2020*scale*Mathf.Max(1,1.77778f/eye.aspect);
            eye.transform.rotation=Quaternion.Euler(62,0,0);
            eye.transform.position=new V(145-2020*scale*.4196f+slide.x,0,-165+slide.y)-eye.transform.forward*4400;
            for(int i=0;i<rolling.Length;i++)
            {
                bool pass=i<p.Total && p.Done(i);
                rolling[i].gameObject.SetActive(pass);
                if(!pass)continue;
                var spot=Guide.Sites[p.order[i]];
                rolling[i].position=spot.At(Mathf.Repeat(t*51+i*30,110)-55,18,0);
                rolling[i].rotation=spot.rotation;
            }
        }

        public void PlaceSet(int index,bool isNight,bool welcome)
        {
            if(set){set.gameObject.SetActive(false);UnityEngine.Object.Destroy(set.gameObject);}
            location=index;night=isNight;shake=0;zoom=1;pan=Vector2.zero;
            close=false;blend=0;follow=0;pivotTime=0;
            var spot=Site;
            set=Kit.Node(root,spot.name,spot.center);
            set.localRotation=spot.rotation;
            sky.position=spot.center;
            SetMap(false);
            sun.transform.rotation=spot.rotation*Quaternion.Euler(49,-38,0);
            kit.Piece(set,"Árboles "+index,b=>{
                for(int i=0;i<data.trees.Length;i++){
                    var a=data.trees[i];
                    V pos=Quaternion.Inverse(spot.rotation)*((V)a-spot.center);
                    if(pos.sqrMagnitude>142*142 || pos.z<6 && Mathf.Abs(pos.x)<21 || pos.z<-11) continue;
                    Street.Tree(b,pos,a.w,data.species[i],i);
                }
                // Palmeras de marco y mobiliario escénico en las zonas sin arbolado.
                Street.Palm(b,new V(-14,0,8.8f),8,22);
                Street.Palm(b,new V(14.6f,0,7.8f),9.2f,15);
                if(index==0)
                {
                    Street.Palm(b,new V(-9.8f,0,15),10.8f,6);
                    Street.Palm(b,new V(9,0,16.5f),8.2f,4);
                }
                if(index==3)for(int k=-3;k<=3;k++)if(k!=0)Street.Palm(b,new V(k*6.1f,0,6.5f),7+(k%2),k+22);
                if(index==1||index==4)for(int j=-4;j<=4;j++)if(j!=0)
                    Street.Tree(b,new V(9*j,0,9+j%3),6+j%4,j==2?5:2,j+4);
            });
            if(index==0 || index>=5)
            {
                kit.Piece(set,"Silueta distante "+index,b=>{
                    var random=new System.Random(301+index);
                    // Remate escénico tras el borde del recorte GIS.
                    for(int j=-18;j<=18;j++)
                    {
                        float h=random.Next(7,31);
                        float z=107+random.Next(-12,21);
                        var p=new V(j*9,h*.5f,z);
                        b.Box(p,new V(8.9f,h,11),j%3==0?0xb0cacf:0xe3b392);
                        for(int k=1;k<h/3;k++)b.Box(new V(j*9,k*3,z-5.6f),new V(7,1,1),0x526785);
                    }
                });
            }
            if(index==0)
                kit.Piece(set,"Continuación norte",b=>{
                    b.Box(new V(0,-.5f,79),new V(300,.74f,100),0x778b67);
                    b.Box(new V(0,-.15f,81),new V(26,.18f,100),0x536372);
                    for(int j=-7;j<=7;j++) if(Mathf.Abs(j)>1)
                        Street.Tree(b,new V(j*9,0,54+j%4),7+j%3,j%4,12+j);
                });
            if(index!=3)
            {
                kit.Piece(set,"Mercadito",b=>Street.Stall(b,true),new V(-10,0,7.55f));
                kit.Piece(set,"Jugos",b=>Street.Stall(b,false),new V(10,0,7.75f));
            }
            kit.Piece(set,"Banderines",b=>Street.Flags(b,-13,13,7,4.3f));
            bus=kit.Piece(set,"Micro verde",Street.Bus,new V(-15.2f,0,-1.1f));
            if(welcome)
            {
                bus.localPosition=new V(3.58f,0,-5.9f);
                bus.localRotation=Quaternion.Euler(0,149,0);
                kit.Piece(set,"Palmera del título",b=>Street.Palm(b,V.zero,8.5f,18),new V(4.31f,0,-2.1f));
                kit.Piece(set,"Suelo de portada",b=>{
                    b.Box(new V(0,-.21f,-16),new V(29,.412f,12),0x586877);
                    for(int j=-8;j<=8;j++)b.Box(new V(j*1.5f,.041f,-12),new V(.93f,.018f,4.73f),0xfbecc9);
                });
                trio=new Person[3];
                team=Kit.Node(set,"La cuadrilla");
                for(int i=0;i<3;i++)
                {
                    int id=new[]{1,0,2}[i];
                    var a=trio[i]=new Person(kit,team,id,new[]{1,0,2}[i],false);
                    a.root.localPosition=new V(-3.32f+1.475f*i,.067f,i==1?-11.80f:-11.11f);
                    a.root.localRotation=Quaternion.Euler(0,184+9*i,0);
                    a.root.localScale=V.one*(i==1?1.32f:1.17f);
                }
                return;
            }

            kit.Piece(set,"Pista "+index,b=>Street.Paving(b,index));
            barrier=kit.Piece(set,"Bloqueo",Street.Barrier,new V(10.03f,0,0));
            kit.Piece(set,"Escombro Climb",Street.RubbleClimb,new V(Fight.RubbleClimbPos.x,0,Fight.RubbleClimbPos.y));
            kit.Piece(set,"Escombro Vault",Street.RubbleVault,new V(Fight.RubbleVaultPos.x,0,Fight.RubbleVaultPos.y));
            marker=kit.Piece(set,"Rueda de captura",Street.Zone,new V(Fight.Zone.x,.035f,0),true);
            ribbons=kit.Piece(set,"Zona de entrada",b=>{
                for(int j=0;j<10;j++) b.Box(new V(-6.4f,.055f,j-4.5f),new V(.117f,.018f,.61f),Person.Mint);
                for(int j=-1;j<=1;j++)for(int k=0;k<=1;k++)
                    foreach(int s in new[]{-1,1})
                        b.Box(new V(-10+k*.64f,.055f,j*3.09f+s*.318f),new V(.175f,.016f,.83f),Person.Mint,0,Quaternion.Euler(0,-s*35,0));
            },default,true);
            for(int j=0;j<2;j++){
                var p=Fight.Snacks[j];
                snacks[j]=kit.Piece(set,"Refresco",Street.Pack,new V(p.x,0,p.y));
                kit.Piece(snacks[j],"Anillo de energía",b=>b.Arc(V.zero,.73f,.054f,0x25fbbb,0,360,22),new V(0,.026f,0),true);
            }
        }

        void CameraAt(V at,float xTilt,float yaw,float fov)
        {
            eye.fieldOfView=fov;
            eye.transform.SetPositionAndRotation(set.TransformPoint(at),Site.rotation*Quaternion.Euler(xTilt,yaw,0));
        }
        public void Cover(float t)
        {
            float narrow=Mathf.Clamp01((1.72f-eye.aspect)*1.3f);
            CameraAt(new V(-4.47f+Mathf.Sin(t*.28f)*.085f,1.38f,-17.28f-1.8f*narrow),-14.6f,5,48+4*narrow);
            for(int i=0;i<trio.Length;i++)trio[i].Idle(t);
        }
        public void Fly(float elapsed)
        {
            float t=Mathf.SmoothStep(0,1,elapsed/7);
            V from=new(-25,27,-49),to=new(7,4,-23);
            V p=V.Lerp(from,to,t);
            V focus=new(-6,Mathf.Lerp(3,7,t),8);
            eye.fieldOfView=51;
            eye.transform.SetPositionAndRotation(set.TransformPoint(p),Site.rotation*Quaternion.LookRotation(focus-p));
        }
        public void BattleCamera(float elapsed,float delta,bool ready,bool victory,float end,bool movement,float actionX)
        {
            // La selección encuadra el monumento. La vista de calle sigue el centro de la pelea.
            bool plaza=location==3;
            float lift=plaza?16.5f:location==0?8:location==2?6:3;
            float introDist=plaza?64:location==0?37:location==2?49:31;
            float introTilt=plaza?1:location==0?4:location==2?35:14;
            if(ready)pivotTime=0;else pivotTime+=delta;
            float u=Mathf.SmoothStep(0,1,pivotTime/.73f);
            blend=Mathf.MoveTowards(blend,close&&!victory?1:0,delta*2.85f);
            float cine=Mathf.SmoothStep(0,1,blend);
            follow=Mathf.Lerp(follow,actionX,Mathf.Min(1,delta*3));
            float tilt=Mathf.Lerp(introTilt,Mathf.Lerp(43,14,cine),u);
            float distance=Mathf.Lerp(introDist,Mathf.Lerp(25.8f,16.8f,cine)*zoom,u)*Mathf.Max(1,1.77f/eye.aspect);
            float yaw=Mathf.Lerp(-11+Mathf.Sin(elapsed*.38f)*3,-3+13*cine,u);
            if(victory)
            {
                float f=Mathf.SmoothStep(0,1,end/2);
                tilt-=f*17;distance=Mathf.Lerp(distance,18.5f,f);yaw+=f*19;
                bus.localPosition=new V(Mathf.Lerp(-15.2f,18,Mathf.Clamp01((end-.4f)/3.65f)),0,-2.38f);
                barrier.localPosition=V.Lerp(new V(10,0,0),new V(10,-2.1f,0),Mathf.Clamp01(end*2));
            }
            var rot=Quaternion.Euler(tilt,yaw,0);
            var interest=V.Lerp(new V(-6.5f,lift,2.85f),
                new V(pan.x+cine*follow,Mathf.Lerp(.17f,1.63f,cine),pan.y-1.06f+1.5f*cine),u);
            if(victory)interest=V.Lerp(interest,new V(2,1.65f,0),Mathf.SmoothStep(0,1,end/.76f));
            shake=Mathf.Max(0,shake-delta*1.38f);
            if(movement && shake>0) interest+=new V(Mathf.Cos(elapsed*176),Mathf.Sin(elapsed*147),0)*shake;
            CameraAt(interest-rot*V.forward*distance,tilt,yaw,42);
        }
        public Vector2 Pick(Vector2 pixel)
        {
            var ray=eye.ScreenPointToRay(pixel);
            var ground=new Plane(V.up,Site.center);
            ground.Raycast(ray,out float d);
            V q=set.InverseTransformPoint(ray.GetPoint(d));
            return new Vector2(q.x,q.z);
        }
    }
}
