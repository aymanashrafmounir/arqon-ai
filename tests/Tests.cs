using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Text;
using System.Windows.Forms;
using System.Threading;
using ArqonAI;

public class FakeHost {
    public FakeHost ActiveDocument;
    public FakeHost() { ActiveDocument=this; }
    public FakeHost GetAcadState(){return this;}
    public bool IsQuiescent=true, ReadOnly=false, Lock=false, Freeze=false, LayerOn=true, fail=false;
    public string FullName="Demo.dwg", Caption="Fake", Name="0", Layer;
    public FakeHost Layers {get{return this;}}
    public FakeHost ActiveLayer {get{return this;}}
    public FakeHost ModelSpace {get{return this;}}
    public object GetVariable(string name){return name=="DWGTITLED" ? 0 : name=="INSUNITS" ? 4 : 1;}
    public int Count=1, writes=0, marks=0;
    public string Version="fake";
    public bool simulate;
    public object[] results;
    public object Item(int i){return results==null ? (object)this : results[i];}
    public void Add(string s){}
    public void StartUndoMark(){marks++;}
    public void EndUndoMark(){
        marks--;
        if(!simulate)return;
        var edge=new {ObjectName="AcDbLine",Length=5000d};
        var side=new {ObjectName="AcDbLine",Length=4000d};
        results=new object[]{edge,side,edge,side,
            new {ObjectName="AcDbCircle",Center=new[]{2500d,2000d,0d},Radius=300d},
            new {ObjectName="AcDbArc",Center=new[]{0d,0d,0d},Radius=900d,TotalAngle=Math.PI/2},
            new {ObjectName="AcDbText",TextString="Arqon",Height=120d},
            new {ObjectName="AcDbPolyline",Closed=true,Area=3200d},
            new {ObjectName="AcDbAlignedDimension",Measurement=5000d}};
        Count=results.Length;
    }
    public void Regen(int mode) {}
    public int ObjectID=1, OwnerID=1;
    public string Handle="12A",ObjectName="AcDbLine";
    public bool Closed;
    public double Elevation;
    public FakeHost PickfirstSelectionSet {get{return this;}}
    public FakeHost AddLightWeightPolyline(double[] points){writes++;return this;}
    public FakeHost AddDimAligned(double[] p,double[] q,double[] r){writes++;return this;}
    public FakeHost AddArc(double[] p,double r,double start,double end){writes++;return this;}
    public void Move(double[] from,double[] to){writes++;}
    public FakeHost Copy(){return this;}
    public void Rotate(double[] p,double angle){writes++;}
    public void ScaleEntity(double[] p,double factor){writes++;}
    public FakeHost AddLine(double[] p,double[] q){writes++;return this;}
    public FakeHost AddCircle(double[] p,double r){if(fail) throw new Exception(); writes++;return this;}
    public FakeHost AddText(string text,double[] p,double height){writes++;return this;}
}
class Tests {
    static int count;
    static void Check(bool ok,string reason){ if(!ok) throw new Exception(reason);count++; }
    static void Reject(Action a,string reason){
        try{a();}catch(Exception ex){Check(ex.Message.Contains(reason),ex.Message);return;}
        throw new Exception("Should have rejected "+reason);
    }
    static Control Find(Control root,string label) {
        if(root.Text==label) return root;
        foreach(Control c in root.Controls){var match=Find(c,label);if(match!=null)return match;}
        return null;
    }
    [STAThread] static int Main(string[] args) {
        try {
            var p=Plan.Local("مستطيل 0 0 5000 4000 WALLS\ncircle 2500 2000 300\ntext 200 200 120 Studio");
            Check(p.ops.Count==3,"Plan");
            Check(p.ops[0].Entities().Count()==4,"Rectangle");
            Check(Plan.Parse(p.Encode()).Encode()==p.Encode(),"Round trip");
            Check(Plan.Local("خط -1.25 0 1 2").ops[0].x==-1.25,"Decimal");
            Reject(()=>Plan.Local("circle 0 0 -2"),"radius");
            Reject(()=>Plan.Local("rect 0 0 0 100"),"area");
            Reject(()=>Plan.Local("line 0 0 0 0"),"length");
            Reject(()=>Plan.Local("line 0 0 1 2 x/y"),"layer");
            Reject(()=>Plan.Local("line 0 0 1 200000000"),"finite");
            Reject(()=>Plan.Local("text 0 0 20 %<field>"),"label");
            Reject(()=>Plan.Parse(p.Encode().Replace("circle","erase")),"Unknown");
            Reject(()=>Plan.Parse(p.Encode().Replace("\"ops\"","\"script\"")),"fields");
            Reject(()=>Plan.Parse(p.Encode().Replace("Studio","A\\nB")),"label");
            Reject(()=>Plan.Local(string.Join("\n",Enumerable.Repeat("circle 0 0 5",251))),"250");
            var host=new FakeHost();
            Check(!Cad.Write(p,host,msg=>false) && host.writes==0,"Cancel");
            Reject(()=>Cad.Write(p,host,msg=>{host.ActiveDocument=new FakeHost();return true;}),"changed");
            host.ActiveDocument=host;host.Lock=true;
            Reject(()=>Cad.Write(p,host,msg=>true),"locked");
            host.Lock=false;host.ReadOnly=true;
            Reject(()=>Cad.Write(p,host,msg=>true),"writable");
            host.ReadOnly=false;
            Check(Cad.Write(p,host,msg=>true) && host.writes==6 && host.marks==0,"Write");
            host.fail=true;
            Reject(()=>Cad.Write(p,host,msg=>true),"partial");
            Check(host.marks==0,"End mark on error");
            host=new FakeHost {Layer="0"};
            var advanced=Plan.Local("closed 0 0 100 0 100 100 0 100 WALLS;arc 50 50 15 350 90;dim 0 0 100 0 -10;hatch 0 0 20 20 10");
            Check(Cad.Write(advanced,host,msg=>true) && host.Closed && host.writes==7,"Advanced COM creation");
            Check(advanced.ops[2].Label()[1]==-10,"Dimension side");
            Check(advanced.ops[1].Flat().Count()==20,"Arc wrap");
            Check(advanced.ops[3].Flat().Count()==4,"Hatch count");
            File.WriteAllText("build/advanced.dxf",Cad.Dxf(advanced),Encoding.ASCII);
            File.WriteAllText("build/advanced.arq",Cad.BridgeData(advanced),Encoding.ASCII);
            Cad.SaveCompanion("build/Arqon.lsp");
            Check(File.ReadAllText("build/Arqon.lsp")==File.ReadAllText("autocad/Arqon.lsp"),"Packaged bridge");
            Check(Cad.BridgeData(advanced).StartsWith("ARQON1\r\n13\r\n"),"Bridge data");
            Check(Cad.Script(Plan.Local("line 0 0 100 100")).Contains("_non\r\n*100,100,0"),"Script coordinates");
            Reject(()=>Cad.Script(Plan.Local("text 0 0 10 arbitrary")),"geometry only");
            Reject(()=>Plan.Local("polyline 0 0 0 0"),"vertex");
            Reject(()=>Plan.Local("closed 0 0 1 2"),"vertex");
            Reject(()=>Plan.Local("hatch 0 0 1000 1000 1"),"strokes");
            Reject(()=>Plan.Local("arc 0 0 20 30 30"),"angle");
            Reject(()=>Plan.Local("dim 0 0 10 10 0"),"offset");
            Reject(()=>Plan.Local("move 1 2;circle 0 0 10"),"isolated");
            Reject(()=>Plan.Local("scale 1 2 -3"),"scale");
            Reject(()=>Cad.Dxf(Plan.Local("move 1 2")),"live");
            Reject(()=>Cad.BridgeData(Plan.Local("نسخ 1 2")),"live");
            foreach(string cmd in new[]{"move 1 2","copy 1 2","rotate 0 0 90","scale 0 0 2"})
                Check(Cad.Write(Plan.Local(cmd),host,msg=>true),"Selection "+cmd);
            Check(host.writes==11,"Four edits");
            Reject(()=>Cad.Write(Plan.Local("move 1 2"),host,msg=>{host.Handle="9";return true;}),"Selection changed");
            host.ObjectName="AcDbProxyEntity";
            Reject(()=>Cad.Write(Plan.Local("move 1 2"),host,msg=>true),"Unsupported");
            Check(host.writes==11 && host.marks==0,"No unintended writes");
            Reject(()=>Cad.Smoke(host,"simulated",msg=>true),"empty Model Space");
            host.Count=0;
            Check(Cad.Smoke(host,"simulated",msg=>false).Contains("cancelled") && host.writes==11,"Test cancelled");
            host=new FakeHost {Count=0,simulate=true};
            Check(Cad.Smoke(host,"simulated",msg=>true).StartsWith("PASS") && host.writes==9,"Test readback");
            Check(Cad.Smoke(new FakeHost{Count=0},"simulated",msg=>true).StartsWith("CHECK FAILED"),"Missing test geometry");
            File.WriteAllText("build/example.dxf",Cad.Dxf(p),Encoding.ASCII);
            File.WriteAllText("build/arabic.dxf",Cad.Dxf(Plan.Local("نص 10 10 20 غرفة")),Encoding.ASCII);
            if(args.Contains("--live")) {
                var plan=Connect.Ask(Connect.Prompt("ارسم مستطيل من 0,0 إلى 5000,4000 ودائرة في المنتصف نصف قطرها 300","",""),null,CancellationToken.None);
                Check(plan.ops.Any(o=>o.kind=="circle" && o.x==2500 && o.y==2000 && o.a==300),"Live account");
                File.WriteAllText("build/live.dxf",Cad.Dxf(plan),Encoding.ASCII);
            }
            Application.EnableVisualStyles();
            string dir=Directory.CreateDirectory(Path.Combine("build",Guid.NewGuid().ToString())).FullName;
            using(var form=new Desktop(dir)){
                form.Show(); Application.DoEvents();
                var mode=(ComboBox)Find(form,"ChatGPT  /  Codex");
                mode.SelectedIndex=1;
                ((Button)Find(form,"Example")).PerformClick();
                ((Button)Find(form,"Generate preview")).PerformClick();
                Check(Find(form,"Export DXF").Enabled,"Ready to export");
                Check(Find(form,"Plan history").Enabled,"History");
                using(var bitmap=new Bitmap(form.Width,form.Height)){
                    form.DrawToBitmap(bitmap,new Rectangle(0,0,form.Width,form.Height));
                    bitmap.Save("build/preview.png");
                }
                mode.SelectedIndex=0;
                Check(!Find(form,"Export DXF").Enabled,"Stale preview");
                form.Close();
            }
            using(var form=new Desktop(dir)){
                form.Show();Application.DoEvents();
                Check(!Find(form,"Export DXF").Enabled,"Stale preview stays cleared");
                ((Button)Find(form,"Last plan")).PerformClick();
                Check(Find(form,"Export DXF").Enabled,"Restored project");
                form.Close();
            }
            Console.WriteLine("Passed "+count+" checks.");return 0;
        } catch(Exception ex){Console.WriteLine(ex);return 1;}
    }
}
