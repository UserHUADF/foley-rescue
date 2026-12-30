using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Input;
using System.Windows.Threading;
using System.IO;
using System.Reflection;
using System.Diagnostics;
using System.Collections;

static class WindowCheck
{
    const BindingFlags binding=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
    static object Read(object o,string name){
        var f=o.GetType().GetField(name,binding);
        return f!=null?f.GetValue(o):o.GetType().GetProperty(name,binding).GetValue(o,null);
    }
    static void Set(object o,string name,object v){o.GetType().GetField(name,binding).SetValue(o,v);}
    static object Call(object o,string method,params object[] args){
        return o.GetType().GetMethod(method,binding).Invoke(o,args);
    }
    static void Check(bool ok,string what){if(!ok)throw new Exception(what);}
    [STAThread] public static int Main(string[] args){
        System.Threading.Thread.CurrentThread.CurrentCulture=System.Globalization.CultureInfo.InvariantCulture;
        var app=new Application();
        var shell=new Window{Width=1216,Height=732,Title="Foley Rescue QA",ShowActivated=false,ShowInTaskbar=false,Opacity=.01};
        var module=Assembly.LoadFrom(Path.GetFullPath(args.Length==0?"build/FoleyRescue.exe":args[0]));
        var save=Activator.CreateInstance(module.GetType("Foley.Archive"),true);
        Set(save,"Mute",true);
        Check(Read(save,"PathName")==null,"expected no disk save");
        var game=(FrameworkElement)Activator.CreateInstance(module.GetType("Foley.Game"),shell,save,true);
        shell.Content=game;
        Action<Key> key=k=>{
            var e=new KeyEventArgs(Keyboard.PrimaryDevice,PresentationSource.FromVisual(game),Environment.TickCount,k);
            e.RoutedEvent=Keyboard.PreviewKeyDownEvent;
            game.RaiseEvent(e);
        };
        Func<string> page=()=>Read(game,"page").ToString();
        Func<string> mode=()=>Read(game,"mode").ToString();
        Func<int> frame=()=>(int)Read(Read(game,"film"),"Cursor");
        Func<double,double,object> pos=(x,y)=>Activator.CreateInstance(module.GetType("Foley.V"),x,y);
        Action<double,double> move=(x,y)=>{Set(game,"pointer",pos(x,y));Call(game,"Move");};
        Action<double,double> click=(x,y)=>{move(x,y);Call(game,"Down");Call(game,"Up");};
        var sw=new Stopwatch();
        var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(120)};
        int stage=0,at=0,draws=0;
        double start=0,previous=0;
        game.LayoutUpdated+=delegate{draws++;};
        timer.Tick+=delegate{
            try{
                double time=sw.Elapsed.TotalSeconds,dt=time-previous;
                if(time>37)throw new Exception("Window test timeout at stage "+stage+" page "+page());
                switch(stage){
                    case 0:
                        if(time<.72)return;
                        Check(page()=="Home","home");
                        Console.WriteLine("Released binary: {0} x {1} WPF tier {2}. Audio ready {3}.",game.ActualWidth,game.ActualHeight,RenderCapability.Tier>>16,Read(Read(game,"mixer"),"Ready"));
                        click(324,553);break;
                    case 1:
                        Check(page()=="Play"&&mode()=="Ready","start");
                        move(690,434);Call(game,"Down");move(571,407);break;
                    case 2:
                        Check((bool)Read(game,"aiming"),"aim hold");
                        Call(game,"Up");draws=0;start=time;break;
                    case 3:
                        if(frame()<10)return;
                        Check(mode()=="Flight","flight");
                        key(Key.Space);at=frame();break;
                    case 4:
                        if(dt<.35)return;
                        Check(at==frame()&&mode()=="Hold","pause");
                        key(Key.F11);break;
                    case 5:
                        if(dt<.25)return;
                        Check(shell.WindowStyle==WindowStyle.None&&(bool)Read(save,"Full"),"fullscreen");
                        Console.WriteLine("Full screen {0} x {1}.",game.ActualWidth,game.ActualHeight);
                        key(Key.F11);key(Key.Z);break;
                    case 6:
                        Check(!(bool)Read(save,"Full")&&frame()<at,"rewind");
                        key(Key.Space);break;
                    case 7:
                        if(mode()!="End")return;
                        Check((int)Read(Read(game,"Now"),"Stars")==3,"failed to rescue");
                        Console.WriteLine("First rescue and 3 stars after {0:F2}s including full-screen pause. {1} frames.",time-start,frame());
                        key(Key.P);break;
                    case 8:
                        Check(mode()=="Replay","P replay");
                        key(Key.Escape);Check(mode()=="End","leave replay");
                        key(Key.Enter);break;
                    case 9:
                        Check((int)Read(Read(game,"Map"),"ID")==1,"advance");
                        key(Key.Escape);break;
                    case 10:
                        Check(page()=="Book","book");key(Key.Right);key(Key.D1);break;
                    case 11:
                        Check((int)Read(Read(game,"Map"),"ID")==8,"choose chapter");
                        key(Key.Escape);key(Key.Escape);break;
                    case 12:
                        Check(page()=="Home","back home");click(355,689);break;
                    case 13:
                        Check(page()=="Play"&&(int)Read(Read(game,"Map"),"ID")==-2,"random");
                        click(580,39);break;
                    case 14:
                        Check(((IList)Read(save,"Custom"))[0]!=null,"bookmark");
                        key(Key.Escape);key(Key.Escape);break;
                    case 15:
                        click(533,686);break;
                    case 16:
                        Check(page()=="Slots","editor");
                        click(589,264);break;
                    case 17:
                        Check(page()=="Editor","open slot");
                        move(817,835);Call(game,"Down");move(717,625);Call(game,"Up");break;
                    case 18:
                        Check((bool)Read(game,"dirty"),"drop object");
                        key(Key.Enter);break;
                    case 19:
                        Check(page()=="Play"&&(int)Read(Read(game,"Map"),"ID")==-1,"test own level");
                        key(Key.Escape);Check(page()=="Editor","back to editor");
                        Check(Read(save,"PathName")==null,"user data touched");
                        Console.WriteLine("PASS: release assembly, mouse logic, keyboard, pause, fullscreen, rewind, stars, best take, chapters, random bookmark and workshop.");
                        timer.Stop();shell.Close();return;
                }
                stage++;previous=time;
            }catch(Exception ex){Console.WriteLine(ex);timer.Stop();app.Shutdown(1);}
        };
        shell.ContentRendered+=(s,e)=>{if(!sw.IsRunning){Call(game,"Start");sw.Start();timer.Start();}};
        shell.Closed+=(s,e)=>Call(game,"Close");
        app.DispatcherUnhandledException+=(s,e)=>{Console.WriteLine(e.Exception);e.Handled=true;app.Shutdown(1);};
        return app.Run(shell);
    }
}
