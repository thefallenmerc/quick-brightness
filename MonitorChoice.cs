using System;
using System.IO;
using System.Collections.Generic;
using System.Drawing;
using System.Text;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using Microsoft.Win32;

sealed class MonitorChoice {
    [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]
    struct Device {
        public int size;
        [MarshalAs(UnmanagedType.ByValTStr,SizeConst=32)] public string name;
        [MarshalAs(UnmanagedType.ByValTStr,SizeConst=128)] public string description;
        public int flags;
        [MarshalAs(UnmanagedType.ByValTStr,SizeConst=128)] public string id;
        [MarshalAs(UnmanagedType.ByValTStr,SizeConst=128)] public string key;
    }
    [DllImport("user32",CharSet=CharSet.Unicode)]
    static extern bool EnumDisplayDevices(string parent,int index,ref Device device,int flags);
    public string Id, Label, Display, Serial;
    public Point Point;
    static string Descriptor(byte[] data,int tag){
        for(int i=54;i<=108;i+=18)
            if(data[i]==0 && data[i+1]==0 && data[i+3]==tag)
                return Encoding.ASCII.GetString(data,i+5,13).Trim('\0',' ','\r','\n');
        return "";
    }
    public static MonitorChoice Identify(Screen s){
        var d=new Device{size=Marshal.SizeOf(typeof(Device))};
        var m=new MonitorChoice{Id=s.DeviceName,Display=s.DeviceName,Label="Monitor",
            Point=new Point(s.Bounds.Left+s.Bounds.Width/2,s.Bounds.Top+s.Bounds.Height/2)};
        if(EnumDisplayDevices(s.DeviceName,0,ref d,1) && !String.IsNullOrEmpty(d.id)){
            m.Id=d.id;
            if(!String.IsNullOrWhiteSpace(d.description))m.Label=d.description;
            string[] parts=d.id.Split('#');
            if(parts.Length>=3){
                try{
                    string path=@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Enum\DISPLAY\"+parts[1]+"\\"+parts[2]+@"\Device Parameters";
                    var edid=Registry.GetValue(path,"EDID",null) as byte[];
                    if(edid!=null && edid.Length>=128){
                        string name=Descriptor(edid,252),serial=Descriptor(edid,255);
                        if(name.Length>0)m.Label=name;
                        if(serial.Length>0 && serial.Trim('0').Length>0)m.Serial=parts[1]+":"+serial;
                    }
                }catch(UnauthorizedAccessException){}catch(System.Security.SecurityException){}catch(IOException){}
            }
        }
        return m;
    }
    public static MonitorChoice[] All(){
        var list=new List<MonitorChoice>();
        foreach(var screen in Screen.AllScreens)list.Add(Identify(screen));
        list.Sort((a,b)=>String.CompareOrdinal(a.Display,b.Display));
        for(int i=0;i<list.Count;i++){
            var m=list[i];
            m.Label=(i+1)+"  ·  "+m.Label;
        }
        return list.ToArray();
    }
    public string Key {get{return Id+"\n"+Serial;}}
    public static int Select(MonitorChoice[] list,string saved,string local){
        int fallback=0,match=-1;
        string[] key=saved.Split('\n');
        for(int i=0;i<list.Length;i++){
            if(list[i].Id==key[0])return i;
            if(key.Length>1 && key[1].Length>0 && list[i].Serial==key[1])match=match==-1?i:-2;
            if(list[i].Display==local)fallback=i;
        }
        return match>=0?match:fallback;
    }
    public static readonly string FileName=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"QuickBrightness","monitor.txt");
    public static string Load(string path){
        try{return File.ReadAllText(path);}catch(IOException){}catch(UnauthorizedAccessException){}
        return "";
    }
    public static void Save(string path,string value){
        try{Directory.CreateDirectory(Path.GetDirectoryName(path));File.WriteAllText(path,value);}
        catch(IOException){}catch(UnauthorizedAccessException){}
    }
}

