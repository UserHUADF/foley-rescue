using System;
using System.Collections.Generic;

namespace Foley
{
    enum Hit {Shot,Bounce,Crash,Shards,Splash,Bang,Saved,Reel,Punch,Split,Ghost,Spring,Clonk}
    struct Flash
    {
        public Hit H;
        public V Pos,Dir;
        public int Strength;
        public Flash(Hit h,V p,V dir,int strength){H=h;Pos=p;Dir=dir;Strength=strength;}
    }
    struct Duck
    {
        public V P,D;
        public double R,Spin,Angle;
        public int Through,Last,ID,Portal;
        public bool Gone;
        public Duck(int id,V pos,V speed){
            this=new Duck();ID=id;P=pos;D=speed;R=id==0?30:23;Last=-12;
        }
    }
    sealed class World
    {
        public const double Gravity=875,Delta=1.0/120;
        public const int Duration=60*12,MaxDucks=11;
        public Level Map;
        public Body[] Items;
        public Duck[] Cast;
        public int Frame,Rescued,Rolls,Count,Spent,Broken,Tally,Finish=-1,WonAt=-1,Quiet,Combo,LastCombo=-1000;
        public int[] Triggered;
        public List<Flash> Events;
        public bool Display=true;
        public bool Victory {get{return needed>0&&Rescued>=needed;}}
        public bool Over {get{return Finish>=0;}}
        public int Stars {get{return !Victory?0:1+(Rolls==films?1:0)+(Spent<=Map.Par?1:0);}}
        public int Score {get{return Tally+(Victory?(Map.Budget-Spent)*300+1000:0);}}
        int needed,films;
        public World(Level stage,V velocity,bool display=true){
            Map=stage;Display=display;
            Items=stage.Parts.ToArray();
            needed=stage.Targets;films=stage.Rolls;
            Cast=new Duck[MaxDucks];Count=1;
            Cast[0]=new Duck(0,stage.Origin,velocity);
            Triggered=new int[Take.Capacity];
        }
        public World Next(Take script){
            World w=(World)MemberwiseClone();
            w.Items=(Body[])Items.Clone();w.Cast=(Duck[])Cast.Clone();
            w.Triggered=(int[])Triggered.Clone();
            w.Step(script);return w;
        }
        void Fx(Hit k,V point,V vector,int power=1){
            if(!Display)return;
            if(Events==null)Events=new List<Flash>(3);
            if(Events.Count<24||k==Hit.Saved||k==Hit.Reel)Events.Add(new Flash(k,point,vector,power));
        }
        void Mark(int points){
            Combo=Frame-LastCombo<34?Math.Min(12,Combo+1):1;LastCombo=Frame;
            Tally+=points+(Combo-1)*30;
        }
        void Wake(int n){
            // Movie scenery begins braced. A shock releases every touching joint,
            // allowing pillars, crates and floors to tumble as one structure.
            Body a=Items[n];
            for(int i=0;i<Items.Length;i++){
                if(i==n||Items[i].Gone||Items[i].Awake||!Items[i].Movable)continue;
                Body b=Items[i];
                if(Math.Abs(a.P.X-b.P.X)>a.HX+b.HX+3||Math.Abs(a.P.Y-b.P.Y)>a.HY+b.HY+3)continue;
                Items[i].Awake=true;Wake(i);
            }
        }
        void Remove(int n,V velocity){
            if(Items[n].Gone)return;
            Body a=Items[n];Items[n].Gone=true;
            switch(a.K){
                case Kind.Cage:
                    Rescued++;Mark(1000);Fx(Hit.Saved,a.P,velocity,Rescued);
                    if(Victory)WonAt=Frame;
                    return;
                case Kind.Film:
                    Rolls++;Mark(450);Fx(Hit.Reel,a.P,velocity);return;
                case Kind.Tnt:
                    Mark(180);Broken++;Wake(n);Blast(a.P,225,velocity);return;
                case Kind.Glass:Fx(Hit.Shards,a.P,velocity,(int)Math.Max(a.W,a.H));break;
                default:Fx(Hit.Crash,a.P,velocity,(int)(a.W+a.H));break;
            }
            Mark(100);Broken++;Wake(n);
        }
        void Blast(V p,double size,V v){
            Fx(Hit.Bang,p,v,(int)size);
            for(int j=0;j<Count;j++){
                if(Cast[j].Gone)continue;
                V delta=Cast[j].P-p;double dist=delta.Len;
                if(dist>size+56)continue;
                double a=1-dist/(size+56);
                Cast[j].D=(Cast[j].D*.64+delta.Unit*(1010*a)+new V(0,-320*a)).MaxLen(1450);
                Cast[j].Spin+=3.8;
            }
            for(int i=0;i<Items.Length;i++){
                Body b=Items[i];if(b.Gone||b.K==Kind.Film||b.K==Kind.Saw||b.K==Kind.Gate)continue;
                V edge=b.Nearest(p);
                double dist=(edge-p).Len;if(dist>size+45)continue;
                double a=Math.Max(0,1-dist/(size+45));
                V impulse=(b.P-p).Unit*(a*1490)+new V(0,-a*380);
                if(b.K==Kind.Tnt&&dist<=size){
                    // A nearby blast lights the next fuse. Staggering the pressure
                    // wave lets a chain continue across the stage over several frames.
                    int when=Frame+3+(int)(dist/46);
                    if(b.Fuse==0||b.Fuse>when)Items[i].Fuse=when;
                    continue;
                }
                if((b.K==Kind.Cage||b.K==Kind.Glass)&&dist<=size||
                    b.K==Kind.Wood&&dist<size*.67||b.K==Kind.Crate&&dist<size*.3)Remove(i,impulse);
                else if(b.Movable){
                    Items[i].Push(impulse,edge);Wake(i);
                }
            }
        }

