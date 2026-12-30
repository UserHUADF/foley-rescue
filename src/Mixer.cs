using System;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Collections.Generic;

namespace Foley
{
    // All samples are embedded. Mixing remains independent of the renderer and window size.
    sealed class Mixer:IDisposable
    {
        [StructLayout(LayoutKind.Sequential,Pack=2)]
        struct Format {public ushort tag,channels;public uint rate,bytes;public ushort block,bits,extra;}
        [StructLayout(LayoutKind.Sequential)]
        struct Header{public IntPtr data;public uint bytes,recorded;public IntPtr user;public uint flags,loops;public IntPtr next,reserved;}
        [DllImport("winmm.dll")]static extern uint waveOutOpen(out IntPtr device,uint dev,ref Format format,IntPtr callback,IntPtr inst,uint flags);
        [DllImport("winmm.dll")]static extern uint waveOutPrepareHeader(IntPtr d,IntPtr h,int len);
        [DllImport("winmm.dll")]static extern uint waveOutWrite(IntPtr d,IntPtr h,int len);
        [DllImport("winmm.dll")]static extern uint waveOutUnprepareHeader(IntPtr d,IntPtr h,int len);
        [DllImport("winmm.dll")]static extern uint waveOutClose(IntPtr d);
        [DllImport("winmm.dll")]static extern uint waveOutReset(IntPtr d);

