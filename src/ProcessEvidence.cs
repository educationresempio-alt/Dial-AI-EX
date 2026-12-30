using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using System.Threading.Tasks;

namespace DialEX
{
    internal sealed partial class MainWindow
    {
        static Color CategoryColor(string category)
        {
            switch(category)
            {
                case ProcessCategory.Windows:return UI.Cyan;
                case ProcessCategory.Packaged:
                case ProcessCategory.Microsoft:return UI.Lilac;
                case ProcessCategory.Signed:return UI.Accent;
                case ProcessCategory.Review:return UI.Amber;
                case ProcessCategory.Service:return UI.Cyan;
                case App.Self:return Ink;
                default:return Muted;
            }
        }
        void ReviewCount(int width)
        {
            if(current==null)return;
            int count=current.Processes.Count(p=>p.Category==ProcessCategory.Review);
            reviewOnly.Active=selectedFilter==ProcessCategory.Review;
            reviewOnly.Enabled=count>0;
            reviewOnly.Text=width<920?count.ToString():"Da verificare · "+count;
            reviewOnly.AccessibleDescription=count+" righe da verificare";
            reviewOnly.Invalidate();
        }
        internal static bool MatchesProcess(Work work,string filter)
        {
            if(filter==AllCategories)return true;
            if(filter==App.Other || filter==App.Agents || filter==App.Child)return work.Group==filter;
            return (work.Category??ProcessCategory.Legacy)==filter;
        }
        internal void SetProcessFilter(string value)
        {
            selectedFilter=value;
            ShowProcesses();
            status.Text=selectedFilter==ProcessCategory.Review?
                "Una verifica consigliata non dimostra un’infezione. Apri «Dettagli» per il motivo e le istruzioni.":
                "Seleziona un processo e scegli «Dettagli» per controllare categoria, firma e posizione.";
        }
        void ChooseCategory()
        {
            if(current==null)return;
            var menu=new ContextMenuStrip {BackColor=UI.Surface,ForeColor=Ink,ShowImageMargin=false,Font=Font,Renderer=new DarkMenu()};
            var choices=new[]{AllCategories}.Concat(ProcessCategory.Choices).Concat(new[]{App.Other,App.Agents,App.Child});
            foreach(var value in choices)
            {
                string filter=value;
                int count=current.Processes.Count(p=>MatchesProcess(p,filter));
                if(count==0)continue;
                string prefix=selectedFilter==filter?"✓  ":"     ";
                var item=menu.Items.Add(prefix+filter+"    ·    "+count,null,delegate { SetProcessFilter(filter); });
                item.Padding=new Padding(S(10),S(5),S(10),S(5));
            }
            menu.Closed+=delegate {menu.Dispose();};
            menu.Show(categoryFilter,0,categoryFilter.Height+S(3));
        }
        void ShowEvidence()
        {
            if(processes.SelectedRows.Count!=1)return;
            var work=processes.SelectedRows[0].Tag as Work;
            if(work==null)return;
            using(var form=EvidenceDialog(work,liveReport==current && stop==null))form.ShowDialog(this);
        }

