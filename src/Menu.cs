using System;
namespace Foley
{
    sealed partial class Game
    {
        void Home(){
            Cover(poster,0,0,1600,900);
            for(int i=0;i<13&&!Save.Reduced;i++){
                double a=(clock*.34+i*.819)%1;
                double x=713+(i*521)%858+Sin(i+a*3)*24;
                Op(Sin(a*Math.PI)*.84);Spark(x,877-a*351,4+(i%5)*2,i%3==0?Coral:Paper);Pop();
            }
            At(89,105,1,-6);
            Slash(-3,-31,396,54,Black,12);
            Slash(-3,-34,389,52,Coral,12);
            Txt("FOLEY  RESCUE",184,-9,33,Black,0,3);
            for(int j=0;j<3;j++){Line(29+9*j,-16,29+9*j,1,Black,4);Line(325+9*j,-17,325+9*j,1,Black,4);}
            Pop();
            At(111,221,1,-6);
            Type("片场",4,18,134,Ink,Ink,15,0,-10,-1);
            Type("片场",0,8,134,Coral,Coral,5,0,-10,-1);
            Type("片场",0,-2,134,White,White,2,0,-10,-1);
            Type("爆破鸭",-15,181,158,Ink,Ink,15,0,-10,-1);
            Type("爆破鸭",-20,174,158,Coral,Coral,4,0,-10,-1);
            Type("爆破鸭",-20,163,158,Gold,Gold,1.9,0,-10,-1);
            At(374,25,1,12);
            Tri(Coral,-53,5,-15,-50,5,-40);Tri(Gold,-45,11,46,-18,49,7);Tri(Coral,-36,20,12,25,11,42);Pop();
            Spark(502,102,24,Paper);Spark(-40,-29,17,Paper);Pop();
            bool on=Hot("start",87,491,501,117);
            At(92,513+(on?-6:0),1,-3);
            Box(1,10,474,103,"CC4F1D",12,Black,6);
            Box(0,0,474,103,on?White:Gold,12,Black,5);
            Box(9,9,456,85,null,8,"9B70381A",2.5);
            Dot(0,52,13,Ink);Dot(474,52,13,Ink);
            for(int j=0;j<7;j++)Line(358,12+j*12,358,18+j*12,Black,2.5);
            Icon("play",58,52,33,Ink);
            Type(Save.Completed==0?"开始营救":"继续营救",216,50,50,Black,Black,1.8,0,-5);
            Txt("SCENE",411,31,17,Ink,0,3);Txt(Pad(Save.Next+1),411,67,42,Ink,0,2);
            Pop();
            Button("book","挑选关卡",92,654,177,75,null,"book",23);
            Button("random","随机片场",281,654,177,75,Gold,"star",23);
            Button("slots","自建片场",470,654,177,75,Sky,"plusbox",23);
            TextButton("guide","怎么玩",90,800,143,"help",24);
            TextButton("settings","设置",259,800,113,"set");
            TextButton("quit","退出",408,800,115,"power");
            RoundButton("sound",Save.Mute?"mute":"sound",1452,61,28);
            RoundButton("full","full",1530,61,28);
            if(Save.Completed>0){
                At(1163,820,1,-2);Box(0,-28,354,60,"E60B1925",12,Black,3);
                Txt("已救援    "+Save.Completed+" / 32",94,2,23,Paper);
                Star(211,0,18,Gold);Txt(Save.TotalStars+" / 96",285,2,23,Gold,0,3);Pop();
            }
        }
        void Preview(Level m,double x,double y,double width,double height){
            Clip(x,y,width,height,9);
            double z=width/1600;
            At(x,y+(height-820*z)*.5,z);
            Board(m,null,null,2.1,true,false);
            Pop(2);
        }
        void Book(){
            Studio();Heading("挑选关卡","救援   "+Save.Completed+" / 32       ·       星星   "+Save.TotalStars+" / 96");
            for(int j=0;j<4;j++){
                double x=72+j*369;
                bool h=Hot("theme/"+j,x,148,349,65);
                bool s=j==chapter;
                Box(x,148,349,65,s?Levels.Colors[j]:h?"335366":Dark,9,s?Black:h?Gold:"557486",3);
                Txt("0"+(j+1),x+49,180,28,s?Black:Levels.Colors[j],0,2);
                Txt(Levels.Sets[j],x+168,180,28,s?Black:Paper);
                int total=0;for(int i=0;i<8;i++)total+=Save.Results[j*8+i].Stars;
                Star(x+264,180,15,s?Black:Gold);Txt(total.ToString(),x+306,180,25,s?Black:Paper,0,3);
            }
            for(int i=0;i<8;i++){
                int n=chapter*8+i;
                double x=72+i%4*369,y=245+i/4*273;
                Credit q=Save.Results[n];Level map=Levels.All[n];
                bool hot=Hot("start/"+n,x,y,349,250);
                string edge=hot?White:n==Save.Next?Gold:"3E6270";
                Box(x,y+7,349,250,Black,10);
                Box(x,y,349,250,hot?"274B58":Dark,10,edge,3);
                Preview(map,x+3,y+3,343,161);
                Box(x+12,y+13,58,38,Black,6);
                Txt(Pad(n+1),x+41,y+32,26,White,0,2);
                Txt(map.Title,x+17,y+193,25,Paper,-1,0,218);
                Rating(x+282,y+192,q.Stars,16);
                Txt(q.Stars>0?"最佳    "+q.High:q.Plays>0?"再试一次":n==Save.Next?"下一场":"未开拍",x+18,y+228,18,n==Save.Next?Gold:Muted,-1);
                if(q.Best!=null){
                    if(Hot("watch/"+n,x+224,y+208,120,40))Box(x+221,y+211,118,34,"406576",5);
                    Icon("play",x+252,y+227,13,Sky);Txt("回放",x+296,y+227,19,Sky);
                }
            }
            Txt("所有关卡都可直接试玩    ·    左右键切换片场",75,828,22,"ACC9C9",-1);
            TextButton("credits","制作名单",895,827,165,"star",22);
            Button("random","随机片场",1095,799,205,54,Gold,"star",22);
            Button("slots","自建片场",1322,799,205,54,Sky,"plusbox",22);
        }
        void ExitBox(){
            zones.Clear();Box(0,0,1600,900,"A4081723");
            Box(466,285,668,342,Dark,18,Paper,3);
            Txt("今天收工？",800,369,46,Gold);
            Txt(Save.OK?"进度与最佳录像已在本机保存。":"存档写入失败，请检查文件夹的写入权限。",800,441,24,Cream);
            Button("back","继续玩",528,502,255,71,Gold,"play");
            Button("close","退出",811,502,254,71,null,"power");
        }
    }
}
