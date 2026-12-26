using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;

static class Native {
    public const int GWL_STYLE=-16, WS_CAPTION=0xC00000, WS_THICKFRAME=0x40000, WS_MAXIMIZE=0x1000000;
    public const uint SWP_NOZORDER=4, SWP_NOACTIVATE=16, SWP_FRAMECHANGED=32, SWP_SHOWWINDOW=64;
    [StructLayout(LayoutKind.Sequential)] public struct POINT {public int X,Y;}
    [StructLayout(LayoutKind.Sequential)] public struct RECT {public int L,T,R,B;}
    [StructLayout(LayoutKind.Sequential)] public struct PLACEMENT {public int length,flags,showCmd; public POINT min,max; public RECT normal;}
    [StructLayout(LayoutKind.Sequential)] public struct CURSOR {public int size,flags; public IntPtr h;public POINT pt;}
    [DllImport("user32.dll")] public static extern bool SetProcessDpiAwarenessContext(IntPtr context);
    [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] public static extern IntPtr FindWindow(string cls,string title);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] public static extern IntPtr FindWindowEx(IntPtr parent,IntPtr after,string cls,string title);
    [DllImport("user32.dll")] public static extern bool IsWindow(IntPtr h);
    [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")] public static extern bool IsIconic(IntPtr h);
    [DllImport("user32.dll")] public static extern bool IsZoomed(IntPtr h);
    [DllImport("user32.dll")] public static extern int GetWindowLong(IntPtr h,int index);
    [DllImport("user32.dll")] public static extern int SetWindowLong(IntPtr h,int index,int value);
    [DllImport("user32.dll")] public static extern bool GetWindowPlacement(IntPtr h,ref PLACEMENT p);
    [DllImport("user32.dll")] public static extern bool SetWindowPlacement(IntPtr h,ref PLACEMENT p);
    [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h,out RECT r);
    [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr h,IntPtr after,int x,int y,int w,int height,uint flags);
    [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr h,int cmd);
    [DllImport("user32.dll")] public static extern bool PostMessage(IntPtr h,uint msg,IntPtr w,IntPtr l);
    [DllImport("user32.dll")] public static extern bool ReleaseCapture();
    [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
    [DllImport("user32.dll")] public static extern short GetAsyncKeyState(int key);
    [DllImport("user32.dll")] public static extern bool ShowWindowAsync(IntPtr h,int cmd);
    [DllImport("user32.dll")] public static extern int GetClassName(IntPtr h,StringBuilder name,int n);
    [DllImport("user32.dll")] public static extern int GetWindowText(IntPtr h,StringBuilder name,int n);
    [DllImport("user32.dll")] public static extern bool GetCursorInfo(ref CURSOR c);
    [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr h,out uint p);
    [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)] public struct PROCESSENTRY {
        public uint size,usage,pid; public IntPtr heap;public uint module,threads,parent;public int priority;public uint flags;
        [MarshalAs(UnmanagedType.ByValTStr,SizeConst=260)] public string exe;
    }
    [DllImport("kernel32.dll",SetLastError=true)] public static extern IntPtr CreateToolhelp32Snapshot(uint flags,uint pid);
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)] public static extern bool Process32FirstW(IntPtr snapshot,ref PROCESSENTRY entry);
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)] public static extern bool Process32NextW(IntPtr snapshot,ref PROCESSENTRY entry);
    [DllImport("kernel32.dll")] public static extern bool CloseHandle(IntPtr h);
    public static bool IsLauncherName(string name){
        switch((name??"").ToLowerInvariant()){
            case "prismlauncher.exe": case "minecraftlauncher.exe": case "minecraft.exe":
            case "modrinth app.exe": case "modrinth-app.exe": case "modrinthapp.exe":
            case "theseus_gui.exe": case "curseforge.exe": case "curseforge launcher.exe":
                return true;
            default:return false;
        }
    }
    public static bool LaunchedByKnownLauncher(uint pid){
        var h=CreateToolhelp32Snapshot(2,0);
        if(h==new IntPtr(-1))return false;
        try{
            var data=new System.Collections.Generic.Dictionary<uint,PROCESSENTRY>();
            var e=new PROCESSENTRY();e.size=(uint)Marshal.SizeOf(e);
            if(Process32FirstW(h,ref e)){do{data[e.pid]=e;}while(Process32NextW(h,ref e));}
            for(int n=0;n<6;n++){
                if(!data.TryGetValue(pid,out e)||e.parent==pid||e.parent==0)return false;
                pid=e.parent;
                if(data.TryGetValue(pid,out e)&&IsLauncherName(e.exe))return true;
            }
            return false;
        }finally{CloseHandle(h);}
    }
    public static bool FreeCursor() {
        var c=new CURSOR();c.size=Marshal.SizeOf(c);
        return GetCursorInfo(ref c)&&(c.flags&1)!=0&&(c.flags&2)==0;
    }
    public static string ClassName(IntPtr h){var s=new StringBuilder(128);GetClassName(h,s,s.Capacity);return s.ToString();}
    public static string Title(IntPtr h){var s=new StringBuilder(512);GetWindowText(h,s,s.Capacity);return s.ToString();}
}
sealed class Caption:Form {
    readonly Label title=new Label();
    readonly Button min=new Button(), restore=new Button(), close=new Button();
    public Action Minimize,Restore,CloseGame;
    public Action<Point,double> DragWindow;
    public bool DragArmed {get;private set;}
    Point press; double relative;
    public Caption(){
        FormBorderStyle=FormBorderStyle.None; ShowInTaskbar=false; TopMost=true;
        StartPosition=FormStartPosition.Manual; BackColor=Color.White; ForeColor=Color.FromArgb(25,25,25);
        title.AutoEllipsis=true;title.TextAlign=ContentAlignment.MiddleLeft;title.Padding=new Padding(12,0,0,0);title.Font=new Font("Segoe UI",10f);
        Setup(min,"\u2212","Minimize",false);Setup(restore,"\u2750","Restore window",false);Setup(close,"\u00D7","Close",true);
        min.Click+=(s,e)=>{if(Minimize!=null)Minimize();};restore.Click+=(s,e)=>{if(Restore!=null)Restore();};close.Click+=(s,e)=>{if(CloseGame!=null)CloseGame();};
        Controls.AddRange(new Control[]{title,min,restore,close});
        title.MouseDown+=(s,e)=>{
            if(e.Button!=MouseButtons.Left)return;
            DragArmed=true;press=Cursor.Position;
            relative=Math.Max(0.03,Math.Min(0.97,(double)(press.X-Left)/Math.Max(1,Width)));
            title.Capture=true;
        };
        title.MouseMove+=(s,e)=>{
            if(!DragArmed)return;
            var at=Cursor.Position;
            if(Math.Abs(at.X-press.X)<4&&Math.Abs(at.Y-press.Y)<4)return;
            DragArmed=false;title.Capture=false;Native.ReleaseCapture();
            if(DragWindow!=null)DragWindow(at,relative);
        };
        title.MouseUp+=(s,e)=>{DragArmed=false;title.Capture=false;};
        title.MouseCaptureChanged+=(s,e)=>{if(!title.Capture)DragArmed=false;};
    }
    void Setup(Button b,string text,string accessible,bool danger){
        b.Text=text;b.AccessibleName=accessible;b.FlatStyle=FlatStyle.Flat;b.FlatAppearance.BorderSize=0;
        b.FlatAppearance.MouseOverBackColor=danger?Color.FromArgb(232,17,35):Color.FromArgb(232,232,232);
        b.FlatAppearance.MouseDownBackColor=Color.FromArgb(205,205,205);b.BackColor=Color.White;b.Font=new Font("Segoe UI",13f);
        b.TabStop=false;b.UseVisualStyleBackColor=false;
    }
    protected override bool ShowWithoutActivation {get{return true;}}
    protected override CreateParams CreateParams {get{var p=base.CreateParams;p.ExStyle|=0x00000080|0x08000000;return p;}}
    protected override void WndProc(ref Message m){if(m.Msg==0x21){m.Result=new IntPtr(3);return;}base.WndProc(ref m);}
    public void ShowAt(Rectangle screen,string name){
        var h=32; var w=46; // physical pixels at current 100% DPI
        if(Bounds!=new Rectangle(screen.Left,screen.Top,screen.Width,h)) Bounds=new Rectangle(screen.Left,screen.Top,screen.Width,h);
        title.Text=name;title.SetBounds(0,0,Math.Max(1,screen.Width-3*w),h);
        min.SetBounds(screen.Width-3*w,0,w,h);restore.SetBounds(screen.Width-2*w,0,w,h);close.SetBounds(screen.Width-w,0,w,h);
        if(!Visible)Show();
    }
}
// Windows can lower its native taskbar when an application fills the monitor.
 // Raise only the existing taskbar, only for the current gesture. Never change its
 // registry, visibility, global auto-hide preference, or keyboard handling.
 sealed class NativeTray {
    IntPtr raised=IntPtr.Zero;
    bool originallyTopmost;
    DateTime nextCheck=DateTime.MinValue;
    bool smooth;
    const uint PositionOnly=0x4000|1|2|16|0x200;
    static IntPtr Topmost=new IntPtr(-1),NotTopmost=new IntPtr(-2);
    public bool SmoothRunning(){
        if(DateTime.UtcNow>=nextCheck){
            nextCheck=DateTime.UtcNow.AddSeconds(1);var list=Process.GetProcessesByName("smooth");
            smooth=list.Length>0;foreach(var p in list)p.Dispose();
        }
        return smooth;
    }
    static bool TrayOn(IntPtr h,Rectangle screen){
        if(h==IntPtr.Zero||!Native.IsWindowVisible(h))return false;
        return Screen.FromHandle(h).Bounds==screen;
    }
    static IntPtr FindTray(Rectangle screen){
        var main=Native.FindWindow("Shell_TrayWnd",null);
        if(TrayOn(main,screen))return main;
        var h=IntPtr.Zero;
        while((h=Native.FindWindowEx(IntPtr.Zero,h,"Shell_SecondaryTrayWnd",null))!=IntPtr.Zero)
            if(TrayOn(h,screen))return h;
        return IntPtr.Zero;
    }
    public static bool AtEdge(Rectangle screen,Point p){
        return p.X>=screen.Left&&p.X<screen.Right&&p.Y>=screen.Bottom-4&&p.Y<screen.Bottom;
    }
    public void Update(IntPtr game,bool active,bool free,Rectangle screen,Point pos){
        if(SmoothRunning()||!active||!free){Release(game,active);return;}
        if(raised!=IntPtr.Zero){
            Native.RECT r;
            bool near=Native.IsWindow(raised)&&Native.GetWindowRect(raised,out r)&&
                pos.X>=r.L&&pos.X<r.R&&pos.Y>=r.T-6&&pos.Y<r.B+4;
            if(near||AtEdge(screen,pos))return;
            Release(game,true);return;
        }
        if(!AtEdge(screen,pos))return;
        var tray=FindTray(screen);
        if(tray==IntPtr.Zero)return; // The replacement taskbar may have hidden it.
        originallyTopmost=(Native.GetWindowLong(tray,-20)&8)!=0;
        if(Native.SetWindowPos(tray,Topmost,0,0,0,0,PositionOnly))raised=tray;
    }
    public void Release(IntPtr game,bool gameActive){
        var tray=raised;raised=IntPtr.Zero;
        if(tray==IntPtr.Zero||!Native.IsWindow(tray))return;
        Native.SetWindowPos(tray,originallyTopmost?Topmost:NotTopmost,0,0,0,0,PositionOnly);
        // Keep the game unobstructed when the mouse leaves, but don't lower the
        // native shell while the user is in another app or using Start.
        if(gameActive&&!originallyTopmost&&Native.IsWindow(game))
            Native.SetWindowPos(tray,game,0,0,0,0,PositionOnly);
    }
}
sealed class Controller:ApplicationContext {
    readonly Caption caption=new Caption();
    readonly NativeTray stockTray=new NativeTray();
    readonly System.Windows.Forms.Timer timer=new System.Windows.Forms.Timer();
    readonly EventWaitHandle stop;
    IntPtr target=IntPtr.Zero; int originalStyle; Native.PLACEMENT original;
    bool borderless; Rectangle screen; IntPtr skipped=IntPtr.Zero; bool wasZoomed;
    IntPtr dragTarget=IntPtr.Zero; int dragOffsetX,dragOffsetY; Point dragLast;
    readonly string prismRoot=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),"PrismLauncher");
    readonly string log=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"window.log");
    DateTime nextScan=DateTime.MinValue;
    public Controller(EventWaitHandle signal){
        stop=signal;caption.Minimize=()=>{caption.Hide();if(target!=IntPtr.Zero)Native.ShowWindow(target,6);};
        caption.Restore=()=>{caption.Hide();RestoreWindow(true);};
        caption.CloseGame=()=>{caption.Hide();if(target!=IntPtr.Zero)Native.PostMessage(target,0x10,IntPtr.Zero,IntPtr.Zero);};
        caption.DragWindow=BeginDrag;
        timer.Interval=1200;timer.Tick+=(s,e)=>{try{Tick();}catch(Exception ex){Log("Error: "+ex.Message);RestoreWindow(false);nextScan=DateTime.UtcNow.AddSeconds(5);}};
        Log("Started; waiting for a supported Minecraft window.");
        timer.Start();
    }
    void Log(string s){try{File.AppendAllText(log,DateTime.Now.ToString("s")+" "+s+Environment.NewLine);}catch{}}
    bool IsMinecraft(IntPtr h){
        if(h==IntPtr.Zero||!Native.IsWindowVisible(h)||!RecognizedClass(Native.ClassName(h)))return false;
        uint id;Native.GetWindowThreadProcessId(h,out id);
        try{using(var p=Process.GetProcessById((int)id)){
            if(!string.Equals(p.ProcessName,"javaw",StringComparison.OrdinalIgnoreCase)&&!string.Equals(p.ProcessName,"java",StringComparison.OrdinalIgnoreCase))return false;
            var title=Native.Title(h);
            if(string.IsNullOrWhiteSpace(title))return false;
            if(RecognizedTitle(title)||CustomTitle(title))return true;
            if(Native.LaunchedByKnownLauncher(id))return true;
            var path=p.MainModule.FileName;
            return RecognizedPath(path,prismRoot);
        }}catch{return false;}
    }
    public static bool RecognizedClass(string cls){
        return string.Equals(cls,"GLFW30",StringComparison.OrdinalIgnoreCase) ||
            string.Equals(cls,"SDL_app",StringComparison.OrdinalIgnoreCase) ||
            cls.StartsWith("LWJGL",StringComparison.OrdinalIgnoreCase);
    }
    public static bool RecognizedTitle(string title){
        return title.IndexOf("Minecraft",StringComparison.OrdinalIgnoreCase)>=0 ||
            title.IndexOf("Monifactory",StringComparison.OrdinalIgnoreCase)>=0 ||
            title.IndexOf("Nomifactory",StringComparison.OrdinalIgnoreCase)>=0 ||
            title.StartsWith("Create: Astral",StringComparison.OrdinalIgnoreCase);
    }
    public static bool CustomTitleMatches(string title,string prefix){
        prefix=(prefix??"").Trim();
        return prefix.Length>=3&&!prefix.StartsWith("#")&&title.StartsWith(prefix,StringComparison.OrdinalIgnoreCase);
    }
    static bool CustomTitle(string title){
        var file=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"game-titles.txt");
        try{if(File.Exists(file))foreach(var line in File.ReadLines(file))if(CustomTitleMatches(title,line))return true;}catch{}
        return false;
    }
    public static bool RecognizedPath(string path,string root){
        return path.StartsWith(root+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase) ||
            path.IndexOf("\\PrismLauncher\\",StringComparison.OrdinalIgnoreCase)>=0 ||
            path.IndexOf("\\Prism Launcher\\",StringComparison.OrdinalIgnoreCase)>=0 ||
            path.IndexOf("\\.minecraft\\runtime\\",StringComparison.OrdinalIgnoreCase)>=0 ||
            path.IndexOf("\\Minecraft Launcher\\",StringComparison.OrdinalIgnoreCase)>=0 ||
            path.IndexOf("\\Microsoft.4297127D64EC6_8wekyb3d8bbwe\\LocalCache\\Local\\runtime\\",StringComparison.OrdinalIgnoreCase)>=0 ||
            path.IndexOf("\\com.modrinth.theseus\\",StringComparison.OrdinalIgnoreCase)>=0 ||
            path.IndexOf("\\ModrinthApp\\",StringComparison.OrdinalIgnoreCase)>=0 ||
            path.IndexOf("\\Modrinth App\\",StringComparison.OrdinalIgnoreCase)>=0 ||
            path.IndexOf("\\CurseForge\\Minecraft\\",StringComparison.OrdinalIgnoreCase)>=0;
    }
    IntPtr FindGame(){
        var front=Native.GetForegroundWindow();if(IsMinecraft(front))return front;
        foreach(var name in new[]{"javaw","java"}){
            foreach(var p in Process.GetProcessesByName(name)){using(p){try{var h=p.MainWindowHandle;if(IsMinecraft(h))return h;}catch{}}}
        }
        return IntPtr.Zero;
    }
    void Apply(IntPtr h){
        if(Native.IsIconic(h))return;
        int style=Native.GetWindowLong(h,Native.GWL_STYLE);
        // Respect genuine exclusive/fullscreen or already undecorated modes.
        if((style&Native.WS_CAPTION)==0)return;
        var placement=new Native.PLACEMENT();placement.length=Marshal.SizeOf(placement);
        if(!Native.GetWindowPlacement(h,ref placement))return;
        target=h;original=placement;originalStyle=style;screen=Screen.FromHandle(h).Bounds;
        if(Native.IsZoomed(h))Native.ShowWindow(h,9);
        int current=Native.GetWindowLong(h,Native.GWL_STYLE);
        Native.SetWindowLong(h,Native.GWL_STYLE,current&~(Native.WS_CAPTION|Native.WS_THICKFRAME|Native.WS_MAXIMIZE));
        bool ok=Native.SetWindowPos(h,IntPtr.Zero,screen.Left,screen.Top,screen.Width,screen.Height,Native.SWP_FRAMECHANGED|Native.SWP_NOZORDER|Native.SWP_NOACTIVATE|Native.SWP_SHOWWINDOW);
        borderless=true;
        timer.Interval=50;
        if(!ok){RestoreWindow(false);return;}
        Log("Borderless enabled: "+Native.Title(h)+" "+screen.ToString());
    }
    void RestoreWindow(bool user){
        stockTray.Release(target,false);
        caption.Hide();
        if(borderless&&Native.IsWindow(target)){
            Native.SetWindowLong(target,Native.GWL_STYLE,originalStyle&~Native.WS_MAXIMIZE);
            Native.SetWindowPos(target,IntPtr.Zero,0,0,0,0,Native.SWP_FRAMECHANGED|Native.SWP_NOZORDER|Native.SWP_NOACTIVATE|3);
            var p=original;
            if(user)p.showCmd=1;
            Native.SetWindowPlacement(target,ref p);
            Log("Window restored");
            if(user){skipped=target;wasZoomed=false;}
        }
        borderless=false;target=IntPtr.Zero;
        timer.Interval=1200;
    }
    void BeginDrag(Point at,double relative){
        var h=target;
        if(!borderless||!Native.IsWindow(h))return;
        var monitor=Screen.FromPoint(at).WorkingArea;
        // Restore the real Windows title bar and normal size before handing off native dragging.
        RestoreWindow(true);
        Native.RECT r;
        if(!Native.GetWindowRect(h,out r))return;
        int w=Math.Min(Math.Max(640,r.R-r.L),Math.Max(640,monitor.Width-80));
        int height=Math.Min(Math.Max(400,r.B-r.T),Math.Max(400,monitor.Height-80));
        int x=at.X-(int)(relative*w), y=at.Y-15;
        if(!Native.SetWindowPos(h,IntPtr.Zero,x,y,w,height,Native.SWP_FRAMECHANGED|Native.SWP_NOZORDER|Native.SWP_SHOWWINDOW))return;
        Native.SetForegroundWindow(h);
        Native.ReleaseCapture();
        // Continue tracking only this left-button gesture. Do not start a second native drag.
        dragTarget=h; dragOffsetX=at.X-x; dragOffsetY=at.Y-y;dragLast=at;
        timer.Interval=25;
        Log("Continuous title drag started");
    }
    void Tick(){
        if(stop.WaitOne(0)){RestoreWindow(false);timer.Stop();ExitThread();return;}
        if(dragTarget!=IntPtr.Zero){
            var h=dragTarget;var at=Cursor.Position;
            if(!Native.IsWindow(h)||(Native.GetAsyncKeyState(1)&0x8000)==0){
                dragTarget=IntPtr.Zero;timer.Interval=50;
                if(Native.IsWindow(h)){
                    var b=Screen.FromPoint(at).Bounds;
                    if(at.Y<=b.Top+4&&at.Y>=b.Top&&at.X>=b.Left&&at.X<b.Right)
                        Native.ShowWindowAsync(h,3);
                    Log("Continuous title drag ended at "+at);
                }
                nextScan=DateTime.UtcNow.AddMilliseconds(300);
                return;
            }
            if(at!=dragLast){
                Native.SetWindowPos(h,IntPtr.Zero,at.X-dragOffsetX,at.Y-dragOffsetY,0,0,
                    0x4000|Native.SWP_NOZORDER|Native.SWP_NOACTIVATE|1); // asynchronous move, no resize
                dragLast=at;
            }
            return;
        }
        if(target!=IntPtr.Zero && !Native.IsWindow(target)){stockTray.Release(target,false);caption.Hide();target=IntPtr.Zero;borderless=false;timer.Interval=1200;}
        if(target==IntPtr.Zero){
            if(DateTime.UtcNow<nextScan)return;
            nextScan=DateTime.UtcNow.AddMilliseconds(1200);
            var h=FindGame(); if(h==IntPtr.Zero)return;
            if(h==skipped){
                if(!Native.IsZoomed(h)){wasZoomed=false;return;}
                if(!wasZoomed){skipped=IntPtr.Zero;}else return;
            }
            Apply(h);return;
        }
        var front=Native.GetForegroundWindow();
        // Keep the caption away from gameplay and all other programs.
        bool active=front==target&&!Native.IsIconic(target);
        bool free=Native.FreeCursor();
        stockTray.Update(target,active,free,Screen.FromHandle(target).Bounds,Cursor.Position);
        if(!active||!free){if(caption.Visible&&!caption.DragArmed)caption.Hide();return;}
        var style=Native.GetWindowLong(target,Native.GWL_STYLE);
        if((style&Native.WS_CAPTION)!=0){stockTray.Release(target,false);caption.Hide();borderless=false;target=IntPtr.Zero;return;}
        Native.RECT r;
        if(!Native.GetWindowRect(target,out r)){caption.Hide();return;}
        var bounds=Screen.FromHandle(target).Bounds;
        // Don't draw a caption on an exclusive-fullscreen or resized window.
        if(Math.Abs(r.L-bounds.Left)>2||Math.Abs(r.T-bounds.Top)>2||Math.Abs(r.R-bounds.Right)>2||Math.Abs(r.B-bounds.Bottom)>2){caption.Hide();return;}
        var cursor=Cursor.Position;
        bool inX=cursor.X>=bounds.Left&&cursor.X<bounds.Right;
        bool hover=inX&&cursor.Y>=bounds.Top&&cursor.Y<bounds.Top+(caption.Visible?35:3);
        if(hover){caption.ShowAt(bounds,Native.Title(target));}
        else if(caption.Visible&&!caption.DragArmed)caption.Hide();
    }
    protected override void ExitThreadCore(){timer.Stop();RestoreWindow(false);caption.Dispose();base.ExitThreadCore();}
}
static class Program {
    [STAThread] static void Main(string[] args){
        if(args.Length>0&&args[0]=="--self-test"){
            if(!Native.IsLauncherName("MinecraftLauncher.exe") || !Native.IsLauncherName("modrinth-app.exe") ||
               !Native.IsLauncherName("CurseForge.exe") || !Native.IsLauncherName("PrismLauncher.exe") ||
               Native.IsLauncherName("OtherGame.exe") ||
               !Controller.CustomTitleMatches("Example Pack 1.0","Example Pack") ||
               Controller.CustomTitleMatches("Example Pack 1.0","# Example Pack") ||
               !Controller.RecognizedPath(@"D:\ModrinthApp\java\bin\javaw.exe",@"C:\Example\PrismLauncher") ||
               !Controller.RecognizedPath(@"D:\CurseForge\Minecraft\Install\runtime\bin\javaw.exe",@"C:\Example\PrismLauncher") ||
               !Controller.RecognizedPath(@"C:\Example\.minecraft\runtime\bin\javaw.exe",@"C:\Example\PrismLauncher") ||
               !NativeTray.AtEdge(new Rectangle(-1920,0,1920,1080),new Point(-1,1079)) ||
               NativeTray.AtEdge(new Rectangle(-1920,0,1920,1080),new Point(0,1079)) ||
               NativeTray.AtEdge(new Rectangle(0,0,2560,1440),new Point(1280,100)) ||
               !Controller.RecognizedClass("GLFW30") || !Controller.RecognizedClass("LWJGL") || !Controller.RecognizedClass("SDL_app") ||
               !Controller.RecognizedClass("LWJGL Display") || Controller.RecognizedClass("Notepad") ||
               !Controller.RecognizedTitle("Monifactory 0.16") ||
               !Controller.RecognizedTitle("Minecraft 1.20.1") ||
               !Controller.RecognizedTitle("Create: Astral") ||
               Controller.RecognizedTitle("Other Java window") ||
               !Controller.RecognizedPath(@"D:\Portable\PrismLauncher\java\bin\javaw.exe",@"C:\Example\PrismLauncher") ||
               Controller.RecognizedPath(@"D:\Other\javaw.exe",@"C:\Example\PrismLauncher"))
                Environment.ExitCode=1;
            return;
        }
        bool created;
        using(var mutex=new Mutex(true,@"Local\PrismMinecraftBorderless",out created)){
            if(args.Length>0&&args[0]=="--restore"){
                try{using(var signal=EventWaitHandle.OpenExisting(@"Local\PrismMinecraftBorderlessStop"))signal.Set();}catch{}
                return;
            }
            if(!created)return;
            using(var signal=new EventWaitHandle(false,EventResetMode.ManualReset,@"Local\PrismMinecraftBorderlessStop")){
                Native.SetProcessDpiAwarenessContext(new IntPtr(-4));
                Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new Controller(signal));
            }
        }
    }
}