        void Tricks(Take take,int n){
            for(int i=0;i<take.Slots.Length;i++){
                if(!take.Slots[i].HasValue||Triggered[i]!=0)continue;
                Stamp b=take.Slots[i].Value;
                if(b.Born>=Frame)continue;
                Duck a=Cast[n];V diff=b.P-a.P;
                double gate=a.R+36;
                if(diff.Squared>gate*gate)continue;
                Triggered[i]=Frame;Spent++;
                switch(b.Type){
                    case Trick.Punch:
                        Cast[n].D=V.Dir(b.Angle)*1270;Cast[n].Spin=3;
                        Fx(Hit.Punch,b.P,Cast[n].D);break;
                    case Trick.Boom:Blast(b.P,214,a.D);break;
                    case Trick.Split:
                        V forward=a.D.Unit*Math.Max(845,a.D.Len);
                        for(int s=-1;s<=1&&Count<MaxDucks;s+=2){
                            V d=forward.Rot(s*32);
                            Cast[Count]=new Duck(Count,a.P,d);Cast[Count].Through=a.Through;Count++;
                        }
                        Cast[n].D=forward;Fx(Hit.Split,a.P,forward);break;
                    case Trick.Ghost:
                        Cast[n].Through=Frame+43;
                        Cast[n].D=a.D.Unit*Math.Max(984,a.D.Len);
                        Fx(Hit.Ghost,a.P,a.D);break;
                }
            }
        }

