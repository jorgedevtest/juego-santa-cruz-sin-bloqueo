using UnityEngine;
using V=UnityEngine.Vector3;
using static SCZ.Brush;

namespace SCZ
{
    public static class Street
    {
        const int ink=0x132438, yellow=0xffb815, chalk=0xfff3d1, coral=0xf34335, mint=0x12e9a1;
        public static void Bus(Brush b)=>Bus(b,0x008d73,yellow);
        public static void Bus(Brush b,int green,int yellow)
        {
            b.Box(new(0,1.22f,0),new(6.24f,1.66f,2.25f),green,.16f);
            b.Box(new(0,2.09f,0),new(6.21f,1.38f,2.215f),yellow,.22f);
            b.Box(new(0,2.8f,0),new(6.23f,.245f,2.22f),chalk,.116f);
            b.Box(new(-.8f,2.967f,0),new(1.84f,.153f,1.3f),0xd4dac9,.072f);
            for(int j=0;j<9;j++)b.Box(new(-1.54f+.18f*j,3.046f,0),new(.068f,.01f,1),ink);
            foreach(int s in new[]{-1,1})
            {
                b.Box(new(3.14f,2.074f,.508f*s),new(.07f,.91f,.97f),ink,.034f);
                b.Box(new(3.18f,2.083f,.508f*s),new(.03f,.788f,.869f),0x225675);
                b.Box(new(3.20f,2.31f,.508f*s),new(.021f,.157f,.862f),0x387996);
                b.Box(new(3.139f,1.14f,.794f*s),new(.129f,.3f,.332f),chalk,.053f);
                b.Box(new(3.15f,.59f,.78f*s),new(.158f,.17f,.18f),yellow,.037f);
                b.Box(new(2.73f,2.219f,1.318f*s),new(.188f,.37f,.18f),ink,.06f);
                b.Tube(new(2.77f,2.24f,1.31f*s),new(2.82f,2.47f,s),.034f,.034f,ink);
                b.Box(new(0,1.27f,1.134f*s),new(6.03f,.37f,.05f),chalk);
                b.Box(new(0,.77f,1.13f*s),new(6.015f,.105f,.05f),mint);
                for(int j=0;j<6;j++){
                    float x=-2.512f+j*.855f;
                    b.Box(new(x,2.06f,s*1.116f),new(.795f,.993f,.041f),ink,.019f);
                    b.Box(new(x,2.09f,s*1.14f),new(.706f,.816f,.021f),0x1c4565);
                    b.Box(new(x,2.32f,s*1.157f),new(.706f,.245f,.02f),0x397b9b);
                    b.Box(new(x,2.19f,s*1.17f),new(.75f,.043f,.02f),ink);
                }
                for(int k=0;k<2;k++){
                    b.Box(new(2.44f+k*.37f,1.57f,s*1.134f),new(.37f,2.034f,.063f),ink);
                    b.Box(new(2.44f+k*.37f,1.82f,s*1.17f),new(.26f,1.347f,.024f),0x29607a);
                }
                for(int k=0;k<3;k++)
                    b.Box(new(-.79f+.42f*k,1.27f,s*1.174f),new(.23f,.51f,.022f),green,0,Quaternion.Euler(0,0,-32));
                foreach(float x in new[]{-1.915f,1.69f}){
                    b.Tube(new(x,.531f,.87f*s),new(x,.531f,1.227f*s),.544f,.544f,ink,16);
                    b.Tube(new(x,.531f,1.231f*s),new(x,.531f,1.265f*s),.332f,.26f,0xd6dedf,14);
                    b.Tube(new(x,.531f,1.269f*s),new(x,.531f,1.31f*s),.127f,.119f,0x45567a);
                }
            }
            b.Box(new(3.17f,1.02f,0),new(.081f,.48f,1.03f),ink);
            for(int k=0;k<3;k++)b.Box(new(3.22f,.887f+.15f*k,0),new(.04f,.05f,.86f),0xcfdfd2);
            b.Box(new(3.159f,.63f,0),new(.24f,.21f,2.168f),0xdde1cb,.08f);
            b.Box(new(3.174f,2.71f,0),new(.089f,.305f,1.61f),ink,.042f);
            for(int k=0;k<8;k++)b.Box(new(3.22f,2.71f,-.586f+.17f*k),new(.012f,.14f,.083f),k<2?yellow:mint);
        }