        // Select the item in Explorer through a shell item ID. Never execute the inspected file.
        [DllImport("shell32.dll",CharSet=CharSet.Unicode,ExactSpelling=true)]
        static extern IntPtr ILCreateFromPathW(string path);
        [DllImport("shell32.dll")]
        static extern int SHOpenFolderAndSelectItems(IntPtr absolute,uint count,IntPtr children,uint flags);
        static void RevealFile(string path)
        {
            if(string.IsNullOrEmpty(path) || !SignatureReader.IsLocalFile(path))throw new IOException(
                "File non più disponibile in una cartella locale. Ripeti la scansione.");
            IntPtr item=ILCreateFromPathW(path);
            if(item==IntPtr.Zero)throw new IOException("Windows non ha trovato il file. Ripeti la scansione.");
            try { Marshal.ThrowExceptionForHR(SHOpenFolderAndSelectItems(item,0,IntPtr.Zero,0)); }
            finally { Marshal.FreeCoTaskMem(item); }
        }
        async Task CheckFile(Form form, Work work, string scan, Button action, Label note)
        {
            string prompt="Controllare il contenuto del file selezionato con il provider antimalware di Windows (AMSI)?"+
                "\r\n\r\n"+work.VerifiedPath+"\r\n\r\nIl provider può usare servizi cloud secondo le impostazioni del PC. "+
                "Dial AI EX registra localmente nome ed esito. Non esegue né rimuove il file.";
            if(MessageBox.Show(form,prompt,"Controllo antivirus",MessageBoxButtons.YesNo,
                MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
            action.Enabled=false;
            note.Text="Controllo antivirus in corso…";
            try
            {
                string result=await Task.Run(delegate
                {
                    string outcome=FileCheck.Scan(work);
                    try { journal.Add("Antivirus",work.Name+" · "+outcome,scan); }
                    catch(IOException) {outcome+=" Registro non aggiornato.";}
                    catch(UnauthorizedAccessException) {outcome+=" Registro non accessibile.";}
                    return outcome;
                });
                if(!form.IsDisposed)note.Text=result;
            }
            catch(Exception)
            {
                if(!form.IsDisposed)note.Text="Controllo incompleto. Usa l’antivirus del PC per esaminare il file.";
            }
            finally { if(!form.IsDisposed)action.Enabled=true; }
        }
        internal Form EvidenceDialog(Work work,bool live)
        {
            var form=new Form {Text="Dettagli del file · "+App.Name, Font=Font,BackColor=UI.Canvas,
                AutoScaleMode=AutoScaleMode.None,FormBorderStyle=FormBorderStyle.FixedDialog,ClientSize=new Size(S(682),S(543)),
                MaximizeBox=false,MinimizeBox=false,ShowInTaskbar=false,StartPosition=FormStartPosition.CenterParent};
            UI.Dark(form);
            string category=work.Category??ProcessCategory.Legacy;
            Color color=CategoryColor(category);
            var name=LabelOn(form,work.Name,17,Ink,true);
            Place(name,20,12,465,42);
            var badge=LabelOn(form,category,11,color,true);
            badge.TextAlign=ContentAlignment.MiddleRight;
            Place(badge,485,13,175,40);
            var evidence=new PanelEx(true);
            form.Controls.Add(evidence);
            Place(evidence,20,62,642,205);
            var why=LabelOn(evidence,work.Reason??"Ripeti la scansione per verificare il file.",10.5f,Ink,true);
            Place(why,15,7,610,53);
            string[] keys={"Firma digitale","Editore","Origine","Posizione"};
            string[] values={work.Signature,work.Publisher,work.Group,work.Location};
            for(int i=0;i<keys.Length;i++)
            {
                Place(LabelOn(evidence,keys[i],10,Muted),15,64+i*33,132,27);
                string value=string.IsNullOrEmpty(values[i])?ProcessCategory.Missing:values[i];
                Place(LabelOn(evidence,value,10,Ink),152,64+i*33,476,27);
            }
            var use=LabelOn(form,"CPU "+App.Pc(work.Mean)+"   ·   Picco "+App.Pc(work.Peak)+"   ·   RAM max "+App.Ram(work.PeakRamMiB)+
                "   ·   Istanze max "+work.MaxCount,10,Ink,true);
            Place(use,20,270,642,23);
            var io=LabelOn(form,"Lettura "+App.Rate(work.ReadMiBs)+"   ·   Scrittura "+App.Rate(work.WriteMiBs)+"   ·   File, rete e dispositivi",10,UI.Cyan);
            Place(io,20,293,642,23);
            bool available=live && !string.IsNullOrEmpty(work.VerifiedPath);
            string path=available?work.VerifiedPath:!live?"Percorso non salvato nello storico. Ripeti la scansione per individuare il file.":
                "Percorso locale non disponibile per questo processo.";
            Place(LabelOn(form,"File sul PC",9.5f,Muted,true),21,319,635,23);
            var address=new TextBox {BackColor=UI.Canvas,ForeColor=Ink,Font=Face(10),ReadOnly=true,
                BorderStyle=BorderStyle.None,Multiline=true,Text=path,ScrollBars=ScrollBars.Vertical,AccessibleName="Percorso locale"};
            UI.Scroll(address);
            form.Controls.Add(address);
            Place(address,24,346,634,47);
            string note="La firma da sola non esclude un malware. "+
                (available?"«Controlla con antivirus» invia il contenuto di questo file al provider AMSI del PC, previa conferma. Puoi anche usare «Mostra file» e avviare l’analisi dal menu del tasto destro.":
                "Se hai dubbi, avvia una scansione con l’antivirus del PC. Dial AI EX non rimuove file e non chiude processi in automatico.");
            var response=LabelOn(form,note,10,Muted);
            Place(response,20,396,641,77);
            string scan=current==null?"":current.Id;
            var check=ButtonOn(form,"Controlla con antivirus",ActionStyle.Primary,"search",async delegate(object sender,EventArgs e)
            {
                await CheckFile(form,work,scan,(Button)sender,response);
            });
            check.Enabled=available && !string.IsNullOrEmpty(work.FileId);
            Place(check,20,485,224,39);
            var reveal=ButtonOn(form,"Mostra file",ActionStyle.Normal,"folder",delegate { Safe(()=>RevealFile(work.VerifiedPath)); });
            reveal.Enabled=available;
            Place(reveal,257,485,148,39);
            var hash=ButtonOn(form,"SHA-256",ActionStyle.Normal,null,delegate {Safe(()=>ShowFingerprint(form,work));});
            hash.Enabled=check.Enabled;
            Place(hash,418,485,115,39);
            var done=ButtonOn(form,"Chiudi",ActionStyle.Normal,null,delegate {form.Close();});
            Place(done,546,485,115,39);
            form.CancelButton=done;
            form.Shown+=delegate { done.Focus(); };
            return form;
        }
    }
}