        void Bounce(ref Duck b,V normal,double depth,double spring){
            double speed=V.Dot(b.D,normal);
            b.P+=normal*(depth+.01);
            if(speed>=0)return;
            double impulse=-speed*(1+spring);
            b.D+=normal*impulse;
            V tangent=normal.Perp;
            double slip=V.Dot(b.D,tangent)-b.Spin*b.R;
            double drag=Math.Min(Math.Abs(slip)*.29,impulse*.21)*Math.Sign(slip);
            b.D-=tangent*drag;b.Spin+=drag*1.7/b.R;
            if(speed < -155&&Frame-b.Last>4){Fx(Hit.Bounce,b.P-normal*b.R,normal,(int)-speed);b.Last=Frame;}
        }
        void Edges(ref Duck b){
            if(b.P.X-b.R<Level.L)Bounce(ref b,new V(1,0),Level.L-b.P.X+b.R,.76);
            if(b.P.X+b.R>Level.R)Bounce(ref b,new V(-1,0),b.P.X+b.R-Level.R,.76);
            if(b.P.Y-b.R<Level.T)Bounce(ref b,new V(0,1),Level.T-b.P.Y+b.R,.67);
            if(b.P.Y+b.R>Level.B){
                Bounce(ref b,new V(0,-1),b.P.Y+b.R-Level.B,.56);
                b.D.X*=.986;b.Spin*=.985;
                if(Math.Abs(b.D.Y)<23)b.D.Y=0;
            }
        }
        static bool Sphere(Body a,V center,double radius,out V normal,out double depth){
            V p=center-a.P;normal=new V();depth=0;
            if(Math.Abs(p.X)>a.HX+radius||Math.Abs(p.Y)>a.HY+radius)return false;
            V f=center-a.Nearest(center);
            double ds=f.Squared;
            if(ds>=radius*radius)return false;
            if(ds>.001){
                double d=Math.Sqrt(ds);normal=f/d;depth=radius-d;
            }else{
                double x=V.Dot(p,a.X),y=V.Dot(p,a.Y);
                double dx=a.W-Math.Abs(x),dy=a.H-Math.Abs(y);
                if(dx<dy){normal=x>=0?a.X:-a.X;depth=radius+dx;}
                else {normal=y>=0?a.Y:-a.Y;depth=radius+dy;}
            }
            return true;
        }
        void Fly(int n){
            if(Cast[n].Gone)return;
            Cast[n].D.Y+=Gravity*Delta*(Map.Set==2?.52:1);
            Cast[n].P+=Cast[n].D*Delta;
            Cast[n].Angle+=Cast[n].Spin*Delta;
            Cast[n].Spin*=.985;
            Edges(ref Cast[n]);
            for(int i=0;i<Items.Length;i++){
                Body q=Items[i];if(q.Gone)continue;
                Duck a=Cast[n];V normal;double pen;
                if(q.K==Kind.Gate){
                    if(a.Portal<Frame&&(q.P-a.P).Squared<53*53){
                        for(int t=0;t<Items.Length;t++)if(t!=i&&Items[t].K==Kind.Gate){
                            Cast[n].P=Items[t].P+a.D.Unit*8;
                            Cast[n].Portal=Frame+20;
                            Fx(Hit.Ghost,q.P,a.D);Fx(Hit.Ghost,Items[t].P,a.D);break;
                        }
                    }
                    continue;
                }
                if(q.K==Kind.Film||q.K==Kind.Saw){
                    if((a.P-q.P).Squared>(a.R+q.W)*(a.R+q.W))continue;
                    if(q.K==Kind.Film)Remove(i,a.D);
                    else if(a.Through<Frame){Cast[n].Gone=true;Fx(Hit.Splash,a.P,a.D);break;}
                    continue;
                }
                if(!Sphere(q,a.P,a.R,out normal,out pen))continue;
                if(q.K==Kind.Cage){Remove(i,a.D);Cast[n].D*=.965;continue;}
                if(q.K==Kind.Tnt){Remove(i,a.D);continue;}
                if(a.Through>=Frame){
                    if(q.K==Kind.Glass||q.K==Kind.Wood||q.K==Kind.Crate)Remove(i,a.D);
                    continue;
                }
                V pt=a.P-normal*a.R;
                double speed=-V.Dot(a.D-q.At(pt),normal);
                if(q.K==Kind.Glass&&speed>72||q.K==Kind.Wood&&speed>370){
                    Remove(i,a.D);Cast[n].D*=q.K==Kind.Glass?.93:.77;continue;
                }
                if(q.K==Kind.Drum&&speed>0){
                    V tangent=normal.Perp;
                    double side=V.Dot(a.D,tangent);
                    Cast[n].D=(normal*1110+tangent*side*.91).MaxLen(1420);
                    Cast[n].P+=normal*(pen+.25);
                    Fx(Hit.Spring,pt,normal);Items[i].Shake=Frame;continue;
                }
                if(!q.Movable){
                    Bounce(ref Cast[n],normal,pen,.79);
                    if(speed>155)Items[i].Shake=Frame;
                    continue;
                }
                if(!q.Awake){Items[i].Awake=true;Wake(i);}
                Cast[n].P+=normal*(pen*.65);
                Items[i].P-=normal*(pen*.35);
                if(speed<0)continue;
                double arm=V.Cross(pt-q.P,normal);
                double j=(1.36*speed)/(1+q.Mass+arm*arm*q.Inertia);
                Cast[n].D=(a.D+normal*j).MaxLen(1480);
                Cast[n].Spin=Math.Max(-12,Math.Min(12,a.Spin+V.Cross(normal,a.D)*.009));
                Items[i].Push(-normal*j,pt);
                if(speed>200&&Frame-Items[i].Shake>3){Fx(Hit.Clonk,pt,normal,(int)speed);Items[i].Shake=Frame;}
                if(q.K==Kind.Crate&&speed>670){
                    Items[i].Hit++;
                    if(q.Hit>0)Remove(i,a.D);
                }
            }
        }
        static bool Axis(Body a,Body b,V axis,V diff,ref V normal,ref double depth){
            double signed=V.Dot(diff,axis);
            double sep=a.Project(axis)+b.Project(axis)-Math.Abs(signed);
            if(sep<=0)return false;
            if(sep<depth){depth=sep;normal=signed>=0?axis:-axis;}
            return true;
        }
        public static bool Contact(Body a,Body b,out V normal,out double depth){
            V diff=b.P-a.P;normal=new V();depth=double.MaxValue;
            if(Math.Abs(diff.X)>=a.HX+b.HX||Math.Abs(diff.Y)>=a.HY+b.HY)return false;
            return Axis(a,b,a.X,diff,ref normal,ref depth)&&Axis(a,b,a.Y,diff,ref normal,ref depth)
                &&Axis(a,b,b.X,diff,ref normal,ref depth)&&Axis(a,b,b.Y,diff,ref normal,ref depth);
        }
        void Join(int i,int j){
            Body a=Items[i],b=Items[j];
            if(b.Gone||a.Gone||a.Fixed&&b.Fixed)return;
            V n;double depth;
            if(!Contact(a,b,out n,out depth))return;
            if(!b.Solid||!a.Solid){
                Body target=a.Solid?b:a;
                if(target.K==Kind.Cage&&(a.D-b.D).Squared>155*155)Remove(a.Solid?j:i,a.Solid?a.D:b.D);
                return;
            }
            if(a.Movable&&!a.Awake){Items[i].Awake=true;Wake(i);}
            if(b.Movable&&!b.Awake){Items[j].Awake=true;Wake(j);}
            // Contact point lies inside the intersection of the two support faces.
            V tangent=n.Perp,pa=a.Along(n),pb=b.Along(-n);
            double lo=Math.Max(V.Dot(a.P,tangent)-a.Project(tangent),V.Dot(b.P,tangent)-b.Project(tangent));
            double hi=Math.Min(V.Dot(a.P,tangent)+a.Project(tangent),V.Dot(b.P,tangent)+b.Project(tangent));
            double lateral=(hi+lo)*.5;
            if(Math.Abs(V.Dot(n,a.X)*V.Dot(n,a.Y))>.003)lateral=V.Dot(pa,tangent);
            if(Math.Abs(V.Dot(n,b.X)*V.Dot(n,b.Y))>.003)lateral=V.Dot(pb,tangent);
            V pt=n*(V.Dot(pa+pb,n)*.5)+tangent*Math.Min(hi,Math.Max(lo,lateral));
            V rel=b.At(pt)-a.At(pt);
            double hit=-V.Dot(rel,n);
            if(hit>190&&(a.K==Kind.Tnt||b.K==Kind.Tnt)){Remove(a.K==Kind.Tnt?i:j,rel);return;}
            if(hit>154&&(a.K==Kind.Glass||b.K==Kind.Glass)){Remove(a.K==Kind.Glass?i:j,rel);return;}
            if(hit>490&&(a.K==Kind.Wood||b.K==Kind.Wood)){Remove(a.K==Kind.Wood?i:j,rel);return;}
            double m=a.Mass+b.Mass;
            if(m<.00001)return;
            V shift=n*(Math.Max(0,depth-.18)*.68/m);
            Items[i].P-=shift*a.Mass;Items[j].P+=shift*b.Mass;
            if(hit<=0)return;
            double ja=V.Cross(pt-a.P,n),jb=V.Cross(pt-b.P,n);
            double tA=V.Cross(pt-a.P,tangent),tB=V.Cross(pt-b.P,tangent);
            double force=hit*(hit>100?1.25:1)/(m+ja*ja*a.Inertia+jb*jb*b.Inertia);
            double drag=V.Dot(rel,tangent)/(m+tA*tA*a.Inertia+tB*tB*b.Inertia);
            V impulse=n*force-tangent*Math.Min(force*.45,Math.Max(-force*.45,drag));
            Items[i].Push(-impulse,pt);Items[j].Push(impulse,pt);
            if(hit>264&&Frame-a.Shake>6){Items[i].Shake=Frame;Fx(Hit.Clonk,pt,n,(int)hit);}
        }
        void Boundary(int i,V axis,double depth){
            if(depth<=0)return;
            Body b=Items[i];Items[i].P+=axis*depth;
            V support=b.Along(-axis);
            V h=b.At(support);double s=-V.Dot(h,axis);if(s<0)return;
            if(b.K==Kind.Tnt&&s>196){Remove(i,h);return;}
            double arm=V.Cross(support-b.P,axis);
            double j=s*(s>120?1.22:1)/(b.Mass+arm*arm*b.Inertia);
            double t=V.Dot(h,axis.Perp);
            Items[i].Push(axis*j-axis.Perp*(Math.Sign(t)*Math.Min(j*.53,Math.Abs(t)*.26/b.Mass)),support);
            if(Math.Abs(V.Dot(axis,b.X)*V.Dot(axis,b.Y))<.043&&s<75){
                Items[i].A=Math.Round(b.A/(Math.PI*.5))*Math.PI*.5;Items[i].UpdateAxes();
                Items[i].D.Y*=.62;Items[i].Spin*=.26;
            }
            if(s>210&&Frame-b.Shake>6){Items[i].Shake=Frame;Fx(Hit.Clonk,support,axis,(int)s);}
        }
        void Rigid(){
            bool moving=false;
            for(int i=0;i<Items.Length;i++){
                if(!Items[i].Awake||Items[i].Gone)continue;
                moving=true;Items[i].D.Y+=Gravity*Delta;
                Items[i].P+=Items[i].D*Delta;
                Items[i].A+=Items[i].Spin*Delta;Items[i].Spin*=.997;
                Items[i].UpdateAxes();
            }
            if(!moving)return;
            for(int pass=0;pass<4;pass++){
                for(int i=0;i<Items.Length;i++){
                    Body a=Items[i];
                    if(a.Gone||!a.Awake)continue;
                    if(a.P.Y+a.HY>Level.B){
                        Boundary(i,new V(0,-1),a.P.Y+a.HY-Level.B);
                        Items[i].D.X*=.966;Items[i].Spin*=.97;
                    }
                    if(a.P.Y-a.HY<Level.T)Boundary(i,new V(0,1),Level.T-a.P.Y+a.HY);
                    if(a.P.X-a.HX<Level.L)Boundary(i,new V(1,0),Level.L-a.P.X+a.HX);
                    if(a.P.X+a.HX>Level.R)Boundary(i,new V(-1,0),a.P.X+a.HX-Level.R);
                    for(int j=0;j<Items.Length;j++){
                        if(i==j||j<i&&Items[j].Awake||Items[j].Gone)continue;
                        if(Math.Abs(a.P.X-Items[j].P.X)<a.HX+Items[j].HX&&Math.Abs(a.P.Y-Items[j].P.Y)<a.HY+Items[j].HY)Join(i,j);
                    }
                }
            }
        }
        public void Step(Take take){
            if(Over)return;
            Frame++;Events=null;
            if(Frame==1)Fx(Hit.Shot,Map.Origin,take.Velocity);
            for(int n=0;n<Items.Length;n++)if(!Items[n].Gone&&Items[n].Fuse!=0&&Items[n].Fuse<=Frame)Remove(n,new V(0,-250));
            for(int k=0;k<2;k++){
                for(int i=0;i<Count;i++){
                    if(Cast[i].Gone)continue;
                    if(WonAt<0)Tricks(take,i);
                    Fly(i);
                }
                Rigid();
            }
            bool still=true;
            for(int i=0;i<Count;i++){
                if(!Cast[i].Gone&&Cast[i].D.Squared>2500)still=false;
            }
            for(int i=0;i<Items.Length&&still;i++)if(Items[i].Awake&&!Items[i].Gone&&Items[i].D.Squared>9000)still=false;
            Quiet=still?Quiet+1:0;
            if((Victory&&Frame-WonAt>=19)||Frame>=Duration||(!Victory&&Quiet>32))Finish=Frame;
        }
    }
}
