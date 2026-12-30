using System;
namespace Foley
{
    sealed partial class Game
    {
        void Guide(){
            Studio();Heading("怎么玩","按住鼠标左键瞄准，松手发射。飞行中点一下就能定格。");
            Box(76,146,1448,201,Dark,15,"65828C",3);
            Bird(180,248,1.23,-12,clock*4,true,false,false,false,Save.Helmet);
            for(int i=0;i<8;i++){
                double u=i/7.0;
                Dot(278+213*u,224-40*Sin(u*Math.PI),5+Cos(i),Paper);
            }
            At(565,247,1.1);Cage(clock*5,true);Pop();
            Txt("一发救出全部小鸭",691,204,34,Gold,-1);
            Txt("场内按住左键，移动鼠标改变方向和力度。白点预测飞行，金点预估碰撞后的位置。",691,261,22,Paper,-1,0,765);
            Txt("撞击、爆炸和飞出的道具都能打开红笼。带走全部金胶片，少用贴纸，争取三星。",691,306,22,Sky,-1,0,765);
            for(int i=0;i<4;i++){
                double x=76+i*367;
                Box(x,381,346,217,Dark,12,"4A6E7C",2);
                ToolArt((Trick)i,x+62,441,1.02,i==0?-17:0,clock*5);
                Txt(Levels.Tools[i],x+120,439,28,Levels.Paint[i],-1);
                string body=Levels.About[i];
                int n=Math.Min(body.Length,i==1?14:13);
                Txt(body.Substring(0,n),x+28,514,21,Paper,-1);
                Txt(body.Substring(n),x+28,551,21,Paper,-1);
            }
            Txt("音效贴纸",82,656,26,Gold,-1);
            Txt("点选贴纸再点场内，或直接拖入。拖箭头调整拳套方向，右键回收。浅色圆圈是触发范围。",270,656,22,Paper,-1);
            Txt("倒带改拍",82,711,26,Sky,-1);
            Txt("拖时间线回到撞墙之前，放个新机关，按空格续拍。按 R 重来会保留贴纸，退格键可清场。",270,711,22,Paper,-1);
            Txt("Z 倒带     ·     Tab 变速     ·     H 提示     ·     M 静音     ·     F11 全屏     ·     Esc 返回",83,818,21,Muted,-1);
            Button("back","知道了",1247,775,274,75,Gold,"check");
        }
        void Options(){
            Studio();Heading("放映设置","可随时切换速度。各档的碰撞和得分完全一致。");
            Box(127,158,853,609,Dark,16,"617E86",3);
            string[] label={"背景音乐","拟音与反馈","放映速度","显示尾迹","减弱动态效果","全屏显示"};
            string[] keys={"mus","fx","speed","path","slow","full"};
            for(int i=0;i<6;i++){
                double y=219+i*97;
                Txt(label[i],190,y,27,Cream,-1);
                if(i<=1){
                    Button(keys[i]+"-","−",465,y-28,60,53);
                    for(int j=0;j<10;j++)Box(553+26*j,y-15,20,30,(i==0?Save.Music:Save.Effects)>j?(i==0?Gold:Sky):"365363",3);
                    Button(keys[i]+"+","+",842,y-28,60,53);
                }else{
                    bool enabled=i==2||i==3&&Save.Trail||i==4&&Save.Reduced||i==5&&Save.Full;
                    Button(keys[i],i==2?speedNames[tempo]:enabled?"开启":"关闭",642,y-29,258,55,enabled?Sky:null,enabled?(i==2?"play":"check"):"",23);
                }
                if(i!=5)Line(179,y+48,925,y+48,"3E5A67",2);
            }
            Box(1013,158,451,609,Dark,16,"617E86",3);
            Txt("替身鸭的头盔",1238,224,32,Gold);
            Bird(1238,383,2.13,-7,clock*4,true,false,false,true,Save.Helmet);
            Txt(Hats[Save.Helmet],1238,528,29,Paper);
            Button("hat","换一顶",1105,577,263,61,Gold,"next",25);
            int next=1;while(next<5&&Save.TotalStars>=Prices[next])next++;
            Txt(next<5?"再拿 "+(Prices[next]-Save.TotalStars)+" 颗星，解锁「"+Hats[next]+"」":"五顶头盔全部解锁",1238,704,22,Muted);
            TextButton("sound",Save.Mute?"取消静音":"全部静音",132,821,222,Save.Mute?"mute":"sound");
            if(!mixer.Ready&&host!=null)Txt("音频设备未就绪，仍可正常游玩",682,825,22,Gold);
            Button("back","完成",1190,797,271,60,Sky,"check");
        }
        void Credits(){
            Cover(poster,0,0,1600,900);
            Gradient(0,0,1154,900,"FE071826","000C1822",false);
            Slash(80,85,336,59,Coral);Txt("FOLEY  RESCUE",247,115,29,Ink,0,3);
            Type(Save.Completed==32?"全体杀青！":"片场爆破鸭",93,245,85,Gold,Black,7,0,-6,-1);
            Txt("特技指导    /    你",98,365,31,Paper,-1);
            Txt("主演    /    一只脾气很大的橡皮鸭",98,432,28,Paper,-1);
            Txt("原画与音频    /    ImageGen  +  Sound",98,506,23,Muted,-1);
            Txt("营救成功   "+Save.Completed+" / 32        已获星星   "+Save.TotalStars+" / 96",98,614,25,Sky,-1);
            Button("home","主菜单",95,730,206,72,null,"back");
            Button("book","继续挑战",333,730,236,72,Gold,"book");
        }
    }
}
