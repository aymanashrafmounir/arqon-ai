using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

namespace ArqonAI {
    public sealed class Viewport : Control {
        Plan current;
        public Plan Drawing { set { current=value; Invalidate(); } }
        public Viewport() {
            DoubleBuffered=true;
            BackColor=Color.FromArgb(12,19,40);
            AccessibleName="Model space preview";
        }
        protected override void OnPaint(PaintEventArgs e) {
            base.OnPaint(e);
            var g=e.Graphics;
            using(var grid=new Pen(Color.FromArgb(26,39,68))) {
                for(int x=Width/2%24;x<Width;x+=24) g.DrawLine(grid,x,0,x,Height);
                for(int y=Height/2%24;y<Height;y+=24) g.DrawLine(grid,0,y,Width,y);
            }
            if(Width<140 || Height<120) return;
            if(current==null || current.ops.Count==0) {
                TextRenderer.DrawText(g,"Generate a plan to preview it here",Font,ClientRectangle,Color.LightSteelBlue,
                    TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);
                return;
            }
            if(current.ops[0].IsEdit()) {
                TextRenderer.DrawText(g,current.ops[0]+"\nPreselect objects in AutoCAD, then confirm in Arqon AI.",Font,ClientRectangle,Color.White,
                    TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);
                return;
            }
            var items=current.ops.SelectMany(o=>o.Flat()).ToList();
            double xmin=double.MaxValue,xmax=double.MinValue,ymin=double.MaxValue,ymax=double.MinValue;
            Action<double,double> bound=(x,y)=>{xmin=Math.Min(xmin,x);xmax=Math.Max(xmax,x);ymin=Math.Min(ymin,y);ymax=Math.Max(ymax,y);};
            foreach(var o in items) {
                if(o.kind=="line") { bound(o.x,o.y); bound(o.a,o.b); }
                if(o.kind=="circle") { bound(o.x-o.a,o.y-o.a); bound(o.x+o.a,o.y+o.a); }
                if(o.kind=="text") { bound(o.x,o.y); bound(o.x+o.text.Length*o.a*.65,o.y+o.a); }
            }
            double w=xmax-xmin,h=ymax-ymin;
            double scale=Math.Min((Width-116)/Math.Max(w,.000001),(Height-100)/Math.Max(h,.000001));
            Func<double,float> X=x=>(float)((x-xmin-w/2)*scale+Width/2);
            Func<double,float> Y=y=>(float)((ymin+h/2-y)*scale+Height/2);
            g.SmoothingMode=SmoothingMode.AntiAlias;
            using(var line=new Pen(Color.FromArgb(0,201,255),2))
            using(var circle=new Pen(Color.FromArgb(166,122,255),2))
            using(var font=new Font("Consolas",9)) {
                foreach(var o in items) {
                    if(o.kind=="line") g.DrawLine(line,X(o.x),Y(o.y),X(o.a),Y(o.b));
                    if(o.kind=="circle") g.DrawEllipse(circle,X(o.x-o.a),Y(o.y+o.a),(float)(2*o.a*scale),(float)(2*o.a*scale));
                    if(o.kind=="text") using(var label=new Font("Segoe UI",(float)Math.Min(48,Math.Max(8,o.a*scale)),GraphicsUnit.Pixel))
                        g.DrawString(o.text,label,Brushes.White,X(o.x),Y(o.y)-label.Height);
                }
                g.DrawString("WCS   /   XY",font,Brushes.LightSteelBlue,12,12);
                g.DrawString(Op.N(w)+"  ×  "+Op.N(h)+"   drawing units",font,Brushes.LightSteelBlue,12,Height-27);
                g.DrawString(current.ops.Count+" operations",font,Brushes.LightSteelBlue,Width-126,12);
            }
        }
    }
}