        // Trasera rotulada y portaequipaje del micro de la aventura.
        public static void Line24(Brush b,int color,int stripe)
        {
            Bus(b,color,stripe);
            b.Box(new(-3.13f,2.06f,0),new(.075f,1.06f,1.92f),ink,.034f);
            for(int j=-1;j<=1;j++)
            {
                b.Box(new(-3.18f,2.06f,j*.611f),new(.036f,.89f,.547f),0x1d4055);
                b.Box(new(-3.203f,2.333f,j*.611f),new(.01f,.29f,.546f),0x39657d);
            }
            b.Box(new(-3.135f,1.236f,0),new(.078f,.31f,2.17f),chalk);
            b.Box(new(-3.16f,.67f,0),new(.208f,.19f,2.26f),0xb6d0d9,.044f);
            b.Box(new(-3.19f,.971f,0),new(.039f,.206f,.577f),ink);
            foreach(int s in new[]{-1,1}){
                b.Box(new(-3.18f,.994f,s*.885f),new(.105f,.268f,.247f),0xff2632,.047f);
                b.Box(new(-3.186f,1.235f,s*.885f),new(.116f,.159f,.247f),0xffb11c);
                b.Tube(new(-2.47f,3.12f,.87f*s),new(1.8f,3.12f,.87f*s),.043f,.043f,ink);
                for(int j=-2;j<=1;j++)b.Tube(new(j,2.89f,.87f*s),new(j,3.13f,.87f*s),.043f,.043f,ink);
            }
            b.Box(new(-3.232f,2.055f,0),new(.041f,.795f,1.023f),ink);
            // Cartel de línea dibujado en geometría, legible desde la cámara de persecución.
            string[] pattern={"1110101","0010101","1110111","1000001","1110001"};
            for(int j=0;j<5;j++)for(int i=0;i<7;i++)if(pattern[j][i]=='1')
                b.Box(new(-3.262f,2.055f+(.127f*(2-j)),(i-3)*.123f),new(.023f,.128f,.123f),yellow);
        }

        public static void Car(Brush b,int c,bool taxi)
        {
            b.Box(new(0,.61f,0),new(1.61f,.748f,3.53f),c,.174f);
            b.Box(new(0,1.097f,-.154f),new(1.471f,.86f,2.083f),ink,.164f);
            b.Box(new(0,1.49f,-.156f),new(1.43f,.183f,2.067f),c,.082f);
            b.Box(new(0,1.139f,.892f),new(1.164f,.416f,.039f),0x42617c);
            if(taxi)b.Box(new(0,1.67f,-.25f),new(.548f,.19f,.25f),yellow,.045f);
            foreach(int s in new[]{-1,1})
            {
                b.Box(new(.58f*s,.702f,1.758f),new(.328f,.215f,.08f),chalk,.031f);
                b.Box(new(.58f*s,.702f,-1.758f),new(.337f,.232f,.075f),coral,.028f);
                b.Box(new(.747f*s,1.172f,-.155f),new(.04f,.47f,1.77f),0x325469);
                b.Box(new(.77f*s,1.17f,-.06f),new(.046f,.52f,.111f),ink);
                foreach(int k in new[]{-1,1}){
                    b.Tube(new(.645f*s,.338f,k*1.149f),new(.859f*s,.338f,k*1.149f),.34f,.34f,ink,10);
                    b.Tube(new(.859f*s,.338f,k*1.149f),new(.878f*s,.338f,k*1.149f),.177f,.171f,0xcce1d9);
                }
            }
        }
        public static void Stop(Brush b)
        {
            b.Tube(V.zero,V.up*3.15f,.066f,.047f,ink);
            b.Box(new(0,2.846f,0),new(.954f,.942f,.15f),chalk,.071f);
            b.Box(new(0,2.846f,0),new(.84f,.837f,.16f),0x007762,.058f);
            b.Box(new(0,2.858f,0),new(.575f,.546f,.172f),chalk,.057f);
            b.Box(new(0,2.954f,0),new(.462f,.214f,.185f),ink);
            foreach(int s in new[]{-1,1})
            {
                b.Box(new(s*.17f,2.566f,0),new(.114f,.148f,.184f),ink);
                b.Box(new(s*.174f,2.7f,0),new(.086f,.079f,.19f),yellow);
            }
            b.Tube(V.zero,new(0,.156f,0),.24f,.177f,0x445468);
        }
        public static void Bench(Brush b)
        {
            foreach(int s in new[]{-1,1}){
                b.Box(new(s*.898f,.285f,0),new(.103f,.57f,.612f),ink,.031f);
                b.Box(new(s*.898f,.64f,.269f),new(.106f,1.15f,.105f),ink);
            }
            for(int j=0;j<4;j++)
            {
                b.Box(new(0,.566f,-.236f+.164f*j),new(2.25f,.083f,.148f),0xc26d30,.021f);
                if(j!=3)b.Box(new(0,.819f+.166f*j,.248f),new(2.25f,.14f,.071f),0xe38142,.021f);
            }
        }

