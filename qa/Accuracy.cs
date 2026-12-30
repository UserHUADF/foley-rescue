using System;
using System.IO;
using System.Globalization;
using System.Collections.Generic;
namespace Foley
{
    static class Accuracy
    {
        public static Take Read(int index){
            string[] text=File.ReadAllText("qa/routes/"+(index+1).ToString("00")+".txt").Split(' ');
            double[] vals=Array.ConvertAll(text,x=>double.Parse(x,CultureInfo.InvariantCulture));
            Take t=new Take{Velocity=new V(vals[0],vals[1])};
            for(int i=2;i<vals.Length;i+=5)t.Slots[t.FirstFree]=new Stamp((Trick)vals[i],new V(vals[i+1],vals[i+2]),vals[i+3],(int)vals[i+4]);
            return t;
        }
        public static void Assert(bool success,string message){if(!success)throw new Exception(message);}
        public static int Check(){
            int nr=0;Random rng=new Random(712);
            foreach(Level map in Levels.All){
                Take t=Read(map.ID);int okay=0,wins=0;
                Assert(t.Velocity.Len<=1290&&t.Count<=map.Budget,"bad launch");
                foreach(Stamp? st in t.Slots)if(st.HasValue)Assert(map.Has(st.Value.Type),"tool outside kit");
                Timeline run=new Timeline(map,t);run.Rerun();run.Go(run.End);
                Assert(run.Current.Stars==3,"cannot three-star "+map.ID);
                int score=run.Current.Score,length=run.End;
                for(int f=0;f<3;f++){
                    run.Go(rng.Next(length));run.Fork();run.Rerun();run.Go(run.End);
                    Assert(run.End==length&&score==run.Current.Score&&run.Current.Stars==3,"rewind divergence");
                }
                for(int n=0;n<96;n++){
                    Take q=t.Clone();
                    q.Velocity=(t.Velocity.Rot((rng.NextDouble()-.5)*4)*(1+(rng.NextDouble()-.5)*.07)).MaxLen(1290);
                    for(int j=0;j<q.Slots.Length;j++)if(q.Slots[j].HasValue){
                        Stamp b=q.Slots[j].Value;b.P+=new V(rng.Next(-10,11),rng.Next(-10,11));
                        b.Angle+=rng.Next(-3,4);q.Slots[j]=b;
                    }
                    World test=new World(map,q.Velocity,false);
                    while(!test.Over)test.Step(q);
                    if(test.Stars==3)okay++;
                    if(test.Victory)wins++;
                    nr++;
                }
                Console.WriteLine("#{0:00} in {1}f / {2} points / {3} props. Margin: {4} out of 96 won, {5} gold",map.ID+1,length,score,t.Count,wins,okay);
            }
            Console.WriteLine("{0} perturbations and 96 exact re-simulations OK.",nr);return 0;
        }
#if ACCURACY
        public static int Main(){return Check();}
#endif
    }
}
