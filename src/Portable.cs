using System;
using System.IO;
using System.Linq;
using System.Text;

namespace ArqonAI {
    public static partial class Cad {
        public static string BridgeData(Plan plan) {
            RequireDrawing(plan);
            var items=plan.ops.SelectMany(o=>o.Flat(true)).ToList();
            var data=new StringBuilder();
            data.AppendLine("ARQON1").AppendLine(items.Count.ToString());
            foreach(var o in items) {
                data.AppendLine(o.kind).AppendLine(o.layer);
                foreach(var n in new[]{o.x,o.y,o.a,o.b,o.kind=="arc" ? o.args[0] : 0})
                    data.AppendLine(Op.N(n));
                data.AppendLine(string.Concat(o.text.Select(c=>c>126 ? @"\U+"+((int)c).ToString("X4") : c.ToString())));
            }
            return data.AppendLine("END").ToString();
        }
        static string Pick(double x,double y){return "_non\n*"+Op.N(x)+","+Op.N(y)+",0\n";}
        public static string Script(Plan plan) {
            RequireDrawing(plan);
            var s=new StringBuilder("_.UNDO\n_Begin\n");
            foreach(var o in plan.ops.SelectMany(op=>op.Flat())) {
                if(o.kind=="line") s.Append("_.LINE\n").Append(Pick(o.x,o.y)).Append(Pick(o.a,o.b)).Append("\n");
                else if(o.kind=="circle") s.Append("_.CIRCLE\n").Append(Pick(o.x,o.y)).Append(Op.N(o.a)).Append("\n");
                else throw new Exception("Scripts support geometry only. Use ARQON or DXF for text and dimensions.");
            }
            return s.Append("_.UNDO\n_End\n").ToString().Replace("\n","\r\n");
        }
        public static string Stage(Plan plan) {
            var data=BridgeData(plan);
            var folder=Directory.CreateDirectory(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"ArqonAI"));
            string dest=Path.Combine(folder.FullName,"pending.arq"), temp=dest+"."+Guid.NewGuid().ToString("N");
            File.WriteAllText(temp,data,Encoding.ASCII);
            if(File.Exists(dest)) File.Replace(temp,dest,null); else File.Move(temp,dest);
            return dest;
        }
        public static void SaveCompanion(string file) {
            using(var input=typeof(Cad).Assembly.GetManifestResourceStream("Arqon.lsp"))
            using(var output=File.Create(file)) input.CopyTo(output);
        }
    }
}
