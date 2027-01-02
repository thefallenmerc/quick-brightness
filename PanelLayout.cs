using System;
using System.Drawing;
using System.Windows.Automation;

static class PanelLayout {
    // The host window may extend to the top of the screen. Query only geometry
    // in the shell's accessibility tree, on a worker thread.
    public static Rectangle Measure(IntPtr host, Rectangle work, float dpi) {
        var root=AutomationElement.FromHandle(host);
        var cache=new CacheRequest();
        cache.Add(AutomationElement.BoundingRectangleProperty);
        cache.Add(AutomationElement.ControlTypeProperty);
        cache.AutomationElementMode=AutomationElementMode.None;
        Rectangle best=Rectangle.Empty, controls=Rectangle.Empty;
        using(cache.Activate()){
            var nodes=root.FindAll(TreeScope.Descendants,Condition.TrueCondition);
            foreach(AutomationElement node in nodes){
                var b=node.Cached.BoundingRectangle;
                if(b.IsEmpty || b.Width<1 || b.Height<1)continue;
                var box=Rectangle.Round(new RectangleF((float)b.X,(float)b.Y,(float)b.Width,(float)b.Height));
                if(box.Right<work.Right-430*dpi || box.Left>work.Right || box.Bottom>work.Bottom+10*dpi ||
                   box.Top<work.Top || box.Width>440*dpi || box.Height>780*dpi)continue;
                if(box.Width>=320*dpi && box.Height>=210*dpi && box.Right>work.Right-45*dpi &&
                    box.Bottom>work.Bottom-70*dpi && box.Height>best.Height)best=box;
                var kind=node.Cached.ControlType;
                if(kind==ControlType.Button || kind==ControlType.Slider || kind==ControlType.ListItem){
                    if(box.Height<150*dpi && box.Top>work.Bottom-780*dpi)
                        controls=controls.IsEmpty?box:Rectangle.Union(controls,box);
                }
            }
        }
        return Resolve(work,best,controls,dpi);
    }
    public static Rectangle Resolve(Rectangle work,Rectangle best,Rectangle controls,float dpi){
        if(!best.IsEmpty && (controls.IsEmpty || (best.Top<=controls.Top && best.Top>=controls.Top-40*dpi)))return best;
        if(controls.Width<200*dpi || controls.Height<100*dpi)return Rectangle.Empty;
        int top=controls.Top-(int)(23*dpi);
        return Rectangle.FromLTRB(work.Right-(int)(372*dpi),top,work.Right-(int)(12*dpi),work.Bottom-(int)(12*dpi));
    }
    // Standard two-row panel measured on this Windows build. The transparent
    // host extends past the actual card, so its top is not a useful fallback.
    public static Rectangle DefaultPanel(Rectangle work,float dpi){
        int inset=(int)Math.Round(12*dpi);
        int w=(int)Math.Round(360*dpi), h=(int)Math.Round(335*dpi);
        return new Rectangle(work.Right-inset-w,work.Bottom-inset-h,w,h);
    }
    public static Rectangle Anchor(Rectangle measured,Rectangle work,float dpi){
        // The accessibility tree can be unavailable or report the full shell host.
        if(measured.IsEmpty || measured.Width<250*dpi || measured.Width>450*dpi ||
           measured.Top<work.Top+77*dpi || measured.Bottom>work.Bottom+10*dpi)
            return DefaultPanel(work,dpi);
        return measured;
    }
    public static Rectangle Place(Rectangle anchor,Rectangle work,float dpi,bool standalone){
        int gap=(int)Math.Round((standalone?8:3)*dpi);
        int width=Math.Min(work.Width,standalone?(int)(360*dpi):anchor.Width);
        int height=(int)Math.Round(74*dpi);
        int x=standalone?work.Right-width-gap:anchor.Left;
        int y=anchor.Top-height-gap;
        if(y<work.Top || width<160)return Rectangle.Empty;
        return new Rectangle(Math.Max(work.Left,Math.Min(work.Right-width,x)),y,width,height);
    }
}
