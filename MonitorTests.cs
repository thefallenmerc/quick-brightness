using System;
using System.IO;
using System.Reflection;
class MonitorTests {
    [STAThread] static void Main(){
        if(QuickBrightness.QuitHit(335,19) || QuickBrightness.QuitHit(320,52) || !QuickBrightness.QuitHit(50,94))throw new Exception("Quit target");
        var a=new MonitorChoice{Display="Display1",Id="A"};
        var b=new MonitorChoice{Display="Display2",Id="B",Serial="1234"};
        string path=Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".txt");
        try{
            var both=new[]{a,b};
            if(MonitorChoice.Select(both,MonitorChoice.Load(path),"Display2")!=1)throw new Exception("Default");
            MonitorChoice.Save(path,b.Key);
            string preferred=MonitorChoice.Load(path);
            if(preferred!=b.Key || MonitorChoice.Select(both,preferred,"Display1")!=1)throw new Exception("Persistence");
            if(MonitorChoice.Select(new[]{a},preferred,"Display1")!=0)throw new Exception("Disconnected");
            if(MonitorChoice.Select(new[]{b,a},MonitorChoice.Load(path),"Display1")!=0)throw new Exception("Reconnect");
            b.Id="new-port";
            if(MonitorChoice.Select(both,preferred,"Display1")!=1)throw new Exception("Port change");
            Console.WriteLine("Default, save, disconnect and reorder checks passed");
        }finally{if(File.Exists(path))File.Delete(path);}
        if(Environment.GetCommandLineArgs().Length>1){
            QuickBrightness.CheckPicker();
            foreach(var m in MonitorChoice.All()){
                var read=typeof(QuickBrightness).GetMethod("Hardware",BindingFlags.Static|BindingFlags.NonPublic);
                Console.WriteLine(m.Label+" brightness "+read.Invoke(null,new object[]{m,-1})+" device ID available: "+(m.Id!=m.Display));
            }
        }
    }
}


partial class QuickBrightness {
    public static void CheckPicker(){
        using(var signal=new System.Threading.EventWaitHandle(false,System.Threading.EventResetMode.AutoReset))
        using(var form=new QuickBrightness(signal)){
            form.timer.Stop();
            form.manual=true;
            form.currentAnchor=new System.Drawing.Rectangle(100,600,360,0);
            form.displays=new[]{new MonitorChoice{Label="1  ·  LG QHD"},new MonitorChoice{Label="2  ·  Studio Display"}};
            form.level=32;
            form.BackColor=System.Drawing.Color.FromArgb(241,241,241);
            form.Drop(false);
            int bottom=form.Bottom;
            for(int step=0;step<2;step++){
                using(var bmp=new System.Drawing.Bitmap(form.Width,form.Height))
                using(var g=System.Drawing.Graphics.FromImage(bmp)){
                    g.Clear(form.BackColor);
                    form.OnPaint(new System.Windows.Forms.PaintEventArgs(g,form.ClientRectangle));
                    bmp.Save(System.IO.Path.Combine(System.IO.Path.GetTempPath(),"qb-picker-"+step+".png"));
                }
                if(step==0)form.Picker(new System.Drawing.Point(70,20));
                if(!form.expanded || form.Bottom!=bottom || form.Row(new System.Drawing.Point(55,(int)(85*form.scale)))!=1)throw new Exception("Picker layout");
            }
            Console.WriteLine("Picker rendering, expansion and second row hit test passed");
            form.Drop(false);
            form.startupPath=Path.Combine(Path.GetTempPath(),"quick-brightness-"+Guid.NewGuid()+".lnk");
            try{
                foreach(bool standalone in new[]{true,false}){
                    form.manual=standalone;
                    var cog=new System.Drawing.Point(form.Width-(int)(26*form.scale),(int)((form.Offset+19)*form.scale));
                    var toggle=new System.Drawing.Point(cog.X,(int)((form.Offset+53)*form.scale));
                    form.CardClick(cog);
                    form.Display(form.currentAnchor,false);
                    if(!form.settings || form.launchAtLogin)throw new Exception("Settings");
                    form.CardClick(toggle);
                    if(!form.launchAtLogin || form.saveError)throw new Exception("Enable failed");
                    dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
                    dynamic link=shell.CreateShortcut(form.startupPath);
                    if(link.Arguments!="--quiet" || !String.Equals(link.TargetPath,Path.GetFullPath(System.Windows.Forms.Application.ExecutablePath),StringComparison.OrdinalIgnoreCase))throw new Exception("Startup command "+link.TargetPath+" | "+link.Arguments+" | "+System.Windows.Forms.Application.ExecutablePath);
                    form.Settings(false);form.CardClick(cog);
                    if(!form.launchAtLogin)throw new Exception("Preference lost");
                    using(var bmp=new System.Drawing.Bitmap(form.Width,form.Height))
                    using(var g=System.Drawing.Graphics.FromImage(bmp)){
                        g.Clear(form.BackColor);
                        form.OnPaint(new System.Windows.Forms.PaintEventArgs(g,form.ClientRectangle));
                        bmp.Save(Path.Combine(Path.GetTempPath(),"qb-settings.png"));
                    }
                    form.CardClick(toggle);
                    if(form.launchAtLogin || File.Exists(form.startupPath))throw new Exception("Disable failed");
                    form.CardClick(cog);
                    if(form.settings || form.level!=32)throw new Exception("Back");
                }
                Console.WriteLine("Both views passed startup enable, quiet target, persistence, disable and back checks.");
            }finally{if(File.Exists(form.startupPath))File.Delete(form.startupPath);}
        }
    }
}




