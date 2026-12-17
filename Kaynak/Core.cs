using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Web.Script.Serialization;
using System.Threading.Tasks;
using System.Reflection;

public class Mode { public string Name {get;set;} public List<string> Targets {get;set;} }
public class Config {
    public List<Mode> Modes {get;set;} public bool Listen {get;set;} public bool MealSetup {get;set;}
    public static readonly string Dir=Path.GetDirectoryName(VoicePack.Root);
    static string Settings {get{return Path.Combine(Dir,"ayarlar.json");}}
    public static Config Load(Catalog apps){
        if(File.Exists(Settings)){
            var c=new JavaScriptSerializer().Deserialize<Config>(File.ReadAllText(Settings));
            if(c==null||c.Modes==null||c.Modes.Any(m=>m==null||String.IsNullOrWhiteSpace(m.Name)||m.Targets==null))throw new IOException("Mod ayarları okunamadı.");
            if(!c.MealSetup){
                if(!c.Modes.Any(m=>Catalog.Key(m.Name)=="yemek"))
                    c.Modes.Add(new Mode{Name="Yemek",Targets=new List<string>{}});
                c.MealSetup=true;
                c.Save();
            }
            return c;
        }
        var targets=new[]{"Obsidian","STM32CubeIDE"}.Select(apps.Find).Where(x=>x!=null).ToList();
        if(targets.Count==0)targets.Add(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments));
        return new Config{Modes=new List<Mode>{new Mode{Name="Ders",Targets=targets},new Mode{Name="Yemek",Targets=new List<string>{}}},MealSetup=true};
    }
    public void Save(){
        Directory.CreateDirectory(Dir);string tmp=Settings+".tmp";
        File.WriteAllText(tmp,new JavaScriptSerializer().Serialize(this),new UTF8Encoding(false));
        if(File.Exists(Settings))File.Replace(tmp,Settings,null);else File.Move(tmp,Settings);
    }
}
public class Catalog {
    public Dictionary<string,string> Items=new Dictionary<string,string>();
    public static string Key(string s){
        s=(s??"").ToLower(new CultureInfo("tr-TR")).Replace('ı','i').Replace('ş','s').Replace('ğ','g').Replace('ç','c').Replace('ö','o').Replace('ü','u');
        return Regex.Replace(s,@"[^a-z0-9]+"," ").Trim();
    }
    static readonly Dictionary<string,string> Aliases=new Dictionary<string,string>{{"krom","google chrome"},{"chrome","google chrome"},{"obsidyen","obsidian"},{"kup","stm32cubeide"},{"kubu","stm32cubeide"}};
    public Catalog(){
        object shell=null;
        try {
            shell=Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application"));
            dynamic folder=((dynamic)shell).NameSpace("shell:AppsFolder");
            foreach(dynamic item in folder.Items()){
                string name=(string)item.Name; string id=(string)item.Path;
                if(!String.IsNullOrWhiteSpace(name)&&!String.IsNullOrWhiteSpace(id))
                    Items[Key(name)]=File.Exists(id)?id:"shell:AppsFolder\\"+id;
            }
        } catch(System.Runtime.InteropServices.COMException) {}
        finally {if(shell!=null)System.Runtime.InteropServices.Marshal.FinalReleaseComObject(shell);}

        foreach(var folder in new[]{Environment.SpecialFolder.Programs,Environment.SpecialFolder.CommonPrograms}){
            var dirs=new Stack<string>();dirs.Push(Environment.GetFolderPath(folder));
            while(dirs.Count>0){var d=dirs.Pop();try {
                foreach(var f in Directory.GetFiles(d,"*.lnk")){string key=Key(Path.GetFileNameWithoutExtension(f));if(!Items.ContainsKey(key))Items.Add(key,f);}
                foreach(var sub in Directory.GetDirectories(d))if((File.GetAttributes(sub)&FileAttributes.ReparsePoint)==0)dirs.Push(sub);
            } catch(UnauthorizedAccessException){} catch(IOException){} }
        }
    }
    public string Find(string name){
        string key=Key(name),alias,path;if(Aliases.TryGetValue(key,out alias))key=alias;
        if(Items.TryGetValue(key,out path))return path;
        var matches=Items.Where(p=>p.Key.StartsWith(key+" ")).Take(2).ToArray();
        return matches.Length==1?matches[0].Value:null;
    }
}
static class Engine {
    public static string RadioCommand(string key){
        var m=Regex.Match(key,@"^(mobil etkin noktayi|mobil etkin nokta|etkin noktayi|hotspotu|hotspot|internet paylasimini|bluetooth u|bluetoothu|bluetooth|blututu|blutut|wi fi yi|wi fi|vay fi|vayfay i|wifi yi|wifi|wifiyi|vayfayi|vay fay|vayfay) (ac|kapat)$");
        if(key=="interneti paylas")return "hotspot on";
        if(!m.Success)return null;
        string a=m.Groups[1].Value; return (a.StartsWith("bl")?"bt":(a.StartsWith("w")||a.StartsWith("v")?"wifi":"hotspot"))+(m.Groups[2].Value=="ac"?" on":" off");
    }
    public static async Task<string> Radio(string args){
        // Only internally generated command identifiers reach this function.
        string script;using(var reader=new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream("Radio.ps1")))script=reader.ReadToEnd();
        var command="& {"+script+"\n} "+args;
        var psi=new ProcessStartInfo("powershell.exe","-NoProfile -NonInteractive -EncodedCommand "+Convert.ToBase64String(Encoding.Unicode.GetBytes(command))){
            UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,StandardOutputEncoding=Encoding.UTF8};
        using(var p=Process.Start(psi)){
            var output=p.StandardOutput.ReadToEndAsync();
            if(!await Task.Run(()=>p.WaitForExit(35000))){try{p.Kill();}catch(InvalidOperationException){}return "Windows yanıt vermedi.";}
            string msg=(await output).Trim();if(p.ExitCode!=0 && args.StartsWith("hotspot ") && !args.EndsWith("check")){Process.Start(new ProcessStartInfo("ms-settings:network-mobilehotspot"){UseShellExecute=true});return "Doğrudan kontrol kullanılamadı. Mobil etkin nokta ayarları açıldı.";}return msg.Length>0?msg:"Windows işlemi tamamlayamadı.";
        }
    }
    public static async Task Open(string target){
        if(target.StartsWith(Website.Prefix,StringComparison.Ordinal)){await Website.Open(target);return;}
        if(target.StartsWith("shell:AppsFolder\\",StringComparison.Ordinal)){Process.Start("explorer.exe",target);return;}
        if(!File.Exists(target)&&!Directory.Exists(target))throw new IOException("Bulunamadı: "+Path.GetFileName(target));
        Process.Start(new ProcessStartInfo(target){UseShellExecute=true});
    }
    public static async Task<string> RunMode(Mode mode){
        var failed=new List<string>();
        foreach(string t in mode.Targets){try{await Open(t);}catch(Exception){failed.Add(Path.GetFileNameWithoutExtension(t));}}
        return failed.Count==0?mode.Name+" modu açıldı.":"Açılamadı: "+String.Join(", ",failed);
    }
    public static async Task<string> Execute(string input, Config cfg,Catalog apps){
        string key=Catalog.Key(input); if(key.StartsWith("kral "))key=key.Substring(5);
        if(key=="dur"||key=="durdur"||key=="videoyu durdur")key="duraklat";
        if(key=="oynat")key="devam et";
        if(key=="kilitle"||key=="kilit")key="ekrani kilitle";
        if(key=="duraklat"||key=="devam et"||key=="sonraki sarki"||key=="ekrani kilitle")return Media.Execute(key);
        if(key.StartsWith("ses ")){int level;if(Volume.TryLevel(key.Substring(4),out level))return Volume.Set(level);return "Ses için 0 ile 100 arasında bir değer söyle."; }
        string radio=RadioCommand(key);if(radio!=null)return await Radio(radio);
        foreach(var m in cfg.Modes){
            var k=Catalog.Key(m.Name);
            if(k=="work"&&!cfg.Modes.Any(other=>Catalog.Key(other.Name)=="word"))key=Regex.Replace(key,@"^word(?= modu)","work");
            key=key.Replace(" modunu"," modu").Replace(" modun"," modu").Replace(" moduna"," modu");
            if(key==k+" modu"||key==k+" modunu ac"||key==k+" modu ac")return await RunMode(m);
        }
        if(key.EndsWith(" ac")){
            string name=key.Substring(0,key.Length-3);
            if(name.StartsWith("uygulama "))name=name.Substring(9);
            var path=apps.Find(name)??apps.Find(Regex.Replace(name,@"(?: (?:yi|yu|i|u)|yi|yu|i|u)$",""));
            if(path!=null){await Open(path);return Path.GetFileNameWithoutExtension(path)+" açıldı.";}
        }
        return "Komut bulunamadı. Örneğin “Ders modunu aç” diyebilirsin.";
    }
}
