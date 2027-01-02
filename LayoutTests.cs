using System;
using System.Drawing;
class LayoutTests{
    static void Main(){
        foreach(float s in new float[]{1,1.25f,1.5f,2}){
            foreach(int x in new int[]{0,-2560}){
                var area=new Rectangle(x,0,2560,1344);
                var panel=new Rectangle(area.Right-(int)(372*s),area.Bottom-(int)(347*s),(int)(360*s),(int)(335*s));
                var controls=Rectangle.Inflate(panel,-(int)(20*s),-(int)(23*s));
                foreach(var box in new[]{panel,Rectangle.Empty,area,PanelLayout.DefaultPanel(area,s)}){
                    var r=PanelLayout.Resolve(area,box,controls,s);
                    var bar=PanelLayout.Place(r,area,s,false);
                    if(bar.Left!=panel.Left || bar.Width!=panel.Width || bar.Bottom>panel.Top ||
                        panel.Top-bar.Bottom>7 || !area.Contains(bar))throw new Exception(bar.ToString());
                }
                if(!PanelLayout.Place(area,area,s,false).IsEmpty)throw new Exception("Side fallback");
            }
        }
        var work=new Rectangle(0,0,552,645);
        var visible=new Rectangle(180,298,360,335);
        if(PanelLayout.DefaultPanel(work,1)!=visible)throw new Exception("Panel mismatch");
        var barBounds=PanelLayout.Place(visible,work,1,false);
        if(barBounds!=new Rectangle(180,221,360,74))throw new Exception("Card mismatch");
        foreach(var sample in new[]{Rectangle.Empty,work,visible}){
            if(PanelLayout.Anchor(sample,work,1)!=visible)throw new Exception("Missing or invalid panel bounds");
        }
        Console.WriteLine("45 layout checks passed. Screenshot coordinates: "+barBounds);
    }
}
