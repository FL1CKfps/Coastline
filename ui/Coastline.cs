// Coastline 1.2. GPL-3.0-or-later. Launcher, local metrics and play profiles.
using System;
using System.Diagnostics;
using System.Linq;
using System.Collections.Generic;
using System.Threading;
using System.Globalization;
using System.Reflection;
using System.IO;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Interop;
using System.Windows.Threading;
using Microsoft.Win32;

[assembly: AssemblyTitle("Coastline")]
[assembly: AssemblyDescription("Coastline for Windows x64")]
[assembly: AssemblyProduct("Coastline")]
[assembly: AssemblyCompany("Coastline contributors")]
[assembly: AssemblyVersion("1.2.0.0")]
[assembly: AssemblyFileVersion("1.2.0.0")]

internal sealed class RunStats {
    internal readonly List<double> Samples=new List<double>();
    static readonly Regex Frames=new Regex(@"larp_gpu::host:\s*(\d+(?:\.\d+)?) fps, [\d.]+ ms/frame .*?, (\d+) draws/frame",RegexOptions.CultureInvariant);
    static readonly Regex Card=new Regex(@"card_mb=(\d+)\s+budget_mb=(\d+)");
    internal int Mem, Budget, Warm, Windows;
    internal bool Warning, Policy;
    internal string Resolution="";
    internal double PeakMs,PendingMs;
    readonly Queue<double> slowest=new Queue<double>();
    static readonly Regex Interval=new Regex(@"times between presents over \d+ frames:.*? longest ([\d.]+)");
    static readonly Regex Scale=new Regex(@"DLSS: feature made render=(\d+x\d+) output=(\d+x\d+)");
    internal string FrameInfo(){
        if(Samples.Count==0)return "Waiting for a rendered scene…";
        return "Low report  "+Samples.Min().ToString("0.0",CultureInfo.InvariantCulture)+" FPS   ·   "+
            (PeakMs>0?"Slowest frame  "+Math.Ceiling(PeakMs).ToString("0")+" ms":Samples.Count+" reports");
    }
    internal void Read(string line) {
        if(line.Contains("coastline memory")) Policy=true;
        if(line.Contains("is not a value this option takes") || line.Contains("DLSS not there")) Warning=true;
        if(line.Contains("card_mb=")){
            Match m=Card.Match(line);
            if(m.Success){int.TryParse(m.Groups[1].Value,out Mem);int.TryParse(m.Groups[2].Value,out Budget);}
        }
        if(line.Contains("DLSS: feature made")){
            Match size=Scale.Match(line);
            if(size.Success)Resolution=size.Groups[1].Value+" → "+size.Groups[2].Value;
        }
        if(line.Contains("times between presents over")){
            var span=Interval.Match(line);
            if(span.Success)double.TryParse(span.Groups[1].Value,NumberStyles.Float,CultureInfo.InvariantCulture,out PendingMs);
        }
        if(!line.Contains("draws/frame"))return;
        var peak=PendingMs;PendingMs=0;
        Match f=Frames.Match(line);
        double rate; int draws;
        if(!f.Success || !double.TryParse(f.Groups[1].Value,NumberStyles.Float,CultureInfo.InvariantCulture,out rate)
           || !int.TryParse(f.Groups[2].Value,out draws) || rate<=0 || draws<2500)return;
        if(Warm<2){Warm++;return;}
        Windows++;
        slowest.Enqueue(peak);if(slowest.Count>12)slowest.Dequeue();PeakMs=slowest.Max();
        Samples.Add(rate);
        if(Samples.Count>12)Samples.RemoveAt(0);
    }
    internal double Median {
        get {var a=Samples.OrderBy(x=>x).ToArray();return a.Length==0?0:(a[a.Length/2]+a[(a.Length-1)/2])/2;}
    }
    internal string Usage {get{return Budget==0?"—":String.Format("{0:0.00} / {1:0.00} GiB",Mem/1024.0,Budget/1024.0);}}
}
internal sealed class Coastline {
    static readonly string Home=AppDomain.CurrentDomain.BaseDirectory;
    static readonly string Engine=Path.Combine(Home,"Engine");
    static readonly string Core=Path.Combine(Engine,"CoastlineCore.exe");
    static readonly string Store=Setup.Root;
    static readonly string Logs=Path.Combine(Store,"logs");
    static string Game=Path.Combine(Home,"game","game_scarlett_master.exe");
    static bool ValidGame(string file){
        return File.Exists(file) && File.Exists(Path.Combine(Path.GetDirectoryName(file),"common.rpf"));
    }
    const string Guide="https://github.com/FL1CKfps/Coastline/blob/main/docs/setup.md";
    static readonly string Ini=Path.Combine(Store,"profile.txt");
    static readonly string PathFile=Path.Combine(Store,"game-path.txt");
    static readonly string[] Names={"Speed","Balanced","Detail","Clear","Native"};
    static readonly string[] Draw={"50%","70%","80%","50%","50%"},Density={"40%","50%","65%","40%","40%"};
    static readonly string[] Sizes={"1280x720","1280x720","1664x936","1920x1080","1280x720"};
    static readonly string[] Libraries={@"D3D12\D3D12Core.dll","SDL3.dll",@"dlss\nvngx_dlss.dll",@"streamline\sl.common.dll",@"streamline\sl.dlss_g.dll",@"streamline\sl.interposer.dll",@"streamline\sl.pcl.dll",@"streamline\sl.reflex.dll",@"streamline\nvngx_dlssg.dll"};
    Window window;
    RunStats stats;
    Setup current;
    string runKey;
    DateTime started;
    string lastMultiplier="2x";
    bool running;
    DispatcherTimer timer;
    readonly object sync=new object();
    StreamWriter output;
    T Get<T>(string name) where T:class {return (T)window.FindName(name);}
    TextBlock Text(string name) {return Get<TextBlock>(name);}
    bool On(string name){return Get<System.Windows.Controls.Primitives.ToggleButton>(name).IsChecked==true;}
    int Choice {get{return On("Native")?4:On("Clear")?3:On("Speed")?0:On("Detail")?2:1;}}
    string Key(bool guard) {return Names[Choice]+"-"+current.V["frame_generation"]+"-"+current.Fingerprint()+(guard?"-adaptive":"-control");}
    string ResultFile(bool guard){return Path.Combine(Logs,Key(guard)+".txt");}
    static ProcessStartInfo Prepare(Setup profile,bool adaptive) {
        string root=Path.GetDirectoryName(Game);
        var p=new ProcessStartInfo(Core,"run \""+Game+"\" --execute"){
            WorkingDirectory=Engine, UseShellExecute=false, CreateNoWindow=true,
            RedirectStandardError=true,RedirectStandardOutput=true
        };
        var env=p.EnvironmentVariables;
        foreach(string key in env.Keys.Cast<string>().Where(k=>k.StartsWith("LARP_",StringComparison.OrdinalIgnoreCase)).ToList())env.Remove(key);
        env["COASTLINE_CONTROL"]=adaptive?"0":"1";
        env["NO_COLOR"]="1";env["LARP_LOG"]="info";
        env["LARP_GAME_DIR"]=root;env["LARP_CACHE_DIR"]=Path.Combine(Store,"cache");env["LARP_DATA_DIR"]=Path.Combine(Store,"data");
        env["LARP_MNK_BINDINGS"]=Path.Combine(Store,"bindings.ini");
        env["LARP_SHADER_REPLACE"]=Path.Combine(Engine,"shader-replace");env["LARP_DLSS_PATH"]=Path.Combine(Engine,"dlss");
        env["LARP_STREAMLINE_DIR"]=Path.Combine(Engine,"streamline");
        profile.Apply(p,Engine);
        return p;
    }
    static void CheckFiles(){
        foreach(string file in Libraries.Concat(new[]{"CoastlineCore.exe"}))if(!File.Exists(Path.Combine(Engine,file)))throw new FileNotFoundException("Missing Engine file  "+file);
        var folder=Path.Combine(Engine,"shader-replace");
        if(!Directory.Exists(folder)||!Directory.EnumerateFiles(folder,"*.dxil").Any())throw new FileNotFoundException("Missing compiled shaders");
        if(!ValidGame(Game))throw new FileNotFoundException("Game folder unavailable");
    }
    static void LoadPath(){
        if(File.Exists(PathFile)){
            string candidate=File.ReadAllText(PathFile).Trim();
            if(Path.IsPathRooted(candidate)&&String.Equals(Path.GetFileName(candidate),"game_scarlett_master.exe",StringComparison.OrdinalIgnoreCase)&&File.Exists(candidate))Game=candidate;
        }
    }
    static void Verify(){
        if(!Setup.Offline)CheckFiles();
        foreach(int i in new[]{0,1,2,3,4})foreach(bool a in new[]{true,false})foreach(string g in new[]{"off","2x","3x","4x"})
        foreach(string startup in new[]{"Scene first","Lazy","Wait for history","Full library"}){
            var settings=new Setup(i,false);settings.V["frame_generation"]=g;settings.V["pipeline"]=startup;
            if(i>=3 && (settings.V["upscaler_sharpening"]!="off" || settings.V["motion_blur"]!="off" || settings.V["draw_scale"]!="50%"))throw new Exception("Clarity defaults");
            var p=Prepare(settings,a);var env=p.EnvironmentVariables;
            if(p.FileName!=Core||p.WorkingDirectory!=Engine||!p.Arguments.Contains("\""+Game+"\"")||
               env["LARP_FRAME_GENERATION"]!=null||env["COASTLINE_CONTROL"]!=(a?"0":"1")||
               env["COASTLINE_PIPELINES"]!=(startup=="Scene first"?"scene":"wait")||
               env["LARP_LAZY_PIPELINES"]!=(startup=="Full library"?"0":"1")||
               env["LARP_DATA_DIR"]!=Path.Combine(Store,"data")||env["LARP_RESOLUTION"]!=Sizes[i]||
               (env["LARP_MFG_UNLOCKER"]!=null)!=(g=="3x"||g=="4x"))throw new Exception("Invalid configuration");
        }
        if(Setup.Catalog.Count(k=>k.Kind=="ini")!=122 || Setup.Catalog.GroupBy(k=>k.Key).Any(g=>g.Count()!=1))throw new Exception("Missing or duplicate option");
        foreach(var def in Setup.Catalog)if(def.Options!=null&&!def.Options.Contains(def.Initial))throw new Exception("Invalid option "+def.Key);        var s=new RunStats();
        s.Read("INFO larp_gpu::host: 58.0 fps, 17.0 ms/frame (menu), 140 draws/frame");
        for(int i=1;i<=16;i++)s.Read("INFO larp_gpu::host: "+i+".0 fps, 71.9 ms/frame (test), 5791 draws/frame; dropped per frame: 0");
        s.Read("INFO larp_gpu::cardmem: coastline memory active=true card_mb=6364 budget_mb=5015");
        s.Read("INFO larp_gpu::dlss: DLSS: feature made render=960x544 output=1920x1080 perf_quality=0");
        if(s.Resolution!="960x544 → 1920x1080")throw new Exception("Resolution parser");
        if(!s.Policy||s.Mem!=6364||s.Budget!=5015||s.Median!=10.5||s.Windows!=14)throw new Exception("Counter self-test failed");
    }
    // Exercise every toggle and the bindings without ever starting a child process.
    static void VerifyFrameWindow(){
        var sample=new RunStats();
        for(int n=0;n<16;n++){
            sample.Read("INFO larp_gpu::host: times between presents over 148 frames: shortest 23.1 ms, median 34.5, 95th percentile 41.3, 99th 47.7, longest "+(n==2?"920.5":"42.8")+"; change");
            sample.Read("INFO larp_gpu::host: 30.8 fps, 31.7 ms/frame (test), 3666 draws/frame; dropped per frame: 0");
        }
        if(sample.PeakMs!=42.8 || sample.Samples.Count!=12)throw new Exception("Rolling frame pacing");
    }
    static void VerifyInterface() {
        var app=new Application();
        var c=new Coastline();
        var face=c.Get<Grid>("Face");
        foreach(int i in new[]{0,1,2,3,4})foreach(bool a in new[]{true,false})foreach(bool g in new[]{false,true}){
            c.Get<RadioButton>(new[]{"Speed","Balance","Detail","Clear","Native"}[i]).IsChecked=true;
            c.Get<CheckBox>("Guard").IsChecked=a;
            c.Get<CheckBox>("Gen").IsChecked=g;
            c.current=new Setup(i,false); c.current.V["frame_generation"]=g?"2x":"off";c.Refresh();
            face.Measure(new Size(856,642));face.Arrange(new Rect(0,0,856,642));face.UpdateLayout();
            if(c.Choice!=i || c.On("Guard")!=a || c.On("Gen")!=g || !c.Text("Tuning").Text.Contains(Draw[i]) ||
               c.Text("State").Text!=(Setup.Offline?"Choose an installation to play":"Ready to play")) throw new Exception("Profile UI did not match command");
            c.stats=new RunStats{Mem=5160,Budget=5015,Policy=true,Warm=2,Windows=3};
            c.stats.Samples.AddRange(new[]{13.8,12.5,14.6});
            c.LockUI(true);c.Update();
            if(c.Text("Rate").Text!="13.8" || c.Get<Button>("Play").IsEnabled ||
               !c.Text("State").Text.Contains("VRAM above budget")) throw new Exception("Unexpected live dashboard");
            c.LockUI(false);
        }
        VerifyFrameWindow();
        var panel=new ConfigWindow(null,new Setup(1,false));panel.Check();app.Shutdown();
    }
    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr,ref int value,int size);
    Coastline() {
        using(var x=Assembly.GetExecutingAssembly().GetManifestResourceStream("Main.xaml"))window=(Window)XamlReader.Load(x);
        window.SourceInitialized+=delegate {int yes=1;DwmSetWindowAttribute(new WindowInteropHelper(window).Handle,20,ref yes,4);};
        window.Width=Math.Min(window.Width,SystemParameters.WorkArea.Width-6);
        window.Height=Math.Min(window.Height,SystemParameters.WorkArea.Height-6);
        Get<Image>("Horizon").Source=CoastArt.Paint(false);
        if(File.Exists(Ini)){
            var parts=File.ReadAllText(Ini).Trim().Split(',');
            if(parts.Length==3){
                Get<RadioButton>(parts[0]=="0"?"Speed":parts[0]=="2"?"Detail":parts[0]=="3"?"Clear":parts[0]=="4"?"Native":"Balance").IsChecked=true;
                Get<CheckBox>("Guard").IsChecked=parts[1]!="0"; Get<CheckBox>("Gen").IsChecked=parts[2]=="1";
            }
        }
        current=new Setup(Choice,true);
        foreach(string name in new[]{"Speed","Balance","Detail","Clear","Native"})Get<RadioButton>(name).Click+=delegate{
            current=new Setup(Choice,true);Refresh();
        };
        Get<CheckBox>("Guard").Click+=delegate{Refresh();};
        Get<CheckBox>("Gen").Click+=delegate{
            current.V["frame_generation"]=On("Gen")?lastMultiplier:"off";
            if(current.V["frame_generator"]=="fsr"||current.V["mfg"]=="off"||current.V["int8"]!="off")current.V["frame_generation"]=On("Gen")?"2x":"off";
            current.Save();Refresh();
        };
        Get<Button>("Settings").Click+=delegate{
            var dialog=new ConfigWindow(window,current);
            if(dialog.W.ShowDialog()==true){current=dialog.Draft;Refresh();}
        };        Get<Button>("Play").Click+=delegate{Play();};
        Get<Button>("Logs").Click+=delegate{Directory.CreateDirectory(Logs);Process.Start(new ProcessStartInfo("explorer.exe","\""+Logs+"\""){UseShellExecute=false});};
        window.Closing+=delegate(object sender,System.ComponentModel.CancelEventArgs e){
            if(running){e.Cancel=true;window.WindowState=WindowState.Minimized;}
        };
        timer=new DispatcherTimer{Interval=TimeSpan.FromSeconds(1)};
        timer.Tick+=delegate{Update();}; Refresh();
    }
    void Status(string line,bool warn) {
        Text("State").Text=line; Text("State").ToolTip=line+"   ·   "+Game;
        Text("State").Foreground=(SolidColorBrush)new BrushConverter().ConvertFromString(warn?"#FFAB8C":"#7FE7CD");
    }
    void Refresh() {
        int i=Choice;
        var v=current.V;
        var mult=v["frame_generation"];bool enabled=mult=="2x"||mult=="3x"||mult=="4x";
        if(enabled)lastMultiplier=mult;
        Get<CheckBox>("Gen").IsChecked=enabled;
        Text("Tuning").Text="Draw distance  "+v["draw_scale"]+"     ·     Crowds  "+v["crowd_density"]+"     ·     Traffic  "+v["traffic_density"]+"     ·     Textures  "+v["texture_detail"]+"     ·     "+v["pipeline"];
        Text("Device").Text=(v["console"]=="series-s"?"Series S":"Series X")+"   /   DirectX 12   /   "+v["upscaler"].ToUpperInvariant();
        Text("GuardText").Text=On("Guard")?"Prioritize active buffers and close textures":"Control run with original memory policy";
        Text("GenTitle").Text=enabled?mult+" frame generation":"Frame generation";
        Text("GenText").Text=enabled?v["frame_generator"].ToUpperInvariant()+"   ·   Change multiplier in Settings":"Off   ·   Settings offers 2x, 3x and 4x";
        for(int n=0;n<Names.Length;n++){
            var pr=n==i?current:new Setup(n,true);
            string id=new[]{"Speed","Balance","Detail","Clear","Native"}[n];
            string res=pr.V["resolution"];
            Text(id+"Sub").Text=pr.Changed?(res+"  "+pr.V["upscaler"].ToUpperInvariant()):new[]{"720p   ·   DLSS","720p   ·   DLSS","936p   ·   DLSS","1080p   ·   DLSS","720p   ·   DLAA"}[n];
            Text(id+"Hint").Text=pr.Changed?"Custom profile":new[]{"Performance","Quality","Full textures","No sharpening","1:1 rendering"}[n];
        }
        Text("Rate").Text=Text("Vram").Text="—";
        Text("Mode").Text="SESSION";Text("Session").Text="No recorded run for this combination";
        try {
            string path=ResultFile(On("Guard"));
            if(File.Exists(path)){
                var r=File.ReadAllLines(path);
                if(r.Length>=4){Text("Rate").Text=r[0];Text("Vram").Text=r[1];Text("Mode").Text="LAST RUN   /   "+r[2];Text("Session").Text=r[3];}
            }
            string other=ResultFile(!On("Guard"));
            if(File.Exists(other)){
                var o=File.ReadAllLines(other);
                if(o.Length>=4)Text("Session").Text=(On("Guard")?"Control":"Adaptive")+" run   "+o[0]+" base FPS   ·   "+o[2];
            }
            if(!Setup.Offline && File.Exists(Core) && Components.Missing(Engine,current).Length>0){
                Get<Button>("Play").Content="Set up files";
                Status("Download missing runtime components",false);
                return;
            }
            if(Setup.Offline || (!ValidGame(Game)&&File.Exists(Core))){
                Get<Button>("Play").Content="Locate game";
                Status("Choose an installation to play",false);
                return;
            }
            if(!File.Exists(Core)){
                Get<Button>("Play").Content="Build guide ↗";
                Status("Build the runtime to start playing",false);
                return;
            }
            Get<Button>("Play").Content="▶    Launch game";
            CheckFiles(); Status("Ready to play",false);
        } catch(Exception ex){Status(ex.Message,true);}
    }
    void LockUI(bool active){
        running=active;
        foreach(string g in new[]{"Profiles","Options"})Get<Grid>(g).IsEnabled=!active;
        Get<Button>("Settings").IsEnabled=!active;
        Get<Button>("Play").IsEnabled=!active; Get<Button>("Play").Content=active?"Running…":"▶    Launch game";
    }
    void Update(){
        lock(sync){
            if(stats==null)return;
            try{if(output!=null)output.Flush();}catch(IOException){stats.Warning=true;}
            Text("Vram").Text=stats.Usage;
            Text("Rate").Text=stats.Windows==0?"—":stats.Median.ToString("0.0",CultureInfo.InvariantCulture);
            Text("Mode").Text="CURRENT RUN   /   "+Names[Choice].ToUpperInvariant();
            Text("Session").Text=stats.FrameInfo();
            if(stats.Resolution.Length>0)Text("Mode").Text="RENDER   /   "+stats.Resolution;
            if(stats.Warning)Status("Runtime warning. Check the session log.",true);
            else if(stats.Budget>0&&stats.Mem>stats.Budget)Status("VRAM above budget. Try Speed if it persists.",true);
            else if(stats.Policy||stats.Warm>0)Status("Game running   ·   Closing here minimizes",false);
        }
    }
    void Capture(object sender,DataReceivedEventArgs e){
        if(e.Data==null)return;
        lock(sync){
            try{if(output!=null)output.WriteLine(e.Data);}catch(IOException){stats.Warning=true;}
            stats.Read(e.Data);
        }
    }
    void Install(string missing) {
        string message="Coastline will download the following components into its Engine folder.\n\n"+missing+
            "\n\nFiles come from the component publishers and the upstream project. They are checked against SHA-256 hashes before installation. No game files are downloaded.";
        if(missing.Contains("MFG")||missing.Contains("INT8"))
            message+="\n\nThis includes an experimental third-party extension. Cancel and turn it off in Settings if you prefer.";
        if(MessageBox.Show(window,message,"Download components?",MessageBoxButton.OKCancel,MessageBoxImage.Information)!=MessageBoxResult.OK)return;
        LockUI(true);
        Get<Button>("Play").Content="Setting up…";
        ThreadPool.QueueUserWorkItem(delegate{
            Action<string> progress=delegate(string note){window.Dispatcher.BeginInvoke(new Action(delegate{Status(note,false);}));};
            string error=null;
            try{Components.Install(Engine,current,progress);}
            catch(Exception ex){error=ex.Message;}
            window.Dispatcher.BeginInvoke(new Action(delegate{
                LockUI(false);Refresh();
                if(error!=null){
                    Status("Setup paused. Select Set up files to retry.",true);
                    MessageBox.Show(window,error,"Component setup",MessageBoxButton.OK,MessageBoxImage.Warning);
                }
            }));
        });
    }
    void Play(){
        if(running)return;
        try{
            if(!File.Exists(Core)){
                Process.Start(new ProcessStartInfo(Guide){UseShellExecute=true});
                return;
            }
            string missing=Components.Missing(Engine,current);
            if(missing.Length>0){Install(missing);return;}
            Directory.CreateDirectory(Logs);
            if(!ValidGame(Game)){
                var pick=new OpenFileDialog{Title="Locate the installed game",Filter="Game executable|game_scarlett_master.exe"};
                if(pick.ShowDialog(window)!=true)return;
                if(!String.Equals(Path.GetFileName(pick.FileName),"game_scarlett_master.exe",StringComparison.OrdinalIgnoreCase))throw new Exception("Please select game_scarlett_master.exe");
                if(!ValidGame(pick.FileName))throw new Exception("Choose the folder that also contains common.rpf.");
                Game=pick.FileName;Setup.Write(PathFile,new[]{Game});Refresh();
                return;
            }
            CheckFiles();
            if(Process.GetProcessesByName("CoastlineCore").Length>0 || Process.GetProcessesByName("vodka").Length>0)throw new Exception("Close your current game session first.");
            var originalKeys=Path.Combine(Path.GetDirectoryName(Game),"bindings.ini");
            if(File.Exists(originalKeys)&&!File.Exists(Path.Combine(Store,"bindings.ini")))File.Copy(originalKeys,Path.Combine(Store,"bindings.ini"));
            Directory.CreateDirectory(Path.Combine(Store,"data"));Directory.CreateDirectory(Path.Combine(Store,"cache"));
            File.WriteAllText(Ini,Choice+","+(On("Guard")?"1":"0")+","+(On("Gen")?"1":"0"));
            var p=new Process{StartInfo=Prepare(current,On("Guard"))};
            current.BeforePlay();runKey=Key(On("Guard"));started=DateTime.UtcNow;if(current.V["prediction"]=="on")Warm.Prime();
            stats=new RunStats();
            string log=Path.Combine(Logs,DateTime.Now.ToString("yyyyMMdd-HHmmss")+"-"+Key(On("Guard"))+".log");
            output=new StreamWriter(log,false,System.Text.Encoding.UTF8,16384);
            output.WriteLine("Coastline 1.2   "+Key(On("Guard"))+"   "+Text("Tuning").Text);
            p.OutputDataReceived+=Capture;p.ErrorDataReceived+=Capture;
            LockUI(true);Status("Starting the runtime…",false);
            if(!p.Start())throw new Exception("Could not start CoastlineCore");
            p.BeginOutputReadLine();p.BeginErrorReadLine();timer.Start(); Update();
            if(current.V["minimize"]=="on")window.WindowState=WindowState.Minimized;
            ThreadPool.QueueUserWorkItem(delegate {
                p.WaitForExit();int exit=p.ExitCode;p.Dispose();
                window.Dispatcher.BeginInvoke(new Action(delegate{Finish(exit);}));
            });
        }catch(Exception ex){LockUI(false);if(output!=null){output.Dispose();output=null;}Status(ex.Message,true);}
    }
    void Finish(int exit){
        timer.Stop();LockUI(false);Update();
        try{
            if(output!=null){output.WriteLine("Exit "+exit);output.Dispose();output=null;}
            if(current.V["prediction"]=="on")Warm.Learn(started);
            current.AfterPlay();
            if(stats.Samples.Count>=3){
                string stamp=DateTime.Now.ToString("dd MMM  HH:mm",CultureInfo.InvariantCulture);
                string note=stats.FrameInfo();
                File.WriteAllLines(Path.Combine(Logs,runKey+".txt"),new[]{Text("Rate").Text,stats.Usage,stamp,note});
                File.AppendAllText(Path.Combine(Logs,"history.tsv"),DateTime.Now.ToString("s")+"\t"+runKey+"\t"+Text("Rate").Text+"\t"+stats.Samples.Count+"\t"+stats.Usage+Environment.NewLine);
                Refresh();
            } else Text("Session").Text="Run too short for a saved comparison";
            Status(exit==0?"Session finished":"Session ended ("+exit+"). See Logs for details.",exit!=0);
        }catch(Exception ex){Status(ex.Message,true);}
    }
    [STAThread] public static int Main(string[] args){
        try{
            if(args.Length==2&&args[0]=="--icon"){CoastArt.Save(CoastArt.Paint(true),args[1],true);return 0;}
#if TEST_BUILD
            if(args.Length==2&&args[0]=="--test-install"){
                var profile=new Setup(3,false);
                Components.Install(args[1],profile,Console.WriteLine);return 0;
            }
#endif
            LoadPath();
            if(args.Length==1&&(args[0]=="--check"||args[0]=="--check-ui")){Verify(); VerifyInterface();return 0;}
            if(args.Length==2&&args[0]=="--replay"){
                var r=new RunStats();foreach(string line in File.ReadLines(args[1]))r.Read(line);
                Console.WriteLine("Windows {0}, median {1}, VRAM {2}",r.Windows,r.Median,r.Usage);return r.Windows>0?0:3;
            }
            var app=new Application();
            var c=new Coastline();
            if(args.Length==2&&args[0]=="--settings-preview"){
                var panel=new ConfigWindow(null,c.current);var page=(Grid)panel.W.Content;page.Margin=new Thickness(0);page.Background=panel.W.Background;
                page.Measure(new Size(956,680));page.Arrange(new Rect(0,0,956,680));page.UpdateLayout();
                var image=new RenderTargetBitmap(956,680,96,96,PixelFormats.Pbgra32);image.Render(page);
                CoastArt.Save(image,args[1],false);return 0;
            }
            if(args.Length==2&&args[0]=="--preview"){
                var face=c.Get<Grid>("Face");
                face.Measure(new Size(856,642));face.Arrange(new Rect(0,0,856,642));face.UpdateLayout();
                var bmp=new RenderTargetBitmap(856,642,96,96,PixelFormats.Pbgra32);
                bmp.Render(face);CoastArt.Save(bmp,args[1],false);return 0;
            }
            if(args.Length!=0)return 2;
            using(var mutex=new Mutex(false,@"Local\CoastlineDesktop_v1")){
                bool acquired;
                try{acquired=mutex.WaitOne(0);}catch(AbandonedMutexException){acquired=true;}
                if(!acquired){MessageBox.Show("Coastline is already open.","Coastline");return 0;}
                try{return app.Run(c.window);}finally{mutex.ReleaseMutex();}
            }
        }catch(Exception ex){
            if(args.Length==0)MessageBox.Show(ex.Message,"Coastline");
            else Console.Error.WriteLine(ex.ToString());
            return 1;
        }
    }
}
