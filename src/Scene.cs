using System;
using System.Collections.Generic;

namespace Foley
{
    // Logical coordinates are in pixels on a 1600 x 900 film. Positive Y points down.
    struct V
    {
        public double X,Y;
        public const double Rad=Math.PI/180;
        public V(double x,double y){X=x;Y=y;}
        public static V operator +(V a,V b){return new V(a.X+b.X,a.Y+b.Y);}
        public static V operator -(V a,V b){return new V(a.X-b.X,a.Y-b.Y);}
        public static V operator -(V a){return new V(-a.X,-a.Y);}
        public static V operator *(V a,double s){return new V(a.X*s,a.Y*s);}
        public static V operator /(V a,double s){return new V(a.X/s,a.Y/s);}
        public static double Dot(V a,V b){return a.X*b.X+a.Y*b.Y;}
        public static double Cross(V a,V b){return a.X*b.Y-a.Y*b.X;}
        public double Squared {get{return X*X+Y*Y;}}
        public double Len {get{return Math.Sqrt(Squared);}}
        public double Degrees {get{return Math.Atan2(Y,X)/Rad;}}
        public V Unit {get{double d=Len;return d<.00001?new V(1,0):this/d;}}
        public V Perp {get{return new V(-Y,X);}}
        public static V Dir(double deg){return new V(Math.Cos(deg*Rad),Math.Sin(deg*Rad));}
        public V Rot(double deg){V b=Dir(deg);return new V(X*b.X-Y*b.Y,Y*b.X+X*b.Y);}
        public V MaxLen(double max){return Squared>max*max?Unit*max:this;}
        public override string ToString(){return string.Format("({0:F1},{1:F1})",X,Y);}
    }
    enum Kind { Cage,Wood,Steel,Glass,Drum,Tnt,Crate,Saw,Film,Gate }
    enum Trick { Punch,Boom,Split,Ghost }
    struct Stamp
    {
        public Trick Type;
        public V P;
        public double Angle;
        public int Born;
        public Stamp(Trick k,V pos,double angle,int born=0){Type=k;P=pos;Angle=angle;Born=born;}
    }
    sealed class Take
    {
        public const int Capacity=5;
        public V Velocity;
        public Stamp?[] Slots=new Stamp?[Capacity];
        public int Count {get{int c=0;foreach(Stamp? item in Slots)if(item.HasValue)c++;return c;}}
        public int FirstFree{get{for(int i=0;i<Slots.Length;i++)if(!Slots[i].HasValue)return i;return -1;}}
        public Take Clone(){return new Take{Velocity=Velocity,Slots=(Stamp?[])Slots.Clone()};}
        public void Rebase(int frame){
            for(int i=0;i<Slots.Length;i++)if(Slots[i].HasValue&&Slots[i].Value.Born>frame){
                Stamp s=Slots[i].Value;s.Born=frame;Slots[i]=s;
            }
        }
        public void Put(Trick kind,double x,double y,double angle=0){Slots[FirstFree]=new Stamp(kind,new V(x,y),angle);}
    }

