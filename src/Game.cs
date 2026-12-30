using System;
using System.IO;
using System.Diagnostics;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace Foley
{
    sealed partial class Game
    {
        enum Page {Home,Book,Play,Options,Guide,Slots,Editor,Print,Quit,Credits}
        enum Mode {Ready,Flight,Hold,End,Replay,Watch,ReplayEnd}
        Page page=Page.Home,optionsFrom,guideFrom,playFrom,replayFrom;
        Mode mode,priorMode;
        Window host;
        public Archive Save;
        Mixer mixer;
        Timeline film,oldPath,priorFilm;
        Level Map {get{return film.Map;}}
        World Now {get{return film.Current;}}
        bool Cinematic {get{return mode==Mode.Replay||mode==Mode.Watch||mode==Mode.ReplayEnd;}}
        int chapter,linger,attempt,tempo=1,hotStamp=-1,chosenTool=-1,dragStamp=-1;
        int favorite=-1;
        V directorPoint;
        int lastThump=-90,lastSaved=-90,hover=-1,keyboard=-1;
        const int VW=1600,VH=900;
        V pointer=new V(-1000,-1000),press;
        Stamp pending;
        bool aiming,dragging,fromTray,sliding,disabled,started,wonBest,help,leaving;
        double clock,age,carry,lastTime,scale=1,ox,oy,noticeUntil;
        readonly double[] rates={.23,.48,1.0};
        readonly string[] speedNames={"慢镜头","标准","原速"};
        string notice="";
        Stopwatch watch=new Stopwatch();
        sealed class Zone{
            public string ID;
            public Rect Bounds;
        }
        List<Zone> zones=new List<Zone>();
        public Game(Window shell,Archive archive,bool audio){
            host=shell;Save=archive;tempo=archive.Tempo;
            Artwork();mixer=new Mixer(audio);mixer.Set(Save);mixer.Music(4,true,0);
            Focusable=true;ClipToBounds=true;
            InputMethod.SetIsInputMethodEnabled(this,false);
            RenderOptions.SetBitmapScalingMode(this,BitmapScalingMode.Linear);
            if(host==null)return;
            InputMethod.SetIsInputMethodEnabled(host,false);
            host.PreviewKeyDown+=PressKey;
            host.Deactivated+=(s,e)=>{
                disabled=true;
                if(page==Page.Play&&!leaving){
                    if(mode==Mode.Flight)mode=Mode.Hold;
                    if(mode==Mode.Replay)mode=Mode.Watch;
                }
                CancelGrab();mixer.Pause(true);
            };
            host.Activated+=(s,e)=>{disabled=false;lastTime=watch.Elapsed.TotalSeconds;Sync();};
            MouseMove+=(s,e)=>{keyboard=-1;UpdateMouse(e);Move();};
            MouseLeftButtonDown+=(s,e)=>{Focus();UpdateMouse(e);Down();if(Grabbing)CaptureMouse();e.Handled=true;};
            MouseLeftButtonUp+=(s,e)=>{UpdateMouse(e);Up();if(IsMouseCaptured)ReleaseMouseCapture();e.Handled=true;};
            MouseRightButtonDown+=(s,e)=>{UpdateMouse(e);Right();e.Handled=true;};
            MouseLeave+=(s,e)=>{if(!Grabbing){pointer=new V(-1000,-1000);hotStamp=-1;}};
            MouseWheel+=(s,e)=>{Rotate(Math.Sign(e.Delta)*15);e.Handled=true;};
            LostMouseCapture+=(s,e)=>{if(Grabbing)CancelGrab();};
        }
        public void Fullscreen(bool on){
            Save.Full=on;if(host==null)return;
            host.WindowState=WindowState.Normal;
            host.WindowStyle=on?WindowStyle.None:WindowStyle.SingleBorderWindow;
            host.ResizeMode=on?ResizeMode.NoResize:ResizeMode.CanResize;
            if(on)host.WindowState=WindowState.Maximized;
        }
        void Sync(){mixer.Pause(disabled||page==Page.Print);}
        public void Start(){
            if(started)return;started=true;watch.Start();Focus();CompositionTarget.Rendering+=Update;
        }
        public void Close(){
            if(leaving)return;leaving=true;
            CompositionTarget.Rendering-=Update;ReleasePrint();mixer.Dispose();Save.Write();
        }
        void Update(object sender,EventArgs e){
            double now=watch.Elapsed.TotalSeconds;
            double delta=Limit(now-lastTime,0,.105);
            bool active=page==Page.Play||page==Page.Editor;
            if(disabled||delta<(active?.008:.022))return;
            lastTime=now;Tick(delta);InvalidateVisual();
        }
        void Tick(double sec){
            clock+=sec;age+=sec;
            if(page!=Page.Play)return;
            if(mode==Mode.End||mode==Mode.ReplayEnd){linger=Math.Min(100,(int)(age*49));return;}
            if(mode!=Mode.Flight&&mode!=Mode.Replay)return;
            carry+=sec*60*rates[tempo];
            while(carry>=1){
                carry-=1;
                if(film.Step())PlaySounds(Now);
                if(Now.Over){Complete();return;}
            }
        }
        static void Hits(Mixer m,World w,ref int thump,ref int saved){
            if(w.Events==null)return;
            int n=w.Frame;
            foreach(Flash e in w.Events){
                switch(e.H){
                    case Hit.Shot:m.Hit(10,0);m.Hit(2,1);break;
                    case Hit.Clonk:case Hit.Bounce:
                        if(n-thump>=6){m.Hit(0,n%3+1);thump=n;}break;
                    case Hit.Crash:case Hit.Shards:
                        if(n-thump>=3){m.Hit(1,e.H==Hit.Crash?1:2);thump=n;}break;
                    case Hit.Reel:m.Hit(6,4);break;
                    case Hit.Saved:
                        if(n-saved>=3){m.Hit(3,e.Strength);m.Hit(6,e.Strength);saved=n;}break;
                    case Hit.Split:m.Hit(3,1);m.Hit(2,1);break;
                    case Hit.Bang:if(n!=thump){m.Hit(4,1);thump=n;}break;
                    case Hit.Splash:m.Hit(7,0);break;
                    case Hit.Ghost:m.Hit(13,0);break;
                    case Hit.Spring:m.Hit(14,1);break;
                    case Hit.Punch:m.Hit(2,1);m.Hit(10,0);break;
                }
            }
        }
        void PlaySounds(World w){Hits(mixer,w,ref lastThump,ref lastSaved);}
        void Go(Page next){
            CancelGrab();page=next;keyboard=hover=-1;zones.Clear();age=carry=0;
            noticeUntil=-1;Sync();InvalidateVisual();
        }
        void Info(string text,double seconds=2.1){notice=text;noticeUntil=clock+seconds;}
        void Sheet(Level level,Page back){
            playFrom=back;favorite=-1;
            if(level.ID>=0&&level.ID<32)directorPoint=DirectionIdeas[level.ID];
            mode=Mode.Ready;film=new Timeline(level,new Take());attempt=0;oldPath=null;
            chosenTool=-1;hotStamp=-1;tempo=Save.Tempo;help=false;
            pathV=new V();chapter=level.Set;Go(Page.Play);mixer.Music(level.Set,false,0);
        }
        void RandomScene(){
            Take proof;
            Level level=Shuffle.Make(rng.Next(100000,1000000),out proof);
            Sheet(level,Page.Book);directorPoint=proof.Velocity;
        }
        void Bookmark(){
            if(Map.ID!=-2)return;
            if(favorite>=0){Info("已收藏到自制片场 "+Pad(favorite+1));return;}
            for(int i=0;i<Archive.Slots;i++)if(Save.Custom[i]==null){
                favorite=i;Level copy=Map.Copy();copy.ID=32+i;copy.Title="自制片场 "+Pad(i+1);
                copy.Hint="收集金胶片，撞开所有红笼。";Save.Custom[i]=copy;
                Save.Results[32+i]=new Credit();
                if(mode==Mode.End)Save.Results[32+i].Accept(Now,film.Plan);
                Save.Write();
                Info(Save.OK?"已收藏到自制片场 "+Pad(i+1):"未能写入本地文件");return;
            }
            Info("八个片场都在使用中，未覆盖已有布景。");
        }
        void Fire(V velocity){
            if(velocity.Len<92||mode!=Mode.Ready)return;
            film.Launch(velocity.MaxLen(1290));attempt++;
            mode=Mode.Flight;chosenTool=hotStamp=-1;
            carry=age=0;linger=0;help=false;lastThump=lastSaved=-90;zones.Clear();
        }
        void Complete(){
            bool replay=mode==Mode.Replay;
            if(!replay){
                wonBest=Save.Record(Now,film.Plan);
                if(Map.ID==-2&&favorite>=0){
                    Save.Results[32+favorite].Accept(Now,film.Plan);Save.Write();
                }
                mixer.Hit(Now.Victory?11:7,0);
            }
            mode=replay?Mode.ReplayEnd:Mode.End;
            CancelGrab();chosenTool=-1;age=0;linger=0;carry=0;zones.Clear();
        }
        void ResetShot(bool clear=false){
            if(Cinematic){film.Go(0);mode=Mode.Replay;carry=age=0;return;}
            if(film.End>0)oldPath=film;
            Take plan=clear?new Take():film.Plan.Clone();plan.Rebase(0);
            film=new Timeline(Map,plan);
            CancelGrab();chosenTool=hotStamp=-1;mode=Mode.Ready;age=carry=0;linger=0;zones.Clear();
            if(clear)oldPath=null;
        }
        void WatchFilm(Level m,Take script){
            if(script==null)return;
            priorFilm=film;priorMode=mode;replayFrom=page;
            mode=Mode.Replay;film=new Timeline(m,script.Clone());film.Rerun();
            lastThump=lastSaved=-90;chosenTool=-1;linger=0;
            Go(Page.Play);mixer.Music(m.Set,true,0);
        }
        void LeaveWatch(){
            film=priorFilm;mode=priorMode;priorFilm=null;linger=75;
            Go(replayFrom);age=1;
            if(page!=Page.Play)mixer.Music(4,false,0);
        }
        void ToggleRun(){
            chosenTool=-1;
            if(mode==Mode.Flight)mode=Mode.Hold;
            else if(mode==Mode.Hold)mode=Mode.Flight;
            else if(mode==Mode.Watch)mode=Mode.Replay;
            else if(mode==Mode.Replay)mode=Mode.Watch;
            else if(mode==Mode.ReplayEnd){film.Go(0);mode=Mode.Replay;}
            else if(mode==Mode.End)ResetShot();
            else if(mode==Mode.Ready){
                if(film.Plan.Velocity.Len>90)Fire(film.Plan.Velocity);
                else Info("在场内按住鼠标瞄准，松开发射");
            }
            carry=0;
        }
        void Seek(int target){
            bool replay=Cinematic;
            film.Go(Math.Min(target,Math.Max(0,film.End-(film.Frames[film.End].Over?1:0))));
            mode=replay?Mode.Watch:film.Cursor==0?Mode.Ready:Mode.Hold;
            chosenTool=-1;linger=0;carry=0;age=0;zones.Clear();lastSaved=lastThump=-90;
        }
        void PauseIfPlaying(){
            if(mode==Mode.Flight)mode=Mode.Hold;
            if(mode==Mode.Replay)mode=Mode.Watch;
        }
        void Back(){
            if(Grabbing||chosenTool>=0){CancelGrab();chosenTool=-1;return;}
            switch(page){
                case Page.Home:Go(Page.Quit);break;
                case Page.Guide:Go(guideFrom);break;
                case Page.Options:Save.Write();Go(optionsFrom);break;
                case Page.Print:LeavePrint();break;
                case Page.Editor:LeaveEdit();break;
                case Page.Play:
                    if(Cinematic){LeaveWatch();break;}
                    if(mode==Mode.Flight){ToggleRun();break;}
                    if(playFrom==Page.Editor){Go(Page.Editor);break;}
                    Go(playFrom);mixer.Music(4,false,0);break;
                default:Go(Page.Home);mixer.Music(4,false,0);break;
            }
        }
        void Do(string id){
            if(string.IsNullOrEmpty(id))return;
            if(id!="sound"&&id!="seek")mixer.Hit(9,1);
            if(id.StartsWith("start/")){Sheet(Levels.All[int.Parse(id.Substring(6))],Page.Book);return;}
            if(id.StartsWith("theme/")){chapter=int.Parse(id.Substring(6));keyboard=-1;age=0;return;}
            if(id.StartsWith("watch/")){
                int n=int.Parse(id.Substring(6));
                WatchFilm(n<32?Levels.All[n]:Save.Custom[n-32],Save.Results[n].Best);return;
            }
            if(id.StartsWith("slot/")){OpenSlot(int.Parse(id.Substring(5)));return;}
            if(id.StartsWith("edit/")){EditorAction(id.Substring(5));return;}
            switch(id){
                case "start":Sheet(Levels.All[Save.Next],Page.Book);break;
                case "random":RandomScene();break;
                case "keep":Bookmark();break;
                case "book":chapter=Save.Next/8;Go(Page.Book);break;
                case "slots":Go(Page.Slots);break;
                case "settings":if(page==Page.Play)PauseIfPlaying();optionsFrom=page;Go(Page.Options);break;
                case "guide":if(page==Page.Play)PauseIfPlaying();guideFrom=page;Go(Page.Guide);break;
                case "back":Back();break;
                case "home":Go(Page.Home);mixer.Music(4,false,0);break;
                case "credits":Go(Page.Credits);break;
                case "quit":Go(Page.Quit);break;
                case "close":if(host!=null)host.Close();break;
                case "sound":Save.Mute=!Save.Mute;Info(Save.Mute?"已静音":"声音已开启");break;
                case "full":Fullscreen(!Save.Full);break;
                case "speed":tempo=(tempo+1)%3;Save.Tempo=tempo;break;
                case "slow":Save.Reduced=!Save.Reduced;break;
                case "path":Save.Trail=!Save.Trail;break;
                case "mus+":Save.Music=Math.Min(10,Save.Music+1);Save.Mute=false;break;
                case "mus-":Save.Music=Math.Max(0,Save.Music-1);Save.Mute=false;break;
                case "fx+":Save.Effects=Math.Min(10,Save.Effects+1);Save.Mute=false;break;
                case "fx-":Save.Effects=Math.Max(0,Save.Effects-1);Save.Mute=false;break;
                case "hat":
                    int h=(Save.Helmet+1)%5;Save.Helmet=Prices[h]<=Save.TotalStars?h:0;break;
                case "toggle":ToggleRun();break;
                case "retry":ResetShot();break;
                case "clear":ResetShot(true);break;
                case "rewind":if(film.End>0)Seek(film.Cursor-24);break;
                case "replay":WatchFilm(Map,film.Plan);break;
                case "export":PrintMovie();break;
                case "next":
                    if(Map.ID==-2){RandomScene();break;}
                    if(Map.ID<0){Go(Page.Editor);break;}
                    if(Map.ID>=32){Go(Page.Slots);mixer.Music(4,false,0);break;}
                    if(Map.ID==31){Go(Page.Credits);mixer.Music(4,false,0);break;}
                    Sheet(Levels.All[Map.ID+1],Page.Book);break;
                case "tip":help=!help;break;
            }
            mixer.Set(Save);if(id.StartsWith("fx"))mixer.Hit(3,1);
        }
        protected override void OnRender(DrawingContext context){
            if(ActualWidth<2||ActualHeight<2)return;
            scale=Math.Min(ActualWidth/VW,ActualHeight/VH);
            ox=(ActualWidth-scale*VW)/2;oy=(ActualHeight-scale*VH)/2;
            d=context;Box(0,0,ActualWidth,ActualHeight,"03090D");
            At(ox,oy,scale);Clip(0,0,VW,VH);Draw();Pop(2);d=null;
        }
        void Draw(){
            zones.Clear();
            Box(0,0,1600,900,Ink);hover=-1;
            switch(page){
                case Page.Home:Home();break;
                case Page.Book:Book();break;
                case Page.Play:Shoot();break;
                case Page.Guide:Guide();break;
                case Page.Options:Options();break;
                case Page.Slots:Slots();break;
                case Page.Editor:EditBoard();break;
                case Page.Print:PrintProgress();break;
                case Page.Quit:Home();ExitBox();break;
                case Page.Credits:Credits();break;
            }
            if(keyboard>=0&&keyboard<zones.Count){
                Rect k=zones[keyboard].Bounds;
                Box(k.Left-5,k.Top-5,k.Width+10,k.Height+10,null,12,White,4);
            }
            if(noticeUntil>clock){
                double width=Math.Min(1180,Words(notice,25,Paper,0).Width+66);
                Box(800-width*.5,108,width,58,Black,10,Gold,2);Txt(notice,800,137,25,Paper,0,0,width-40);
            }
            if(age<.11&&!Save.Reduced&&page!=Page.Play){Op(.35*(1-age/.11));Box(0,0,1600,900,Black);Pop();}
        }
    }
}
