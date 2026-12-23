using System;
using UnityEngine;
using P=UnityEngine.Vector2;

namespace SCZ
{
    // Este cuaderno no se borra al reiniciar una campaña de estrategia.
    [Serializable]
    public sealed class Notebook
    {
        public int story,stage,branch,visits,stamps,service,stars,perfect,bonus,character,paint;
        public int delivery=-1, routes, choices;
        public float x,z,yaw,meters;
        public bool placed,driving,night,met,guide=true;
        public int Friends=>Math.Min(story,Chronicle.All.Length);
        public bool Finished=>story>=Chronicle.All.Length;
        public bool Visited(int i)=>(visits&(1<<i))!=0;
        public bool Stamped(int i)=>(stamps&(1<<i))!=0;
        public int Pages=>Count(stamps);
        public int Stops=>Count(visits);
        static int Count(int set){int n=0;for(int i=0;i<9;i++)if((set&(1<<i))!=0)n++;return n;}
        public Story Current=>Chronicle.All[Mathf.Clamp(story,0,Chronicle.All.Length-1)];
        public int Site=>Finished?-1:stage==0?Current.start:stage==1?(branch==0?Current.left:Current.right):Current.end;
        public int Rank=>Mathf.Min(5,Mathf.FloorToInt(stars/90f));
        public string Title=>new[]{"Recién llegado","Buen vecino","Guía del barrio","Corazón de la ruta","Alma de la plaza","Orgullo de Santa Cruz"}[Rank];
        public void Repair()
        {
            story=Mathf.Clamp(story,0,Chronicle.All.Length);
            stage=Finished?0:Mathf.Clamp(stage,0,2);
            character=Mathf.Clamp(character,0,6);
            paint=Mathf.Clamp(paint,0,3);
            branch=branch==1?1:0;
            if(delivery<0 || delivery>=9)delivery=-1;
            if(!float.IsFinite(x)||!float.IsFinite(z)||!float.IsFinite(yaw))placed=false;
        }
    }

    public sealed class Story
    {
        public readonly string title,who,opening,optionA,optionB,errandA,errandB,arrival,closing,change;
        public readonly int actor,start,left,right,end;
        public Story(string name,string npc,int role,int from,int a,int b,int to,string startText,
            string choiceA,string choiceB,string taskA,string taskB,string goal,string finish,string effect)
        {
            title=name;who=npc;actor=role;start=from;left=a;right=b;end=to;
            opening=startText;optionA=choiceA;optionB=choiceB;errandA=taskA;errandB=taskB;
            arrival=goal;closing=finish;change=effect;
        }
    }

    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class Chronicle
    {
        // Relatos ficticios. Las decisiones cambian la parada intermedia y quién se suma al viaje.
        public static readonly Story[] All={
            new("La banca vacía","Alma",2,3,0,5,4,
                "Vine de Oruro a tocar en la plaza. Al oír mi acento me dijeron que esta banda era «solo de aquí». ¿Y si armamos una ronda donde entre cualquiera?",
                "Buscar a la tamborita","Invitar a la banda del oeste",
                "Recogé la tamborita de Lucho","Pasá por las trompetas de Sol",
                "Llevá a Alma al ensayo junto a la laguna",
                "¡Qué manera de sonar! Lucho me pidió que abra la serenata. Y mirá quiénes se sentaron juntos en la banca.",
                "La banda ensaya en El Arenal"),
            new("Un audio sin firma","Lucho",1,4,3,6,0,
                "En el grupo dicen que unos recién llegados cerraron la avenida. Yo reenvié el audio y ahora los vecinos se están peleando. ¿Me ayudás a averiguar qué pasó?",
                "Preguntar a la radio","Hablar con la chofer",
                "Recogé el parte de Radio Anillo","Buscá a Sara en la parada del norte",
                "Acercá el aviso corregido al Cristo",
                "Era un desvío por una rama caída. Ya pasé la corrección al mismo grupo y pedí disculpas. Sara vuelve a hacer su recorrido.",
                "Reabrió la parada del Cristo"),
            new("Hora del cafecito","Sara",4,0,4,6,5,
                "El horno de mi casera quedó frío justo antes de la feria. Don Beto ofrece el suyo y nosotros llevamos los ingredientes. ¿Qué servimos con el café?",
                "Hacer cuñapés","Hornear sonso",
                "Buscá queso para la masa","Recogé la yuca del puesto",
                "Entregá la bandeja en la feria del oeste",
                "¡Se terminó todo, hasta las miguitas! Entre las dos familias juntamos para arreglar el horno. Guardé uno para vos.",
                "Hay una feria nueva en el oeste"),
            new("El arco de la esquina","Beto",6,5,8,3,2,
                "Los del equipo grande acapararon la cancha. Mi hija propuso armar equipos mezclados con quienes esperan afuera. Nos faltan las cosas para arrancar.",
                "Traer las pelotas","Recoger las pecheras",
                "Pasá por la escuela de fútbol","Recogé los dos colores en la plaza",
                "Llevá el equipo al Tahuichi",
                "A la primera se discutieron por un penal. A la segunda ya se sabían los nombres. El domingo hay revancha, ¿te anotás?",
                "Empezó el partido en el Tahuichi"),
            new("Sombra para mañana","Mar",0,2,8,7,1,
                "En esta parada nos asamos al mediodía. Una vecina donó tajibos y el curso del barrio se turnará para regarlos. Nos falta un último viaje.",
                "Cargar plantines","Traer las regaderas",
                "Recogé los plantines en la curva","Llevá las regaderas del vivero",
                "Reuní al grupo junto al Parque Urbano",
                "Ya tienen nombre los tres tajibos. Cuando florezcan te voy a guardar un lugar abajo del rosado.",
                "Florecieron los tajibos del parque"),
            new("La plaza es de todos","Nico",5,1,7,2,3,
                "Alma va a dirigir la serenata. Los que la dejaron afuera vinieron a disculparse y están armando el escenario. Solo nos falta encender la noche.",
                "Colgar los faroles","Buscar los instrumentos",
                "Recogé las guirnaldas del este","Recogé los instrumentos de la barra",
                "Volvé a la plaza para la gran serenata",
                "Mirá esa plaza llena. Cada quien trajo su sonido y entre todos nos salió una canción. Mañana el micro vuelve a salir. ¡Nos vemos en la ruta!",
                "La serenata llegó a la plaza")
        };
        public static readonly string[] Short={"Cristo","Parque Urbano","Tahuichi","Plaza 24","El Arenal","Oeste","Norte","Este","Curva Sur"};
        public static readonly P[] Pickups={
            new(-149,1407),new(1118,-1309),new(-250,-1579),new(-38,-36),new(3,635),
            new(-1471,-136),new(823,1440),new(1768,-396),new(596,-1618)
        };
        // Lugares para la cámara de postales, en el mismo sistema XZ que el grafo.
        public static readonly Vector3[] Look={
            new(-139,10,1429),new(1140,5,-1211),new(-270,7,-1435),new(-62,15,-53),
            new(62,4,599),new(-1412,4,-120),new(821,4,1374),new(1700,4,-365),new(594,4,-1561)
        };
        public static readonly Vector3[] Photo={
            new(-156,4,1399),new(1095,24,-1262),new(-292,75,-1620),new(-77,10,-5),
            new(-2,24,651),new(-1474,32,-126),new(794,36,1443),new(1775,44,-397),new(641,37,-1623)
        };
    }
}
