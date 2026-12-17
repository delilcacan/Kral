using System;
using System.Diagnostics;
using System.IO;
using System.Windows.Forms;
using Microsoft.Win32;

static class Website {
    public const string Prefix="chrome-new:";
    public static string Validate(string value) {
        Uri uri;
        if(!Uri.TryCreate(value.Trim(),UriKind.Absolute,out uri) ||
            (uri.Scheme!="https" && uri.Scheme!="http") || String.IsNullOrEmpty(uri.Host))
            throw new ArgumentException("https:// ile başlayan geçerli bir site adresi gir.");
        return uri.AbsoluteUri;
    }
    public static string Label(string target){
        return target.StartsWith(Prefix)?new Uri(target.Substring(Prefix.Length)).Host:Path.GetFileNameWithoutExtension(target);
    }
    public static async System.Threading.Tasks.Task Open(string target){
        string url=Validate(target.Substring(Prefix.Length));
        string chrome=null;
        foreach(var hive in new[]{Registry.CurrentUser,Registry.LocalMachine}) {
            using(var key=hive.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths\chrome.exe")){
                var path=key==null?null:key.GetValue(null) as string;
                if(path!=null&&File.Exists(path)){chrome=path;break;}
            }
        }
        if(chrome==null)foreach(var folder in new[]{Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData)}){
            string path=Path.Combine(folder,"Google","Chrome","Application","chrome.exe");
            if(File.Exists(path)){chrome=path;break;}
        }
        if(chrome==null)throw new IOException("Google Chrome bulunamadı.");
        var previous=ChromeWindow.Snapshot();
        Process.Start(new ProcessStartInfo(chrome,"--new-window \""+url.Replace("\"","%22")+"\""){UseShellExecute=true});
        await ChromeWindow.RevealNew(previous);
    }
}
sealed class WebsiteDialog:Form {
    public string Target;
    public WebsiteDialog(){
        Style.Window(this,"Site ekle",460,177);
        Style.At(this,Style.Label("Yeni Chrome penceresinde açılacak site",420,30,11,true),20,15);
        var url=new TextBox{Text="https://"};url.SetBounds(20,57,420,28);Controls.Add(url);
        var add=Style.Btn("Ekle",95,35,true);Style.At(this,add,345,117);
        add.Click+=(s,e)=>{try{Target=Website.Prefix+Website.Validate(url.Text);DialogResult=DialogResult.OK;}catch(ArgumentException ex){MessageBox.Show(this,ex.Message);}};
        AcceptButton=add;Shown+=(s,e)=>{url.Focus();url.SelectionStart=url.TextLength;};
    }
}
