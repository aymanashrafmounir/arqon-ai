using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Speech.Recognition;
using System.Windows.Forms;

namespace ArqonAI {
    public sealed partial class Desktop {
        SpeechRecognitionEngine listener;
        Button mic;
        string pastedFile;
        void InspectHost() {
            var host=versions.SelectedItem as Host;
            string summary=host==null ?
                "No Windows AutoCAD Automation registration found.\n\nOpen a full AutoCAD drawing and refresh. For AutoLISP hosts use AutoLISP / Script, save Arqon.lsp and load it via APPLOAD. Use SCRIPT or DXF on older hosts." :
                host.Inspect();
            if(host==null || !host.Online) {
                MessageBox.Show(this,summary,"Local AutoCAD inspection",MessageBoxButtons.OK,MessageBoxIcon.Information);
                return;
            }
            if(MessageBox.Show(this,summary+"\n\nRun a geometry test in this drawing? Requires an empty, untitled model.",
                "Local AutoCAD inspection",MessageBoxButtons.YesNo,MessageBoxIcon.Information,MessageBoxDefaultButton.Button2)==DialogResult.Yes) {
                string report=host.TestDrawing(msg=>MessageBox.Show(this,msg,"Confirm test",MessageBoxButtons.OKCancel,
                    MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)==DialogResult.OK);
                MessageBox.Show(this,report,"Arqon AI   /   AutoCAD test");
            }
        }
        void ForgetImage() {
            image="";attach.Text="+  Image / PDF";
            if(pastedFile==null) return;
            try { File.Delete(pastedFile); } catch(IOException) {} catch(UnauthorizedAccessException) {}
            pastedFile=null;
        }
        void PasteImage() {
            using(var bitmap=Clipboard.GetImage()) {
                if(bitmap==null) return;
                var file=Path.Combine(Path.GetTempPath(),"ArqonAI-"+Guid.NewGuid().ToString("N")+".png");
                bitmap.Save(file,ImageFormat.Png);
                SelectAttachment(file);
                pastedFile=file;
            }
        }
        void Dictate() {
            if(listener!=null) { listener.RecognizeAsyncCancel();return; }
            var installed=SpeechRecognitionEngine.InstalledRecognizers();
            var info=installed.FirstOrDefault(r=>r.Culture.TwoLetterISOLanguageName==
                System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName) ?? installed.FirstOrDefault();
            if(info==null) throw new Exception("No desktop speech recognizer installed. Focus the request and use Win+H for Windows voice typing.");
            listener=new SpeechRecognitionEngine(info);
            try {
                listener.LoadGrammar(new DictationGrammar());
                listener.SetInputToDefaultAudioDevice();
                listener.RecognizeCompleted+=(s,e)=>{
                    if(IsDisposed || Disposing) return;
                    BeginInvoke(new Action(()=>{
                        if(IsDisposed) return;
                        listener.Dispose();listener=null;mic.Text="Mic   /   Ctrl+Space"; Buttons();
                        if(e.Cancelled) { Hint();return; }
                        if(e.Error!=null) {Error(e.Error.Message);return;}
                        if(e.Result==null) {status.Text="No speech detected. Try again or use Win+H.";return;}
                        request.SelectedText=e.Result.Text;
                        request.Focus();status.Text="Check the transcript and dimensions before generating.";
                    }));
                };
                mic.Text="Stop mic";Buttons();
                status.Text="Listening locally ("+info.Culture.DisplayName+"). Speech inserts text only.";
                listener.RecognizeAsync(RecognizeMode.Single);
            } catch {
                listener.Dispose();listener=null;mic.Text="Mic   /   Ctrl+Space";Buttons();Hint();
                throw;
            }
        }
    }
}
