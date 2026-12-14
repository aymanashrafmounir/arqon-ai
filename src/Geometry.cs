using System;
using System.Collections.Generic;
using System.Linq;

namespace ArqonAI {
    public sealed partial class Op {
        public bool IsEdit() { return kind=="move" || kind=="copy" || kind=="rotate" || kind=="scale"; }
        public static double Rad(double degrees) {return degrees*Math.PI/180;}
        public double[] Points() {return new[]{x,y,a,b}.Concat(args).ToArray();}
        public double Length() {return Math.Sqrt((x-a)*(x-a)+(y-b)*(y-b));}
        public double[] Label() {
            double f=args[0]/Length();
            return new[]{(x+a)/2-(b-y)*f,(y+b)/2+(a-x)*f,0.0};
        }
        // Portable primitives for readers that cannot express native CAD objects.
        public IEnumerable<Op> Flat(bool preserveArc=false) {
            if(IsEdit()) yield break;
            if(kind=="closed" || kind=="polyline") {
                var pts=Points();
                for(int i=2;i<pts.Length;i+=2) yield return Line(pts[i-2],pts[i-1],pts[i],pts[i+1]);
                if(kind=="closed") yield return Line(pts[pts.Length-2],pts.Last(),x,y);
            } else if(kind=="arc" && !preserveArc) {
                double sweep=args[0]-b;
                if(sweep<0) sweep+=360;
                int count=(int)Math.Ceiling(sweep/5);
                for(int i=0;i<count;i++) {
                    double t=Rad(b+sweep*i/count),u=Rad(b+sweep*(i+1)/count);
                    yield return Line(x+a*Math.Cos(t),y+a*Math.Sin(t),x+a*Math.Cos(u),y+a*Math.Sin(u));
                }
            } else if(kind=="dim") {
                var p=Label();
                double dx=p[0]-(x+a)/2,dy=p[1]-(y+b)/2;
                yield return Line(x,y,x+dx,y+dy);
                yield return Line(a,b,a+dx,b+dy);
                yield return Line(x+dx,y+dy,a+dx,b+dy);
                double size=Math.Max(.000001,Math.Min(Length()/25,Math.Abs(args[0])*.4));
                yield return new Op {kind="text",layer=layer,x=p[0],y=p[1]+size*.15,a=size,text=N(Length())};
            } else if(kind=="hatch") {
                double w=Math.Abs(x-a),h=Math.Abs(y-b),left=Math.Min(x,a),bottom=Math.Min(y,b);
                for(int i=0;i<200;i++) {
                    double t=(i+.5)*args[0];
                    if(t>=w+h) break;
                    yield return Line(left+Math.Max(0,t-h),bottom+Math.Min(h,t),left+Math.Min(w,t),bottom+Math.Max(0,t-w));
                }
            } else foreach(var entity in Entities()) yield return entity;
        }
        public IEnumerable<Op> Native() {
            if(kind=="hatch" || kind=="rect") return Flat();
            return new[]{this};
        }
    }
}
