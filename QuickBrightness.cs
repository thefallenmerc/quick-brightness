using System;
using System.IO;
using System.Text;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Threading;
using Microsoft.Win32;

[assembly: System.Reflection.AssemblyVersion("1.0.1.0")]
[assembly: System.Reflection.AssemblyFileVersion("1.0.1.0")]
[assembly: System.Reflection.AssemblyProduct("Quick Brightness")]

partial class QuickBrightness : Form {
    const string Title = "Quick Brightness";
    [StructLayout(LayoutKind.Sequential, CharSet=CharSet.Unicode)]
    struct Physical {
        public IntPtr handle;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst=128)] public string name;
    }
    [StructLayout(LayoutKind.Sequential)] struct Rect { public int l,t,r,b; }
    [DllImport("user32")] static extern IntPtr MonitorFromPoint(Point point, uint flags);
    [DllImport("dxva2")] static extern bool GetNumberOfPhysicalMonitorsFromHMONITOR(IntPtr m,out uint n);
    [DllImport("dxva2")] static extern bool GetPhysicalMonitorsFromHMONITOR(IntPtr m,uint n,[Out] Physical[] list);
    [DllImport("dxva2")] static extern bool DestroyPhysicalMonitor(IntPtr h);
    [DllImport("dxva2")] static extern bool GetMonitorBrightness(IntPtr h,out uint min,out uint value,out uint max);
    [DllImport("dxva2")] static extern bool SetMonitorBrightness(IntPtr h,uint value);
    [DllImport("user32")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32")] static extern uint GetWindowThreadProcessId(IntPtr h,out int pid);
    [DllImport("user32",CharSet=CharSet.Unicode)] static extern int GetWindowText(IntPtr h,StringBuilder b,int length);
    [DllImport("user32")] static extern bool GetWindowRect(IntPtr h,out Rect r);
    [DllImport("user32")] static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32")] static extern bool SetProcessDpiAwarenessContext(IntPtr context);
    [DllImport("user32")] static extern uint GetDpiForWindow(IntPtr h);
    [DllImport("dwmapi")] static extern int DwmSetWindowAttribute(IntPtr hwnd,int attr,ref int value,int size);
    static string Link(Environment.SpecialFolder folder) {
        return Path.Combine(Environment.GetFolderPath(folder),Title+".lnk");
    }
    static void Shortcut(Environment.SpecialFolder folder) {
        WriteLink(Link(folder),folder==Environment.SpecialFolder.Startup);
    }
    static void WriteLink(string path,bool quiet){
        dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
        dynamic link=shell.CreateShortcut(path);
        link.TargetPath=Application.ExecutablePath;
        link.IconLocation=Application.ExecutablePath+",0";
        link.WorkingDirectory=Application.StartupPath;
        link.Arguments=quiet ? "--quiet" : "";
        link.Save();
    }
    [STAThread] static void Main(string[] args) {
        diagnostics=Array.IndexOf(args,"--layout-test")>=0;
        SetProcessDpiAwarenessContext(new IntPtr(-4));
        bool first;
        using(var signal=new EventWaitHandle(false,EventResetMode.AutoReset,"Local\\QuickBrightness.9CE41472",out first)) {
            if(!first){signal.Set();return;}
            Application.EnableVisualStyles();
            Shortcut(Environment.SpecialFolder.Programs);
            using(var form=new QuickBrightness(signal)){
                var windowHandle=form.Handle;
                if(args.Length==0 || diagnostics)form.OpenManual();
                Application.Run();
            }
        }
    }

    readonly System.Windows.Forms.Timer timer=new System.Windows.Forms.Timer();
    string startupPath=Link(Environment.SpecialFolder.Startup);
    bool settings,launchAtLogin,saveError;
    void Settings(bool open){
        bool resize=settings!=open && Visible;
        settings=open;saveError=false;
        launchAtLogin=File.Exists(startupPath);
        AccessibleRole=open?AccessibleRole.CheckButton:AccessibleRole.Slider;
        AccessibleName=open?"Start with Windows":"Monitor brightness";
        if(resize)Display(currentAnchor,false);
        Invalidate();
    }
    void ToggleStartup(){
        bool enable=!launchAtLogin;
        saveError=false;
        try{
            if(enable)WriteLink(startupPath,true);
            else File.Delete(startupPath);
        }catch(IOException){saveError=true;}
        catch(UnauthorizedAccessException){saveError=true;}
        catch(COMException){saveError=true;}
        catch(System.Security.SecurityException){saveError=true;}
        launchAtLogin=File.Exists(startupPath);
        saveError|=launchAtLogin!=enable;
        Invalidate();
    }
    internal static bool QuitHit(float x,float y){return x>=14 && x<=112 && y>=77 && y<108;}
    bool CardClick(Point point){
        if(Picker(point))return true;
        float y=point.Y/scale-Offset, right=(Width-point.X)/scale;
        if(!settings){
            if(y<34 && right<44){Settings(true);return true;}
            return false;
        }
        if(y<34){
            if(right<=76 || point.X<44*scale)Settings(false);
            else if(right<150){Settings(false);Read();}
        }else if(y<70 && right<=98)ToggleStartup();
        else if(QuitHit(point.X/scale,y))Application.ExitThread();
        return true;
    }
    static void Gear(Graphics g,Pen pen,float x,float y){
        PointF[] vertices=new PointF[32];
        for(int i=0;i<32;i++){
            double angle=(i+0.5)*Math.PI/16;
            float r=(i%4==0 || i%4==3)?8.4f:6.3f;
            vertices[i]=new PointF(x+r*(float)Math.Cos(angle),y+r*(float)Math.Sin(angle));
        }
        pen.LineJoin=LineJoin.Round;
        g.DrawPolygon(pen,vertices);g.DrawEllipse(pen,x-2.8f,y-2.8f,5.6f,5.6f);
    }
    IntPtr panel;
    bool manual,drag,busy,dark,hadFocus;
    int generation;
    bool measuring;
    DateTime measureAfter,showAfter;
    Rectangle measured;
    static bool diagnostics;
    static void TraceLayout(string message){
        if(!diagnostics)return;
        try{File.AppendAllText(Path.Combine(Application.StartupPath,"layout.log"),DateTime.Now.ToString("HH:mm:ss.fff")+" "+message+Environment.NewLine);}catch(IOException){}catch(UnauthorizedAccessException){}
    }
    int level=-1, pending=-1, revision;
    float scale;
    DateTime verifyAt;
    string status="Reading monitor...";
    MonitorChoice[] displays=new MonitorChoice[0];
    string preferred=MonitorChoice.Load(MonitorChoice.FileName);
    int selected,firstRow,rows,hover=-1;
    bool expanded,refreshAfter;
    Rectangle currentAnchor;
    int Header {get{return displays.Length>1?38:0;}}
    int Offset {get{return Header+(expanded?rows*32:0);}}
    void RefreshDisplays(){
        expanded=false;drag=false;hover=-1;
        displays=MonitorChoice.All();
        selected=MonitorChoice.Select(displays,preferred,Screen.FromRectangle(currentAnchor).DeviceName);
    }
    void Drop(bool open){
        expanded=open;hover=-1;
        firstRow=Math.Max(0,Math.Min(selected,displays.Length-rows));
        Display(currentAnchor,false);Invalidate();
    }
    void Choose(int index){
        if(index<0 || index>=displays.Length)return;
        selected=index;preferred=displays[index].Key;
        MonitorChoice.Save(MonitorChoice.FileName,preferred);
        Drop(false);Read();
    }
    int Row(Point p){
        int y=(int)(p.Y/scale)-Header;
        return expanded && y>=0 && y<32*rows ? firstRow+y/32 : -1;
    }
    bool Picker(Point pt){
        if(Header==0)return false;
        if(pt.Y<Header*scale){Drop(!expanded);return true;}
        if(!expanded)return false;
        int index=Row(pt);
        if(index>=0)Choose(index);else Drop(false);
        return true;
    }
    protected override bool ShowWithoutActivation {get{return !manual;}}
    protected override CreateParams CreateParams {
        get {var p=base.CreateParams;p.ExStyle|=0x80;if(!manual)p.ExStyle|=0x08000000;return p;}
    }
    protected override void WndProc(ref Message m) {
        if(!manual){
            // Bypass WinForms click-to-focus and mouse capture. Poll the
            // button only during a slider drag so the shell retains focus.
            if(m.Msg==0x21){m.Result=new IntPtr(3);return;}
            if(m.Msg==0x201 || m.Msg==0x203){
                var pt=PointToClient(Cursor.Position);
                if(CardClick(pt))return;
                if(pt.Y>=(Offset+34)*scale && level>=0){
                    drag=true;timer.Interval=16;Slide(pt.X);TraceLayout("drag started");
                }
                return;
            }
            if(m.Msg==0x202 || m.Msg==0x204 || m.Msg==0x205)return;
        }
        base.WndProc(ref m);
        if(m.Msg==0x7e && Visible)BeginInvoke((Action)delegate {if(Visible)Display(currentAnchor,true);});
    }
    QuickBrightness(EventWaitHandle signal) {
        Icon=System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        Text=Title; FormBorderStyle=FormBorderStyle.None; ShowInTaskbar=false;
        TopMost=true; DoubleBuffered=true; AutoScaleMode=AutoScaleMode.None;
        AccessibleName="Monitor brightness"; AccessibleRole=AccessibleRole.Slider;
        timer.Interval=150;
        timer.Tick+=delegate {if(signal.WaitOne(0)) OpenManual(); else Follow();};
        timer.Start();
    }
    protected override void OnFormClosed(FormClosedEventArgs e){base.OnFormClosed(e);Application.ExitThread();}
    protected override void Dispose(bool disposing){
        if(disposing){timer.Dispose();}
        base.Dispose(disposing);
    }

    void OpenManual(){
        Detach();manual=true;UpdateStyles();hadFocus=false;
        var area=Screen.PrimaryScreen.WorkingArea;
        Display(new Rectangle(area.Right-380,area.Bottom,368,0),true);
        Activate();
        if(diagnostics)verifyAt=DateTime.UtcNow.AddSeconds(13);
    }
    [DllImport("user32",CharSet=CharSet.Unicode)] static extern IntPtr FindWindow(string cls,string caption);
    [DllImport("dwmapi")] static extern int DwmGetWindowAttribute(IntPtr h,int attr,out int value,int length);
    [DllImport("user32")] static extern bool SetWindowPos(IntPtr h,IntPtr after,int x,int y,int width,int height,uint flags);
    static readonly string[] PanelTitles={"Control Center","Quick Settings","ControlCenter","QuickSettings","Action Center"};
    static bool OnDesktop(IntPtr h){
        int cloaked;
        return h!=IntPtr.Zero && IsWindowVisible(h) &&
            (DwmGetWindowAttribute(h,14,out cloaked,4)!=0 || cloaked==0);
    }
    static IntPtr FindPanel(IntPtr foreground){
        if(OnDesktop(foreground) && QuickPanel(foreground))return foreground;
        // Win + A can show a shell flyout without making it the foreground window.
        foreach(string caption in PanelTitles){
            IntPtr h=FindWindow(null,caption);
            if(h!=foreground && OnDesktop(h) && QuickPanel(h))return h;
        }
        return IntPtr.Zero;
    }
    static bool QuickPanel(IntPtr h) {
        if(h==IntPtr.Zero)return false;
        var b=new StringBuilder(128);GetWindowText(h,b,b.Capacity);
        string title=b.ToString().Replace(" ","").ToLowerInvariant();
        if(title!="controlcenter" && title!="quicksettings" && title!="actioncenter")return false;
        int pid;GetWindowThreadProcessId(h,out pid);
        try {
            using(var proc=Process.GetProcessById(pid)){
                string name=proc.ProcessName;
                if(name!="ShellHost" && name!="ShellExperienceHost" && name!="explorer" && name!="ControlCenter")return false;
            }
            return true;
        } catch(ArgumentException){return false;} catch(InvalidOperationException){return false;} catch(System.ComponentModel.Win32Exception){return false;}
    }
    void Detach(){
        if(panel!=IntPtr.Zero)TraceLayout("closed; dragging="+drag);
        panel=IntPtr.Zero;generation++;measured=Rectangle.Empty;
        if(!manual){drag=false;Hide();}
        timer.Interval=120;
    }
    void Measure(Rectangle work,Rectangle host){
        if(measuring || DateTime.UtcNow<measureAfter)return;
        measuring=true;
        var target=panel;int token=generation;float dpi=scale;
        ThreadPool.QueueUserWorkItem(delegate {
            Rectangle result=Rectangle.Empty;
            try{result=PanelLayout.Measure(target,work,dpi);}
            catch(Exception ex){TraceLayout(ex.GetType().Name);}
            try{BeginInvoke((Action)delegate {
                measuring=false;
                if(token!=generation || target!=panel || !OnDesktop(target))return;
                if(result.IsEmpty)result=measured.IsEmpty?PanelLayout.DefaultPanel(work,dpi):measured;
                if(result!=measured)TraceLayout("host "+host+" panel "+result+" dpi "+dpi);
                measured=result;
                measureAfter=DateTime.UtcNow.AddMilliseconds(Visible?950:260);
            });}catch(InvalidOperationException){}
        });
    }
    void Follow(){
        if(manual && drag)return;
        IntPtr h=GetForegroundWindow();
        if(panel!=IntPtr.Zero && !OnDesktop(panel))Detach();
        if(panel==IntPtr.Zero){
            IntPtr found=FindPanel(h);
            if(found!=IntPtr.Zero){
                Hide();manual=false;UpdateStyles();panel=found;generation++;
                timer.Interval=32;measureAfter=DateTime.UtcNow.AddMilliseconds(90);
                showAfter=measureAfter.AddMilliseconds(140);
            }
        }
        if(panel!=IntPtr.Zero){
            Rect r;
            if(!GetWindowRect(panel,out r)) {Detach();return;}
            if(drag){
                int x=PointToClient(Cursor.Position).X;
                if((MouseButtons & MouseButtons.Left)==0){drag=false;timer.Interval=32;TraceLayout("drag ended; panel active");}
                if(level>=0 && level!=Math.Max(0,Math.Min(100,(int)Math.Round((x-LeftEnd)*100.0/(RightEnd-LeftEnd)))))Slide(x);
                return;
            }
            var host=Rectangle.FromLTRB(r.l,r.t,r.r,r.b);
            scale=GetDpiForWindow(panel)/96f;
            if(scale<=0)return;
            var work=Screen.FromRectangle(host).WorkingArea;
            Measure(work,host);
            if(!measured.IsEmpty || DateTime.UtcNow>=showAfter)
                Display(PanelLayout.Anchor(measured,work,scale),!Visible);
            return;
        }
        if(!Visible)return;
        if(!manual){Hide();return;}
        if(diagnostics && DateTime.UtcNow>=verifyAt){
            Rect r;
            if(GetWindowRect(Handle,out r))TraceLayout("standalone visible="+IsWindowVisible(Handle)+" bounds="+Rectangle.FromLTRB(r.l,r.t,r.r,r.b)+" work="+Screen.FromHandle(Handle).WorkingArea+" level="+level);
            diagnostics=false;
        }
        if(Bounds.Contains(Cursor.Position)){return;}
        if(h==Handle)hadFocus=true;
        if(hadFocus && h!=Handle && h!=IntPtr.Zero)Hide();
    }
    void Display(Rectangle anchor,bool opening) {
        currentAnchor=anchor;
        if(opening){RefreshDisplays();settings=false;Settings(false);}
        var work=Screen.FromRectangle(anchor).WorkingArea;
        scale=GetDpiForWindow(manual || panel==IntPtr.Zero?Handle:panel)/96f;
        var next=PanelLayout.Place(anchor,work,scale,manual);
        if(next.IsEmpty){Hide();return;}
        rows=Math.Min(Math.Min(5,displays.Length),Math.Max(0,(int)(((next.Top-work.Top)/scale-Header-(settings?42:0))/32)));
        int extra=(int)Math.Round((Offset+(settings?42:0))*scale);
        if(next.Top-extra<work.Top){Hide();return;}
        next.Y-=extra;next.Height+=extra;
        if(opening)TraceLayout("show "+next);
        if(Bounds!=next || opening){
            Bounds=next;
            // A shaped client area keeps DWM from adding a floating-window shadow.
            using(var path=Outline(0,0,Width,Height,8*scale)){
                Region=new Region(path);
            }
        }
        if(!opening)return;

        dark=Convert.ToInt32(Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize","SystemUsesLightTheme",1))==0;
        BackColor=dark?Color.FromArgb(38,38,38):Color.FromArgb(241,241,241);
        ForeColor=dark?Color.White:Color.FromArgb(30,30,30);
        int corners=1, disableNonClient=1;
        DwmSetWindowAttribute(Handle,2,ref disableNonClient,4);
        DwmSetWindowAttribute(Handle,33,ref corners,4);
        Read();Show();
        if(!manual)SetWindowPos(Handle,new IntPtr(-1),0,0,0,0,0x0013);
    }

    // Serialize DDC transactions. Retain only the newest target during a drag.
    void Read(){
        revision++;level=-1;status="Reading monitor...";Invalidate();
        if(busy){refreshAfter=true;return;}
        if(displays.Length>0)Transfer(-1);
    }
    void SetLevel(int value){
        if(level<0)return;
        level=Math.Max(0,Math.Min(100,value));revision++;Invalidate();
        if(busy)pending=level;else Transfer(level);
    }
    static int Hardware(MonitorChoice target,int request){
        Point position=target.Point;
        var screen=Screen.FromPoint(position);
        if(screen.DeviceName!=target.Display || (request>=0 && MonitorChoice.Identify(screen).Id!=target.Id))return -1;
        IntPtr m=MonitorFromPoint(position,0);uint count;
        if(!GetNumberOfPhysicalMonitorsFromHMONITOR(m,out count)||count==0)return -1;
        var list=new Physical[count];
        if(!GetPhysicalMonitorsFromHMONITOR(m,count,list))return -1;
        try{
            foreach(var item in list){
                uint min,current,max;
                if(!GetMonitorBrightness(item.handle,out min,out current,out max)||max<=min)continue;
                if(request>=0){
                    uint value=min+(uint)Math.Round((max-min)*request/100.0);
                    if(!SetMonitorBrightness(item.handle,value))return -1;
                    return request;
                }
                return (int)Math.Round(100.0*(current-min)/(max-min));
            }
            return -1;
        }finally{foreach(var item in list)DestroyPhysicalMonitor(item.handle);}
    }
    void Transfer(int request){Transfer(request,displays[selected]);}
    void Transfer(int request,MonitorChoice target){
        busy=true;int version=revision;
        ThreadPool.QueueUserWorkItem(delegate {
            int result=Hardware(target,request);
            try{BeginInvoke((Action)delegate {
                busy=false;
                if(pending>=0){int v=pending;pending=-1;Transfer(v,target);return;}
                if(refreshAfter){refreshAfter=false;Read();return;}
                if(version==revision)level=result;
                if(result<0)status="Check DDC/CI in monitor settings";
                Invalidate();
            });}catch(InvalidOperationException){}
        });
    }
    int LeftEnd {get{return (int)(48*scale);}}
    int RightEnd {get{return Width-(int)(26*scale);}}
    void Slide(int x){ SetLevel((int)Math.Round((x-LeftEnd)*100.0/(RightEnd-LeftEnd))); }
    protected override void OnMouseDown(MouseEventArgs e){
        if(e.Button==MouseButtons.Left && CardClick(e.Location))return;
        if(e.Button==MouseButtons.Right){Settings(!settings);return;}
        if(e.Button==MouseButtons.Left && e.Y>=(Offset+34)*scale && level>=0){drag=true;Capture=true;Slide(e.X);}
    }
    protected override void OnMouseMove(MouseEventArgs e){
        if(drag)Slide(e.X);
        int index=Row(e.Location);
        if(index!=hover){hover=index;Invalidate();}
        Cursor=(e.Y<Offset*scale || (settings ? (e.Y<(Offset+34)*scale || (e.Y<(Offset+70)*scale && e.X>Width-98*scale) || QuitHit(e.X/scale,e.Y/scale-Offset)) : (e.Y<(Offset+34)*scale && e.X>Width-44*scale))) ? Cursors.Hand : Cursors.Default;
    }
    protected override void OnMouseCaptureChanged(EventArgs e){if(!Capture)drag=false;}
    protected override void OnMouseUp(MouseEventArgs e){drag=false;Capture=false;}
    protected override void OnMouseWheel(MouseEventArgs e){
        if(expanded){firstRow=Math.Max(0,Math.Min(displays.Length-rows,firstRow-Math.Sign(e.Delta)));Invalidate();return;}
        if(!settings)SetLevel(level+Math.Sign(e.Delta)*5);}
    protected override bool ProcessCmdKey(ref Message msg, Keys key){
        if(!expanded && key==(Keys.Control|Keys.Oemcomma)){Settings(!settings);return true;}
        if(settings && !expanded){
            if(key==Keys.Space || key==Keys.Enter)ToggleStartup();
            else if(key==Keys.Escape)Settings(false);
            else return base.ProcessCmdKey(ref msg,key);
            return true;
        }
        if(Header>0 && (key==Keys.F4 || key==(Keys.Alt|Keys.Down))){Drop(!expanded);return true;}
        if(expanded){
            if(key==Keys.Escape){Drop(false);return true;}
            if(key==Keys.Enter){Choose(hover<0?selected:hover);return true;}
            if(key==Keys.Up || key==Keys.Down){
                hover=Math.Max(0,Math.Min(displays.Length-1,(hover<0?selected:hover)+(key==Keys.Up?-1:1)));
                firstRow=Math.Max(0,Math.Min(hover,Math.Max(firstRow,hover-rows+1)));Invalidate();return true;
            }
            return base.ProcessCmdKey(ref msg,key);
        }
        if(key==Keys.Escape){Hide();return true;}
        if(key==Keys.Left || key==Keys.Right){SetLevel(level+(key==Keys.Left?-1:1));return true;}
        return base.ProcessCmdKey(ref msg,key);
    }
    static GraphicsPath Outline(float x,float y,float w,float h,float radius){
        var path=new GraphicsPath();
        float d=2*radius;
        path.AddArc(x,y,d,d,180,90);
        path.AddArc(x+w-d,y,d,d,270,90);
        path.AddArc(x+w-d,y+h-d,d,d,0,90);
        path.AddArc(x,y+h-d,d,d,90,90);
        path.CloseFigure();
        return path;
    }
    protected override void OnPaint(PaintEventArgs e){
        Graphics g=e.Graphics; g.SmoothingMode=SmoothingMode.AntiAlias;
        using(var edge=Outline(0,0,Width-1,Height-1,8*scale))
        using(var stroke=new Pen(dark?Color.FromArgb(68,68,68):Color.FromArgb(200,200,200)))
            g.DrawPath(stroke,edge);
        g.ScaleTransform(scale,scale);
        float w=Width/scale, end=w-26, y=49;
        Color accent=dark?Color.FromArgb(111,205,255):Color.FromArgb(0,103,177);
        using(var font=new Font("Segoe UI",13,FontStyle.Regular,GraphicsUnit.Pixel))
        using(var ink=new SolidBrush(ForeColor))
        using(var fill=new SolidBrush(accent))
        using(var line=new Pen(ForeColor,1.4f))
        using(var rail=new Pen(Color.FromArgb(95,ForeColor),4))
        using(var active=new Pen(accent,4)){
            if(Header>0){
                using(var fmt=new StringFormat{Trimming=StringTrimming.EllipsisCharacter,FormatFlags=StringFormatFlags.NoWrap,LineAlignment=StringAlignment.Center})
                using(var border=new Pen(Color.FromArgb(42,ForeColor)))
                using(var surface=new SolidBrush(Color.FromArgb(dark?14:140,Color.White)))
                using(var tint=new SolidBrush(Color.FromArgb(28,accent)))
                using(var field=Outline(12,7,w-24,30,5)){
                    g.FillPath(surface,field);g.DrawPath(border,field);
                    g.DrawRectangle(line,21,17,14,9);
                    g.DrawLine(line,28,26,28,29);g.DrawLine(line,24,29,32,29);
                    g.DrawString(displays[selected].Label,font,ink,new RectangleF(45,7,w-91,30),fmt);
                    int dir=expanded?-1:1;
                    g.DrawLines(line,new[]{new PointF(w-34,22-2*dir),new PointF(w-29,22+2*dir),new PointF(w-24,22-2*dir)});
                    if(expanded)for(int i=0;i<rows;i++){
                        int index=i+firstRow,top=Header+i*32;
                        if(index==selected || index==hover)
                            using(var row=Outline(12,top+1,w-24,30,5))g.FillPath(tint,row);
                        if(index==selected)g.FillRectangle(fill,13,top+8,3,16);
                        g.DrawString(displays[index].Label,font,ink,new RectangleF(24,top,w-50,32),fmt);
                    }
                }
                g.TranslateTransform(0,Offset);
            }
            if(settings){
                g.DrawLines(line,new[]{new PointF(26,13),new PointF(20,19),new PointF(26,25)});
                g.DrawLine(line,20,19,34,19);
                g.DrawString("Settings",font,ink,46,10);
                g.DrawString("Refresh",font,fill,w-137,10);
                g.DrawString("Close",font,ink,w-65,10);
                g.DrawLine(line,w-26,15,w-18,23);g.DrawLine(line,w-18,15,w-26,23);
                using(var rule=new Pen(Color.FromArgb(35,ForeColor)))g.DrawLine(rule,18,70,w-18,70);
                Color danger=dark?Color.FromArgb(255,158,154):Color.FromArgb(165,38,34);
                using(var tint=new SolidBrush(Color.FromArgb(18,danger)))
                using(var button=Outline(14,77,98,31,6))
                using(var label=new SolidBrush(danger))
                using(var power=new Pen(danger,1.5f)){
                    g.FillPath(tint,button);
                    g.DrawArc(power,24,86,13,13,-58,296);
                    g.DrawLine(power,30.5f,84,30.5f,92);
                    g.DrawString("Quit app",font,label,43,83);
                }
                using(var rule=new Pen(Color.FromArgb(35,ForeColor)))g.DrawLine(rule,18,34,w-18,34);
                g.DrawString(saveError?"Could not save. Try again.":"Start with Windows",font,ink,17,44);
                g.DrawString(launchAtLogin?"On":"Off",font,ink,w-88,44);
                using(var track=Outline(w-58,43,38,20,10)){
                    if(launchAtLogin)g.FillPath(fill,track);else g.DrawPath(line,track);
                    g.FillEllipse(launchAtLogin?(dark?Brushes.Black:Brushes.White):ink,w-(launchAtLogin?36:54),47,12,12);
                }
                return;
            }
            g.DrawString("Brightness",font,ink,46,10);
            if(level>=0)g.DrawString(level+"%",font,ink,w-92,10);
            Gear(g,line,w-26,19);
            g.DrawEllipse(line,18,44,10,10);
            for(int i=0;i<8;i++){
                double a=Math.PI*i/4;float c=(float)Math.Cos(a),s=(float)Math.Sin(a);
                g.DrawLine(line,23+7*c,y+7*s,23+10*c,y+10*s);
            }
            if(level<0){g.DrawString(status,font,ink,46,39);return;}
            float x=48+(end-48)*level/100;
            rail.StartCap=rail.EndCap=active.StartCap=LineCap.Round;
            g.DrawLine(rail,48,y,end,y);g.DrawLine(active,48,y,x,y);
            g.FillEllipse(dark?Brushes.DimGray:Brushes.White,x-10,y-10,20,20);
            g.DrawEllipse(Pens.Silver,x-10,y-10,20,20);
            g.FillEllipse(fill,x-6,y-6,12,12);
        }
    }
}
