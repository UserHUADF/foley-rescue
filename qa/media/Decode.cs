using System;
using System.Runtime.InteropServices;
using System.IO;
using System.Drawing;
using System.Drawing.Imaging;

namespace Foley
{
    [ComImport,Guid("70ae66f2-c809-4e4f-8915-bdcb406b7993"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IReader
    {
        void GetStreamSelection();void SetStreamSelection(int stream,[MarshalAs(UnmanagedType.Bool)]bool selected);
        void GetNativeMediaType();void GetCurrentMediaType();
        void SetCurrentMediaType(int stream,IntPtr reserved,IMediaType t);
        void SetCurrentPosition();
        void ReadSample(int stream,int flags,out int actual,out int status,out long timestamp,out IMediaSample sample);
    }
    static class Decode
    {
        [DllImport("mfplat.dll",PreserveSig=false)]static extern void MFStartup(int version,int flags);
        [DllImport("mfplat.dll",PreserveSig=false)]static extern void MFShutdown();
        [DllImport("mfplat.dll",PreserveSig=false)]static extern void MFCreateMediaType(out IMediaType t);
        [DllImport("mfreadwrite.dll",CharSet=CharSet.Unicode,ExactSpelling=true,PreserveSig=false)]
        static extern void MFCreateSourceReaderFromURL(string path,IMediaType settings,out IReader r);
        [STAThread]static int Main(string[] arg)
        {
            try{
                Directory.CreateDirectory("qa/pics");
                Directory.CreateDirectory("qa/media");
                MFStartup(0x20070,0);
                Guid enable=new Guid("fb394f3d-ccf1-42ee-bbb3-f9b845d5681d");
                Guid major=new Guid("48eba18e-f8c9-4687-bf11-0a74c9f96a8f");
                Guid sub=new Guid("f7e34c9a-42e8-4714-b74b-cb29d72c35e5");
                Guid video=new Guid("73646976-0000-0010-8000-00aa00389b71");
                Guid audio=new Guid("73647561-0000-0010-8000-00aa00389b71");
                bool luma=arg.Length>1&&arg[1]=="nv12";
                Guid rgb=new Guid(luma?"3231564e-0000-0010-8000-00aa00389b71":"00000016-0000-0010-8000-00aa00389b71");
                Guid pcm=new Guid("00000001-0000-0010-8000-00aa00389b71");
                IMediaType options,v,a;
                MFCreateMediaType(out options);options.SetUINT32(ref enable,1);
                IReader src;MFCreateSourceReaderFromURL(Path.GetFullPath(arg[0]),options,out src);Marshal.ReleaseComObject(options);
                MFCreateMediaType(out v);v.SetGUID(ref major,ref video);v.SetGUID(ref sub,ref rgb);
                src.SetCurrentMediaType(-4,IntPtr.Zero,v);
                MFCreateMediaType(out a);a.SetGUID(ref major,ref audio);a.SetGUID(ref sub,ref pcm);
                src.SetCurrentMediaType(-3,IntPtr.Zero,a);
                Marshal.ReleaseComObject(v);Marshal.ReleaseComObject(a);
                int frames=0,audioSamples=0;
                long firstVideo=-1,lastVideo=-1,firstAudio=-1,lastAudio=-1;
                using(FileStream wav=File.Create("qa/media/decode.raw")){
                    while(true){
                        int actual,flags;long ts;IMediaSample s;
                        src.ReadSample(-2,0,out actual,out flags,out ts,out s);
                        if((flags&2)!=0)break;
                        if(s==null)continue;
                        IMediaBuffer b;s.ConvertToContiguousBuffer(out b);
                        IntPtr ptr;int cap,n;b.Lock(out ptr,out cap,out n);
                        if(n>=Mp4.Width*Mp4.Height){
                            if(firstVideo<0)firstVideo=ts;lastVideo=ts;
                            if(frames==10||frames==72||frames==212||frames==235||frames==428||frames==635||frames==801||frames==1078||frames==1120){
                                using(Bitmap im=new Bitmap(Mp4.Width,Mp4.Height,PixelFormat.Format32bppRgb)){
                                    BitmapData dest=im.LockBits(new Rectangle(0,0,Mp4.Width,Mp4.Height),ImageLockMode.WriteOnly,PixelFormat.Format32bppRgb);
                                    byte[] row=new byte[Mp4.Width*4];
                                    for(int j=0;j<Mp4.Height;j++){
                                        if(luma){
                                            byte[] line=new byte[Mp4.Width];
                                            Marshal.Copy(IntPtr.Add(ptr,j*Mp4.Width),line,0,line.Length);
                                            for(int i=0;i<line.Length;i++)row[4*i+0]=row[4*i+1]=row[4*i+2]=line[i];
                                        }else Marshal.Copy(IntPtr.Add(ptr,j*row.Length),row,0,row.Length);
                                        Marshal.Copy(row,0,IntPtr.Add(dest.Scan0,j*dest.Stride),row.Length);
                                    }
                                    im.UnlockBits(dest);
                                    im.Save("qa/pics/"+(luma?"luma":"decode")+frames+".png",ImageFormat.Png);
                                }
                            }
                            frames++;
                        }else{
                            if(firstAudio<0)firstAudio=ts;lastAudio=ts;
                            byte[] bytes=new byte[n];Marshal.Copy(ptr,bytes,0,n);wav.Write(bytes,0,n);audioSamples+=n/2;
                        }
                        b.Unlock();Marshal.ReleaseComObject(b);Marshal.ReleaseComObject(s);
                    }
                }
                Marshal.ReleaseComObject(src);MFShutdown();
                Console.WriteLine("Video {0} frames from {1:F4} to {2:F4}. Audio {3} samples from {4:F4} to {5:F4} s.",frames,firstVideo*1e-7,lastVideo*1e-7,audioSamples,firstAudio*1e-7,lastAudio*1e-7);
                return (frames>10 && Math.Abs(lastVideo-lastAudio)<1000000)?0:1;
            }catch(Exception ex){Console.WriteLine(ex);return 1;}
        }
    }
}
