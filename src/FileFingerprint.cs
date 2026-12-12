using System;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace DialEX
{
    internal static class FileFingerprint
    {
        internal static bool IsValid(string value)
        {
            if(value==null)return false;
            value=value.Trim();
            if(value.Length!=64)return false;
            foreach(char c in value)if(!Uri.IsHexDigit(c))return false;
            return true;
        }

        internal static bool Matches(string digest,string expected)
        {
            return IsValid(digest) && IsValid(expected) &&
                string.Equals(digest.Trim(),expected.Trim(),StringComparison.OrdinalIgnoreCase);
        }

        internal static string Compute(Work work)
        {
            return Compute(work,CancellationToken.None,null);
        }

        internal static string Compute(Work work,CancellationToken cancel,IProgress<int> progress)
        {
            cancel.ThrowIfCancellationRequested();
            if(work==null || string.IsNullOrEmpty(work.VerifiedPath) || string.IsNullOrEmpty(work.FileId))
                throw new IOException("File non identificato nella scansione corrente. Ripeti la scansione.");
            string path=work.VerifiedPath,identity=work.FileId;
            try
            {
                if(!SignatureReader.IsLocalFile(path))throw new IOException(FileCheck.FileChanged);
                // Open once. Both identity checks and every byte of the hash refer to this handle.
                using(var stream=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read,4096,FileOptions.SequentialScan))
                {
                    var handle=stream.SafeFileHandle;
                    if(FileCheck.Identity(handle)!=identity)throw new IOException(FileCheck.FileChanged);
                    using(var sha=new SHA256CryptoServiceProvider())
                    {
                        byte[] buffer=new byte[128*1024];
                        long length=stream.Length,total=0;
                        int last=0;
                        while(true)
                        {
                            cancel.ThrowIfCancellationRequested();
                            int count=stream.Read(buffer,0,buffer.Length);
                            if(count==0)break;
                            sha.TransformBlock(buffer,0,count,buffer,0);
                            total+=count;
                            int percent=(int)(100d*total/Math.Max(1L,length));
                            if(progress!=null && percent>last && percent<100)
                            {
                                last=percent;
                                progress.Report(percent);
                            }
                        }
                        sha.TransformFinalBlock(new byte[0],0,0);
                        cancel.ThrowIfCancellationRequested();
                        if(total!=length || FileCheck.Identity(handle)!=identity)throw new IOException(FileCheck.FileChanged);
                        return BitConverter.ToString(sha.Hash).Replace("-","");
                    }
                }
            }
            catch(IOException e)
            {
                if(e.Message==FileCheck.FileChanged)throw;
                throw new IOException("Il file è assente, occupato o non leggibile. Ripeti la scansione.",e);
            }
            catch(UnauthorizedAccessException e) { throw new IOException("Accesso al file negato.",e); }
            catch(System.Security.SecurityException e) { throw new IOException("Accesso al file non consentito.",e); }
            catch(NotSupportedException e) { throw new IOException("Percorso locale non supportato.",e); }
            catch(ArgumentException e) { throw new IOException("Percorso del file non valido.",e); }
            catch(CryptographicException e) { throw new IOException("Calcolo SHA-256 non disponibile su questo PC.",e); }
        }
    }

    internal sealed partial class MainWindow
    {
        void ShowFingerprint(Form owner,Work work)
        {
            using(var cancel=new CancellationTokenSource())
            using(var mono=new Font("Consolas",11,FontStyle.Bold))
            using(var form=new Form { Text="Impronta SHA-256 · "+App.Name,Font=Font,BackColor=UI.Canvas,
                AutoScaleMode=AutoScaleMode.None,FormBorderStyle=FormBorderStyle.FixedDialog,ClientSize=new Size(S(682),S(393)),
                MaximizeBox=false,MinimizeBox=false,ShowInTaskbar=false,StartPosition=FormStartPosition.CenterParent })
            {
                UI.Dark(form);
                string scan=current==null?"":current.Id;
                Place(LabelOn(form,"Impronta del file",17,Ink,true),20,11,330,42);
                var file=LabelOn(form,work==null?"":work.Name,10,Muted,true);
                file.TextAlign=ContentAlignment.MiddleRight;
                Place(file,352,13,310,40);
                var card=new PanelEx(true);
                form.Controls.Add(card);
                Place(card,20,65,642,102);
                Place(LabelOn(card,"SHA-256   ·   Calcolo locale",10,UI.Accent,true),16,10,450,34);
                var output=LabelOn(card,"Calcolo in corso…",10,Ink);
                Place(output,16,47,610,40);
                var expected=new DialInput {MaxLength=512};
                Place(LabelOn(form,"Confronto facoltativo",10,Ink,true),21,177,640,27);
                var field=Field(form,expected,"Incolla qui le 64 cifre esadecimali pubblicate dal produttore",false);
                expected.Font=mono;
                Place(field,20,211,642,43);
                var result=LabelOn(form,"",10,Muted,true);
                Place(result,21,260,640,39);
                Place(LabelOn(form,"Il confronto riguarda il contenuto del file. Una corrispondenza non esclude un malware.",9.5f,Muted),
                    21,293,640,32);
                var close=ButtonOn(form,"Annulla",ActionStyle.Normal,null,delegate { form.Close(); });
                Place(close,544,335,118,39);
                form.CancelButton=close;

                string digest=null;
                bool calculating=true;
                var copy=ButtonOn(card,"Copia",ActionStyle.Normal,null,delegate(object sender,EventArgs args)
                {
                    if(digest==null)return;
                    var button=(DialButton)sender;
                    try { Clipboard.SetText(digest); button.Text="Copiata"; }
                    catch(ExternalException) { button.Text="Riprova"; }
                    catch(System.Security.SecurityException) { button.Text="Copia negata"; }
                });
                Place(copy,512,10,114,34);
                copy.Enabled=false;
                copy.AccessibleName="Copia soltanto l’impronta SHA-256";
                var token=cancel.Token;
                Action compare=delegate
                {
                    if(digest==null)return;
                    result.ForeColor=Muted;
                    if(string.IsNullOrWhiteSpace(expected.Text))result.Text="Usa il valore della stessa versione del programma.";
                    else if(!FileFingerprint.IsValid(expected.Text))
                    {
                        result.ForeColor=UI.Amber;
                        result.Text="Inserisci 64 caratteri da 0 a 9 e da A a F, senza separatori.";
                    }
                    else if(FileFingerprint.Matches(digest,expected.Text))
                    {
                        result.ForeColor=UI.Accent;
                        result.Text="Le impronte coincidono.";
                    }
                    else
                    {
                        result.ForeColor=UI.Amber;
                        result.Text="Le impronte sono diverse. Verifica la versione del file e la fonte del valore.";
                    }
                };
                expected.TextChanged+=delegate { compare(); };
                form.FormClosing+=delegate { cancel.Cancel(); };
                form.Shown+=async delegate
                {
                    expected.Focus();
                    var progress=new Progress<int>(p=>
                    {
                        if(!token.IsCancellationRequested && !form.IsDisposed && calculating)
                            output.Text="Calcolo in corso   ·   "+p+"%";
                    });
                    try
                    {
                        string hash=await Task.Run(delegate
                        {
                            string value=FileFingerprint.Compute(work,token,progress);
                            try { journal.Add("Verifica","Impronta SHA-256 calcolata in locale per "+work.Name+".",scan); }
                            catch(IOException) { }
                            catch(UnauthorizedAccessException) { }
                            return value;
                        },token);
                        if(token.IsCancellationRequested || form.IsDisposed)return;
                        digest=hash;
                        output.Font=mono;
                        output.Text=digest;
                        copy.Enabled=true;
                        compare();
                    }
                    catch(OperationCanceledException) { return; }
                    catch(Exception ex)
                    {
                        if(token.IsCancellationRequested || form.IsDisposed)return;
                        output.ForeColor=UI.Amber;
                        output.Text=ex is IOException ? ex.Message : "Impossibile calcolare l’impronta di questo file.";
                        expected.Enabled=false;
                    }
                    calculating=false;
                    close.Text="Chiudi";
                };
                form.ShowDialog(owner);
            }
        }
    }
}
