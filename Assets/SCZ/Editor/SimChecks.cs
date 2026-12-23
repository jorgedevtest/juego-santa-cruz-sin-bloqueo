using System;
using UnityEngine;

namespace SCZ.Editor
{
    public static class SimChecks
    {
        static void Expect(bool ok, string label)
        {
            if(!ok) throw new Exception("Prueba SCZ: "+label);
        }
        public static Fight Run(Profile p,int slot, int strategy)
        {
            var b=new Fight(p,slot);
            for(int i=0;i<90;i++) b.Advance();
            Expect(b.Time==0 && !b.started,"despliegue sin reloj");
            b.DeployAll();
            if(strategy==2)b.Command(-1,new Vector2(-10,0),true);
            for(int i=0;i<30*150&&!b.over;i++)
            {
                if(strategy==1)
                {
                    if(i>30*4) b.Power(2);
                    if(i>30*7) b.Power(0);
                    if(i>30*9) b.Power(1);
                    if(i==30*12)b.Command(-1,Fight.Zone);
                }
                b.Advance();
            }
            if(strategy!=2)Expect(b.over,"partida estancada en "+b.site+" / "+b.chapter);
            return b;
        }

        [UnityEditor.MenuItem("SCZ/Comprobar campaña")]
        public static void Test(){Debug.Log(Check());}
        public static string Check()
        {
            var p = new Profile(); p.Start(123456);
            Expect(p.Valid() && p.order[0]==0 && !p.Buy(4),"inicio");
            var r=p.Resolve(0,true,16);
            Expect(r.credits==160 && p.Count==1 && p.score==r.points,"primera medalla");
            Expect(p.Resolve(0,true,15).record && p.Count==1,"récord en repetición");
            Expect(p.Buy(3) && p.levels[3]==1,"reclutar");
            var credit=p.credits;
            p.Resolve(1,false,25);
            Expect(p.credits==credit && !p.Done(1),"reintento gratis");
            var output="SCZ | 20 semillas | victorias por ronda (sin poderes, con poderes, con mejoras)\n";
            for(int chapter=0;chapter<5;chapter++){
                int[] wins=new int[3]; int total=0; float seconds=0;
                for(int seed=0;seed<20;seed++){
                    p.Start(17+seed*311);p.Begin(chapter);Expect(p.Valid(),"orden");
                    for(int k=0;k<p.Total;k++)
                    {
                        for(int mode=0;mode<3;mode++)
                        {
                            for(int s=0;s<3;s++)p.levels[s]=mode==2?chapter+1:1;
                            var b=Run(p,k,mode==0?0:1);
                            if(b.won)wins[mode]++;
                            if(mode==2)seconds+=b.Time;
                        }
                        total++;
                        var result=p.Resolve(k,true,28);
                        Expect(result.bonus==(k==p.Total-1?Guide.Bonus(chapter):0),"premio único");
                        Expect(p.Resolve(k,true,29).bonus==0,"premio duplicado");
                    }
                    Expect(p.Valid() && p.Count==p.Total && p.complete==(chapter==4),"cierre");
                }
                output+=$"{chapter+1} | {string.Join(", ",wins)} / {total} | media {seconds/total:0.0} s\n";
            }
            return output;
        }
    }
}
