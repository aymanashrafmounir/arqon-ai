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

namespace ArqonAI {
    public sealed class Revision {
        public string request,plan,when;
        public int mode;
        public override string ToString(){return when+"    "+request.Replace("\r"," ").Replace("\n"," ");}
    }
    public sealed class Project {
        public string notes="", request="", last="";
        public int mode;
        public bool reviewed;
        public System.Collections.Generic.List<Revision> history=new System.Collections.Generic.List<Revision>();
    }

    public sealed partial class Desktop : Form {
        const string Sample="closed 0 0 5000 0 5000 4000 0 4000 WALLS\r\nline 3200 0 3200 2250 WALLS\r\nline 3200 3150 3200 4000 WALLS\r\narc 3200 2250 900 0 90 DOOR\r\nline 3200 2250 4100 2250 DOOR\r\ncircle 1550 1950 580 TABLE\r\nrect 3420 200 4800 950 DESK\r\ndim 0 0 5000 0 -450 DIM\r\ntext 850 3200 150 Studio";
        const string Example="ارسم مستطيل من 0,0 إلى 5000,4000 ودائرة في المنتصف نصف قطرها 300";
        readonly Color ink=Color.FromArgb(16,17,25), blue=Color.FromArgb(0,83,216);
        readonly ComboBox projects=Choice(), mode=Choice(), versions=Choice();
        readonly TextBox notes=Box(), request=Box(), reply=Box(), details=Box();
        readonly CheckBox useLast=new CheckBox { Text="Include previous plan", Dock=DockStyle.Fill };
        readonly Viewport view=new Viewport { Dock=DockStyle.Fill };
        readonly Label status=new Label { Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleLeft,AutoEllipsis=true };
        readonly Button generate,saveDxf,apply,attach,restore,stop,copy,paste,example,create,login,portable,history,manage,refresh;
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
                BackColor=primary ? blue : Color.FromArgb(234,240,255), ForeColor=primary ? Color.White : Color.FromArgb(16,53,137),
                AutoEllipsis=true,UseMnemonic=false };
            b.FlatAppearance.BorderSize=0;
            if(primary) b.EnabledChanged+=(s,e)=>b.BackColor=b.Enabled ? blue : Color.FromArgb(230,234,245);
            b.Click+=(s,e)=>Guard(click);
            return b;
        }
        void Guard(Action action) { try {action();} catch(Exception ex) { Error(ex.Message); } }
        void Error(string text) { MessageBox.Show(this,text,"Arqon AI",MessageBoxButtons.OK,MessageBoxIcon.Warning); }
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
            folder=directory ?? ProjectFolder();
            Directory.CreateDirectory(folder);
            Text="Arqon AI    /    Arc assistant     0.2";
            Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            StartPosition=FormStartPosition.CenterScreen;
            BackColor=Color.White; ForeColor=ink;
            Font=new Font("Segoe UI",10);
            AutoScaleMode=AutoScaleMode.None;
            ClientSize=new Size(1210,790);
            MinimumSize=new Size(1000,670);
            Padding=new Padding(18,10,18,10);
            var root=Rows(74,-100,32);
            Controls.Add(root);
            var title=new PictureBox{Dock=DockStyle.Fill,SizeMode=PictureBoxSizeMode.Zoom,AccessibleName="Arqon AI",Margin=new Padding(0,5,24,8)};
            using(var stream=typeof(Desktop).Assembly.GetManifestResourceStream("arqon.png"))
            using(var logo=Image.FromStream(stream)) title.Image=new Bitmap(logo);
            var head=Across(title,projects,create=Btn("+ New project",NewProject),manage=Btn("Project options",ProjectMenu),login=Btn("Sign in with ChatGPT",SignIn));
            foreach(Control c in head.Controls) if(c!=title) c.Margin=new Padding(5,19,5,c==projects ? 4 : 18);
            head.ColumnStyles[0].Width=24;head.ColumnStyles[1].Width=22;head.ColumnStyles[2].Width=16;head.ColumnStyles[3].Width=16;head.ColumnStyles[4].Width=22;
            root.Controls.Add(head);
            var left=Rows(30,36,30,-32,30,-68,36,36,45,39);
            var right=Rows(30,-100,62,88,38,46);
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
            var inputHead=Across(Caption("03     DRAWING REQUEST"),mic=Btn("Mic   /   Ctrl+Space",Dictate));
            inputHead.ColumnStyles[0].Width=55; inputHead.ColumnStyles[1].Width=45;
            mic.Font=new Font("Segoe UI",8.5f);
            left.Controls.Add(inputHead);
            left.Controls.Add(request);
            left.Controls.Add(Across(example=Btn("Example",ExampleRequest),attach=Btn("+  Image / PDF",ImageFile),restore=Btn("Last plan",Restore)));
            left.Controls.Add(Across(useLast,history=Btn("Plan history",History)));
            left.Controls.Add(Across(generate=Btn("Generate preview",async ()=>await Generate(),true),stop=Btn("Stop",()=>{if(job!=null)job.Cancel();})));
            left.Controls.Add(Across(copy=Btn("Copy prompt",CopyPrompt),paste=Btn("Paste JSON",()=>{Clear();ShowPlan(Plan.Parse(Clipboard.GetText()),true);})));
            right.Controls.Add(Caption("04     MODEL SPACE     /     Preview"));
            right.Controls.Add(view);
            reply.ReadOnly=details.ReadOnly=true;
            details.WordWrap=false; details.ScrollBars=ScrollBars.Both; details.Font=new Font("Consolas",10);
            right.Controls.Add(reply);
            right.Controls.Add(details);
            var hostRow=Across(versions,refresh=Btn("Refresh AutoCAD",RefreshCad),Btn("Inspect",InspectHost),Btn("Read aloud",Speak));
            hostRow.ColumnStyles[0].Width=42;hostRow.ColumnStyles[1].Width=24;hostRow.ColumnStyles[2].Width=15;hostRow.ColumnStyles[3].Width=19;
            versions.DropDownWidth=570;
            right.Controls.Add(hostRow);
            right.Controls.Add(Across(saveDxf=Btn("Export DXF",Export),portable=Btn("AutoLISP / Script",PortableMenu),apply=Btn("Run in AutoCAD…",Apply,true)));
            versions.SelectedIndexChanged+=(s,e)=>Buttons();
            EnableDrop();
            projects.SelectedIndexChanged+=(s,e)=>{if(projects.SelectedIndex>=0) Guard(LoadProject);};
            mode.SelectedIndexChanged+=(s,e)=>{
                ForgetImage(); Clear(); Hint();
                if(request.Text==Example || request.Text==Sample) ExampleRequest();
            };
            request.TextChanged+=Changed; notes.TextChanged+=Changed;
            useLast.CheckedChanged+=Changed;
            request.KeyDown+=(s,e)=>{
                if(e.Control && e.KeyCode==Keys.Enter) {e.SuppressKeyPress=true; generate.PerformClick();}
                if(e.Control && e.KeyCode==Keys.Space) {e.SuppressKeyPress=true; mic.PerformClick();}
                if(e.Control && e.KeyCode==Keys.V && attach.Enabled && Clipboard.ContainsImage()) {
                    e.SuppressKeyPress=true;Guard(PasteImage);
                }
            };
            FormClosing+=(s,e)=>{
                if(job!=null) job.Cancel();
                try { SaveProject(); } catch(Exception ex) {Error(ex.Message);e.Cancel=true;}
            };
            FormClosed+=(s,e)=>{ ForgetImage(); if(listener!=null) listener.Dispose(); if(speaker!=null) speaker.Dispose(); };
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
            bool free=job==null && listener==null;
            mic.Enabled=job==null;
            foreach(var control in new Control[]{projects,mode,notes,request,generate,copy,paste,example,create,login,manage,refresh}) control.Enabled=free;
            copy.Enabled=free && mode.SelectedIndex==0;
            generate.Enabled=free && project!=null;
            paste.Enabled=free && project!=null;
            attach.Enabled=free && mode.SelectedIndex==0;
            stop.Enabled=!free;
            restore.Enabled=free && project!=null && !string.IsNullOrEmpty(project.last);
            useLast.Enabled=restore.Enabled && mode.SelectedIndex==0;
            history.Enabled=free && project!=null && project.history.Count>0;
            bool ready=free && preview!=null && preview.ops.Count>0;
            saveDxf.Enabled=ready && !preview.ops[0].IsEdit();
            portable.Enabled=free;
            apply.Enabled=ready && versions.SelectedItem is Host && ((Host)versions.SelectedItem).Online;
            versions.Enabled=free && versions.Items.OfType<Host>().Any();
        }
        void NewProject() {
            string name=Interaction.InputBox("New project name","Arqon AI").Trim();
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
            File.WriteAllText(temp,Storage().Serialize(project));
            if(File.Exists(projectPath)) File.Replace(temp,projectPath,null);
            else File.Move(temp,projectPath);
        }
        void LoadProject() {
            SaveProject();
            loading=true;
            try {
                projectPath=Path.Combine(folder,projects.Text+".json");
                project=null; Clear();
                request.Clear();notes.Clear();ForgetImage();useLast.Checked=false;
                project=File.Exists(projectPath) ? Storage().Deserialize<Project>(File.ReadAllText(projectPath)) : new Project();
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
            if(save && p.ops.Count>0) {
                project.last=p.Encode();
                project.history.Insert(0,new Revision{request=request.Text,plan=project.last,mode=mode.SelectedIndex,when=DateTime.Now.ToString("yyyy-MM-dd  HH:mm")});
                if(project.history.Count>12) project.history.RemoveAt(12);
                SaveProject();
            }
            Buttons();
        }
        string Prompt() { return Connect.Prompt(request.Text,notes.Text,useLast.Checked ? project.last : ""); }
        void CopyPrompt() {
            Clipboard.SetText(Prompt());
            Process.Start(new System.Diagnostics.ProcessStartInfo("https://chatgpt.com/"){ UseShellExecute=true });
            status.Text="Prompt copied. Paste it into ChatGPT, copy the JSON reply, then choose Paste JSON. Images are not copied.";
        }
        void ImageFile() {
            if(image!="") { ForgetImage();Clear();Hint();return; }
            using(var d=new OpenFileDialog {Filter="Image or PDF|*.png;*.jpg;*.jpeg;*.pdf"}) {
                if(d.ShowDialog()!=DialogResult.OK) return;
                SelectAttachment(d.FileName);
            }
        }
        void SelectAttachment(string path) {
                bool pdf=Path.GetExtension(path).ToLowerInvariant()==".pdf";
                if(pdf){
                    string choice=Interaction.InputBox("Which page should be rendered and sent?","PDF page","1");
                    if(choice=="") return;
                    if(!int.TryParse(choice,out page) || page<1) throw new Exception("Invalid page number.");
                }
                ForgetImage(); image=path; attach.Text=pdf ? "Remove p. "+page : "Remove image"; Clear();
                status.Text="Will send "+(pdf ? "page "+page : "image")+" with request: "+Path.GetFileName(image);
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
            versions.Items.Clear();
            var hosts=Cad.Versions().Select(v=>new Host(v)).OrderByDescending(h=>h.Online).ToArray();
            versions.Items.AddRange(hosts);
            if(hosts.Length==0) versions.Items.Add("No COM host  /  AutoLISP or DXF");
            versions.SelectedIndex=0;
            status.Text=hosts.Any(h=>h.Online) ? "Connected. Verify the drawing name before running." : "Open AutoCAD and refresh, or choose AutoLISP / Script.";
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
            if(((Host)versions.SelectedItem).Execute(preview,text=>MessageBox.Show(this,text,"Confirm target   /   experimental",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)==DialogResult.Yes)) {
                status.Text="Applied to AutoCAD. Inspect the drawing before saving.";
                Clear();
            }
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
