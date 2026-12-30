using System;
namespace Foley
{
    sealed partial class Game
    {
        static readonly string[] Helmets={"F54A32","20C1BD","AA72F4","FE83B2","232A36"};
        static readonly string[] Hats={"烈焰红","薄荷糖","星云紫","桃花运","黑金影帝"};
        static readonly int[] Prices={0,6,18,36,72};
        // The pilot faces right in local space. Wing, scarf and beak animate independently.
        void Bird(double x,double y,double scale,double angle,double tick,bool pilot=true,bool faceLeft=false,bool hurt=false,bool cheer=false,int color=0){
            At(x,y,faceLeft?-scale:scale,angle,scale);
            double flap=Sin(tick*1.42),flap2=Sin(tick*.67);
            if(pilot){
                At(-26,14,1,-6+5*flap2);
                Shape("M0,-3 Q-20,-21 -54,-11 L-40,-1 L-52,8 Q-25,2 -7,13 Z",Red,Black,3.7);
                Shape("M-3,0 Q-21,0 -43,25 L-27,22 L-19,30 Q-13,10 1,9 Z","B3292B",Black,3);Pop();
            }
            Shape("M-24,-10 Q-30,7 -56,-4 C-59,18 -41,40 -12,44 C21,49 42,25 40,-1 C40,-27 13,-48 -12,-40 Q-32,-39 -24,-10Z","F9951B",Black,4.3);
            Shape("M-29,-10 Q-32,8 -54,0 Q-40,39 0,35 C27,33 40,12 37,-7 C33,-34 10,-41 -13,-38 Q-27,-32 -29,-10Z","FFCF25");
            Shape("M-22,-5 C-27,-46 15,-52 31,-23 C11,-36 -9,-22 -22,-5Z","FFF08B");
            if(!pilot){
                Shape("M-14,-25 Q-33,-46 -16,-47 Q-8,-48 -3,-39 Q-8,-59 7,-52 Q17,-48 11,-34","FFCC22",Black,3.5);
                Shape("M-14,-21 Q-22,-34 -10,-37 Q-8,-41 5,-39 L13,-30 Z","FFCC22");
            }
            At(-20,12,1,cheer?43+30*flap:8+14*flap);
            Shape("M10,-4 C-2,-17 -17,-10 -36,-18 Q-40,-9 -31,-4 Q-36,0 -25,6 Q-29,14 -13,16 Q10,16 10,-4Z","FBAD17",Black,3.5);
            Shape("M7,-3 Q-6,-13 -31,-13 Q-30,-5 -20,-3 Q-12,10 5,5Z","FFDC3A");
            Curve(-16,-4,-4,2,0,-1,"CC6A19",2.2);Pop();
            if(hurt){
                Line(7,-9,19,3,Black,4);Line(19,-9,7,3,Black,4);
            }else if(cheer||tick%20>19.2){
                Curve(5,-1,13,-15,21,-1,Black,4);
            }else{
                Oval(14,-6,9.6,12.5,White,Black,3.3);Oval(17,-5,5.5,8.5,Black);
                Dot(15,-9,2.4,White);
            }
            Oval(0,6,6.7,3.3,"FB812C");
            At(29,6,1,cheer?-12:flap2*3);
            if(cheer){
                Shape("M-4,0 Q15,7 24,-1 C21,29 6,32 -4,0Z","89291B",Black,3);
                Curve(6,13,14,6,19,8,"FF7061",4.6);
            }
            Shape("M-6,-2 Q-1,-6 6,-4 Q17,-2 26,-9 C30,6 13,14 -3,7 Q-7,3 -6,-2Z","FF7423",Black,3.5);
            Curve(-2,2,13,6,22,-2,"A03414",2.3);Dot(6,-1,1.9,"963114");Pop();
            if(pilot){
                string hat=Helmets[color%5];
                Shape("M-36,-1 C-46,-51 -3,-66 24,-46 Q37,-37 40,-20 Q7,-27 -12,-11 L-15,1 Q-25,13 -36,-1Z",hat,Black,4);
                Shape("M-26,-11 Q-37,-37 -5,-47 Q-27,-27 -26,-11Z","84FFFFEF");
                Shape("M-7,-50 L1,-52 Q14,-44 19,-24 L9,-22 Q7,-39 -7,-50Z",Paper);
                Shape("M4,-50 L10,-48 Q22,-39 25,-24 L20,-24 Q16,-41 4,-50Z",Paper);
                Line(-35,-23,21,-38,Black,9);Line(-35,-23,22,-38,"8A4B2A",4);
                At(11,-37,1,-8);
                Oval(18,4,10.8,12,"A56835",Black,3.5);Oval(19,4,7.2,9,"6FD5E2",Black,2.8);
                Oval(-4,0,15,15,"AC6638",Black,3.8);Oval(-4,0,10.4,10.5,"315F72",Black,2.7);
                Shape("M-13,2 L-4,-10 Q4,-9 6,-4 L-5,7 Q-13,7 -13,2Z","68C9E0");
                Line(-9,-3,-5,-6,White,3.4);Line(17,-1,20,-3,White,2.6);Pop();
                Dot(-25,-6,10,"8E3B29",Black,3.3);Star(-25,-6,7.1,Gold);
                if(!cheer&&!hurt)Line(6,-19,22,-14,Black,3.7);
            }
            Pop();
        }
        void Roll(double x,double y,double size,double spin){
            At(x,y,size/29.0,spin);
            Dot(0,2,28,"BD6421",Black,4);Dot(0,-2,26,Gold,Black,3.3);
            Dot(0,-2,22,"FFDC53","D88418",2.6);
            for(int i=0;i<5;i++){double u=i*1.256637;Dot(13*Cos(u),-2+13*Sin(u),5.8,"8A441D");Dot(13*Cos(u),-3+13*Sin(u),4.8,"4D331E");}
            Dot(0,-2,4.9,"C27113");Dot(0,-2,2.2,Paper);
            Curve(-22,-11,-13,-26,2,-25,"FFF5BE",3.3);Pop();
        }
        void Cage(double t,bool miniature){
            Box(-46,-45,92,95,Black,10);
            Box(-42,-40,84,82,"5A342A",6);
            Box(-38,-36,76,70,"232737",6);
            for(int i=-1;i<=1;i++)Line(i*25,-39,i*25,31,"576373",6);
            Bird(1,3+Sin(t*.5)*2,.565,Sin(t*.6)*8,t,false,true,false,false);
            for(int i=-1;i<=1;i+=2){
                Box(i*37-6,-39,12,75,"B03828",2,Black,3);Line(i*37-2,-34,i*37-2,23,"FF9C4E",3);
            }
            Box(-50,-50,100,19,Red,4,Black,4);
            Box(-50,28,100,22,"BE3328",4,Black,4);
            Line(-42,-44,40,-44,"FF9570",3);Line(-43,34,43,34,Coral,3);
            for(int i=-1;i<=1;i+=2)for(int j=-1;j<=1;j+=2)Dot(39*i,39*j,3.2,Paper,Black,1.6);
            Box(-10,17,20,19,null,8,Black,7);Box(-10,17,20,19,null,8,"F6DB9B",3.5);
            Box(-16,25,32,25,Gold,5,Black,3.5);
            Dot(0,35,4,Black);Line(0,38,0,42,Black,4);
            if(!miniature){
                At(0,-73+4*Sin(t*.6),1,0);
                Poly(Gold,Black,3,-14,-5,0,6,14,-5,14,3,0,15,-14,3);Pop();
            }
        }
        void Barrel(){
            Box(-34,-41,68,82,"C62924",13,Black,4);
            Box(-26,-35,43,70,Red,6);
            Line(-18,-31,-18,26,"FF8962",6);
            Line(24,-28,24,27,"941D1A",4);
            for(int j=-1;j<=1;j+=2){
                Box(-37,32*j-7,74,14,"30475A",4,Black,3.5);
                Line(-30,32*j-3,25,32*j-3,"8896A1",3);
                Dot(-23,32*j,2.5,Cream);Dot(22,32*j,2.5,Cream);
            }
            Box(-35,-15,70,30,Gold,2,Black,3);Stripe(-34,-14,68,27,"462729");
            At(0,0,1,-8);Box(-27,-14,54,28,Red,4,Black,3);
            Txt("TNT",0,1,23,White,0,2);Pop();
        }
        void Glove(){
            Box(-38,-15,20,32,Gold,5,Black,4);
            Line(-31,-9,-31,10,Paper,4);
            Shape("M-21,-14 Q-24,-26 -12,-31 C5,-38 36,-30 36,-18 Q40,-9 35,-4 Q44,3 34,12 Q37,24 25,27 Q12,33 -8,27 Q-24,24 -21,12Z","D83323",Black,4.5);
            Shape("M-20,-13 Q-17,-30 6,-30 Q34,-30 34,-14 Q21,-5 0,-2Z","FF6446");
            Shape("M-18,-8 C-13,-24 7,-12 11,-5 C16,1 10,8 1,6 Q-6,5 -10,10",Red,Black,3.7);
            Line(23,-4,34,-5,Black,3);Line(25,10,34,10,Black,3);
            Curve(-8,-23,3,-29,18,-22,"FFDBC2",4);
        }
        void Bomb(double t){
            At(0,0,.98,15);
            Curve(10,-25,15,-45,31,-36,Black,7);
            Curve(10,-25,15,-45,31,-36,"E18A37",3);
            Star(31,-35,10+Sin(t)*3,Gold,Red,2.5,8,.4);
            Box(-3,-29,23,15,"6E7689",3,Black,3);
            Dot(0,5,29,"172738",Black,4);Dot(-5,0,22,"39475A");Oval(-11,-9,8,4,"97ADB9");
            Star(3,7,19,Coral,null,0,9);Star(3,7,12,Gold,null,0,7);
            Pop();
        }
        void Ghost(double x,double y,double z,double t){
            At(x,y,z,-9);
            Shape("M-28,9 C-30,-37 22,-50 30,-9 C35,4 26,20 37,31 Q26,37 15,27 Q1,44 -8,29 Q-18,36 -34,31 Z","BE9DFF",Black,4);
            Shape("M-23,4 Q-18,-31 7,-25 Q-11,-17 -12,0Z",White);
            Oval(0,-1,5,8,Black);Oval(17,-3,5,8,Black);
            Oval(11,10,10,5,Gold,Black,2.5);
            Spark(-28,-22,9,Paper);Pop();
        }
        void ToolArt(Trick k,double x,double y,double z,double angle,double t){
            At(x,y,z,angle);
            switch(k){
                case Trick.Punch:Glove();break;
                case Trick.Boom:Bomb(t);break;
                case Trick.Split:
                    Bird(-16,-10,.43,-28,t,false,true);Bird(17,-10,.43,22,t,false);Bird(1,11,.54,-3,t,false);break;
                default:Ghost(0,0,1,t);break;
            }
            Pop();
        }
    }
}
