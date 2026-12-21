using System;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace DialEX
{
    internal sealed partial class MainWindow
    {
        Report liveReport;

#if EX_TESTS
        internal Func<string,string,Instance[]> TestLookup;
#endif
        Work Chosen()
        {
            if (current == null || processes.SelectedRows.Count != 1) return null;
            return processes.SelectedRows[0].Tag as Work;
        }
        void UpdateManage()
        {
            var row = Chosen();
            inspect.Enabled = row != null;
            manage.Enabled = stop == null && current != null && processes.RowCount > 0;
            if (stop != null || row == null || selected != 0) return;
            tip.Hide(manage);
            if (current != liveReport)
                status.Text = "Rapporto salvato. «Termina processo…» cerca le istanze attive adesso. Verifica percorso e PID prima di confermare.";
            else
                status.Text = "Scegli «Dettagli» per verificare " + row.Name + " o «Termina processo…» per gestire le singole istanze.";
        }
        void ManageProcess()
        {
            var row = Chosen();
            if (stop != null) return;
            if (row == null)
            {
                status.Text = "Seleziona la riga del programma, poi premi «Termina processo…».";
                tip.Show(status.Text,manage,0,manage.Height,5000);
                return;
            }
            using (var dialog = new ProcessDialog(this,row))
            {
                dialog.ShowDialog(this);
                UpdateManage();
                if (dialog.Outcome != null) status.Text = dialog.Outcome;
            }
        }

        internal sealed class ProcessDialog : Form
        {
            readonly MainWindow main;
            readonly Report source;
            readonly bool lookup;
            readonly string operation;
            readonly Work work;
            bool loading=true;
#if EX_TESTS
            internal Func<Instance,bool,bool> TestConfirmation;
#endif
            readonly DataGridView list;
            readonly CheckBox unlock;
            readonly Button closeApp, force, done;
            readonly Label state;
            internal string Outcome { get; private set; }

            internal ProcessDialog(MainWindow owner, Work row)
            {
                main = owner;
                work = row;
                source = owner.current;
                lookup = source != owner.liveReport;
                operation = lookup ? Guid.NewGuid().ToString("N") : source.Id;
                Text = "Gestisci processo · " + App.Name;
                Font = owner.Font;
                BackColor = UI.Canvas;
                UI.Dark(this);
                AutoScaleMode = AutoScaleMode.None;
                FormBorderStyle = FormBorderStyle.FixedDialog;
                MinimizeBox = MaximizeBox = ShowInTaskbar = false;
                StartPosition = FormStartPosition.CenterParent;
                ClientSize = new Size(owner.S(752),owner.S(480));
                var pane = new PanelEx { Dock = DockStyle.Fill };
                Controls.Add(pane);
                var title = owner.LabelOn(pane,row.Name,16,Ink,true);
                owner.Place(title,57,12,675,38);
                pane.Paint+=delegate(object s,PaintEventArgs a)
                {
                    UI.Glyph(a.Graphics,"apps",owner.S(23),owner.S(19),owner.S(25),UI.Accent);
                };
                string heading = lookup ? "Istanze attive ora con questo nome. Potrebbero essere diverse da quelle del rapporto." :
                    row.Group + "   ·   Scegli una sola istanza. Le percentuali si riferiscono alla scansione.";
                owner.Place(owner.LabelOn(pane,heading,10,Muted),23,51,709,28);
                list = lookup ? owner.Grid(pane,"PID|12","Ora di avvio|27","Percorso attuale|42","Stato|19") :
                    owner.Grid(pane,"PID|13","Ora di avvio|29","CPU media|18","Ultimo intervallo|23","Stato|19");
                list.AccessibleName = lookup ? "Istanze attive ora" : "Istanze misurate";
                owner.Place(list,22,89,708,166);
                state = owner.LabelOn(pane,"",10,Ink,true);
                owner.Place(state,23,259,706,42);
                unlock = new SwitchBox { Text = "Autorizzo la chiusura di questa singola istanza di Blender o degli agenti.",
                    ForeColor = Amber, Cursor = Cursors.Hand, Visible = false };
                owner.Place(unlock,23,302,710,29);
                pane.Controls.Add(unlock);
                var message = owner.LabelOn(pane,
                    "«Chiedi chiusura» permette all’app di chiedere il salvataggio. «Termina processo» interrompe subito l’istanza e può causare la perdita del lavoro non salvato.",10,Muted);
                owner.Place(message,23,334,709,60);
                done = owner.ButtonOn(pane,"Indietro",ActionStyle.Normal,null,delegate { Close(); });
                owner.Place(done,22,413,122,44);
                closeApp = owner.ButtonOn(pane,"Chiedi chiusura",ActionStyle.Primary,null,delegate { Request(false); });
                owner.Place(closeApp,336,413,183,44);
                force = owner.ButtonOn(pane,"Termina processo",ActionStyle.Danger,"stop",delegate { Request(true); });
                owner.Place(force,531,413,199,44);
                CancelButton = done;
                closeApp.Enabled = force.Enabled = false;
                list.SelectionChanged += delegate { if (!loading) { unlock.Checked = false; RefreshState(); } };
                unlock.CheckedChanged += delegate { RefreshState(); };
                Shown += LoadInstances;
            }

            async void LoadInstances(object sender,EventArgs args)
            {
                try
                {
                    Instance[] items;
                    if (lookup)
                    {
                        state.Text = "Ricerca delle istanze attive…";
#if EX_TESTS
                        if(main.TestLookup!=null) items=main.TestLookup(work.Name,operation);
                        else
#endif
                        items = await Task.Run(()=>WindowsProbe.Running(work.Name,operation,
                            work.Group==App.Agents || work.Group==App.Child));
                        if (IsDisposed || !Visible) return;
                    }
                    else items = work.Live.OrderByDescending(x=>x.Mean).ToArray();
                    foreach (var t in items)
                    {
                        if (t.Scan != operation || !string.Equals(t.Name,work.Name,StringComparison.OrdinalIgnoreCase)) continue;
                        string status = t.Ended ? "Terminato" : ProcessControl.Block(t)!=null || ProcessControl.ExtraProtection(t) ? "Protetto" : "Da verificare";
                        string born = DateTime.FromFileTime(t.Born).ToString("dd/MM/yyyy HH:mm:ss");
                        int i = lookup ? list.Rows.Add(t.Id,born,t.ImagePath,status) :
                            list.Rows.Add(t.Id,born,App.Pc(t.Mean),App.Pc(t.Last),status);
                        list.Rows[i].Tag = t;
                        if(lookup) list.Rows[i].Cells[2].ToolTipText=t.ImagePath;
                    }
                    list.CurrentCell=null;
                    list.ClearSelection();
                    if (!lookup && list.Rows.Count == 1) list.Rows[0].Selected = true;
                    loading=false;
                    RefreshState();
                }
                catch(Exception)
                {
                    if (IsDisposed || !Visible) return;
                    list.Rows.Clear();
                    state.Text = "Windows non ha restituito le istanze del programma. Ripeti la scansione.";
                }
            }

            Instance Selected()
            {
                return list.SelectedRows.Count == 1 ? list.SelectedRows[0].Tag as Instance : null;
            }
            void RefreshState()
            {
                var item = Selected();
                force.Enabled = closeApp.Enabled = false;
                unlock.Visible = false;
                state.ForeColor = Ink;
                if (item == null)
                {
                    if (list.Rows.Count == 0)
                        state.Text = lookup ? "Nessuna istanza verificabile. Il programma è già chiuso o Windows ne limita l’accesso." :
                            "Nessuna istanza verificabile alla fine della scansione. Ripeti la scansione.";
                    else state.Text = lookup ? "Verifica il percorso e seleziona il PID da gestire." :
                        "Seleziona un PID per verificare se è ancora attivo.";
                    return;
                }
                bool hasWindow;
                string reason = ProcessControl.Inspect(item,out hasWindow);
                var cell = list.SelectedRows[0].Cells[list.ColumnCount-1];
                if (reason != null)
                {
                    cell.Value = item.Ended ? "Terminato" : "Bloccato";
                    state.Text = reason;
                    return;
                }
                unlock.Visible = ProcessControl.ExtraProtection(item);
                if (ProcessControl.ExtraProtection(item) && !unlock.Checked)
                {
                    cell.Value = "Protetto";
                    state.ForeColor = Amber;
                    state.Text = "Protezione attiva. Chiudendo questo processo potresti interrompere un lavoro in corso.";
                    return;
                }
                cell.Value = "Attivo";
                closeApp.Enabled = hasWindow;
                force.Enabled = true;
                state.Text = hasWindow ? "Istanza verificata. Se possibile, chiedi prima la chiusura." :
                    "Istanza verificata. Nessuna finestra disponibile per la chiusura normale.";
            }

            bool Confirm(Instance item, bool hard)
            {
#if EX_TESTS
                if (TestConfirmation != null) return TestConfirmation(item,hard);
#endif
                string text = (hard ? "Terminare forzatamente questa istanza?" : "Chiedere la chiusura di questa istanza?")
                    + "\r\n\r\n" + item.Identity
                    + (string.IsNullOrEmpty(item.ImagePath) ? "" : "\r\n" + item.ImagePath)
                    + (lookup ? "" : "\r\nCPU media " + App.Pc(item.Mean) + " · ultimo intervallo " + App.Pc(item.Last))
                    + (hard ? "\r\n\r\nIl lavoro non salvato potrebbe andare perso. L’operazione è irreversibile." :
                        "\r\n\r\nL’app potrebbe chiederti di salvare il lavoro. Non seguirà alcuna chiusura forzata.");
                return MessageBox.Show(this,text,hard ? "Conferma terminazione" : "Conferma chiusura",
                    MessageBoxButtons.YesNo,hard ? MessageBoxIcon.Warning : MessageBoxIcon.Question,
                    MessageBoxDefaultButton.Button2) == DialogResult.Yes;
            }
            void Request(bool hard)
            {
                var item = Selected();
                if (loading || item == null || main.stop != null || source != main.current || operation != item.Scan
                    || (!lookup && source != main.liveReport)) return;
                bool allowed = unlock.Checked;
                force.Enabled = closeApp.Enabled = false;
                try
                {
                    string result = ProcessControl.Execute(main.journal,item,hard,allowed,() => Confirm(item,hard));
                    Outcome = item.Name + " · PID " + item.Id + " · " + result;
                }
                catch (Exception ex) { Outcome = "Controlla il registro. " + ex.Message; }
                unlock.Checked = false;
                RefreshState();
                state.Text = Outcome;
            }
        }
    }
}
