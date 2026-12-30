using System;
namespace Foley
{
    sealed partial class Game
    {
        void Icon(string key,double x,double y,double size,string c){
            At(x,y,size/24.0);
            switch(key){
                case "play":Poly(c,c,2.2,-12,-18,17,0,-12,18);break;
                case "pause":Box(-14,-17,10,34,c,2);Box(4,-17,10,34,c,2);break;
                case "back":case "next":
                    At(0,0,key=="back"?1:-1);
                    Line(-18,0,17,0,c,5);Line(-18,0,-4,-14,c,5);Line(-18,0,-4,14,c,5);Pop();break;
                case "rewind":
                    Tri(c,-21,0,-3,-16,-3,16);Tri(c,-1,0,17,-16,17,16);break;
                case "undo":case "redo":case "retry":
                    At(0,0,key=="redo"?-1:1);
                    Shape("M-13,-9 A16,16 0 1 1 -15,6",null,c,4.8);
                    Poly(c,c,2,-19,-18,-20,-4,-6,-4);Pop();break;
                case "full":
                    for(int i=0;i<4;i++){
                        At(0,0,1,i*90);Line(-17,-6,-17,-16,c,4);Line(-17,-16,-7,-16,c,4);Pop();
                    }
                    break;
                case "sound":case "mute":
                    Poly(c,c,1.6,-19,-7,-12,-7,-3,-16,-3,16,-12,7,-19,7);
                    if(key=="mute"){Line(6,-7,19,7,c,4);Line(6,7,19,-7,c,4);}
                    else {Curve(5,-8,15,0,5,8,c,3.6);Curve(12,-15,30,0,12,15,c,3.6);}break;
                case "set":
                    for(int i=0;i<8;i++){At(0,0,1,i*45);Line(14,0,18,0,c,7);Pop();}
                    Dot(0,0,12.7,null,c,6.3);Dot(0,0,3.3,c);break;
                case "close":Line(-13,-13,13,13,c,5);Line(-13,13,13,-13,c,5);break;
                case "check":Line(-16,0,-5,12,c,5.5);Line(-5,12,17,-12,c,5.5);break;
                case "plus":Line(-15,0,15,0,c,5);Line(0,-15,0,15,c,5);break;
                case "delete":
                    Box(-13,-9,26,27,null,3,c,4);Line(-17,-12,17,-12,c,4);Line(-6,-18,6,-18,c,4);
                    Line(-5,-3,-5,11,c,3);Line(5,-3,5,11,c,3);break;
                case "book":
                    Box(-19,-7,38,26,null,3,c,4);
                    Box(-20,-10,40,6,c);At(-19,-12,1,-13);Stripe(0,-7,37,7,c);Box(-1,-8,40,9,null,1,c,2);Pop();break;
                case "plusbox":
                    Box(-18,-17,36,34,null,4,c,3.5);
                    Line(-10,0,10,0,c,4);Line(0,-10,0,10,c,4);break;
                case "edit":
                    At(0,0,1,41);Box(-7,-19,14,30,c,2);Tri(c,-7,13,7,13,0,23);Pop();break;
                case "star":Star(0,0,22,c);break;
                case "export":case "import":
                    At(0,0,1,key=="export"?0:180);
                    Line(0,-18,0,8,c,4);Line(0,8,-10,-2,c,4);Line(0,8,10,-2,c,4);
                    Line(-17,8,-17,17,c,4);Line(-17,17,17,17,c,4);Line(17,17,17,8,c,4);Pop();break;
                case "help":Txt("?",0,-1,38,c,0,3);break;
                case "power":
                    Shape("M-10,-12 A16,16 0 1 0 10,-12",null,c,4.5);Line(0,-19,0,-3,c,4.8);break;
            }
            Pop();
        }
        bool Button(string id,string label,double x,double y,double w,double h,string fill=null,string icon="",double type=26){
            bool on=Hot(id,x,y,w,h);
            string c=fill!=null?Black:Paper;
            string surface=fill==null?(on?"34586A":"1F3C4B"):(on?White:fill);
            At(x,y+(on?-3:0));
            Box(1,6,w,h,fill!=null?"B05224":"071420",10,Black,3);
            Box(0,0,w,h,surface,10,fill!=null?Black:on?Gold:"6F8D93",3);
            Line(10,4,w-11,4,fill==null?"304D55":"94FFFFFF",2.2);
            double fw=Words(label,type,c,0).Width;
            if(icon.Length>0)Icon(icon,(w-Math.Min(fw,w-type*2.7))*.5-type*.7,h/2,type*.77,c);
            Txt(label,w/2+(icon!=""?type*.73:0),h*.49,type,c,0,0,w-(icon!=""?type*2.34:20));
            Pop();return on;
        }
        void RoundButton(string id,string icon,double x,double y,double r=29,string fill=null){
            bool h=Hot(id,x-r-3,y-r-3,r*2+6,r*2+6);
            Dot(x,y+4,r+1,Black);
            Dot(x,y-(h?2:0),r,h?Paper:fill??"E7193442",h||fill!=null?Black:"729292",2.5);
            Icon(icon,x,y-(h?2:0),r*.68,h||fill!=null?Black:White);
        }
        void TextButton(string id,string label,double x,double y,double span,string icon="",double sz=24){
            bool h=Hot(id,x,y-26,span,52);
            string c=h?Gold:Paper;
            if(icon.Length>0)Icon(icon,x+20,y,20,c);Txt(label,x+(icon.Length>0?47:0),y,sz,c,-1);
            if(h)Line(x+41,y+22,x+span-10,y+22,c,3);
        }
        void Rating(double x,double y,int n,double size){
            for(int i=-1;i<=1;i++){
                double dx=x+i*size*2.25,dy=y+Math.Abs(i)*size*.16;
                Star(dx,dy+2,size,i+1<n?Gold:"2D4354",Black,3,5,.52,i*.22);
                if(n>i+1){
                    Star(dx,dy,size*.81,Gold,null,0,5,.5,i*.22);
                    Line(dx-size*.3,dy-size*.08,dx-size*.01,dy-size*.48,"FFFCB3",Math.Max(1.8,size*.135));
                }else Star(dx,dy+1,size*.85,null,"6B868E",1.5,5,.52,i*.22);
            }
        }
        void Studio(){
            Gradient(0,0,VW,VH,"123444","071723");
            for(int i=0;i<28;i++){
                double a=i*Math.PI/14;
                Tri("0A81C4B1",805,493,805+Cos(a)*1100,493+Sin(a)*1100,805+Cos(a+.115)*1100,493+Sin(a+.115)*1100);
            }
            for(int i=0;i<40;i++){Box(i*41,10,26,11,"2A6F858F",3);Box(i*41,878,26,11,"276F858F",3);}
        }
        void Heading(string label,string hint=""){
            RoundButton("back","back",78,79,30);
            Txt(label,137,78,44,Paper,-1);
            Txt(hint,1514,78,23,"B0CAD0",1,0,790);
        }
    }
}
