// Coastline desktop settings. GPL-3.0-or-later, 2026-12-16.
using System;
using System.IO;
using System.IO.Compression;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;
using Microsoft.Win32;

internal sealed class Setting {
    internal string Key,Group,Title,Help,Initial,Kind,Timing;
    internal string[] Options;
}
internal sealed class Setup {
    internal static readonly bool Offline=Environment.GetCommandLineArgs().Skip(1)
        .Any(a=>a=="--check-ui" || a=="--preview" || a=="--settings-preview");
    internal static readonly string Root=Offline ? Path.Combine(Path.GetTempPath(),"Coastline-"+Guid.NewGuid().ToString("N")) :
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Coastline");
    internal static readonly string Data=Path.Combine(Root,@"data\7952987A");
    internal static readonly string GameIni=Path.Combine(Data,"settings.ini");
    internal static readonly string Keys=Path.Combine(Root,"bindings.ini");
    internal static readonly string Saved=Path.Combine(Root,"backups");
    internal static readonly List<Setting> Catalog=Build();
    internal readonly Dictionary<string,string> V=new Dictionary<string,string>();
    internal int Id;
    static string[] Resource(string name) {
        using(var r=new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream(name)))return r.ReadToEnd().Split(new[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries);
    }
    static List<Setting> Build(){
        var result=new List<Setting>();
        foreach(var line in Resource("catalog.tsv")){
            var a=line.Split('\t');string k=a[0],group="Display";
            if(a[1]=="Untested")group="Experimental";
            else if("upscaler upscaler_mode upscaler_sharpening upscaler_sharpener ray_reconstruction neural_rendering neural_rendering_scale frame_generation frame_generator reflex frame_warp frame_warp_reach".Split(' ').Contains(k))group="Upscaling";
            else if("texture_detail draw_scale crowd_density traffic_density".Split(' ').Contains(k))group="World";
            else if("depth_of_field first_person first_person_fov vignette aim_vignette dark_edges heat_haze motion_blur motion_blur_scale motion_blur_limit rain_fix".Split(' ').Contains(k))group="Effects";
            result.Add(new Setting{Key=k,Title=a[2],Help=a[3],Options=("default|"+a[4]).Split('|').Distinct().ToArray(),Group=group,Initial="default",Kind="ini",Timing=a[6]});
        }
        foreach(var line in Resource("extra.txt")){
            var a=line.Split('|');
            result.Add(new Setting{Key=a[1],Group=a[0],Title=a[2],Help=a[5],Options=a[4].Split(';'),Initial=a[3],Kind="launch",Timing="Restart"});
        }
        if(File.Exists(Keys))foreach(string line in File.ReadAllLines(Keys)){
            var p=line.Split('=');
            if(p.Length!=2||line.TrimStart().StartsWith("#")||line.TrimStart().StartsWith(";"))continue;
            string key=p[0].Trim();
            result.Add(new Setting{Key="key."+key,Group="Bindings",Title=key,Help="Keyboard, mouse or controller mapping. Separate alternate keys with a comma.",Initial=p[1].Trim(),Kind="key",Timing="Controls"});
        }
        return result;
    }
    internal Setup(int i,bool read){
        Id=i;
        foreach(var s in Catalog)V[s.Key]=s.Initial;
        V["resolution"]=i==2?"1664x936":"1280x720";V["display_mode"]="borderless";
        V["frame_rate"]="60";V["upscaler"]="dlss";V["upscaler_mode"]=new[]{"performance","quality","balanced","performance","native"}[i];
        V["upscaler_sharpening"]=i==0?"0.3":"0.2";V["upscaler_sharpener"]="rcas";
        V["ray_reconstruction"]="off";V["reflex"]="on";V["frame_generator"]="dlss";V["frame_generation"]="off";
        V["draw_scale"]=new[]{"50%","70%","80%","50%","50%"}[i];V["traffic_density"]=V["crowd_density"]=new[]{"40%","50%","65%","40%","40%"}[i];
        V["texture_detail"]=i==2?"full":"1 level down";
        if(i==3)V["resolution"]="1920x1080";
        if(i>=3){V["upscaler_sharpening"]="off";V["motion_blur"]="off";V["upscaler_sharpener"]="default";}
        if(read&&File.Exists(Location))Load(File.ReadAllLines(Location),false);
        if(read&&File.Exists(Keys))Load(File.ReadAllLines(Keys),true);
    }
    internal Setup Clone(){var b=new Setup(Id,false);foreach(var x in V)b.V[x.Key]=x.Value;return b;}
    internal string Location {get{return Path.Combine(Root,"custom-"+Id+".cfg");}}
    internal bool Changed {get{var orig=new Setup(Id,false);return Catalog.Any(s=>s.Kind!="key"&&s.Key!="frame_generation"&&V[s.Key]!=orig.V[s.Key]);}}
    internal string Fingerprint(){
        string src=String.Join("\n",Catalog.Where(s=>s.Kind!="key").Select(s=>s.Key+"="+V[s.Key]));
        using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(src)),0,5).Replace("-","");
    }
    internal void Load(IEnumerable<string> lines,bool keyboard) {
        foreach(string line in lines){
            var a=line.Split('=');if(a.Length!=2)continue;
            string key=(keyboard?"key.":"")+a[0].Trim(),val=a[1].Trim();
            Setting s=Catalog.FirstOrDefault(x=>x.Key==key);
            if(s==null || val.Length==0||val.Length>120||val.Contains("\n")||val.Contains("\r"))continue;
            if(s.Options!=null)val=s.Options.FirstOrDefault(x=>String.Equals(x,val,StringComparison.OrdinalIgnoreCase));
            if(val!=null)V[key]=val;
        }
    }
    internal static void Write(string path,IEnumerable<string> data){
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        string tmp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
        File.WriteAllLines(tmp,data,new UTF8Encoding(false));
        if(File.Exists(path))File.Replace(tmp,path,path+".previous");else File.Move(tmp,path);
    }
    internal void Save(string path){Write(path,Catalog.Where(s=>s.Kind!="key").Select(s=>s.Key+"="+V[s.Key]));}
    internal void Save(){Save(Location);}
    internal void SyncFile(string path,bool keyboard) {
        var todo=Catalog.Where(s=>keyboard?s.Kind=="key":s.Kind=="ini"&&s.Key!="resolution").ToDictionary(s=>keyboard?s.Key.Substring(4):s.Key,s=>V[s.Key]);
        var lines=File.Exists(path)?File.ReadAllLines(path).ToList():new List<string>{"[picture]"};
        bool modified=false;
        for(int n=0;n<lines.Count;n++){
            var a=lines[n].Split('=');if(a.Length!=2)continue;string k=a[0].Trim();
            if(!todo.ContainsKey(k))continue;
            if(a[1].Trim()!=todo[k]){lines[n]=k+" = "+todo[k];modified=true;}
            todo.Remove(k);
        }
        foreach(var kv in todo){lines.Add(kv.Key+" = "+kv.Value);modified=true;}
        if(modified)Write(path,lines);
    }
    internal void Snapshot(){
        string dir=Path.Combine(Data,"saves");if(!Directory.Exists(dir))return;
        Directory.CreateDirectory(Saved);
        string path=Path.Combine(Saved,"autosave-"+DateTime.Now.ToString("yyyyMMdd-HHmmss-fff")+".zip");
        ZipFile.CreateFromDirectory(dir,path,CompressionLevel.Fastest,false);
        foreach(string previous in Directory.GetFiles(Saved,"autosave-*.zip").OrderByDescending(t=>t).Skip(5))File.Delete(previous);
    }
    internal void BeforePlay(){
        if(V["backup"]=="on")Snapshot();
        SyncFile(GameIni,false);if(File.Exists(Keys))SyncFile(Keys,true);
        Save();
    }
    internal void AfterPlay(){if(File.Exists(GameIni))Load(File.ReadAllLines(GameIni),false);Save();}
    internal void Apply(ProcessStartInfo p,string engine) {
        var e=p.EnvironmentVariables;
        Action<string,string> env=(k,v)=>{e["LARP_"+k]=v;};
        Action<string,string> toggle=(k,v)=>env(k,V[v]=="on"?"1":"0");
        Action<string,string> optional=(k,v)=>{if(V[v]!="Auto")env(k,V[v]);};
        string fg=V["frame_generation"],gen=V["frame_generator"];
        if(V["resolution"]!="default")env("RESOLUTION",V["resolution"]);
        env("RT","hardware");toggle("ULTRAWIDE","ultrawide");toggle("PERF_OVERLAY","overlay");toggle("ASYNC_COMPUTE","async");
        env("LAZY_PIPELINES",V["pipeline"]=="Full library"?"0":"1");
        e["COASTLINE_PIPELINES"]=V["pipeline"]=="Scene first"?"scene":"wait";
        if(V["pipeline"]=="Wait for history")env("LAZY_DRAWN_REPLAY","1");
        if(V["banner"]=="off")env("HIDE_PIPELINE_BANNER","1");
        if(V["vsync"]=="on")env("VSYNC","1");
        if(V["tearing"]=="off")env("NO_TEARING","1");
        if(V["dred"]=="on")env("D3D12_DRED","1");
        if(V["language"]!="auto")env("GAME_LANGUAGE",V["language"]);
        if(V["weather"]=="on")env("WEATHER_FIX","1");
        if(V["rain"]=="on")env("RAIN_FIX","1");
        if(V["native_mods"]=="off")env("NO_MODS","1");else env("MODS_DIR",Path.Combine(Root,"mods"));
        optional("MIP_BIAS","bias");optional("KEPT_MIPS_MB","kept");optional("DSTORAGE_CACHE_GB","storage");
        optional("HOST_RAM_FLOOR_MB","ram_floor");optional("PRELOAD_NO_DEPTH","preload");toggle("SHED_DXIL","shed");toggle("WAIT_PIPELINES","wait_draws");
        optional("DLSS_PRESET","preset");optional("SUBRENDER_WORKERS","cpu_workers");
        optional("PIPELINE_WORKERS","boot_workers");optional("IN_WORLD_PIPELINE_WORKERS","play_workers");
        if(V["ds"]!="Auto"){env("DUALSENSE",V["ds"]=="Native"?"native":"auto");env("DS_SDL",V["ds"]=="Native"?"0":"1");}
        toggle("DS_TRIGGERS","ds_triggers");toggle("DS_HAPTICS","haptics");env("DS_TRIGGER_STRENGTH",V["strength"]);
        if(V["lightbar"]!="dynamic")env("DS_LIGHTBAR",V["lightbar"]);
        if(V["upscaler"]=="fsr"||gen=="fsr")env("FSR_PATH",Path.Combine(engine,"fsr"));
        if(V["upscaler"]=="xess"||gen=="xess")env("XESS_PATH",Path.Combine(engine,"xess"));
        if(gen=="xess" && (fg=="2x"||fg=="3x"||fg=="4x"))env("XESS_FG",fg.Substring(0,1));
        if((gen=="dlss"||gen=="default")&&(V["mfg"]=="on"||(V["mfg"]=="Auto"&&(fg=="3x"||fg=="4x")))){
            string file=Path.Combine(engine,@"mfg\MFGUnlocker.dll");
            if(!Offline)using(var sha=SHA256.Create())using(var stream=File.OpenRead(file)){
                if(BitConverter.ToString(sha.ComputeHash(stream)).Replace("-","")!="AE31D1D40AD47C017E7A61C94B40EE828475EBC544BF4A84711C70B7FA46DB7C")throw new Exception("Multi-frame module hash mismatch");
            }
            env("MFG_UNLOCKER",file);
        }
        if(V["int8"]!="off"){env("DLSS_INT8",V["int8"]);env("DLSS_INT8_DIR",Path.Combine(engine,"dlss-int8"));}
        p.Arguments+=" --console "+V["console"];
        if(V["stream_budget"]!="Auto")p.Arguments+=" --stream-budget "+V["stream_budget"];
        if(V["card_budget"]!="Auto")p.Arguments+=" --card-budget "+V["card_budget"];
        p.Arguments+=" --"+(V["intro"]=="on"?" -skipToIIS":"");
    }
}

