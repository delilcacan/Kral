using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
using System.Diagnostics;
using System.Linq;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using System.Runtime.InteropServices;
using System.Media;

static class Style {
    public static Color Bg=Color.FromArgb(247,248,245), Ink=Color.FromArgb(30,40,33), Mint=Color.FromArgb(216,237,219);
    public static Font Font(float size,bool bold=false){return new Font("Segoe UI",size,bold?FontStyle.Bold:FontStyle.Regular);}
    public static Button Btn(string text,int w,int h,bool green=false){
        var b=new Button{Text=text,Width=w,Height=h,BackColor=green?Mint:Color.White,ForeColor=Ink,Font=Font(10),FlatStyle=FlatStyle.Flat,Cursor=Cursors.Hand};
        b.FlatAppearance.BorderColor=Color.FromArgb(210,218,211);return b;
    }
    public static void At(Control parent,Control child,int x,int y){child.Location=new Point(x,y);parent.Controls.Add(child);}
    public static Label Label(string text,int w,int h,float size,bool bold=false){return new Label{Text=text,Size=new Size(w,h),Font=Font(size,bold),ForeColor=Ink,TextAlign=ContentAlignment.MiddleLeft};}
    public static void Window(Form f,string name,int w,int h){f.Text=name;f.BackColor=Bg;f.Font=Font(10);f.ForeColor=Ink;f.AutoScaleMode=AutoScaleMode.Dpi;f.ClientSize=new Size(w,h);f.FormBorderStyle=FormBorderStyle.FixedSingle;f.MaximizeBox=false;f.StartPosition=FormStartPosition.CenterScreen;}
}

sealed class Editor:Form {
    TextBox name=new TextBox(); ListBox list=new ListBox(); List<string> paths; public Mode Result;
    public Editor(Mode mode,List<Mode> modes,Catalog apps){
        Style.Window(this,"Kral · Mod düzenle",460,354);
        Style.At(this,Style.Label("Mod adı",360,24,10,true),20,14);
        name.SetBounds(20,44,420,28);name.Text=mode==null?"":mode.Name;Controls.Add(name);
        Style.At(this,Style.Label("Birlikte açılacaklar",390,24,10,true),20,86);
        list.SetBounds(20,115,420,120);list.HorizontalScrollbar=true;Controls.Add(list);
        paths=mode==null?new List<string>():new List<string>(mode.Targets);RefreshList();
        var file=Style.Btn("+ Uygulama / dosya",155,32);Style.At(this,file,20,240);
        file.Click+=(s,e)=>{using(var d=new AppPicker(apps))if(d.ShowDialog(this)==DialogResult.OK)Add(d.Selected);};
        var folder=Style.Btn("+ Klasör",90,32);Style.At(this,folder,182,240);
        folder.Click+=(s,e)=>{using(var d=new FolderBrowserDialog())if(d.ShowDialog(this)==DialogResult.OK)Add(d.SelectedPath);};
        var site=Style.Btn("+ Site",80,32);Style.At(this,site,280,240);
        site.Click+=(s,e)=>{using(var d=new WebsiteDialog())if(d.ShowDialog(this)==DialogResult.OK)Add(d.Target);};
        var remove=Style.Btn("Çıkar",70,32);Style.At(this,remove,370,240);remove.Click+=(s,e)=>{if(list.SelectedIndex>=0){paths.RemoveAt(list.SelectedIndex);RefreshList();}};
        var save=Style.Btn("Kaydet",100,37,true);Style.At(this,save,340,299);
        save.Click+=(s,e)=>{var k=Catalog.Key(name.Text);if(k.Length==0||paths.Count==0||modes.Any(m=>m!=mode&&Catalog.Key(m.Name)==k)){
            MessageBox.Show(this,"Benzersiz bir mod adı ve en az bir öğe seç.");return;}
            Result=new Mode{Name=name.Text.Trim(),Targets=paths};DialogResult=DialogResult.OK;};
        if(mode!=null){var del=Style.Btn("Modu sil",86,37);Style.At(this,del,20,299);
            del.Click+=(s,e)=>{if(MessageBox.Show(this,"“"+mode.Name+"” modu silinsin mi?","Kral",MessageBoxButtons.YesNo)==DialogResult.Yes)DialogResult=DialogResult.OK;};}
    }
    void Add(string p){if(!paths.Contains(p,StringComparer.OrdinalIgnoreCase))paths.Add(p);RefreshList();}
    void RefreshList(){list.Items.Clear();foreach(var p in paths)list.Items.Add(Website.Label(p)+"   ·   "+(p.StartsWith(Website.Prefix)?p.Substring(Website.Prefix.Length):p));}
}

