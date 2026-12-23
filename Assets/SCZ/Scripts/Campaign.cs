using System;
using System.IO;
using UnityEngine;

namespace SCZ
{
    public readonly struct Place
    {
        public readonly string name, area;
        public readonly Vector3 center;
        public readonly Quaternion rotation;
        public readonly int stars;
        public Place(string name, string area, float x, float z, float angle, float height, int stars)
        {
            this.name=name; this.area=area; this.stars=stars;
            center=new Vector3(x,height,z);
            rotation=Quaternion.Euler(0,-angle,0);
        }
        public Vector3 At(float x, float y, float z) => center+rotation*new Vector3(x,y,z);
    }

    public readonly struct Crew
    {
        public readonly string name, role, power, description;
        public readonly int color, count, price, cost;
        public readonly float stamina, strength, speed, range, interval;
        public Crew(string name, string role, string power, string description, int color,
            int count, int price, int cost, float stamina, float strength, float speed, float range, float interval)
        {
            this.name=name; this.role=role; this.power=power; this.description=description;
            this.color=color; this.count=count; this.price=price; this.cost=cost;
            this.stamina=stamina; this.strength=strength; this.speed=speed; this.range=range; this.interval=interval;
        }
    }

    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class Guide
    {
        // Plataformas de juego alineadas con las mallas v002. Las misiones son ficticias.
        public static readonly Place[] Sites = {
            new("Cristo Redentor","SEGUNDO ANILLO · NORTE",-138.6f,1418,0,.035f,1),
            new("Parque Urbano","PASEO DE LA FUENTE",1140,-1211,-8,.23f,1),
            new("Tahuichi","EXPLANADA SUR",-250,-1579,8,.035f,2),
            new("Plaza 24 de Septiembre","CASCO VIEJO · CATEDRAL",-63,-36,184.5f,.26f,3),
            new("El Arenal","PASEO DE LA LAGUNA",6,637,-83,.215f,2),
            new("Rotonda Oeste","SEGUNDO ANILLO · OESTE",-1469,-134,-70,.21f,2),
            new("Puerta Norte","SEGUNDO ANILLO · NORESTE",820,1441,180,.035f,1),
            new("Avenida del Este","SEGUNDO ANILLO · ESTE",1769,-394,90,.035f,2),
            new("Curva Sur","SEGUNDO ANILLO · SUR",595,-1621,7,.21f,3)
        };

        public static readonly Crew[] Crews = {
            new("Vecinos","Primera línea","Segundo aire","Recuperan 40% de aguante y empujan a los rivales cercanos.",0x00dfae,5,0,30,104,13.5f,2.35f,1.36f,1.19f),
            new("Comerciantes","Apoyo a distancia","Refrigerio","Reparten refrescos. Toda tu gente en la calle recupera 32% de aguante.",0xffb52a,4,0,42,76,9.4f,2.28f,5.4f,1.50f),
            new("Comparsa","Ritmo a distancia","Carnaval","Una lluvia de papelitos sube el ritmo de ataque de todos durante 6 s.",0x53baff,4,0,37,78,11.5f,2.65f,4.65f,1.38f),
            new("Guardia urbana","Defensa","Burbuja","El grupo protege a los aliados cercanos. Absorben 68% del impacto durante 6 s.",0x9775ff,4,240,35,161,12,1.98f,1.46f,1.38f),
            new("Corredores","Movilidad","Pique","Salen hacia la meta a toda velocidad. El primer contacto desorienta al rival.",0xe8fb56,5,260,25,80,11.5f,3.28f,1.32f,1.04f),
            new("Taller móvil","Captura","Vía rápida","Multiplica el avance de la captura durante 8 s y da energía si están en la zona.",0x35dee9,4,300,27,117,12,2.43f,1.35f,1.23f),
            new("La Barra","Impacto","Euforia","Un saltito en grupo dispersa al rival y aumenta su fuerza un 70% por 6 s.",0xff70ab,5,340,34,86,16.5f,2.65f,1.39f,1.28f)
        };

        public static readonly string[] News = {"Sube el diésel","Paro de transporte","Mercados vacíos","La ciudad a oscuras","El último recorrido"};
        public static readonly string[] Broadcast = {
            "¡Buen día, Santa Cruz! Sube el diésel y los micros están parados. Tres puntos cerrados y el café ya está frío. ¿Quién abre paso?",
            "¡Atención, pasajeros! Los choferes se suman al paro. Se viene otra tanda de camisetas rojas. No se bajen todavía.",
            "¡Ni un plátano en los puestos! Quedan pocas cajas de refresco. Hay que despejar el paso para que vuelvan los mercados.",
            "Se nos fue la luz, vecino. La ciudad se guía por las luces de los micros. La energía vuelve más despacio esta noche.",
            "¡Último recorrido del día! Siete paradas por recuperar y la comparsa ya está en la calle. Hoy llegamos hasta la plaza."
        };
        public static readonly string[] Rules = {"Primer recorrido","Refuerzos rivales","Menos refrigerios","Energía más lenta","Dos oleadas extra"};
        public static int GoldTime(int difficulty)=>16+difficulty;
        public static string TimeText(float t) => $"{(int)t/60:00}:{(int)t%60:00}";
        public static string Record(float t) => t>0 ? TimeText(t)+"."+((int)(t*10)%10) : "—";
        public static int Bonus(int chapter) => 200 + 60*chapter;
    }

