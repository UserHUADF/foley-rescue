using System;
using System.Collections.Generic;
namespace Foley
{
    // Cast the objects around a simulated stunt, then rehearse the entire scene
    // from scratch. Only the scenery, not the rehearsal inputs, is handed to play.
    static class Shuffle
    {
        static V PointAt(Level level,V velocity,double x){
            double u=(x-level.Origin.X)/velocity.X;
            return new V(x,level.Origin.Y+velocity.Y*u+World.Gravity*(level.Set==2?.52:1)*.5*u*(u+World.Delta));
        }
        static bool Space(Level stage,V p,double radius){
            if(p.Y<162||p.Y>663||p.X<490||p.X>1513)return false;
            foreach(Body b in stage.Parts){
                if((b.Nearest(p)-p).Squared<radius*radius)return false;
            }
            return true;
        }
        static void Decorate(Level s,Random r,int shape){
            int x=r.Next(714,913),y=r.Next(1200,1436);
            switch(shape){
                case 0:
                    s.Shed(x,724,1+r.Next(2)).Shed(y,724,1+r.Next(2));
                    s.TNT(x,663).TNT(y,661);break;
                case 1:
                    s.Stand(x,r.Next(144,294),115).Pad(y-123,689,290,r.Next(-16,8));
                    s.Glass(y+21,514,197,r.Next(-15,16)).TNT(x+113,673);
                    s.Saw(x+71,213);break;
                case 2:
                    s.Beam(1022,409,630,90,64).Beam(1244,409,630,90,38);
                    s.Crate(1438,680,3).TNT(1438,460).Saw(1134,571);break;
                case 3:
                    s.Portals(x,393,y-86,205).Pad(y-143,676,250,r.Next(-18,18));
                    s.Crate(x,680,2).Crate(x+88,680).TNT(x+134,499);
                    s.Beam(1460,490,215,-24);break;
                case 4:
                    s.Crate(x,680,2).Crate(x+88,680,2).Plank(x+43,531,238);
                    s.TNT(x+2,470).TNT(x+112,470).TNT(x+223,526);
                    s.Crate(y,680,1+r.Next(3));break;
                default:
                    s.Pad(x,640,220,-18).Beam(y,540,280,r.Next(-40,32))
                     .Saw(y-247,462).TNT(y,657).Glass(x+158,401,186);break;
            }
            if(shape!=2&&shape!=1)s.Glass(r.Next(594,687),r.Next(292,486),169,r.Next(-17,20));
        }
        static bool Works(Level s,Take t){
            World w=new World(s,t.Velocity,false);
            while(w.Frame<240&&!w.Over)w.Step(t);
            return w.Over&&w.Stars==3;
        }
        public static Level Make(int seed,out Take proof){
            Random r=new Random(seed);
            for(int attempt=0;attempt<48;attempt++){
                int style=r.Next(6),set=r.Next(4);
                Level m=new Level(-2,set,"盲盒 "+seed.ToString("000000"),"每一只盲盒都能三星。喜欢这关，可以点上方的收藏。",3,2,15,r.Next(520,612));
                Take t=new Take{Velocity=new V(r.Next(865,1155),-r.Next(357,set==2?532:666))};
                if(t.Velocity.Len>1288)continue;
                Decorate(m,r,style);
                V roll=PointAt(m,t.Velocity,r.Next(357,466));m.Roll(roll.X,Math.Min(614,roll.Y));
                if(style==2){
                    V p=PointAt(m,t.Velocity,r.Next(604,833));t.Put(Trick.Ghost,p.X,p.Y);
                }
                if(style!=4||r.Next(2)==0){
                    V p=PointAt(m,t.Velocity,r.Next(472,590));t.Put(Trick.Split,p.X,p.Y);
                }
                World rehearsal=new World(m,t.Velocity,false);
                var spots=new List<V>();
                for(int k=0;k<123&&!rehearsal.Over;k++){
                    rehearsal.Step(t);
                    if(k<22)continue;
                    for(int j=0;j<rehearsal.Count;j++){
                        Duck a=rehearsal.Cast[j];
                        if(a.Gone||a.P.X<625||a.D.Len<344||!Space(m,a.P,61))continue;
                        spots.Add(a.P);
                    }
                }
                int wanted=r.Next(2,5);
                for(int n=0;n<70&&spots.Count>0&&m.Targets<wanted;n++){
                    V p=spots[r.Next(spots.Count)];
                    if(!Space(m,p,101))continue;
                    m.Duck(Math.Round(p.X),Math.Round(p.Y));
                }
                if(m.Targets<2||!Works(m,t))continue;
                Take test=t.Clone();test.Velocity=t.Velocity.Rot(1.2);
                if(!Works(m,test)){
                    test.Velocity=t.Velocity.Rot(-1.2);
                    if(!Works(m,test))continue;
                }
                proof=t;return m;
            }
            // Guaranteed-open fallback if no sufficiently forgiving layout was found.
            Level plain=new Level(-2,0,"盲盒 "+seed.ToString("000000"),"先取胶片，再引爆横跨片场的红桶。",3,1);
            plain.Roll(540,476).TNT(815,489).TNT(1032,495).TNT(1241,477)
                .Duck(991,352).Duck(1366,572).Crate(1308,680).Crate(1396,680);
            proof=new Take{Velocity=new V(1110,-464)};return plain;
        }
    }
}