    struct Body
    {
        public Kind K;
        public V P,D,X,Y;
        public double W,H,A,Spin,Mass,Inertia,HX,HY;
        public bool Gone,Awake;
        public int Hit,Shake,Fuse;
        public bool Movable {get{return K==Kind.Wood||K==Kind.Crate||K==Kind.Tnt;}}
        public bool Fixed {get{return !Movable||!Awake;}}
        public bool Solid {get{return K!=Kind.Film&&K!=Kind.Cage&&K!=Kind.Saw&&K!=Kind.Gate;}}
        public Body(Kind kind,double x,double y,double w,double h,double deg)
        {
            this=new Body();K=kind;P=new V(x,y);W=w/2;H=h/2;
            A=deg*V.Rad;UpdateAxes();
            if(Movable){
                // Store inverse mass and inverse inertia for the contact solver.
                Mass=1/Math.Max(.65,w*h*(kind==Kind.Crate?.00023:.00015));
                Inertia=12*Mass/(w*w+h*h);
            }
        }
        public void UpdateAxes()
        {
            X=new V(Math.Cos(A),Math.Sin(A));Y=X.Perp;
            HX=Math.Abs(X.X)*W+Math.Abs(Y.X)*H;
            HY=Math.Abs(X.Y)*W+Math.Abs(Y.Y)*H;
        }
        public double Project(V n){return Math.Abs(V.Dot(X,n))*W+Math.Abs(V.Dot(Y,n))*H;}
        public V Nearest(V p)
        {
            V q=p-P;
            double x=V.Dot(q,X),y=V.Dot(q,Y);
            return P+X*Math.Max(-W,Math.Min(W,x))+Y*Math.Max(-H,Math.Min(H,y));
        }
        public V Along(V n)
        {
            double x=V.Dot(X,n),y=V.Dot(Y,n);
            return P+X*(Math.Abs(x)<.001?0:Math.Sign(x)*W)+Y*(Math.Abs(y)<.001?0:Math.Sign(y)*H);
        }
        public V At(V q){return D+(q-P).Perp*Spin;}
        public void Push(V impulse,V point){
            if(!Movable)return;
            Awake=true;D=(D+impulse*Mass).MaxLen(1430);
            Spin=Math.Min(14,Math.Max(-14,Spin+V.Cross(point-P,impulse)*Inertia));
        }
    }
    sealed class Level
    {
        public const double L=19,R=1581,T=94,B=724;
        public const int Limit=52;
        public string Title,Hint;
        public int ID,Set,Budget,Par,Mask;
        public V Origin;
        public List<Body> Parts=new List<Body>();
        public int Targets {get{return Parts.FindAll(x=>x.K==Kind.Cage).Count;}}
        public int Rolls {get{return Parts.FindAll(x=>x.K==Kind.Film).Count;}}
        public Level(int id,int set,string name,string hint,int total,int par,int mask=15,double y=578){
            ID=id;Set=set;Title=name;Hint=hint;Budget=total;Par=par;Mask=mask;Origin=new V(160,y);
        }
        public Level Copy(){Level x=(Level)MemberwiseClone();x.Parts=new List<Body>(Parts);return x;}
        public Level Add(Kind k,double x,double y,double w=0,double h=0,double a=0)
        {
            if(w==0){
                switch(k){
                    case Kind.Cage:w=94;h=94;break;
                    case Kind.Film:w=h=49;break;
                    case Kind.Crate:w=h=88;break;
                    case Kind.Saw:w=h=84;break;
                    case Kind.Gate:w=h=104;break;
                    case Kind.Tnt:w=73;h=86;break;
                    case Kind.Glass:w=28;h=194;break;
                    case Kind.Wood:w=180;h=34;break;
                    case Kind.Steel:w=234;h=38;break;
                    default:w=177;h=36;break;
                }
            }
            Parts.Add(new Body(k,x,y,w,h,a));return this;
        }
        public Level Duck(double x,double y){return Add(Kind.Cage,x,y);}
        public Level Roll(double x,double y){return Add(Kind.Film,x,y);}
        public Level TNT(double x,double y){return Add(Kind.Tnt,x,y);}
        public Level Crate(double x,double y,int high=1){for(int i=0;i<high;i++)Add(Kind.Crate,x,y-88*i);return this;}
        public Level Glass(double x,double y,double h=194,double a=0){return Add(Kind.Glass,x,y,28,h,a);}
        public Level Plank(double x,double y,double w,double a=0){return Add(Kind.Wood,x,y,w,34,a);}
        public Level Beam(double x,double y,double w,double a=0,double h=38){return Add(Kind.Steel,x,y,w,h,a);}
        public Level Pad(double x,double y,double w=190,double a=0){return Add(Kind.Drum,x,y,w,38,a);}
        public Level Portals(double x1,double y1,double x2,double y2){return Add(Kind.Gate,x1,y1).Add(Kind.Gate,x2,y2);}
        public Level Saw(double x,double y){return Add(Kind.Saw,x,y);}
        public Level Stand(double x,double h,double w=178){
            return Beam(x,B-h*.5,w,0,h);
        }
        public Level Pen(double x,double y){
            return Duck(x,y).Beam(x,y+66,154,0,34);
        }
        public Level Shed(double x,double ground,int layers=1)
        {
            for(int i=0;i<layers;i++){
                double floor=ground-i*164;
                Plank(x-90,floor-65,130,90);Plank(x+90,floor-65,130,90);Plank(x,floor-147,237);
            }
            return this;
        }
        public bool Has(Trick k){return Budget>0&&(Mask&(1<<(int)k))!=0;}
    }
}
