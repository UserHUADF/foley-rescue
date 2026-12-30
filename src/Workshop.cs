using System;
using System.IO;
using System.Collections.Generic;
using System.Windows.Input;
using Microsoft.Win32;

namespace Foley
{
    sealed partial class Game
    {
        Level design,beforeMove;
        int slot,brush=-1,selected=-1;
        bool editDrag,fromRack,dirty,exitPrompt,grid=true;
        V offset;
        Stack<Level> past=new Stack<Level>(),future=new Stack<Level>();
        static readonly string[] Parts={"小鸭笼","木梁","钢板","玻璃","弹板","炸药桶","木箱","锯片","胶片","传送门"};
        void OpenSlot(int n){
            slot=n;design=Save.Custom[n]==null?Archive.New(n,chapter):Save.Custom[n].Copy();
            if(Save.Custom[n]==null)design.Pen(1210,500).Roll(623,423);
            past.Clear();future.Clear();brush=selected=-1;exitPrompt=dirty=false;
            Go(Page.Editor);mixer.Music(design.Set,false,0);
        }
        void Slots(){
            Studio();Heading("自建片场","8 个本地存档    ·    点击卡片布置，保存后可直接开拍");
            for(int i=0;i<8;i++){
                double x=73+i%4*368,y=162+i/4*315;
                Level m=Save.Custom[i];Credit r=Save.Results[i+32];
                bool on=Hot("slot/"+i,x,y,350,286);
                Box(x,y+7,350,286,Ink,12);
                Box(x,y,350,286,on?"315269":Dark,12,on?Gold:"4B6F7B",3);
                if(m==null){
                    Dot(x+175,y+94,40,Deep,Muted,2);
                    Icon("plus",x+175,y+94,32,on?Gold:Sky);
                    Txt("新建片场",x+175,y+181,29,Paper);
                    Txt("空片场    "+Pad(i+1),x+175,y+231,19,Muted);
                }else{
                    Preview(m,x+3,y+3,344,160);
                    Txt(m.Title,x+15,y+196,24,Paper,-1);
                    Rating(x+273,y+196,r.Stars,16);
                    Icon("edit",x+35,y+249,15,Sky);Txt("编辑",x+81,y+249,21,Sky);
                    if(r.Best!=null){
                        bool see=Hot("watch/"+(32+i),x+115,y+227,82,50);
                        Txt("回放",x+152,y+250,21,see?Gold:White);
                    }
                    Button("edit/run"+i,"开拍",x+213,y+221,121,49,Gold,"play",21);
                }
            }
            Txt("可以在编辑器里导出或载入 .duck 文件，和朋友交换关卡。",77,825,23,Muted,-1);
            Button("book","剧情关卡",1260,785,266,66,null,"book");
        }
        void EditBoard(){
            SetArt(design.Set,clock*5);
            Clip(0,93,1600,631);
            if(grid){
                for(int i=0;i<71;i++)for(int j=0;j<26;j++){
                    if(i%2==0&&j%2==0)Dot(30+i*22,702-j*22,1.45,"73FFF1BE");
                }
            }
            Board(design,null,null,clock*4,false,true);
            if(selected>=0&&selected<design.Parts.Count){
                Body b=design.Parts[selected];
                At(b.P.X,b.P.Y,1,b.A/V.Rad);
                Box(-b.W-7,-b.H-7,b.W*2+14,b.H*2+14,null,8,Ink,6);
                Box(-b.W-7,-b.H-7,b.W*2+14,b.H*2+14,null,8,Gold,3);
                Pop();
            }
            if(brush>=0&&InField&&(!editDrag||fromRack)&&!exitPrompt){
                Op(.65);Piece(AtPointer((Kind)brush,pointer),0,0,0,false,true);Pop();
            }
            Pop();
            Box(0,0,1600,85,Ink);
            RoundButton("back","back",48,40,25);
            Txt(design.Title+(dirty?" *":""),93,41,24,Cream,-1,0,174);
            RoundButton("edit/undo","undo",299,41,23);
            RoundButton("edit/redo","redo",360,41,23);
            Button("edit/set",Levels.Sets[design.Set],410,17,162,46,Levels.Colors[design.Set],"",21);
            Button("edit/count","贴纸   "+design.Budget,589,17,126,46,null,"",20);
            Button("edit/grid",grid?"吸附  开":"吸附  关",730,17,124,46,null,"",20);
            TextButton("edit/load","导入",885,41,110,"import",21);
            TextButton("edit/file","导出",1008,41,110,"export",21);
            Button("edit/save","保存",1137,14,146,54,Sky,"check",22);
            Button("edit/test","试拍",1304,14,164,54,Gold,"play",23);
            RoundButton("edit/info","help",1540,40,25);
            Box(0,742,1600,158,Deep);Line(0,742,1600,742,Black,4);
            string label=selected>=0?"已选中 "+Parts[(int)design.Parts[selected].K]+"    ·    滚轮旋转，＋/－ 改长度，右键删除":
                brush<0?"拖放道具，右键移除。上下拖动替身鸭可移动发射台。":"点击放置 "+Parts[brush]+"    ·    按住 Shift 可连续放置，右键取消";
            Txt(label,30,770,21,Paper,-1);
            Txt("道具  "+design.Parts.Count+" / "+Level.Limit+"      小鸭  "+design.Targets+"      三星限额  "+design.Par,1569,770,20,Sky,1);
            for(int i=0;i<10;i++){
                double x=25+i*127,y=796;
                bool on=Hot("edit/part"+i,x,y,115,88);
                Box(x,y,115,88,brush==i?"355A65":on?"284555":Dark,9,brush==i?Gold:on?White:"446272",2.6);
                Body b=new Level(0,0,"","",0,0).Add((Kind)i,0,0).Parts[0];
                double zoom=Math.Min(.61,Math.Min(42/b.W,24/b.H));
                At(x+57,y+31,zoom);Piece(b,1.2,0,1,true,true);Pop();
                Txt(Parts[i],x+57,y+69,19,brush==i?Gold:Paper);
            }
            Button("edit/turn","旋转",1303,801,121,70,null,"redo",20);
            Button("edit/del","删除",1441,801,132,70,null,"delete",20);
            if(exitPrompt){
                zones.Clear();Box(0,0,VW,VH,"AD061526");
                Box(421,276,758,348,Dark,16,Paper,3);
                Txt("保存本次布景？",800,358,41,Gold);
                Txt("改动后的片场会重新计算本关成绩。",800,433,23,Paper);
                Button("edit/stay","继续编辑",472,501,193,63);
                Button("edit/drop","不保存",695,501,186,63);
                Button("edit/leave","保存退出",910,501,219,63,Gold);
            }
        }
        void Track(Level prev){
            past.Push(prev);future.Clear();dirty=true;exitPrompt=false;
        }
        void SaveDesign(){
            if(dirty||Save.Custom[slot]==null){
                Save.Custom[slot]=design.Copy();Save.Results[32+slot]=new Credit();
                Save.Write();dirty=!Save.OK;
            }
            Info(Save.OK?"片场已保存":"保存失败，检查本地写入权限");
        }
        void LeaveEdit(){
            if(exitPrompt){exitPrompt=false;return;}
            if(brush>=0){brush=-1;return;}
            if(dirty){exitPrompt=true;return;}
            Go(Page.Slots);mixer.Music(4,false,0);
        }
        bool Playable(Level m){
            if(m.Targets<1){Info("先放一个小鸭笼，再开始试拍。");return false;}
            if(m.Parts.FindAll(q=>q.K==Kind.Gate).Count==1){Info("还缺一个传送门，放好一对才能试拍。");return false;}
            foreach(Body b in m.Parts)if((b.Nearest(m.Origin)-m.Origin).Len<44){
                Info("发射口被堵住了，请把道具挪开一些。");return false;
            }
            return true;
        }
        void EditorAction(string id){
            if(id.StartsWith("run")){
                Level stage=Save.Custom[int.Parse(id.Substring(3))];if(Playable(stage))Sheet(stage,Page.Slots);return;
            }
            if(exitPrompt){
                if(id=="stay"){exitPrompt=false;return;}
                if(id=="leave"){SaveDesign();if(dirty)return;}
                exitPrompt=false;dirty=false;brush=-1;LeaveEdit();return;
            }
            if(id.StartsWith("part")){
                int i=int.Parse(id.Substring(4));brush=i==brush?-1:i;selected=-1;return;
            }
            switch(id){
                case "save":SaveDesign();break;
                case "set":Track(design.Copy());design.Set=(design.Set+1)%4;mixer.Music(design.Set,false,0);break;
                case "count":
                    Track(design.Copy());design.Budget=(design.Budget+1)%6;design.Par=Math.Max(0,design.Budget-1);break;
                case "grid":grid=!grid;break;
                case "info":Info("Q / E 旋转，＋ / － 改长度，Ctrl+Z 撤销，Ctrl+S 保存，Enter 试拍。",4);break;
                case "undo":if(past.Count>0){future.Push(design);design=past.Pop();dirty=true;selected=brush=-1;}break;
                case "redo":if(future.Count>0){past.Push(design);design=future.Pop();dirty=true;selected=brush=-1;}break;
                case "turn":RotateProp(30);break;
                case "del":RemoveSelection();break;
                case "file":case "load":WorkshopFile(id=="file");break;
                case "test":
                    if(Playable(design)){
                        Level m=design.Copy();m.ID=-1;brush=-1;
                        Sheet(m,Page.Editor);
                    }break;
            }
        }
        void WorkshopFile(bool save){
            if(host==null)return;
            try{
                const string filter="爆破鸭关卡 (*.duck)|*.duck";
                if(save){
                    SaveFileDialog outFile=new SaveFileDialog{FileName=design.Title+".duck",DefaultExt=".duck",Filter=filter,OverwritePrompt=true};
                    if(outFile.ShowDialog(host)!=true)return;
                    if(!outFile.FileName.EndsWith(".duck",StringComparison.OrdinalIgnoreCase)){Info("请使用 .duck 扩展名");return;}
                    Archive.Export(design,outFile.FileName);Info("关卡文件已导出");
                }else{
                    OpenFileDialog input=new OpenFileDialog{DefaultExt=".duck",Filter=filter};
                    if(input.ShowDialog(host)!=true)return;
                    Level loaded=Archive.Import(input.FileName,slot);
                    Track(design.Copy());design=loaded;selected=brush=-1;Info("关卡已导入。保存之前可随时撤销。");
                }
            }catch(Exception){Info("操作失败，请检查关卡文件及路径");}
        }
    }
}
