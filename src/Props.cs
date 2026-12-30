using System;
namespace Foley
{
    sealed partial class Game
    {
        void Piece(Body body,double tick,int frame,int i,bool mini=false,bool edit=false){
            double a=body.W,b=body.H,w=a*2,h=b*2;
            double jitter=body.Shake>0&&!Save.Reduced?Sin(frame*2)*Limit(1-(frame-body.Shake)/9.0)*3:0;
            At(body.P.X+jitter,body.P.Y,1,body.A/V.Rad);
            if(body.K!=Kind.Saw&&body.K!=Kind.Gate&&body.K!=Kind.Film&&body.K!=Kind.Glass){
                Box(-a+3,-b+7,w,h,"64281D2A",5);
            }
            switch(body.K){
                case Kind.Cage:Cage(tick+i,mini||edit);break;
                case Kind.Tnt:
                    Barrel();
                    if(body.Fuse>frame){
                        if(!Save.Reduced)Box(-34,-40,68,81,"7BFFF9CA",8);
                        Star(16,-42,17,Gold,Red,2,8,.46,tick*.6);Spark(17,-42,9,White);
                    }
                    break;
                case Kind.Crate:
                    Box(-a,-b,w,h,"AA5C32",4,Black,4.5);
                    for(int j=-1;j<=1;j++){Box(j*20-9,-32,18,65,j==0?"D17B39":"B65E2F",1,"814220",1.5);}
                    for(int j=-1;j<=1;j+=2){
                        Line(-33,31*j,33,-31*j,"613721",17);Line(-33,31*j,33,-31*j,"ED9D4C",11);
                        Box(-43,j*36-7,86,14,"D77B34",2,"6E351D",2.8);
                        Box(j*36-7,-43,14,86,"F1A352",2,"66351C",2.8);
                        Line(j*36-3,-38,j*36-3,36,"FED181",2.7);
                        Dot(j*36,-36,3.2,Ink);Dot(j*36,36,3.2,Ink);
                    }
                    Box(-a,-b,w,h,null,4,Black,4);
                    if(body.Hit>0)Shape("M-31,-40 L-12,-6 L-18,4 L2,13 L-6,32 M-12,-6 L5,-11 L20,-25",null,Black,5);
                    break;
                case Kind.Wood:
                    Box(-a,-b,w,h,"9C4826",4,Black,4.5);
                    Box(-a+3,-b+3,w-6,h-10,"E28E40",3);
                    Line(-a+5,-b+6,a-6,-b+6,"FFD690",3.3);
                    if(!mini){
                        Curve(-a+21,-2,-a*.55,4,0,-1,"AC5C29",2);
                        Curve(-a+36,6,-a*.3,1,a*.7,5,"FFB554",2.3);
                        Oval(a*.3,-2,9,4,null,"AC5A22",2.6);
                    }
                    for(int j=-1;j<=1;j+=2)Rivet((a-12)*j,0,4.8);
                    break;
                case Kind.Steel:
                    Box(-a,-b,w,h,"1E3545",4,Black,4.8);
                    Box(-a+4,-b+4,w-8,h-12,"4C6270",2);
                    Box(-a+6,-b+8,w-12,h-17,"2F4352",1);
                    Line(-a+5,-b+4,a-5,-b+4,"A3B6B8",3.7);
                    if(h>52||w>112){
                        Clip(-a+7,-b+10,w-14,h-22);
                        double step=Math.Min(h,84);
                        for(double cc=-a-h;cc<a;cc+=step*1.24)
                            Line(cc,b,cc+h,-b,"524E6B76",step*.51);
                        if(h>74)for(double yy=-b+86;yy<b-12;yy+=87){
                            Line(-a,yy,a,yy,"142532",4);Line(-a,yy+3,a,yy+3,"7E9EAF",1.2);
                        }
                        Pop();
                    }
                    for(int j=-1;j<=1;j+=2){
                        if(b>26){Rivet(j*(a-12),-b+14,5);Rivet(j*(a-12),b-14,5);}
                        else Rivet(j*(a-15),-1,5);
                    }
                    break;
                case Kind.Glass:
                    Box(-a,-b,w,h,"AF74D7EE",3,"13364A",3.4);
                    Box(-a+4,-b+4,w-8,h-8,null,1,White,1.7);
                    Clip(-a+2,-b+2,w-4,h-4);
                    for(double cy=-b+22;cy<b;cy+=105){
                        Line(-a,cy+23,a,cy-2,"DBF6FFFF",8);
                        Line(-a,cy+33,a,cy+8,"C0F2FFFF",4);
                    }
                    Pop();
                    for(int j=-1;j<=1;j+=2)Box(-a-1,j*(b-5)-6,w+2,12,"56BECC",3,Ink,3);
                    break;
                case Kind.Drum:
                    Box(-a,-b+7,w,h-7,"2A5556",5,Black,4.3);
                    for(double x=-a+16;x<a-16;x+=34){
                        Line(x-10,10,x,-5,"BBF75C",5);Line(x,-5,x+10,10,"66BA53",5);
                    }
                    Box(-a,-b,w,15,"A5ED53",7,Black,3.6);
                    Line(-a+11,-b+6,a-10,-b+6,"EDFF9F",3);
                    Box(-a,b-7,w,10,"317B65",3,Ink,3);
                    break;
                case Kind.Saw:
                    At(0,0,1,tick*36);
                    Star(0,0,a,Paper,Black,4.4,13,.73);
                    Dot(0,0,a*.71,"8698AB",Ink,3);
                    Dot(0,0,a*.56,Red,Black,3.6);
                    for(int j=0;j<6;j++)Dot(Cos(j*1.047)*16,Sin(j*1.047)*16,3.7,Black);
                    Dot(0,0,10,Gold,Black,4);Pop();break;
                case Kind.Film:
                    Roll(0,Sin(tick*.57)*3,27,tick*8);
                    if(!mini)Spark(25,-24,7+4*Sin(tick*.69),White);
                    break;
                case Kind.Gate:
                    Dot(0,0,50,"C0171238",Black,5);
                    for(int j=0;j<3;j++)Ring(0,0,47-j*11,j==0?"87E8FF":j==1?"CF99F5":"8067D7",j==0?6:4,5+j,tick*.57*(j+1),.74);
                    Star(0,0,17,"CEABFA",null,0,4,.21,tick*.17);break;
            }
            Pop();
        }
        void Sticker(Stamp s,int index,int trigger,double tick,bool mini=false,bool hot=false){
            V v=s.P;string color=Levels.Paint[(int)s.Type];bool used=trigger>0;
            At(v.X,v.Y);
            if(used)Op(.29);
            if(!mini)Ring(0,0,65,hot?White:"B9FFFAE7",hot?4:2.6,26,tick*.046);
            Dot(0,4,41,Ink);Dot(0,0,41,hot?White:color,Ink,4);
            Dot(0,0,32,"132539",Ink,2.5);
            ToolArt(s.Type,0,0,.83,s.Type==Trick.Punch?s.Angle:Sin(tick*.7)*3,tick);
            if(s.Type==Trick.Punch&&!mini){
                V tip=V.Dir(s.Angle)*43;Arrow(tip.X,tip.Y,s.Angle,40,Gold,7);
            }
            if(used){
                Dot(0,0,18,Dark,White,2);Line(-8,0,-2,6,White,4);Line(-2,6,10,-7,White,4);Pop();
            }
            Pop();
        }
        void Launcher(V v,V launch,double tick,bool loaded){
            At(v.X,v.Y);
            Oval(-29,81,101,14,"62261E2C");
            At(-34,26,1,Sin(tick*.4)*.3);
            Box(-62,-6,110,45,"B43528",7,Black,4);
            Stripe(-58,0,96,27,"C7872A");
            for(int i=0;i<2;i++){
                double x=-41+68*i;
                Dot(x,35,25,"34435B",Black,5);Dot(x,35,16,"728797",Ink,3);Dot(x,35,9,Gold,Black,3);
            }
            Pop();
            At(-27,25,1,launch.Degrees);
            Shape("M-57,-29 L18,-39 L17,38 L-57,28 Q-89,0 -57,-29Z","A52F24",Black,5);
            Shape("M-56,-25 L15,-34 L15,13 L-67,9 Q-74,-14 -56,-25Z","F34C2C");
            Line(-51,-19,10,-25,"FF9673",6);
            Box(-4,-42,23,83,"E89022",4,Black,5);Box(1,-36,11,55,Gold,2);
            Star(-34,0,20,Gold,Black,3.5);Pop();
            if(loaded){
                V pos=launch.Unit*30+new V(-27,25);
                Line(pos.X,pos.Y,0,0,Ink,23);
            }
            Pop();
        }
    }
}
