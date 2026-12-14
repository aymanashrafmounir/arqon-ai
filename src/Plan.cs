using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

namespace ArqonAI {
    public sealed partial class Op {
        public double[] args=new double[0];
        public string kind, layer, text;
        public double x, y, a, b;
        public static string N(double value) { return value.ToString("0.######", CultureInfo.InvariantCulture); }
        public override string ToString() {
            string start = N(x) + ", " + N(y);
            if(IsEdit()) return "SELECTION   /   "+kind+"   "+start+(kind=="rotate" || kind=="scale" ? "   "+N(a) : "");
            return layer + "   /   " + kind + "   " + start +
                (kind == "circle" ? "   R " + N(a) :
                 kind == "arc" ? "   R "+N(a)+"   "+N(b)+"° → "+N(args[0])+"°" :
                 kind == "text" ? "   H " + N(a) + "   " + text : "   →   " + N(a) + ", " + N(b) +
                 (args.Length==0 ? "" : "   /   "+string.Join(", ",args.Select(N))));
        }
        public IEnumerable<Op> Entities() {
            if (kind != "rect") { yield return this; yield break; }
            yield return Line(x,y,a,y);
            yield return Line(a,y,a,b);
            yield return Line(a,b,x,b);
            yield return Line(x,b,x,y);
        }
        Op Line(double x1,double y1,double x2,double y2) {
            return new Op {kind="line",layer=layer,x=x1,y=y1,a=x2,b=y2,text=""};
        }
    }

