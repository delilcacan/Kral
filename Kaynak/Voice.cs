using System;
using System.IO;
using System.Linq;
using System.Net;
using System.IO.Compression;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Web.Script.Serialization;

static class VoicePack {
    public static readonly string Root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Kral","ses-v1");
    public static string Model { get {return Path.Combine(Root,"vosk-model-small-tr-0.3");} }
    static bool HasModel(string path){return File.Exists(Path.Combine(path,"am","final.mdl")) || File.Exists(Path.Combine(path,"final.mdl"));}
    public static bool Ready { get {return File.Exists(Path.Combine(Root,"libvosk.dll")) && HasModel(Model);} }
    public static void Install(Action<string> status) {
        Directory.CreateDirectory(Path.GetDirectoryName(Root));
        string tmp=Directory.CreateDirectory(Root+"-"+Guid.NewGuid().ToString("N")).FullName;
        try {
            ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;
            using(var web=new WebClient()){
                status("Ses motoru indiriliyor…");
                var json=new JavaScriptSerializer().DeserializeObject(web.DownloadString("https://pypi.org/pypi/vosk/0.3.45/json")) as Dictionary<string,object>;
                var wheel=((object[])json["urls"]).Cast<Dictionary<string,object>>().Single(x=>((string)x["filename"]).EndsWith("win_amd64.whl"));
                string archive=Path.Combine(tmp,"motor.zip");
                web.DownloadFile((string)wheel["url"],archive);
                using(var sha=SHA256.Create()) using(var stream=File.OpenRead(archive)){
                    var digest=BitConverter.ToString(sha.ComputeHash(stream)).Replace("-","").ToLowerInvariant();
                    if(digest!=(string)((Dictionary<string,object>)wheel["digests"])["sha256"]) throw new IOException("Motor indirmesi doğrulanamadı.");
                }
                using(var zip=ZipFile.OpenRead(archive)) foreach(var entry in zip.Entries.Where(e=>e.FullName.StartsWith("vosk/") && e.Name.EndsWith(".dll"))) entry.ExtractToFile(Path.Combine(tmp,entry.Name));
                File.Delete(archive);
                status("Türkçe ses modeli indiriliyor…");
                web.DownloadFile("https://alphacephei.com/vosk/models/vosk-model-small-tr-0.3.zip",archive);
                ZipFile.ExtractToDirectory(archive,tmp);
                File.Delete(archive);
            }
            if(!File.Exists(Path.Combine(tmp,"libvosk.dll")) || !HasModel(Path.Combine(tmp,Path.GetFileName(Model)))) throw new IOException("Ses paketi eksik.");
            if(!Directory.Exists(Root)) Directory.Move(tmp,Root);
            if(!Ready) throw new IOException("Ses paketi açılamadı.");
        } finally {if(Directory.Exists(tmp)) Directory.Delete(tmp,true);}
    }
}