        sealed class Voice
        {
            public short[] Data;
            public double Cursor,Rate,Gain;
        }
        const int Hz=32000, Size=384, Count=4;
        static int HeaderSize=Marshal.SizeOf(typeof(Header));
        IntPtr device;
        AutoResetEvent signal=new AutoResetEvent(false);
        Thread pump;
        volatile bool stopping;
        public volatile bool Ready;
        IntPtr[] buffers=new IntPtr[Count], headers=new IntPtr[Count];
        short[][] bank=new short[24][];
        List<Voice> voices=new List<Voice>();
        short[] buffer=new short[Size];
        double[] mixed=new double[Size];
        object gate=new object();
        double mus=.21,fx=.83,gain,duck;
        int track=0,position,previous=-1,oldPos;
        double cross;
        bool hold;
        bool output;
        public Mixer(bool send)
        {
            using(Stream s=Assembly.GetExecutingAssembly().GetManifestResourceStream("studio.pcm"))
            using(BinaryReader r=new BinaryReader(s)){
                for(int i=0;i<15;i++){
                    int n=r.ReadInt32();
                    bank[i]=new short[n];Buffer.BlockCopy(r.ReadBytes(n*2),0,bank[i],0,n*2);
                }
            }
            // One-shot mechanical UI noises. No sequencer or MIDI device.
            bank[15]=Click(0);bank[16]=Click(1);bank[17]=Click(2);bank[18]=Click(3);
            bank[19]=Click(4);bank[20]=Click(5);bank[21]=Click(6);bank[22]=Click(7);
            bank[23]=Click(8);
            output=send;
            if(send){
                pump=new Thread(Run){IsBackground=true,Name="Foley mix",Priority=ThreadPriority.AboveNormal};pump.Start();
            }
        }
        short[] Click(int mode)
        {
            double[] duration={.094,.28,.29,.10,.08,.62,.55,.32,.36};
            short[] result=new short[(int)(duration[mode]*Hz)];
            Random r=new Random(50+mode);double lf=0;
            for(int i=0;i<result.Length;i++){
                double t=(double)i/Hz,u=(double)i/result.Length,n=r.NextDouble()*2-1;
                lf+=.23*(n-lf);
                double v=0,pi=Math.PI*2;
                switch(mode){
                    case 0:v=(lf+n*.3+.45*Math.Sin(pi*358*t))*Math.Exp(-46*t);break;
                    case 1:v=(.47*Math.Sin(pi*1350*t)+.22*Math.Sin(pi*2081*t)+lf*.2)*Math.Exp(-15*t);break;
                    case 2:v=(.40*Math.Sin(pi*(230-380*t)*t)+lf*.6)*Math.Exp(-11*t);break;
                    case 3:v=Math.Sin(pi*812*t)*Math.Exp(-34*t)*.6;break;
                    case 4:v=Math.Sin(pi*(670+2400*t)*t)*Math.Exp(-62*t)*.65+lf*.4*Math.Exp(-45*t);break;
                    case 5:v=(.8*lf+.4*Math.Sin(pi*(110-90*t)*t))*Math.Exp(-7*t)+lf*Math.Sin(Math.PI*u)*.6;break;
                    case 6:v=(lf+Math.Sin(pi*87*t)*.2)*Math.Sin(Math.PI*u);break;
                    case 7:v=lf*Math.Sin(Math.PI*u)+n*.12*Math.Pow(1-u,2);break;
                    case 8:v=(.74*Math.Sin(pi*(442-560*t+Math.Sin(54*t)*44)*t)+lf*.3)*Math.Exp(-6*t);break;
                }
                result[i]=(short)(Math.Min(1,Math.Max(-1,v))*24000*Math.Min(1,i/36.0)*Math.Min(1,(result.Length-i)/180.0));
            }
            return result;
        }
        public void Set(Archive a)
        {
            lock(gate){
                mus=a.Mute?0:a.Music*.044;
                fx=a.Mute?0:a.Effects*.103;
            }
        }
        public void Pause(bool p){lock(gate){hold=p;if(p)voices.Clear();}}
        public void Music(int index,bool restart,int frame)
        {
            lock(gate){
                if(track==index&&!restart)return;
                previous=(gain<=.000001&&position==0)?-1:track;oldPos=position;cross=1;
                track=index; position=(int)((long)frame*Hz/60)%bank[index].Length;
            }
        }
        void Add(int index,double rate,double gain,double delay)
        {
            if(voices.Count>=28)voices.RemoveAt(0);
            voices.Add(new Voice{Data=bank[index],Cursor=-delay*Hz,Gain=gain,Rate=rate});
        }
        public void Hit(int k,int variant)
        {
            lock(gate)
            {
                if(k<5){
                    double[] g={1.06,1.12,1.34,.94,.95};
                    double speed=1+.028*((variant*7+3*k)%5-2);
                    Add(5+2*k+((variant-1)&1),speed,g[k],0);
                    if(k==0)Add(6,speed*.78,.52,.073);
                    if(k==2)Add(22,1.28,.55,0);
                    if(k==4)Add(20,.79,.55,.012);
                    duck=1;
                }
                else if(k==5)Add(15,.72,.48,0);
                else if(k==6)Add(16,.83+Math.Min(variant,8)*.042,.47,.088);
                else if(k==7)Add(17,.92,.6,.055);
                else if(k==8)Add(18,variant==0?1.15:.9,.40,0);
                else if(k==9)Add(19,1,.66,0);
                else if(k==10){Add(15,.64,1,0);Add(20,1,.67,.014);}
                else if(k==11){Add(21,1,.44,0);Add(16,.86,.57,.21);}
                else if(k==12)Add(15,1.4,.30,0);
                else if(k==13){Add(22,.69,.78,0);Add(23,1.4,.24,0);}
                else if(k==14){Add(23,.89,.64,0);Add(15,.9,.44,0);}
            }
        }
        void Mix(int samples=Size)
        {
            lock(gate){
                for(int i=0;i<samples;i++){
                    double target=hold?0:mus*(1-.51*duck);
                    duck*=.99978;
                    gain+=(target-gain)*.0015;
                    double val=bank[track][position];
                    if(previous!=-1){
                        val=bank[previous][oldPos]*cross+val*(1-cross);
                        if(!hold){oldPos=(oldPos+1)%bank[previous].Length;cross-=.00014;if(cross<=0)previous=-1;}
                    }
                    mixed[i]=val*gain;
                    if(!hold && ++position>=bank[track].Length)position=0;
                }
                for(int j=voices.Count-1;j>=0;j--){
                    Voice v=voices[j];
                    for(int i=0;i<samples;i++){
                        if(v.Cursor>=v.Data.Length-1)break;
                        if(v.Cursor>=0){
                            int m=(int)v.Cursor;double f=v.Cursor-m;
                            mixed[i]+=(v.Data[m]*(1-f)+v.Data[m+1]*f)*v.Gain*fx;
                        }
                        v.Cursor+=v.Rate;
                    }
                    if(v.Cursor>=v.Data.Length-1)voices.RemoveAt(j);
                }
                for(int i=0;i<samples;i++){
                    double value=mixed[i],mag=Math.Abs(value);
                    if(mag>22500)value=Math.Sign(value)*(22500+9800*(1-1/(1+(mag-22500)/9800)));
                    buffer[i]=(short)value;
                }
            }
        }
        readonly short[] samples32=new short[1067];
        public void ExportAudio(int frame,byte[] bytes,double fade)
        {
            int count=(int)(((frame+1)*32000L)/30-frame*32000L/30);
            for(int i=0;i<count;i+=Size){
                int length=Math.Min(Size,count-i);
                Mix(length);Array.Copy(buffer,0,samples32,i,length);
            }
            for(int i=0;i<1600;i++){
                double f=i*count/1600.0;
                int a=(int)f,b=Math.Min(a+1,count-1);
                short v=(short)((samples32[a]+(samples32[b]-samples32[a])*(f-a))*fade);
                bytes[i*2]=(byte)v;bytes[i*2+1]=(byte)(v>>8);
            }
        }
        public void Preview(Stream stream,int blocks)
        {
            if(output)return;
            BinaryWriter w=new BinaryWriter(stream);
            for(int i=0;i<blocks;i++){
                Mix();for(int k=0;k<Size;k++)w.Write(buffer[k]);
            }
            w.Flush();
        }
        void Run()
        {
            try{
                Format fmt=new Format{tag=1,channels=1,rate=Hz,bytes=Hz*2,block=2,bits=16};
                if(waveOutOpen(out device,0xffffffff,ref fmt,signal.SafeWaitHandle.DangerousGetHandle(),IntPtr.Zero,0x50000)!=0)return;
                for(int i=0;i<Count;i++){
                    buffers[i]=Marshal.AllocHGlobal(Size*2);
                    headers[i]=Marshal.AllocHGlobal(HeaderSize);
                    Marshal.StructureToPtr(new Header{data=buffers[i],bytes=Size*2},headers[i],false);
                    if(waveOutPrepareHeader(device,headers[i],HeaderSize)!=0)return;
                }
                Ready=true;int slot=0;
                int offset=(int)Marshal.OffsetOf(typeof(Header),"flags");
                while(!stopping){
                    if((Marshal.ReadInt32(headers[slot],offset)&16)!=0){signal.WaitOne(30);continue;}
                    Mix();Marshal.Copy(buffer,0,buffers[slot],Size);
                    if(waveOutWrite(device,headers[slot],HeaderSize)!=0)break;
                    slot=(slot+1)%Count;
                }
            }catch(Exception){Ready=false;}
            finally{
                Ready=false;
                if(device!=IntPtr.Zero){
                    waveOutReset(device);
                    for(int i=0;i<Count;i++){
                        if(headers[i]!=IntPtr.Zero){
                            waveOutUnprepareHeader(device,headers[i],HeaderSize);
                            Marshal.FreeHGlobal(headers[i]);
                        }
                        if(buffers[i]!=IntPtr.Zero)Marshal.FreeHGlobal(buffers[i]);
                    }
                    waveOutClose(device);
                }
            }
        }
        public void Dispose()
        {
            stopping=true;signal.Set();
            if(pump==null||pump.Join(1500))signal.Dispose();
        }
    }
}
