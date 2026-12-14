using System;
using System.Drawing;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Speech.Synthesis;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.VisualBasic;

namespace CadAI {
    public sealed class Project {
        public string notes="", request="", last="";
        public int mode;
        public bool reviewed;
    }

    public sealed class Desktop : Form {
        const string Sample="rect 0 0 5000 4000 WALLS\r\ncircle 2500 2000 300 FITTINGS\r\ntext 200 200 120 Studio";
        const string Example="ارسم مستطيل من 0,0 إلى 5000,4000 ودائرة في المنتصف نصف قطرها 300";
        readonly Color ink=Color.FromArgb(24,44,62), teal=Color.FromArgb(0,108,102);
        readonly ComboBox projects=Choice(), mode=Choice(), versions=Choice();
        readonly TextBox notes=Box(), request=Box(), reply=Box(), details=Box();
        readonly CheckBox useLast=new CheckBox { Text="Include previous plan", Dock=DockStyle.Fill };
        readonly Viewport view=new Viewport { Dock=DockStyle.Fill };
        readonly Label status=new Label { Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleLeft,AutoEllipsis=true };
        readonly Button generate,saveDxf,apply,attach,restore,stop,copy,paste,example,create,login;
        readonly string folder;
        string projectPath, image="";
        int page=1;
        Project project;
        Plan preview;
        CancellationTokenSource job;
        SpeechSynthesizer speaker;
        bool loading;
        static ComboBox Choice() { return new ComboBox { Dock=DockStyle.Fill,DropDownStyle=ComboBoxStyle.DropDownList }; }
        static TextBox Box() { return new TextBox { Dock=DockStyle.Fill,Multiline=true,ScrollBars=ScrollBars.Vertical,
            BorderStyle=BorderStyle.FixedSingle,BackColor=Color.White,MaxLength=4000 }; }
        Label Caption(string title) {
            return new Label { Text=title, Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleLeft,
                Font=new Font("Segoe UI",9,FontStyle.Bold),ForeColor=ink };
        }
        Button Btn(string title,Action click,bool primary=false) {
            var b=new Button { Text=title, Dock=DockStyle.Fill, FlatStyle=FlatStyle.Flat, Cursor=Cursors.Hand,
                BackColor=primary ? teal : Color.FromArgb(225,233,239), ForeColor=primary ? Color.White : ink,
                AutoEllipsis=true,UseMnemonic=false };
            b.FlatAppearance.BorderSize=0;
            if(primary) b.EnabledChanged+=(s,e)=>b.BackColor=b.Enabled ? teal : Color.FromArgb(225,233,239);
            b.Click+=(s,e)=>Guard(click);
            return b;
        }
        void Guard(Action action) { try {action();} catch(Exception ex) { Error(ex.Message); } }
        void Error(string text) { MessageBox.Show(this,text,"CadAI",MessageBoxButtons.OK,MessageBoxIcon.Warning); }
        static TableLayoutPanel Rows(params int[] heights) {
            var t=new TableLayoutPanel { Dock=DockStyle.Fill,ColumnCount=1,RowCount=heights.Length,Margin=Padding.Empty };
            t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            foreach(int h in heights) t.RowStyles.Add(h<0 ? new RowStyle(SizeType.Percent,-h) : new RowStyle(SizeType.Absolute,h));
            return t;
        }
        static TableLayoutPanel Across(params Control[] children) {
            var t=new TableLayoutPanel {Dock=DockStyle.Fill,ColumnCount=children.Length,RowCount=1,Margin=Padding.Empty};
            t.RowStyles.Add(new RowStyle(SizeType.Percent,100));
            foreach(var child in children) {
                t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100f/children.Length));
                t.Controls.Add(child);
            }
            return t;
        }

        public Desktop(string directory=null) {
            folder=directory ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"CadAI","Projects");
            Directory.CreateDirectory(folder);
            Text="CadAI    /    Drafting studio     0.1";
            StartPosition=FormStartPosition.CenterScreen;
            BackColor=Color.FromArgb(245,248,250); ForeColor=ink;
            Font=new Font("Segoe UI",10);
            AutoScaleMode=AutoScaleMode.None;
            ClientSize=new Size(1160,760);
            MinimumSize=new Size(980,685);
            Padding=new Padding(18,10,18,10);
            var root=Rows(54,-100,32);
            Controls.Add(root);
            var title=Caption("CadAI   /   Studio");
            title.Font=new Font("Segoe UI",15,FontStyle.Bold);
            root.Controls.Add(Across(title,projects,create=Btn("+  New project",NewProject),login=Btn("Sign in with ChatGPT",SignIn)));
            var left=Rows(30,36,30,-32,30,-68,36,32,45,39);
            var right=Rows(30,-100,73,80,36,45);
            var body=Across(left,right);
            body.ColumnStyles[0].Width=38; body.ColumnStyles[1].Width=62;
            left.Padding=new Padding(0,0,16,0);
            root.Controls.Add(body); root.Controls.Add(status);
            mode.Items.AddRange(new[]{"ChatGPT  /  Codex","Offline  /  numeric commands"});
            mode.SelectedIndex=0;
            left.Controls.Add(Caption("01     CONNECTION"));
            left.Controls.Add(mode);
            left.Controls.Add(Caption("02     PROJECT NOTES    /    optional"));
            left.Controls.Add(notes);
            left.Controls.Add(Caption("03     DRAWING REQUEST    /    Ctrl + Enter"));
            left.Controls.Add(request);
            left.Controls.Add(Across(example=Btn("Example",ExampleRequest),attach=Btn("+  Image / PDF",ImageFile),restore=Btn("Last plan",Restore)));
            left.Controls.Add(useLast);
            left.Controls.Add(Across(generate=Btn("Generate preview",async ()=>await Generate(),true),stop=Btn("Stop",()=>{if(job!=null)job.Cancel();})));
            left.Controls.Add(Across(copy=Btn("Copy prompt",CopyPrompt),paste=Btn("Paste JSON",()=>{Clear();ShowPlan(Plan.Parse(Clipboard.GetText()),true);})));
            right.Controls.Add(Caption("04     MODEL SPACE    /    review before applying"));
            right.Controls.Add(view);
            reply.ReadOnly=details.ReadOnly=true;
            details.WordWrap=false; details.ScrollBars=ScrollBars.Both; details.Font=new Font("Consolas",10);
            right.Controls.Add(reply);
            right.Controls.Add(details);
            right.Controls.Add(Across(versions,Btn("Refresh AutoCAD",RefreshCad),Btn("Read aloud",Speak)));
            right.Controls.Add(Across(saveDxf=Btn("Export DXF",Export),apply=Btn("Add to AutoCAD…",Apply,true)));
            projects.SelectedIndexChanged+=(s,e)=>Guard(LoadProject);
            mode.SelectedIndexChanged+=(s,e)=>{
                image="";attach.Text="+  Image / PDF"; Clear(); Hint();
                if(request.Text==Example || request.Text==Sample) ExampleRequest();
            };
            request.TextChanged+=Changed; notes.TextChanged+=Changed;
            useLast.CheckedChanged+=Changed;
            request.KeyDown+=(s,e)=>{if(e.Control && e.KeyCode==Keys.Enter) {e.SuppressKeyPress=true; generate.PerformClick();}};
            FormClosing+=(s,e)=>{
                if(job!=null) job.Cancel();
                try { SaveProject(); } catch(Exception ex) {Error(ex.Message);e.Cancel=true;}
            };
            FormClosed+=(s,e)=>{ if(speaker!=null) speaker.Dispose(); };
            foreach(var file in Directory.GetFiles(folder,"*.json").OrderByDescending(File.GetLastWriteTimeUtc))
                projects.Items.Add(Path.GetFileNameWithoutExtension(file));
            if(projects.Items.Count==0) projects.Items.Add("Studio");
            projects.SelectedIndex=0;
            Guard(RefreshCad);
            Hint();
            if(directory==null && mode.SelectedIndex==0) Shown+=async (s,e)=>{
                try {
                    bool ready=await Task.Run(()=>Connect.SignedIn());
                    if(!IsDisposed && ready) login.Text="ChatGPT connected";
                } catch(Exception) { /* Sign in reports installation errors on demand. */ }
            };
        }
        void Hint() {
            status.Text=mode.SelectedIndex==0 ? "Uses ChatGPT allowance. Sends request, notes, selected image or PDF page and optional previous plan. No DWG upload."
                : "Offline   /   One per line:  rect x y x2 y2   •   line x y x2 y2   •   circle x y radius   •   text x y height label";
        }
        void Changed(object sender,EventArgs e) { if(!loading) Clear(); }
        void Clear() { preview=null; view.Drawing=null; reply.Clear();details.Clear(); Buttons(); }
        void Buttons() {
            bool free=job==null;
            foreach(var control in new Control[]{projects,mode,notes,request,generate,copy,paste,example,create,login}) control.Enabled=free;
            copy.Enabled=free && mode.SelectedIndex==0;
            generate.Enabled=free && project!=null;
            paste.Enabled=free && project!=null;
            attach.Enabled=free && mode.SelectedIndex==0;
            stop.Enabled=!free;
            restore.Enabled=free && project!=null && !string.IsNullOrEmpty(project.last);
            useLast.Enabled=restore.Enabled && mode.SelectedIndex==0;
            saveDxf.Enabled=free && preview!=null && preview.ops.Count>0;
            apply.Enabled=saveDxf.Enabled && versions.Enabled && versions.SelectedIndex>=0;
        }
        void NewProject() {
            string name=Interaction.InputBox("New project name","CadAI").Trim();
            if(name=="") return;
            if(!Regex.IsMatch(name,@"\A[\p{L}\p{N} _-]{1,60}\z") || Regex.IsMatch(name,@"^(COM\d|LPT\d|CON|PRN|AUX|NUL)$",RegexOptions.IgnoreCase)
                || projects.FindStringExact(name)>=0) throw new Exception("Choose a unique name using letters, numbers, spaces, _ or -.");
            projects.SelectedIndex=projects.Items.Add(name);
        }
        void SaveProject() {
            if(project==null || projectPath==null) return;
            project.notes=notes.Text; project.request=request.Text;
            project.mode=mode.SelectedIndex;
            project.reviewed=preview!=null && preview.ops.Count>0 && preview.Encode()==project.last;
            string temp=projectPath+".tmp";
            File.WriteAllText(temp,Plan.Json.Serialize(project));
            if(File.Exists(projectPath)) File.Replace(temp,projectPath,null);
            else File.Move(temp,projectPath);
        }
        void LoadProject() {
            SaveProject();
            loading=true;
            try {
                projectPath=Path.Combine(folder,projects.Text+".json");
                project=null; Clear();
                request.Clear();notes.Clear();image="";attach.Text="+  Image / PDF";useLast.Checked=false;
                project=File.Exists(projectPath) ? Plan.Json.Deserialize<Project>(File.ReadAllText(projectPath)) : new Project();
                if(project==null) throw new Exception("Invalid project.");
                mode.SelectedIndex=project.mode==1 ? 1 : 0;
                request.Text=project.request;notes.Text=project.notes;
                if(project.reviewed && !string.IsNullOrEmpty(project.last)) Restore();
                else if(request.Text=="") ExampleRequest();
                Hint();
            } finally { loading=false; Buttons(); }
        }
        void ExampleRequest() { request.Text=mode.SelectedIndex==0 ? Example : Sample; }
        void Restore() {
            ShowPlan(Plan.Parse(project.last),false);
            status.Text="Restored the last saved geometry. Check the measurements before applying.";
        }
        void ShowPlan(Plan p,bool save) {
            preview=p; view.Drawing=p;
            reply.Text=p.message;
            details.Lines=p.ops.Select(o=>o.ToString()).ToArray();
            if(save && p.ops.Count>0) {project.last=p.Encode(); SaveProject();}
            Buttons();
        }
        string Prompt() { return Connect.Prompt(request.Text,notes.Text,useLast.Checked ? project.last : ""); }
        void CopyPrompt() {
            Clipboard.SetText(Prompt());
            Process.Start(new System.Diagnostics.ProcessStartInfo("https://chatgpt.com/"){ UseShellExecute=true });
            status.Text="Prompt copied. Paste it into ChatGPT, copy the JSON reply, then choose Paste JSON. Images are not copied.";
        }
        void ImageFile() {
            if(image!="") { image="";attach.Text="+  Image / PDF";Clear();Hint();return; }
            using(var d=new OpenFileDialog {Filter="Image or PDF|*.png;*.jpg;*.jpeg;*.pdf"}) {
                if(d.ShowDialog()!=DialogResult.OK) return;
                bool pdf=Path.GetExtension(d.FileName).ToLowerInvariant()==".pdf";
                if(pdf){
                    string choice=Interaction.InputBox("Which page should be rendered and sent?","PDF page","1");
                    if(choice=="") return;
                    if(!int.TryParse(choice,out page) || page<1) throw new Exception("Invalid page number.");
                }
                image=d.FileName; attach.Text=pdf ? "Remove p. "+page : "Remove image"; Clear();
                status.Text="Will send "+(pdf ? "page "+page : "image")+" with request: "+Path.GetFileName(image);
            }
        }
        async Task Generate() {
            if(job!=null) return;
            Clear();
            try {
                if(string.IsNullOrWhiteSpace(request.Text)) throw new Exception("Write a request first.");
                if(mode.SelectedIndex==1) { ShowPlan(Plan.Local(request.Text),true);return; }
                string prompt=Prompt(), file=image;
                job=new CancellationTokenSource(); Buttons();
                var token=job.Token;
                status.Text="Preparing geometry with Codex…";
                var p=await Task.Run(()=>Connect.Ask(prompt,file,token,page));
                if(!IsDisposed && !token.IsCancellationRequested) {
                    login.Text="ChatGPT connected";
                    ShowPlan(p,true);
                }
            } catch(OperationCanceledException) {} catch(Exception ex) { if(!IsDisposed) Error(ex.Message); }
            finally {
                if(job!=null) job.Dispose();
                job=null;
                if(!IsDisposed) {
                    Buttons(); Hint();
                    if(image!="") status.Text="Attachment remains selected for the next request: "+Path.GetFileName(image);
                }
            }
        }
        void SignIn() {
            if(Connect.SignedIn()) {status.Text="Connected via ChatGPT. Ready to generate.";return;}
            Connect.Login();status.Text="Finish sign-in in your browser, then generate.";
        }
        void RefreshCad() {
            versions.Items.Clear(); versions.Items.AddRange(Cad.Versions());
            if(versions.Items.Count>0) versions.SelectedIndex=0;
            else { versions.Items.Add("No host · use DXF"); versions.SelectedIndex=0; }
            versions.Enabled=versions.Text.StartsWith("AutoCAD.");
            Buttons();
        }
        void Export() {
            using(var dialog=new SaveFileDialog {Filter="Drawing Exchange Format|*.dxf",FileName=projects.Text+".dxf"}) {
                if(dialog.ShowDialog()!=DialogResult.OK) return;
                File.WriteAllText(dialog.FileName,Cad.Dxf(preview),Encoding.ASCII);
                status.Text="Saved   /   "+dialog.FileName;
            }
        }
        void Apply() {
            if(Cad.Apply(preview,versions.Text,text=>MessageBox.Show(this,text,"Confirm target   /   experimental",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)==DialogResult.Yes))
                status.Text="Added geometry. Inspect the drawing before saving.";
        }
        void Speak() {
            if(speaker==null) speaker=new SpeechSynthesizer();
            speaker.SpeakAsyncCancelAll();
            if(reply.Text.Length>0) speaker.SpeakAsync(reply.Text);
        }
    }
    static class Program {
        [STAThread] public static void Main() {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new Desktop());
        }
    }
}