sealed class Voice {
    const string Dll="libvosk.dll";
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)] static extern IntPtr LoadLibraryEx(string file,IntPtr reserved,uint flags);
    [DllImport(Dll,CallingConvention=CallingConvention.Cdecl)] static extern IntPtr vosk_model_new(byte[] path);
    [DllImport(Dll,CallingConvention=CallingConvention.Cdecl)] static extern void vosk_model_free(IntPtr m);
    [DllImport(Dll,CallingConvention=CallingConvention.Cdecl)] static extern IntPtr vosk_recognizer_new(IntPtr m,float rate);
    [DllImport(Dll,CallingConvention=CallingConvention.Cdecl)] static extern void vosk_recognizer_set_grm(IntPtr r,byte[] grammar);
    [DllImport(Dll,CallingConvention=CallingConvention.Cdecl)] static extern void vosk_recognizer_free(IntPtr r);
    [DllImport(Dll,CallingConvention=CallingConvention.Cdecl)] static extern int vosk_recognizer_accept_waveform(IntPtr r,IntPtr data,int length);
    [DllImport(Dll,CallingConvention=CallingConvention.Cdecl)] static extern IntPtr vosk_recognizer_result(IntPtr r);
    [StructLayout(LayoutKind.Sequential,Pack=2)] struct Format {public ushort tag,channels; public uint rate,bytes; public ushort align,bits,extra;}
    [StructLayout(LayoutKind.Sequential)] struct Header {public IntPtr data; public uint length,recorded; public UIntPtr user; public uint flags,loops; public IntPtr next,reserved;}
    [DllImport("winmm")] static extern int waveInOpen(out IntPtr h,uint id,ref Format f,IntPtr callback,IntPtr instance,uint flags);
    [DllImport("winmm")] static extern int waveInPrepareHeader(IntPtr h,IntPtr p,int n);
    [DllImport("winmm")] static extern int waveInAddBuffer(IntPtr h,IntPtr p,int n);
    [DllImport("winmm")] static extern int waveInUnprepareHeader(IntPtr h,IntPtr p,int n);
    [DllImport("winmm")] static extern int waveInStart(IntPtr h);
    [DllImport("winmm")] static extern int waveInReset(IntPtr h);
    [DllImport("winmm")] static extern int waveInClose(IntPtr h);
    static IntPtr library;
    static void Check(int code){if(code!=0)throw new IOException("Mikrofon açılamadı veya bağlantısı kesildi ("+code+"). Windows mikrofon iznini ve ses girişini kontrol et.");}
    public static void Listen(CancellationToken stop, Action<string> heard, Action ready, string[] phrases) {
        if(library==IntPtr.Zero) library=LoadLibraryEx(Path.Combine(VoicePack.Root,Dll),IntPtr.Zero,0x00000100|0x00001000);
        if(library==IntPtr.Zero) throw new IOException("Ses motoru yüklenemedi ("+Marshal.GetLastWin32Error()+").");
        var model=vosk_model_new(Encoding.UTF8.GetBytes(VoicePack.Model+"\0"));
        if(model==IntPtr.Zero) throw new IOException("Türkçe model okunamadı.");
        IntPtr rec=IntPtr.Zero, mic=IntPtr.Zero;
        var headers=new List<IntPtr>(); var buffers=new List<IntPtr>();
        var prepared=new List<IntPtr>(); int size=Marshal.SizeOf(typeof(Header));
        using(var signal=new AutoResetEvent(false)) try {
            rec=vosk_recognizer_new(model,16000); if(rec==IntPtr.Zero) throw new IOException("Ses tanıma başlatılamadı.");
            vosk_recognizer_set_grm(rec,Encoding.UTF8.GetBytes(new JavaScriptSerializer().Serialize(phrases)+"\0"));
            var format=new Format{tag=1,channels=1,rate=16000,bytes=32000,align=2,bits=16};
            Check(waveInOpen(out mic,uint.MaxValue,ref format,signal.SafeWaitHandle.DangerousGetHandle(),IntPtr.Zero,0x50000));
            for(int i=0;i<8;i++){
                var buf=Marshal.AllocHGlobal(6400); buffers.Add(buf);
                var ptr=Marshal.AllocHGlobal(size); headers.Add(ptr);
                Marshal.StructureToPtr(new Header{data=buf,length=6400},ptr,false);
                Check(waveInPrepareHeader(mic,ptr,size)); prepared.Add(ptr);
                Check(waveInAddBuffer(mic,ptr,size));
            }
            int next=0; var json=new JavaScriptSerializer();
            Check(waveInStart(mic)); ready();
            WaitHandle[] events={stop.WaitHandle,signal};
            while(!stop.IsCancellationRequested){
                int eventId=WaitHandle.WaitAny(events,5000);
                if(eventId==0)break;
                if(eventId==WaitHandle.WaitTimeout)throw new IOException("Mikrofondan ses akışı kesildi. Dinlemeyi tekrar aç.");
                while(!stop.IsCancellationRequested){
                    var ptr=headers[next]; var h=(Header)Marshal.PtrToStructure(ptr,typeof(Header));
                    if((h.flags&1)==0)break;
                    int result=vosk_recognizer_accept_waveform(rec,h.data,(int)h.recorded);
                    if(result<0)throw new IOException("Ses çözümlenemedi.");
                    if(result==1){
                        IntPtr str=vosk_recognizer_result(rec); int n=0;
                        while(Marshal.ReadByte(str,n)!=0)n++;
                        var bytes=new byte[n];Marshal.Copy(str,bytes,0,n);
                        var obj=json.Deserialize<Dictionary<string,string>>(Encoding.UTF8.GetString(bytes));
                        if(!String.IsNullOrWhiteSpace(obj["text"]))heard(obj["text"]);
                    }
                    Check(waveInAddBuffer(mic,ptr,size)); next=(next+1)%headers.Count;
                }
            }
        } finally {
            if(mic!=IntPtr.Zero){waveInReset(mic);foreach(var p in prepared)waveInUnprepareHeader(mic,p,size);waveInClose(mic);}
            foreach(var p in headers)Marshal.FreeHGlobal(p);
            foreach(var p in buffers)Marshal.FreeHGlobal(p);
            if(rec!=IntPtr.Zero)vosk_recognizer_free(rec); vosk_model_free(model);
        }
    }
}