sealed class PanelForm:Form {
    Catalog apps;Config cfg;FlowLayoutPanel modes=new FlowLayoutPanel();TextBox command=new TextBox();
    Button voice;Label feedback;NotifyIcon tray;CancellationTokenSource cancel;
    bool busy,working,exiting,armed,restartVoice; DateTime until;
    System.Windows.Forms.Timer timer=new System.Windows.Forms.Timer{Interval=5000};
    public PanelForm(Catalog catalog,Config settings){
        apps=catalog;cfg=settings;Style.Window(this,"Kral",504,451);
        Style.At(this,Style.Label("Kral",190,51,28,true),23,12);
        voice=Style.Btn("Mikrofonu aç",155,36,true);Style.At(this,voice,325,23);voice.Click+=async(s,e)=>await Toggle();
        Style.At(this,Style.Label("Modlar",230,32,15,true),24,85);
        var add=Style.Btn("+ Yeni mod",110,30);Style.At(this,add,370,86);add.Click+=(s,e)=>Edit(null);
        modes.SetBounds(24,130,456,179);modes.FlowDirection=FlowDirection.TopDown;modes.WrapContents=false;modes.AutoScroll=true;Controls.Add(modes);Render();
        Style.At(this,Style.Label("Komut",230,24,10,true),24,320);
        command.SetBounds(24,351,350,30);command.Font=Style.Font(12);Controls.Add(command);
        var go=Style.Btn("Çalıştır",96,32,true);Style.At(this,go,384,349);go.Click+=async(s,e)=>await Submit();
        command.KeyDown+=async(s,e)=>{if(e.KeyCode==Keys.Enter){e.SuppressKeyPress=true;await Submit();}};
        feedback=Style.Label("Örneğin “Ders modunu aç”",456,51,10);Style.At(this,feedback,24,391);
        Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);tray=new NotifyIcon{Icon=Icon,Text="Kral",Visible=true};
        var menu=new ContextMenuStrip();menu.Items.Add("Kral’ı aç",null,(s,e)=>Reveal());
        menu.Items.Add("Mikrofonu aç / kapat",null,async(s,e)=>await Toggle());
        var startup=new ToolStripMenuItem("Windows ile başlat");menu.Items.Add(startup);menu.Opening+=(s,e)=>{try{startup.Checked=Startup.Enabled();}catch(Exception){startup.Enabled=false;}};startup.Click+=(s,e)=>{try{Startup.Set(!startup.Checked);}catch(Exception ex){Status(ex.Message);}};
        menu.Items.Add("Çıkış",null,(s,e)=>{exiting=true;Close();});tray.ContextMenuStrip=menu;tray.DoubleClick+=(s,e)=>Reveal();
        timer.Tick+=(s,e)=>{Disarm();Status("Kral dinliyor.");};
        Shown+=async(s,e)=>{if(Environment.GetCommandLineArgs().Contains("--tray"))Hide();if(cfg.Listen&&VoicePack.Ready)await StartVoice();};
    }
    void Reveal(){Show();WindowState=FormWindowState.Normal;Activate();command.Focus();}
    void Edit(Mode old){using(var d=new Editor(old,cfg.Modes,apps))if(d.ShowDialog(this)==DialogResult.OK){
        var original=cfg.Modes;cfg.Modes=new List<Mode>(original);
        if(old==null)cfg.Modes.Add(d.Result);else if(d.Result==null)cfg.Modes.Remove(old);else cfg.Modes[cfg.Modes.IndexOf(old)]=d.Result;
        try{cfg.Save();Render();if(cancel!=null){restartVoice=true;cancel.Cancel();}}catch(Exception e){cfg.Modes=original;Status(e.Message);}
    }}
    void Render(){
        while(modes.Controls.Count>0)modes.Controls[0].Dispose();
        foreach(var m in cfg.Modes){
            var p=new Panel{Width=433,Height=70,BackColor=Color.White,Margin=new Padding(0,0,0,7)};
            var title=Style.Label(m.Name+" modu",268,26,12,true);title.AutoEllipsis=true;Style.At(p,title,13,7);
            var sub=Style.Label(String.Join("  ·  ",m.Targets.Select(Website.Label)),265,24,9);sub.AutoEllipsis=true;Style.At(p,sub,13,35);
            var edit=Style.Btn("Düzenle",72,32);Style.At(p,edit,281,19);edit.Click+=(s,e)=>Edit(m);
            var run=Style.Btn("Aç",56,32,true);Style.At(p,run,362,19);run.Click+=async(s,e)=>await Run(m.Name+" modunu aç");modes.Controls.Add(p);
        }
    }
    void Status(string msg){feedback.Text=msg;if(!Visible){tray.BalloonTipTitle="Kral";tray.BalloonTipText=msg;tray.ShowBalloonTip(1800);}}
    async Task Submit(){string input=command.Text.Trim();if(input.Length==0)return;command.Clear();await Run(input);}
    async Task Run(string input){if(busy)return;busy=true;try{Status(await Engine.Execute(input,cfg,apps));}catch(Exception e){Status(e.Message);}finally{busy=false;}}
    void Disarm(){timer.Stop();armed=false;}
    async void Heard(string raw){
        string key=Catalog.Key(raw);
        bool waiting=armed&&DateTime.UtcNow<until;Disarm();
        if(key=="kral"||key=="hey kral"){armed=true;until=DateTime.UtcNow.AddSeconds(5);timer.Start();new SoundPlayer(System.Reflection.Assembly.GetExecutingAssembly().GetManifestResourceStream("tick.wav")).Play();feedback.Text="Dinliyorum…";return;}
        if(key.StartsWith("hey kral "))key=key.Substring(9);
        else if(key.StartsWith("kral "))key=key.Substring(5);
        else if(!waiting)return;
        command.Text=raw;
        if(key.EndsWith(" ac") && !key.Contains(" modu") && !key.StartsWith("uygulama ") && Engine.RadioCommand(key)==null){
            Status("Uygulama açmak için “uygulama” diyerek adını söyle.");return;
        }
        await Run(key);
    }
    void Post(Action f){if(!IsDisposed&&IsHandleCreated)try{BeginInvoke(f);}catch(InvalidOperationException){}}
    async Task Toggle(){
        if(working)return;
        if(cancel!=null){restartVoice=false;cfg.Listen=false;try{cfg.Save();}catch(Exception e){Status(e.Message);}Disarm();voice.Enabled=false;cancel.Cancel();return;}
        working=true;voice.Enabled=false;
        try{
            if(!VoicePack.Ready)await Task.Run(()=>VoicePack.Install(m=>Post(()=>Status(m))));
        }catch(Exception e){Status("Ses paketi indirilemedi. İnterneti kontrol edip tekrar dene. "+e.GetBaseException().Message);return;}
        finally{working=false;voice.Enabled=true;}
        await StartVoice();
    }
    async Task StartVoice(){
        if(cancel!=null||exiting)return;
        var phrases=new List<string>{"[unk]","kral","hey kral","wifi aç","wifi kapat","vay fay aç","vay fay kapat","bluetooth aç","bluetooth kapat","blutut aç","blutut kapat","interneti paylaş","mobil etkin nokta aç","mobil etkin nokta kapat"};
        foreach(var mode in cfg.Modes){phrases.Add(mode.Name.ToLower(new System.Globalization.CultureInfo("tr-TR"))+" modunu aç");phrases.Add(mode.Name.ToLower(new System.Globalization.CultureInfo("tr-TR"))+" modu aç");}
        phrases.AddRange(new[]{"duraklat","dur","durdur","videoyu durdur","devam et","oynat","sonraki şarkı","ekranı kilitle","kilitle","kilit"});
        for(int level=0;level<=100;level++)phrases.Add("ses "+Volume.Words(level));
        foreach(var app in apps.Items.Keys)phrases.Add("uygulama "+app+" aç");
        phrases.AddRange(phrases.Where(x=>x!="[unk]").Select(x=>"kral "+x).ToArray());
        var token=new CancellationTokenSource();cancel=token;voice.Text="Başlatılıyor…";voice.Enabled=false;
        try{await Task.Run(()=>Voice.Listen(token.Token,x=>Post(()=>{if(!token.IsCancellationRequested)Heard(x);}),()=>Post(()=>{
            if(token.IsCancellationRequested)return;cfg.Listen=true;try{cfg.Save();}catch(IOException e){Status(e.Message);}
            voice.Text="Dinlemeyi durdur";voice.Enabled=true;Status("Hazır. “Kral” diye seslen.");}),phrases.ToArray()));
            Status("Mikrofon kapalı.");
        }catch(Exception e){Status(e.GetBaseException().Message);}
        finally{Disarm();cancel=null;token.Dispose();voice.Text="Mikrofonu aç";voice.Enabled=true;}
        if(restartVoice&&!exiting){restartVoice=false;await StartVoice();}
    }
    protected override void OnFormClosing(FormClosingEventArgs e){
        if(!exiting&&e.CloseReason==CloseReason.UserClosing){e.Cancel=true;Hide();return;}
        exiting=true;restartVoice=false;if(cancel!=null)cancel.Cancel();timer.Stop();tray.Visible=false;tray.Dispose();base.OnFormClosing(e);
    }
}

