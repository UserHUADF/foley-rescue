using System;
using System.Collections.Generic;

namespace Foley
{
    sealed partial class Game
    {
        const double timeX=881,timeW=483;
        // Optional director's mark: only the aim point, never automatic controls.
        static readonly V[] DirectionIdeas={
            new V(1130,-471),
            new V(1130,-461),
            new V(1130,-522),
            new V(857,-486),
            new V(857,-222),
            new V(974,-505),
            new V(857,-440),
            new V(1130,-442),
            new V(1130,-535),
            new V(1013,-793),
            new V(857,-317),
            new V(740,-643),
            new V(974,-586),
            new V(779,-427),
            new V(1091,-538),
            new V(1052,-656),
            new V(1130,-301),
            new V(1052,-315),
            new V(1130,-32),
            new V(974,-390),
            new V(1169,-520),
            new V(1169,-305),
            new V(1052,-354),
            new V(896,-241),
            new V(1052,-695),
            new V(1052,-556),
            new V(1091,-641),
            new V(1052,-681),
            new V(1052,-564),
            new V(1091,-664),
            new V(857,-532),
            new V(974,-764)
        };
        V pathV;
        int pathHash;
        List<V> dots=new List<V>();
        int firstContact;
        void Project(V speed){
            if(speed.Len<55)return;
            int fingerprint=Map.ID*1009+Map.Parts.Count;
            foreach(Stamp? k in film.Plan.Slots)if(k.HasValue){
                var s=k.Value;fingerprint=unchecked((fingerprint*131)^(int)(s.P.X+s.P.Y*37+s.Angle*193+(int)s.Type*17));
            }
            if((speed-pathV).Squared<.15&&fingerprint==pathHash)return;
            pathV=speed;pathHash=fingerprint;
            dots.Clear();firstContact=-1;
            Take t=film.Plan.Clone();t.Velocity=speed;
            World w=new World(Map,speed,true);
            for(int i=1;i<=104&&!w.Over;i++){
                w.Step(t);
                if(firstContact<0&&w.Events!=null)foreach(Flash e in w.Events){
                    if(e.H!=Hit.Shot&&e.H!=Hit.Reel)firstContact=i;
                }
                if(i%2==0)dots.Add(w.Cast[0].P);
                if(firstContact>0&&i>firstContact+23)break;
            }
        }
        void Overlay(){
            if(Cinematic||mode==Mode.End)return;
            V p=Map.Origin;
            bool point=InField&&hotStamp<0&&chosenTool<0&&!dragging&&!sliding;
            if(mode==Mode.Ready&&chosenTool<0&&!dragging){
                bool preview=aiming||point;
                V v=preview?AimAt(pointer):film.Plan.Velocity;
                if(v.Len>80){
                    Project(v);
                    for(int i=0;i<dots.Count;i++){
                        bool post=firstContact>0&&(i+1)*2>=firstContact;
                        if(post&&i%2==1)continue;
                        var o=dots[i];
                        Dot(o.X,o.Y,(i%3==0?6:4)*(post?.74:1),post?Gold:Paper,"CA162434",2);
                    }
                    if(aiming||point){
                        var aim=p+v/2.75;
                        Line(p.X+v.Unit.X*51,p.Y+v.Unit.Y*51,aim.X,aim.Y,"99313C41",2.5);
                        Dot(aim.X,aim.Y,22,null,Ink,6);Dot(aim.X,aim.Y,22,null,Gold,3);
                        for(int i=0;i<4;i++){
                            At(aim.X,aim.Y,1,i*90);Line(16,0,30,0,Ink,5);Line(16,0,30,0,White,2.5);Pop();
                        }
                        double x=Limit(aim.X,125,1475),y=Limit(aim.Y+59,136,692);
                        Box(x-80,y-19,160,38,Black,8);
                        Txt("力度   "+(int)(v.Len/12.9+.01)+"%",x,y,20,Gold);
                    }
                }else if(film.Plan.Velocity.Len<50){
                    Ring(p.X,p.Y,48+Sin(clock*3)*2,Paper,3.3,13,clock*.21,.6);
                    Arrow(p.X+49,p.Y-24,-27,64,Gold,6);
                }
            }
            if(dragging||chosenTool>=0&&InField){
                Stamp k=dragging?pending:new Stamp((Trick)chosenTool,pointer,-36,film.Cursor);
                Op(.88);
                if(k.Type==Trick.Boom){
                    Dot(k.P.X,k.P.Y,214,"30FE742F");Ring(k.P.X,k.P.Y,214,Gold,2,45,clock*.1);
                }
                Sticker(k,-1,0,clock*4,false,true);Pop();
            }
            if(help&&mode==Mode.Ready&&(Map.ID==-2||Map.ID>=0&&Map.ID<32)){
                V target=p+directorPoint/2.75;
                Ring(target.X,target.Y,24,Black,7,12);
                Ring(target.X,target.Y,24,Sky,4,12);
                Dot(target.X,target.Y,5,Paper,Black,2);
                Box(target.X-65,target.Y-71,130,35,Black,6);
                Txt("参考方向",target.X,target.Y-54,21,Sky);
            }
            string hint="";
            if(chosenTool>=0)hint=Levels.About[chosenTool];
            else if(hotStamp>=0&&film.Plan.Slots[hotStamp].HasValue){
                hint=film.Plan.Slots[hotStamp].Value.Type==Trick.Punch?"拖动拳套移位，拖箭头或滚轮转向，右键收回。":"拖动贴纸移位，右键收回。";
            }else if(mode==Mode.Hold)hint="已定格    ·    放贴纸改路线，点空白处继续";
            else if(mode==Mode.Ready&&!aiming)
                hint=help&&(Map.ID==-2||Map.ID>=0&&Map.ID<32)?"瞄准青色圆圈试试。贴纸和障碍还会改变后续路线。":Map.Hint;
            if(hint!=""&&!aiming){
                double width=Math.Min(950,Words(hint,22,Cream,0).Width+50);
                double cx=800;
                foreach(Body b in Now.Items){
                    if(!b.Gone&&b.P.Y-b.HY<180&&Math.Abs(b.P.X-800)<width*.5+b.HX+9){cx=42+width*.5;break;}
                }
                Box(cx-width*.5,109,width,46,"EF0B1F2B",9,"A0FFE3AA",1.8);
                Txt(hint,cx,132,22,Paper,0,0,width-26);
            }
        }
        void Top(){
            Box(0,0,1600,84,Ink);
            RoundButton("back","back",54,41,26);
            RoundButton("retry","retry",129,41,26);
            RoundButton("settings","set",1547,41,26);
            RoundButton("sound",Save.Mute?"mute":"sound",1477,41,26);
            RoundButton("guide","help",1407,41,26);
            bool sandbox=Map.ID<0;
            string index=Map.ID==-2?"随机":Map.ID>=32||sandbox?"自制":Pad(Map.ID+1);
            Line(185,16,185,68,"34505D",2);
            if(Cinematic)Txt("回放",241,42,25,Sky);
            else if(Map.ID>=32||sandbox)Txt(index,242,42,23,Gold);
            else Txt(index,242,42,43,Gold,0,2);
            Txt(Map.Title,300,42,30,Paper,-1,0,Map.ID==-2?193:320);
            if(Map.ID==-2&&!Cinematic)Button("keep",favorite>=0?"已收藏":"收藏",519,18,127,44,favorite>=0?Sky:Gold,"star",19);
            Bird(716,42,.45,-6,0,false);
            Txt(Now.Rescued+" / "+Map.Targets,757,42,26,Paper,-1,3);
            Roll(944,42,19,0);
            Txt(Now.Rolls+" / "+Map.Rolls,977,42,25,Paper,-1,3);
            Txt(Now.Score.ToString("00000"),1305,42,39,Gold,1,2);
            Line(1351,16,1351,68,"34505D",2);
        }
        void Tray(){
            Box(0,744,1600,156,"0B1D2A");Line(0,745,1600,745,Black,4);
            if(!Cinematic){
                Txt("音效贴纸",28,775,23,Cream,-1);
                int left=Map.Budget-film.Plan.Count;
                for(int j=0;j<Map.Budget;j++)Dot(159+23*j,775,7,j<left?Gold:"466372",Ink,1);
                string tip=chosenTool>=0?"点击场内放置    /    右键取消":Map.Budget==0?"纯靠抛物线":mode==Mode.Hold?"碰到贴纸就会触发，按空格继续":"点选或拖到场内   ·   右键收回";
                Txt(tip,786,775,19,Muted,1,0,464);
                for(int k=0;k<4;k++){
                    double x=26+196*k;
                    bool open=Map.Has((Trick)k);
                    bool h=open&&Hot("stamp/"+k,x,800,183,79);
                    bool selected=chosenTool==k;
                    string accent=Levels.Paint[k];
                    if(!open)Op(.46);
                    Box(x,805,183,79,Black,10);
                    Box(x,799,183,79,selected?accent:h?"37515D":"1B3745",10,selected||h?accent:"415D6A",2.5);
                    ToolArt((Trick)k,x+43,838,.79,k==0?-18:0,h?clock*6:1);
                    Txt(Levels.Tools[k],x+127,838,22,selected?Black:open?White:Muted,0,0,97);
                    if(!open)Pop();
                }
            }else{
                Txt("成片回放",46,794,30,Gold,-1);
                Txt("拖动时间线逐帧检查，导出时保留全部动作和音效。",47,852,21,Paper,-1,0,635);
                Button("export","导出 MP4",554,778,220,68,Gold,"export",23);
            }
            Line(823,772,823,875,"365361",2);
            int total=sliding?slideRange:Math.Max(1,film.End);double d=Limit(film.Cursor/(double)total);
            Txt(Cinematic?"回放":mode==Mode.Hold?"已定格":mode==Mode.Flight?"拍摄中":"时间线",timeX,778,22,mode==Mode.Flight?Coral:Sky,-1);
            Txt(film.End>0?"向左拖动倒带":mode==Mode.Ready&&film.Plan.Velocity.Len>30?"可按原角度再来一次":"按住瞄准，松手发射",timeX+timeW,778,19,Muted,1);
            Box(timeX,808,timeW,11,"375160",6);
            if(film.End>0){
                bool on=Hot("seek",timeX-12,791,timeW+24,46);
                Box(timeX,808,Math.Max(1,timeW*d),11,Gold,6);
                for(int i=0;i<film.End;i++){
                    var l=film.Frames[i].Events;if(l==null)continue;
                    foreach(Flash fx in l)if(fx.H==Hit.Saved)Dot(timeX+timeW*i/total,813,7,Sky,Black,2);
                }
                Dot(timeX+timeW*d,813,on||sliding?15:12,Paper,Black,3);
            }
            for(int j=0;j<13;j++)Line(timeX+j*timeW/12,827,timeX+j*timeW/12,831,"536F7B",2);
            TextButton("speed",speedNames[tempo],870,861,154,"play",20);
            if(Cinematic||film.End>0)TextButton("rewind","倒带",1062,861,143,"rewind",20);
            if(!Cinematic&&film.Plan.Count>0)TextButton("clear","清场",1240,861,146,"delete",20);
            string text=mode==Mode.Ready?(film.Plan.Velocity.Len>50?"再发射":"瞄准"):mode==Mode.Hold||mode==Mode.Watch?"继续":"定格";
            if(mode==Mode.Ready&&film.Plan.Velocity.Len<50){
                if(Map.ID==-2||Map.ID>=0&&Map.ID<32)Button("tip",help?"收起":"提示",1405,789,166,75,Gold,"help");
                else Button("guide","玩法",1405,789,166,75,Gold,"help");
            }else Button("toggle",text,1405,789,166,75,Gold,text=="定格"?"pause":"play",25);
        }
        void Shoot(){
            Playfield(film,false,linger);Top();Tray();
            if(mode==Mode.End||mode==Mode.ReplayEnd){
                zones.Clear();
                if(age<.62&&!Save.Reduced)return;
                EndPanel();
            }
        }
        void EndPanel(){
            bool success=Now.Victory,watching=Cinematic;
            Op(Save.Reduced?1:Ease((age-.62)/.18));Box(0,0,1600,900,"9F061420");
            At(800,451,Save.Reduced?1:.91+.09*Ease((age-.62)/.2));
            Box(-476,-299,952,614,Black,17);
            Box(-476,-311,952,614,Dark,17,Cream,4);
            for(int i=0;i<26;i++){Box(-449+i*35,-291,20,11,"516674",2);Box(-449+i*35,271,20,11,"516674",2);}
            Txt(Map.Title+"     /     "+(watching?"回放结束":"第 "+Math.Max(1,attempt)+" 次尝试"),0,-245,23,Muted);
            Type(success?(Now.Stars==3?"完美杀青！":"营救成功！"):"再来一条！",0,-169,65,success?Gold:Cream,Black,7,0,-6);
            Bird(-323,-152,1.14,-16,clock*6,true,false,!success,success,Save.Helmet);
            Rating(319,-159,Now.Stars,36);
            if(success){
                string[] labels={"全部获救","收齐胶片","触发不超 "+Map.Par+" 枚"};
                for(int j=0;j<3;j++){
                    double x=-284+j*279;
                    bool hit=j==0||j==1&&Now.Rolls==Map.Rolls||j==2&&Now.Spent<=Map.Par;
                    Star(x-85,-61,17,hit?Gold:"425565",Ink,2);
                    Txt(labels[j],x+30,-61,23,hit?White:Muted);
                }
            }else Txt("还差 "+(Map.Targets-Now.Rescued)+" 只小鸭。拖回撞墙前，试试在半空加一枚贴纸。",0,-64,24,Paper,0,0,822);
            Line(-421,-16,421,-16,"59717D",2);
            string line="得分  "+Now.Score+"      ·      连锁破坏  "+Now.Broken+"      ·      已触发  "+Now.Spent+" 枚";
            Txt(line,0,26,25,Paper);
            string bottom=!Save.OK?"存档写入失败，请检查本机文件夹":watching?"已完成整条放映":success?(Map.ID==-2?"随机关卡已过，下一只盲盒等你拆。":Map.ID<0?"试拍完成，返回工坊可继续搭建":wonBest?"这条已收进关卡的最佳录像":"可回放这一条或重新拍摄"):"重试保留贴纸，倒带可以修改中途的选择。";
            Txt(bottom,0,75,21,Sky);
            Pop();
            if(Map.ID==-2&&!watching)Button("keep",favorite>=0?"已收藏":"收藏",1062,182,155,45,favorite>=0?Sky:Gold,"star",20);
            if(watching){
                Button("back","返回",395,598,243,75,null,"back");
                Button("retry","再看一次",672,598,244,75,null,"retry");
                Button("export","导出 MP4",953,598,257,75,Gold,"export");
            }else{
                Button("back",Map.ID<0?"返回工坊":"返回",372,596,166,76,null,"back",22);
                Button("replay","回放",553,596,155,76,null,"play",23);
                Button("export","导出",723,596,150,76,null,"export",22);
                Button("retry","重拍",888,596,146,76,null,"retry",22);
                Button(success?"next":"rewind",success?(Map.ID==-2?"再开盒":Map.ID<0?"回工坊":Map.ID>=32?"片场库":Map.ID==31?"谢幕":"下一关"):"倒带",1050,596,179,76,Gold,success?"next":"rewind",22);
            }
            Pop();
        }
    }
}