    public sealed class Plan {
        public string message;
        public List<Op> ops;
        public static JavaScriptSerializer Json {
            get { return new JavaScriptSerializer { MaxJsonLength=256000, RecursionLimit=12 }; }
        }
        public string Encode() { return Json.Serialize(this); }
        static void Require(bool ok, string error) {
            if (!ok) throw new FormatException(error);
        }
        static Dictionary<string,object> Fields(object obj, params string[] keys) {
            var d = obj as Dictionary<string,object>;
            Require(d != null && d.Count == keys.Length && keys.All(d.ContainsKey), "Unexpected JSON fields.");
            return d;
        }
        static double Num(object v) {
            Require(v is int || v is long || v is decimal || v is double, "Expected a numeric coordinate.");
            double n = Convert.ToDouble(v);
            Require(Math.Abs(n) <= 100000000 && Math.Round(n,6)==n, "Use finite values within ±100000000 and up to 6 decimal places.");
            return n;
        }
        public static Plan Parse(string s) {
            s = s.Trim();
            if (!s.StartsWith("{") || s.Contains("__type")) throw new FormatException("Paste only the JSON object.");
            var root = Fields(Json.DeserializeObject(s),"message","ops");
            var items = root["ops"] as object[];
            var p = new Plan { message=root["message"] as string, ops=new List<Op>() };
            Require(p.message != null && p.message.Length<=2000 && items != null && items.Length<=250, "Expected a message and up to 250 operations.");
            foreach (var item in items) {
                var dict=item as Dictionary<string,object>;
                if(dict!=null && !dict.ContainsKey("args")) dict.Add("args",new object[0]);
                var f=Fields(item,"kind","layer","x","y","a","b","text","args");
                var extra=f["args"] as object[];
                Require(extra!=null && extra.Length<=124,"Invalid arguments.");
                var o=new Op { kind=f["kind"] as string, layer=f["layer"] as string, text=f["text"] as string,
                    args=extra.Select(Num).ToArray(),
                    x=Num(f["x"]), y=Num(f["y"]), a=Num(f["a"]), b=Num(f["b"]) };
                Require(Regex.IsMatch(o.layer ?? "", @"\A[A-Za-z0-9_-]{1,48}\z") &&
                    !o.layer.Equals("DEFPOINTS",StringComparison.OrdinalIgnoreCase), "Invalid or reserved layer name.");
                Require(o.text!=null && o.text.Length<=120 && !o.text.Any(c=>char.IsControl(c)||char.IsSurrogate(c))
                    && !o.text.Contains("%") && !o.text.Contains("\\") && o.text.IndexOfAny(new[]{'\u2028','\u2029'}) < 0, "Invalid label.");
                if (o.kind!="text") Require(o.text=="","Only text may carry a label.");
                bool path=o.kind=="polyline" || o.kind=="closed";
                bool one=o.kind=="arc" || o.kind=="dim" || o.kind=="hatch";
                Require(path ? o.args.Length%2==0 : o.args.Length==(one ? 1 : 0),"Incorrect number of arguments.");
                switch(o.kind) {
                    case "move": case "copy":
                        Require((o.x!=0 || o.y!=0) && o.a==0 && o.b==0,"Expected displacement."); break;
                    case "rotate": Require(o.a!=0 && Math.Abs(o.a)<360 && o.b==0,"Invalid rotation."); break;
                    case "scale": Require(o.a>0 && o.a<=1000 && o.a!=1 && o.b==0,"Invalid scale."); break;
                    case "arc":
                        Require(o.a>0 && o.b>=0 && o.b<360 && o.args[0]>=0 && o.args[0]<=360 &&
                            o.b!=o.args[0] && o.args[0]-o.b!=360,"Invalid arc angles or radius."); break;
                    case "dim":
                        Require(o.args[0]!=0 && (o.x!=o.a || o.y!=o.b),"Invalid dimension or offset."); break;
                    case "hatch":
                        Require(o.x!=o.a && o.y!=o.b && o.args[0]>0 && o.args[0]<=Math.Abs(o.x-o.a)+Math.Abs(o.y-o.b) &&
                            (Math.Abs(o.x-o.a)+Math.Abs(o.y-o.b))/o.args[0]<=200,"Invalid hatch or too many strokes."); break;
                    case "polyline": case "closed":
                        Require((o.kind!="closed" || o.args.Length>=2) && o.Flat().All(l=>l.x!=l.a || l.y!=l.b),"Repeated or missing vertex."); break;
                    case "circle": Require(o.a>0 && o.b==0,"Invalid radius."); break;
                    case "text": Require(o.a>0 && o.b==0 && o.text.Trim().Length>0,"Invalid label or height."); break;
                    case "line": Require(o.x!=o.a || o.y!=o.b,"Zero length line."); break;
                    case "rect": Require(o.x!=o.a && o.y!=o.b,"Zero area rectangle."); break;
                    default: throw new FormatException("Unknown operation.");
                }
                p.ops.Add(o);
            }
            Require(!p.ops.Any(o=>o.IsEdit()) || (p.ops.Count==1 && p.ops[0].layer=="0"),"Use one isolated selection operation on layer 0.");
            Require(p.ops.SelectMany(o=>o.Flat()).Take(2001).Count()<=2000,"Plan exceeds 2000 primitives.");
            return p;
        }
        public static Plan Local(string input) {
            var plan=new Plan { message="Offline preview · drawing units",ops=new List<Op>() };
            foreach(var row in input.Split(new[]{'\n',';'},StringSplitOptions.RemoveEmptyEntries)) {
                if (row.Trim()=="") continue;
                var t=Regex.Split(row.Trim(),@"\s+");
                string k=t[0].ToLowerInvariant();
                if(k=="مستطيل") k="rect";
                if(k=="دائرة") k="circle";
                if(k=="خط") k="line";
                if(k=="نص") k="text";
                var aliases=new Dictionary<string,string>{{"قوس","arc"},{"بعد","dim"},{"تهشير","hatch"},{"نقل","move"},{"نسخ","copy"},{"تدوير","rotate"},{"تحجيم","scale"},{"مغلق","closed"},{"مسار","polyline"}};
                if(aliases.ContainsKey(k)) k=aliases[k];
                Func<int,double> read=i=>double.Parse(t[i],NumberStyles.Float,CultureInfo.InvariantCulture);
                bool shift=k=="move" || k=="copy";
                if(shift || k=="rotate" || k=="scale") {
                    Require(t.Length==(shift ? 3 : 4),"Use move/copy dx dy, rotate x y degrees or scale x y factor.");
                    plan.ops.Add(new Op {kind=k,layer="0",text="",x=read(1),y=read(2),a=shift ? 0 : read(3)});
                    continue;
                }
                bool path=k=="closed" || k=="polyline";
                int n=path ? t.Length-(t.Length%2==0 ? 1 : 0) : k=="circle" ? 4 : k=="arc" || k=="hatch" || k=="dim" ? 6 : 5;
                Require(!path || n>=5,"Missing vertices.");
                Require(k=="text" ? t.Length>=5 : t.Length==n || t.Length==n+1,
                    "Examples: rect 0 0 5000 4000 WALLS  /  circle 2500 2000 300  /  text 100 100 80 Room A");
                plan.ops.Add(new Op {kind=k,layer=k!="text" && t.Length>n ? t[n] : "0", x=read(1),y=read(2),a=read(3),
                    args=n>5 ? Enumerable.Range(5,n-5).Select(read).ToArray() : new double[0],
                    b=k=="text"||k=="circle" ? 0 : read(4), text=k=="text" ? string.Join(" ",t.Skip(4)) : ""});
            }
            Require(plan.ops.Count>0,"Enter a drawing command.");
            return Parse(plan.Encode());
        }
    }
}
