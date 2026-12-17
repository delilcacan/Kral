using Microsoft.Win32;
using System;
using System.Windows.Forms;
static class Startup {
    const string Key=@"Software\Microsoft\Windows\CurrentVersion\Run";
    static string Command { get{return "\""+Application.ExecutablePath+"\" --tray";} }
    public static bool Enabled(){
        using(var k=Registry.CurrentUser.OpenSubKey(Key))return k!=null && String.Equals(k.GetValue("Kral") as string,Command,StringComparison.OrdinalIgnoreCase);
    }
    public static void Set(bool on){
        using(var k=Registry.CurrentUser.CreateSubKey(Key)){if(on)k.SetValue("Kral",Command);else k.DeleteValue("Kral",false);}
    }
}
