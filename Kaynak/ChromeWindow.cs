using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading.Tasks;

static class ChromeWindow {
    delegate bool WindowCallback(IntPtr window,IntPtr parameter);
    [DllImport("user32.dll")] static extern bool EnumWindows(WindowCallback callback,IntPtr parameter);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr window);
    [DllImport("user32.dll")] static extern bool IsIconic(IntPtr window);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr window,out uint process);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr window);
    [DllImport("user32.dll")] static extern bool BringWindowToTop(IntPtr window);
    [DllImport("user32.dll")] static extern bool ShowWindowAsync(IntPtr window,int command);
    [DllImport("user32.dll")] static extern bool AttachThreadInput(uint first,uint second,bool attach);
    [DllImport("kernel32.dll")] static extern uint GetCurrentThreadId();

    public static HashSet<IntPtr> Snapshot(){
        var windows=new HashSet<IntPtr>();
        EnumWindows((window,parameter)=>{
            if(!IsWindowVisible(window))return true;
            uint id;GetWindowThreadProcessId(window,out id);
            try {using(var process=Process.GetProcessById((int)id))
                if(process.ProcessName.Equals("chrome",StringComparison.OrdinalIgnoreCase))windows.Add(window);
            } catch(ArgumentException){} catch(InvalidOperationException){}
            return true;
        },IntPtr.Zero);
        return windows;
    }
    public static async Task RevealNew(HashSet<IntPtr> previous){
        for(int attempt=0;attempt<40;attempt++){
            foreach(var window in Snapshot()){
                if(previous.Contains(window))continue;
                if(IsIconic(window))ShowWindowAsync(window,9);
                if(SetForegroundWindow(window))return;
                uint ignored;
                uint foregroundThread=GetWindowThreadProcessId(GetForegroundWindow(),out ignored);
                uint current=GetCurrentThreadId();
                bool attached=foregroundThread!=0 && foregroundThread!=current &&
                    AttachThreadInput(current,foregroundThread,true);
                try {BringWindowToTop(window);SetForegroundWindow(window);}
                finally {if(attached)AttachThreadInput(current,foregroundThread,false);}
                if(GetForegroundWindow()==window)return;
            }
            await Task.Delay(200);
        }
        throw new InvalidOperationException("Site açıldı, ancak Chrome penceresi öne getirilemedi.");
    }
}