internal sealed class ConfigWindow {
    internal readonly Window W;
    internal Setup Draft;
    readonly Setup defaults;
    readonly ListBox categories;
    readonly StackPanel rows;
    readonly TextBox search;
    readonly CheckBox changed;
    bool busy;
    T Find<T>(string key) where T:class {return (T)W.FindName(key);}
    static Brush Color(string hex){return (SolidColorBrush)new BrushConverter().ConvertFromString(hex);}
    internal ConfigWindow(Window parent, Setup source) {
        Draft=source.Clone();defaults=new Setup(Draft.Id,false);
        using(var f=Assembly.GetExecutingAssembly().GetManifestResourceStream("Panel.xaml"))W=(Window)XamlReader.Load(f);
        if(parent!=null) W.Owner=parent;
        W.Width=Math.Min(W.Width,SystemParameters.WorkArea.Width-10);
        W.Height=Math.Min(W.Height,SystemParameters.WorkArea.Height-10);
        categories=Find<ListBox>("Categories");rows=Find<StackPanel>("Rows");search=Find<TextBox>("Search");changed=Find<CheckBox>("Modified");
        Find<TextBlock>("Heading").Text=new[]{"Speed","Balanced","Detail","Clear","Native"}[Draft.Id]+"   /   Settings";
        foreach(string name in new[]{"Quick tuning","Display","Upscaling","World","Effects","Runtime","Game","Controller","Bindings","Experimental","Files & saves"})categories.Items.Add(name);
        categories.SelectionChanged+=delegate{if(!busy){busy=true;search.Text="";busy=false;Render();}};
        search.TextChanged+=delegate{if(!busy)Render();};
        changed.Click+=delegate{Render();};
        Find<Button>("Reset").Click+=delegate{Draft=defaults.Clone();Render();};
        Find<Button>("Save").Click+=delegate{
            try{
                if(Draft.V["frame_generator"]=="fsr"&&new[]{"3x","4x"}.Contains(Draft.V["frame_generation"]))throw new Exception("FSR supports 2x frame generation. Choose 2x or select a different generator.");
                if(Draft.V["mfg"]=="off"&&new[]{"default","dlss"}.Contains(Draft.V["frame_generator"])&&new[]{"3x","4x"}.Contains(Draft.V["frame_generation"]))throw new Exception("Choose Auto for the multi-frame extension or set frame generation to 2x.");
                if(Draft.V["int8"]!="off" && (Draft.V["mfg"]=="on"||new[]{"3x","4x"}.Contains(Draft.V["frame_generation"])))throw new Exception("Use a single experimental DLSS extension at a time. Switch INT8 off or use native 2x.");
                if(Draft.V["native_mods"]=="on"&&source.V["native_mods"]!="on"&&MessageBox.Show(W,"Native plugins run code on your computer. Enable only if you trust the files in Coastline's mods folder.","Enable native plugins?",MessageBoxButton.YesNo,MessageBoxImage.Warning)!=MessageBoxResult.Yes)return;
                if(File.Exists(Setup.Keys))Draft.SyncFile(Setup.Keys,true);
                Draft.Save();W.DialogResult=true;
            }catch(Exception ex){MessageBox.Show(W,ex.Message,"Check settings");}
        };
        Find<Button>("Import").Click+=delegate{
            var pick=new OpenFileDialog{Filter="Coastline profile or settings|*.cfg;*.ini"};
            if(pick.ShowDialog(W)==true)try{
                if(new FileInfo(pick.FileName).Length>200000)throw new Exception("Configuration is too large.");
                Draft.Load(File.ReadAllLines(pick.FileName),false);Render();
            }catch(Exception ex){MessageBox.Show(W,ex.Message);}
        };
        Find<Button>("Export").Click+=delegate{
            var pick=new SaveFileDialog{Filter="Coastline profile|*.cfg",FileName="Coastline-"+new[]{"Speed","Balanced","Detail","Clear","Native"}[Draft.Id]+".cfg"};
            if(pick.ShowDialog(W)==true)try{Draft.Save(pick.FileName);}catch(Exception ex){MessageBox.Show(W,ex.Message);}
        };
        categories.SelectedIndex=0;
    }
    static bool Quick(string k){
        return "pipeline frame_generation frame_generator mfg upscaler upscaler_mode resolution texture_detail draw_scale crowd_density traffic_density frame_rate overlay".Split(' ').Contains(k);
    }
    static TextBlock Label(string text,int size,string color){
        return new TextBlock{Text=text,FontSize=size,Foreground=Color(color),TextWrapping=TextWrapping.Wrap};
    }
    void Info(string note){
        var t=Label(note,13,"#8BECD4");t.Margin=new Thickness(0,10,0,8);rows.Children.Add(t);
    }
    void ActionRow(string name,string path){
        var b=new Button{Content=name,HorizontalAlignment=HorizontalAlignment.Left,Margin=new Thickness(0,10,0,0)};
        b.Click+=delegate{try{Directory.CreateDirectory(path);Process.Start(new ProcessStartInfo("explorer.exe","\""+path+"\""){UseShellExecute=false});}catch(Exception ex){MessageBox.Show(W,ex.Message);}};
        rows.Children.Add(b);
        var t=Label(path,12,"#B0C0D0");t.Margin=new Thickness(0,4,0,4);rows.Children.Add(t);
    }
    internal void Render(){
        rows.Children.Clear();
        string cat=(string)categories.SelectedItem,q=search.Text.Trim().ToLowerInvariant();
        Find<TextBlock>("Hint").Visibility=q.Length==0?Visibility.Visible:Visibility.Hidden;
        if(q.Length==0&&cat=="Files & saves"){
            Find<TextBlock>("Count").Text="Only Coastline data is managed here";
            Info("Coastline has its own saves. The five latest automatic save backups stay here.");
            ActionRow("Open saves",Path.Combine(Setup.Data,"saves"));
            ActionRow("Backups",Setup.Saved);ActionRow("Keyboard and profiles",Setup.Root);
            ActionRow("Logs and comparisons",Path.Combine(Setup.Root,"logs"));
            ActionRow("Shader cache",Path.Combine(Setup.Root,"cache"));
            ActionRow("Mods",Path.Combine(Setup.Root,"mods"));
            ActionRow("Installation",AppDomain.CurrentDomain.BaseDirectory);
            Find<ScrollViewer>("Scroll").ScrollToTop();return;
        }
        var all=Setup.Catalog.Where(s=> (q.Length==0?(cat=="Quick tuning"?Quick(s.Key):s.Group==cat):
            (s.Group+" "+s.Title+" "+s.Key+" "+s.Help).ToLowerInvariant().Contains(q))&&
            (changed.IsChecked!=true||Draft.V[s.Key]!=defaults.V[s.Key])).ToList();
        if(q.Length==0&&cat=="Quick tuning"){
            Info("3x and 4x DLSS in this preview use an optional third-party extension. Compare profiles using base FPS.");
            var order="pipeline frame_generation frame_generator mfg upscaler upscaler_mode resolution texture_detail draw_scale crowd_density traffic_density frame_rate overlay".Split(' ');
            all=all.OrderBy(s=>Array.IndexOf(order,s.Key)).ToList();
        }
        if(q.Length==0&&cat=="Experimental")Info("These fields are read by the runtime. Their visual effects and stability vary. Leave them at default unless testing.");
        if(q.Length==0&&cat=="Bindings")Info("Key names and controller mappings are shared across profiles. Use F10 in-game to change controls live.");
        Find<TextBlock>("Count").Text=all.Count+" shown   ·   "+Setup.Catalog.Count+" controls   ·   "+Setup.Catalog.Count(s=>Draft.V[s.Key]!=defaults.V[s.Key])+" changed from profile";
        if(all.Count==0)Info("No matching settings. Clear search or turn off Changed only.");
        foreach(var s in all)Row(s);
        Find<ScrollViewer>("Scroll").ScrollToTop();
    }
    void Row(Setting s){
        var g=new Grid{Margin=new Thickness(0,11,0,11)};
        g.ColumnDefinitions.Add(new ColumnDefinition());
        g.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(194)});
        var detail=new StackPanel{Margin=new Thickness(0,0,16,0),VerticalAlignment=VerticalAlignment.Center};
        var title=Label(s.Title,14,Draft.V[s.Key]==defaults.V[s.Key]?"#E7F0FC":"#72EAD1");
        title.FontWeight=FontWeights.SemiBold;title.ToolTip=s.Key+"   /   "+s.Timing;
        detail.Children.Add(title);
        string help=s.Help;
        if(s.Key=="neural_rendering")help="Experimental neural rendering requires a compatible runtime. Availability is checked by the renderer.";
        if(s.Key=="frame_generation")help="Interpolated display frames. Available multipliers depend on the GPU and installed components.";
        if(s.Key=="pipeline")help="Scene first loads active draws immediately and prepares the rest in the background. Full library can take hours.";
        if(s.Group=="Experimental")help="Experimental  ·  "+help;
        var info=Label(help,12,"#A6B8CA");info.Margin=new Thickness(0,3,0,0); detail.Children.Add(info);g.Children.Add(detail);
        FrameworkElement control;
        if(s.Options!=null){
            var box=new ComboBox{ItemsSource=s.Options,SelectedItem=Draft.V[s.Key],IsTextSearchEnabled=true,Height=34};
            box.SelectionChanged+=delegate{if(box.SelectedItem==null)return;Draft.V[s.Key]=(string)box.SelectedItem;title.Foreground=Color(Draft.V[s.Key]==defaults.V[s.Key]?"#E7F0FC":"#72EAD1");CountChanged();};
            control=box;
        }else{
            var box=new TextBox{Text=Draft.V[s.Key],MaxLength=100,Height=34};
            box.TextChanged+=delegate{var text=box.Text.Trim();if(text.Length>0&&text.IndexOfAny(new[]{'=','\r','\n',';','#'})<0)Draft.V[s.Key]=text;CountChanged();};
            control=box;
        }
        Grid.SetColumn(control,1);control.VerticalAlignment=VerticalAlignment.Center;control.ToolTip=s.Key+"   ·   Profile default   "+defaults.V[s.Key];
        System.Windows.Automation.AutomationProperties.SetName(control,s.Title);
        g.Children.Add(control);rows.Children.Add(new Border{BorderBrush=Color("#283544"),BorderThickness=new Thickness(0,0,0,1),Child=g});
    }
    void CountChanged(){
        Find<TextBlock>("Count").Text=Setup.Catalog.Count+" controls   ·   "+Setup.Catalog.Count(s=>Draft.V[s.Key]!=defaults.V[s.Key])+" changed from profile";
    }
    internal void Check(){
        for(int i=0;i<categories.Items.Count;i++){categories.SelectedIndex=i;Render();if(rows.Children.Count==0)throw new Exception("Missing settings panel");}
        categories.SelectedIndex=0;
        var list=rows.Children.OfType<Border>().Select(r=>(Grid)r.Child).SelectMany(g=>g.Children.OfType<ComboBox>()).ToList();
        list[1].SelectedItem="4x";
        if(Draft.V["frame_generation"]!="4x")throw new Exception("Frame multiplier binding");
        search.Text="texture";if(rows.Children.Count<5)throw new Exception("Search");search.Text="";
    }
}