static class Program {
    [DllImport("user32.dll")]static extern bool SetProcessDPIAware();
    [STAThread] static int Main(string[] args){
        SetProcessDPIAware();Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
        try{
            using(var mutex=new Mutex(false,@"Local\KralAssistant_v1")){
                if(!mutex.WaitOne(0)){MessageBox.Show("Kral zaten açık. Saatin yanındaki K simgesine çift tıkla.");return 0;}
                var apps=new Catalog();var cfg=Config.Load(apps);
                if(args.Contains("--self-test")){
                    if(Catalog.Key("Wi-Fi’yi Aç")!="wi fi yi ac"||Engine.RadioCommand("wi fi yi ac")!="wifi on"||Engine.RadioCommand("interneti paylas")!="hotspot on")return 2;
                    if(Engine.Execute("uydurma",cfg,apps).Result.StartsWith("Komut bulunamadı")==false)return 3;
                    using(var f=new PanelForm(apps,cfg)){f.CreateControl();}
                    using(var ed=new Editor(null,cfg.Modes,apps)){ed.CreateControl();}return 0;
                }
                Application.Run(new PanelForm(apps,cfg));return 0;
            }
        }catch(Exception e){if(!args.Contains("--self-test"))MessageBox.Show(e.Message,"Kral");return 1;}
    }
}
