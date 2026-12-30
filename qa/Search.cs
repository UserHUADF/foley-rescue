using System;
using System.Diagnostics;
using System.IO;
using System.Collections.Generic;
using System.Globalization;
namespace Foley
{
    // Offline playtester. No solver is included in the game or needed to play it.
    static class Search
    {
        static Random random=new Random(723);
        static int maxFrames=190;
        static int tries=0;
        static string Text(Take t){
            string r=t.Velocity.X+" "+t.Velocity.Y;
            foreach(Stamp? s in t.Slots)if(s.HasValue){
                Stamp b=s.Value;r+=" "+(int)b.Type+" "+b.P.X+" "+b.P.Y+" "+b.Angle+" "+b.Born;
            }
            return r;
        }
        static int target;
        static bool Good(Level m,Take t){
            if(target==0)return true;
            int ok=0;
            for(int j=0;j<24;j++){
                Take q=t.Clone();
                q.Velocity=(t.Velocity.Rot((random.NextDouble()-.5)*4)*(1+(random.NextDouble()-.5)*.07)).MaxLen(1290);
                for(int i=0;i<q.Slots.Length;i++)if(q.Slots[i].HasValue){
                    Stamp k=q.Slots[i].Value;k.P+=new V(R(21)-10,R(21)-10);k.Angle+=R(7)-3;q.Slots[i]=k;
                }
                World alt;
                if(Test(m,q,out alt))ok++;
                if(j>=8&&ok==0)return false;
            }
            return ok>=target;
        }
        static int R(int n){return random.Next(n);}
        static double Round(double x){return Math.Round(x);}
        static bool Test(Level map,Take t,out World w){
            w=new World(map,t.Velocity,false);
            tries++;
            while(!w.Over&&w.Frame<maxFrames){
                w.Step(t);
                if(w.Frame>68&&w.Rolls==0&&!w.Victory)break;
            }
            return w.Victory&&w.Stars==3;
        }
        static List<Take> Easy(Level m){
            var list=new List<Take>();
            V coin=m.Parts.Find(q=>q.K==Kind.Film).P;
            double x=coin.X-m.Origin.X;
            int[] offsets={0,-17,17,-33,33,-45,45};
            foreach(int u in offsets)
                for(int n=0;n<21;n++){
                    double vx=1130+(n%2==0?-(n/2):1+n/2)*39;
                    if(vx>1290)continue;
                    double time=x/vx;
                    double vy=(coin.Y+u-m.Origin.Y)/time-World.Gravity*(m.Set==2?.52:1)*(.5*time+.00416);
                    V d=new V(vx,Round(vy));
                    if(d.Len>1290)continue;
                    list.Add(new Take{Velocity=d});
                }
            return list;
        }
        static Take Find(Level m,int limit,out World last){
            var list=Easy(m);
            Take best=null;int quality=-100;last=null;
            int[] kinds=new int[10];int count=0;
            int[] choice={1,2,2,3,0,0,1,3};
            foreach(int i in choice)if(m.Has((Trick)i))kinds[count++]=i;

            foreach(Take t in list){
                World run;
                if(Test(m,t,out run)&&Good(m,t)){last=run;return t;}
                if(run.Rolls==1&&run.Rescued>quality){quality=run.Rescued;best=t;last=run;}
            }
            if(count==0||m.Par==0)return null;
            int maxRescued=quality;
            var keep=new List<Take>();
            for(int num=0;num<limit;num++){
                Take t=(keep.Count>0&&R(3)==0?keep[R(keep.Count)]:list[R(list.Count)]).Clone();
                int pieces=m.Par==1||num<120?1:1+R(m.Par);
                if(t.Count>=m.Par)t=list[R(list.Count)].Clone();
                if(t.Count>0)pieces=m.Par;
                World w=new World(m,t.Velocity,false);
                int next=R(54)+4;
                bool improved=false;
                for(int step=0;step<maxFrames&&!w.Over;step++){
                    if(w.Frame>58&&w.Rolls==0)break;
                    if(step==next&&t.Count<pieces){
                        int idx=R(w.Count);
                        Duck a=w.Cast[idx];
                        int k=kinds[R(count)];
                        double angle=R(48)*7.5;
                        V pos=a.P+a.D.Unit*(67+R(172));
                        if(a.Gone||a.D.Len<100)break;
                        if(k==0&&R(3)!=0){
                            var targets=new List<V>();
                            foreach(Body b in w.Items)if(!b.Gone&&(b.K==Kind.Cage||b.K==Kind.Tnt))targets.Add(b.P);
                            if(targets.Count>0){
                                V aim=targets[R(targets.Count)]-(pos-a.D.Unit*60);
                                angle=aim.Degrees-aim.Len/84+R(13)-6;
                            }
                        }
                        if(pos.X>1555||pos.Y>698||pos.Y<120||pos.X<48||(pos-m.Origin).Len<91){next+=5;continue;}
                        bool close=false;
                        foreach(Stamp? e in t.Slots)if(e.HasValue&&(e.Value.P-pos).Len<76)close=true;
                        if(close){next+=4;continue;}
                        t.Put((Trick)k,Round(pos.X),Round(pos.Y),Round(angle));
                        next=step+5+R(35);
                    }
                    int was=w.Rescued;
                    w.Step(t);
                    if(w.Rescued>was&&w.Rescued>quality&&w.Rolls>0&&t.Count<m.Par)improved=true;
                }
                tries++;
                if(w.Stars==3&&Test(m,t,out last)&&Good(m,t))return t;
                if(improved&&t.Count<m.Par&&keep.Count<45)keep.Add(t.Clone());
                if(w.Rescued>maxRescued&&w.Rolls>0){maxRescued=w.Rescued;best=t;last=w;}
            }
            Console.Write("closest "+maxRescued+"/"+m.Targets+"  ");
            return null;
        }
        public static int Main(string[] args){
            System.Threading.Thread.CurrentThread.CurrentCulture=CultureInfo.InvariantCulture;
            Stopwatch time=Stopwatch.StartNew();
            Directory.CreateDirectory("qa/routes");
            int.TryParse(Environment.GetEnvironmentVariable("FOLEY_MARGIN"),out target);
            int limit=args.Length>0?int.Parse(args[0]):1100;
            for(int i=0;i<Levels.All.Length;i++){
                if(args.Length>1&&Array.IndexOf(args,(i+1).ToString(),1)<0)continue;
                Level map=Levels.All[i];int old=tries;
                World run;Take result=Find(map,limit,out run);
                Console.WriteLine("#{0:00} {1}  ({2} tries in {3:F1}s)",i+1,result==null?"MISS":(Text(result)+" ; "+run.Frame+"f"),tries-old,time.Elapsed.TotalSeconds);
                if(result!=null)File.WriteAllText("qa/routes/"+(i+1).ToString("00")+".txt",Text(result));
            }
            return 0;
        }
    }
}