    [Serializable]
    public sealed class Profile
    {
        public Notebook barrio=new();
        public int version=2, seed, chapter, credits, score, wins, defeats, cleared, purchased;
        public int[] order, levels = {1,1,1,0,0,0,0}, squad = {0,1,2};
        public float[] records = new float[45];
        public bool started, intro, complete, sound=true, music=true, shake=true;
        public int Total => 3 + chapter;
        public int Count { get {int n=0; for(int i=0;i<Total;i++) if(Done(i)) n++; return n;} }
        public bool Done(int slot) => (cleared & (1<<slot))!=0;
        public int RecordIndex(int slot) => chapter*Guide.Sites.Length+order[slot];
        public int Difficulty(int slot) => Guide.Sites[order[slot]].stars+chapter;
        public int Target(int slot) => Guide.GoldTime(Difficulty(slot));
        public int Price(int id) => levels[id]==0 ? Guide.Crews[id].price : 95 + levels[id]*55;
        public const int MaxLevel=5;
        public void Start(int value)
        {
            seed=value; credits=140+(started?0:credits); score=wins=defeats=purchased=0;
            levels=new[]{1,1,1,0,0,0,0}; squad=new[]{0,1,2};
            started=true; complete=false; Begin(0);
        }
        public void Begin(int index)
        {
            chapter=index; cleared=0; intro=true;
            var rng = new System.Random(seed ^ (chapter+1)*971);
            // Un hito garantizado. Los demás puntos se sortean sin repetirse.
            int first = new[]{0,2,1,4,3}[chapter];
            var available = new System.Collections.Generic.List<int>{0,1,2,3,4,5,6,7,8};
            available.Remove(first);
            order = new int[Total];
            order[0]=first;
            for(int i=1;i<Total;i++)
            {
                int j=rng.Next(available.Count);
                order[i]=available[j]; available.RemoveAt(j);
            }
        }
        public bool Buy(int id)
        {
            if(!started || id<0 || id>=levels.Length || levels[id]>=MaxLevel || credits<Price(id)) return false;
            credits-=Price(id); levels[id]++; purchased++;
            return true;
        }
        public int Medal(int slot,float seconds) => seconds<=Target(slot) ? 0 : seconds<=Target(slot)*1.5f ? 1 : 2;
        public Result Resolve(int slot, bool won, float seconds)
        {
            var r=new Result { won=won, time=seconds, medal=Medal(slot,seconds), previous=records[RecordIndex(slot)] };
            if(!won){defeats++; return r;}
            wins++;
            r.record=r.previous==0 || seconds<r.previous;
            r.points=500+Difficulty(slot)*100+Mathf.RoundToInt(1200*Target(slot)/(Target(slot)+Mathf.Max(0,seconds)));
            if(!Done(slot))
            {
                cleared |= 1<<slot;
                r.credits=(r.medal==0?160:r.medal==1?135:105)+chapter*15;
                if(Count==Total)
                {
                    r.bonus=Guide.Bonus(chapter);
                    if(chapter==4) complete=true;
                }
            }
            else
            {
                r.repeat=true;
                r.credits=r.record ? 45 : 15;
                r.points/=5;
            }
            if(r.record) records[RecordIndex(slot)]=seconds;
            score+=r.points; credits+=r.credits+r.bonus;
            return r;
        }
        public bool Valid()
        {
            if(version!=2 || records==null || records.Length!=45 || chapter<0 || chapter>=5 ||
                levels==null || levels.Length!=7 || squad==null || squad.Length!=3 || credits<0) return false;
            foreach(int v in levels) if(v<0 || v>MaxLevel) return false;
            if(!Unique(squad,7)) return false;
            foreach(int id in squad) if(levels[id]==0) return false;
            return !started || (order!=null && order.Length==Total && Unique(order,Guide.Sites.Length)
                && cleared>=0 && cleared<(1<<Total) && (!complete || (chapter==4 && Count==Total)));
        }
        static bool Unique(int[] values,int max)
        {
            int mask=0;
            foreach(int v in values)
            {
                if(v<0 || v>=max || (mask&(1<<v))!=0) return false;
                mask|=1<<v;
            }
            return true;
        }
    }

    public struct Result
    {
        public bool won,repeat,record;
        public int points,credits,bonus,medal;
        public float time,previous;
    }

    public sealed class SaveFile
    {
        readonly string path;
        public SaveFile(string path){this.path=path;}
        public Profile Load()
        {
            foreach(var p in new[]{path,path+".bak"})
            {
                if(!File.Exists(p)) continue;
                try {
                    var state=JsonUtility.FromJson<Profile>(File.ReadAllText(p));
                    if(state!=null && state.Valid()) return state;
                }
                catch(Exception ex){Debug.LogWarning("Partida ilegible: "+ex.Message);}
            }
            return new Profile();
        }
        public bool Store(Profile state)
        {
            if(!state.Valid()) return false;
            try {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllText(path+".tmp",JsonUtility.ToJson(state,true));
                if(File.Exists(path)) File.Replace(path+".tmp",path,path+".bak");
                else File.Move(path+".tmp",path);
                return true;
            }
            catch(Exception ex){ Debug.LogWarning("No se pudo guardar la partida: "+ex.Message); return false; }
        }
    }
}
