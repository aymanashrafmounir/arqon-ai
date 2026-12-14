using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;

namespace ArqonAI {
    public sealed class Host {
        readonly object app, document;
        readonly string label;
        public readonly string Version;
        public string Error {get;private set;}
        public bool Online {get{return document!=null;}}
        public override string ToString(){return label;}
        public Host(string version) {
            Version=version;
            label=version+" · not connected";
            try {
                app=Marshal.GetActiveObject(version);
                dynamic instance=app, doc=instance.ActiveDocument;
                label=instance.Caption+"   /   "+doc.Name+"   ["+version+"]";
                document=doc;
            } catch(Exception ex) { Error=ex.Message; }
        }
        public string Inspect() {
            if(!Online) return Version+"\n"+Error+"\nOpen a drawing with the same user and privilege level, then refresh.";
            if(!object.ReferenceEquals(document,(object)((dynamic)app).ActiveDocument))
                throw new Exception("Active drawing changed. Refresh first.");
            dynamic doc=document;
            return label+"\n"+doc.FullName+"\n\n"+
                "Application version    "+((dynamic)app).Version+"\n"+
                "Drawing units (INSUNITS)    "+doc.GetVariable("INSUNITS")+"\n"+
                "Active layer    "+doc.ActiveLayer.Name+"\n"+
                "Selected objects    "+doc.PickfirstSelectionSet.Count+"\n"+
                "Model tab    "+(Convert.ToInt32(doc.GetVariable("TILEMODE"))==1 ? "Yes" : "No")+"\n"+
                "Read only    "+doc.ReadOnly+"\n"+
                "Idle    "+((dynamic)app).GetAcadState().IsQuiescent;
        }
        public bool Execute(Plan plan,Func<string,bool> approve) {
            if(!Online) throw new Exception("Open a drawing and refresh AutoCAD.");
            if(!object.ReferenceEquals(document,(object)((dynamic)app).ActiveDocument))
                throw new Exception("The active drawing changed. Refresh AutoCAD and select the intended drawing.");
            return Cad.Write(plan,app,approve);
        }
        public string TestDrawing(Func<string,bool> approve) {
            if(!Online || !object.ReferenceEquals(document,(object)((dynamic)app).ActiveDocument))
                throw new Exception("Open a new blank drawing, refresh AutoCAD and select its name.");
            return Cad.Smoke(app,Version,approve);
        }
    }
    public static partial class Cad {
        static bool Near(double value,double expected) {return Math.Abs(value-expected)<0.00001;}
        static bool At(object point,double x,double y) {
            var p=(Array)point;
            return Near(Convert.ToDouble(p.GetValue(0)),x) && Near(Convert.ToDouble(p.GetValue(1)),y)
                && Near(Convert.ToDouble(p.GetValue(2)),0);
        }
        public static string Smoke(object host,string version,Func<string,bool> approve) {
            dynamic app=host,doc=app.ActiveDocument,space=doc.ModelSpace;
            Func<bool> blank=()=>Convert.ToInt32(doc.GetVariable("DWGTITLED"))==0 && space.Count==0;
            if(!blank()) throw new Exception("Test requires a new, untitled drawing with empty Model Space. Open a blank drawing and refresh.");
            var plan=Plan.Local("rect 0 0 5000 4000;circle 2500 2000 300;text 200 200 120 Arqon;arc 0 0 900 0 90;closed 20 20 100 20 100 100;dim 0 0 5000 0 -450");
            if(!Write(plan,host,msg=>{
                bool yes=approve("Connection test in an empty drawing\nRectangle, circle, text, quarter arc, triangle and dimension.\n"+msg);
                if(yes && !blank()) throw new Exception("Test drawing changed.");
                return yes;
            })) return "Test cancelled. No changes.";
            int lines=0,ok=0;
            try {
                for(int i=0;i<space.Count;i++) {
                    dynamic item=space.Item(i);
                    switch((string)item.ObjectName) {
                        case "AcDbLine": if(Near(item.Length,5000) || Near(item.Length,4000)) lines++;break;
                        case "AcDbCircle": if(At(item.Center,2500,2000) && Near(item.Radius,300)) ok|=1;break;
                        case "AcDbArc": if(At(item.Center,0,0) && Near(item.Radius,900) && Near(item.TotalAngle,Math.PI/2)) ok|=2;break;
                        case "AcDbText": if(item.TextString=="Arqon" && Near(item.Height,120)) ok|=4;break;
                        case "AcDbPolyline": if(item.Closed && Near(item.Area,3200)) ok|=8;break;
                        case "AcDbAlignedDimension": if(Near(item.Measurement,5000)) ok|=16;break;
                    }
                }
                bool passed=lines==4 && ok==31 && space.Count==9;
                return (passed ? "PASS" : "CHECK FAILED")+"   /   "+version+"   /   "+app.Version+
                    "\nRead back "+space.Count+" objects. Expected 9, including 4 rectangle sides.\n"+
                    "Check the drawing with Zoom Extents. Use U once and verify it is empty, or close without saving.";
            } catch(Exception e) {
                throw new Exception("Test geometry was written. Readback failed. Inspect, then close without saving.\n"+e.Message);
            }
        }
        static void RequireDrawing(Plan plan) {
            if(plan.ops.Count==0 || plan.ops.Any(o=>o.IsEdit()))
                throw new InvalidOperationException("Selection edits require a live AutoCAD connection.");
        }
        static SortedDictionary<string,object> Selection(object document) {
            dynamic doc=document, set=doc.PickfirstSelectionSet;
            int count=set.Count;
            if(count<1 || count>250) throw new Exception("Preselect 1–250 model objects in AutoCAD first. PICKFIRST must be on.");
            var items=new SortedDictionary<string,object>(StringComparer.Ordinal);
            for(int i=0;i<count;i++) {
                dynamic entity=set.Item(i);
                string name=entity.ObjectName;
                if(!new[]{"AcDbLine","AcDbCircle","AcDbArc","AcDbPolyline","AcDbText","AcDbMText",
                    "AcDbBlockReference","AcDbEllipse","AcDbAlignedDimension","AcDbRotatedDimension"}.Contains(name))
                    throw new Exception("Unsupported selection type: "+name);
                if(Convert.ToInt64(entity.OwnerID)!=Convert.ToInt64(doc.ModelSpace.ObjectID))
                    throw new Exception("Only select objects in Model Space.");
                items.Add(entity.Handle,(object)entity);
            }
            return items;
        }
        static void Transform(SortedDictionary<string,object> selection,Op o) {
            var origin=Point(0,0);
            var point=Point(o.x,o.y);
            foreach(dynamic obj in selection.Values) {
                switch(o.kind) {
                    case "move": obj.Move(origin,point);break;
                    case "copy": dynamic clone=obj.Copy();clone.Move(origin,point);break;
                    case "rotate": obj.Rotate(point,Op.Rad(o.a));break;
                    case "scale": obj.ScaleEntity(point,o.a);break;
                    default:throw new Exception("Unknown edit.");
                }
            }
        }
    }
}
