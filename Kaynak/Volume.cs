using System;
using System.Runtime.InteropServices;
static class Volume {
    public static string Words(int n) {
        string[] units={"sıfır","bir","iki","üç","dört","beş","altı","yedi","sekiz","dokuz"};
        string[] tens={"","on","yirmi","otuz","kırk","elli","altmış","yetmiş","seksen","doksan"};
        if(n==100)return "yüz";
        if(n<10)return units[n];
        return tens[n/10]+(n%10==0?"":" "+units[n%10]);
    }
    public static bool TryLevel(string text,out int level){
        if(Int32.TryParse(text,out level))return level>=0&&level<=100;
        for(int i=0;i<=100;i++)if(Catalog.Key(Words(i))==text){level=i;return true;}
        level=0;return false;
    }
    public static string Set(int level){
        object enumerator=new DeviceEnumerator(); Device device=null; object endpoint=null;
        try {
            Marshal.ThrowExceptionForHR(((Devices)enumerator).GetDefaultAudioEndpoint(0,1,out device));
            Guid id=typeof(Endpoint).GUID;
            Marshal.ThrowExceptionForHR(device.Activate(ref id,23,IntPtr.Zero,out endpoint));
            Guid context=Guid.Empty;
            Marshal.ThrowExceptionForHR(((Endpoint)endpoint).SetMasterVolumeLevelScalar(level/100f,ref context));
            if(level>0)Marshal.ThrowExceptionForHR(((Endpoint)endpoint).SetMute(false,ref context));
            return "Ses %"+level+" olarak ayarlandı.";
        } finally {
            if(endpoint!=null)Marshal.ReleaseComObject(endpoint);
            if(device!=null)Marshal.ReleaseComObject(device);
            Marshal.ReleaseComObject(enumerator);
        }
    }
    [ComImport,Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] class DeviceEnumerator {}
    [ComImport,Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface Devices {
        [PreserveSig]int EnumAudioEndpoints(int flow,int mask,out IntPtr devices);
        [PreserveSig]int GetDefaultAudioEndpoint(int flow,int role,out Device device);
    }
    [ComImport,Guid("D666063F-1587-4E43-81F1-B948E807363F"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface Device {
        [PreserveSig]int Activate(ref Guid id,int context,IntPtr activation,[MarshalAs(UnmanagedType.IUnknown)]out object endpoint);
    }
    [ComImport,Guid("5CDF2C82-841E-4546-9722-0CF74078229A"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface Endpoint {
        [PreserveSig]int RegisterControlChangeNotify(IntPtr callback);
        [PreserveSig]int UnregisterControlChangeNotify(IntPtr callback);
        [PreserveSig]int GetChannelCount(out uint count);
        [PreserveSig]int SetMasterVolumeLevel(float level,ref Guid context);
        [PreserveSig]int SetMasterVolumeLevelScalar(float level,ref Guid context);
        [PreserveSig]int GetMasterVolumeLevel(out float level);
        [PreserveSig]int GetMasterVolumeLevelScalar(out float level);
        [PreserveSig]int SetChannelVolumeLevel(uint channel,float level,ref Guid context);
        [PreserveSig]int SetChannelVolumeLevelScalar(uint channel,float level,ref Guid context);
        [PreserveSig]int GetChannelVolumeLevel(uint channel,out float level);
        [PreserveSig]int GetChannelVolumeLevelScalar(uint channel,out float level);
        [PreserveSig]int SetMute([MarshalAs(UnmanagedType.Bool)]bool mute,ref Guid context);
    }
}