        public static void Palm(Brush b,V p,float h,int seed)
        {
            var r=new System.Random(seed&0x7fffffff);
            V c=p+new V(.25f,h*.54f,.06f),top=p+new V(.315f,h,.183f);
            b.Tube(p,c,h*.027f,h*.017f,0x805743);
            b.Tube(c,top,h*.017f,h*.013f,0x9b7147);
            b.Tube(top-V.up*.155f*h,top,.021f*h,.026f*h,0x669346);
            for(int i=0;i<14;i++)
            {
                float a=2.4f*i+seed*.17f;
                V dir=new V(Mathf.Cos(a),0,Mathf.Sin(a));
                V side=V.Cross(dir,V.up);
                float l=h*(.27f+(float)r.NextDouble()*.18f),rise=(i%4)*.103f;
                int co=i%3==0?0x75bc38:i%2==0?0x218952:0x0c704d;
                V last=top;
                for(int j=1;j<=6;j++){
                    float t=j/6f;
                    V q=top+dir*(l*t)+V.up*h*(t*(.27f+rise)-.461f*t*t);
                    float w=l*.159f*Mathf.Sin((t-.038f)*Mathf.PI);
                    V tail=dir*(l*.083f)-V.up*w*.72f;
                    b.Tri(last,q,q+side*w+tail,co);
                    b.Tri(last,q,q-side*w+tail,Shade(co,.79f));
                    b.Tri(last,last+side*w*.775f- V.up*w*.47f,q+side*w*.7f,co);
                    b.Tri(last,last-side*w*.775f- V.up*w*.47f,q-side*w*.7f,Shade(co,.8f));
                    last=q;
                }
            }
        }
        public static void Tree(Brush b,V v,float h,int kind,int seed,bool tiny=false)
        {
            int c=kind switch { 0=>0x448f51,1=>0x7fb735,2=>0x20794f,3=>0x89b347,5=>0xf687ad,6=>0xffb617,_=>0x179858 };
            if(tiny){b.Ball(v+V.up*(h*.65f),new(h*.38f,h*.48f,h*.38f),c,5,3);return;}
            if(kind==4){Palm(b,v,h,seed);return;}
            V crown=v+V.up*(h*.73f);
            b.Tube(v,crown,h*.034f,h*.023f,0x774931,6);
            for(int j=0;j<5;j++){
                float a=j*2.4f+seed;
                V q=crown+h*new V(.216f*Mathf.Cos(a),j*.062f-.14f,.216f*Mathf.Sin(a));
                b.Tube(v+V.up*h*.43f,q,.019f*h,.014f*h,0x684132,5);
                b.Ball(q,V.one*(h*(.219f+j*.009f)),Shade(c,.78f+.082f*j),7,4);
            }
        }
        public static void Cone(Brush b,V p)
        {
            b.Box(p+new V(0,.073f,0),new(.68f,.137f,.68f),ink,.06f);
            b.Tube(p+V.up*.134f,p+V.up*.842f,.286f,.079f,0xff5a19);
            b.Tube(p+V.up*.414f,p+V.up*.596f,.216f,.162f,chalk);
        }
        public static void Barrier(Brush b)
        {
            // Bloqueo reforzado: llantas apiladas, vallas cruzadas, bolsas de arena, bidones y fuego.
            for(int j=-1;j<=1;j++)
            {
                float z=j*2.84f;
                foreach(int k in new[]{-1,1})
                {
                    b.Box(new(0,.503f,z+1.026f*k),new(.154f,1.036f,.145f),ink,.04f);
                    b.Box(new(0,.081f,z+1.026f*k),new(.875f,.161f,.366f),0x34364a,.061f);
                }
                b.Box(new(0,.795f,z),new(.21f,.663f,2.73f),chalk,.051f);
                for(int k=-3;k<=3;k++)
                    b.Box(new(0,.789f,z+k*.372f),new(.229f,.642f,.216f),coral,.006f,Quaternion.Euler(29,0,0));
                b.Tube(new(0,1.11f,z),new(0,1.32f,z),.126f,.106f,yellow);
            }
            // Pilas de llantas negras y barricada de palos/bidones delante y detrás de las vallas
            foreach(float z in new[]{-3.6f,-1.8f,0f,1.8f,3.6f})
            {
                b.Tube(new(-.68f,0,z),new(-.68f,.28f,z),.46f,.46f,0x1c212b,12);
                b.Tube(new(-.64f,.28f,z+.08f),new(-.64f,.56f,z+.08f),.44f,.44f,0x232934,12);
                if(Mathf.Abs(z)>1.5f)
                    b.Tube(new(-.70f,.56f,z-.05f),new(-.70f,.84f,z-.05f),.42f,.42f,0x1b2029,12);
            }
            // Brazas y fuego en dos pilas de llantas
            foreach(float z in new[]{-1.8f,1.8f})
            {
                b.Ball(new(-.66f,.62f,z),new(.28f,.24f,.28f),0xff4b1a,7,4);
                b.Ball(new(-.66f,.76f,z),new(.16f,.26f,.16f),0xffb726,6,3);
            }
            // Tablones cruzados, sacos de arena y piedras junto al bloqueo
            b.Box(new(-.32f,.48f,-2.7f),new(.14f,.18f,2.6f),0x8f5d38,.02f,Quaternion.Euler(-16,12,8));
            b.Box(new(-.32f,.52f,2.7f),new(.14f,.18f,2.5f),0x7c4e2d,.02f,Quaternion.Euler(14,-10,-6));
            for(int k=-4;k<=4;k++)
                b.Box(new(.58f,.17f,k*1.02f),new(.52f,.32f,.92f),k%2==0?0xc4a472:0xb39362,.08f);
            for(int k=-2;k<=2;k+=2)
                b.Tube(new(.48f,0,k*1.75f),new(.48f,.98f,k*1.75f),.32f,.32f,k==0?0xd8323e:0x2b629c,10);
            // Piedras esparcidas frente a la barricada
            var rnd=new System.Random(909);
            for(int i=0;i<18;i++)
            {
                float rx=-1.5f+(float)rnd.NextDouble()*2.3f;
                float rz=-4.2f+(float)rnd.NextDouble()*8.4f;
                float rs=.11f+(float)rnd.NextDouble()*.16f;
                b.Ball(new(rx,rs*.55f,rz),new(rs*1.2f,rs*.8f,rs),i%3==0?0x68727d:0x868d96,6,3);
            }
        }
        // Escombro 1 (lado superior, Z > 0): muro de bloques, llantas y ladrillos (~0.98m) para Climb Up 1m
        public static void RubbleClimb(Brush b)
        {
            b.Box(new(0,.22f,0),new(1.52f,.44f,3.05f),0x676f78,.08f);
            b.Box(new(.04f,.62f,0),new(1.16f,.42f,2.78f),0x7c848e,.07f);
            b.Box(new(-.02f,.89f,-.15f),new(.88f,.24f,2.28f),0x5c646d,.05f);
            // Bloques de concreto y ladrillos rojos salientes
            foreach(float z in new[]{-1.05f,-.32f,.45f,1.12f})
                b.Box(new(-.12f,.76f,z),new(.62f,.32f,.52f),z>0?0xb84c35:0x8b929b,.04f,Quaternion.Euler(6,z*9,-8));
            // Llantas empotradas en el escombro
            foreach(float z in new[]{-1.18f,1.08f})
                b.Tube(new(-.36f,.02f,z),new(-.36f,.36f,z),.42f,.42f,0x1d222c,11);
            // Vigas/palos sobresaliendo
            b.Box(new(.08f,.86f,.65f),new(1.22f,.12f,.14f),0x8f5b34,.02f,Quaternion.Euler(0,18,16));
            b.Box(new(-.06f,.72f,-.78f),new(1.18f,.11f,.13f),0x794b28,.02f,Quaternion.Euler(0,-14,-12));
            // Cascotes pequeños en los bordes
            var rnd=new System.Random(411);
            for(int i=0;i<16;i++)
            {
                float x=-.92f+(float)rnd.NextDouble()*1.84f;
                float z=-1.55f+(float)rnd.NextDouble()*3.1f;
                float s=.12f+(float)rnd.NextDouble()*.16f;
                b.Ball(new(x,s*.5f,z),new(s*1.25f,s*.75f,s),i%3==0?0xb14933:0x6d757e,6,3);
            }
        }
        // Escombro 2 (lado inferior, Z < 0): trinchera/barricada saltable (~0.84m) para Safety Vault
        public static void RubbleVault(Brush b)
        {
            // Base de sacos de arena, llantas y troncos
            for(int k=-2;k<=2;k++)
                b.Box(new(0,.18f,k*.58f),new(.96f,.34f,.54f),k%2==0?0xb89968:0x9c8055,.09f);
            foreach(float z in new[]{-.95f,0f,.95f})
                b.Tube(new(-.08f,.28f,z),new(-.08f,.62f,z),.40f,.40f,0x1e242e,11);
            // Viga superior transversal para apoyar la mano al hacer Safety Vault
            b.Box(new(.02f,.76f,0),new(.34f,.20f,2.92f),0x996137,.04f);
            b.Box(new(.02f,.87f,0),new(.22f,.09f,2.88f),coral,.02f);
            // Conos y cascotes alrededor
            Cone(b,new(-.52f,0,-1.28f));
            Cone(b,new(.48f,0,1.25f));
            var rnd=new System.Random(733);
            for(int i=0;i<14;i++)
            {
                float x=-.72f+(float)rnd.NextDouble()*1.44f;
                float z=-1.5f+(float)rnd.NextDouble()*3.0f;
                float s=.10f+(float)rnd.NextDouble()*.14f;
                b.Ball(new(x,s*.5f,z),new(s*1.2f,s*.75f,s),i%2==0?0x727a84:0x58606a,6,3);
            }
        }
        public static void Pack(Brush b)
        {
            b.Box(new(0,.39f,0),new(.78f,.72f,.643f),0x087565,.092f);
            b.Box(new(0,.704f,0),new(.849f,.17f,.712f),0xe4fff5,.05f);
            b.Box(new(0,.384f,0),new(.423f,.12f,.664f),mint);
            b.Box(new(0,.387f,0),new(.125f,.407f,.673f),mint);
            b.Box(new(0,.797f,0),new(.377f,.047f,.134f),0x173b44);
        }
        public static void Zone(Brush b)
        {
            b.Arc(V.zero,Fight.Radius,.196f,ink);
            b.Arc(V.up*.007f,Fight.Radius-.03f,.117f,yellow);
            for(int j=0;j<18;j++) b.Arc(V.up*.01f,3.04f,.058f,chalk,j*20,j*20+11,5);
            for(int j=-1;j<=1;j++)
            {
                float x=j*.63f;
                foreach(int s in new[]{1,-1}) b.Box(new(x,.012f,s*.328f),new(.24f,.011f,.839f),yellow,0,Quaternion.Euler(0,-s*35,0));
            }
        }
        public static void Paving(Brush b,int place)
        {
            bool paving=place==1 || place==4;
            if(paving)
            {
                b.Box(new(0,-.044f,0),new(57,.082f,11.94f),0x637486);
                for(int i=-14;i<=14;i++)
                    b.Box(new(i*2,.006f,0),new(.036f,.01f,11.86f),0x5a6979);
            }
            for(int s=-1;s<=1;s+=2)
            {
                b.Box(new(0,.026f,s*5.13f),new(28,.015f,.084f),chalk);
                for(int k=-7;k<7;k++)
                    b.Box(new(2*k+.944f,.025f,4.93f*s),new(.95f,.012f,.104f),k<-3?mint:k>3?coral:yellow);
                for(int k=0;k<3;k++)Cone(b,new V(10+k*1.41f,0,5.482f*s));
                Cone(b,new V(-13,0,5.43f*s));
            }
            // Huellas, reparaciones de asfalto, marcas de quemado y piedras de bloqueo.
            var rnd=new System.Random(place+221);
            if(place!=3) for(int k=0;k<72;k++)
            {
                float x=(float)rnd.NextDouble()*27-13.5f;
                float z=(float)rnd.NextDouble()*9-4.5f;
                b.Box(new(x,.012f,z),new((float)rnd.NextDouble()*.66f+.05f,.004f,.02f+(float)rnd.NextDouble()*.042f),
                    k%2==0?0x586573:0x405263);
            }
            for(int k=0;k<22;k++)
            {
                float x=-3.5f+(float)rnd.NextDouble()*14.5f;
                float z=-4.4f+(float)rnd.NextDouble()*8.8f;
                float s=.08f+(float)rnd.NextDouble()*.09f;
                b.Ball(new(x,s*.45f,z),new(s*1.25f,s*.72f,s),k%3==0?0x8a5b3b:0x666f7a,5,3);
            }
        }
        public static void Flags(Brush b,float x1,float x2,float z,float h)
        {
            V last=new(x1,h,z);
            foreach(float x in new[]{x1,x2}) b.Tube(new V(x,0,z),new V(x,h+.17f,z),.069f,.053f,ink);
            for(int i=1;i<=24;i++)
            {
                float u=i/24f;
                V p=new(Mathf.Lerp(x1,x2,u),h-1.02f*Mathf.Sin(u*Mathf.PI),z);
                b.Tube(last,p,.021f,.021f,ink,4);
                b.Tri(last,V.Lerp(last,p,.8f),V.Lerp(last,p,.42f)+new V(.182f,-.58f,.134f),i%3==0?yellow:i%2==0?chalk:mint);
                last=p;
            }
        }

        public static void Stall(Brush b,bool orange)
        {
            int color=orange?0xff6b23:0x0cb18b;
            foreach(int s in new[]{-1,1}) foreach(int k in new[]{-1,1})
            {
                var p=new V(s*1.7f,0,k*1.03f);
                b.Tube(p,p+V.up*2.52f,.047f,.047f,ink);
            }
            b.Box(new(0,.504f,-.72f),new(3.62f,1,.902f),color,.07f);
            b.Box(new(0,1.04f,-.72f),new(3.82f,.107f,1.03f),chalk,.041f);
            for(int k=0;k<8;k++)
            {
                float x=-1.797f+.5135f*k;
                int c=k%2==0?color:chalk;
                b.Box(new(x,2.334f,-1.34f),new(.515f,.347f,.09f),c);
                foreach(int s in new[]{-1,1})
                    b.Box(new(x,2.826f,.669f*s),new(.52f,.077f,1.508f),c,0,Quaternion.Euler(s*26,0,0));
                b.Ball(new(x,1.265f,-.728f),new(.214f,.188f,.219f),k%2==0?0xf5b415:0xd94234,6,4);
            }
        }
    }
}
