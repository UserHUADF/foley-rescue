using System;
using System.IO;
using System.Diagnostics;
using System.Collections.Generic;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Foley
{
    sealed partial class Game
    {
        void IconFile(){
            int[] sizes={16,24,32,48,64,128,256};
            using(var output=new BinaryWriter(File.Create("art/duck.ico"))){
                output.Write((short)0);output.Write((short)1);output.Write((short)sizes.Length);
                int offset=6+16*sizes.Length;
                foreach(int sz in sizes){
                    DrawingVisual icon=new DrawingVisual();
                    using(var dc=icon.RenderOpen()){
                        d=dc;Bird(sz*.5,sz*.53,sz/120.0,-8,0);d=null;
                    }
                    var tmp=new RenderTargetBitmap(sz,sz,96,96,PixelFormats.Pbgra32);tmp.Render(icon);
                    using(var b=new MemoryStream()){
                        var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(tmp));enc.Save(b);
                        output.Write((byte)sz);output.Write((byte)sz);output.Write((short)0);
                        output.Write((short)1);output.Write((short)32);
                        output.Write((int)b.Length);output.Write(offset);long ret=output.BaseStream.Position;
                        output.BaseStream.Position=offset;output.Write(b.ToArray());offset+=(int)b.Length;output.BaseStream.Position=ret;
                    }
                }
            }
        }
        void Reel(string file,params int[] maps){
            var tracks=new List<Timeline>();
            foreach(int n in maps)tracks.Add(new Timeline(Levels.All[n-1],Accuracy.Read(n-1)));
            using(MovieJob job=new MovieJob(tracks.ToArray(),Save,file,true)){
                while(job.Frame<job.Length){
                    job.Advance();if(job.Frame%120==0)Console.WriteLine("Frame {0} / {1}",job.Frame,job.Length);
                }
                job.Commit();Console.WriteLine("Movie length {0} frames, {1:F2} seconds",job.Length,job.Length/30.0);
            }
        }
        void CancelTest(){
            string folder=Path.GetFullPath("qa/cancel-"+Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            string filename=Path.Combine(folder,"留存原片.mp4");
            File.WriteAllBytes(filename,new byte[]{27,82,93});
            using(MovieJob j=new MovieJob(new[]{new Timeline(Levels.All[2],Accuracy.Read(2))},Save,filename,true)){
                for(int i=0;i<5;i++)j.Advance();
            }
            byte[] b=File.ReadAllBytes(filename);
            Accuracy.Assert(b.Length==3&&b[0]==27&&b[1]==82&&b[2]==93&&Directory.GetFiles(folder).Length==1,"export cancellation");
            File.Delete(filename);Directory.Delete(folder,false);
            Console.WriteLine("Export cancellation retained existing file. No staging file left over.");
        }
        void CheckInput(){
            Save=new Archive();Go(Page.Home);age=1;Snap("menuTest",640);
            pointer=new V(244,548);Down();Up();Accuracy.Assert(page==Page.Play,"start");
            pointer=Map.Origin+Accuracy.Read(0).Velocity/2.75;
            Down();Accuracy.Assert(aiming,"missed aim");
            Move();Up();Accuracy.Assert(mode==Mode.Flight,"no flight");
            Tick(.72);Down();Up();
            Accuracy.Assert(mode==Mode.Hold,"click pause");
            int at=film.Cursor;
            Tick(.8);Accuracy.Assert(at==film.Cursor,"lost pause");
            Snap("hold");pointer=new V(timeX+timeW*.43,813);Down();Move();Up();
            Accuracy.Assert(mode==Mode.Hold&&film.Cursor<at,"scrub left");
            ToggleRun();Tick(13);
            Accuracy.Assert(mode==Mode.End&&Now.Stars==3&&Save.Results[0].Stars==3,"first result");
            Do("replay");Tick(12);Accuracy.Assert(mode==Mode.ReplayEnd&&Now.Stars==3,"watch");
            Back();Accuracy.Assert(mode==Mode.End,"replay return");Do("next");
            Accuracy.Assert(Map.ID==1,"next");
            Sheet(Levels.All[5],Page.Book);Snap("walls",640);
            pointer=new V(271,838);Down();Up();
            Accuracy.Assert(chosenTool==1,"tray click");
            pointer=new V(906,440);Down();Up();
            Accuracy.Assert(film.Plan.Count==1,"place");
            Right();Accuracy.Assert(film.Plan.Count==0,"return tool");
            pointer=new V(271,838);Down();pointer=new V(906,440);Move();Up();
            Accuracy.Assert(film.Plan.Count==1,"tray drag");
            pointer=Map.Origin+Accuracy.Read(5).Velocity/2.75;Down();Up();Tick(8);
            Accuracy.Assert(mode==Mode.End&&Now.Victory&&Now.Spent==1,"dynamite failed");
            Do("rewind");Snap("rewinding");
            Accuracy.Assert(mode==Mode.Hold&&Now.Triggered[0]==0,"failed rewind");
            pointer=new V(906,440);Right();
            Accuracy.Assert(film.Plan.Count==0,"no retraction");
            pointer=new V(271,838);Down();pointer=new V(910,442);Move();Up();int born=film.Cursor;
            Accuracy.Assert(film.Plan.Slots[0].Value.Born==born,"lost stamp timing");
            ToggleRun();Tick(12);
            Accuracy.Assert(Now.Victory,"failed branch");
            int savedScore=Now.Score;
            Do("replay");Tick(12);
            Accuracy.Assert(Now.Score==savedScore&&Now.Victory,"branch replay");
            Back();Do("retry");Snap("retake",960);
            Accuracy.Assert(mode==Mode.Ready&&film.Plan.Count==1&&film.Plan.Slots[0].Value.Born==0,"retry placement");
            Do("clear");Accuracy.Assert(film.Plan.Count==0,"clear");Snap("cleared",640);
            pointer=new V(78,835);Down();Up();pointer=new V(456,461);Down();pointer=new V(580,337);Move();Up();
            Accuracy.Assert(Math.Abs(film.Plan.Slots[0].Value.Angle+45)<.1,"punch angle");
            pointer=new V(456,461);Rotate(15);Accuracy.Assert(Math.Abs(film.Plan.Slots[0].Value.Angle+30)<.1,"wheel");
            Do("settings");Do("slow");Back();
            Accuracy.Assert(Save.Reduced&&page==Page.Play,"settings");
            Do("guide");Back();Accuracy.Assert(page==Page.Play,"guide");
            Console.WriteLine("Aim, release, pause, scrub, tray, edit, fork, punch angle, replay, retry and menu navigation OK.");
        }
        void CheckRandom(){
            var sw=Stopwatch.StartNew();int[] sets=new int[4];int fallbacks=0;
            for(int j=0;j<360;j++){
                Take plan;Level stage=Shuffle.Make(100001+1379*j,out plan);
                World sim=new World(stage,plan.Velocity,false);
                sets[stage.Set]++;
                if(stage.Hint.StartsWith("先取"))fallbacks++;
                while(!sim.Over)sim.Step(plan);
                Accuracy.Assert(sim.Stars==3&&stage.Targets>=2,"unplayable seed "+stage.Title);
            }
            Console.WriteLine("360 generated levels verified in {0:F2}s. Distribution {1}/{2}/{3}/{4}; fallback count {5}.",sw.Elapsed.TotalSeconds,sets[0],sets[1],sets[2],sets[3],fallbacks);
            Save=new Archive();Do("random");Do("keep");Do("keep");
            Accuracy.Assert(Save.Custom[0]!=null&&Save.Custom[1]==null,"bookmark");
            for(int j=1;j<8;j++){Do("random");Do("keep");}
            var older=Save.Custom[0];Do("random");Do("keep");
            Accuracy.Assert(older==Save.Custom[0]&&favorite<0,"old slot overwritten");
            Do("home");Save=new Archive();
        }
        void CheckSave(){
            string name=Path.GetFullPath("qa/save-test.bin");
            Save=new Archive{PathName=name};
            foreach(Level level in Levels.All){
                Take plan=Accuracy.Read(level.ID);
                Timeline track=new Timeline(level,plan);track.Rerun();track.Go(track.End);
                Save.Record(track.Current,plan);
            }
            Save.Write();Save=Archive.Load(name);
            Accuracy.Assert(Save.TotalStars==96&&Save.Completed==32,"all scores");
            foreach(Level level in Levels.All){
                Credit c=Save.Results[level.ID];
                Timeline item=new Timeline(level,c.Best);item.Rerun();item.Go(item.End);
                Accuracy.Assert(item.Current.Stars==c.Stars&&item.Current.Score==c.High,"save replay");
            }
            Console.WriteLine("32 best movies in local archive replayed at identical score; 96 stars.");
            File.WriteAllBytes(name,new byte[]{1,2,3});
            Save=Archive.Load(name);Accuracy.Assert(Save.TotalStars==96,"damaged save");
            Console.WriteLine("Archive backup recovery OK.");
            Save.PathName=null;
            Go(Page.Home);age=1;Snap("complete-home",960);
            Go(Page.Book);age=1;chapter=1;Snap("complete-book");
            chapter=3;Snap("book4",960);
        }
        void TestShop(){
            Save=new Archive{PathName=Path.GetFullPath("qa/workshop.bin")};
            OpenSlot(3);age=1;Snap("edit",960);
            int n=design.Parts.Count;
            pointer=new V(25+127*6+40,824);Down();Move();pointer=new V(734,684);Move();Up();
            Accuracy.Assert(design.Parts.Count==n+1&&selected>=0,"box not placed");
            Do("edit/undo");Accuracy.Assert(design.Parts.Count==n,"undo");
            Do("edit/redo");Accuracy.Assert(design.Parts.Count==n+1,"redo");
            selected=n;RemoveSelection();Do("edit/undo");
            pointer=new V(25+127*1+40,824);Down();Up();pointer=new V(808,549);Down();Up();
            RotateProp(-30);Resize(0,22);
            Accuracy.Assert(selected>=0&&design.Parts[selected].W==101,"beam length");
            Do("edit/set");Do("edit/count");Snap("workshop");Do("edit/save");
            int count=design.Parts.Count;
            Save=Archive.Load(Save.PathName);
            Accuracy.Assert(Save.Custom[3].Parts.Count==count&&Save.Custom[3].Budget==4,"lost edit");
            EditorAction("test");Accuracy.Assert(Map.ID==-1&&page==Page.Play,"playtest");
            Back();Accuracy.Assert(page==Page.Editor&&design.Parts.Count==count,"return to build");
            string file="qa/workshop.duck";Archive.Export(design,file);
            Level live=Archive.Import(file,7);
            Accuracy.Assert(live.Parts.Count==count&&live.ID==39&&live.Set==design.Set,"level I/O");
            File.WriteAllBytes("qa/invalid.duck",new byte[]{1,2,3,4});
            bool rejected=false;
            try{Archive.Import("qa/invalid.duck",7);}catch(InvalidDataException){rejected=true;}
            Accuracy.Assert(rejected,"corrupt import");
            Back();Accuracy.Assert(page==Page.Slots,"no slots page");
            age=1;Snap("slots",960);Do("edit/run3");Accuracy.Assert(Map.ID==35,"saved custom play");
            Console.WriteLine("Workshop drag, rotate, resize, undo, redo, isolation, storage, test mode, file export/import and invalid file OK.");
        }
        void OtherPages(){
            Save=new Archive();age=1;
            page=Page.Options;Snap("options");page=Page.Guide;Snap("guide");
            page=Page.Credits;Snap("credits",960);page=Page.Quit;Snap("quit",960);
            Sheet(Levels.All[3],Page.Book);age=1;
            Do("tip");Snap("aide");
            Fire(new V(310,-40));while(!Now.Over)film.Step();Complete();age=1;linger=27;Snap("failed");
            Do("replay");Tick(.45);Snap("watch",960);
        }
    }
}
