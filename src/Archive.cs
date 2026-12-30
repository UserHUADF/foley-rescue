using System;
using System.IO;
using System.Collections.Generic;

namespace Foley
{
    sealed class Credit
    {
        public int Plays,High,Stars;
        public Take Best;
        public bool Accept(World result,Take script){
            Plays++;
            if(!result.Victory)return false;
            bool update=Best==null||result.Stars>Stars||result.Stars==Stars&&result.Score>=High;
            if(update)Best=script.Clone();
            if(result.Score>High)High=result.Score;
            if(result.Stars>Stars)Stars=result.Stars;
            return update;
        }
    }
    sealed class Archive
    {
        const int Signature=0x46445232;
        const int Design=0x44434B32;
        public const int Slots=8,FirstCustom=32;
        public int Music=4,Effects=8,Next,Helmet,Tempo=1;
        public bool Full,Mute,Reduced,Trail=true,OK=true;
        public string PathName;
        public Credit[] Results=new Credit[FirstCustom+Slots];
        public Level[] Custom=new Level[Slots];
        public Archive(){for(int i=0;i<Results.Length;i++)Results[i]=new Credit();}
        public static string Root {get{return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"FoleyDuck");}}
        public static string Default {get{return Path.Combine(Root,"director.bin");}}
        public int TotalStars{get{int r=0;for(int i=0;i<FirstCustom;i++)r+=Results[i].Stars;return r;}}
        public int Completed{get{int r=0;for(int i=0;i<FirstCustom;i++)if(Results[i].Stars!=0)r++;return r;}}
        public bool Record(World w,Take t){
            if(w.Map.ID<0)return false;
            bool updated=Results[w.Map.ID].Accept(w,t);
            if(w.Map.ID<FirstCustom){
                Next=w.Map.ID;
                if(w.Victory){
                    for(int i=1;i<FirstCustom;i++){
                        int q=(w.Map.ID+i)%FirstCustom;
                        if(Results[q].Stars==0){Next=q;break;}
                    }
                }
            }
            Write();return updated;
        }
        public static int Range(int n,int min,int max){
            if(n<min||n>max)throw new InvalidDataException();return n;
        }
        public static double Number(BinaryReader r,double min,double max){
            double n=r.ReadDouble();if(!(n>=min&&n<=max))throw new InvalidDataException();return n;
        }
        static void SaveLevel(BinaryWriter w,Level m){
            w.Write(Design);w.Write(m.Set);w.Write(m.Budget);w.Write(m.Par);w.Write(m.Origin.Y);
            w.Write(m.Parts.Count);
            foreach(Body b in m.Parts){
                w.Write((int)b.K);w.Write(b.P.X);w.Write(b.P.Y);
                w.Write(b.W*2);w.Write(b.H*2);w.Write(b.A/V.Rad);
            }
        }
        static Level ReadLevel(BinaryReader r,int slot){
            if(r.ReadInt32()!=Design)throw new InvalidDataException();
            int theme=Range(r.ReadInt32(),0,3),budget=Range(r.ReadInt32(),0,Take.Capacity);
            int par=Range(r.ReadInt32(),0,budget);
            Level m=New(slot,theme);m.Budget=budget;m.Par=par;m.Origin.Y=Number(r,130,670);
            int count=Range(r.ReadInt32(),0,Level.Limit);
            int gates=0;
            for(int i=0;i<count;i++){
                Kind k=(Kind)Range(r.ReadInt32(),0,(int)Kind.Gate);
                if(k==Kind.Gate&&++gates>2)throw new InvalidDataException();
                double x=Number(r,20,1580),y=Number(r,95,724);
                double width=Number(r,12,710),height=Number(r,12,710),angle=Number(r,-720,720);
                m.Add(k,x,y,width,height,angle);
            }
            return m;
        }
        public static Level New(int slot,int theme){
            return new Level(FirstCustom+slot,theme,"自制片场 "+(slot+1).ToString("00"),"放置音效贴纸，发射替身鸭，打破所有红笼。",3,2);
        }
        public static void Export(Level m,string filename){
            using(BinaryWriter w=new BinaryWriter(File.Create(filename))){SaveLevel(w,m);}
        }
        public static Level Import(string path,int slot){
            using(BinaryReader r=new BinaryReader(File.OpenRead(path))){
                if(r.BaseStream.Length>5000)throw new InvalidDataException();
                Level m=ReadLevel(r,slot);
                if(r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException();
                return m;
            }
        }
        static void StoreTake(BinaryWriter w,Take s){
            w.Write(s.Velocity.X);w.Write(s.Velocity.Y);
            foreach(Stamp? q in s.Slots){
                w.Write(q.HasValue);if(!q.HasValue)continue;
                Stamp a=q.Value;w.Write((int)a.Type);w.Write(a.P.X);w.Write(a.P.Y);w.Write(a.Angle);w.Write(a.Born);
            }
        }
        static Take ReadTake(BinaryReader r){
            Take t=new Take{Velocity=new V(Number(r,-1291,1291),Number(r,-1291,1291))};
            for(int i=0;i<Take.Capacity;i++)if(r.ReadBoolean())
                t.Slots[i]=new Stamp((Trick)Range(r.ReadInt32(),0,3),new V(Number(r,0,1600),Number(r,0,900)),
                    Number(r,-720,720),Range(r.ReadInt32(),0,World.Duration));
            return t;
        }
        public void Write(){
            if(PathName==null)return;
            try{
                Directory.CreateDirectory(Path.GetDirectoryName(PathName));
                string work=PathName+".writing";
                using(FileStream f=new FileStream(work,FileMode.Create,FileAccess.Write,FileShare.None))
                using(BinaryWriter w=new BinaryWriter(f)){
                    w.Write(Signature);w.Write(Music);w.Write(Effects);w.Write(Next);w.Write(Helmet);w.Write(Tempo);
                    w.Write(Full);w.Write(Mute);w.Write(Reduced);w.Write(Trail);
                    foreach(Credit q in Results){
                        w.Write(q.High);w.Write(q.Stars);w.Write(q.Plays);w.Write(q.Best!=null);
                        if(q.Best!=null)StoreTake(w,q.Best);
                    }
                    foreach(Level m in Custom){w.Write(m!=null);if(m!=null)SaveLevel(w,m);}
                    w.Write(Signature);w.Flush();f.Flush(true);
                }
                if(File.Exists(PathName))File.Replace(work,PathName,PathName+".bak",true);
                else File.Move(work,PathName);
                OK=true;
            }catch(IOException){OK=false;}catch(UnauthorizedAccessException){OK=false;}
        }
        static Archive Read(string path){
            Archive a=new Archive();
            using(BinaryReader r=new BinaryReader(File.OpenRead(path))){
                if(r.ReadInt32()!=Signature)throw new InvalidDataException();
                a.Music=Range(r.ReadInt32(),0,10);a.Effects=Range(r.ReadInt32(),0,10);
                a.Next=Range(r.ReadInt32(),0,31);a.Helmet=Range(r.ReadInt32(),0,4);a.Tempo=Range(r.ReadInt32(),0,2);
                a.Full=r.ReadBoolean();a.Mute=r.ReadBoolean();a.Reduced=r.ReadBoolean();a.Trail=r.ReadBoolean();
                foreach(Credit q in a.Results){
                    q.High=Range(r.ReadInt32(),0,1000000);q.Stars=Range(r.ReadInt32(),0,3);
                    q.Plays=Range(r.ReadInt32(),0,int.MaxValue);
                    if(r.ReadBoolean())q.Best=ReadTake(r);
                }
                for(int i=0;i<a.Custom.Length;i++)if(r.ReadBoolean())a.Custom[i]=ReadLevel(r,i);
                if(r.ReadInt32()!=Signature)throw new InvalidDataException();
            }
            return a;
        }
        public static Archive Load(string path){
            foreach(string file in new[]{path,path+".bak"}){
                try{if(File.Exists(file)){Archive a=Read(file);a.PathName=path;return a;}}catch(IOException){}catch(InvalidDataException){}catch(UnauthorizedAccessException){}
            }
            return new Archive{PathName=path};
        }
    }
}
