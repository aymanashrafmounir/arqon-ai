using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace CadAI {
    public static class Cad {
        // R12 ASCII. Unicode escape support depends on the receiving CAD application.
        public static string Dxf(Plan plan) {
            var sb=new StringBuilder();
            Action<int,string> put=(code,val)=>sb.Append(code).Append("\r\n").Append(val).Append("\r\n");
            Action<int,double> num=(code,val)=>put(code,Op.N(val));
            put(0,"SECTION"); put(2,"HEADER"); put(9,"$ACADVER"); put(1,"AC1009"); put(0,"ENDSEC");
            var layers=plan.ops.Select(o=>o.layer).Concat(new[]{"0"}).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            put(0,"SECTION"); put(2,"TABLES"); put(0,"TABLE"); put(2,"LAYER"); num(70,layers.Count);
            foreach(string layer in layers) {
                put(0,"LAYER"); put(2,layer); num(70,0); num(62,7); put(6,"CONTINUOUS");
            }
            put(0,"ENDTAB"); put(0,"ENDSEC"); put(0,"SECTION"); put(2,"ENTITIES");
            foreach(var o in plan.ops.SelectMany(op=>op.Entities())) {
                put(0,o.kind.ToUpperInvariant()); put(8,o.layer); num(10,o.x); num(20,o.y); num(30,0);
                if(o.kind=="line") { num(11,o.a); num(21,o.b); num(31,0); }
                else {
                    num(40,o.a);
                    if(o.kind=="text") put(1,string.Concat(o.text.Select(c=>c>126 ? @"\U+"+((int)c).ToString("X4") : c.ToString())));
                }
            }
            put(0,"ENDSEC"); put(0,"EOF");
            return sb.ToString();
        }

        public static string[] Versions() {
            return Registry.ClassesRoot.GetSubKeyNames()
                .Where(name=>Regex.IsMatch(name,@"^AutoCAD\.Application(\.\d+){0,2}$",RegexOptions.IgnoreCase))
                .OrderByDescending(x=>x).ToArray();
        }
        static void Check(dynamic app,dynamic doc) {
            if(!(bool)app.GetAcadState().IsQuiescent || (bool)doc.ReadOnly || Convert.ToInt32(doc.GetVariable("TILEMODE"))!=1)
                throw new InvalidOperationException("Use an idle, writable drawing on the Model tab.");
            int undo=Convert.ToInt32(doc.GetVariable("UNDOCTL"));
            if((undo&1)==0 || (undo&10)!=0) throw new InvalidOperationException("Enable full Undo and finish any open undo group.");
        }
        static double[] Point(double x,double y) { return new[]{x,y,0.0}; }
        public static bool Apply(Plan plan,string version,Func<string,bool> approve) {
            if(string.IsNullOrEmpty(version)) throw new Exception("No registered AutoCAD. Export DXF instead.");
            dynamic app=Marshal.GetActiveObject(version);
            return Write(plan,(object)app,approve);
        }
        public static bool Write(Plan plan,object host,Func<string,bool> approve) {
            dynamic app=host;
            dynamic doc=app.ActiveDocument;
            Check(app,doc);
            string target=doc.FullName;
            if(string.IsNullOrEmpty(target)) target=doc.Name;
            string unit=Convert.ToString(doc.GetVariable("INSUNITS"));
            var entities=plan.ops.SelectMany(op=>op.Entities()).ToList();
            if(entities.Count==0) throw new Exception("Empty drawing.");
            if(!approve(app.Caption+"\n"+target+"\nWCS · INSUNITS "+unit+" · "+entities.Count+" entities\n\nAdd to Model Space? Use a test copy. No automatic save.")) return false;
            Check(app,doc);
            if(!object.ReferenceEquals((object)app.ActiveDocument,(object)doc) ||
                target!=(string.IsNullOrEmpty(doc.FullName)?doc.Name:doc.FullName) ||
                unit!=Convert.ToString(doc.GetVariable("INSUNITS"))) throw new Exception("Drawing changed. Review again.");

            dynamic layers=doc.Layers;
            var existing=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var needed=new HashSet<string>(plan.ops.Select(o=>o.layer),StringComparer.OrdinalIgnoreCase);
            needed.Add(doc.ActiveLayer.Name);
            for(int i=0;i<layers.Count;i++) {
                dynamic layer=layers.Item(i);
                existing.Add(layer.Name);
                if(needed.Contains(layer.Name) && (layer.Lock || layer.Freeze || !layer.LayerOn))
                    throw new Exception("Layer locked, frozen or off: "+layer.Name);
            }
            dynamic space=doc.ModelSpace;
            doc.StartUndoMark();
            try {
                try {
                    foreach(string name in needed) if(!existing.Contains(name)) layers.Add(name);
                    foreach(var o in entities) {
                        dynamic entity;
                        if(o.kind=="line") entity=space.AddLine(Point(o.x,o.y),Point(o.a,o.b));
                        else if(o.kind=="circle") entity=space.AddCircle(Point(o.x,o.y),o.a);
                        else if(o.kind=="text") entity=space.AddText(o.text,Point(o.x,o.y),o.a);
                        else throw new Exception("Unknown entity.");
                        entity.Layer=o.layer;
                    }
                } finally { doc.EndUndoMark(); }
            } catch(Exception e) {
                throw new Exception("Possible partial drawing. Inspect and undo before retrying.\n"+e.Message);
            }
            return true;
        }
    }
}
