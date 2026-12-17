using System;
using System.Runtime.InteropServices;

static class Media {
    [DllImport("user32.dll")]
    static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")]
    static extern IntPtr GetShellWindow();
    [DllImport("user32.dll", SetLastError=true)]
    static extern IntPtr SendMessageTimeout(IntPtr window, uint message,
        IntPtr wparam, IntPtr lparam, uint flags, uint timeout, out UIntPtr result);
    [DllImport("user32.dll", SetLastError=true)]
    static extern bool LockWorkStation();

    public static string Execute(string command) {
        if(command=="ekrani kilitle") {
            if(!LockWorkStation())
                throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
            return "Ekran kilitlendi.";
        }
        int action=command=="sonraki sarki"?11:command=="duraklat"?47:46;
        IntPtr window=GetForegroundWindow();
        if(window==IntPtr.Zero)window=GetShellWindow();
        if(window==IntPtr.Zero)return "Medya komutu gönderilecek pencere bulunamadı.";
        UIntPtr result;
        if(SendMessageTimeout(window,0x0319,window,new IntPtr(action<<16),2,1500,out result)==IntPtr.Zero)
            return "Oynatıcı medya komutuna yanıt vermedi.";
        return "Medya komutu gönderildi.";
    }
}
