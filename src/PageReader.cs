using System;
using System.IO;
using System.Threading;
using Windows.Data.Pdf;
using Windows.Foundation;
using Windows.Storage;
using Windows.Storage.Streams;

namespace ArqonAI {
    // Called from the background provider thread only. No PDF bytes are sent to Codex.
    static class PageReader {
        static void Wait(IAsyncInfo op, CancellationToken cancel) {
            var elapsed=System.Diagnostics.Stopwatch.StartNew();
            while(op.Status==AsyncStatus.Started) {
                if(cancel.IsCancellationRequested || elapsed.Elapsed.TotalSeconds>30) {
                    op.Cancel();
                    cancel.ThrowIfCancellationRequested();
                    throw new TimeoutException("PDF rendering timed out.");
                }
                Thread.Sleep(20);
            }
            if(op.Status!=AsyncStatus.Completed) throw new IOException("Unable to read PDF. Try an unlocked document.");
        }
        public static void Render(string path,int number,string target,CancellationToken cancel) {
            var open=StorageFile.GetFileFromPathAsync(path);
            Wait(open,cancel);
            var load=PdfDocument.LoadFromFileAsync(open.GetResults());
            Wait(load,cancel);
            var document=load.GetResults();
            if(number<1 || number>document.PageCount) throw new Exception("Choose page 1 to "+document.PageCount+".");
            using(var page=document.GetPage((uint)(number-1)))
            using(var buffer=new InMemoryRandomAccessStream()) {
                var options=new PdfPageRenderOptions();
                options.DestinationWidth=(uint)Math.Max(1,Math.Min(2000,2000*page.Size.Width/page.Size.Height));
                Wait(page.RenderToStreamAsync(buffer,options),cancel);
                if(buffer.Size>8000000) throw new Exception("Rendered page exceeds 8 MB.");
                using(var reader=new DataReader(buffer.GetInputStreamAt(0))) {
                    var read=reader.LoadAsync((uint)buffer.Size);
                    Wait(read,cancel);
                    byte[] result=new byte[read.GetResults()];
                    reader.ReadBytes(result);
                    File.WriteAllBytes(target,result);
                }
            }
        }
    }
}