// Warm a bounded set of recently produced, per-pipeline cache entries.
// Cache files stay under our own LocalAppData. All D3D12 validation stays on.
internal static class Warm {
    static readonly string Cache=Path.Combine(Setup.Root,@"cache\pipelines\blobs");
    static readonly string ListFile=Path.Combine(Setup.Root,"recent-pipelines.txt");
    internal static void Learn(DateTime began){
        try{
            if(!Directory.Exists(Cache))return;
            var found=Directory.EnumerateFiles(Cache,"*",SearchOption.AllDirectories).Select(x=>new FileInfo(x))
                .Where(f=>f.LastWriteTimeUtc>=began&&f.Length>0&&f.Length<=4194304).OrderBy(f=>f.LastWriteTimeUtc)
                .Select(f=>f.Directory.Name+f.Name).Where(IsHash).Take(640).ToArray();
            if(found.Length>0)Setup.Write(ListFile,found.Concat(File.Exists(ListFile)?File.ReadAllLines(ListFile):new string[0]).Distinct().Take(640));
        }catch(IOException){}catch(UnauthorizedAccessException){}
    }
    static bool IsHash(string s){return s.Length==64&&s.All(Uri.IsHexDigit);}
    internal static void Prime(){
        if(!File.Exists(ListFile))return;
        System.Threading.ThreadPool.QueueUserWorkItem(delegate{
            try{
                long bytes=0;
                var clock=Stopwatch.StartNew();
                byte[] b=new byte[65536];
                foreach(var name in File.ReadLines(ListFile).Where(IsHash).Take(640)){
                    if(clock.ElapsedMilliseconds>1400||bytes>=32*1024*1024)break;
                    string file=Path.Combine(Cache,name.Substring(0,2),name.Substring(2));
                    if(!File.Exists(file))continue;
                    using(var f=File.Open(file,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete)){
                        int n;while(bytes<32*1024*1024 && (n=f.Read(b,0,b.Length))>0)bytes+=n;
                    }
                }
            }catch(IOException){}catch(UnauthorizedAccessException){}
        });
    }
}
