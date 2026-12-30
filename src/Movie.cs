using System;
using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Microsoft.Win32;

namespace Foley
{
    sealed partial class Game
    {
        sealed class MovieJob:IDisposable
        {
            const int Intro=22,Ending=62;
            readonly string target;
            readonly bool replace;
            string staging;
            Game renderer;
            Mp4 encoder;
            Timeline[] reels;
            int cut,local;
            public int Frame,Length;
            DrawingVisual canvas=new DrawingVisual();
            RenderTargetBitmap bmp=new RenderTargetBitmap(Mp4.Width,Mp4.Height,96,96,PixelFormats.Pbgra32);
            byte[] pixels=new byte[Mp4.Width*Mp4.Height*4],pcm=new byte[3200];
            public MovieJob(Timeline[] clips,Archive src,string path,bool allowReplace){
                target=Path.GetFullPath(path);replace=allowReplace;
                staging=Path.Combine(Path.GetDirectoryName(target),".duck-"+Guid.NewGuid().ToString("N")+".mp4");
                try{
                    reels=new Timeline[clips.Length];
                    for(int n=0;n<clips.Length;n++){
                        Timeline copy=reels[n]=new Timeline(clips[n].Map,clips[n].Plan.Clone());
                        copy.Rerun();Length+=Intro+copy.End+Ending;
                    }
                    renderer=new Game(null,new Archive{Helmet=src.Helmet,Reduced=src.Reduced,Trail=src.Trail,Music=src.Music,Effects=src.Effects,Mute=src.Mute},false);
                    encoder=new Mp4(staging);
                }catch{Dispose();throw;}
            }
            public void Advance(){
                if(Frame>=Length)throw new InvalidOperationException("Already rendered");
                Timeline tl=reels[cut];Game g=renderer;
                if(local==0){
                    g.lastSaved=g.lastThump=-90;
                    g.mixer.Music(tl.Map.Set,cut==0,0);
                    g.mixer.Hit(5,0);
                }
                if(local>=Intro&&tl.Step())g.PlaySounds(tl.Current);
                int tail=Math.Max(0,local-Intro-tl.End+1);
                if(tail==7)g.mixer.Hit(tl.Current.Victory?11:7,0);
                g.clock=Frame/30.0;
                using(DrawingContext ctx=canvas.RenderOpen()){
                    // Media Foundation's RGB32 input buffer is bottom-up.
                    g.d=ctx;g.At(0,720,.8,0,-.8);
                    g.MovieFrame(tl,local,tail);
                    g.Pop();g.d=null;
                }
                bmp.Render(canvas);bmp.CopyPixels(pixels,Mp4.Width*4,0);
                g.mixer.ExportAudio(Frame,pcm,Limit((Length-1-Frame)/22.0));
                encoder.Frame(Frame,pixels,pcm);Frame++;local++;
                if(local>=Intro+tl.End+Ending){local=0;cut++;}
            }
            public void Commit(){
                if(Frame!=Length)throw new InvalidOperationException("Incomplete movie.");
                encoder.Finish();encoder.Dispose();encoder=null;
                if(replace&&File.Exists(target))File.Replace(staging,target,null);
                else File.Move(staging,target);
                staging=null;
            }
            public void Dispose(){
                if(encoder!=null){encoder.Dispose();encoder=null;}
                if(renderer!=null){renderer.mixer.Dispose();renderer=null;}
                if(staging!=null){
                    try{File.Delete(staging);}catch(IOException){}catch(UnauthorizedAccessException){}
                    staging=null;
                }
            }
        }
        void MovieFrame(Timeline clip,int tick,int tail){
            World w=clip.Current;Level map=clip.Map;
            Box(0,0,1600,900,Black);Playfield(clip,true,tail);
            Slash(43,18,289,48,Gold,12);Txt("片场爆破鸭",185,41,29,Ink);
            Txt(Levels.Sets[map.Set]+"    /    "+map.Title,375,43,28,Paper,-1);
            Dot(1389,41,9,Coral);Txt("FOLEY  RESCUE",1486,42,20,Paper,0,3);
            Box(0,744,1600,156,Black);
            Bird(112,821,.62,-4,tick*.22,false);
            Txt(w.Rescued+" / "+map.Targets,175,821,34,Cream,-1,3);
            Roll(359,820,25,tick*2);Txt(w.Rolls+" / "+map.Rolls,414,821,32,Cream,-1,3);
            int start=Math.Max(0,clip.Cursor-29+tail);
            string line="";string c=Paper;
            for(int j=start;j<=clip.Cursor;j++){
                var l=clip.Frames[j].Events;if(l==null)continue;
                foreach(Flash fx in l){
                    switch(fx.H){
                        case Hit.Shot:line="替身就位，开拍！";break;
                        case Hit.Bang:line="爆破组，轻一点！";c=Gold;break;
                        case Hit.Saved:line="救出了第 "+clip.Frames[j].Rescued+" 只小鸭！";c=Sky;break;
                        case Hit.Punch:line="弹射拳套！";c=Coral;break;
                        case Hit.Ghost:line="穿过去了！";c="C6AEFC";break;
                        case Hit.Split:line="一只鸭，三份工资！";c=Sky;break;
                        case Hit.Spring:line="借个力！";break;
                    }
                }
            }
            if(tail>18){line=w.Victory?"全员获救，杀青！":"再来一条！";c=Gold;}
            Txt(line,829,821,33,c);
            Txt(w.Score.ToString("00000"),1519,820,56,Gold,1,2);
            if(tail>23){
                Op(Ease((tail-23)/8.0));Box(0,84,1600,660,"A0081420");
                Type(w.Victory?"营救成功！":"收工再试！",800,360,85,Gold,Black,8,0,-6);
                Rating(800,492,w.Stars,46);Pop();
            }
        }
        MovieJob printing;
        string printPath="",printError="";
        bool printed;
        void PrintMovie(){
            if(host==null||page!=Page.Play||printing!=null)return;
            PauseIfPlaying();
            SaveFileDialog dlg=new SaveFileDialog{DefaultExt=".mp4",AddExtension=true,OverwritePrompt=true,
                Title="导出整条影片",Filter="MP4 影片 (*.mp4)|*.mp4",FileName="片场爆破鸭-"+Map.Title+"-"+DateTime.Now.ToString("MMdd-HHmmss")+".mp4"};
            if(dlg.ShowDialog(host)!=true)return;
            if(!dlg.FileName.EndsWith(".mp4",StringComparison.OrdinalIgnoreCase)){Info("请选择 MP4 文件名");return;}
            printPath=dlg.FileName;printError="";printed=false;
            Go(Page.Print);
            try{
                printing=new MovieJob(new[]{film},Save,printPath,File.Exists(printPath));
                Dispatcher.BeginInvoke(DispatcherPriority.Background,new Action(ProcessFrame));
            }catch(Exception e){FailPrint(e);}
        }
        void ProcessFrame(){
            if(printing==null||page!=Page.Print)return;
            try{
                printing.Advance();
                if(printing.Frame==printing.Length){printing.Commit();ReleasePrint();printed=true;}
                else Dispatcher.BeginInvoke(DispatcherPriority.Background,new Action(ProcessFrame));
            }catch(Exception e){FailPrint(e);}
            InvalidateVisual();
        }
        void FailPrint(Exception e){
            ReleasePrint();
            printError=e is IOException||e is UnauthorizedAccessException?"文件写入失败，请检查位置和磁盘空间。":"编码器不可用，请检查 Windows 媒体功能。";
            printError+="   "+e.HResult.ToString("X8");InvalidateVisual();
        }
        void ReleasePrint(){if(printing!=null){printing.Dispose();printing=null;}}
        void LeavePrint(){ReleasePrint();Go(Page.Play);age=1;}
        void PrintProgress(){
            Studio();
            double u=printed?1:printing==null?0:printing.Frame/(double)printing.Length;
            Box(205,162,1190,576,Dark,17,Paper,3);
            Bird(800,273,1.07,-7,clock*5,true,false,false,printed,Save.Helmet);
            Txt(printed?"影片已经保存":printError!=""?"导出未完成":"正在导出影片",800,386,43,Gold);
            Txt(printed?printPath:printError!=""?printError:"MP4   /   1280 × 720   /   30 帧每秒   /   "+(Save.Mute?"静音":"配乐与拟音"),800,461,23,Paper,0,0,1048);
            Box(358,522,885,23,Ink,11);Box(358,522,885*u,23,Sky,10);
            Txt(((int)(u*100))+"%",800,579,24,Paper,0,3);
            Button("back",printing!=null?"取消导出":"返回片场",633,631,334,66,printing!=null?null:Gold,"back");
        }
    }
}
