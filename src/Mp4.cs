using System;
using System.Runtime.InteropServices;

namespace Foley
{
    // Windows Media Foundation. COM members that are never called are kept
    // as reserved slots so no external interop assembly is required.
    [ComImport,Guid("44ae0fa8-ea31-4109-8d2e-4cae4997c555"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IMediaType
    {
        void GetItem();void GetItemType();void CompareItem();void Compare();void GetUINT32();void GetUINT64();
        void GetDouble();void GetGUID();void GetStringLength();void GetString();void GetAllocatedString();
        void GetBlobSize();void GetBlob();void GetAllocatedBlob();void GetUnknown();void SetItem();void DeleteItem();void DeleteAllItems();
        void SetUINT32([In]ref Guid key,int v);void SetUINT64([In]ref Guid key,long v);
        void SetDouble();void SetGUID([In]ref Guid key,[In]ref Guid val);
    }
    [ComImport,Guid("045fa593-8799-42b8-bc8d-8968c6453507"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IMediaBuffer
    {
        void Lock(out IntPtr p,out int capacity,out int length);void Unlock();
        void GetCurrentLength();void SetCurrentLength(int n);void GetMaxLength();
    }
    [ComImport,Guid("c40a00f2-b93a-4d80-ae8c-5a1c634f58e4"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IMediaSample
    {
        void A01();void A02();void A03();void A04();void A05();void A06();void A07();void A08();void A09();void A10();
        void A11();void A12();void A13();void A14();void A15();void A16();void A17();void A18();void A19();void A20();
        void A21();void A22();void A23();void A24();void A25();void A26();void A27();void A28();void A29();void A30();
        void GetSampleFlags();void SetSampleFlags();void GetSampleTime();void SetSampleTime(long time);
        void GetSampleDuration();void SetSampleDuration(long duration);
        void GetBufferCount();void GetBufferByIndex();void ConvertToContiguousBuffer(out IMediaBuffer buffer);void AddBuffer(IMediaBuffer buffer);
    }
    [ComImport,Guid("3137f1cd-fe5e-4805-a5d8-fb477448cb3d"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface ISinkWriter
    {
        void AddStream(IMediaType t,out int index);
        void SetInputMediaType(int index,IMediaType t,IntPtr options);
        void BeginWriting();void WriteSample(int index,IMediaSample sample);
        void SendStreamTick();void PlaceMarker();void NotifyEndOfSegment();void Flush();void Finish();
    }

    sealed class Mp4 : IDisposable
    {
        [DllImport("mfplat.dll",PreserveSig=false)]static extern void MFStartup(int version,int flags);
        [DllImport("mfplat.dll",PreserveSig=false)]static extern void MFShutdown();
        [DllImport("mfplat.dll",PreserveSig=false)]static extern void MFCreateMediaType(out IMediaType t);
        [DllImport("mfplat.dll",PreserveSig=false)]static extern void MFCreateSample(out IMediaSample sample);
        [DllImport("mfplat.dll",PreserveSig=false)]static extern void MFCreateMemoryBuffer(int bytes,out IMediaBuffer b);
        [DllImport("mfreadwrite.dll",PreserveSig=false,CharSet=CharSet.Unicode,ExactSpelling=true)]
        static extern void MFCreateSinkWriterFromURL(string path,IntPtr stream,IntPtr options,out ISinkWriter writer);
        ISinkWriter writer;
        int vid,aud;
        bool active;
        static Guid Major=new Guid("48eba18e-f8c9-4687-bf11-0a74c9f96a8f");
        static Guid Sub=new Guid("f7e34c9a-42e8-4714-b74b-cb29d72c35e5");
        static Guid Video=new Guid("73646976-0000-0010-8000-00aa00389b71");
        static Guid Audio=new Guid("73647561-0000-0010-8000-00aa00389b71");
        static Guid H264=new Guid("34363248-0000-0010-8000-00aa00389b71");
        static Guid Rgb=new Guid("00000016-0000-0010-8000-00aa00389b71");
        static Guid AAC=new Guid("00001610-0000-0010-8000-00aa00389b71");
        static Guid PCM=new Guid("00000001-0000-0010-8000-00aa00389b71");
        static Guid FrameSize=new Guid("1652c33d-d6b2-4012-b834-72030849a37d");
        static Guid FrameRate=new Guid("c459a2e8-3d2c-4e44-b132-fee5156c7bb0");
        static Guid Aspect=new Guid("c6376a1e-8d0a-4027-be45-6d9a0ad39bb6");
        static Guid Progressive=new Guid("e2724bb8-e676-4806-b4b2-a8d6efb44ccd");
        static Guid Bitrate=new Guid("20332624-fb0d-4d9e-bd0d-cbf6786c102e");
        static Guid Channels=new Guid("37e48bf5-645e-4c5b-89de-ada9e29b696a");
        static Guid Hz=new Guid("5faeeae7-0290-4c31-9e8a-c534f68d9dba");
        static Guid Bits=new Guid("f2deb57f-40fa-4764-aa33-ed4f2d1ff669");
        static Guid Bytes=new Guid("1aab75c8-cfef-451c-ab95-ac034b8e1731");
        static Guid Align=new Guid("322de230-9eeb-43bd-ab7a-ff412251541d");
        public const int Width=1280, Height=720, FPS=30;
        static void Free(object value){if(value!=null)Marshal.ReleaseComObject(value);}
        static long Pair(int a,int b){return ((long)a<<32)|(uint)b;}
        void SetStream(bool picture)
        {
            IMediaType input=null,output=null;
            try{
                MFCreateMediaType(out output);MFCreateMediaType(out input);
                foreach(IMediaType t in new[]{output,input}){
                    if(picture){
                        t.SetGUID(ref Major,ref Video);
                        t.SetUINT64(ref FrameSize,Pair(Width,Height));t.SetUINT64(ref FrameRate,Pair(FPS,1));
                        t.SetUINT64(ref Aspect,Pair(1,1));t.SetUINT32(ref Progressive,2);
                    }else{
                        t.SetGUID(ref Major,ref Audio);
                        t.SetUINT32(ref Channels,1);t.SetUINT32(ref Hz,48000);t.SetUINT32(ref Bits,16);
                    }
                }
                if(picture){
                    output.SetGUID(ref Sub,ref H264);output.SetUINT32(ref Bitrate,5400000);
                    input.SetGUID(ref Sub,ref Rgb);
                    writer.AddStream(output,out vid);writer.SetInputMediaType(vid,input,IntPtr.Zero);
                }else{
                    output.SetGUID(ref Sub,ref AAC);output.SetUINT32(ref Bytes,12000);
                    input.SetGUID(ref Sub,ref PCM);input.SetUINT32(ref Bytes,96000);input.SetUINT32(ref Align,2);
                    writer.AddStream(output,out aud);writer.SetInputMediaType(aud,input,IntPtr.Zero);
                }
            }finally{Free(input);Free(output);}
        }
        public Mp4(string path)
        {
            try{
                MFStartup(0x20070,0);active=true;
                MFCreateSinkWriterFromURL(path,IntPtr.Zero,IntPtr.Zero,out writer);
                SetStream(true);SetStream(false);writer.BeginWriting();
            }catch{Dispose();throw;}
        }
        void Write(int index,byte[] data,long time,long length)
        {
            IMediaBuffer buffer=null;IMediaSample sample=null;
            try{
                MFCreateMemoryBuffer(data.Length,out buffer);
                int size,n;IntPtr ptr;
                buffer.Lock(out ptr,out size,out n);
                try{
                    if(size<data.Length)throw new InvalidOperationException("Media buffer too small");
                    Marshal.Copy(data,0,ptr,data.Length);
                }finally{buffer.Unlock();}
                buffer.SetCurrentLength(data.Length);
                MFCreateSample(out sample);sample.AddBuffer(buffer);sample.SetSampleTime(time);sample.SetSampleDuration(length);
                writer.WriteSample(index,sample);
            }finally{Free(sample);Free(buffer);}
        }
        public void Frame(int number,byte[] video,byte[] audio)
        {
            long time=number*10000000L/FPS;
            long len=(number+1)*10000000L/FPS-time;
            Write(vid,video,time,len);Write(aud,audio,time,len);
        }
        public void Finish(){writer.Finish();}
        public void Dispose(){
            if(writer!=null){Free(writer);writer=null;}
            if(active){MFShutdown();active=false;}
        }
    }
}
