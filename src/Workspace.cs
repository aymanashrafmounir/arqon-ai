using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Microsoft.VisualBasic;

namespace ArqonAI {
    public sealed partial class Desktop {
        static JavaScriptSerializer Storage(){return new JavaScriptSerializer { MaxJsonLength=8000000,RecursionLimit=16 };}
        static string ProjectFolder() {
            var root=Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            string path=Path.Combine(root,"ArqonAI","Projects");
            if(!Directory.Exists(path)) {
                Directory.CreateDirectory(path);
                string old=Path.Combine(root,"CadAI","Projects");
                if(Directory.Exists(old)) foreach(string file in Directory.GetFiles(old,"*.json"))
                    File.Copy(file,Path.Combine(path,Path.GetFileName(file)),false);
            }
            return path;
        }
        void EnableDrop() {
            foreach(Control target in new Control[]{this,request,view}) {
                target.AllowDrop=true;
                target.DragEnter+=(s,e)=>{
                    e.Effect=attach.Enabled && e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None;
                };
                target.DragDrop+=(s,e)=>Guard(()=>{
                    if(!attach.Enabled) return;
                    var paths=(string[])e.Data.GetData(DataFormats.FileDrop);
                    if(paths.Length!=1 || !Regex.IsMatch(paths[0],@"\.(png|jpe?g|pdf)$",RegexOptions.IgnoreCase))
                        throw new Exception("Drop one PNG, JPEG or PDF.");
                    SelectAttachment(paths[0]);
                });
            }
        }
        void History() {
            using(var dialog=new Form{Text="Arqon AI   /   Project history",StartPosition=FormStartPosition.CenterParent,
                    ClientSize=new Size(680,400),Font=Font,BackColor=Color.White,Padding=new Padding(12)}) {
                var entries=new ListBox {Dock=DockStyle.Fill,HorizontalScrollbar=true};
                entries.Items.AddRange(project.history.ToArray());
                var review=Box(); review.ReadOnly=true;
                entries.SelectedIndexChanged+=(s,e)=> {
                    var item=(Revision)entries.SelectedItem;
                    review.Text=item.request+"\r\n\r\n"+Plan.Parse(item.plan).message;
                };
                var rows=Rows(-60,-40,44);
                rows.Controls.Add(entries);rows.Controls.Add(review);
                rows.Controls.Add(Btn("Restore request and preview",()=>dialog.DialogResult=DialogResult.OK,true));
                dialog.Controls.Add(rows);entries.SelectedIndex=0;
                if(dialog.ShowDialog(this)!=DialogResult.OK) return;
                var rev=(Revision)entries.SelectedItem;
                var restored=Plan.Parse(rev.plan);
                mode.SelectedIndex=rev.mode;request.Text=rev.request;
                ForgetImage();
                project.last=restored.Encode();
                ShowPlan(restored,false);
                status.Text="Restored from history. Review geometry before running.";
            }
        }
        void MenuItem(ContextMenuStrip menu,string name,Action action,bool enabled=true) {
            menu.Items.Add(name,null,(s,e)=>Guard(action)).Enabled=enabled;
        }
        void ProjectMenu() {
            var menu=new ContextMenuStrip();
            MenuItem(menu,"Rename project",()=>ChangeProject(false));
            MenuItem(menu,"Archive project",()=>ChangeProject(true),projects.Items.Count>1);
            MenuItem(menu,"Open projects folder",()=>System.Diagnostics.Process.Start("explorer.exe","\""+folder+"\""));
            menu.Closed+=(s,e)=>BeginInvoke(new Action(menu.Dispose));
            menu.Show(manage,0,manage.Height);
        }
        void ChangeProject(bool archive) {
            string name=projects.Text;
            if(!archive) {
                name=Interaction.InputBox("New project name","Arqon AI",name).Trim();
                if(name=="" || name==projects.Text) return;
                if(!Regex.IsMatch(name,@"\A[\p{L}\p{N} _-]{1,60}\z") ||
                    Regex.IsMatch(name,@"^(COM\d|LPT\d|CON|PRN|AUX|NUL)$",RegexOptions.IgnoreCase) ||
                    projects.FindStringExact(name)>=0) throw new Exception("Choose a valid unique project name.");
            }
            SaveProject();
            string next=archive ? Path.Combine(Directory.CreateDirectory(Path.Combine(folder,"Archive")).FullName,
                name+"-"+DateTime.UtcNow.Ticks+".json") : Path.Combine(folder,name+".json");
            File.Move(projectPath,next);
            project=null;projectPath=null;
            int index=projects.SelectedIndex;
            projects.SelectedIndex=-1;
            projects.Items.RemoveAt(index);
            projects.SelectedIndex=archive ? 0 : projects.Items.Add(name);
        }
        void PortableMenu() {
            var menu=new ContextMenuStrip();
            MenuItem(menu,"Save Arqon.lsp for APPLOAD…",()=>SavePortable("lsp"));
            MenuItem(menu,"Stage current plan for ARQON",()=>{
                var path=Cad.Stage(preview);
                MessageBox.Show(this,"Type ARQON in the intended drawing and confirm the target.\nIf needed, load Arqon.lsp with APPLOAD first.\n\n"+path+
                    "\n\nStaged data remains local until replaced or removed. Repeating ARQON adds another copy.","Arqon AI");
            },saveDxf.Enabled);
            MenuItem(menu,"Save .arq for ARQONFILE…",()=>SavePortable("arq"),saveDxf.Enabled);
            MenuItem(menu,"Save geometry for SCRIPT…",()=>SavePortable("scr"),saveDxf.Enabled);
            menu.Closed+=(s,e)=>BeginInvoke(new Action(menu.Dispose));
            menu.Show(portable,0,portable.Height);
        }
        void SavePortable(string extension) {
            string content=null;
            if(extension=="arq") content=Cad.BridgeData(preview);
            if(extension=="scr") {
                content=Cad.Script(preview);
                if(MessageBox.Show(this,"Geometry only, on the current layer. Arcs become short lines. Use World UCS, Model tab, decimal units and an idle test drawing. Run via SCRIPT inside AutoCAD. Continue?",
                    "Script export",MessageBoxButtons.OKCancel)!=DialogResult.OK) return;
            }
            using(var dialog=new SaveFileDialog {Filter="AutoCAD files|*."+extension,FileName=(extension=="lsp"?"Arqon":projects.Text)+"."+extension}) {
                if(dialog.ShowDialog(this)!=DialogResult.OK) return;
                if(extension=="lsp") Cad.SaveCompanion(dialog.FileName);
                else File.WriteAllText(dialog.FileName,content,Encoding.ASCII);
                status.Text="Saved   /   "+dialog.FileName;
            }
        }
    }
}
