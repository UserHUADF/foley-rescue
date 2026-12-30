using System;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Reflection;
[assembly:AssemblyTitle("片场爆破鸭")]
[assembly:AssemblyDescription("可倒带的物理喜剧片场")]
[assembly:AssemblyProduct("Foley Rescue")]
[assembly:AssemblyVersion("2.0.0.0")]
[assembly:AssemblyFileVersion("2.0.0.0")]
namespace Foley
{
    static class Boot
    {
        [STAThread] public static int Main(string[] args){
            try{
                System.Threading.Thread.CurrentThread.CurrentCulture=System.Globalization.CultureInfo.InvariantCulture;
#if CHECKS
                if(args.Length>0)return Game.Checks(args);
#endif
                Application app=new Application{ShutdownMode=ShutdownMode.OnMainWindowClose};
                app.DispatcherUnhandledException+=(s,e)=>Report(e.Exception);
                Rect desktop=SystemParameters.WorkArea;
                double width=Math.Min(1536,Math.Min(desktop.Width*.89,(desktop.Height-56)*1.65));
                Window shell=new Window{
                    Title="片场爆破鸭    /    FOLEY RESCUE",
                    WindowStartupLocation=WindowStartupLocation.CenterScreen,Background=Brushes.Black,
                    UseLayoutRounding=true,MinWidth=690,MinHeight=425,Width=width+16,Height=width*9/16+39};
                Game game=new Game(shell,Archive.Load(Archive.Default),true);
                shell.Content=game;
                shell.SourceInitialized+=(s,e)=>{if(game.Save.Full)game.Fullscreen(true);};
                shell.ContentRendered+=(s,e)=>game.Start();
                shell.Closed+=(s,e)=>game.Close();
                return app.Run(shell);
            }catch(Exception ex){Report(ex);return 1;}
        }
        static void Report(Exception e){
            try{
                Directory.CreateDirectory(Archive.Root);
                string file=Path.Combine(Archive.Root,"error.txt");File.WriteAllText(file,e.ToString());
                MessageBox.Show("放映中断。错误记录已保存在 "+file+"\n"+e.Message,"片场爆破鸭");
            }catch{}
        }
    }
}
