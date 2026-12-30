using System;
using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;
namespace Foley
{
    sealed partial class Game
    {
        void Snap(string name,int w=1280){
            DrawingVisual canvas=new DrawingVisual();
            RenderTargetBitmap bmp=new RenderTargetBitmap(w,w*9/16,96,96,PixelFormats.Pbgra32);
            using(DrawingContext dc=canvas.RenderOpen()){
                d=dc;At(0,0,w/1600.0);Draw();Pop();d=null;
            }
            bmp.Render(canvas);
            using(var f=File.Create("qa/pics/"+name+".png")){
                var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(bmp));png.Save(f);
            }
            Console.WriteLine("Rendered "+name);
        }
        void Shots(){
            clock=2.8;age=1;Snap("home");Go(Page.Book);age=1;Snap("book");
            Sheet(Levels.All[0],Page.Book);Snap("first");
            pointer=new V(570,405);aiming=true;Snap("aim");
            foreach(int n in new[]{1,5,6,7,8,11,16,22,24,31}){
                Sheet(Levels.All[n],Page.Book);pointer=new V(-1,-1);age=1;
                Take t=Accuracy.Read(n);
                film=new Timeline(Map,t);Snap("level"+(n+1));
                Fire(t.Velocity);
                int pos=n==1?30:n==6?35:n==31?41:27;
                while(film.Cursor<pos&&!Now.Over)film.Step();Snap("flight"+(n+1));
                while(!Now.Over)film.Step();Complete();age=1;linger=31;
                if(n==31)Snap("end");
            }
        }
        public static int Checks(string[] args){
            try{
                Directory.CreateDirectory("qa/pics");
                Game g=new Game(null,new Archive(),false);
                if(args[0]=="shots")g.Shots();
                if(args[0]=="random"||args[0]=="test")g.CheckRandom();
                if(args[0]=="icon")g.IconFile();
                if(args[0]=="test"){
                    Accuracy.Check();g.CheckInput();g.CheckSave();g.TestShop();g.OtherPages();g.CancelTest();
                }
                if(args[0]=="movie")g.Reel("qa/feature.mp4",1,7,9,23,29,32);
                if(args[0]=="extras")g.OtherPages();
                g.Close();Console.WriteLine("OK");return 0;
            }catch(Exception e){Console.WriteLine(e);return 1;}
        }
    }
}
